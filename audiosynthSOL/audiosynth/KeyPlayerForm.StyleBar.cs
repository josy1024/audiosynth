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

            var collapse = new Button
            {
                Text = "Styles ▾", Location = new Point(8, 12), Size = new Size(76, 30),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
            };
            collapse.Click += (_, _) =>
            {
                var show = pnlStyleBar.Height > 30;
                pnlStyleBar.Height = show ? 28 : 54;
                collapse.Text = show ? "Styles ▸" : "Styles ▾";
            };
            pnlStyleBar.Controls.Add(collapse);

            var empty = new Button
            {
                Text = "✎ Eigenes", Location = new Point(88, 8), Size = new Size(84, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            empty.Click += (_, _) => OwnStart();
            pnlStyleBar.Controls.Add(empty);

            var import = new Button
            {
                Text = "⬇ Import", Location = new Point(176, 8), Size = new Size(84, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            import.Click += (_, _) => ImportRecipeUi();
            pnlStyleBar.Controls.Add(import);
            var save = new Button
            {
                Text = "💾 Eigenes", Location = new Point(266, 8), Size = new Size(92, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            };
            save.Click += (_, _) => SaveOwnUi();
            pnlStyleBar.Controls.Add(save);

            try
            {
                var library = RecipeLibrary.Load(RecipeFolders.Default());
                var x = 364;
                foreach (var entry in library.Entries)
                {
                    var e = entry;
                    var kids = e.Recipe.Intent.Audience == "kids";
                    var b = new Button
                    {
                        Text = e.Recipe.Title,
                        Location = new Point(x, 8),
                        Size = new Size(Math.Max(74, e.Recipe.Title.Length * 7 + 16), 38),
                        FlatStyle = FlatStyle.Flat,
                        ForeColor = Color.White,
                        BackColor = kids ? Color.FromArgb(38, 92, 64) : Color.FromArgb(52, 64, 96),
                        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                        TabStop = false,
                    };
                    b.Click += (_, _) => StartPreview(e);
                    pnlStyleBar.Controls.Add(b);
                    x += b.Width + 6;
                }
                if (library.Entries.Count == 0)
                    pnlStyleBar.Controls.Add(new Label
                    {
                        Text = "Keine Rezepte gefunden: " + string.Join(" ", library.Notes),
                        ForeColor = Color.Orange, Location = new Point(364, 16), AutoSize = true,
                    });
            }
            catch (Exception ex)
            {
                pnlStyleBar.Controls.Add(new Label
                {
                    Text = "Rezepte konnten nicht geladen werden: " + ex.Message,
                    ForeColor = Color.Orange, Location = new Point(364, 16), AutoSize = true,
                });
            }

            pnlPreviewCard = new Panel
            {
                Location = new Point(14, ClientSize.Height - 128),
                Size = new Size(ClientSize.Width - 28, 114),
                BackColor = Color.FromArgb(24, 38, 32),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            };
            lblPreviewText = new Label
            {
                Location = new Point(12, 8), Size = new Size(pnlPreviewCard.Width - 190, 98),
                ForeColor = Color.White, Font = new Font("Segoe UI", 9.5F),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            };
            pnlPreviewCard.Controls.Add(lblPreviewText);
            btnPreviewAB = CardButton("A / B", 8, (_, _) => ToggleAB());
            btnPreviewApply = CardButton("Übernehmen", 42, (_, _) => CommitPreviewUi());
            btnPreviewBack = CardButton("Zurück", 76, (_, _) => RevertPreviewUi());
            Controls.Add(pnlPreviewCard);
        }

        private Button CardButton(string text, int top, EventHandler click)
        {
            var b = new Button
            {
                Text = text, Size = new Size(150, 30), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), TabStop = false,
                Location = new Point(pnlPreviewCard.Width - 166, top),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            b.Click += click;
            pnlPreviewCard.Controls.Add(b);
            return b;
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
            enginePatternBefore = synthEngine.Sequencer.ExportPattern(synthEngine.Sequencer.CurrentPatternChoice);
            engineDrumsBefore = synthEngine.Drums.ExportGridFlat();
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
                        synthEngine.Drums.ImportLane(inst, lane.Select(v => v >= 0.25).ToArray());
                }
                Lane(DrumInstrument.Kick, p.Drums.Kick);
                Lane(DrumInstrument.Snare, p.Drums.Snare);
                Lane(DrumInstrument.HiHat, p.Drums.Hat);
                Lane(DrumInstrument.Clap, p.Drums.Clap);
            }
            UpdateAllStepButtons();
        }

        private void ApplyMasterCeiling()
        {
            var user = knobMasterVol.Value / 100.0;
            var ceiling = masterCeilingDb is { } db ? Math.Pow(10, db / 20.0) : 1.0;
            synthEngine.Groovebox.MasterVolume = (float)Math.Min(user, ceiling);
        }

        // P1.6 import / save-own (D14: open JSON, no built-in AI needed)
        private void ImportRecipeUi()
        {
            string? json = null;
            using var dlg = new OpenFileDialog { Filter = "Rezept JSON|*.json|Alle Dateien|*.*", Title = "Rezept importieren (Abbrechen = JSON aus Zwischenablage)" };
            if (dlg.ShowDialog(this) == DialogResult.OK)
                json = System.IO.File.ReadAllText(dlg.FileName);
            else if (Clipboard.ContainsText())
                json = Clipboard.GetText();
            if (string.IsNullOrWhiteSpace(json)) return;
            var result = RecipeImport.ImportJson(json, RecipeFolders.Default().OwnFolder);
            if (!result.Success)
            {
                MessageBox.Show(this, string.Join("\r\n", result.Errors), "Import geht nicht",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            StartPreview(new RecipeLibraryEntry(result.Recipe!, RecipeSource.Own,
                result.FilePath!, result.Warnings, Array.Empty<RecipeSource>()));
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
            var title = PromptText("Titel für dein Rezept:", "Mein Loop");
            if (string.IsNullOrWhiteSpace(title)) return;
            var explanation = PromptText("Was macht dein Loop? (Erklärung)", "Mein eigener Loop.");
            var result = RecipeImport.SaveOwn(title, explanation, grooveboxState,
                RecipeFolders.Default().OwnFolder);
            MessageBox.Show(this, result.Success
                ? $"Gespeichert: {result.FilePath}\r\nNach Neustart steht es in der Style-Leiste."
                : string.Join("\r\n", result.Errors),
                "Eigenes Rezept", MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }
}
