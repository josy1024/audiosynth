using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// UI polish (docs/specs/ui-cleanup.md D27, #48): readable units, status history
    /// (click the status bar or F3), and the sound name in the title bar ("AudioSynth — Name •").
    /// </summary>
    public partial class KeyPlayerForm
    {
        private const string AppTitle = "AudioSynth";
        private readonly StatusHistory statusHistory = new();
        private string? lastHoverText;

        private string? soundName;
        private string? cleanSnapshot;      // the sound as it was opened or saved
        private bool cleanPending;          // take the next snapshot as clean (after the UI settled)
        private bool soundChangedForced;    // restored "changed" from the last session

        private void BuildPolish()
        {
            knobCutoff.ValueFormatter = v => Units.Hertz(v);
            foreach (var k in new[] { knobFilterAttack, knobFilterDecay, knobAmpAttack, knobAmpDecay, knobAmpRelease })
                k.ValueFormatter = v => Units.Seconds(v);

            lblStatusBar.Cursor = Cursors.Hand;
            lblStatusBar.TextChanged += (_, _) =>
            {
                if (lblStatusBar.Text != lastHoverText) statusHistory.Add(lblStatusBar.Text, DateTime.Now);
            };
            lblStatusBar.Click += (_, _) => ShowStatusHistory();
            keyTips.SetToolTip(lblStatusBar, Core.UiText.ClickOrF3Last);
            UpdateTitle();
        }

        private void ShowStatusHistory()
        {
            var menu = new ContextMenuStrip { ShowImageMargin = false };
            UiTheme.Apply(menu);
            var entries = statusHistory.Entries;
            if (entries.Count == 0) menu.Items.Add(UiText.NoMessagesYet).Enabled = false;
            foreach (var entry in entries)
            {
                var text = entry.Text.Replace("\r", " ").Replace("\n", " ");
                if (text.Length > 140) text = text[..140] + "…";
                menu.Items.Add($"{entry.Time:HH:mm:ss}  {text}").Enabled = false;
            }
            menu.Closed += (_, _) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(lblStatusBar, new Point(0, lblStatusBar.Height));
        }

        /// <summary>A sound was opened, applied or saved under this name: it is "clean" from now on.</summary>
        private void SetSoundName(string? name)
        {
            soundName = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
            soundChangedForced = false;
            cleanPending = true;
            UpdateTitle();
        }

        private bool SoundChanged => soundChangedForced || (cleanSnapshot != null && lastUndoSnapshot != null && lastUndoSnapshot != cleanSnapshot);

        /// <summary>Called from the undo tick with the current snapshot.</summary>
        private void TrackSoundChanges(string snapshot)
        {
            if (cleanPending || cleanSnapshot == null)
            {
                cleanSnapshot = snapshot;
                cleanPending = false;
            }
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            var title = TitleText(soundName, SoundChanged);
            if (Text != title) Text = title;
        }

        /// <summary>"AudioSynth — Mein Loop 2 •" (• = changed since opened or saved).</summary>
        internal static string TitleText(string? name, bool changed) =>
            string.IsNullOrWhiteSpace(name) ? AppTitle + (changed ? " •" : "")
                                            : $"{AppTitle} — {name}{(changed ? " •" : "")}";
    }
}
