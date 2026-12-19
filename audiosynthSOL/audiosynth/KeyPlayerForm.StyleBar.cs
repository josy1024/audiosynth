using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// P1.5 style bar + preview card (D12/D15). One row of large style buttons at the top,
    /// always visible, collapsible. Click = preview (A/B), card shows title, summary,
    /// substitutions in plain language and try-next tips. Übernehmen commits as one undo
    /// step, Zurück restores exactly. Empty/own start stays one click away.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private RecipeApplier recipeApplier = null!;
        private Panel pnlStyleBar = null!;
        private Panel pnlPreviewCard = null!;
        private Label lblPreviewText = null!;
        private Button btnPreviewApply = null!;
        private Button btnPreviewBack = null!;
        private Button btnPreviewAB = null!;
        private RecipeLibraryEntry? previewEntry;
        private ResolvedRecipe? previewResolved;
        private bool previewIsB;
        private SequencerStep[]? enginePatternBefore;
        private bool[]? engineDrumsBefore;
        private double engineRootBefore;
        private double? masterCeilingDb;
        private readonly StyleHistory styleHistory = new();
        private string? presetBeforePreview;
        private Label lblMasterCeiling = null!;

        private void BuildStyleBar()
        {
            recipeApplier = new RecipeApplier(grooveboxState, commandHistory);

            // Make room at the top without touching the designer layout.
            foreach (Control c in Controls.Cast<Control>().ToList())
                c.Top += 58;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + 58);

            pnlStyleBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(ClientSize.Width, 54),
                BackColor = Color.FromArgb(28, 32, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            };
            Controls.Add(pnlStyleBar);
            pnlStyleBar.BringToFront();

            var styles = new Button
            {
                Text = "🎵 Styles", Location = new Point(8, 8), Size = new Size(110, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            };
            styles.Click += (_, _) => ShowStylePopup();
            pnlStyleBar.Controls.Add(styles);

            var empty = new Button
            {
                Text = "✎ Eigenes", Location = new Point(126, 8), Size = new Size(92, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            empty.Click += (_, _) => OwnStart();
            pnlStyleBar.Controls.Add(empty);

            var import = new Button
            {
                Text = "⬇ Import", Location = new Point(226, 8), Size = new Size(92, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            import.Click += (_, _) => ImportRecipeUi();
            pnlStyleBar.Controls.Add(import);
            var save = new Button
            {
                Text = "💾 Speichern", Location = new Point(326, 8), Size = new Size(110, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            save.Click += (_, _) => SaveOwnUi();
            pnlStyleBar.Controls.Add(save);

            lblMasterCeiling = new Label
            {
                Text = "", ForeColor = Color.Orange, AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            knobMasterVol.Parent?.Controls.Add(lblMasterCeiling);
            // Right of MASTER in the mixer row (D19 + bottom mixer row).
            lblMasterCeiling.Location = new Point(knobMasterVol.Right + 6, knobMasterVol.Top + 32);
            lblMasterCeiling.BringToFront();

            var history = new Button
            {
                Text = "↶ Style", Location = new Point(444, 8), Size = new Size(84, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            history.Click += (_, _) => ShowStyleHistory();
            pnlStyleBar.Controls.Add(history);

            var hint = new Label
            {
                Text = "Style antippen = Vorschau. A/B, Übernehmen oder Zurück.",
                ForeColor = Color.FromArgb(159, 179, 200), Location = new Point(536, 18), AutoSize = true,
                Font = new Font("Segoe UI", 9.5F),
            };
            pnlStyleBar.Controls.Add(hint);

            pnlPreviewCard = new Panel
            {
                // Over the visualizers (top), so the mixer row stays usable during a preview.
                Location = new Point(14, 58 + 6),
                Size = new Size(1003, 100),
                BackColor = Color.FromArgb(24, 38, 32),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
            };
            lblPreviewText = new Label
            {
                Location = new Point(12, 6), Size = new Size(pnlPreviewCard.Width - 190, 86),
                ForeColor = Color.White, Font = new Font("Segoe UI", 9.5F),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            };
            pnlPreviewCard.Controls.Add(lblPreviewText);
            btnPreviewAB = CardButton("A / B", 4, (_, _) => ToggleAB());
            btnPreviewApply = CardButton("Übernehmen", 34, (_, _) => CommitPreviewUi());
            btnPreviewBack = CardButton("Zurück", 64, (_, _) => RevertPreviewUi());
            Controls.Add(pnlPreviewCard);
        }

        private CancellationTokenSource? reloadCts;

        /// <summary>P1.7 explicit recipe download (Muse, #37/#39), started from the style
        /// popup (josy 2026-12-19). Click again = cancel; 30 s overall timeout.
        /// Returns true when recipes were downloaded.</summary>
        private async Task<bool> ReloadRecipesAsync(Button button, IWin32Window owner)
        {
            if (reloadCts != null) { reloadCts.Cancel(); return false; }
            reloadCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var idle = button.Text;
            button.Text = "Abbrechen";
            try
            {
                var progress = new Progress<(int Done, int Total)>(pr =>
                    button.Text = $"Abbrechen {pr.Done} / {pr.Total}");
                var result = await RecipeDownload.ReloadAsync(
                    RecipeFolders.Default().DownloadedFolder, ct: reloadCts.Token, progress: progress);
                MessageBox.Show(owner, result.Error != null
                    ? "Geht nicht: " + result.Error + "\r\nMitgelieferte Rezepte gehen weiter."
                    : $"{result.Downloaded} Rezepte geholt." +
                      (result.Skipped.Count > 0 ? $" Übersprungen: {string.Join(", ", result.Skipped)}" : ""),
                    "Neue Rezepte");
                return result.Error == null && result.Downloaded > 0;
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show(owner, "Abgebrochen. Mitgelieferte Rezepte gehen weiter.", "Neue Rezepte");
                return false;
            }
            finally
            {
                reloadCts.Dispose();
                reloadCts = null;
                if (!button.IsDisposed) button.Text = idle;
            }
        }

        private Button CardButton(string text, int top, EventHandler click)
        {
            var b = new Button
            {
                Text = text, Size = new Size(150, 28), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), TabStop = false,
                Location = new Point(pnlPreviewCard.Width - 166, top),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            b.Click += click;
            pnlPreviewCard.Controls.Add(b);
            return b;
        }

        private static string StyleEmoji(string id) => id switch
        {
            "regenbogen-huepfen" => "🌈", "dino-stampfen" => "🦖",
            "regen-auf-blechdach" => "🌧️", "wald-morgen" => "🌲",
            "cherry-blossom-wind" => "🌸", "unterwasser" => "🐠",
            "weltraum-schweben" => "🚀", "feuerwerk" => "🎆",
            "robot-iron" => "🤖", "nachtzug" => "🚂",
            "disco-funk" => "🪩", "classic-acid" => "🧪",
            _ => "🎵",
        };

        /// <summary>Style popup with picture cards (Josef, 2026-12-19: no scrolling).
        /// Kids green, beginner blue, own recipes after. Click closes and previews.</summary>
        private const int StylesPerPage = 15;

        private void ShowStylePopup()
        {
            RecipeLibrary library;
            try { library = RecipeLibrary.Load(RecipeFolders.Default()); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Rezepte", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using var form = new Form
            {
                Text = "Was willst du spielen?",
                Size = new Size(1080, 700),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 25, 34),
            };
            var title = new Label
            {
                Text = "Was willst du spielen?", Location = new Point(24, 16), AutoSize = true,
                ForeColor = Color.White, Font = new Font("Segoe UI", 22F, FontStyle.Bold),
            };
            form.Controls.Add(title);
            // Pages ◀ ▶ with 15 cards each, still no scrolling (josy, #28).
            var cards = new System.Collections.Generic.List<Button>();
            var pageCount = Math.Max(1, (library.Entries.Count + StylesPerPage - 1) / StylesPerPage);
            var page = 0;
            var btnPrev = new Button { Text = "◀", Location = new Point(24, 596), Size = new Size(90, 48) };
            var btnNext = new Button { Text = "▶", Location = new Point(950, 596), Size = new Size(90, 48) };
            var lblPage = new Label
            {
                AutoSize = false, Location = new Point(120, 606), Size = new Size(640, 32),
                TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.FromArgb(159, 179, 200),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            };
            foreach (var nav in new[] { btnPrev, btnNext })
            {
                nav.FlatStyle = FlatStyle.Flat;
                nav.ForeColor = Color.White;
                nav.BackColor = Color.FromArgb(52, 64, 96);
                nav.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
                nav.TabStop = false;
                nav.FlatAppearance.BorderSize = 0;
                nav.Visible = pageCount > 1;
                form.Controls.Add(nav);
            }
            lblPage.Visible = pageCount > 1;
            form.Controls.Add(lblPage);

            // P1.7: fetch new styles from the repo, right where they appear (josy 2026-12-19).
            var reload = new Button
            {
                Text = "↻ Neue Rezepte", Location = new Point(770, 596), Size = new Size(170, 48),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                BackColor = Color.FromArgb(38, 92, 64), Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            };
            reload.FlatAppearance.BorderSize = 0;
            var reopen = false;
            reload.Click += async (_, _) =>
            {
                if (await ReloadRecipesAsync(reload, form)) { reopen = true; form.Close(); }
            };
            form.Controls.Add(reload);
            form.FormClosed += (_, _) => reloadCts?.Cancel();

            void ShowPage(int newPage)
            {
                page = Math.Clamp(newPage, 0, pageCount - 1);
                foreach (var old in cards)
                {
                    form.Controls.Remove(old);
                    old.Image?.Dispose(); // #28 GDI
                    old.Dispose();
                }
                cards.Clear();
                var first = page * StylesPerPage;
                for (var i = first; i < Math.Min(library.Entries.Count, first + StylesPerPage); i++)
                {
                    var entry = library.Entries[i];
                    var slot = i - first;
                    var kids = entry.Recipe.Intent.Audience == "kids";
                    var bpm = entry.Recipe.Music?.Bpm;
                    var card = new Button
                    {
                        Text = $"{entry.Recipe.Title}\r\n{(bpm != null ? bpm.Value.ToString("0") + " BPM" : "")} · {entry.SourceLabel}",
                        Location = new Point(24 + (slot % 5) * 208, 72 + (slot / 5) * 168),
                        Size = new Size(196, 156),
                        FlatStyle = FlatStyle.Flat,
                        ForeColor = Color.White,
                        BackColor = kids ? Color.FromArgb(30, 77, 51) : Color.FromArgb(38, 54, 92),
                        Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                        TabStop = false,
                    };
                    card.FlatAppearance.BorderSize = 0;
                    card.Image = StyleCardImage(entry.Id);
                    card.TextImageRelation = TextImageRelation.ImageAboveText;
                    card.Click += (_, _) => { form.DialogResult = DialogResult.OK; form.Close(); StartPreview(entry); };
                    cards.Add(card);
                    form.Controls.Add(card);
                }
                lblPage.Text = $"Seite {page + 1} von {pageCount}";
                btnPrev.Enabled = page > 0;
                btnNext.Enabled = page < pageCount - 1;
            }
            btnPrev.Click += (_, _) => ShowPage(page - 1);
            btnNext.Click += (_, _) => ShowPage(page + 1);
            ShowPage(0);
            form.FormClosed += (_, _) =>
            {
                foreach (var c in cards) c.Image?.Dispose(); // #28 GDI
            };
            ClickFlash.Attach(form);
            form.ShowDialog(this);
            if (reopen) BeginInvoke(new Action(ShowStylePopup)); // show the new styles
        }

        /// <summary>State must mirror the player's knobs before preview, else Zurück
        /// restores registry defaults instead of the player's values (#18).</summary>
        private void SyncStateFromKnobs()
        {
            var values = new System.Collections.Generic.Dictionary<string, double>
            {
                ["transport.bpm"] = knobBpm.Value,
                ["transport.swing"] = knobSwing.Value,
                ["bass.filter.cutoff"] = knobCutoff.Value,
                ["bass.filter.resonance"] = knobResonance.Value,
                ["bass.drive"] = knobDrive.Value,
                ["bass.accent"] = knobAccent.Value,
                ["bass.slideMs"] = knobSlide.Value,
                ["mixer.bassVolume"] = knobSeqVol.Value,
                ["mixer.drumsVolume"] = knobDrumMasterVol.Value,
                ["mixer.chordsVolume"] = knobChordVol.Value,
                ["mixer.masterVolume"] = knobMasterVol.Value,
            };
            commandHistory.ApplyWithoutUndo(values);
        }

        private void StartPreview(RecipeLibraryEntry entry)
        {
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            previewEntry = entry;
            previewResolved = RecipeResolver.Resolve(entry.Recipe);
            if (previewResolved.Blocked)
            {
                MessageBox.Show(this, "Dieses Rezept ist für Kinder nicht sicher genug und wird nicht gespielt.",
                    entry.Recipe.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            presetBeforePreview = System.Text.Json.JsonSerializer.Serialize(
                CaptureCurrentPreset("Vor Style"), PresetManager.JsonOptions);
            SyncStateFromKnobs();
            enginePatternBefore = synthEngine.Sequencer.ExportPattern(synthEngine.Sequencer.CurrentPatternChoice);
            engineDrumsBefore = synthEngine.Drums.ExportGridFlat();
            engineKitBefore = synthEngine.Drums.Kit;
            engineRootBefore = synthEngine.Sequencer.BaseRootFrequency;

            var plan = recipeApplier.Preview(previewResolved);
            ApplyPlanToEngine(plan);
            previewIsB = true;
            if (!synthEngine.Sequencer.IsRunning) btnSeqPlayStop.PerformClick();

            var subs = previewResolved.Substitutions
                .Select(s => entry.Recipe.Intent.Audience == "kids" ? s.MessageKids : s.MessageBeginner);
            lblPreviewText.Text =
                $"{entry.Recipe.Title}  ({entry.SourceLabel})\r\n{entry.Recipe.Explanation.Summary}\r\n" +
                (subs.Any() ? string.Join(" ", subs) + "\r\n" : "") +
                "Probier: " + string.Join(" · ", entry.Recipe.Explanation.TryNext);
            pnlPreviewCard.Visible = true;
            pnlPreviewCard.BringToFront();
        }

        private void ToggleAB()
        {
            if (previewEntry == null || previewResolved == null) return;
            if (previewIsB)
            {
                recipeApplier.RevertPreview();
                RestoreEngineBefore();
                previewIsB = false;
            }
            else
            {
                var plan = recipeApplier.Preview(previewResolved);
                ApplyPlanToEngine(plan);
                previewIsB = true;
            }
            btnPreviewAB.Text = previewIsB ? "A / B: B" : "A / B: A";
        }

        private void CommitPreviewUi()
        {
            if (presetBeforePreview != null && previewEntry != null)
            {
                var error = styleHistory.Save(presetBeforePreview, previewEntry.Recipe.Title);
                if (error != null) lblStatusBar.Text = "History: " + error;
            }
            if (!previewIsB && previewResolved != null) ToggleAB();
            recipeApplier.CommitPreview();
            pnlPreviewCard.Visible = false;
            previewEntry = null;
        }

        private void RevertPreviewUi()
        {
            recipeApplier.RevertPreview();
            RestoreEngineBefore();
            masterCeilingDb = null;
            ApplyMasterCeiling();
            pnlPreviewCard.Visible = false;
            previewEntry = null;
            previewIsB = false;
        }

        private void ShowStyleHistory()
        {
            var entries = styleHistory.Entries();
            if (entries.Count == 0)
            {
                MessageBox.Show(this, "Noch keine Style-History.", "↶ Style");
                return;
            }
            using var form = new Form
            {
                Text = "↶ Style — zurück zu",
                Size = new Size(420, 80 + entries.Count * 44),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(20, 25, 34),
            };
            for (var i = entries.Count - 1; i >= 0; i--)
            {
                var entry = entries[i];
                var b = new Button
                {
                    Text = $"{entry.Time:HH:mm} · vor {entry.BeforeStyle}",
                    Location = new Point(16, 16 + (entries.Count - 1 - i) * 44),
                    Size = new Size(372, 38), FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White, BackColor = Color.FromArgb(52, 64, 96),
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold), TabStop = false,
                };
                b.Click += (_, _) =>
                {
                    var json = styleHistory.LoadStateJson(entry);
                    if (json != null)
                    {
                        var preset = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(
                            json, PresetManager.JsonOptions);
                        if (preset != null)
                        {
                            var master = knobMasterVol.Value;
                            ApplyPreset(preset);
                            knobMasterVol.Value = master; // D17
                            masterCeilingDb = null;
                            ApplyMasterCeiling();
                        }
                    }
                    form.Close();
                };
                form.Controls.Add(b);
            }
            form.ShowDialog(this);
        }

        private void OwnStart()
        {
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            synthEngine.Sequencer.ClearPattern(synthEngine.Sequencer.CurrentPatternChoice);
            synthEngine.Drums.ImportGridFlat(new bool[64]);
            masterCeilingDb = null;
            ApplyMasterCeiling();
            UpdateAllStepButtons();
        }

        private void RestoreEngineBefore()
        {
            if (enginePatternBefore != null)
                synthEngine.Sequencer.ImportPattern(synthEngine.Sequencer.CurrentPatternChoice, enginePatternBefore);
            if (engineDrumsBefore != null)
                synthEngine.Drums.ImportGridFlat(engineDrumsBefore);
            if (engineKitBefore != null) SetDrumKit(engineKitBefore); // Zurück also restores the kit (D21)
            synthEngine.Sequencer.BaseRootFrequency = engineRootBefore;
            UpdateAllStepButtons();
        }

        private void ApplyPlanToEngine(RecipeApplyPlan plan)
        {
            foreach (var (address, value) in plan.ParameterChanges)
                ApplyParameterToEngine(address, value);
            masterCeilingDb = plan.MasterCeilingDb;
            ApplyMasterCeiling();

            var p = plan.Patterns;
            if (p.RootMidi is { } root)
                synthEngine.Sequencer.BaseRootFrequency = 440.0 * Math.Pow(2, (root - 69) / 12.0);
            if (p.Bass != null)
            {
                var steps = p.Bass.Steps.Select(s => s.Note == null
                    ? SequencerStep.Empty
                    : new SequencerStep(true, s.Note.Value, (float)(s.Gate ?? 0.65), s.Accent, s.Slide)).ToArray();
                synthEngine.Sequencer.ImportPattern(synthEngine.Sequencer.CurrentPatternChoice, steps);
            }
            if (p.Drums != null)
            {
                void Lane(DrumInstrument inst, System.Collections.Generic.IReadOnlyList<double>? lane)
                {
                    if (lane != null)
                        synthEngine.Drums.ImportLane(inst, lane.Select(v => v >= 0.05).ToArray()); // ghost notes stay audible (#18)
                }
                Lane(DrumInstrument.Kick, p.Drums.Kick);
                Lane(DrumInstrument.Snare, p.Drums.Snare);
                Lane(DrumInstrument.HiHat, p.Drums.Hat);
                Lane(DrumInstrument.Clap, p.Drums.Clap);
                if (DrumKits.Find(p.Drums.Kit) is { } kit) SetDrumKit(kit); // suggested kit (D21)
            }
            UpdateAllStepButtons();
        }

        private void ApplyMasterCeiling()
        {
            if (lblMasterCeiling != null)
                lblMasterCeiling.Text = masterCeilingDb != null
                    ? $"Kids-Deckel {masterCeilingDb.Value:0} dB" : "";
            var user = knobMasterVol.Value / 100.0;
            var ceiling = masterCeilingDb is { } db ? Math.Pow(10, db / 20.0) : 1.0;
            synthEngine.Groovebox.MasterVolume = (float)Math.Min(user, ceiling);
        }

        // P1.6 import / save-own (D14: open JSON, no built-in AI needed)
        private void ImportRecipeUi()
        {
            string? json = null;
            using var dlg = new OpenFileDialog { Filter = "Rezept JSON|*.json|Alle Dateien|*.*", Title = "Rezept importieren" };
            try
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (new System.IO.FileInfo(dlg.FileName).Length > 256 * 1024)
                    {
                        MessageBox.Show(this, "Datei zu groß (max. 256 KB).", "Import geht nicht");
                        return;
                    }
                    json = System.IO.File.ReadAllText(dlg.FileName);
                }
                else if (Clipboard.ContainsText() && MessageBox.Show(this,
                    "JSON aus der Zwischenablage importieren?", "Import",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                    json = Clipboard.GetText();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Import geht nicht",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(json)) return;
            RecipeImportResult result;
            try { result = RecipeImport.ImportJson(json, RecipeFolders.Default().OwnFolder, TakenRecipeIds()); }
            catch (Exception ex) { result = new RecipeImportResult(false, null, null, Array.Empty<string>(), new[] { ex.Message }); }
            if (!result.Success)
            {
                MessageBox.Show(this, string.Join("\r\n", result.Errors), "Import geht nicht",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var renamed = result.Warnings.FirstOrDefault(w => w.Contains("gab es schon"));
            if (renamed != null) lblStatusBar.Text = renamed;
            StartPreview(new RecipeLibraryEntry(result.Recipe!, RecipeSource.Own,
                result.FilePath!, result.Warnings, Array.Empty<RecipeSource>()));
        }

        /// <summary>Ids of all styles (shipped, examples, own), so an own recipe never
        /// replaces or hides one of them (#28: auto-number instead).</summary>
        private static System.Collections.Generic.IEnumerable<string> TakenRecipeIds()
        {
            try { return RecipeLibrary.Load(RecipeFolders.Default()).Entries.Select(e => e.Id).ToList(); }
            catch (Exception) { return Array.Empty<string>(); }
        }

        private string PromptText(string label, string initial)
        {
            using var form = new Form { Text = "Eigenes Rezept speichern", Size = new Size(420, 150), StartPosition = FormStartPosition.CenterParent };
            var lbl = new Label { Text = label, Location = new Point(12, 12), AutoSize = true };
            var txt = new TextBox { Text = initial, Location = new Point(12, 40), Size = new Size(380, 24) };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(220, 76), Size = new Size(80, 28) };
            var cancel = new Button { Text = "Abbrechen", DialogResult = DialogResult.Cancel, Location = new Point(312, 76), Size = new Size(80, 28) };
            form.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            return form.ShowDialog(this) == DialogResult.OK ? txt.Text : "";
        }

        private void SaveOwnUi()
        {
            SyncStateFromKnobs(); // #28 save what you hear
            var title = PromptText("Titel für dein Rezept:", "Mein Loop");
            if (string.IsNullOrWhiteSpace(title)) return;
            var explanation = PromptText("Was macht dein Loop? (Erklärung)", "Mein eigener Loop.");
            var enginePattern = synthEngine.Sequencer.ExportPattern(
                synthEngine.Sequencer.CurrentPatternChoice);
            var grid = synthEngine.Drums.ExportGridFlat();
            double[] Lane(int offset) => Enumerable.Range(0, 16)
                .Select(i => grid[offset + i] ? 0.9 : 0.0).ToArray();
            var enginePatterns = new PatternState(
                new RecipeStepLane(true, enginePattern.Select(s => new RecipeStep(
                    s.Active ? s.NoteOffset : null, s.GateLength, s.Accent, s.Slide, 0.8)).ToList()),
                null,
                new RecipeDrums(true, Lane(0), Lane(16), Lane(32), Lane(48), synthEngine.Drums.Kit.Id),
                null,
                (int)Math.Round(69 + 12 * Math.Log2(synthEngine.Sequencer.BaseRootFrequency / 440.0)),
                grooveboxState.Patterns.Scale);
            RecipeImportResult result;
            try
            {
                result = RecipeImport.SaveOwn(title, explanation, grooveboxState,
                    RecipeFolders.Default().OwnFolder, enginePatterns: enginePatterns, takenIds: TakenRecipeIds());
            }
            catch (Exception ex) { result = new RecipeImportResult(false, null, null, Array.Empty<string>(), new[] { ex.Message }); }
            var renamed = result.Warnings.FirstOrDefault(w => w.Contains("gab es schon"));
            MessageBox.Show(this, result.Success
                ? (renamed != null ? renamed + "\r\n" : "") + $"Gespeichert: {result.FilePath}\r\nSteht jetzt im Style-Popup."
                : string.Join("\r\n", result.Errors),
                "Eigenes Rezept", MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}
