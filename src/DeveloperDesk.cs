using System;

namespace PixelDesk
{
    /// <summary>A developer's desk at night: code scrolling on the screens, steam from a cup, the city outside.</summary>
    sealed class DeveloperDesk : Scene
    {
        const int Desk = 206;
        const byte City = 1, Room = 6, Things = 8;
        static readonly int[] code = { 0xC890F0, 0x70C8F8, 0xF0C070, 0x90E090, 0xD8DCE8, 0xF08080 };
        static readonly int[] books = { 0xC85A50, 0x3C8C88, 0xE0A848, 0x5C6CB0, 0x9C5C90, 0x6C9C60, 0xD8D0B8 };

        public override string Name { get { return "Developer desk"; } }
        public override bool Spans { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = City;
            Kit.Sky(c, new[] { 0x10163C, 0x1C2458, 0x343476, 0x5C4888, 0x8C5C90 }, 150, 1.1);
            for (int s = 0; s < screens; s++) { Towers(c, s * Canvas.W, 1, 72, 15, 0x3C3C74, 0.2); Towers(c, s * Canvas.W, 2, 96, 21, 0x242858, 0.34); }
            c.Layer = Room;
            for (int y = 0; y < Canvas.H; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    int at = x % Canvas.W;
                    bool glass = at > 150 && at < 402 && y > 18 && y < 134;
                    if (glass && !(at > 274 && at < 279)) continue;
                    bool frame = at > 143 && at < 409 && y > 11 && y < 141;
                    c.Set(x, y, frame ? (at == 144 || y == 12 || at == 279 ? 0x8C7CA8 : 0x4C4070) : Canvas.Tone(new[] { 0x1C1838, 0x28224A, 0x383060 }, 0.62 - y * 0.0016 - Math.Abs(at - 250) * 0.0009, x, y));
                }
            for (int s = 0; s < screens; s++)
            {
                int o = s * Canvas.W;
                c.Box(o + 138, 140, 276, 4, 0x6C5C90); c.Box(o + 138, 140, 276, 1, 0xA090C0);
                Shelf(c, o + 12, 62, 108, s * 2 + 1); Shelf(c, o + 12, 112, 108, s * 2 + 2);
                if (s == 0) Poster(c, 428, 30); else Clock(c, o + 446, 62);
            }
            for (int y = Desk; y < Canvas.H; y++) for (int x = 0; x < c.Width; x++) { int at = x % Canvas.W; c.Set(x, y, y == Desk ? 0xD89C74 : y < Desk + 6 ? 0x9C6450 : y < Desk + 8 ? 0x3C2434 : y > 262 ? 0x18122C : at < 84 || at > 396 ? (at == 83 || at == 397 ? 0x7C5048 : (y - Desk) % 21 == 19 ? 0x2C1C30 : 0x5C3C44) : 0x201A3A); }
            for (int s = 0; s < screens; s++) foreach (int x in new[] { 40, 438 }) for (int y = 220; y < 262; y += 21) c.Box(s * Canvas.W + x - 7, y, 14, 2, 0xD0A870); // drawer handles
            c.Layer = Things;
            for (int s = 1; s < screens; s++) MusicCorner(c, s * Canvas.W);
            Monitor(c, 142, 122, 118, 70); Monitor(c, 268, 128, 92, 62);
            c.Box(176, 200, 82, 6, 0x2C2C48); c.Box(176, 200, 82, 1, 0x7078A0); for (int i = 0; i < 26; i++) { c.Box(178 + i * 3, 202, 2, 1, 0x9098BC); c.Box(178 + i * 3, 204, 2, 1, 0x7078A0); } // keyboard
            c.Box(270, 201, 10, 5, 0x3C3C5C); c.Box(271, 200, 8, 1, 0x8088B0);
            c.Box(300, 192, 13, 14, 0xE8E0D8); c.Box(300, 192, 3, 14, 0xFFFFFF); c.Box(310, 192, 3, 14, 0xA8A0B0); c.Box(313, 195, 4, 2, 0xC8C0C8); c.Box(315, 196, 2, 6, 0xC8C0C8); c.Box(313, 201, 3, 2, 0xA8A0B0); c.Box(302, 192, 9, 1, 0x5C3830); c.Box(303, 198, 6, 4, 0xE07060); // cup
            c.Box(376, 150, 44, 56, 0x181830); c.Box(376, 150, 44, 1, 0x6068A0); c.Box(376, 150, 1, 56, 0x484C80); c.Box(380, 154, 36, 48, 0x0C0C1C); // PC case
            c.Box(98, 203, 26, 3, 0x3C3C5C); c.Line(110, 203, 104, 170, 0x8088B0); c.Line(111, 203, 105, 170, 0x5C6090); c.Line(104, 170, 126, 152, 0x8088B0); c.Line(105, 171, 127, 153, 0x5C6090); // lamp
            for (int j = 0; j < 10; j++) c.Box(120 - j / 2 + j, 150 + j, 12 + j, 1, j < 2 ? 0xF0A060 : 0xD07048);
            c.Box(125, 160, 18, 2, 0xFFF0B8);
            c.Box(30, 186, 24, 20, 0xE0D8D0); c.Box(30, 186, 5, 20, 0xFFFFFF); c.Box(49, 186, 5, 20, 0xA8A0B0); c.Box(28, 184, 28, 3, 0xF0E8E0);
            for (int k = 0; k < 12; k++) { double a = -2.95 + k * 0.255, r = 24 + k % 4 * 6; c.Line(42, 184, 42 + Math.Cos(a) * r * 0.9, 184 + Math.Sin(a) * r, 0x2C7058); c.Disc(42 + Math.Cos(a) * r * 0.9, 184 + Math.Sin(a) * r, 3.4, k % 2 == 0 ? 0x4CA070 : 0x347C60); c.Set((int)(41 + Math.Cos(a) * r * 0.9), (int)(182 + Math.Sin(a) * r), 0x90D098); }
            c.Box(440, 196, 26, 10, 0x3C6C80); c.Box(440, 196, 26, 1, 0x70A4B0); c.Box(442, 190, 25, 6, 0xC05850); c.Box(442, 190, 25, 1, 0xE88878); c.Box(439, 186, 24, 4, 0xE0C080);
        }

        static void Towers(Canvas c, int o, int seed, int baseTop, int width, int rgb, double lit)
        {
            for (int x = o + 140; x < o + 412; x++)
            {
                int k = x / width, top = baseTop - (int)(Canvas.Hash(k, seed) * 46) + 10;
                for (int y = top; y < 140; y++)
                {
                    bool window = x % 4 == 1 && y % 5 > 2 && x % width > 1 && y > top + 3;
                    c.Set(x, y, window ? (Canvas.Hash(x, y / 5 + seed * 90) < lit ? (Canvas.Hash(y / 5, x) > 0.3 ? 0xF8C878 : 0x90D0E8) : Canvas.Mix(rgb, 0x080C28, 0.4)) : x % width == 0 || y == top ? Canvas.Mix(rgb, 0x9C8CC8, 0.35) : rgb);
                }
            }
        }

        static void Shelf(Canvas c, int x, int y, int w, int seed)
        {
            c.Box(x, y, w, 4, 0x9C6450); c.Box(x, y, w, 1, 0xD89C74); c.Box(x + 8, y + 4, 3, 6, 0x5C3C44); c.Box(x + w - 11, y + 4, 3, 6, 0x5C3C44);
            int at = x + 4;
            for (int k = 0; at < x + w - 34; k++)
            {
                int bw = 4 + (int)(Canvas.Hash(k, seed) * 4), h = 19 + (int)(Canvas.Hash(k, seed + 5) * 11), rgb = books[(int)(Canvas.Hash(k, seed + 9) * books.Length)];
                c.Box(at, y - h, bw, h, rgb); c.Box(at, y - h, 1, h, Canvas.Mix(rgb, 0xFFFFFF, 0.35)); c.Box(at + bw - 1, y - h, 1, h, Canvas.Mix(rgb, 0x181030, 0.5)); c.Box(at + 1, y - h + 4, bw - 2, 2, 0xF0E0B0);
                at += bw;
            }
            if (seed % 4 == 1) { c.Box(x + w - 25, y - 15, 15, 15, 0xE0D8D0); c.Box(x + w - 22, y - 12, 9, 7, 0x203848); c.Set(x + w - 20, y - 10, 0x60F0F0); c.Set(x + w - 16, y - 10, 0x60F0F0); c.Box(x + w - 18, y - 19, 1, 4, 0xA8A0B0); c.Set(x + w - 18, y - 20, 0xF06060); } // small robot
            else { c.Disc(x + w - 18, y - 9, 8, 0x3C88B8); c.Disc(x + w - 20, y - 10, 3, 0x68B070); c.Disc(x + w - 15, y - 6, 2, 0x68B070); c.Box(x + w - 22, y - 1, 9, 1, 0xD0A870); } // globe
        }

        static void Clock(Canvas c, int x, int y)
        {
            c.Disc(x, y, 15, 0x100C24); c.Disc(x, y, 14, 0xD89C74); c.Disc(x, y, 12, 0xF0E8E0);
            for (int k = 0; k < 12; k++) c.Set((int)Math.Round(x + Math.Cos(k * Math.PI / 6) * 10), (int)Math.Round(y + Math.Sin(k * Math.PI / 6) * 10), 0x4C4070);
            c.Line(x, y, x - 5, y - 4, 0x28224A); c.Line(x, y, x + 7, y - 5, 0x28224A); c.Set(x, y, 0xE07060);
        }

        const int TankX = 288, TankY = 154, TankW = 100, TankH = 46;

        /// <summary>The next desk: a wide screen for music, a keyboard with piano keys, speakers, a fish tank, and a plant.</summary>
        static void MusicCorner(Canvas c, int o)
        {
            Monitor(c, o + 120, 128, 126, 62);
            foreach (int x in new[] { 90, 254 }) // speakers
            {
                c.Box(o + x, 164, 22, 42, 0x181830); c.Box(o + x, 164, 22, 1, 0x6068A0); c.Box(o + x, 164, 1, 42, 0x484C80);
                c.Disc(o + x + 11, 174, 4, 0x3C4070); c.Disc(o + x + 11, 174, 1.5, 0x8088B0); c.Disc(o + x + 11, 191, 8, 0x3C4070); c.Disc(o + x + 11, 191, 4, 0x24284C); c.Disc(o + x + 11, 191, 1.5, 0x8088B0);
            }
            c.Box(o + 124, 198, 118, 8, 0x2C2C48); c.Box(o + 124, 198, 118, 1, 0x7078A0);
            for (int i = 0; i < 28; i++) { c.Box(o + 128 + i * 4, 201, 3, 4, 0xF0E8E0); if (i % 7 != 2 && i % 7 != 6) c.Box(o + 130 + i * 4, 201, 2, 2, 0x181428); }
            c.Box(o + TankX - 3, TankY - 5, TankW + 6, 5, 0x3C3C5C); c.Box(o + TankX - 3, TankY - 5, TankW + 6, 1, 0x8088B0);
            c.Box(o + TankX - 2, TankY, TankW + 4, TankH + 2, 0x6C84A8); c.Box(o + TankX - 3, TankY + TankH + 2, TankW + 6, 4, 0x3C3C5C);
            for (int j = 0; j < TankH; j++) for (int i = 0; i < TankW; i++) c.Set(o + TankX + i, TankY + j, j > TankH - 6 - Canvas.Noise(i * 0.13, 3) * 5 ? (Canvas.Hash(i, j) > 0.6 ? 0xE8C890 : 0xB88C68) : Canvas.Tone(new[] { 0x3CA0C8, 0x2874A8, 0x1C4C84 }, j / (double)TankH, i, j));
            for (int k = 0; k < 6; k++) { int x = o + TankX + 60 + k * 3; c.Box(x, TankY + TankH - 9 - k % 3 * 4, 3, 6 + k % 3 * 4, k % 2 == 0 ? 0x7C6C8C : 0x5C5074); } // rocks
            c.Box(o + 428, 188, 26, 18, 0xC87850); c.Box(o + 428, 188, 5, 18, 0xF0A070); c.Box(o + 426, 185, 30, 4, 0xD88858); // plant with long leaves
            for (int k = 0; k < 13; k++) { double a = -2.7 + k * 0.18, r = 34 + k * 7 % 5 * 7; for (int i = 0; i < 3; i++) c.Line(o + 440 + i, 186, o + 440 + Math.Cos(a) * r * 0.8 + i * 0.4, 186 + Math.Sin(a) * r, i == 0 ? 0x90D098 : k % 2 == 0 ? 0x4CA070 : 0x347C60); }
            c.Box(o + 26, 199, 34, 7, 0x3C6C80); c.Box(o + 26, 199, 34, 1, 0x70A4B0); c.Box(o + 30, 193, 30, 6, 0xE0C080); c.Box(o + 30, 193, 30, 1, 0xF8E0A8); // books
        }

        static void MusicScreen(Canvas c, int o, int t)
        {
            for (int row = 0; row < 5; row++) // coloured notes slide towards the line in the middle
            {
                int y = 131 + row * 7;
                c.Box(o + 122, y, 14, 5, 0x3C4468); c.Box(o + 124, y + 1, 6, 1, code[row]);
                for (int k = 0; k < 12; k++)
                {
                    int slot = k + t / 24, x = 138 + k * 10 - t % 24 * 10 / 24;
                    if (Canvas.Hash(slot, row + 60) < 0.45) continue;
                    int left = Math.Max(138, x), right = Math.Min(244, x + 8);
                    if (right > left) c.Box(o + left, y, right - left, 5, x < 192 ? code[row] : Canvas.Mix(code[row], 0x141A30, 0.45));
                }
            }
            c.Box(o + 192, 130, 1, 36, 0xFFFFFF);
            for (int k = 0; k < 24; k++) { int h = 2 + (int)(Canvas.Noise(t * 0.09, k * 1.7) * 19); c.Box(o + 123 + k * 5, 189 - h, 4, h, h > 15 ? 0xF08080 : h > 9 ? 0xF0C070 : 0x70C8F8); }
        }

        static void FishTank(Canvas c, int o, int t)
        {
            for (int k = 0; k < 5; k++) // weed
                for (int j = 0; j < 14 + k * 5 % 11; j++) c.Box(o + TankX + 8 + k * 6 + (int)Math.Round(Math.Sin(t * 0.05 + k - j * 0.2) * j * 0.12), TankY + TankH - 6 - j, 2, 1, j % 5 < 2 ? 0x90D098 : 0x3C9468);
            string[] fish = { "..aa...", "aaaaa.a", "akaaaaa", "aaaaa.a", "..aa..." };
            for (int k = 0; k < 4; k++)
            {
                double way = (t * (0.16 + k * 0.05) + k * 47) % 172; // there and back
                bool right = way < 86;
                Kit.Stamp(c, o + TankX + 3 + (int)(right ? way : 172 - way), TankY + 6 + k * 7 + (int)Math.Round(Math.Sin(t * 0.05 + k * 2) * 2), fish, "ak", new[] { new[] { 0xF89040, 0xF8D848, 0xF070A0, 0x80F0E0 }[k], 0x182040 }, right);
            }
            for (int k = 0; k < 6; k++) { double age = (t * 0.6 + k * 7) % 38; c.Blend(o + TankX + 88 + (int)Math.Round(Math.Sin(age * 0.3 + k)), TankY + TankH - 6 - (int)age, 0xE0FCFC, 0.8); }
            c.Glow(o + TankX + TankW / 2, TankY + 20, 66, 0x40B0E0, 0.24);
            for (int i = 0; i < TankW; i++) if (Canvas.Noise(i * 0.12 + t * 0.03, t * 0.02) > 0.6) c.Add(o + TankX + i, TankY + 1, 0xE0FFFF, 0.5);
        }

        static void Poster(Canvas c, int x, int y)
        {
            c.Box(x - 1, y - 1, 40, 56, 0x100C24);
            for (int j = 0; j < 54; j++) for (int i = 0; i < 38; i++) c.Set(x + i, y + j, (i - 19) * (i - 19) + (j - 22) * (j - 22) < 130 && (j < 22 || j % 3 != 0) ? Canvas.Mix(0xFFE070, 0xF06890, Math.Max(0, (j - 12) / 22.0)) : j > 34 ? ((i - 19) * 8 / (j - 32) % 4 == 0 || (j - 34) * (j - 34) / 12 % 3 == 0 ? 0x50D8E8 : 0x2C1C5C) : 0x3C2470);
        }

        static void Monitor(Canvas c, int x, int y, int w, int h)
        {
            c.Box(x + w / 2 - 6, y + h, 12, 10, 0x2C2C48); c.Box(x + w / 2 - 17, y + h + 10, 34, 3, 0x4C4C70); c.Box(x + w / 2 - 17, y + h + 10, 34, 1, 0x8088B0);
            c.Box(x - 3, y - 3, w + 6, h + 6, 0x181828); c.Box(x - 3, y - 3, w + 6, 1, 0x6068A0); c.Box(x, y, w, h, 0x141A30);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = City;
            for (int s = 0; s < Kit.Screens(c); s++) for (int k = 0; k < 26; k++) // city windows switching on and off
            {
                int turn = (t + k * 61) / (150 + k * 9) + s * 1000, x = s * Canvas.W + 152 + (int)(Canvas.Hash(k, turn) * 62) * 4, y = 78 + (int)(Canvas.Hash(turn, k + 40) * 12) * 5;
                x += (1 - x % 4 + 4) % 4; y += 3 - y % 5;
                c.Box(x, y, 1, 2, k % 3 == 0 ? 0x242858 : 0xF8C878);
            }
            Kit.Stars(c, 60, 801, 60, t, 0.7);
            double plane = c.Width - 40 - t * 0.35 % (c.Width + 320); c.Set((int)plane, 40, 0xE0E0F0); if (t % 26 < 5) c.Glow(plane, 40, 4, 0xFF5050, 0.9);
            c.Layer = Things;
            for (int s = 1; s < Kit.Screens(c); s++) { MusicScreen(c, s * Canvas.W, t); FishTank(c, s * Canvas.W, t); c.Glow(s * Canvas.W + 183, 158, 78, 0x9050D8, 0.2 + 0.02 * Math.Sin(t * 0.17)); }
            Code(c, 142, 122, 118, 70, t, 0); Code(c, 268, 128, 92, 40, t / 2, 50);
            for (int i = 0; i < 92; i++) { int h = 2 + (int)(Canvas.Noise((i + t * 0.4) * 0.09, 6) * 16); for (int j = 0; j < h; j++) c.Set(268 + i, 189 - j, j == h - 1 ? 0x80F0C8 : 0x1C4C54); } // graph under the second editor
            c.Glow(200, 156, 78, 0x4C78D8, 0.2 + 0.02 * Math.Sin(t * 0.13));
            c.Glow(134, 170, 46, 0xFFB860, 0.42);
            for (int i = -30; i <= 34; i++) c.Add(134 + i, Desk, 0xFFB860, 0.5 * (1 - Math.Abs(i) / 34.0));
            Kit.Smoke(c, 306, 189, t, 6, 0.46, 0, 0xE0E0F0, 0.3);
            for (int f = 0; f < 2; f++) // PC fans with changing colours
            {
                int cx = 398, cy = 166 + f * 23;
                for (int a = 0; a < 40; a++)
                {
                    double an = a * Math.PI / 20, hue = an + t * 0.05 + f;
                    int rgb = Canvas.Mix(Canvas.Mix(0xF050A0, 0x40D0F8, 0.5 + 0.5 * Math.Sin(hue)), 0x9060F8, 0.3);
                    c.Set((int)Math.Round(cx + Math.Cos(an) * 9.5), (int)Math.Round(cy + Math.Sin(an) * 9.5), rgb);
                    if (a % 8 == 0) c.Line(cx, cy, cx + Math.Cos(an + t * 0.7) * 7, cy + Math.Sin(an + t * 0.7) * 7, 0x3C4070);
                }
                c.Glow(cx, cy, 17, 0x8060F0, 0.3);
            }
            SleepingCat(c, 340, Desk, t);
        }

        static void Code(Canvas c, int x, int y, int w, int h, int t, int seed)
        {
            const int Line = 5, Write = 46;
            int typed = t / Write, rows = h / Line;
            for (int r = 0; r < rows; r++)
            {
                int n = typed + r + seed, top = y + 2 + r * Line, indent = (int)(Canvas.Noise(n * 0.45, seed) * 5) * 4, at = x + 9 + indent;
                bool last = r == rows - 1;
                double shown = last ? (t % Write) / (Write * 0.8) : 1;
                c.Box(x + 2, top, 3, 2, 0x3C4468);
                if (Canvas.Hash(n, 1) < 0.12) continue; // blank line
                int end = at;
                for (int k = 0; k < 2 + (int)(Canvas.Hash(n, 2) * 5); k++)
                {
                    int len = 4 + (int)(Canvas.Hash(n, k + 3) * 15);
                    if (at + len > x + w - 4 || at - x - 9 > shown * (w - 16)) break;
                    c.Box(at, top, len, 2, code[(int)(Canvas.Hash(n, k + 20) * code.Length)]);
                    at += len + 3; end = at;
                }
                if (last && t / 9 % 2 == 0) c.Box(end, top - 1, 2, 4, 0xFFFFFF);
            }
        }

        static void SleepingCat(Canvas c, int x, int foot, int t)
        {
            int breath = Math.Sin(t * 0.055) > 0 ? 1 : 0;
            for (int i = -15; i <= 15; i++) for (int j = 0; j < 9 + breath; j++) if (i * i / 225.0 + j * j / (82.0 + breath * 18) <= 1) c.Set(x + i, foot - 1 - j, (i + j / 2 + 60) % 7 < 2 && j > 3 ? 0xB86838 : j < 2 ? 0xB87850 : 0xE8985C);
            c.Disc(x - 12, foot - 5, 5, 0xF0A468); c.Box(x - 16, foot - 12, 2, 3, 0xE8985C); c.Box(x - 10, foot - 12, 2, 3, 0xE8985C); c.Box(x - 15, foot - 5, 2, 1, 0x4C2C30); c.Box(x - 11, foot - 5, 2, 1, 0x4C2C30); c.Set(x - 13, foot - 3, 0xE07080);
            for (int i = 0; i < 17; i++) c.Box(x + 14 - i, foot - 2 - (i < 3 ? 3 - i : 0), 1, 2, i % 5 < 2 ? 0xB86838 : 0xE8985C);
        }
    }
}
