using System;
using System.Drawing;

namespace audiosynth.Core
{
    /// <summary>What the big SIMPLE grid edits (D44): the bass line or one drum.</summary>
    public enum SimpleTrack { Bass, Kick, Snare, Hat, Clap }

    /// <summary>Pictures at the slider ends (D47).</summary>
    public enum SimplePicture { Snail, Rabbit, Moon, Sun, SpeakerSmall, SpeakerBig, StarSmall, StarsBig }

    /// <summary>
    /// The SIMPLE view logic (#95, moved out of KeyPlayerForm.Simple.cs): the big step grid
    /// (bits, playhead, when to redraw, look), the slider values that follow the knobs and the
    /// MUTE label. Window-free, so tested; the window keeps the controls and the refresh timer.
    /// </summary>
    public static class SimplePanel
    {
        public const int StepCount = 16;

        public static readonly Color PlayheadColor = Color.FromArgb(80, 255, 120);
        public static Color InactiveColor => UiColors.Adapt(Color.FromArgb(42, 48, 60));
        public static readonly Color MutedColor = Color.FromArgb(225, 85, 85);

        /// <summary>The 16 on/off steps as one number, so a redraw check is one compare.</summary>
        public static int StepBits(Func<int, bool> isActive)
        {
            int bits = 0;
            for (int i = 0; i < StepCount; i++)
                if (isActive(i)) bits |= 1 << i;
            return bits;
        }

        public static bool IsActive(int bits, int index) => (bits & (1 << index)) != 0;

        /// <summary>The playhead step while the loop runs, −1 when stopped.</summary>
        public static int Playhead(bool running, int activeStep) => running ? activeStep : -1;

        /// <summary>Redraw only when a step or the playhead changed (or forced).</summary>
        public static bool NeedsRedraw(bool force, int bits, int playhead, int drawnBits, int drawnPlayhead) =>
            force || bits != drawnBits || playhead != drawnPlayhead;

        /// <summary>A step that is off but starts a beat (1, 5, 9, 13) is a little lighter (D44).</summary>
        public static Color InactiveBeatColor => UiColors.Adapt(Color.FromArgb(58, 66, 84));

        /// <summary>One big step: lime with black text under the playhead (like the main grid), the
        /// picked track's colour when on, lighter grey on a beat.</summary>
        public static (Color back, Color fore, string text) StepLook(bool active, bool playhead, SimpleTrack track, int index) => (
            playhead ? PlayheadColor : active ? TrackColor(track) : IsBeat(index) ? InactiveBeatColor : InactiveColor,
            playhead ? Color.Black : UiColors.TextOn(active ? TrackColor(track) : InactiveColor),
            active ? "●" : "○");

        // ---------------- bouncing steps (D50) ----------------

        /// <summary>How long a played step glows after the playhead left it.</summary>
        public const double GlowMs = 150;

        /// <summary>The glow after <paramref name="elapsedMs"/>: 1 right after the hit, 0 after <see cref="GlowMs"/>.</summary>
        public static double Glow(double elapsedMs) => Math.Clamp(1 - elapsedMs / GlowMs, 0, 1);

        /// <summary>An "on" step that glows: its colour lifted toward white, and a white border fading out.</summary>
        public static (Color back, Color border) GlowLook(Color back, Color border, double glow) =>
            (Blend(back, Color.White, 0.45 * glow), Blend(border, Color.White, glow));

        public static Color Blend(Color a, Color b, double t)
        {
            t = Math.Clamp(t, 0, 1);
            int Mix(int x, int y) => (int)Math.Round(x + (y - x) * t);
            return Color.FromArgb(Mix(a.R, b.R), Mix(a.G, b.G), Mix(a.B, b.B));
        }

        /// <summary>The playhead just left an "on" step: that step starts to glow (it was lime while the playhead sat on it).</summary>
        public static bool StartsGlow(bool running, int playhead, int previousPlayhead, int bits) =>
            running && previousPlayhead >= 0 && playhead != previousPlayhead && IsActive(bits, previousPlayhead);

        // ---------------- grid layout and beats (D44) ----------------

        public const int StepSize = 104;
        public const int GridLeft = 40;
        public const int StepPitch = 116;
        /// <summary>Extra space between beat 1 and 2 (and 3 and 4), so the beats read as groups.</summary>
        public const int BeatGap = 28;
        public static readonly int[] RowTops = { 198, 330 };
        public const int BeatLabelAbove = 22;

        /// <summary>Top-left of big step <paramref name="index"/>: two rows of eight, two beats per row.</summary>
        public static Point StepLocation(int index)
        {
            int col = index % 8;
            return new(GridLeft + col * StepPitch + (col >= 4 ? BeatGap : 0), RowTops[index / 8]);
        }

        /// <summary>Steps 1, 5, 9 and 13 (index 0, 4, 8, 12) start a beat.</summary>
        public static bool IsBeat(int index) => index % 4 == 0;

        /// <summary>1 · 2 · 3 · 4 for the beat a step belongs to.</summary>
        public static int BeatNumber(int index) => index / 4 + 1;

        /// <summary>Where the beat number sits: above the first step of its beat.</summary>
        public static Point BeatLabelLocation(int beat)
        {
            var first = StepLocation((beat - 1) * 4);
            return new(first.X, first.Y - BeatLabelAbove);
        }

        // ---------------- tracks (D44) ----------------

        public static readonly SimpleTrack[] Tracks = { SimpleTrack.Bass, SimpleTrack.Kick, SimpleTrack.Snare, SimpleTrack.Hat, SimpleTrack.Clap };

        /// <summary>The English word under the picture (D26, josy 2026-12-20).</summary>
        public static string TrackName(SimpleTrack track) => track switch
        {
            SimpleTrack.Bass => "Bass",
            SimpleTrack.Kick => "Kick",
            SimpleTrack.Snare => "Snare",
            SimpleTrack.Hat => "Hat",
            _ => "Clap",
        };

        /// <summary>One colour per track, used for its tab and its "on" steps.</summary>
        public static Color TrackColor(SimpleTrack track) => track switch
        {
            SimpleTrack.Bass => Color.FromArgb(214, 120, 30),   // orange, like BASS in ADVANCED
            SimpleTrack.Kick => Color.FromArgb(200, 62, 62),    // red
            SimpleTrack.Snare => Color.FromArgb(52, 118, 200),  // blue
            SimpleTrack.Hat => Color.FromArgb(186, 150, 20),    // gold
            _ => Color.FromArgb(190, 72, 130),                  // pink
        };

        /// <summary>The drum a track plays; null for the bass.</summary>
        public static DrumInstrument? Drum(SimpleTrack track) => track switch
        {
            SimpleTrack.Kick => DrumInstrument.Kick,
            SimpleTrack.Snare => DrumInstrument.Snare,
            SimpleTrack.Hat => DrumInstrument.HiHat,
            SimpleTrack.Clap => DrumInstrument.Clap,
            _ => null,
        };

        /// <summary>Clicking a step on plays it once (D44). Drums always; the bass only while stopped,
        /// so the one bass voice never cuts the running loop (you hear the step on the next pass).</summary>
        public static bool PlaysOnClick(bool turnedOn, SimpleTrack track, bool running) =>
            turnedOn && (track != SimpleTrack.Bass || !running);

        // ---------------- D59 sound on click, D60 Music / Drums switches ----------------

        /// <summary>How long a click preview of the bass sounds before its note off.</summary>
        public const int PreviewNoteMs = 220;

        /// <summary>A track picture plays its sound (D59): drums always, the whale only while stopped.</summary>
        public static bool TabPlaysOnClick(SimpleTrack track, bool running) => track != SimpleTrack.Bass || !running;

        /// <summary>The track row (D60): Music | Bass | Drums | Kick | Snare | Hat | Clap | Surprise.</summary>
        public const int MusicSlot = 0, DrumsSlot = 2, SurpriseSlot = 7, TrackRowTop = 106, TrackRowHeight = 64;
        private const int SwitchWidth = 104, TabWidth = 136, SurpriseWidth = 160, RowGap = 10;

        public static int TabSlot(SimpleTrack track) => track switch
        {
            SimpleTrack.Bass => 1,
            SimpleTrack.Kick => 3,
            SimpleTrack.Snare => 4,
            SimpleTrack.Hat => 5,
            _ => 6,
        };

        public static Rectangle TrackRowSlot(int slot)
        {
            int Width(int s) => s is MusicSlot or DrumsSlot ? SwitchWidth : s == SurpriseSlot ? SurpriseWidth : TabWidth;
            int x = GridLeft;
            for (int s = 0; s < slot; s++) x += Width(s) + RowGap;
            return new Rectangle(x, TrackRowTop, Width(slot), TrackRowHeight);
        }

        public static string SwitchText(bool music) => music ? "Music" : "Drums";

        // ---------------- D62 – D64: kids always hear something ----------------

        /// <summary>D63: switching Music or Drums on puts their volumes here.</summary>
        public const float SwitchOnVolume = 100f;

        /// <summary>D64: SIMPLE lifts MASTER to at least this.</summary>
        public const float KidsMinMaster = 30f;

        public static float KidsMaster(float master) => Math.Max(master, KidsMinMaster);

        /// <summary>D62: the mic loop button, below LOUD, beside the second step row.</summary>
        public static readonly Rectangle MicLoopBounds = new(1004, 334, 166, 100);

        /// <summary>D70, D121: while the mic loop plays, the tile splits into + On top, New and Clear,
        /// side by side inside <see cref="MicLoopBounds"/> (the window itself does not grow).</summary>
        public static readonly Rectangle MicOnTopBounds = new(1004, 334, 62, 100);
        public static readonly Rectangle MicNewBounds = new(1070, 334, 48, 100);
        public static readonly Rectangle MicClearBounds = new(1122, 334, 48, 100);

        public const string MicOnTopText = "+ On top";
        public const string MicNewText = "New";
        public const string MicClearText = "Clear";

        /// <summary>The split shows only while playing; every other state is the one tile (D69, D70).</summary>
        public static bool MicTileSplit(LoopState state) => state == LoopState.Playing;

        /// <summary>D74: KARAOKE top row right, same right edge as the mic tile;
        /// the style card gets narrower for it (it was 742 wide, ending at 1170).</summary>
        public static readonly Rectangle KaraokeBounds = new(1004, 12, 166, 84);
        public static readonly Rectangle StyleCardBounds = new(428, 12, 400, 84);

        /// <summary>The drum kit button, right of Play (ends 170).</summary>
        public static readonly Rectangle KitBounds = new(184, 12, 230, 84);

        /// <summary>D75: the voice picker, left of KARAOKE (josy 2026-12-23: it covered the
        /// drum kit button before); the style card gets narrower, the window does not grow.</summary>
        public static readonly Rectangle VoiceBounds = new(842, 12, 150, 84);

        public const string MicLoopTip = "Sing! Click: record your voice, it plays along in time. Red = RECORDING, amber = Ready (not recording yet), green = Playing. Hold 1 s: clear.";
        public const string MicOnTopTip = "+ On top: sing over your loop, the old take stays. In SIMPLE it stops by itself after one round. Hold 1 s: clear.";
        public const string MicClearTip = "Clear: throw the recorded take away. ↶ brings it back.";
        public const string MicNewTip = "New: record again and replace the old take. The old loop plays until the bar, then RECORDING starts. ↶ brings the old take back. Hold 1 s: clear.";

        /// <summary>Green = on, grey = off (D60).</summary>
        public static Color SwitchBack(bool on) => on ? Color.FromArgb(38, 120, 70) : UiColors.Adapt(Color.FromArgb(70, 74, 84));

        public static string SwitchTip(bool music, bool on) => (music ? "Bass, chords and HIGH" : "The drums")
            + (on ? " are on. Click = off." : " are off. Click = on.");

        // ---------------- toggle, kit, style card, sliders (D45 – D48) ----------------

        /// <summary>The one SIMPLE / ADVANCED button says where it goes (D45).</summary>
        public static string ToggleText(bool simpleShown) => simpleShown ? "Advanced ▸" : "◂ Simple";

        /// <summary>Kit pictures a 4-year-old knows (D46); unknown kits get the drum.</summary>
        public static string KitPicture(string kitId) => kitId switch
        {
            "boom" => "elephant",
            "acid" => "lemon",
            "sanft" => "teddy",
            "metall" => "robot",
            "jazz" => "cat",
            "eightbit" => "gamepad",
            "trap" => "snake",
            "garage" => "raccoon",
            _ => "drum",
        };

        /// <summary>The style card's one line (D48): the summary, cut at a word with "…" when too long.</summary>
        public static string StyleCardLine(string? summary, int maxChars = 110)
        {
            var text = (summary ?? "").Trim().Replace("\r", " ").Replace("\n", " ");
            if (text.Length <= maxChars) return text;
            int cut = text.LastIndexOf(' ', maxChars - 1);
            return text[..(cut > maxChars / 2 ? cut : maxChars - 1)].TrimEnd(',', '.', ';', ' ') + "…";
        }

        /// <summary>The pictures at the left and right end of each slider (D47).</summary>
        public static (SimplePicture left, SimplePicture right) SliderPictures(string slider) => slider switch
        {
            "tempo" => (SimplePicture.Snail, SimplePicture.Rabbit),
            "sound" => (SimplePicture.Moon, SimplePicture.Sun),
            "effect" => (SimplePicture.StarSmall, SimplePicture.StarsBig),
            _ => (SimplePicture.SpeakerSmall, SimplePicture.SpeakerBig),
        };

        public const int SliderPictureSize = 44;

        /// <summary>D78: two rows of two sliders: Tempo | Volume, Sound | Effect. Each half holds label,
        /// picture, slider, picture, left to right.</summary>
        public static (Point Label, Point LeftPicture, Rectangle Track, Point RightPicture) SliderLayout(string slider)
        {
            int x = slider is "volume" or "effect" ? 620 : GridLeft;
            int top = slider is "sound" or "effect" ? 540 : 464;
            return (new(x, top), new(x + 100, top - 6), new(x + 148, top, 354, 45), new(x + 506, top - 6));
        }

        /// <summary>The whole row of a slider, label to right picture (with room for the MUTE line): what a
        /// learning step leaves open (learn-path D99).</summary>
        public static Rectangle SliderRow(string slider)
        {
            var (label, left, _, right) = SliderLayout(slider);
            return Rectangle.FromLTRB(label.X - 8, left.Y - 4, right.X + SliderPictureSize + 8, label.Y + 62);
        }

        /// <summary>Where a control of a learning step sits in SIMPLE: a slider row, or the Music / Drums button.</summary>
        public static Rectangle LearnControlBounds(string address) => address switch
        {
            DefaultParameters.Bpm => SliderRow("tempo"),
            DefaultParameters.MasterVolume => SliderRow("volume"),
            DefaultParameters.BassCutoff => SliderRow("sound"),
            DefaultParameters.BassVolume => Rectangle.Inflate(TrackRowSlot(MusicSlot), 2, 2),
            DefaultParameters.DrumsVolume => Rectangle.Inflate(TrackRowSlot(DrumsSlot), 2, 2),
            _ => throw new ArgumentException($"{address}: no control in SIMPLE", nameof(address)),
        };

        /// <summary>The learning card: over the 16 big steps, which the first learnings do not need (learn-path D99).</summary>
        public static readonly Rectangle LearnCardBounds = new(152, 192, 720, 248);

        /// <summary>A slider position for a knob value: rounded and kept inside the slider.</summary>
        public static int SliderValue(double knobValue, int min, int max) => Math.Clamp((int)Math.Round(knobValue), min, max);

        // ---------------- actions: Reset Drums / Clear All (#113) ----------------

        public const string ResetDrumsText = "Reset Drums";
        public const string ClearAllText = "Clear All";
        /// <summary>Undo step names (D24): what ↶ says it takes back.</summary>
        public const string ResetDrumsLabel = "Reset drums";
        public const string ClearAllLabel = "Clear all";
        public const string ResetDrumsTip = "Empty only the drums. Bass and HIGH keep playing. ↶ brings the drums back.";
        public const string ClearAllTip = "Empty bass, HIGH and drums. Knobs, style and mic loops stay. ↶ brings it all back.";

        /// <summary>Right of the big grid, away from Play, smaller than the steps. LOUD has the row below (D128).</summary>
        public static readonly Rectangle ResetDrumsBounds = new(1004, 198, 80, 56);
        public static readonly Rectangle ClearAllBounds = new(1090, 198, 80, 56);
        public static readonly Rectangle LoudBounds = new(1004, 266, 166, 56);

        /// <summary>Reset Drums: the drum grid only, bass and HIGH untouched.</summary>
        public static void ResetDrums(DrumMachine drums) => drums.ClearAll();

        /// <summary>Clear All: bass pattern A and B, the HIGH line and the drums.
        /// Knobs, style, settings and mic loops are not patterns and stay.</summary>
        public static void ClearAll(StepSequencer bass, DrumMachine drums, VoxVoice high)
        {
            bass.ClearPattern(SequencerPatternChoice.PatternA);
            bass.ClearPattern(SequencerPatternChoice.PatternB);
            drums.ClearAll();
            high.Line = null;
        }

        /// <summary>The Volume label: a red MUTE line below it while MASTER is muted.</summary>
        public static (string text, Color color) VolumeLabel(string volume, bool muted) =>
            muted ? (volume + "\nMUTE", MutedColor) : (volume, UiColors.Text);
    }
}
