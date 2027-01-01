using System;
using System.Collections.Generic;
using System.IO;

namespace PixelDesk
{
    /// <summary>
    /// One of the user's own pictures as pixel art, from the folder "pictures". It stands still, except for one small movement.
    /// With several screens it stands on the main one, and its scenery, from "pictures\scenery", goes on over the others.
    /// The file holds the pixels, one byte for each that marks what may move, the kind of movement, and then the numbers it needs.
    /// </summary>
    sealed class PictureScene : Scene
    {
        enum Movement { Ripples = 1, Turning = 2, Fire = 3, Glow = 4, Lightning = 5, Embers = 6 }

        /// <summary>A pixel that moves: where it is, its direction away from the middle, its distance, and how strongly it moves.</summary>
        struct Spot { public int At; public float X, Y, Far, Strength; }

        const int Slot = 70; // frames in which lightning may strike once
        const double Flat = 0.45, Reach = 175; // rings on water, seen at an angle; how far they go
        const int Head = Canvas.W * Canvas.H * 5;
        readonly string file, name;
        byte[] mark;
        int[] numbers;
        Movement kind;
        Spot[] spots;
        PicturePart part; // only with several screens
        readonly List<Side> sides = new List<Side>();

        /// <summary>Scenery that also has a lit version, shown while lightning strikes.</summary>
        struct Side { public int Screen; public uint[] Dark, Lit; }

        public PictureScene(PictureScene same) : this(same.file) { }
        PictureScene(string file) { this.file = file; name = Path.GetFileNameWithoutExtension(file); }

        public override string Name { get { return name; } }

        public static List<PictureScene> All()
        {
            var all = new List<PictureScene>();
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pictures");
            if (Directory.Exists(folder)) foreach (string f in Directory.GetFiles(folder, "*.pix")) if (new FileInfo(f).Length > Head + 4) all.Add(new PictureScene(f));
            return all;
        }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            part = null;
            sides.Clear();
            if (screens == 1) { DrawPicture(c); return; }
            List<Display> real = Native.Screens();
            int main = real.Count == screens ? Math.Max(0, real.FindIndex(d => d.Main)) : 0;
            part = new PicturePart(this, c, main);
            for (int s = 0; s < screens; s++) if (s != main) Scenery(c, s, main);
        }

        /// <summary>The side picture starts at the edge of the main one. The next screen out gets its mirror image, so the edges always meet.</summary>
        void Scenery(Canvas c, int s, int main)
        {
            string side = Path.Combine(Path.GetDirectoryName(file), "scenery", name + (s < main ? ".left" : ".right"));
            bool turned = Math.Abs(s - main) % 2 == 0;
            uint[] from = part.Still.Px, lit = null;
            if (File.Exists(side) && new FileInfo(side).Length >= from.Length * 4)
            {
                byte[] all = File.ReadAllBytes(side);
                from = new uint[from.Length];
                Buffer.BlockCopy(all, 0, from, 0, from.Length * 4);
                if (all.Length == from.Length * 8) { lit = new uint[from.Length]; Buffer.BlockCopy(all, from.Length * 4, lit, 0, from.Length * 4); }
            }
            else turned = !turned; // no scenery: the picture itself, mirrored
            if (turned) { from = Mirrored(from); if (lit != null) lit = Mirrored(lit); }
            for (int y = 0; y < Canvas.H; y++) Buffer.BlockCopy(from, y * Canvas.W * 4, c.Px, (y * c.Width + s * Canvas.W) * 4, Canvas.W * 4);
            if (lit != null) sides.Add(new Side { Screen = s, Dark = from, Lit = lit });
        }

        static uint[] Mirrored(uint[] from)
        {
            var to = new uint[from.Length];
            for (int i = 0; i < to.Length; i++) to[i] = from[i / Canvas.W * Canvas.W + Canvas.W - 1 - i % Canvas.W];
            return to;
        }

        public void DrawPicture(Canvas c)
        {
            byte[] all = File.ReadAllBytes(file);
            Buffer.BlockCopy(all, 0, c.Px, 0, c.Px.Length * 4);
            mark = new byte[c.Px.Length];
            Buffer.BlockCopy(all, c.Px.Length * 4, mark, 0, mark.Length);
            kind = (Movement)BitConverter.ToInt32(all, Head);
            numbers = new int[(all.Length - Head) / 4 - 1];
            Buffer.BlockCopy(all, Head + 4, numbers, 0, numbers.Length * 4);
            var found = new List<Spot>();
            for (int y = 0; y < Canvas.H; y++)
                for (int x = 0; x < Canvas.W; x++)
                {
                    int at = y * Canvas.W + x;
                    if (mark[at] == 0) continue;
                    var s = new Spot { At = at, Strength = mark[at] / 255f };
                    if (kind == Movement.Ripples || kind == Movement.Turning)
                    {
                        double flat = kind == Movement.Ripples ? Flat : 1, dx = x - numbers[0], dy = (y - numbers[1]) / flat, far = Math.Sqrt(dx * dx + dy * dy);
                        if (far < 1 || kind == Movement.Ripples && far > Reach) continue;
                        s.X = (float)(kind == Movement.Turning ? dx : dx / far); s.Y = (float)(kind == Movement.Turning ? dy : dy / far * flat); s.Far = (float)far;
                        if (kind == Movement.Ripples) s.Strength = (float)(Math.Min(1, far / 14) * Math.Pow(1 - far / Reach, 0.7));
                    }
                    found.Add(s);
                }
            spots = found.ToArray();
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            if (part == null) { MovePicture(c, still, t); return; }
            part.Move(c, t);
            foreach (Side s in sides)
            {
                double flash = Flash(t + 47 + s.Screen * 19, Slot, 2 + s.Screen);
                if (flash < 0.05) continue;
                for (int y = 0; y < Canvas.H; y++)
                    for (int x = 0; x < Canvas.W; x++)
                    {
                        int i = y * Canvas.W + x;
                        if (s.Lit[i] != s.Dark[i]) c.Px[y * c.Width + s.Screen * Canvas.W + x] = flash > 0.9 ? s.Lit[i] : 0xFF000000u | (uint)Canvas.Mix((int)(s.Dark[i] & 0xFFFFFF), (int)(s.Lit[i] & 0xFFFFFF), Math.Ceiling(flash * 5) / 5);
                    }
            }
        }

        public void MovePicture(Canvas c, Canvas still, int t)
        {
            switch (kind)
            {
                case Movement.Ripples: Ripples(c, still, t); break;
                case Movement.Turning: Turning(c, still, t); break;
                case Movement.Fire: Fire(c, still, t); break;
                case Movement.Glow: Glow(c, t); break;
                case Movement.Lightning: Lightning(c, still, t); break;
                case Movement.Embers: Embers(c, t); break;
            }
        }

        /// <summary>The still pixel there, or the one at "at" if this place may not move, so that nothing is smeared.</summary>
        int Take(Canvas still, int x, int y, int at)
        {
            int from = x < 0 || y < 0 || x >= Canvas.W || y >= Canvas.H ? at : y * Canvas.W + x;
            return (int)(still.Px[mark[from] != 0 ? from : at] & 0xFFFFFF);
        }

        static int Round(double v) { return (int)Math.Round(v); }

        void Ripples(Canvas c, Canvas still, int t)
        {
            int light = numbers[2]; // the colour on top of a ring
            var wave = new double[(int)Reach * 4 + 8]; // depends only on the distance, so work it out once per frame
            for (int k = 0; k < wave.Length; k++) wave[k] = Math.Sin(k / 4.0 * 0.36 - t * 0.17);
            foreach (Spot s in spots)
            {
                double w = wave[(int)(s.Far * 4)], push = w * 3.4 * s.Strength, crest = (w - 0.72) * 2.2 * s.Strength;
                int rgb = Take(still, s.At % Canvas.W + Round(s.X * push), s.At / Canvas.W + Round(s.Y * push), s.At);
                c.Px[s.At] = 0xFF000000u | (uint)(crest > 0.1 ? Canvas.Mix(rgb, light, crest > 0.4 ? 0.42 : 0.22) : rgb);
            }
        }

        /// <summary>
        /// Two copies of the still picture each move a short way and start again; one fades in while the other fades out, so the movement never seems to end.
        /// </summary>
        void Turning(Canvas c, Canvas still, int t)
        {
            const int Lap = 110;
            const double Far = 0.34;
            double a = t % Lap / (double)Lap, b = (a + 0.5) % 1, weight = Math.Abs(2 * a - 1); // the share of the second copy
            double ca = Math.Cos((a - 0.5) * Far), sa = Math.Sin((a - 0.5) * Far), cb = Math.Cos((b - 0.5) * Far), sb = Math.Sin((b - 0.5) * Far);
            foreach (Spot s in spots)
            {
                int one = Take(still, numbers[0] + Round(s.X * ca + s.Y * sa), numbers[1] + Round(s.Y * ca - s.X * sa), s.At), two = Take(still, numbers[0] + Round(s.X * cb + s.Y * sb), numbers[1] + Round(s.Y * cb - s.X * sb), s.At);
                c.Px[s.At] = 0xFF000000u | (uint)Canvas.Mix(one, two, weight);
            }
        }

        void Fire(Canvas c, Canvas still, int t)
        {
            const int Lap = 26, Rise = 9;
            double a = t % Lap / (double)Lap, b = (a + 0.5) % 1, weight = Math.Abs(2 * a - 1), heat = 0.10 + 0.10 * Canvas.Noise(t * 0.16, 4);
            foreach (Spot s in spots)
            {
                int x = s.At % Canvas.W, y = s.At / Canvas.W, sway = Round(Math.Sin(y * 0.24 + t * 0.21) * 1.6 + Math.Sin(x * 0.19 - t * 0.13));
                int rgb = Canvas.Mix(Take(still, x + sway, y + Round((a - 0.5) * Rise), s.At), Take(still, x + sway, y + Round((b - 0.5) * Rise), s.At), weight);
                double flare = heat + (Canvas.Noise(x * 0.09, y * 0.09 + t * 0.13) - 0.5) * 0.5;
                c.Px[s.At] = 0xFF000000u | (uint)(flare > 0 ? Canvas.Mix(rgb, 0xFFF090, flare) : Canvas.Mix(rgb, 0xD03A10, -flare));
            }
        }

        /// <summary>Numbers: x, y, size and colour of each light.</summary>
        void Glow(Canvas c, int t)
        {
            double pulse = 0.5 + 0.5 * Math.Sin(t * 0.055);
            c.Layer = 255;
            for (int k = 0; k + 3 < numbers.Length; k += 4)
            {
                c.Glow(numbers[k], numbers[k + 1], numbers[k + 2] * (0.8 + pulse * 0.3), numbers[k + 3], 0.12 + pulse * 0.62);
                c.Glow(numbers[k], numbers[k + 1], numbers[k + 2] * 0.42, 0xE8F8FF, pulse * 0.6);
            }
        }

        /// <summary>Marks from 128 up are the bolts; below that is the light they throw on what is near them.</summary>
        void Lightning(Canvas c, Canvas still, int t)
        {
            double left = Flash(t, Slot, 0), right = Flash(t + 31, Slot, 1);
            foreach (Spot s in spots)
            {
                double flash = s.At % Canvas.W < numbers[0] ? left : right;
                int rgb = (int)(still.Px[s.At] & 0xFFFFFF), m = mark[s.At];
                rgb = m >= 128 ? Canvas.Mix(Canvas.Mix(rgb, 0x202A38, 0.62 * (m - 127) / 128.0), 0xF0F8FF, flash * (m - 100) / 155.0) : Canvas.Mix(rgb, 0xA8C8F0, flash * m / 127.0 * 0.45);
                c.Px[s.At] = 0xFF000000u | (uint)rgb;
            }
        }

        /// <summary>From 0 to 1. About two in three slots have a strike, which flickers twice and fades.</summary>
        static double Flash(int t, int slot, int seed)
        {
            int turn = t / slot, age = t % slot - (int)(Canvas.Hash(turn, seed + 5) * 30);
            if (age < 0 || Canvas.Hash(turn, seed) < 0.33) return 0;
            return Math.Max(0, 1 - age / 26.0) * (age == 3 || age == 4 || age == 8 ? 0.25 : 1);
        }

        void Embers(Canvas c, int t)
        {
            c.Layer = 255;
            for (int k = 0; k < 30; k++)
            {
                int near = k % 3;
                double x = (Canvas.Hash(k, 11) * 520 + t * (0.25 + near * 0.16) + Math.Sin(t * 0.035 + k) * 8) % 520 - 20, y = 285 - (Canvas.Hash(k, 12) * 300 + t * (0.28 + near * 0.2)) % 300, a = (0.8 + 0.2 * Math.Sin(t * 0.1 + k * 2)) * Math.Min(1, y / 50);
                int turn = (t / 6 + k) % 4;
                int rgb = k % 4 == 0 ? 0xFF7830 : 0xE01828;
                c.Blend((int)x, (int)y, rgb, a);
                if (near == 0) continue;
                c.Blend((int)x + 1, (int)y, rgb, a); c.Blend((int)x, (int)y - 1, rgb, a * 0.8);
                if (near == 2) { c.Blend((int)x + 1, (int)y - 1, 0xFF9050, a); c.Blend((int)x + (turn < 2 ? 2 : -1), (int)y - (turn % 2), rgb, a); c.Blend((int)x + (turn < 2 ? -1 : 1), (int)y - 2, 0xA80C1C, a); c.Blend((int)x, (int)y + 1, 0xA80C1C, a); }
            }
        }
    }

    /// <summary>A picture on one of several screens: it is drawn on a canvas of its own and then copied to its place.</summary>
    sealed class PicturePart
    {
        public readonly Canvas Still = new Canvas(Canvas.W);
        readonly PictureScene picture;
        readonly Canvas frame;
        readonly int screen;

        public PicturePart(PictureScene picture, Canvas wide, int screen)
        {
            this.picture = picture; this.screen = screen;
            picture.DrawPicture(Still);
            frame = new Canvas(Still, new uint[Still.Px.Length]);
            Copy(Still, wide);
        }

        public void Move(Canvas wide, int t)
        {
            Buffer.BlockCopy(Still.Px, 0, frame.Px, 0, Still.Px.Length * 4);
            frame.Layer = 255;
            picture.MovePicture(frame, Still, t);
            Copy(frame, wide);
        }

        void Copy(Canvas from, Canvas to)
        {
            for (int y = 0; y < Canvas.H; y++) Buffer.BlockCopy(from.Px, y * Canvas.W * 4, to.Px, (y * to.Width + screen * Canvas.W) * 4, Canvas.W * 4);
        }
    }
}
