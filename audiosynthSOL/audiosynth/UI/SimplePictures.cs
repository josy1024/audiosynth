using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Small coloured drawings for SIMPLE (D44, D46, D47): track pictures (whale, big drum, small
    /// drum, bell, hands), kit pictures (drum, elephant, lemon, teddy, robot) and the slider ends
    /// (snail, rabbit, moon, sun, speakers). Drawn like the style cards, no image files; emoji glyphs
    /// would only show in black and white on WinForms buttons. Each is drawn on a 100 × 100 grid
    /// and scaled to the size asked for. The caller owns (and disposes) the bitmap.
    /// </summary>
    public static class SimplePictures
    {
        public static Bitmap Track(SimpleTrack track, int size) => Draw(size, g =>
        {
            switch (track)
            {
                case SimpleTrack.Bass: Whale(g); break;
                case SimpleTrack.Kick: BigDrum(g, Color.FromArgb(220, 60, 60)); break;
                case SimpleTrack.Snare: SmallDrum(g); break;
                case SimpleTrack.Hat: Bell(g); break;
                default: Hands(g); break;
            }
        });

        public static Bitmap Kit(string picture, int size) => Draw(size, g =>
        {
            switch (picture)
            {
                case "elephant": Elephant(g); break;
                case "lemon": Lemon(g); break;
                case "teddy": Teddy(g); break;
                case "robot": Robot(g); break;
                case "cat": Cat(g); break;
                case "gamepad": Gamepad(g); break;
                case "snake": Snake(g); break;
                case "raccoon": Raccoon(g); break;
                default: BigDrum(g, Color.FromArgb(220, 60, 60)); break;
            }
        });

        public static Bitmap Slider(SimplePicture picture, int size) => Draw(size, g =>
        {
            switch (picture)
            {
                case SimplePicture.Snail: Snail(g); break;
                case SimplePicture.Rabbit: Rabbit(g); break;
                case SimplePicture.Moon: Moon(g); break;
                case SimplePicture.Sun: Sun(g); break;
                case SimplePicture.SpeakerSmall: Speaker(g, 1); break;
                case SimplePicture.StarSmall: Star(g, 50, 52, 22); break;
                case SimplePicture.StarsBig: Star(g, 40, 58, 38); Star(g, 78, 24, 20); Star(g, 82, 74, 14); break;
                default: Speaker(g, 3); break;
            }
        });

        /// <summary>D62: a microphone for the mic loop.</summary>
        public static Bitmap Mic(int size) => Draw(size, Microphone);

        /// <summary>D69: the mic state pictures. Recording carries a red dot, on top a plus,
        /// clear a cross, playing a speaker, so colour is never the only sign.</summary>
        public static Bitmap MicState(MicPicture picture, int size) => Draw(size, g =>
        {
            switch (picture)
            {
                case MicPicture.Speaker:
                    Speaker(g, 3);
                    break;
                case MicPicture.MicrophoneDot:
                    Microphone(g);
                    Circle(g, Color.White, 78, 20, 15);
                    Circle(g, Color.FromArgb(220, 30, 40), 78, 20, 11);
                    break;
                case MicPicture.MicrophonePlus:
                    Microphone(g);
                    Circle(g, Color.White, 78, 20, 16);
                    Circle(g, Color.FromArgb(38, 150, 70), 78, 20, 13);
                    Line(g, Color.White, 6, 78, 12, 78, 28);
                    Line(g, Color.White, 6, 70, 20, 86, 20);
                    break;
                case MicPicture.MicrophoneCross:
                    Microphone(g);
                    Circle(g, Color.White, 78, 20, 16);
                    Circle(g, Color.FromArgb(200, 40, 40), 78, 20, 13);
                    Line(g, Color.White, 6, 72, 14, 84, 26);
                    Line(g, Color.White, 6, 84, 14, 72, 26);
                    break;
                default:
                    Microphone(g);
                    break;
            }
        });

        /// <summary>D74: KARAOKE — a microphone and the speaker it sings through.</summary>
        public static Bitmap Karaoke(int size) => Draw(size, g =>
        {
            var state = g.Save();
            g.TranslateTransform(-20, 0);
            Microphone(g);
            g.Restore(state);
            var box = UiColors.Adapt(Color.FromArgb(200, 210, 225));
            Rect(g, box, 58, 40, 10, 20);
            Poly(g, box, new PointF(68, 40), new PointF(84, 26), new PointF(84, 74), new PointF(68, 60));
            using var waves = new Pen(Color.FromArgb(120, 200, 255), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(waves, 78, 34, 18, 32, -50, 100);
            g.DrawArc(waves, 80, 24, 22, 52, -50, 100);
        });

        /// <summary>D75: the voice pictures — the picture says the name: a plain face
        /// (Normal), a hall with columns, a speaker with repeats (Echo), the robot,
        /// a horned monster and a mouse with big ears.</summary>
        public static Bitmap Voice(VoiceEffect effect, int size) => Draw(size, g =>
        {
            switch (effect)
            {
                case VoiceEffect.Hall: Hall(g); break;
                case VoiceEffect.Echo: Speaker(g, 3); break;
                case VoiceEffect.Robot: Robot(g); break;
                case VoiceEffect.Monster: Monster(g); break;
                case VoiceEffect.Mouse: Mouse(g); break;
                default: Face(g); break;
            }
        });

        private static void Face(Graphics g)
        {
            var skin = Color.FromArgb(250, 200, 160);
            Circle(g, skin, 50, 52, 34);
            Ellipse(g, Color.FromArgb(120, 80, 50), 16, 14, 68, 26); // hair
            Eye(g, 38, 52); Eye(g, 62, 52);
            Ellipse(g, Color.FromArgb(255, 170, 180), 26, 64, 10, 7);
            Ellipse(g, Color.FromArgb(255, 170, 180), 64, 64, 10, 7);
            Smile(g, 50, 68, 18);
        }

        private static void Hall(Graphics g)
        {
            var stone = Color.FromArgb(220, 205, 180);
            var shade = Color.FromArgb(180, 160, 130);
            Poly(g, Color.FromArgb(190, 90, 70), new PointF(8, 30), new PointF(50, 8), new PointF(92, 30));
            Rect(g, shade, 12, 30, 76, 8);
            foreach (var x in new[] { 16, 34, 52, 70 })
                Rect(g, stone, x, 42, 10, 34);
            Rect(g, shade, 10, 78, 80, 8);
            Circle(g, Color.Gold, 50, 22, 5);
        }

        private static void Monster(Graphics g)
        {
            var green = Color.FromArgb(90, 190, 90);
            var dark = Color.FromArgb(50, 140, 60);
            Poly(g, Color.FromArgb(240, 230, 200), new PointF(24, 26), new PointF(14, 6), new PointF(36, 18));
            Poly(g, Color.FromArgb(240, 230, 200), new PointF(76, 26), new PointF(86, 6), new PointF(64, 18));
            Circle(g, green, 50, 56, 36);
            Eye(g, 36, 48, 5); Eye(g, 64, 48, 5);
            Line(g, dark, 5, 26, 36, 44, 42);
            Line(g, dark, 5, 74, 36, 56, 42);
            Ellipse(g, Color.FromArgb(60, 40, 40), 30, 64, 40, 18); // open mouth
            foreach (var x in new[] { 36, 48, 60 })
                Poly(g, Color.White, new PointF(x, 65), new PointF(x + 6, 65), new PointF(x + 3, 74));
        }

        private static void Mouse(Graphics g)
        {
            var grey = Color.FromArgb(170, 175, 190);
            var pink = Color.FromArgb(255, 170, 190);
            Circle(g, grey, 24, 24, 18); Circle(g, grey, 76, 24, 18);
            Circle(g, pink, 24, 24, 10); Circle(g, pink, 76, 24, 10);
            Circle(g, grey, 50, 58, 32);
            Ellipse(g, Color.FromArgb(225, 228, 238), 32, 62, 36, 22);
            Eye(g, 38, 52); Eye(g, 62, 52);
            Circle(g, pink, 50, 66, 5);
            Line(g, Color.White, 2, 34, 68, 12, 62);
            Line(g, Color.White, 2, 34, 72, 12, 76);
            Line(g, Color.White, 2, 66, 68, 88, 62);
            Line(g, Color.White, 2, 66, 72, 88, 76);
        }

        private static void Microphone(Graphics g)
        {
            using var body = new SolidBrush(UiColors.Light ? Color.FromArgb(112, 118, 134) : Color.FromArgb(200, 205, 215));
            using var grille = new Pen(UiColors.Light ? Color.FromArgb(200, 205, 215) : Color.FromArgb(110, 115, 130), 3);
            g.FillEllipse(body, 34, 8, 32, 50);
            for (int y = 18; y <= 46; y += 9) g.DrawLine(grille, 38, y, 62, y);
            using var stand = new Pen(Color.FromArgb(250, 200, 60), 6);
            g.DrawArc(stand, 24, 26, 52, 46, 0, 180);
            g.DrawLine(stand, 50, 72, 50, 88);
            g.DrawLine(stand, 34, 90, 66, 90);
        }

        /// <summary>D60: a music note for the Music switch, two eighth notes on a beam.</summary>
        public static Bitmap Note(int size) => Draw(size, g =>
        {
            var gold = Color.FromArgb(250, 200, 60);
            using var brush = new SolidBrush(gold);
            g.FillEllipse(brush, 14, 62, 28, 22);
            g.FillEllipse(brush, 58, 54, 28, 22);
            using var pen = new Pen(gold, 7);
            g.DrawLine(pen, 39, 72, 39, 18);
            g.DrawLine(pen, 83, 64, 83, 10);
            using var beam = new Pen(gold, 12);
            g.DrawLine(beam, 36, 20, 86, 12);
        });

        /// <summary>D51: a dice for 🎲 Surprise, tilted a little, with coloured dots.</summary>
        public static Bitmap Dice(int size) => Draw(size, g =>
        {
            var state = g.Save();
            g.TranslateTransform(50, 52);
            g.RotateTransform(-12);
            using (var path = RoundedSquare(-34, -34, 68, 16))
            {
                using var fill = new SolidBrush(Color.White);
                g.FillPath(fill, path);
                using var pen = new Pen(Color.FromArgb(60, 60, 80), 4);
                g.DrawPath(pen, path);
            }
            // five: four corners and the middle, each dot its own colour
            Circle(g, Color.FromArgb(220, 60, 60), -17, -17, 7);
            Circle(g, Color.FromArgb(52, 118, 200), 17, -17, 7);
            Circle(g, Color.FromArgb(186, 150, 20), 0, 0, 7);
            Circle(g, Color.FromArgb(60, 160, 80), -17, 17, 7);
            Circle(g, Color.FromArgb(190, 72, 130), 17, 17, 7);
            g.Restore(state);
        });

        private static GraphicsPath RoundedSquare(float x, float y, float side, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + side - d, y, d, d, 270, 90);
            path.AddArc(x + side - d, y + side - d, d, d, 0, 90);
            path.AddArc(x, y + side - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Bitmap Draw(int size, Action<Graphics> paint)
        {
            var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(size / 100f, size / 100f);
            paint(g);
            return bmp;
        }

        // ---------------- helpers ----------------

        private static void Ellipse(Graphics g, Color c, float x, float y, float w, float h)
        { using var b = new SolidBrush(c); g.FillEllipse(b, x, y, w, h); }

        private static void Circle(Graphics g, Color c, float cx, float cy, float r) => Ellipse(g, c, cx - r, cy - r, r * 2, r * 2);

        private static void Rect(Graphics g, Color c, float x, float y, float w, float h)
        { using var b = new SolidBrush(c); g.FillRectangle(b, x, y, w, h); }

        private static void Line(Graphics g, Color c, float w, float x1, float y1, float x2, float y2)
        {
            using var p = new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(p, x1, y1, x2, y2);
        }

        private static void Poly(Graphics g, Color c, params PointF[] points)
        { using var b = new SolidBrush(c); g.FillPolygon(b, points); }

        private static void Eye(Graphics g, float x, float y, float r = 4)
        {
            Circle(g, Color.White, x, y, r * 1.5f);
            Circle(g, Color.Black, x, y, r);
        }

        private static void Smile(Graphics g, float x, float y, float w)
        {
            using var p = new Pen(Color.Black, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(p, x - w / 2, y - w / 3, w, w / 1.5f, 20, 140);
        }

        // ---------------- tracks ----------------

        private static void Whale(Graphics g)
        {
            var body = Color.FromArgb(70, 130, 220);
            Ellipse(g, body, 8, 34, 72, 46);
            Poly(g, body, new PointF(72, 56), new PointF(96, 36), new PointF(92, 60), new PointF(98, 78));
            Ellipse(g, Color.FromArgb(200, 225, 255), 18, 60, 48, 18);
            Eye(g, 28, 50);
            Smile(g, 36, 66, 16);
            Line(g, Color.FromArgb(120, 200, 255), 3, 40, 30, 36, 14);
            Line(g, Color.FromArgb(120, 200, 255), 3, 40, 30, 46, 14);
        }

        private static void BigDrum(Graphics g, Color shell)
        {
            Ellipse(g, shell, 12, 42, 76, 44);
            Rect(g, shell, 12, 42, 76, 22);
            Ellipse(g, Color.FromArgb(250, 240, 220), 12, 28, 76, 30);
            using (var p = new Pen(Color.FromArgb(240, 200, 60), 3))
                for (var x = 20; x <= 80; x += 15) g.DrawLine(p, x, 46, x + 4, 78);
            Line(g, Color.FromArgb(150, 100, 50), 5, 30, 8, 48, 38);
            Line(g, Color.FromArgb(150, 100, 50), 5, 76, 6, 58, 38);
            Circle(g, Color.FromArgb(240, 220, 180), 30, 8, 5);
            Circle(g, Color.FromArgb(240, 220, 180), 76, 6, 5);
        }

        private static void SmallDrum(Graphics g)
        {
            var shell = Color.FromArgb(60, 130, 220);
            Rect(g, shell, 20, 50, 60, 24);
            Ellipse(g, shell, 20, 64, 60, 18);
            Ellipse(g, Color.FromArgb(250, 245, 235), 20, 40, 60, 20);
            using (var p = new Pen(Color.White, 2))
                for (var x = 26; x <= 74; x += 12) g.DrawLine(p, x, 54, x, 76);
            Line(g, Color.FromArgb(150, 100, 50), 4, 32, 14, 46, 46);
            Line(g, Color.FromArgb(150, 100, 50), 4, 70, 14, 56, 46);
        }

        private static void Bell(Graphics g)
        {
            var gold = Color.FromArgb(245, 200, 40);
            Poly(g, gold, new PointF(50, 14), new PointF(74, 40), new PointF(82, 74), new PointF(18, 74), new PointF(26, 40));
            Ellipse(g, gold, 28, 16, 44, 40);
            Rect(g, Color.FromArgb(215, 165, 20), 14, 72, 72, 8);
            Circle(g, Color.FromArgb(200, 140, 20), 50, 86, 7);
            Circle(g, Color.FromArgb(200, 140, 20), 50, 12, 5);
            Line(g, UiColors.Adapt(Color.White), 3, 88, 30, 96, 24);
            Line(g, UiColors.Adapt(Color.White), 3, 12, 30, 4, 24);
        }

        private static void Hands(Graphics g)
        {
            var skin = Color.FromArgb(250, 200, 160);
            var edge = Color.FromArgb(220, 160, 120);
            foreach (var (dx, tilt) in new[] { (-14f, -18f), (14f, 18f) })
            {
                var state = g.Save();
                g.TranslateTransform(50 + dx, 58);
                g.RotateTransform(tilt);
                Ellipse(g, edge, -15, -14, 30, 38);
                Ellipse(g, skin, -14, -13, 28, 36);
                for (var f = 0; f < 4; f++) Ellipse(g, skin, -13 + f * 7, -36, 7, 26);
                Ellipse(g, skin, dx < 0 ? 10 : -20, -8, 10, 20);
                g.Restore(state);
            }
            Line(g, Color.Gold, 3, 50, 6, 50, 16);
            Line(g, Color.Gold, 3, 32, 12, 38, 20);
            Line(g, Color.Gold, 3, 68, 12, 62, 20);
        }

        // ---------------- kits ----------------

        private static void Elephant(Graphics g)
        {
            var grey = Color.FromArgb(150, 160, 180);
            Ellipse(g, Color.FromArgb(120, 130, 155), 4, 22, 36, 44);   // ear
            Ellipse(g, grey, 24, 22, 54, 50);                           // head
            Ellipse(g, Color.FromArgb(120, 130, 155), 62, 22, 34, 44);  // ear
            using (var p = new Pen(grey, 14) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(p, 51, 62, 51, 82, 40, 92, 30, 86);       // trunk
            Eye(g, 40, 44); Eye(g, 62, 44);
            Ellipse(g, Color.FromArgb(255, 170, 180), 30, 54, 8, 6);
            Ellipse(g, Color.FromArgb(255, 170, 180), 64, 54, 8, 6);
        }

        private static void Lemon(Graphics g)
        {
            var yellow = Color.FromArgb(250, 220, 40);
            Ellipse(g, yellow, 10, 24, 80, 56);
            Circle(g, yellow, 10, 52, 8);
            Circle(g, yellow, 90, 52, 8);
            Poly(g, Color.FromArgb(80, 170, 70), new PointF(52, 26), new PointF(68, 6), new PointF(76, 18));
            // sour face: squeezed eyes and a wavy mouth
            Line(g, Color.Black, 3, 34, 44, 44, 48); Line(g, Color.Black, 3, 34, 52, 44, 48);
            Line(g, Color.Black, 3, 66, 44, 56, 48); Line(g, Color.Black, 3, 66, 52, 56, 48);
            using var p = new Pen(Color.Black, 3) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawBezier(p, 40, 64, 46, 58, 54, 70, 60, 64);
        }

        private static void Cat(Graphics g)
        {
            var fur = Color.FromArgb(240, 150, 60);
            var pink = Color.FromArgb(255, 170, 180);
            Poly(g, fur, new PointF(14, 44), new PointF(18, 8), new PointF(46, 26));
            Poly(g, fur, new PointF(86, 44), new PointF(82, 8), new PointF(54, 26));
            Poly(g, pink, new PointF(22, 32), new PointF(23, 17), new PointF(36, 26));
            Poly(g, pink, new PointF(78, 32), new PointF(77, 17), new PointF(64, 26));
            Ellipse(g, fur, 12, 22, 76, 66);
            // sunglasses: a cool jazz cat
            var glass = Color.FromArgb(25, 28, 38);
            Ellipse(g, glass, 20, 40, 27, 20); Ellipse(g, glass, 53, 40, 27, 20);
            Line(g, glass, 5, 44, 47, 56, 47);
            Line(g, Color.White, 3, 27, 46, 34, 46); Line(g, Color.White, 3, 60, 46, 67, 46);
            Circle(g, pink, 50, 65, 4);
            Smile(g, 50, 68, 12);
            foreach (var y in new[] { 66, 73 })
            {
                Line(g, Color.White, 2, 30, y, 6, y + (y - 69));
                Line(g, Color.White, 2, 70, y, 94, y + (y - 69));
            }
        }

        private static void Gamepad(Graphics g)
        {
            var body = Color.FromArgb(120, 100, 220);
            var dark = Color.FromArgb(40, 34, 80);
            Circle(g, body, 24, 62, 20); Circle(g, body, 76, 62, 20);
            Ellipse(g, body, 8, 28, 40, 40); Ellipse(g, body, 52, 28, 40, 40);
            Rect(g, body, 26, 28, 48, 38);
            Rect(g, dark, 18, 44, 22, 8); Rect(g, dark, 25, 37, 8, 22);
            Circle(g, Color.FromArgb(240, 80, 80), 64, 53, 6); Circle(g, Color.FromArgb(90, 210, 110), 77, 43, 6);
            Rect(g, dark, 43, 36, 14, 5);
        }

        private static void Snake(Graphics g)
        {
            var green = Color.FromArgb(80, 190, 90);
            using (var p = new Pen(green, 15) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawBezier(p, 84, 84, 10, 98, 4, 58, 50, 62);
            using (var p = new Pen(green, 15) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawBezier(p, 50, 62, 92, 66, 84, 36, 48, 34);
            // rattle
            Circle(g, Color.Gold, 84, 84, 8); Circle(g, Color.Gold, 91, 74, 6); Circle(g, Color.Gold, 94, 65, 4);
            Ellipse(g, green, 18, 12, 44, 34);
            Eye(g, 32, 24); Eye(g, 48, 24);
            Line(g, Color.FromArgb(230, 60, 70), 3, 22, 36, 8, 40);
            Line(g, Color.FromArgb(230, 60, 70), 3, 8, 40, 2, 36); Line(g, Color.FromArgb(230, 60, 70), 3, 8, 40, 3, 46);
        }

        /// <summary>D125: a raccoon drumming on bins.</summary>
        private static void Raccoon(Graphics g)
        {
            var fur = Color.FromArgb(150, 152, 165);
            var mask = Color.FromArgb(45, 46, 58);
            var pale = Color.FromArgb(228, 228, 235);
            var tin = Color.FromArgb(110, 150, 170);
            var rib = Color.FromArgb(75, 110, 130);
            Circle(g, fur, 28, 14, 10); Circle(g, fur, 72, 14, 10);
            Circle(g, mask, 28, 14, 5); Circle(g, mask, 72, 14, 5);
            Ellipse(g, fur, 20, 8, 60, 54);
            Ellipse(g, pale, 26, 20, 48, 14);                            // brows
            Ellipse(g, mask, 23, 26, 27, 18); Ellipse(g, mask, 50, 26, 27, 18);
            Ellipse(g, pale, 36, 40, 28, 18);                            // snout
            Circle(g, Color.White, 38, 34, 5); Circle(g, Color.White, 62, 34, 5);
            Circle(g, Color.Black, 39, 35, 3); Circle(g, Color.Black, 61, 35, 3);
            Circle(g, Color.Black, 50, 45, 4);
            Smile(g, 50, 48, 10);
            foreach (var x in new[] { 4, 54 })                           // two bins
            {
                Poly(g, tin, new PointF(x + 2, 72), new PointF(x + 40, 72), new PointF(x + 36, 98), new PointF(x + 6, 98));
                Line(g, rib, 2, x + 14, 77, x + 15, 95); Line(g, rib, 2, x + 28, 77, x + 27, 95);
                Ellipse(g, Color.FromArgb(150, 190, 208), x, 67, 42, 10);
            }
            Line(g, Color.FromArgb(222, 175, 110), 4, 8, 44, 24, 68);    // sticks
            Line(g, Color.FromArgb(222, 175, 110), 4, 92, 44, 76, 68);
            Circle(g, fur, 9, 45, 7); Circle(g, fur, 91, 45, 7);         // paws
        }

        private static void Teddy(Graphics g)
        {
            var fur = Color.FromArgb(180, 120, 70);
            var light = Color.FromArgb(225, 180, 130);
            Circle(g, fur, 24, 24, 14); Circle(g, fur, 76, 24, 14);
            Circle(g, light, 24, 24, 7); Circle(g, light, 76, 24, 7);
            Circle(g, fur, 50, 54, 38);
            Ellipse(g, light, 34, 56, 32, 24);
            Circle(g, Color.FromArgb(60, 35, 20), 50, 60, 6);
            Eye(g, 36, 44); Eye(g, 64, 44);
            Smile(g, 50, 72, 14);
        }

        private static void Robot(Graphics g)
        {
            var metal = Color.FromArgb(150, 170, 190);
            Line(g, metal, 4, 50, 18, 50, 6);
            Circle(g, Color.FromArgb(240, 80, 80), 50, 6, 6);
            Rect(g, metal, 16, 18, 68, 58);
            Rect(g, Color.FromArgb(110, 130, 150), 8, 36, 10, 22);
            Rect(g, Color.FromArgb(110, 130, 150), 82, 36, 10, 22);
            Circle(g, Color.FromArgb(80, 220, 255), 36, 40, 9);
            Circle(g, Color.FromArgb(80, 220, 255), 64, 40, 9);
            Circle(g, Color.Black, 36, 40, 4); Circle(g, Color.Black, 64, 40, 4);
            Rect(g, Color.FromArgb(60, 70, 85), 30, 60, 40, 8);
            using var p = new Pen(metal, 2);
            for (var x = 38; x < 70; x += 8) g.DrawLine(p, x, 60, x, 68);
        }

        // ---------------- slider ends ----------------

        private static void Snail(Graphics g)
        {
            Ellipse(g, Color.FromArgb(150, 210, 110), 6, 62, 84, 20);            // body
            Circle(g, Color.FromArgb(150, 210, 110), 84, 58, 10);                 // head
            Line(g, Color.FromArgb(120, 180, 90), 3, 84, 50, 80, 34);
            Line(g, Color.FromArgb(120, 180, 90), 3, 90, 50, 94, 34);
            Circle(g, Color.Black, 80, 34, 3); Circle(g, Color.Black, 94, 34, 3);
            Circle(g, Color.FromArgb(200, 120, 60), 44, 48, 26);                   // shell
            using var p = new Pen(Color.FromArgb(240, 190, 120), 4);
            g.DrawArc(p, 30, 34, 28, 28, 0, 300);
            g.DrawArc(p, 38, 42, 12, 12, 0, 300);
        }

        private static void Rabbit(Graphics g)
        {
            var fur = UiColors.Light ? Color.FromArgb(196, 200, 212) : Color.FromArgb(235, 235, 240); // white fur would vanish
            var pink = Color.FromArgb(255, 170, 190);
            Ellipse(g, fur, 30, 2, 16, 44); Ellipse(g, fur, 54, 2, 16, 44);
            Ellipse(g, pink, 34, 8, 8, 32); Ellipse(g, pink, 58, 8, 8, 32);
            Circle(g, fur, 50, 62, 30);
            Eye(g, 40, 56); Eye(g, 60, 56);
            Circle(g, pink, 50, 68, 5);
            Line(g, Color.Gray, 2, 30, 70, 14, 66); Line(g, Color.Gray, 2, 70, 70, 86, 66);
            // speed lines: fast
            Line(g, Color.FromArgb(120, 200, 255), 3, 2, 50, 14, 50);
            Line(g, Color.FromArgb(120, 200, 255), 3, 0, 62, 12, 62);
        }

        private static void Moon(Graphics g)
        {
            Circle(g, Color.FromArgb(240, 230, 150), 48, 50, 36);
            Circle(g, UiColors.Window, 66, 38, 32);       // bite in the SIMPLE background colour: the crescent
            foreach (var (x, y, r) in new[] { (80, 76, 3), (88, 18, 2), (20, 14, 2) }) Circle(g, UiColors.Adapt(Color.White), x, y, r);
        }

        private static void Star(Graphics g, float cx, float cy, float r)
        {
            var points = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float reach = i % 2 == 0 ? r : r * 0.45f;
                points[i] = new PointF(cx + reach * (float)Math.Cos(a), cy + reach * (float)Math.Sin(a));
            }
            Poly(g, Color.FromArgb(190, 130, 255), points);
        }

        private static void Sun(Graphics g)
        {
            for (var a = 0; a < 360; a += 45)
            {
                double r = a * Math.PI / 180;
                Line(g, Color.Orange, 6, 50 + 30 * (float)Math.Cos(r), 50 + 30 * (float)Math.Sin(r),
                    50 + 46 * (float)Math.Cos(r), 50 + 46 * (float)Math.Sin(r));
            }
            Circle(g, Color.Gold, 50, 50, 26);
            Eye(g, 41, 45, 3); Eye(g, 59, 45, 3);
            Smile(g, 50, 58, 16);
        }

        private static void Speaker(Graphics g, int waves)
        {
            var box = UiColors.Adapt(Color.FromArgb(200, 210, 225));
            Rect(g, box, 10, 38, 18, 26);
            Poly(g, box, new PointF(28, 38), new PointF(52, 18), new PointF(52, 84), new PointF(28, 64));
            using var p = new Pen(Color.FromArgb(120, 200, 255), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (var i = 0; i < waves; i++)
                g.DrawArc(p, 46 - i * 2 + 4, 36 - i * 12, 20 + i * 14, 30 + i * 24, -50, 100);
        }
    }
}
