using System;
using System.Drawing;

namespace audiosynth
{
    /// <summary>Drawn preview pictures for style popup cards, no image files needed.
    /// One small scene per bundled recipe id; unknown ids get a music note scene.</summary>
    public partial class KeyPlayerForm
    {
        private static Bitmap StyleCardImage(string id)
        {
            var bmp = new Bitmap(UiScaler.Px(220), UiScaler.Px(118));
            using var g = Graphics.FromImage(bmp);
            g.ScaleTransform(UiScaler.Factor, UiScaler.Factor); // D67: drawn at 220 × 118, grown
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            void Sky(Color top, Color bottom)
            {
                using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Rectangle(0, 0, 220, 118), top, bottom, 90f);
                g.FillRectangle(brush, 0, 0, 220, 118);
            }
            void Circle(float x, float y, float r, Color c)
            { using var b = new SolidBrush(c); g.FillEllipse(b, x - r, y - r, r * 2, r * 2); }
            void Face(float x, float y, float r)
            {
                Circle(x - r * 0.35f, y - r * 0.2f, r * 0.12f, Color.Black);
                Circle(x + r * 0.35f, y - r * 0.2f, r * 0.12f, Color.Black);
                using var pen = new Pen(Color.Black, 2.5f);
                g.DrawArc(pen, x - r * 0.45f, y - r * 0.25f, r * 0.9f, r * 0.7f, 20, 140);
                Circle(x - r * 0.65f, y + r * 0.15f, r * 0.18f, Color.FromArgb(255, 150, 150));
                Circle(x + r * 0.65f, y + r * 0.15f, r * 0.18f, Color.FromArgb(255, 150, 150));
            }
            void Sun(float x, float y, float r)
            {
                for (var a = 0; a < 360; a += 45)
                    Line(x + r * (float)Math.Cos(a * Math.PI / 180), y + r * (float)Math.Sin(a * Math.PI / 180),
                         x + r * 1.45f * (float)Math.Cos(a * Math.PI / 180), y + r * 1.45f * (float)Math.Sin(a * Math.PI / 180),
                         Color.Orange, 4);
                Circle(x, y, r, Color.Gold);
                Face(x, y, r);
            }
            void Line(float x1, float y1, float x2, float y2, Color c, float w = 3)
            { using var p = new Pen(c, w); g.DrawLine(p, x1, y1, x2, y2); }

            switch (id)
            {
                case "regenbogen-huepfen":
                    Sky(Color.FromArgb(80, 160, 255), Color.FromArgb(200, 235, 255));
                    var cols = new[] { Color.Red, Color.Orange, Color.Gold, Color.Green, Color.Blue, Color.Purple };
                    for (var i = 0; i < cols.Length; i++)
                        using (var p = new Pen(cols[i], 8))
                            g.DrawArc(p, 25 + i * 9, 15 + i * 9, 170 - i * 18, 170 - i * 18, 180, 180);
                    Circle(45, 100, 20, Color.White); Circle(180, 100, 22, Color.White); Sun(192, 28, 16);
                    break;
                case "dino-stampfen":
                    Sky(Color.FromArgb(255, 190, 90), Color.FromArgb(255, 240, 200));
                    using (var b = new SolidBrush(Color.FromArgb(90, 160, 70))) g.FillRectangle(b, 0, 95, 220, 23);
                    Circle(105, 70, 38, Color.FromArgb(60, 150, 70)); Circle(160, 48, 24, Color.FromArgb(60, 150, 70));
                    Circle(168, 42, 4, Color.Black);
                    using (var b = new SolidBrush(Color.FromArgb(50, 130, 60)))
                    { g.FillRectangle(b, 82, 92, 16, 24); g.FillRectangle(b, 128, 92, 16, 24); }
                    break;
                case "regen-auf-blechdach":
                    Sky(Color.FromArgb(70, 90, 130), Color.FromArgb(160, 190, 220));
                    using (var b = new SolidBrush(Color.FromArgb(150, 60, 50)))
                        g.FillPolygon(b, new[] { new Point(15, 118), new Point(110, 55), new Point(205, 118) });
                    for (var x = 15; x < 220; x += 24)
                        for (var y = 8; y < 60; y += 26) Line(x, y, x - 6, y + 15, Color.FromArgb(220, 240, 255), 2.5f);
                    break;
                case "wald-morgen":
                    Sky(Color.FromArgb(170, 225, 190), Color.FromArgb(240, 255, 230));
                    Sun(192, 28, 17);
                    foreach (var (x, h) in new[] { (35, 75), (80, 95), (125, 82), (168, 100) })
                    {
                        using var b = new SolidBrush(Color.FromArgb(35, 130, 70));
                        g.FillPolygon(b, new[] { new Point(x - 26, 118), new Point(x, 118 - h), new Point(x + 26, 118) });
                    }
                    break;
                case "cherry-blossom-wind":
                    Sky(Color.FromArgb(255, 205, 225), Color.FromArgb(255, 240, 248));
                    Line(0, 105, 95, 55, Color.FromArgb(90, 60, 50), 7); Line(95, 55, 175, 35, Color.FromArgb(90, 60, 50), 5);
                    var rnd = new Random(3);
                    for (var i = 0; i < 42; i++) Circle(rnd.Next(220), rnd.Next(95), rnd.Next(3, 8), Color.FromArgb(255, 150, 190));
                    break;
                case "unterwasser":
                    Sky(Color.FromArgb(20, 90, 160), Color.FromArgb(60, 190, 220));
                    using (var b = new SolidBrush(Color.FromArgb(255, 150, 50))) g.FillEllipse(b, 75, 45, 85, 42);
                    using (var b = new SolidBrush(Color.FromArgb(255, 120, 40)))
                        g.FillPolygon(b, new[] { new Point(78, 66), new Point(45, 42), new Point(45, 90) });
                    Circle(142, 60, 4, Color.Black);
                    foreach (var (x, y, r) in new[] { (35, 30, 7), (185, 35, 6), (200, 75, 4), (60, 95, 5) })
                        using (var p = new Pen(Color.FromArgb(220, 250, 255), 2)) g.DrawEllipse(p, x - r, y - r, r * 2, r * 2);
                    break;
                case "weltraum-schweben":
                    Sky(Color.FromArgb(15, 20, 60), Color.FromArgb(60, 40, 110));
                    var rnd2 = new Random(5);
                    for (var i = 0; i < 45; i++) Circle(rnd2.Next(220), rnd2.Next(118), 1.5f, Color.White);
                    using (var b = new SolidBrush(Color.FromArgb(240, 240, 245))) g.FillEllipse(b, 92, 14, 36, 68);
                    Circle(110, 38, 8, Color.FromArgb(90, 180, 255));
                    using (var b = new SolidBrush(Color.FromArgb(230, 60, 60)))
                    {
                        g.FillPolygon(b, new[] { new Point(93, 68), new Point(72, 98), new Point(96, 88) });
                        g.FillPolygon(b, new[] { new Point(127, 68), new Point(148, 98), new Point(124, 88) });
                    }
                    using (var b = new SolidBrush(Color.Orange))
                        g.FillPolygon(b, new[] { new Point(100, 84), new Point(110, 112), new Point(120, 84) });
                    break;
                case "feuerwerk":
                    Sky(Color.FromArgb(20, 20, 50), Color.FromArgb(50, 30, 80));
                    foreach (var (cx, cy, c) in new[] { (60, 42, Color.FromArgb(255, 90, 90)), (155, 34, Color.Gold), (110, 72, Color.FromArgb(120, 220, 255)) })
                        for (var a = 0; a < 360; a += 30)
                            Line(cx, cy, cx + 32 * (float)Math.Cos(a * Math.PI / 180),
                                 cy + 32 * (float)Math.Sin(a * Math.PI / 180), c, 2.5f);
                    break;
                case "robot-iron":
                    Sky(Color.FromArgb(90, 100, 120), Color.FromArgb(180, 195, 215));
                    using (var b = new SolidBrush(Color.FromArgb(170, 180, 195))) g.FillRectangle(b, 72, 32, 76, 56);
                    using (var b = new SolidBrush(Color.FromArgb(140, 150, 170))) g.FillRectangle(b, 84, 88, 52, 30);
                    Line(110, 32, 110, 14, Color.FromArgb(80, 80, 90), 3); Circle(110, 11, 6, Color.Red);
                    Circle(92, 55, 8, Color.FromArgb(60, 220, 255)); Circle(128, 55, 8, Color.FromArgb(60, 220, 255));
                    using (var b = new SolidBrush(Color.FromArgb(70, 80, 95))) g.FillRectangle(b, 92, 74, 36, 6);
                    break;
                case "nachtzug":
                    Sky(Color.FromArgb(30, 40, 80), Color.FromArgb(110, 130, 180));
                    Circle(195, 24, 13, Color.FromArgb(245, 245, 220));
                    using (var b = new SolidBrush(Color.FromArgb(50, 90, 160))) g.FillRectangle(b, 25, 50, 155, 46);
                    using (var b = new SolidBrush(Color.FromArgb(255, 225, 140)))
                        for (var x = 38; x < 165; x += 28) g.FillRectangle(b, x, 60, 19, 17);
                    foreach (var x in new[] { 55, 105, 155 }) Circle(x, 102, 11, Color.FromArgb(30, 30, 35));
                    break;
                case "disco-funk":
                    Sky(Color.FromArgb(70, 30, 110), Color.FromArgb(150, 60, 180));
                    Line(110, 0, 110, 20, Color.FromArgb(220, 220, 230), 2);
                    Circle(110, 52, 33, Color.FromArgb(210, 215, 230));
                    for (var x = 88; x <= 132; x += 11) Line(x, 24, x, 80, Color.FromArgb(150, 155, 180), 1.5f);
                    for (var y = 32; y <= 74; y += 11) Line(80, y, 140, y, Color.FromArgb(150, 155, 180), 1.5f);
                    Circle(42, 96, 13, Color.FromArgb(255, 90, 180)); Circle(178, 96, 13, Color.FromArgb(255, 90, 180));
                    break;
                case "classic-acid":
                    Sky(Color.FromArgb(25, 60, 45), Color.FromArgb(70, 140, 90));
                    using (var b = new SolidBrush(Color.FromArgb(120, 230, 140)))
                        g.FillPolygon(b, new[] { new Point(100, 48), new Point(120, 48), new Point(155, 110), new Point(65, 110) });
                    using (var b = new SolidBrush(Color.FromArgb(190, 240, 210))) g.FillRectangle(b, 100, 14, 20, 36);
                    Circle(98, 92, 7, Color.FromArgb(230, 255, 235)); Circle(122, 80, 5, Color.FromArgb(230, 255, 235));
                    break;
                case "downhill": // D49: mountain biker racing down a trail (own drawing, no logo)
                {
                    Sky(Color.FromArgb(90, 170, 240), Color.FromArgb(210, 235, 255));
                    using (var b = new SolidBrush(Color.FromArgb(150, 170, 200)))           // far mountains
                        g.FillPolygon(b, new[] { new Point(0, 70), new Point(45, 22), new Point(90, 60), new Point(140, 18), new Point(220, 66), new Point(220, 118), new Point(0, 118) });
                    using (var b = new SolidBrush(Color.FromArgb(110, 80, 50)))             // steep trail
                        g.FillPolygon(b, new[] { new Point(0, 52), new Point(220, 112), new Point(220, 118), new Point(0, 118) });
                    using (var b = new SolidBrush(Color.FromArgb(70, 150, 70)))
                        g.FillPolygon(b, new[] { new Point(0, 64), new Point(220, 118), new Point(0, 118) });
                    foreach (var (x, y) in new[] { (22, 86), (48, 98), (190, 86) })          // pine trees
                    {
                        using var b = new SolidBrush(Color.FromArgb(25, 100, 55));
                        g.FillPolygon(b, new[] { new Point(x - 9, y), new Point(x, y - 30), new Point(x + 9, y) });
                    }
                    foreach (var (x, y, r) in new[] { (64, 62, 9f), (54, 58, 7f), (46, 54, 5f) }) // dust cloud
                        Circle(x, y, r, Color.FromArgb(190, 225, 205, 180));
                    var state = g.Save();
                    g.TranslateTransform(112, 72);
                    g.RotateTransform(15);                                                     // the bike tips down the slope
                    using (var tyre = new Pen(Color.FromArgb(30, 30, 30), 4))
                    { g.DrawEllipse(tyre, -34, -2, 22, 22); g.DrawEllipse(tyre, 10, -2, 22, 22); }
                    Line(-23, 9, -6, -6, Color.FromArgb(230, 60, 40), 4);                    // frame
                    Line(-6, -6, 21, 9, Color.FromArgb(230, 60, 40), 4);
                    Line(-23, 9, 4, 9, Color.FromArgb(230, 60, 40), 4);
                    Line(4, 9, -6, -6, Color.FromArgb(230, 60, 40), 3);
                    Line(18, -10, 21, 9, Color.FromArgb(60, 60, 60), 3);                      // fork
                    Line(-6, -12, 12, -20, Color.FromArgb(40, 90, 200), 6);                  // rider body
                    Line(12, -20, 18, -10, Color.FromArgb(240, 200, 160), 3);                // arm
                    Line(-6, -12, 2, 4, Color.FromArgb(40, 40, 60), 4);                      // leg
                    Circle(18, -26, 7, Color.FromArgb(250, 210, 40));                          // helmet
                    g.Restore(state);
                    foreach (var y in new[] { 52, 62, 72 })                                    // speed lines
                        Line(74, y - 18, 88, y - 14, Color.White, 2);
                    break;
                }
                case "fahrrad-flitzer": // D49: a bike flitting along, the bell going ding
                {
                    Sky(Color.FromArgb(120, 200, 255), Color.FromArgb(225, 245, 255));
                    Sun(30, 26, 15);
                    using (var b = new SolidBrush(Color.FromArgb(110, 200, 90))) g.FillRectangle(b, 0, 92, 220, 26);
                    using (var b = new SolidBrush(Color.FromArgb(200, 190, 170))) g.FillRectangle(b, 0, 96, 220, 8);
                    using (var tyre = new Pen(Color.FromArgb(40, 40, 40), 4))
                    { g.DrawEllipse(tyre, 62, 68, 28, 28); g.DrawEllipse(tyre, 120, 68, 28, 28); }
                    var frame = Color.FromArgb(255, 120, 180);
                    Line(76, 82, 98, 62, frame, 4); Line(98, 62, 134, 82, frame, 4);
                    Line(76, 82, 112, 82, frame, 4); Line(112, 82, 98, 62, frame, 3);
                    Line(130, 56, 134, 82, Color.FromArgb(60, 60, 60), 3);                    // fork
                    Line(122, 54, 138, 54, Color.FromArgb(60, 60, 60), 4);                    // handlebar
                    Circle(140, 50, 5, Color.Gold);                                            // bell
                    Line(94, 58, 104, 58, Color.FromArgb(60, 60, 60), 5);                     // saddle
                    using (var font = new Font("Segoe UI", 11F, FontStyle.Bold))
                        g.DrawString("ding!", font, Brushes.DarkOrange, 150, 26);
                    foreach (var y in new[] { 66, 76, 86 })                                    // speed lines
                        Line(24, y, 52, y, Color.White, 3);
                    break;
                }
                case "katzen-jazzclub": // D56: a cool cat with sunglasses at a piano in a spotlight
                {
                    Sky(Color.FromArgb(45, 25, 70), Color.FromArgb(90, 45, 110));
                    using (var b = new SolidBrush(Color.FromArgb(70, 255, 235, 160)))         // spotlight cone
                        g.FillPolygon(b, new[] { new Point(96, 0), new Point(124, 0), new Point(190, 118), new Point(30, 118) });
                    using (var b = new SolidBrush(Color.FromArgb(25, 25, 30))) g.FillRectangle(b, 22, 70, 120, 40); // piano body
                    using (var b = new SolidBrush(Color.WhiteSmoke)) g.FillRectangle(b, 26, 74, 112, 12);              // white keys
                    using (var b = new SolidBrush(Color.FromArgb(25, 25, 30)))
                        for (var x = 32; x < 136; x += 10) if ((x / 10) % 7 != 2) g.FillRectangle(b, x, 74, 5, 7);    // black keys
                    var fur = Color.FromArgb(240, 150, 60);
                    using (var b = new SolidBrush(fur))
                    {
                        g.FillPolygon(b, new[] { new Point(146, 30), new Point(152, 8), new Point(162, 26) });         // ears
                        g.FillPolygon(b, new[] { new Point(176, 26), new Point(186, 8), new Point(192, 30) });
                        g.FillEllipse(b, 148, 50, 42, 52);                                                              // body
                    }
                    Circle(169, 36, 22, fur);                                                                          // head
                    using (var b = new SolidBrush(Color.FromArgb(20, 20, 25)))                                           // sunglasses
                    { g.FillEllipse(b, 152, 28, 15, 11); g.FillEllipse(b, 171, 28, 15, 11); }
                    Line(165, 33, 173, 33, Color.FromArgb(20, 20, 25), 2);
                    using (var pen = new Pen(Color.FromArgb(90, 40, 20), 2)) g.DrawArc(pen, 162, 40, 14, 9, 20, 140);   // smile
                    Line(152, 76, 132, 76, fur, 6);                                                                    // paw on the keys
                    using (var font = new Font("Segoe UI", 15F, FontStyle.Bold))
                    { g.DrawString("♪", font, Brushes.Gold, 30, 22); g.DrawString("♫", font, Brushes.Gold, 64, 8); }
                    break;
                }
                case "nachtcafe": // D56: a cafe window at night, warm light, a steaming cup
                {
                    Sky(Color.FromArgb(18, 24, 52), Color.FromArgb(45, 55, 95));
                    Circle(196, 20, 10, Color.FromArgb(245, 240, 210));                                               // moon
                    using (var b = new SolidBrush(Color.FromArgb(70, 50, 40))) g.FillRectangle(b, 18, 22, 150, 96);  // cafe front
                    using (var b = new SolidBrush(Color.FromArgb(255, 200, 110))) g.FillRectangle(b, 30, 38, 126, 58); // warm window
                    using (var pen = new Pen(Color.FromArgb(70, 50, 40), 4))
                    { g.DrawLine(pen, 93, 38, 93, 96); g.DrawLine(pen, 30, 67, 156, 67); }                           // window cross
                    using (var b = new SolidBrush(Color.FromArgb(180, 40, 50))) g.FillRectangle(b, 22, 24, 142, 10); // awning
                    using (var b = new SolidBrush(Color.WhiteSmoke)) g.FillRectangle(b, 176, 92, 26, 20);            // cup
                    using (var pen = new Pen(Color.WhiteSmoke, 3)) g.DrawArc(pen, 198, 96, 10, 10, -90, 180);       // handle
                    using (var pen = new Pen(Color.FromArgb(200, 230, 230, 240), 2))                                   // steam
                        foreach (var x in new[] { 182, 190, 198 }) g.DrawBezier(pen, x, 88, x - 5, 80, x + 5, 74, x, 64);
                    break;
                }
                case "vollgas": // #204: a red car racing into the evening sun
                {
                    Sky(Color.FromArgb(120, 40, 90), Color.FromArgb(255, 170, 70));
                    Circle(168, 66, 24, Color.FromArgb(255, 225, 120));                                              // low sun
                    using (var b = new SolidBrush(Color.FromArgb(95, 45, 75)))                                          // hills
                        g.FillPolygon(b, new[] { new Point(0, 74), new Point(50, 54), new Point(110, 76), new Point(170, 60), new Point(220, 74), new Point(220, 90), new Point(0, 90) });
                    using (var b = new SolidBrush(Color.FromArgb(48, 46, 58))) g.FillRectangle(b, 0, 82, 220, 36);     // road
                    for (var x = 8; x < 220; x += 44) Line(x, 111, x + 22, 111, Color.FromArgb(240, 220, 150), 3);
                    var red = Color.FromArgb(225, 45, 40);
                    using (var b = new SolidBrush(red))
                    {
                        g.FillPolygon(b, new[] { new Point(70, 78), new Point(86, 58), new Point(122, 58), new Point(140, 76) }); // roof
                        g.FillPolygon(b, new[] { new Point(54, 76), new Point(140, 74), new Point(172, 82), new Point(174, 96), new Point(54, 96) });
                    }
                    using (var b = new SolidBrush(Color.FromArgb(190, 230, 250)))                                       // windows
                    {
                        g.FillPolygon(b, new[] { new Point(79, 75), new Point(89, 63), new Point(101, 63), new Point(101, 75) });
                        g.FillPolygon(b, new[] { new Point(106, 75), new Point(106, 63), new Point(120, 63), new Point(131, 75) });
                    }
                    foreach (var x in new[] { 78, 150 })
                    { Circle(x, 96, 12, Color.FromArgb(22, 22, 26)); Circle(x, 96, 5, Color.FromArgb(190, 190, 200)); }
                    Circle(170, 85, 4, Color.FromArgb(255, 240, 160));                                                  // headlight
                    using (var b = new SolidBrush(Color.FromArgb(255, 150, 40)))                                        // exhaust flame
                        g.FillPolygon(b, new[] { new Point(54, 88), new Point(34, 84), new Point(42, 91), new Point(28, 95), new Point(54, 95) });
                    foreach (var (y, x) in new[] { (62, 22), (72, 6), (82, 12) }) Line(x, y, x + 30, y, Color.FromArgb(255, 230, 190), 2); // speed lines
                    break;
                }
                case "garagen-krach": // #204: the raccoon of the Garage kit practises behind a half open garage door
                {
                    Sky(Color.FromArgb(28, 34, 62), Color.FromArgb(62, 70, 105));
                    using (var b = new SolidBrush(Color.FromArgb(150, 88, 66))) g.FillRectangle(b, 24, 12, 172, 100);  // brick wall
                    for (var y = 22; y < 112; y += 10) Line(24, y, 196, y, Color.FromArgb(122, 68, 52), 1);
                    using (var b = new SolidBrush(Color.FromArgb(255, 205, 110))) g.FillRectangle(b, 46, 22, 128, 90); // warm light inside
                    for (var i = 0; i < 2; i++)                                                                        // rolled up door
                        using (var b = new SolidBrush(i == 0 ? Color.FromArgb(170, 178, 192) : Color.FromArgb(145, 153, 170))) g.FillRectangle(b, 46, 22 + i * 7, 128, 7);
                    using (var b = new SolidBrush(Color.FromArgb(70, 74, 92))) g.FillRectangle(b, 0, 110, 220, 8);     // driveway
                    using (var raccoon = SimplePictures.Kit("raccoon", UiScaler.Px(74))) g.DrawImage(raccoon, 73, 37, 74, 74);
                    var loud = Color.FromArgb(220, 60, 40);                                                            // noise flying out
                    Line(62, 60, 52, 54, loud, 4); Line(60, 74, 48, 74, loud, 4); Line(62, 88, 52, 94, loud, 4);
                    Line(158, 60, 168, 54, loud, 4); Line(160, 74, 172, 74, loud, 4); Line(158, 88, 168, 94, loud, 4);
                    break;
                }
                case "rueckenwind": // #219: riding along a ridge above the clouds at sunrise, the scarf flies ahead in the tailwind
                {
                    Sky(Color.FromArgb(110, 165, 225), Color.FromArgb(255, 205, 165));
                    Circle(172, 62, 30, Color.FromArgb(90, 255, 240, 190)); Circle(172, 62, 20, Color.FromArgb(255, 236, 160)); // rising sun
                    using (var b = new SolidBrush(Color.FromArgb(150, 150, 195)))                                       // far mountains
                        g.FillPolygon(b, new[] { new Point(100, 88), new Point(138, 62), new Point(160, 78), new Point(192, 56), new Point(220, 74), new Point(220, 118), new Point(100, 118) });
                    var cloud = Color.FromArgb(250, 244, 246);                                                         // sea of clouds
                    foreach (var (x, y, r) in new[] { (118, 106, 16), (142, 100, 18), (168, 104, 17), (194, 98, 19), (218, 104, 18), (130, 114, 18), (182, 116, 20) }) Circle(x, y, r, cloud);
                    using (var b = new SolidBrush(Color.FromArgb(70, 120, 95)))                                         // the ridge
                        g.FillPolygon(b, new[] { new Point(0, 100), new Point(60, 95), new Point(118, 95), new Point(140, 118), new Point(0, 118) });
                    var dark = Color.FromArgb(40, 45, 65); var shirt = Color.FromArgb(230, 80, 60); var skin = Color.FromArgb(245, 205, 165);
                    using (var pen = new Pen(dark, 3)) { g.DrawEllipse(pen, 42, 71, 24, 24); g.DrawEllipse(pen, 86, 71, 24, 24); } // wheels
                    var frame = Color.FromArgb(35, 120, 170);
                    Line(54, 83, 66, 66, frame); Line(66, 66, 91, 65, frame); Line(66, 66, 73, 83, frame); Line(54, 83, 73, 83, frame); Line(73, 83, 91, 65, frame); Line(90, 60, 98, 83, frame);
                    Line(60, 64, 71, 64, dark, 4); Line(90, 59, 97, 57, dark, 3);                                       // saddle, handlebar
                    Line(66, 60, 80, 70, dark, 6); Line(80, 70, 75, 84, dark, 5);                                       // leg
                    Line(66, 60, 79, 40, shirt, 11); Line(80, 43, 93, 57, shirt, 5); Circle(94, 57, 3, skin);           // body, arm
                    Circle(84, 28, 9, skin);
                    using (var b = new SolidBrush(Color.FromArgb(255, 215, 70))) g.FillPie(b, 74, 17, 20, 20, 180, 180); // helmet
                    using (var pen = new Pen(Color.FromArgb(140, 60, 170), 5)) g.DrawBezier(pen, 82, 38, 98, 30, 106, 46, 124, 34); // scarf
                    foreach (var (x, y) in new[] { (8, 40), (22, 54), (4, 70) })                                        // the wind from behind
                        using (var pen = new Pen(Color.White, 2.5f)) g.DrawBezier(pen, x, y, x + 10, y - 6, x + 18, y + 6, x + 30, y);
                    break;
                }
                default:
                    Sky(Color.FromArgb(52, 64, 96), Color.FromArgb(90, 110, 150));
                    using (var font = new Font("Segoe UI", 44F, FontStyle.Bold))
                        g.DrawString("♪", font, Brushes.White, 82, 26);
                    break;
            }
            return bmp;
        }
    }
}
