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
        private StyleBass? engineBassBefore;
        private (bool[] Grid, double[]? Levels, bool[] OpenHats)? engineDrumsBefore;
        private double engineRootBefore;
        private string? presetBeforePreview;

        private Button btnStyles = null!;

        private void BuildStyleBar()
        {
            recipeApplier = new RecipeApplier(grooveboxState, parameterWriter);

            // Make room at the top without touching the designer layout.
            foreach (Control c in Controls.Cast<Control>().ToList())
                c.Top += 58;
            ClientSize = new Size(ClientSize.Width, ClientSize.Height + 58);

            pnlStyleBar = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(ClientSize.Width, 54),
                BackColor = UiColors.Panel,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            };
            Controls.Add(pnlStyleBar);
            pnlStyleBar.BringToFront();

            btnStyles = new Button
            {
                Text = "🎵 Styles", Location = new Point(TopBar.Styles, 8), Size = new Size(110, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                BackColor = UiColors.Go,
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold),
            };
            btnStyles.Click += (_, _) => ShowStylePopup();
            keyTips.SetToolTip(btnStyles, UiText.StyleHint(simple: false));
            pnlStyleBar.Controls.Add(btnStyles);

            // D22: one save system in the top bar: Save · Open · Import · Export · ↶ ↷ (D24); Styles is on the right (D119).
            TopBarButton("💾 Save", TopBar.Save, 92, SaveOwnUi, Core.UiText.SaveCompleteSoundAs);
            TopBarButton("📂 Open", TopBar.Open, 92, ShowOpenPopup, Core.UiText.OpenBuiltOrOwn);
            TopBarButton("⬇ Import", TopBar.Import, 92, ImportRecipeUi, Core.UiText.ImportRecipeOrPreset);
            BuildExportButton(TopBarButton("⬆ Export", TopBar.Export, 92, ExportClicked, UiText.ExportTip));

            BuildUndoButtons(TopBar.Undo);

            BuildHelpButton(TopBar.Help); // D98
            BuildPalette(TopBar.Palette); // D103
            btnSettings = TopBarButton(UiText.Settings, TopBar.Settings(simple: false), TopBar.SettingsWidth, OpenSettings, UiText.SettingsTip); // D119

            pnlPreviewCard = new Panel
            {
                // Over the visualizers (top), so the mixer row stays usable during a preview.
                Location = new Point(14, 58 + 6),
                Size = new Size(1003, 100),
                BackColor = UiColors.Adapt(Color.FromArgb(24, 38, 32)),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
            };
            lblPreviewText = new Label
            {
                Location = new Point(12, 6), Size = new Size(pnlPreviewCard.Width - 190, 86),
                ForeColor = UiColors.Text, Font = new Font("Segoe UI", UiFonts.Normal),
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
                ForeColor = Color.White, BackColor = UiColors.Go,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold), TabStop = false,
                Location = new Point(pnlPreviewCard.Width - 166, top),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            b.Click += click;
            pnlPreviewCard.Controls.Add(b);
            return b;
        }

        /// <summary>Style popup with picture cards (Josef, 2026-12-19: no scrolling).
        /// Kids green, beginner blue, own recipes after. Click closes and previews.</summary>
        private void ShowStylePopup()
        {
            RecipeLibrary library;
            try { library = RecipeLibrary.LoadDefault(); }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, UiText.RecipesTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using var form = new Form
            {
                Text = UiText.StylesTitle,
                Size = new Size(1080, 700),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = UiColors.Window,
            };
            var title = new Label
            {
                Text = UiText.StylesTitle, Location = new Point(24, 16), AutoSize = true,
                ForeColor = UiColors.Text, Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold),
            };
            form.Controls.Add(title);
            // D33: right-click or hold = listen in, the popup stays open.
            form.Controls.Add(new Label
            {
                Text = UiText.StylesHint, Location = new Point(560, 30), AutoSize = true,
                ForeColor = UiColors.TextQuiet, Font = new Font("Segoe UI", UiFonts.Button),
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
            var pageCount = StyleBarPanel.PageCount(library.Entries.Count);
            var page = 0;
            var btnPrev = new Button { Text = "◀", Location = new Point(24, 596), Size = new Size(90, 48) };
            var btnNext = new Button { Text = "▶", Location = new Point(950, 596), Size = new Size(90, 48) };
            var lblPage = new Label
            {
                AutoSize = false, Location = new Point(120, 606), Size = new Size(640, 32),
                TextAlign = ContentAlignment.MiddleCenter, ForeColor = UiColors.TextQuiet,
                Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold),
            };
            foreach (var nav in new[] { btnPrev, btnNext })
            {
                nav.FlatStyle = FlatStyle.Flat;
                nav.ForeColor = Color.White;
                nav.BackColor = UiColors.ButtonOff;
                nav.Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold);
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
                BackColor = UiColors.Go, Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold),
            };
            reload.FlatAppearance.BorderSize = 0;
            var reopen = false;
            reload.Click += async (_, _) =>
            {
                if (await ReloadRecipesAsync(reload, form)) { reopen = true; form.Close(); }
            };
            form.Controls.Add(reload);
            form.FormClosed += (_, _) => reloadCts?.Cancel();

            var popupScaled = false; // D67: cards of later pages grow on their own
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
                var (first, count) = StyleBarPanel.PageRange(page, library.Entries.Count);
                for (var i = first; i < first + count; i++)
                {
                    var entry = library.Entries[i];
                    var slot = i - first;
                    var card = new Button
                    {
                        Text = StyleBarPanel.CardText(entry.Recipe.Title, entry.Recipe.Music?.Bpm, entry.SourceLabel),
                        Location = StyleBarPanel.CardLocation(slot),
                        Size = new Size(196, 164),
                        FlatStyle = FlatStyle.Flat,
                        ForeColor = Color.White,
                        BackColor = StyleBarPanel.CardColor(entry.Recipe.Intent.Audience),
                        Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold),
                        TabStop = false,
                    };
                    card.FlatAppearance.BorderSize = 0;
                    card.Image = StyleCardImage(entry.Id);
                    card.ImageAlign = ContentAlignment.TopCenter; // picture on top, both text lines free below it
                    card.TextAlign = ContentAlignment.BottomCenter;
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
                        PickStyle(entry);
                    };
                    keyTips.SetToolTip(card, Core.UiText.ClickChooseRightClick);
                    cards.Add(card);
                    form.Controls.Add(card);
                    if (popupScaled) UiScaler.Apply(card);
                }
                lblPage.Text = StyleBarPanel.PageLabel(page, pageCount);
                btnPrev.Enabled = page > 0;
                btnNext.Enabled = page < pageCount - 1;
            }
            btnPrev.Click += (_, _) => ShowPage(page - 1);
            btnNext.Click += (_, _) => ShowPage(page + 1);
            ShowPage(0);
            UiTheme.Apply(form);
            UiScaler.Apply(form);
            popupScaled = true;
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
            // Every registered setting (#95): what you hear, bypassed amount knobs as 0.
            var values = StyleBarPanel.SnapshotValues(parameterRegistry, ReadParameterFromUi, IsParameterBypassed);
            parameterWriter.Apply(values);
            foreach (var q in loudSound?.Quiet ?? Array.Empty<LoudSound.Setting>()) // LOUD is not saved (D127)
                grooveboxState.Set(q.Address, StyleBarPanel.AmountAddresses.Contains(q.Address) && q.Off ? 0 : q.Value);
        }

        /// <summary>A sound chosen from Styles or Open. ADVANCED shows the preview card (Apply / Back); SIMPLE
        /// applies it at once like ◀ ▶ (D95): the card would cover Play, the kit and the style card.</summary>
        private void PickStyle(RecipeLibraryEntry entry)
        {
            StartPreview(entry);
            if (!simpleMode || !recipeApplier.PreviewActive) return;
            CommitPreviewUi();
            lblStatusBar.Text = $"{entry.Recipe.Title} — ↶ brings back what you had.";
        }

        private void StartPreview(RecipeLibraryEntry entry)
        {
            EndLoud();
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            bypassBeforePreview = null;
            naturalBeforePreview = null;
            previewEntry = entry;
            previewResolved = RecipeResolver.Resolve(entry.Recipe);
            if (previewResolved.Blocked)
            {
                MessageBox.Show(this, UiText.NotSafeForKids,
                    entry.Recipe.Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            soundHold.Hold(CaptureSession()); // #149: saves keep the own sound until Apply
            presetBeforePreview = System.Text.Json.JsonSerializer.Serialize(
                CaptureCurrentPreset("Vor Style"), PresetManager.JsonOptions);
            SyncStateFromKnobs();
            engineBassBefore = StyleBass.Capture(synthEngine.Sequencer);
            engineDrumsBefore = (synthEngine.Drums.ExportGridFlat(), synthEngine.Drums.ExportLevels(), synthEngine.Drums.ExportOpenHats());
            engineKitBefore = synthEngine.Drums.Kit;
            engineHighBefore = (synthEngine.Groovebox.High.Line, synthEngine.Groovebox.High.Settings);
            engineRootBefore = synthEngine.Sequencer.BaseRootFrequency;

            var plan = recipeApplier.Preview(previewResolved);
            ApplyPlanToEngine(plan);
            SwitchStylePartsOn(entry.Recipe); // D58: parts someone switched off come back on
            // D22: an own recipe brings its complete sound (both patterns, subs, envelopes, chords, chain).
            previewFullState = RecipeImport.FullState(entry.Recipe);
            if (previewFullState != null) ApplyFullStateKeepMaster(previewFullState);
            previewIsB = true;
            // Direct call: PerformClick does nothing while the style popup (modal) is open (D33).
            if (!synthEngine.Sequencer.IsRunning) btnSeqPlayStop_Click(this, EventArgs.Empty);

            lblPreviewText.Text = StyleBarPanel.PreviewText(entry.Recipe, entry.SourceLabel, previewResolved.Substitutions);
            pnlPreviewCard.Visible = true;
            pnlPreviewCard.BringToFront();
        }

        private void ToggleAB()
        {
            if (previewEntry == null || previewResolved == null) return;
            EndLoud();
            if (previewIsB)
            {
                recipeApplier.RevertPreview();
                RestoreEngineBefore();
                RestoreStylePartsBefore();
                RestoreOffKnobsBefore();
                if (previewFullState != null) ApplyPresetJsonKeepMaster(presetBeforePreview);
                previewIsB = false;
                soundHold.Release();
            }
            else
            {
                soundHold.Hold(CaptureSession());
                var plan = recipeApplier.Preview(previewResolved);
                ApplyPlanToEngine(plan);
                SwitchStylePartsOn(previewEntry.Recipe);
                if (RecipeImport.FullState(previewEntry.Recipe) is { } sound) ApplyFullStateKeepMaster(sound);
                previewIsB = true;
            }
            btnPreviewAB.Text = StyleBarPanel.AbLabel(previewIsB);
        }

        private void CommitPreviewUi()
        {
            EndLoud();
            if (previewEntry != null) undoHistory.SetNextLabel("Style: " + previewEntry.Recipe.Title); // one ↶ step (D24)
            if (!previewIsB && previewResolved != null) ToggleAB();
            recipeApplier.CommitPreview();
            if (previewEntry != null) SetSoundName(previewEntry.Recipe.Title); // title bar (D27)
            if (previewEntry != null) currentStyleId = previewEntry.Id; // ◀ ▶ in SIMPLE go on from here (D34)
            previewFullState = null;
            bypassBeforePreview = null;
            naturalBeforePreview = null;
            pnlPreviewCard.Visible = false;
            previewEntry = null;
            soundHold.Release();
        }

        private void RevertPreviewUi()
        {
            EndLoud();
            recipeApplier.RevertPreview();
            RestoreEngineBefore();
            RestoreStylePartsBefore();
            if (previewIsB) RestoreOffKnobsBefore(); // on A they are back already
            bypassBeforePreview = null;
            naturalBeforePreview = null;
            if (previewFullState != null) ApplyPresetJsonKeepMaster(presetBeforePreview);
            previewFullState = null;
            pnlPreviewCard.Visible = false;
            previewEntry = null;
            previewIsB = false;
            soundHold.Release();
        }

        private void OwnStart()
        {
            EndLoud();
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            synthEngine.Sequencer.ClearPattern(synthEngine.Sequencer.CurrentPatternChoice);
            synthEngine.Drums.ImportGridFlat(new bool[64]);
            SetHighVox((null, VoxSettings.Default));
            knobNoise.Value = 0; // own start: no weather bed from the last style
            ApplyNoise();
            UpdateAllStepButtons();
        }

        private void RestoreEngineBefore()
        {
            engineBassBefore?.ApplyTo(synthEngine.Sequencer);
            if (engineDrumsBefore is { } drums)
            {
                synthEngine.Drums.ImportGridFlat(drums.Grid);
                synthEngine.Drums.ImportLevels(drums.Levels);
                synthEngine.Drums.ImportOpenHats(drums.OpenHats);
            }
            if (engineKitBefore != null) SetDrumKit(engineKitBefore); // Zurück also restores the kit (D21)
            if (engineHighBefore is { } high) SetHighVox(high);
            synthEngine.Sequencer.BaseRootFrequency = engineRootBefore;
            UpdateAllStepButtons();
        }

        private void ApplyPlanToEngine(RecipeApplyPlan plan)
        {
            foreach (var (address, value) in plan.ParameterChanges)
                ApplyParameterToEngine(address, value);

            var p = plan.Patterns;
            // HIGH Vox (D25): no HIGH controls yet, so a style without a HIGH line also ends one.
            SetHighVox((HighVoxMapping.LineFromRecipe(p.High), HighVoxMapping.SettingsFromRecipe(p.HighVoice, p.Scale)));
            if (p.RootMidi is { } root)
                synthEngine.Sequencer.BaseRootFrequency = StyleBarPanel.MidiToHz(root);
            StyleBass.From(p.Bass, p.BassB)?.ApplyTo(synthEngine.Sequencer); // D133: A and B
            if (p.Drums != null)
            {
                StyleBarPanel.ApplyDrumLanes(synthEngine.Drums, p.Drums);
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

        /// <summary>MASTER knob to the engine. D43 (josy 2026-12-20): no recipe cap on top.</summary>
        private void ApplyMasterVolume() =>
            synthEngine.Groovebox.MasterVolume = knobMasterVol.Value / 100f;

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
                        MessageBox.Show(this, Core.UiText.FileTooLargeMax, "Import failed");
                        return;
                    }
                    json = System.IO.File.ReadAllText(dlg.FileName);
                }
                else if (Clipboard.ContainsText() && MessageBox.Show(this,
                    Core.UiText.ImportJsonFromClipboard, "Import",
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
            try { return RecipeLibrary.LoadDefault().Entries.Select(e => e.Id).ToList(); }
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
            UiScaler.Apply(form);
            form.AcceptButton = ok; form.CancelButton = cancel;
            return form.ShowDialog(this) == DialogResult.OK ? txt.Text : "";
        }

        /// <summary>💾 Save (D22): the complete sound as an own recipe; it appears in 📂 Open → Own.</summary>
        private void SaveOwnUi()
        {
            SyncStateFromKnobs(); // #28 save what you hear
            var title = PromptText(Core.UiText.NameYourSound, "My loop");
            if (string.IsNullOrWhiteSpace(title)) return;
            var explanation = PromptText(Core.UiText.WhatDoesItDo, "My own loop.");
            RecipeImportResult result;
            try
            {
                result = RecipeImport.SaveOwn(title, explanation, grooveboxState,
                    RecipeFolders.Default().OwnFolder, enginePatterns: CurrentEnginePatterns(),
                    takenIds: TakenRecipeIds(), fullState: CaptureCurrentPreset(title), backdrop: CurrentBackdrop(), effect: CurrentEffect());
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
