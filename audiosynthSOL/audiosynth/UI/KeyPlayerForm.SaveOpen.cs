using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// One save system (docs/specs/ui-cleanup.md D22, D23, #45): 💾 Save and ⬆ Export write an own
    /// recipe that carries the complete sound; 📂 Open lists the built-in sounds and every own recipe;
    /// ⬇ Import also takes old preset files. The bottom preset row and Save/Restore State are gone.
    /// </summary>
    public partial class KeyPlayerForm
    {
        /// <summary>Complete sound of the own recipe in preview (D22), or null for a plain recipe.</summary>
        private GrooveboxPreset? previewFullState;

        private Button TopBarButton(string text, int x, int width, Action onClick, string tip)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, 8), Size = new Size(width, 38),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold),
            };
            b.Click += (_, _) => onClick();
            keyTips.SetToolTip(b, tip);
            pnlStyleBar.Controls.Add(b);
            return b;
        }

        /// <summary>Apply a complete sound but keep the player's master volume (D17).</summary>
        private void ApplyFullStateKeepMaster(GrooveboxPreset sound)
        {
            var master = knobMasterVol.Value;
            ApplyPreset(sound);
            knobMasterVol.Value = master;
            ApplyMasterVolume();
        }

        private void ApplyPresetJsonKeepMaster(string? json)
        {
            if (json == null) return;
            var preset = JsonSerializer.Deserialize<GrooveboxPreset>(json, PresetManager.JsonOptions);
            if (preset != null) ApplyFullStateKeepMaster(preset);
        }

        private string CurrentSoundJson(string name) =>
            JsonSerializer.Serialize(CaptureCurrentPreset(name), PresetManager.JsonOptions);

        /// <summary>The HIGH line the engine plays (D25), as a recipe lane; null when there is none.</summary>
        private RecipeStepLane? EngineHighLane()
        {
            var line = synthEngine.Groovebox.High.Line;
            if (line == null) return null;
            return new RecipeStepLane(true, line.Select(s => new RecipeStep(
                s.Active ? s.NoteOffset : null, s.Gate, false, false, s.Velocity)).ToList());
        }

        /// <summary>What the engine plays now, as recipe lanes (#28: save what you hear).</summary>
        private PatternState CurrentEnginePatterns()
        {
            var enginePattern = synthEngine.Sequencer.ExportPattern(synthEngine.Sequencer.CurrentPatternChoice);
            var grid = synthEngine.Drums.ExportGridFlat();
            var levels = synthEngine.Drums.ExportLevels();
            double[] Lane(int offset) => Enumerable.Range(0, 16).Select(i => !grid[offset + i] ? 0.0 : levels?[offset + i] ?? 1.0).ToArray();
            return new PatternState(
                new RecipeStepLane(true, enginePattern.Select(s => new RecipeStep(
                    s.Active ? s.NoteOffset : null, s.GateLength, s.Accent, s.Slide, 0.8)).ToList()),
                EngineHighLane(),
                new RecipeDrums(true, Lane(0), Lane(16), Lane(32), Lane(48), synthEngine.Drums.Kit.Id),
                null,
                (int)Math.Round(69 + 12 * Math.Log2(synthEngine.Sequencer.BaseRootFrequency / 440.0)),
                grooveboxState.Patterns.Scale);
        }

        // ── 📂 Open ─────────────────────────────────────────────────────────────

        private const int FactorySoundCount = 4;

        private void ShowOpenPopup()
        {
            RecipeLibrary library;
            try { library = RecipeLibrary.LoadDefault(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                lblStatusBar.Text = $"Own sounds cannot be read: {ex.Message}";
                return;
            }
            var own = library.Entries.Where(e => e.Source == RecipeSource.Own).ToList();

            using var form = new Form
            {
                Text = "📂 Open a sound",
                ClientSize = new Size(760, 520),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
                BackColor = UiColors.Window,
            };

            Label Heading(string text, int x) => new()
            {
                Text = text, Location = new Point(x, 14), AutoSize = true, ForeColor = UiColors.Text,
                Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold),
            };
            Button Item(string text, Color back) => new()
            {
                Text = text, Size = new Size(330, 40), FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = back, Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold), TabStop = false,
                TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 0, 6),
            };
            FlowLayoutPanel Column(int x) => new()
            {
                Location = new Point(x, 52), Size = new Size(356, 400), FlowDirection = FlowDirection.TopDown,
                WrapContents = false, AutoScroll = true,
            };

            form.Controls.Add(Heading("Built-in", 20));
            form.Controls.Add(Heading($"Own ({own.Count})", 392));
            var builtIn = Column(20);
            var ownList = Column(392);
            form.Controls.Add(builtIn);
            form.Controls.Add(ownList);

            var empty = Item(Core.UiText.EmptyStartFresh, UiColors.Adapt(Color.FromArgb(70, 70, 82)));
            empty.Click += (_, _) => { form.Close(); OpenEmpty(); };
            builtIn.Controls.Add(empty);
            for (int i = 0; i < FactorySoundCount; i++)
            {
                var index = i;
                var b = Item(PresetManager.GetFactoryPreset(i).Name, Color.FromArgb(38, 54, 92));
                b.Click += (_, _) => { form.Close(); OpenBuiltIn(index); };
                builtIn.Controls.Add(b);
            }

            if (own.Count == 0)
                ownList.Controls.Add(new Label
                {
                    Text = Core.UiText.NothingSavedYetSave,
                    AutoSize = true, ForeColor = UiColors.TextQuiet, Font = new Font("Segoe UI", UiFonts.Normal),
                });
            foreach (var entry in own)
            {
                var b = Item(entry.Recipe.Title, Color.FromArgb(30, 77, 51));
                b.Click += (_, _) => { form.Close(); PickStyle(entry); };
                ownList.Controls.Add(b);
            }

            var folder = new Button
            {
                Text = "📁 Open folder", Location = new Point(392, 466), Size = new Size(160, 40),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = UiColors.ButtonOff,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold), TabStop = false,
            };
            folder.Click += (_, _) => OpenOwnFolder();
            form.Controls.Add(folder);
            var close = new Button
            {
                Text = "Close", Location = new Point(620, 466), Size = new Size(120, 40), DialogResult = DialogResult.Cancel,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = UiColors.ButtonOff,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold), TabStop = false,
            };
            form.Controls.Add(close);
            form.CancelButton = close;
            UiTheme.Apply(form);
            UiScaler.Apply(form);
            ClickFlash.Attach(form);
            form.ShowDialog(this);
        }

        /// <summary>Name the ↶ step that Open makes (D24).</summary>
        private void SaveHistoryBefore(string what) => undoHistory.SetNextLabel(what);

        private void OpenBuiltIn(int index)
        {
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            var sound = PresetManager.GetFactoryPreset(index);
            SaveHistoryBefore("Open: " + sound.Name);
            ApplyFullStateKeepMaster(sound);
            lblStatusBar.Text = $"Opened: {sound.Name}";
            SetSoundName(sound.Name);
        }

        private void OpenEmpty()
        {
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            SaveHistoryBefore("Empty");
            OwnStart();
            lblStatusBar.Text = Core.UiText.EmptyPatternDrumsCleared;
            SetSoundName(null);
        }

        private void OpenOwnFolder()
        {
            var folder = RecipeFolders.Default().OwnFolder;
            try
            {
                Directory.CreateDirectory(folder);
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
            {
                lblStatusBar.Text = $"Folder cannot be opened: {ex.Message} ({folder})";
            }
        }

        // ── ⬆ Export ────────────────────────────────────────────────────────────

        private void ExportSoundUi()
        {
            SyncStateFromKnobs();
            var title = PromptText(Core.UiText.NameSound, "My sound");
            if (string.IsNullOrWhiteSpace(title)) return;
            using var dlg = new SaveFileDialog
            {
                Title = "Export sound",
                Filter = "Sound recipe (*.json)|*.json",
                FileName = RecipeImport.Slugify(title) + ".json",
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var json = RecipeImport.BuildOwnJson(title, Core.UiText.ExportedFromAudiosynth, grooveboxState,
                    enginePatterns: CurrentEnginePatterns(), fullState: CaptureCurrentPreset(title), backdrop: CurrentBackdrop(), effect: CurrentEffect());
                PresetManager.WriteAtomic(dlg.FileName, json);
                lblStatusBar.Text = $"Exported: {dlg.FileName}";
                SetSoundName(title);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                lblStatusBar.Text = $"Not exported: {ex.Message}";
            }
        }
    }
}
