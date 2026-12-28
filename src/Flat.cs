using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Klaybou
{
    public static class Flat
    {
        static readonly Brush Ink = Look.Solid(0xFF, 0x1A, 0x18, 0x17), White = Look.Solid(0xFF, 0xF4, 0xF2, 0xEC);
        static readonly Brush Gold = Look.Solid(0xFF, 0xF2, 0xB9, 0x33), Ruby = Look.Solid(0xFF, 0xC9, 0x2B, 0x3C), Denim = Look.Solid(0xFF, 0x2F, 0x5F, 0xC4), Hair = Look.Solid(0xFF, 0x4A, 0x2E, 0x20);
        static readonly Brush Night = Look.Solid(0xFF, 0x2B, 0x2B, 0x33), Teal = Look.Solid(0xFF, 0x1F, 0x8F, 0x93), Leather = Look.Solid(0xFF, 0x8A, 0x54, 0x30), Violet = Look.Solid(0xFF, 0x6A, 0x43, 0xC4), Iron = Look.Solid(0xFF, 0xA3, 0xA9, 0xB4), Blush = Look.Solid(0xFF, 0xF2, 0x8B, 0x9E);
        static readonly Brush Leaf = Look.Solid(0xFF, 0x3F, 0x9E, 0x4D), Tangerine = Look.Solid(0xFF, 0xF2, 0x7B, 0x22), Sky = Look.Solid(0xFF, 0x5A, 0xB4, 0xF0), Candy = Look.Solid(0xFF, 0xF0, 0x5C, 0x93), Straw = Look.Solid(0xFF, 0xD9, 0xAE, 0x5E), Cream = Look.Solid(0xFF, 0xF3, 0xDD, 0xB3), Laser = Look.Solid(0xFF, 0x6B, 0xF0, 0x7C), Fur = Look.Solid(0xFF, 0xE8, 0xA0, 0x3C), Wool = Look.Solid(0xFF, 0x7A, 0x6C, 0x64);

        public static int Rate(string clip) { return clip == "work" || clip == "wave" || clip == "talk" || Level.Has(clip) ? 2 : 0; }

        public static ImageSource[] Frames(string clip)
        {
            var frames = new List<ImageSource>();
            for (var i = 0; i < (Rate(clip) > 0 ? 2 : 1); i++) frames.Add(Draw(clip, i, Settings.Worn.Select(w => w.Id).ToArray()));
            return frames.ToArray();
        }

        static ImageSource Draw(string clip, int beat, params string[] worn)
        {
            return Ui.Picture(dc =>
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 48, 48));
                Ui.Lowered(dc, 3, () => Draw(dc, clip, beat, worn));
            });
        }

        static void Draw(DrawingContext dc, string clip, int beat, string[] worn)
        {
            var skin = Settings.Rainbow ? Bands() : Look.Solid(Settings.Color.Color);
            if (Level.Has(clip))
            {
                FlatLevels.Draw(dc, clip, beat, skin);
                return;
            }
            var asleep = clip == "sleep";
            var happy = !asleep && clip != "work" && clip != "wave" && clip != "talk";
            int left = 24, right = 24;
            if (clip == "work") { left = beat == 0 ? 22 : 26; right = beat == 0 ? 26 : 22; }
            if (clip == "wave") left = beat == 0 ? 14 : 18;
            if (happy) left = right = 16;

            if (!asleep) foreach (var id in worn) Behind(dc, id);
            dc.DrawRectangle(skin, null, new Rect(10, 16, 28, 18));
            dc.DrawRectangle(skin, null, new Rect(5, left, 6, 5));
            dc.DrawRectangle(skin, null, new Rect(37, right, 6, 5));
            if (!asleep) foreach (var x in new[] { 12, 17, 28, 33 }) dc.DrawRectangle(skin, null, new Rect(x, 33, 3, 7));

            foreach (var x in new[] { 16, 29 })
            {
                if (asleep) dc.DrawRectangle(Ink, null, new Rect(x - 1, 25, 5, 1.5));
                else if (happy) dc.DrawGeometry(null, Line(Ink, 1.6), Ui.Path("M" + (x - 1) + ",25 L" + (x + 1.5).ToString(System.Globalization.CultureInfo.InvariantCulture) + ",22 L" + (x + 4) + ",25"));
                else dc.DrawRectangle(Ink, null, new Rect(x, 21, 3, 6));
            }
            foreach (var id in worn)
            {
                if (clip == "talk" && Settings.Hats.Any(h => h.Id == id) || asleep && (Settings.Backs.Any(k => k.Id == id) || Settings.Hands.Any(h => h.Id == id))) continue;
                Ui.Lowered(dc, Settings.Hands.Any(h => h.Id == id) ? right - 24 : 0, () => Dress(dc, id));
            }
            if (clip == "talk")
            {
                dc.DrawGeometry(null, Line(White, 2), Ui.Path("M9,24 L9,17 Q9,12 14,12 L34,12 Q39,12 39,17 L39,24"));
                dc.DrawRectangle(White, null, new Rect(7, 21, 4, 7));
                dc.DrawRectangle(White, null, new Rect(37, 21, 4, 7));
            }
            if (asleep) dc.DrawGeometry(null, Line(White, 1.6), Ui.Path("M38,8 L44,8 L38,14 L44,14"));
        }

        static Brush Bands()
        {
            return Ui.Gradient(new Point(5, 16), new Point(43, 34), true, Tint.Bands(0.78, 0.60));
        }

        public static ImageSource Fitting(params string[] worn) { return Draw("work", 0, worn); }

        static void Dots(DrawingContext dc, double size, params object[] dots)
        {
            for (var i = 0; i < dots.Length; i += 3) dc.DrawEllipse((Brush)dots[i], null, new Point(System.Convert.ToDouble(dots[i + 1]), System.Convert.ToDouble(dots[i + 2])), size, size);
        }

        static void Behind(DrawingContext dc, string accessory)
        {
            switch (accessory)
            {
                case "cape":
                    Fill(dc, Ruby, "M12,17 L36,17 L42,40 L6,40 Z");
                    break;
                case "backpack":
                    dc.DrawRoundedRectangle(Leaf, null, new Rect(12, 9, 24, 24), 4, 4);
                    dc.DrawGeometry(null, Line(Tangerine, 1.6), Ui.Path("M21,10 L21,6.5 L27,6.5 L27,10"));
                    break;
                case "jetpack":
                    foreach (var x in new[] { 9, 31 })
                    {
                        dc.DrawRoundedRectangle(Iron, null, new Rect(x, 9, 8, 26), 3, 3);
                        dc.DrawRoundedRectangle(Ruby, null, new Rect(x, 7, 8, 7), 3, 3);
                        Fill(dc, Tangerine, "M" + (x + 1) + ",35 L" + (x + 7) + ",35 L" + (x + 4) + ",43 Z");
                    }
                    break;
                case "angel":
                    Fill(dc, White, "M12,24 Q0,22 1,8 Q5,13 9,13 Q7,9 8,6 Q13,12 14,20 Z M36,24 Q48,22 47,8 Q43,13 39,13 Q41,9 40,6 Q35,12 34,20 Z");
                    break;
                case "bat":
                    Fill(dc, Violet, "M12,24 L8,20 L5,25 L1,20 Q2,10 8,7 L14,17 Z M36,24 L40,20 L43,25 L47,20 Q46,10 40,7 L34,17 Z");
                    break;
                case "butterfly":
                    foreach (var x in new[] { 6, 42 })
                    {
                        dc.DrawEllipse(Tangerine, Line(Night, 1), new Point(x, 14), 5.5, 6.5);
                        dc.DrawEllipse(Candy, Line(Night, 1), new Point(x, 27), 4.5, 4.5);
                        dc.DrawEllipse(Gold, null, new Point(x, 13), 1.8, 1.8);
                    }
                    break;
            }
        }

        static void Dress(DrawingContext dc, string accessory)
        {
            switch (accessory)
            {
                case "crown":
                    Fill(dc, Gold, "M16,16 L16,8 L20,12 L24,7 L28,12 L32,8 L32,16 Z");
                    break;
                case "cap":
                    Fill(dc, Denim, "M13,16 L13,13 Q13,9 18,9 L28,9 Q33,9 33,13 L33,16 Z");
                    dc.DrawRectangle(White, null, new Rect(10, 15, 16, 2.5));
                    break;
                case "tophat":
                    dc.DrawRectangle(Night, null, new Rect(17, 4, 14, 11));
                    dc.DrawRectangle(Ruby, null, new Rect(17, 11, 14, 3));
                    dc.DrawRectangle(Night, null, new Rect(12, 14, 24, 2.5));
                    break;
                case "santa":
                    Fill(dc, Ruby, "M14,15 L24,4 Q33,3 36,9 L32,9 L34,15 Z");
                    dc.DrawRectangle(White, null, new Rect(12, 13, 24, 4));
                    dc.DrawEllipse(White, null, new Point(35.5, 9.5), 2.6, 2.6);
                    break;
                case "beanie":
                    Fill(dc, Teal, "M12,15 Q12,6 24,6 Q36,6 36,15 Z");
                    dc.DrawRectangle(White, null, new Rect(10.5, 13.5, 27, 4));
                    dc.DrawEllipse(White, null, new Point(24, 5), 2.6, 2.6);
                    break;
                case "cowboy":
                    Fill(dc, Leather, "M16,14 L17,6 Q20,4 24,6.5 Q28,4 31,6 L32,14 Z");
                    Fill(dc, Leather, "M7,13 Q12,16 24,15 Q36,16 41,13 Q38,18.5 24,18 Q10,18.5 7,13 Z");
                    dc.DrawRectangle(Hair, null, new Rect(16, 12, 16, 2.4));
                    break;
                case "wizard":
                    Fill(dc, Violet, "M16,15 L25,1 L29,4 L32,15 Z");
                    dc.DrawRectangle(Violet, null, new Rect(10, 14.5, 28, 2.5));
                    dc.DrawRectangle(Gold, null, new Rect(16, 12, 16, 2.5));
                    dc.DrawEllipse(Gold, null, new Point(24.5, 8), 1.2, 1.2);
                    break;
                case "viking":
                    Fill(dc, White, "M13,14 Q6,12 7,4 Q10,9 15,10 Z M35,14 Q42,12 41,4 Q38,9 33,10 Z");
                    Fill(dc, Iron, "M13,16 Q13,7 24,7 Q35,7 35,16 Z");
                    dc.DrawRectangle(Gold, null, new Rect(12, 14.5, 24, 2.5));
                    break;
                case "catears":
                    Fill(dc, Night, "M11,16.5 L13,7 L20,16.5 Z M37,16.5 L35,7 L28,16.5 Z");
                    Fill(dc, Blush, "M13.2,16.5 L14,10.5 L17.8,16.5 Z M34.8,16.5 L34,10.5 L30.2,16.5 Z");
                    break;
                case "halo":
                    dc.DrawEllipse(null, Line(Gold, 2), new Point(24, 9), 8, 2.4);
                    break;
                case "glasses":
                    foreach (var x in new[] { 17.5, 30.5 }) dc.DrawEllipse(null, Line(Ink, 1.4), new Point(x, 24), 4.6, 4.6);
                    dc.DrawLine(Line(Ink, 1.4), new Point(22, 24), new Point(26, 24));
                    break;
                case "moustache":
                    Fill(dc, Hair, "M24,28 Q19,27 15,31 Q20,33 24,30 Q28,33 33,31 Q29,27 24,28 Z");
                    break;
                case "eyepatch":
                    dc.DrawLine(Line(Ink, 1.2), new Point(10, 18), new Point(38, 27));
                    dc.DrawEllipse(Ink, null, new Point(30.5, 24.3), 4.2, 4.4);
                    break;
                case "clown":
                    dc.DrawEllipse(Ruby, null, new Point(24, 27), 3, 3);
                    break;
                case "bow":
                    Fill(dc, Ruby, "M18,29 L24,31.5 L18,34 Z M30,29 L24,31.5 L30,34 Z");
                    break;
                case "scarf":
                    dc.DrawRectangle(Ruby, null, new Rect(9, 30, 30, 4.5));
                    dc.DrawRectangle(Ruby, null, new Rect(29, 33, 5, 7));
                    dc.DrawRectangle(White, null, new Rect(29, 37, 5, 1.6));
                    break;
                case "chef":
                    dc.DrawRectangle(White, null, new Rect(16, 5, 16, 11));
                    dc.DrawEllipse(White, null, new Point(17, 6), 5, 4.5);
                    dc.DrawEllipse(White, null, new Point(24, 4), 6, 5);
                    dc.DrawEllipse(White, null, new Point(31, 6), 5, 4.5);
                    dc.DrawLine(Line(Iron, 0.8), new Point(16, 12.5), new Point(32, 12.5));
                    break;
                case "grad":
                    dc.DrawRectangle(Night, null, new Rect(16, 9, 16, 7));
                    Fill(dc, Ink, "M8,7.5 L24,2.5 L40,7.5 L24,12.5 Z");
                    dc.DrawLine(Line(Gold, 1.2), new Point(38, 8), new Point(38, 14));
                    dc.DrawEllipse(Gold, null, new Point(38, 15), 1.6, 1.6);
                    break;
                case "bunny":
                    foreach (var x in new[] { 17, 31 })
                    {
                        dc.DrawEllipse(White, null, new Point(x, 7.5), 3.6, 9.5);
                        dc.DrawEllipse(Blush, null, new Point(x, 8.5), 1.7, 6.5);
                    }
                    break;
                case "unicorn":
                    Dots(dc, 3.4, Candy, 13, 15, Violet, 18, 14, Sky, 30, 14, Candy, 35, 15);
                    Fill(dc, Gold, "M20.5,15 L24,-1 L27.5,15 Z");
                    dc.DrawLine(Line(Cream, 1.2), new Point(21.8, 10), new Point(26, 8));
                    dc.DrawLine(Line(Cream, 1.2), new Point(22.6, 5.6), new Point(25, 4.2));
                    break;
                case "propeller":
                    Fill(dc, Ruby, "M12,16 Q12,7 24,7 Q36,7 36,16 Z");
                    Fill(dc, Gold, "M20,16 Q20,7 24,7 Q28,7 28,16 Z");
                    dc.DrawRectangle(Night, null, new Rect(23.3, 3, 1.4, 5));
                    dc.DrawEllipse(Sky, null, new Point(18.5, 3), 5.5, 1.6);
                    dc.DrawEllipse(Leaf, null, new Point(29.5, 3), 5.5, 1.6);
                    break;
                case "hardhat":
                    Fill(dc, Gold, "M12,15 Q12,5 24,5 Q36,5 36,15 Z");
                    dc.DrawRoundedRectangle(Gold, null, new Rect(8, 13.5, 32, 3.2), 1.5, 1.5);
                    dc.DrawRectangle(White, null, new Rect(21.5, 8, 5, 4));
                    break;
                case "flowers":
                    dc.DrawRectangle(Leaf, null, new Rect(10, 14, 28, 2.4));
                    Dots(dc, 3, Candy, 12, 14, White, 18, 13, Gold, 24, 13, Sky, 30, 13, Candy, 36, 14);
                    Dots(dc, 1.1, Gold, 12, 14, Gold, 18, 13, Ruby, 24, 13, Gold, 30, 13, Gold, 36, 14);
                    break;
                case "beret":
                    dc.DrawEllipse(Ruby, null, new Point(26, 11), 14, 5);
                    dc.DrawRectangle(Night, null, new Rect(14, 14, 20, 2.2));
                    dc.DrawRectangle(Ruby, null, new Rect(26, 4, 1.6, 3));
                    break;
                case "mohawk":
                    Fill(dc, Candy, "M17,16 L18,6 L22,11 L22,16 Z");
                    Fill(dc, Violet, "M20,16 L24,1 L28,16 Z");
                    Fill(dc, Sky, "M26,16 L26,11 L30,6 L31,16 Z");
                    break;
                case "horns":
                    Fill(dc, Ruby, "M12,17 Q7,10 12,2 Q12,9 18,16 Z M36,17 Q41,10 36,2 Q36,9 30,16 Z");
                    break;
                case "sombrero":
                    Fill(dc, Straw, "M17,13 L19,3 Q24,0 29,3 L31,13 Z");
                    dc.DrawRectangle(Leaf, null, new Rect(17, 10, 14, 2.6));
                    dc.DrawEllipse(Straw, Line(Ruby, 1.3), new Point(24, 14.5), 21, 3);
                    break;
                case "gamer":
                    dc.DrawGeometry(null, Line(Night, 2.6), Ui.Path("M9,24 L9,17 Q9,11 14,11 L34,11 Q39,11 39,17 L39,24"));
                    foreach (var x in new[] { 6, 37 })
                    {
                        dc.DrawRoundedRectangle(Night, null, new Rect(x, 19, 5, 10), 2, 2);
                        dc.DrawRectangle(Sky, null, new Rect(x + 1.8, 21, 1.4, 6));
                    }
                    dc.DrawGeometry(null, Line(Night, 1.2), Ui.Path("M39,29 L36,32 L31,32"));
                    dc.DrawEllipse(Sky, null, new Point(30.5, 32), 1.5, 1.5);
                    break;
                case "jungle":
                    Fill(dc, Hair, "M8,30 L8,17 Q8,8 24,8 Q40,8 40,17 L40,30 L36.5,30 L36.5,20 L33,16.5 L30,20 L27,16.5 L24,19.5 L21,16.5 L18,20 L15,16.5 L11.5,20 L11.5,30 Z");
                    break;
                case "lambskin":
                    Fill(dc, Wool, "M13,16 L15,5 Q16,2.5 24,2.5 Q32,2.5 33,5 L35,16 Z");
                    Dots(dc, 1.3, Hair, 17, 13.5, Hair, 21.5, 14, Hair, 26.5, 14, Hair, 31, 13.5, Hair, 19, 10, Hair, 24, 10.5, Hair, 29, 10, Hair, 18, 6.5, Hair, 22, 6, Hair, 26.5, 6, Hair, 30.5, 6.5);
                    break;
                case "sunnies":
                    dc.DrawRectangle(Ink, null, new Rect(10, 20, 28, 2));
                    foreach (var x in new[] { 13, 26 })
                    {
                        dc.DrawRoundedRectangle(Ink, null, new Rect(x, 20, 9, 7.5), 2, 2);
                        dc.DrawLine(Line(White, 1), new Point(x + 2, 25), new Point(x + 3.6, 22));
                    }
                    break;
                case "hearts":
                    dc.DrawLine(Line(Ruby, 1.4), new Point(20, 23), new Point(28, 23));
                    Fill(dc, Candy, "M17.5,29.5 L12.3,23.5 Q12,19.5 15,19.5 Q17,19.5 17.5,21.5 Q18,19.5 20,19.5 Q23,19.5 22.7,23.5 Z M30.5,29.5 L25.3,23.5 Q25,19.5 28,19.5 Q30,19.5 30.5,21.5 Q31,19.5 33,19.5 Q36,19.5 35.7,23.5 Z");
                    break;
                case "stereo":
                    dc.DrawRectangle(White, null, new Rect(11, 19, 26, 9.5));
                    dc.DrawRectangle(Ruby, null, new Rect(13, 21, 9, 5.5));
                    dc.DrawRectangle(Sky, null, new Rect(26, 21, 9, 5.5));
                    break;
                case "monocle":
                    dc.DrawEllipse(null, Line(Gold, 1.5), new Point(30.5, 24), 4.8, 4.8);
                    dc.DrawLine(Line(Gold, 0.9), new Point(35, 26), new Point(36, 34));
                    break;
                case "beard":
                    Fill(dc, Hair, "M10,24 L14,28 L34,28 L38,24 L38,32 Q34,40 24,41 Q14,40 10,32 Z");
                    dc.DrawRectangle(Blush, null, new Rect(21.5, 31, 5, 1.6));
                    break;
                case "ninja":
                    dc.DrawRectangle(Night, null, new Rect(10, 16, 28, 4));
                    dc.DrawRectangle(Night, null, new Rect(10, 28.5, 28, 5.5));
                    dc.DrawRectangle(Ruby, null, new Rect(10, 18.6, 28, 1.6));
                    Fill(dc, Ruby, "M38,18.6 L45,15.5 L45,18 L38,20.2 Z");
                    break;
                case "vr":
                    dc.DrawRectangle(Night, null, new Rect(10, 21.5, 28, 3));
                    dc.DrawRoundedRectangle(White, null, new Rect(12, 18, 24, 11), 3, 3);
                    dc.DrawRoundedRectangle(Night, null, new Rect(14, 20, 20, 7), 2, 2);
                    dc.DrawRectangle(Sky, null, new Rect(18, 22, 12, 1.2));
                    break;
                case "tie":
                    Fill(dc, Denim, "M22,28 L26,28 L25.4,30.5 L27.4,37 L24,40 L20.6,37 L22.6,30.5 Z");
                    dc.DrawLine(Line(Gold, 1), new Point(21.8, 35.4), new Point(26, 33.4));
                    break;
                case "chain":
                    dc.DrawGeometry(null, Line(Gold, 1.8), Ui.Path("M12,28 Q14,34 24,34.5 Q34,34 36,28"));
                    dc.DrawEllipse(Gold, null, new Point(24, 36), 3.2, 3.2);
                    dc.DrawEllipse(Ruby, null, new Point(24, 36), 1.3, 1.3);
                    break;
                case "medal":
                    Fill(dc, Denim, "M18,27 L21,27 L25,34 L22.5,35 Z");
                    Fill(dc, Ruby, "M30,27 L27,27 L23,34 L25.5,35 Z");
                    dc.DrawEllipse(Gold, null, new Point(24, 36), 3.8, 3.8);
                    dc.DrawEllipse(null, Line(Tangerine, 0.9), new Point(24, 36), 2.2, 2.2);
                    break;
                case "lei":
                    Dots(dc, 2.4, Candy, 11, 30, Gold, 15.3, 31.6, White, 19.6, 32.6, Tangerine, 24, 33, Candy, 28.4, 32.6, Gold, 32.7, 31.6, White, 37, 30);
                    break;
                case "belt":
                    dc.DrawRectangle(Night, null, new Rect(10, 29.5, 28, 4.5));
                    dc.DrawRectangle(Gold, null, new Rect(13.5, 30.3, 4, 3));
                    dc.DrawRectangle(Gold, null, new Rect(30.5, 30.3, 4, 3));
                    dc.DrawEllipse(Gold, null, new Point(24, 31.7), 4.4, 4);
                    dc.DrawEllipse(Ruby, null, new Point(24, 31.7), 1.7, 1.7);
                    break;
                case "loincloth":
                    Fill(dc, Fur, "M9.5,29.5 L38.5,29.5 L38.5,33.5 L33,33.5 L32,37 L29,36 L27,40 L24,36.5 L21,40 L19,36 L16,37 L15,33.5 L9.5,33.5 Z");
                    Dots(dc, 0.9, Hair, 12.5, 31.5, Hair, 18, 32.5, Hair, 22, 35.5, Hair, 26, 32, Hair, 28.5, 34.8, Hair, 35, 31.5);
                    break;
                case "folkshirt":
                    dc.DrawRectangle(White, null, new Rect(10, 28.5, 28, 6));
                    dc.DrawRectangle(Ruby, null, new Rect(17, 31.3, 14, 2.2));
                    Dots(dc, 0.7, Gold, 19, 32.4, Gold, 22.3, 32.4, Gold, 25.7, 32.4, Gold, 29, 32.4);
                    Dots(dc, 0.7, Denim, 19.5, 29.9, Ruby, 22, 29.9, Ruby, 26, 29.9, Denim, 28.5, 29.9);
                    foreach (var x in new[] { 9.5, 31.5 }) dc.DrawRectangle(Leather, null, new Rect(x, 28.3, 7, 6.2));
                    foreach (var x in new[] { 15.7, 30.7 }) dc.DrawRectangle(Cream, null, new Rect(x, 28.3, 1.6, 7));
                    foreach (var x in new[] { 9.5, 31.5 }) dc.DrawRectangle(Cream, null, new Rect(x, 33.9, 7, 1.4));
                    Dots(dc, 1.1, Ruby, 12.6, 31, Ruby, 35.4, 31);
                    break;
                case "tutu":
                    Fill(dc, Candy, "M10,30 L38,30 L44,36 L41,37.5 L38,36 L34.5,38 L31,36 L27.5,38 L24,36 L20.5,38 L17,36 L13.5,38 L10,36 L7,37.5 L4,36 Z");
                    dc.DrawRectangle(White, null, new Rect(10, 29, 28, 1.6));
                    break;
                case "buoy":
                    dc.DrawRoundedRectangle(Gold, null, new Rect(5, 28.5, 38, 7.5), 3.7, 3.7);
                    dc.DrawEllipse(Gold, null, new Point(12, 25), 4, 4);
                    dc.DrawRectangle(Tangerine, null, new Rect(5.8, 25, 3.4, 1.8));
                    dc.DrawEllipse(Ink, null, new Point(10.8, 24), 0.8, 0.8);
                    break;
                case "backpack":
                    foreach (var x in new[] { 13, 32.4 }) dc.DrawRectangle(Leaf, null, new Rect(x, 16, 2.6, 14));
                    break;
                case "jetpack":
                    foreach (var x in new[] { 13, 33 }) dc.DrawRectangle(Night, null, new Rect(x, 16, 2, 14));
                    break;
                case "sword":
                    Fill(dc, Iron, "M42,22 L42,11 L43.5,8.5 L45,11 L45,22 Z");
                    dc.DrawRectangle(Gold, null, new Rect(40, 21.5, 7, 1.8));
                    dc.DrawRectangle(Hair, null, new Rect(42.6, 23, 1.8, 6));
                    break;
                case "saber":
                    dc.DrawRoundedRectangle(Laser, null, new Rect(42.4, 7, 2.4, 15), 1.2, 1.2);
                    dc.DrawRectangle(Iron, null, new Rect(42.1, 21.5, 3, 8));
                    break;
                case "wand":
                    dc.DrawLine(Line(Violet, 1.6), new Point(43.4, 29), new Point(43.4, 15));
                    Fill(dc, Gold, "M43.4,8 L44.6,11.4 L48,11.6 L45.4,13.8 L46.2,17 L43.4,15.2 L40.6,17 L41.4,13.8 L38.8,11.6 L42.2,11.4 Z");
                    break;
                case "pickaxe":
                    dc.DrawLine(Line(Hair, 1.8), new Point(43.4, 31), new Point(43.4, 13));
                    dc.DrawGeometry(null, Line(Sky, 2.4), Ui.Path("M38.4,17 Q43.4,8.5 47,16"));
                    break;
                case "vine":
                    dc.DrawGeometry(null, Line(Leaf, 1.8), Ui.Path("M42.5,34 Q46,28 43.4,23 Q41,18 44,11"));
                    foreach (var y in new[] { 13.5, 18.5, 24.5, 30.5 }) dc.DrawEllipse(Leaf, null, new Point(y == 13.5 || y == 24.5 ? 45.4 : 40.8, y), 2.3, 1.3);
                    break;
                case "moldova":
                    dc.DrawLine(Line(Leather, 1.4), new Point(40, 31), new Point(40, 8));
                    dc.DrawEllipse(Gold, null, new Point(40, 7.6), 1.2, 1.2);
                    dc.DrawRectangle(Denim, null, new Rect(40.7, 9, 2.4, 5.6));
                    dc.DrawRectangle(Gold, null, new Rect(43.1, 9, 2.4, 5.6));
                    dc.DrawRectangle(Ruby, null, new Rect(45.5, 9, 2.4, 5.6));
                    dc.DrawEllipse(Leather, null, new Point(44.3, 11.8), 0.8, 1.4);
                    break;
                case "pad":
                    dc.DrawRoundedRectangle(Night, null, new Rect(37.5, 24, 10.4, 6), 2.5, 2.5);
                    dc.DrawRectangle(White, null, new Rect(39.4, 26.5, 2.8, 0.9));
                    dc.DrawRectangle(White, null, new Rect(40.35, 25.5, 0.9, 2.8));
                    Dots(dc, 0.8, Ruby, 45.8, 27.4, Gold, 44.4, 26.2);
                    break;
                case "balloon":
                    dc.DrawLine(Line(White, 0.8), new Point(43, 27), new Point(42.6, 15));
                    dc.DrawEllipse(Ruby, null, new Point(42.6, 9.5), 4.8, 5.6);
                    dc.DrawEllipse(White, null, new Point(41, 7.4), 0.9, 1.5);
                    break;
                case "cone":
                    Fill(dc, Straw, "M40.4,20 L46.4,20 L43.4,30 Z");
                    dc.DrawEllipse(Candy, null, new Point(43.4, 18.5), 3.5, 3.2);
                    dc.DrawEllipse(Cream, null, new Point(43.4, 14.5), 2.8, 2.7);
                    dc.DrawEllipse(Ruby, null, new Point(43.4, 11.4), 1.2, 1.2);
                    break;
                case "mug":
                    dc.DrawEllipse(null, Line(White, 1.2), new Point(45.4, 25.4), 1.9, 2);
                    dc.DrawRectangle(White, null, new Rect(39, 22, 6.4, 7));
                    dc.DrawRectangle(Hair, null, new Rect(39.8, 22, 4.8, 1.3));
                    dc.DrawEllipse(Ruby, null, new Point(42.2, 26), 1.3, 1.3);
                    break;
                case "cape":
                    dc.DrawLine(Line(Ruby, 2), new Point(11, 17), new Point(24, 31));
                    dc.DrawLine(Line(Ruby, 2), new Point(37, 17), new Point(24, 31));
                    dc.DrawEllipse(Gold, null, new Point(24, 31), 1.8, 1.8);
                    break;
            }
        }

        static void Fill(DrawingContext dc, Brush brush, string shape) { dc.DrawGeometry(brush, null, Ui.Path(shape)); }

        static Pen Line(Brush brush, double width) { return Ui.Pen(brush, width, true); }
    }
}
