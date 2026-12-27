using System;
using System.Drawing;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// One undo for every change (docs/specs/ui-cleanup.md D24, #46): ↶ ↷ in the top bar, Ctrl+Z / Ctrl+Y
    /// (also Ctrl+Shift+Z), right-click ↶ for the list of steps. Whole-state steps from
    /// <see cref="UndoHistory"/>; while a loop records, ↶ takes back its last pass as before.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private readonly UndoHistory undoHistory = new();
        private readonly System.Windows.Forms.Timer undoTimer = new() { Interval = 200 };
        private Button btnUndo = null!;
        private Button btnRedo = null!;
        private string? lastUndoSnapshot;

        private void BuildUndoButtons(int x)
        {
            btnUndo = TopBarButton("↶", x, 44, GlobalUndo, Core.UiText.UndoTip);
            btnRedo = TopBarButton("↷", x + 48, 44, GlobalRedo, "Redo (Ctrl+Y)");
            btnUndo.Font = btnRedo.Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold);
            btnUndo.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) ShowUndoList(); };
            UpdateUndoButtons();
        }

        /// <summary>After the start restore: the restored sound is the start, not a step.</summary>
        private void StartUndo()
        {
            undoTimer.Tick += (_, _) => UndoTick();
            UndoTick();
            undoTimer.Start();
        }

        private void StopUndo()
        {
            undoTimer.Stop();
            undoTimer.Dispose();
        }

        private string UndoSnapshot() => CurrentSoundJson("Session");

        /// <summary>A loop that is recording owns ↶ for its passes (loop pedal behaviour).</summary>
        private bool LoopIsRecording =>
            synthEngine.Groovebox.BassLoop.IsRecording || synthEngine.Groovebox.HighLoop.IsRecording || synthEngine.Groovebox.CurrentMicLoop.IsRecording;

        private void UndoTick()
        {
            string snapshot;
            try { snapshot = UndoSnapshot(); }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or NotSupportedException)
            {
                return;
            }
            bool suspended = soundHold.Active || synthEngine.Groovebox.BassLoop.IsRecording || synthEngine.Groovebox.HighLoop.IsRecording;
            undoHistory.Observe(snapshot, DateTime.Now, suspended);
            UpdateUndoButtons();
            if (learnRun != null) return; // the learning sound is not the own one: no • in the title
            lastUndoSnapshot = snapshot;
            TrackSoundChanges(snapshot); // title bar • (D27)
        }

        private void UpdateUndoButtons()
        {
            if (btnUndo == null) return;
            if (learnRun != null)
            {
                btnUndo.Enabled = true;
                btnRedo.Enabled = false;
                keyTips.SetToolTip(btnUndo, UiText.LearnUndoTip);
                return;
            }
            var steps = undoHistory.Steps;
            btnUndo.Enabled = steps.Count > 0 || LoopIsRecording;
            btnRedo.Enabled = undoHistory.CanRedo;
            keyTips.SetToolTip(btnUndo, steps.Count > 0
                ? $"Undo: {steps[0].Label} (Ctrl+Z). Right-click: list of steps."
                : Core.UiText.NothingToUndo);
        }

        private void GlobalUndo()
        {
            if (learnRun != null) { ResetLearnControls(); return; }
            if (LoopIsRecording)
            {
                UndoLastLoop(); // the last pass of the running loop
                return;
            }
            EndLoud();
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            ApplyUndoResult(undoHistory.Undo(UndoSnapshot(), DateTime.Now), "Undo");
        }

        private void GlobalRedo()
        {
            if (recipeApplier.PreviewActive || learnRun != null) return;
            EndLoud();
            ApplyUndoResult(undoHistory.Redo(UndoSnapshot(), DateTime.Now), "Redo");
        }

        private void ApplyUndoResult(UndoHistory.Result? result, string verb)
        {
            if (result == null)
            {
                lblStatusBar.Text = $"Nothing to {verb.ToLowerInvariant()}.";
                UpdateUndoButtons();
                return;
            }
            if (result.Snapshot != null)
            {
                var preset = JsonSerializer.Deserialize<GrooveboxPreset>(result.Snapshot, PresetManager.JsonOptions);
                if (preset != null)
                {
                    ApplyPreset(preset);
                    UpdateAllStepButtons();
                }
                undoHistory.AdoptCurrent(UndoSnapshot());
            }
            lblStatusBar.Text = $"{verb}: {result.Label}";
            UpdateUndoButtons();
        }

        private void ShowUndoList()
        {
            var steps = undoHistory.Steps;
            if (steps.Count == 0 || learnRun != null) return;
            var menu = new ContextMenuStrip { ShowImageMargin = false };
            UiTheme.Apply(menu);
            for (int i = 0; i < Math.Min(steps.Count, 30); i++)
            {
                var count = i + 1;
                var item = menu.Items.Add($"{steps[i].Time:HH:mm:ss}  {steps[i].Label}");
                item.Click += (_, _) =>
                {
                    EndLoud();
                    if (recipeApplier.PreviewActive) RevertPreviewUi();
                    ApplyUndoResult(undoHistory.UndoSteps(count, UndoSnapshot(), DateTime.Now),
                        count == 1 ? "Undo" : $"Undo {count} steps");
                };
            }
            menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(btnUndo, new Point(0, btnUndo.Height));
        }

        /// <summary>A mic loop pass or clear: ↶ takes it back, ↷ cannot bring the audio back (D24).</summary>
        private void RecordMicLoopStep(string label, LoopCommand command)
        {
            undoHistory.RecordAction(label, () =>
                synthEngine.Groovebox.Enqueue(new LoopCommand { Kind = LoopCommandKind.Undo, Target = LoopTarget.MicLoop, UndoOf = command }),
                DateTime.Now);
            UpdateUndoButtons();
        }
    }
}
