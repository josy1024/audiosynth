using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>
    /// Professional rotary knob control for synthesizer parameters:
    /// - Left or right button + drag up/down, or the scroll wheel, to adjust
    /// - Right-click without moving toggles BYPASS (effect off / on) when <see cref="CanBypass"/> is set
    /// - Displays title, value, and tooltip description
    /// </summary>
    public partial class KnobControl : UserControl
    {
        private float minimum = 0f;
        private float maximum = 100f;
        private float currentValue = 50f;
        private float defaultValue = 50f;

        private string title = "KNOB";
        private string valueFormat = "{0:F0}";
        private string description = "";

        private bool isBypassed = false;
        private bool isDragging = false;
        private int lastMouseY = 0;

        /// <summary>Setting Mouse:InvertKnobs (josy 2026-12-19, default on): drag down and
        /// wheel down turn every knob up. One switch for all knobs.</summary>
        public static bool InvertDirection { get; set; } // set from the settings at start (default on)
        private float rawDragValue = 50f;

        public event EventHandler? ValueChanged;
        public event EventHandler? BypassChanged;
        public event EventHandler<string>? DescriptionHovered;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float Minimum
        {
            get => minimum;
            set { minimum = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float Maximum
        {
            get => maximum;
            set { maximum = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float Value
        {
            get => currentValue;
            set
            {
                float clamped = Math.Clamp(value, minimum, maximum);
                if (Math.Abs(clamped - currentValue) > 0.0001f)
                {
                    currentValue = clamped;
                    Invalidate();
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                    DescriptionHovered?.Invoke(this, BuildStatusText());
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float DefaultValue
        {
            get => defaultValue;
            set => defaultValue = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Title
        {
            get => title;
            set { title = value; AccessibleName = value; Invalidate(); }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ValueFormat
        {
            get => valueFormat;
            set { valueFormat = value; Invalidate(); }
        }

        /// <summary>Readable units (D27), e.g. <c>Core.Units.Seconds</c>; wins over <see cref="ValueFormat"/>.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<float, string>? ValueFormatter
        {
            get => valueFormatter;
            set { valueFormatter = value; Invalidate(); }
        }
        private Func<float, string>? valueFormatter;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Description
        {
            get => description;
            set => description = value ?? string.Empty;
        }

        /// <summary>
        /// Knob has a clear "effect off" meaning (e.g. sub mix, cutoff, a drum volume).
        /// Only then does right-click bypass it. Envelope times and pitches have no bypass;
        /// MASTER bypass = mute everything (josy 2026-12-19).
        /// </summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool CanBypass { get; set; } = false;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsBypassed
        {
            get => isBypassed;
            set
            {
                if (value && !CanBypass) return;
                if (isBypassed != value)
                {
                    isBypassed = value;
                    Invalidate();
                    BypassChanged?.Invoke(this, EventArgs.Empty);
                    DescriptionHovered?.Invoke(this, BuildStatusText());
                }
            }
        }

        /// <summary>An effect amount set in code (a style, Back). A value switches the knob on. 0 leaves a knob
        /// that is off as it is: it is silent already, and right-click brings its own value back (#221).</summary>
        public void SetAmount(double amount)
        {
            if (amount > 0) IsBypassed = false;
            if (!IsBypassed) Value = (float)amount;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool SnapToInteger { get; set; } = false;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color ArcColor { get; set; } = Color.FromArgb(245, 145, 45);

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color KnobColor { get; set; } = Color.FromArgb(32, 36, 44);

        public KnobControl()
        {
            InitializeComponent();
            DoubleBuffered = true;
            Size = new Size(76, 88);
            AccessibleRole = AccessibleRole.Slider;
        }

        protected override AccessibleObject CreateAccessibilityInstance() => new KnobAccessibility(this);

        /// <summary>A screen reader reads the title and the value as shown.</summary>
        private sealed class KnobAccessibility(KnobControl knob) : ControlAccessibleObject(knob)
        {
            public override string? Value { get => knob.ValueText; set { } }
        }

        private string FormatValueText()
        {
            if (valueFormatter != null) return valueFormatter(currentValue);
            if (SnapToInteger && Math.Abs(currentValue - MathF.Round(currentValue)) > 0.01f)
            {
                return string.Format("{0:+0.0;-0.0;0.0} st", currentValue);
            }
            try { return string.Format(valueFormat, currentValue); }
            catch { return currentValue.ToString("F1"); }
        }

        /// <summary>The value as the knob shows it, or "off" when it is right-clicked off.</summary>
        internal string ValueText => isBypassed ? Core.UiText.PaletteOff : FormatValueText();

        private string BuildStatusText()
        {
            // D27: a bypassed knob still shows (and changes) its value; it applies when switched on.
            string val = isBypassed ? $"{FormatValueText()} ({Core.UiText.BypassNote})" : FormatValueText();
            return string.IsNullOrEmpty(description)
                ? $"{title}: {val}"
                : $"{title}: {val} — {description}";
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            DescriptionHovered?.Invoke(this, BuildStatusText());
        }

        /// <summary>Pixels the mouse must move with the right button down before it counts as a drag (not a bypass click).</summary>
        private const int RightDragThreshold = 4;
        private MouseButtons dragButton = MouseButtons.None;
        private int dragStartY;
        private bool rightDragMoved;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;

            // Left or right button + move up/down changes the value.
            // A right click without moving toggles bypass (on release), only for knobs that have one.
            isDragging = true;
            dragButton = e.Button;
            dragStartY = e.Y;
            rightDragMoved = false;
            lastMouseY = e.Y;
            rawDragValue = currentValue;
            Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != dragButton) return;
            bool wasRight = dragButton == MouseButtons.Right;
            isDragging = false;
            dragButton = MouseButtons.None;
            Capture = false;
            if (wasRight && !rightDragMoved && CanBypass) IsBypassed = !IsBypassed;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!isDragging) return;

            if (dragButton == MouseButtons.Right && !rightDragMoved)
            {
                if (Math.Abs(e.Y - dragStartY) < RightDragThreshold) return;
                rightDragMoved = true;
                lastMouseY = dragStartY;
            }

            int deltaY = lastMouseY - e.Y; // D27: turning works while bypassed too
            if (InvertDirection) deltaY = -deltaY;
            lastMouseY = e.Y;

            if (deltaY != 0)
            {
                bool fineMode = (ModifierKeys & (Keys.Shift | Keys.Control)) != 0;
                float range = maximum - minimum;
                // #23: further sideways = finer (1x at edge, 0.1x at 200 px)
                double side = Math.Max(0, Math.Abs(e.X - Width / 2.0) - Width / 2.0);
                double delta = Core.DragMath.DragStep(range, deltaY, side, fineMode);
                rawDragValue = Math.Clamp(rawDragValue + (float)delta, minimum, maximum);

                Value = (SnapToInteger && !fineMode && side < 1)
                    ? MathF.Round(rawDragValue)
                    : rawDragValue;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Nudge(e.Delta);
        }

        /// <summary>
        /// One mouse-wheel move (positive = up). The form routes the wheel here when the pointer is over the knob,
        /// even if another control has the keyboard focus.
        /// </summary>
        public void Nudge(int wheelDelta)
        {
            if (wheelDelta == 0) return;
            bool fineMode = (ModifierKeys & (Keys.Shift | Keys.Control)) != 0;
            int dir = wheelDelta > 0 ? 1 : -1;
            if (InvertDirection) dir = -dir;

            if (SnapToInteger)
            {
                float step = fineMode ? 0.1f : 1.0f;
                float next = currentValue + dir * step;
                Value = fineMode ? next : MathF.Round(next);
            }
            else
            {
                float range = maximum - minimum;
                float step = (range / (fineMode ? 200.0f : 40.0f)) * dir;
                Value += step;
            }
            rawDragValue = currentValue;
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            Value = defaultValue;
        }

        private static Color Dim(Color c) => UiColors.Light
            ? Color.FromArgb(c.R / 3 + 130, c.G / 3 + 130, c.B / 3 + 130)
            : Color.FromArgb(c.R / 3 + 40, c.G / 3 + 40, c.B / 3 + 40);

        /// <summary>Click feedback on a knob (#76, josy's example): its dial ring lights up green
        /// and fades out, instead of the frame <see cref="ClickFlash"/> draws around other controls.</summary>
        public static readonly Color FlashColor = Color.FromArgb(60, 220, 90);
        public const int FlashMs = 240;
        private const int FlashTickMs = 15;
        private float flashLevel;
        private System.Windows.Forms.Timer? flashTimer;

        /// <summary>1 right after a click, fading to 0 over <see cref="FlashMs"/>.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float FlashLevel => flashLevel;

        public void FlashRing()
        {
            flashLevel = 1f;
            Invalidate();
            if (flashTimer == null)
            {
                flashTimer = new System.Windows.Forms.Timer { Interval = FlashTickMs };
                flashTimer.Tick += (_, _) => AdvanceFlash(FlashTickMs);
            }
            flashTimer.Start();
        }

        /// <summary>One fade step (the timer calls it; tests call it directly).</summary>
        public void AdvanceFlash(int elapsedMs)
        {
            flashLevel = Math.Max(0f, flashLevel - elapsedMs / (float)FlashMs);
            if (flashLevel <= 0f) flashTimer?.Stop();
            Invalidate();
        }

        /// <summary>Where the flash ring is drawn: just outside the value arc.</summary>
        public static RectangleF FlashRingBounds(RectangleF arcRect) => RectangleF.Inflate(arcRect, 3.5f, 3.5f);

        private void DisposeFlash() { flashTimer?.Dispose(); flashTimer = null; }

        /// <summary>D81: the title ends above the ring (it used to run about 4 px into it).</summary>
        internal const float TitleTop = -1f, DialTop = 18f, RingGap = 4f;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var design = UiScaler.BeginPaint(g, Size); // D67: draw at 100 %, the transform grows it
            int w = design.Width;
            int h = design.Height;
            if (w <= 0 || h <= 0) return;

            // 1. Draw Title Text
            Color titleColor = isBypassed ? UiColors.TextQuiet : UiColors.Text;
            using (var titleBrush = new SolidBrush(titleColor))
            using (var titleFont = UiScaler.PaintFont("Segoe UI", UiFonts.Small, FontStyle.Bold))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(title, titleFont, titleBrush, w * 0.5f, TitleTop, sf);
            }

            // Knob Geometry
            float knobDiameter = Math.Min(w - 18, 42);
            float knobX = (w - knobDiameter) * 0.5f;
            float knobY = DialTop;

            const float startAngle = 135f;
            const float totalSweep = 270f;
            float fraction = (maximum > minimum) ? (currentValue - minimum) / (maximum - minimum) : 0f;
            fraction = Math.Clamp(fraction, 0f, 1f);
            float currentSweep = totalSweep * fraction;

            var arcRect = new RectangleF(knobX - RingGap, knobY - RingGap, knobDiameter + 2 * RingGap, knobDiameter + 2 * RingGap);

            // 2. Background Track Arc
            using (var trackPen = new Pen(UiColors.Border, 3.0f))
            {
                trackPen.StartCap = LineCap.Round;
                trackPen.EndCap = LineCap.Round;
                g.DrawArc(trackPen, arcRect, startAngle, totalSweep);
            }

            // 3. Active arc; bypassed = the same arc, dimmed (D27)
            if (currentSweep > 1f)
            {
                using (var activePen = new Pen(isBypassed ? Dim(ArcColor) : ArcColor, 3.2f))
                {
                    activePen.StartCap = LineCap.Round;
                    activePen.EndCap = LineCap.Round;
                    g.DrawArc(activePen, arcRect, startAngle, currentSweep);
                }
            }

            // 3b. Click flash (#76): the ring around the dial lights up and fades
            if (flashLevel > 0f)
            {
                var ring = FlashRingBounds(arcRect);
                int alpha = (int)(255 * Math.Clamp(flashLevel, 0f, 1f));
                using (var glow = new Pen(Color.FromArgb(alpha / 3, FlashColor), 7f))
                    g.DrawEllipse(glow, ring);
                using (var flashPen = new Pen(Color.FromArgb(alpha, FlashColor), 3f))
                    g.DrawEllipse(flashPen, ring);
            }

            // 4. Center Knob Cap
            var knobRect = new RectangleF(knobX, knobY, knobDiameter, knobDiameter);
            Color topGrad = isBypassed ? Color.FromArgb(38, 40, 46) : Color.FromArgb(50, 56, 68);
            Color btmGrad = isBypassed ? Color.FromArgb(24, 25, 29) : Color.FromArgb(22, 25, 32);

            using (var knobBrush = new LinearGradientBrush(knobRect, topGrad, btmGrad, LinearGradientMode.ForwardDiagonal))
            {
                g.FillEllipse(knobBrush, knobRect);
            }

            Color borderCol = isBypassed ? Color.FromArgb(60, 64, 72) : Color.FromArgb(75, 85, 100);
            using (var borderPen = new Pen(borderCol, 1f))
            {
                g.DrawEllipse(borderPen, knobRect);
            }

            // 5. Indicator Line pointing at current angle (or slash when bypassed)
            float angleDeg = startAngle + currentSweep;
            float angleRad = angleDeg * (float)Math.PI / 180f;

            float centerX = knobX + knobDiameter * 0.5f;
            float centerY = knobY + knobDiameter * 0.5f;

            {
                float innerRadius = knobDiameter * 0.15f;
                float outerRadius = knobDiameter * 0.44f;

                float p1X = centerX + innerRadius * (float)Math.Cos(angleRad);
                float p1Y = centerY + innerRadius * (float)Math.Sin(angleRad);
                float p2X = centerX + outerRadius * (float)Math.Cos(angleRad);
                float p2Y = centerY + outerRadius * (float)Math.Sin(angleRad);

                using (var ptrPen = new Pen(isBypassed ? Color.FromArgb(120, 125, 135) : Color.White, 2.0f))
                {
                    ptrPen.StartCap = LineCap.Round;
                    ptrPen.EndCap = LineCap.Round;
                    g.DrawLine(ptrPen, p1X, p1Y, p2X, p2Y);
                }
            }

            // 5b. OFF dot (D27): a red dot at the top right of the knob, "OFF" low in the cap
            if (isBypassed)
            {
                var dot = new RectangleF(knobX + knobDiameter - 5, knobY - 5, 9, 9);
                using (var dotBrush = new SolidBrush(Color.FromArgb(220, 60, 60)))
                    g.FillEllipse(dotBrush, dot);
                using (var offBrush = new SolidBrush(Color.FromArgb(225, 85, 85)))
                using (var offFont = UiScaler.PaintFont("Segoe UI", UiFonts.Small, FontStyle.Bold))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("OFF", offFont, offBrush, centerX, centerY + knobDiameter * 0.24f, sf);
                }
            }

            // 6. Value text at bottom (dimmed when bypassed: the value stays visible)
            string valText = FormatValueText();

            Color valColor = isBypassed ? UiColors.TextQuiet : UiColors.Text;
            using (var valBrush = new SolidBrush(valColor))
            using (var valFont = UiScaler.PaintFont("Segoe UI", UiFonts.Small, FontStyle.Bold))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(valText, valFont, valBrush, w * 0.5f, h - 16, sf);
            }
        }
    }
}
