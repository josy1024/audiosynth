using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// The <c>&gt;_</c> palette in the window (docs/specs/command-palette.md, stage 1): Ctrl+K or the button, only in
    /// ADVANCED. A jump shows where a control is and never changes a value (D104).
    /// </summary>
    public partial class KeyPlayerForm
    {
        private const int JumpFrameMs = 2000;
        private Button btnPalette = null!;
        private CommandPalette? palette;
        private IReadOnlyList<PaletteEntry>? paletteEntries;
        private IReadOnlyList<SettingEntry>? settingEntries;
        private readonly RecentJumps recentJumps = new();
        private ClickFlash.RingWindow? jumpFrame;
        private readonly System.Windows.Forms.Timer jumpFrameTimer = new() { Interval = JumpFrameMs };

        private void BuildPalette(int x)
        {
            btnPalette = TopBarButton(UiText.PaletteButton, x, 48, TogglePalette, UiText.PaletteTip);
            jumpFrameTimer.Tick += (_, _) => HideJumpFrame();
            LocationChanged += (_, _) => HideJumpFrame();
            SizeChanged += (_, _) => HideJumpFrame();
            Scroll += (_, _) => HideJumpFrame();
            FormClosed += (_, _) => { jumpFrameTimer.Dispose(); jumpFrame?.Dispose(); };
        }

        private void TogglePalette()
        {
            if (palette != null) { palette.Close(); return; }
            if (learnRun != null) return; // D100: only the step's controls work
            if (simpleMode) { lblStatusBar.Text = UiText.PaletteOnlyAdvanced; return; }
            HideJumpFrame();
            LetGoOfAllKeys();
            palette = new CommandPalette(PaletteLines);
            palette.FormClosed += (_, _) => palette = null;
            var area = RectangleToScreen(ClientRectangle);
            palette.Location = new Point(area.X + (area.Width - palette.Width) / 2, area.Y + UiScaler.Px(58));
            palette.Show(this);
        }

        /// <summary>The key-up of a held key would go to the palette: notes end now, and a held loop or drum
        /// key is let go without its tap or its "hold = clear".</summary>
        private void LetGoOfAllKeys()
        {
            foreach (var key in heldKeys.Where(keyMap.ContainsKey))
                synthEngine.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = key, ReleaseDelayMs = KeyReleaseDelayMs });
            heldKeys.Clear();
            foreach (var hold in new[] { bassSwitch, micSwitch, drumSwitch })
            {
                hold.HoldTimer.Stop();
                if (hold.State.IsDown) hold.State.Up();
            }
        }

        // ---------------- finding ----------------

        private IReadOnlyList<PaletteEntry> PaletteEntries =>
            paletteEntries ??= PaletteControls.Build(parameterRegistry, name => KnobNamed(name).Title)
                .Concat(SettingsSearch.Entries(SettingEntries)).ToList();

        private IReadOnlyList<SettingEntry> SettingEntries => settingEntries ??= ReadSettingEntries();

        private IReadOnlyList<SettingEntry> ReadSettingEntries()
        {
            string? json = null;
            try { json = File.ReadAllText(settingsPaths.DescriptorFile); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* no settings in the list then */ }
            return SettingsSearch.Read(json);
        }

        private IReadOnlyList<PaletteLine> PaletteLines(string text)
        {
            var found = string.IsNullOrWhiteSpace(text)
                ? recentJumps.Ids.Select(id => PaletteEntries.First(e => JumpKey(e) == id))
                : PaletteSearch.Find(PaletteEntries, text);
            JsonNode? values = null;
            return found.Select(e =>
            {
                if (SettingEntries.FirstOrDefault(s => s.Id == e.Id) is { } setting)
                {
                    values ??= JsonSerializer.SerializeToNode(settings);
                    return new PaletteLine(e.Label, UiText.PalettePlaceSettings(setting.SectionLabel), SettingsSearch.ValueText(setting, values),
                        () => { recentJumps.Add(JumpKey(e)); _ = OpenSettingsAsync(setting); });
                }
                var control = PaletteControl(e.Id);
                return new PaletteLine(e.Label, PlaceName(control), ValueOf(control), () => JumpTo(e));
            }).ToList();
        }

        /// <summary>Two entries may lead to the same control (chord sound and rhythm).</summary>
        private static string JumpKey(PaletteEntry entry) => entry.Id + "|" + entry.Label;

        private Control PaletteControl(string id) => id.StartsWith("lane:", StringComparison.Ordinal)
            ? laneButtons[int.Parse(id.AsSpan(5))]
            : (Control)(typeof(KeyPlayerForm).GetField(id, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(this)
                ?? throw new InvalidOperationException($"no control {id}"));

        /// <summary>The name the search uses for a control, also read by screen readers (D117).</summary>
        private string? ControlLabel(Control control) =>
            PaletteEntries.FirstOrDefault(e => SettingEntries.All(s => s.Id != e.Id) && PaletteControl(e.Id) == control)?.Label;

        private string PlaceName(Control control)
        {
            if (pnlVox.Contains(control)) return UiText.PalettePlaceHigh;
            if (pnlRoomDetails.Contains(control)) return UiText.PalettePlaceRoom;
            for (var c = control.Parent; c != null; c = c.Parent)
                if (c is GroupBox box)
                    return box == grpSynth ? UiText.PalettePlaceBass : box.Text.Replace("&&", "&");
            return "";
        }

        private static string ValueOf(Control control) => control switch
        {
            KnobControl knob => knob.ValueText,
            ComboBox box => box.Text,
            CheckBox check => check.Checked ? UiText.PaletteOn : UiText.PaletteOff,
            _ => "",
        };

        // ---------------- jumping ----------------

        private void JumpTo(PaletteEntry entry)
        {
            recentJumps.Add(JumpKey(entry));
            var control = PaletteControl(entry.Id);
            string where = PlaceName(control);
            OpenPlaceOf(control);
            lblStatusBar.Text = UiText.PaletteJumped(entry.Label, where);
            if (!control.Visible && pnlVox.Contains(control)) // VOWEL and ATTACK rest while the E-Piano plays
            {
                control = btnHighVox;
                lblStatusBar.Text = UiText.PaletteNeedsVox(entry.Label);
            }
            ScrollControlIntoView(control);
            ShowJumpFrame(control);
        }

        /// <summary>Shows the box, track or panel the control is in. Changes the view, never a value.</summary>
        private void OpenPlaceOf(Control control)
        {
            bool lane = Array.IndexOf(laneButtons, control) >= 0;
            if (pnlVox.Contains(control)) { if (!pnlVox.Visible) SelectTrack(high: true); }
            else if ((grpSynth.Contains(control) && pnlVox.Visible) || (lane && isDrumStepMode)) SelectTrack(high: false);
            if (pnlRoomDetails.Contains(control))
            {
                ScrollControlIntoView(knobRoom); // the panel opens under it
                ShowRoomDetails();
                roomLeaveTimer.Stop(); // the mouse is not there yet; HideJumpFrame starts it again
            }
            else HideRoomDetails(); // still open from the jump before, it would cover five controls
        }

        private void ShowJumpFrame(Control control)
        {
            Update();
            jumpFrame ??= new ClickFlash.RingWindow(LearnOverlay.FrameColor, UiScaler.Px(4));
            jumpFrame.ShowRing(this, ClickFlash.RingBounds(control.RectangleToScreen(control.ClientRectangle), UiScaler.Px(4)));
            jumpFrameTimer.Stop();
            jumpFrameTimer.Start();
        }

        private void HideJumpFrame()
        {
            jumpFrameTimer.Stop();
            jumpFrame?.Hide();
            if (pnlRoomDetails != null && pnlRoomDetails.Visible) roomLeaveTimer.Start();
        }
    }
}
