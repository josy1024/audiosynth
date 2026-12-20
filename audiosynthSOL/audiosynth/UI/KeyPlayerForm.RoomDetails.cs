using System;
using System.Drawing;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>
    /// ROOM details on hover (D37, josy 2026-12-20): resting the mouse on ROOM for about 0.5 s
    /// opens a small panel next to it with SIZE, DECAY, MIX and PRE-DELAY. MIX is the ROOM knob
    /// itself (both move together). The panel closes when the mouse leaves ROOM and the panel.
    /// The values are part of the sound: saved, in the session and in undo (preset snapshot).
    /// </summary>
    public partial class KeyPlayerForm
    {
        public const int RoomHoverMs = 500;
        private Panel pnlRoomDetails = null!;
        private KnobControl knobRoomSize = null!;
        private KnobControl knobRoomDecay = null!;
        private KnobControl knobRoomMix = null!;
        private KnobControl knobRoomPredelay = null!;
        private System.Windows.Forms.Timer roomHoverTimer = null!;
        private System.Windows.Forms.Timer roomLeaveTimer = null!;
        private bool syncingRoomMix;

        private void BuildRoomDetails()
        {
            pnlRoomDetails = new Panel
            {
                Size = new Size(4 * 68 + 12, 92), Visible = false,
                BackColor = Color.FromArgb(236, 240, 246), BorderStyle = BorderStyle.FixedSingle,
            };
            KnobControl Mini(string title, int slot, float min, float max, float value, string format, string tip)
            {
                var k = new KnobControl
                {
                    Location = new Point(6 + slot * 68, 4), Size = new Size(66, 80),
                    Minimum = min, Maximum = max, Value = value, DefaultValue = value, Title = title,
                    ValueFormat = format, ArcColor = UiColors.Fx, Description = tip,
                };
                pnlRoomDetails.Controls.Add(k);
                return k;
            }
            knobRoomSize = Mini("SIZE", 0, 0f, 100f, (float)Core.Reverb.DefaultSize, "{0:F0}%", "Room size: small room … big hall.");
            knobRoomDecay = Mini("DECAY", 1, 0f, 100f, (float)Core.Reverb.DefaultDecay, "{0:F0}%", "How long the room rings.");
            knobRoomMix = Mini("MIX", 2, 0f, 100f, knobRoom.Value, "{0:F0}%", "How much room you hear (the ROOM knob).");
            knobRoomPredelay = Mini("PRE-DLY", 3, 0f, (float)Core.Reverb.MaxPredelayMs, 0f, "{0:F0} ms", "A short gap before the room starts.");
            knobRoomSize.ValueChanged += (_, _) => ApplyRoomDetails();
            knobRoomDecay.ValueChanged += (_, _) => ApplyRoomDetails();
            knobRoomPredelay.ValueChanged += (_, _) => ApplyRoomDetails();
            knobRoomMix.ValueChanged += (_, _) =>
            {
                if (syncingRoomMix) return;
                syncingRoomMix = true;
                if (knobRoomMix.Value > 0) knobRoom.IsBypassed = false;
                knobRoom.Value = knobRoomMix.Value;
                syncingRoomMix = false;
            };
            knobRoom.ValueChanged += (_, _) =>
            {
                if (syncingRoomMix) return;
                syncingRoomMix = true;
                knobRoomMix.Value = knobRoom.Value;
                syncingRoomMix = false;
            };
            Controls.Add(pnlRoomDetails);

            roomHoverTimer = new System.Windows.Forms.Timer { Interval = RoomHoverMs };
            roomHoverTimer.Tick += (_, _) => { roomHoverTimer.Stop(); ShowRoomDetails(); };
            roomLeaveTimer = new System.Windows.Forms.Timer { Interval = 150 };
            roomLeaveTimer.Tick += (_, _) => { if (!MouseOverRoom() && MouseButtons == MouseButtons.None) HideRoomDetails(); };
            knobRoom.MouseEnter += (_, _) => { if (!pnlRoomDetails.Visible && !simpleMode) roomHoverTimer.Start(); };
            knobRoom.MouseLeave += (_, _) => roomHoverTimer.Stop();
            knobRoom.MouseDown += (_, _) => roomHoverTimer.Stop(); // turning ROOM is not hovering
            FormClosed += (_, _) => { roomHoverTimer.Dispose(); roomLeaveTimer.Dispose(); };
        }

        private void ShowRoomDetails()
        {
            // Right under ROOM, over the chord line and the ECHO row; inside the window.
            var at = PointToClient(knobRoom.Parent!.PointToScreen(new Point(knobRoom.Left, knobRoom.Bottom)));
            at.X = Math.Clamp(at.X, 4, ClientSize.Width - pnlRoomDetails.Width - 4);
            pnlRoomDetails.Location = at;
            pnlRoomDetails.Visible = true;
            pnlRoomDetails.BringToFront();
            roomLeaveTimer.Start();
        }

        private void HideRoomDetails()
        {
            roomLeaveTimer.Stop();
            pnlRoomDetails.Visible = false;
        }

        private bool MouseOverRoom()
        {
            var p = MousePosition;
            return knobRoom.RectangleToScreen(knobRoom.ClientRectangle).Contains(p)
                || pnlRoomDetails.RectangleToScreen(pnlRoomDetails.ClientRectangle).Contains(p);
        }

        private void ApplyRoomDetails() =>
            synthEngine.SetRoomDetails(knobRoomSize.Value, knobRoomDecay.Value, knobRoomPredelay.Value);
    }
}
