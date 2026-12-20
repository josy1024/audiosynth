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

            // D22: one save system in the top bar: Styles · Save · Open · Import · Export · ↶ ↷ (D24).
            TopBarButton("💾 Save", 126, 92, SaveOwnUi, "Save the complete sound as an own recipe (📂 Open → Own).");
            TopBarButton("📂 Open", 224, 92, ShowOpenPopup, "Open a built-in or own sound, or start empty.");
            TopBarButton("⬇ Import", 322, 92, ImportRecipeUi, "Import a recipe or preset JSON from a file or the clipboard into Own.");
            TopBarButton("⬆ Export", 420, 92, ExportSoundUi, "Write the current sound as a recipe JSON file to share.");

            lblMasterCeiling = new Label
            {
                Text = "", ForeColor = Color.Orange, AutoSize = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            knobMasterVol.Parent?.Controls.Add(lblMasterCeiling);
            // Right of MASTER in the mixer row (D19 + bottom mixer row).
            lblMasterCeiling.Location = new Point(knobMasterVol.Right + 6, knobMasterVol.Top + 32);
            lblMasterCeiling.BringToFront();

            BuildUndoButtons(518);

            var hint = new Label
            {
                Text = "Click a style = preview. A/B, Apply or Back.",
                ForeColor = Color.FromArgb(159, 179, 200), Location = new Point(612, 18), AutoSize = true,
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
            btnPreviewApply = CardButton(UiText.Apply, 34, (_, _) => CommitPreviewUi());
            btnPreviewBack = CardButton(UiText.Back, 64, (_, _) => RevertPreviewUi());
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
            button.Text = UiText.Cancel;
            try
            {
                var progress = new Progress<(int Done, int Total)>(pr =>
                    button.Text = UiText.CancelProgress(pr.Done, pr.Total));
                var result = await RecipeDownload.ReloadAsync(
                    RecipeFolders.Default().DownloadedFolder, ct: reloadCts.Token, progress: progress);
                MessageBox.Show(owner, result.Error != null
                    ? UiText.DownloadFailed(result.Error)
                    : UiText.Downloaded(result.Downloaded, string.Join(", ", result.Skipped)),
                    UiText.NewRecipesTitle);
                return result.Error == null && result.Downloaded > 0;
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show(owner, UiText.DownloadCancelled, UiText.NewRecipesTitle);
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
                MessageBox.Show(this, ex.Message, UiText.RecipesTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            // D33: right-click or hold = listen in, the popup stays open.
            form.Controls.Add(new Label
            {
                Text = "Rechtsklick oder gedrückt halten = reinhören", Location = new Point(560, 30), AutoSize = true,
                ForeColor = Color.FromArgb(159, 179, 200), Font = new Font("Segoe UI", 11F),
            });
            Button? listening = null;
            var holdTimer = new System.Windows.Forms.Timer { Interval = HoldClick.HoldMs };
            Action? onHold = null;
            holdTimer.Tick += (_, _) => { holdTimer.Stop(); onHold?.Invoke(); };
            form.FormClosed += (_, _) => holdTimer.Dispose();
            void ListenIn(RecipeLibraryEntry entry, Button card)
            {
                if (listening != null && !listening.IsDisposed) listening.FlatAppearance.BorderSize = 0;
                StartPreview(entry);
                if (!recipeApplier.PreviewActive) return; // blocked for kids: StartPreview said why
                listening = card;
                card.FlatAppearance.BorderColor = Color.Gold;
                card.FlatAppearance.BorderSize = 4;
            }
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
                Text = UiText.NewRecipes, Location = new Point(770, 596), Size = new Size(170, 48),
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
                    var hold = new HoldClick();
                    card.MouseDown += (_, e) =>
                    {
                        if (e.Button != MouseButtons.Left) return;
                        hold.Pressed();
                        onHold = () => { if (hold.TimerElapsed()) ListenIn(entry, card); };
                        holdTimer.Stop();
                        holdTimer.Start();
                    };
                    card.MouseUp += (_, e) =>
                    {
                        if (e.Button == MouseButtons.Right) { ListenIn(entry, card); return; }
                        hold.Released();
                        holdTimer.Stop();
                    };
                    card.Click += (_, _) =>
                    {
                        if (hold.SwallowClick()) return; // it was a hold: keep listening, popup stays
                        form.DialogResult = DialogResult.OK;
                        form.Close();
                        StartPreview(entry);
                    };
                    keyTips.SetToolTip(card, "Click = choose · right-click or hold = listen in");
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
                ["fx.reverb.amount"] = knobRoom.IsBypassed ? 0 : knobRoom.Value,
                ["fx.reverb.size"] = knobRoomSize.Value,
                ["fx.reverb.decay"] = knobRoomDecay.Value,
                ["fx.reverb.predelay"] = knobRoomPredelay.Value,
                ["fx.delay.amount"] = knobEcho.IsBypassed ? 0 : knobEcho.Value,
                ["fx.delay.time"] = synthEngine.EchoSixteenths,
                ["bass.fm.amount"] = knobMetal.IsBypassed ? 0 : knobMetal.Value,
                ["bass.fm.ratio"] = synthEngine.BassVoice.MetalRatio,
                ["fx.noise.amount"] = knobNoise.IsBypassed ? 0 : knobNoise.Value,
                ["fx.noise.type"] = (double)noiseType,
                ["fx.noise.filterHz"] = noiseFilterHz,
                ["fx.noise.movement"] = noiseMovement,
                ["fx.noise.volumeDb"] = noiseVolumeDb,
                [DefaultParameters.BassWaveform] = comboBoxWaveType.SelectedItem is WaveType w ? (double)w : (double)WaveType.Saw,
                [DefaultParameters.BassSubMix] = knobSub1Mix.Value,
                [DefaultParameters.BassAmpAttack] = knobAmpAttack.Value,
                [DefaultParameters.BassAmpDecay] = knobAmpDecay.Value,
                [DefaultParameters.BassAmpSustain] = knobAmpSustain.Value,
                [DefaultParameters.BassAmpRelease] = knobAmpRelease.Value,
                [DefaultParameters.BassFilterAttack] = knobFilterAttack.Value,
                [DefaultParameters.BassFilterDecay] = knobFilterDecay.Value,
                [DefaultParameters.BassFilterSustain] = knobFilterSustain.Value,
                [DefaultParameters.BassEnvDepth] = knobEnvMod.Value,
                [DefaultParameters.ChordsProgression] = Math.Max(0, cboChordProg.SelectedIndex),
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
                MessageBox.Show(this, UiText.NotSafeForKids,
                    entry.Recipe.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            presetBeforePreview = System.Text.Json.JsonSerializer.Serialize(
                CaptureCurrentPreset("Vor Style"), PresetManager.JsonOptions);
            SyncStateFromKnobs();
            enginePatternBefore = synthEngine.Sequencer.ExportPattern(synthEngine.Sequencer.CurrentPatternChoice);
            engineDrumsBefore = synthEngine.Drums.ExportGridFlat();
            engineKitBefore = synthEngine.Drums.Kit;
            engineHighBefore = (synthEngine.Groovebox.High.Line, synthEngine.Groovebox.High.Settings);
            engineRootBefore = synthEngine.Sequencer.BaseRootFrequency;

            var plan = recipeApplier.Preview(previewResolved);
            ApplyPlanToEngine(plan);
            // D22: an own recipe brings its complete sound (both patterns, subs, envelopes, chords, chain).
            previewFullState = RecipeImport.FullState(entry.Recipe);
            if (previewFullState != null) ApplyFullStateKeepMaster(previewFullState);
            previewIsB = true;
            // Direct call: PerformClick does nothing while the style popup (modal) is open (D33).
            if (!synthEngine.Sequencer.IsRunning) btnSeqPlayStop_Click(this, EventArgs.Empty);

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
                if (previewFullState != null) ApplyPresetJsonKeepMaster(presetBeforePreview);
                previewIsB = false;
            }
            else
            {
                var plan = recipeApplier.Preview(previewResolved);
                ApplyPlanToEngine(plan);
                if (RecipeImport.FullState(previewEntry.Recipe) is { } sound) ApplyFullStateKeepMaster(sound);
                previewIsB = true;
            }
            btnPreviewAB.Text = previewIsB ? "A / B: B" : "A / B: A";
        }

        private void CommitPreviewUi()
        {
            if (previewEntry != null) undoHistory.SetNextLabel("Style: " + previewEntry.Recipe.Title); // one ↶ step (D24)
            if (!previewIsB && previewResolved != null) ToggleAB();
            recipeApplier.CommitPreview();
            if (previewEntry != null) SetSoundName(previewEntry.Recipe.Title); // title bar (D27)
            if (previewEntry != null) currentStyleId = previewEntry.Id; // ◀ ▶ in SIMPLE go on from here (D34)
            previewFullState = null;
            pnlPreviewCard.Visible = false;
            previewEntry = null;
        }

        private void RevertPreviewUi()
        {
            recipeApplier.RevertPreview();
            RestoreEngineBefore();
            if (previewFullState != null) ApplyPresetJsonKeepMaster(presetBeforePreview);
            previewFullState = null;
            masterCeilingDb = null;
            ApplyMasterCeiling();
            pnlPreviewCard.Visible = false;
            previewEntry = null;
            previewIsB = false;
        }

        private void OwnStart()
        {
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            synthEngine.Sequencer.ClearPattern(synthEngine.Sequencer.CurrentPatternChoice);
            synthEngine.Drums.ImportGridFlat(new bool[64]);
            SetHighVox((null, VoxSettings.Default));
            knobNoise.Value = 0; // own start: no weather bed from the last style
            ApplyNoise();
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
            if (engineHighBefore is { } high) SetHighVox(high);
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
            // HIGH Vox (D25): no HIGH controls yet, so a style without a HIGH line also ends one.
            SetHighVox((HighVoxMapping.LineFromRecipe(p.High), HighVoxMapping.SettingsFromRecipe(p.HighVoice, p.Scale)));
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

        private (HighStep[]? Line, VoxSettings Settings)? engineHighBefore;

        private void SetHighVox((HighStep[]? Line, VoxSettings Settings) high)
        {
            synthEngine.Groovebox.High.Settings = high.Settings;
            synthEngine.Groovebox.High.Line = high.Line;
            SyncVoxKnobs();
            if (isHighTrack) UpdateAllStepButtons();
            if (high.Line == null) synthEngine.Groovebox.High.ReleaseAll();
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

        // P1.6 import / save-own (D14: open JSON, no built-in AI needed); D23: old preset files too.
        private void ImportRecipeUi()
        {
            string? json = null;
            using var dlg = new OpenFileDialog
            {
                Filter = "Sound recipe or preset (*.json)|*.json|All files|*.*",
                Title = "Import a sound",
            };
            try
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    if (new System.IO.FileInfo(dlg.FileName).Length > RecipeLibrary.MaxFileBytes)
                    {
                        MessageBox.Show(this, "File too large (max. 256 KB).", "Import failed");
                        return;
                    }
                    json = System.IO.File.ReadAllText(dlg.FileName);
                }
                else if (Clipboard.ContainsText() && MessageBox.Show(this,
                    "Import the JSON from the clipboard?", "Import",
                    MessageBoxButtons.YesNo) == DialogResult.Yes)
                    json = Clipboard.GetText();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Import failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(json)) return;
            RecipeImportResult result;
            try { result = RecipeImport.ImportJson(json, RecipeFolders.Default().OwnFolder, TakenRecipeIds()); }
            catch (Exception ex) { result = new RecipeImportResult(false, null, null, Array.Empty<string>(), new[] { ex.Message }); }
            if (!result.Success)
            {
                MessageBox.Show(this, string.Join("\r\n", result.Errors), "Import failed",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var renamed = result.Warnings.FirstOrDefault(w => w.Contains(UiText.AlreadyExistedMarker));
            lblStatusBar.Text = renamed ?? $"Imported \"{result.Recipe!.Title}\": now in 📂 Open → Own.";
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
            using var form = new Form { Text = "AudioSynth", Size = new Size(420, 150), StartPosition = FormStartPosition.CenterParent };
            var lbl = new Label { Text = label, Location = new Point(12, 12), AutoSize = true };
            var txt = new TextBox { Text = initial, Location = new Point(12, 40), Size = new Size(380, 24) };
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(220, 76), Size = new Size(80, 28) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(312, 76), Size = new Size(80, 28) };
            form.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
            form.AcceptButton = ok; form.CancelButton = cancel;
            return form.ShowDialog(this) == DialogResult.OK ? txt.Text : "";
        }

        /// <summary>💾 Save (D22): the complete sound as an own recipe; it appears in 📂 Open → Own.</summary>
        private void SaveOwnUi()
        {
            SyncStateFromKnobs(); // #28 save what you hear
            var title = PromptText("Name of your sound:", "My loop");
            if (string.IsNullOrWhiteSpace(title)) return;
            var explanation = PromptText("What does it do? (short explanation)", "My own loop.");
            RecipeImportResult result;
            try
            {
                result = RecipeImport.SaveOwn(title, explanation, grooveboxState,
                    RecipeFolders.Default().OwnFolder, enginePatterns: CurrentEnginePatterns(),
                    takenIds: TakenRecipeIds(), fullState: CaptureCurrentPreset(title));
            }
            catch (Exception ex) { result = new RecipeImportResult(false, null, null, Array.Empty<string>(), new[] { ex.Message }); }
            var renamed = result.Warnings.FirstOrDefault(w => w.Contains(UiText.AlreadyExistedMarker));
            if (result.Success)
            {
                lblStatusBar.Text = (renamed != null ? renamed + " " : "") + $"Saved \"{result.Recipe!.Title}\": in 📂 Open → Own.";
                SetSoundName(result.Recipe!.Title);
            }
            else
                MessageBox.Show(this, string.Join("\r\n", result.Errors), "Not saved",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
