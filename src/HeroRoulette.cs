using System;
using System.Collections.Generic;
using System.IO;

namespace PixelDesk
{
    /// <summary>Each time the user picks it, chance decides which of their pictures to show, and whether one runs across all screens or every screen gets its own.</summary>
    sealed class HeroRoulette : Scene
    {
        const string One = "one", Each = "each";
        static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "roulette.txt"); // how it fell last: one or each, then the pictures; the helper that makes still pictures reads it too
        readonly List<PictureScene> pictures;
        readonly List<PicturePart> parts = new List<PicturePart>();
        PictureScene alone;

        public HeroRoulette(List<PictureScene> pictures) { this.pictures = pictures; }

        public override string Name { get { return "Hero roulette"; } }
        public override string FileName { get { return Name + " " + string.Join(", ", Last()); } }

        public override void Picked()
        {
            var chance = new Random();
            int screens = Native.Screens().Count;
            string before = string.Join("\n", Last()), now;
            do
            {
                var left = new List<PictureScene>(pictures);
                bool each = screens > 1 && left.Count > 1 && chance.Next(2) == 0;
                var fell = new List<string> { each ? Each : One };
                for (int i = 0; i < (each ? screens : 1); i++)
                {
                    if (left.Count == 0) left.AddRange(pictures); // more screens than pictures
                    int k = chance.Next(left.Count);
                    fell.Add(left[k].Name);
                    left.RemoveAt(k);
                }
                now = string.Join("\n", fell);
            } while (now == before && pictures.Count > 1); // always something new
            try { File.WriteAllText(file, now); }
            catch (IOException) { } // then the last one stays
            catch (UnauthorizedAccessException) { }
        }

        static string[] Last() { return File.Exists(file) ? File.ReadAllText(file).Split('\n') : new string[0]; }

        public override void DrawStill(Canvas c)
        {
            string[] fell = Last();
            var chosen = new List<PictureScene>();
            for (int i = 1; i < fell.Length; i++) { PictureScene p = pictures.Find(q => q.Name == fell[i].Trim()); if (p != null) chosen.Add(p); }
            if (chosen.Count == 0) chosen.Add(pictures[0]);
            int screens = Kit.Screens(c);
            parts.Clear();
            alone = fell.Length > 0 && fell[0].Trim() == Each && screens > 1 ? null : chosen[0];
            if (alone != null) { alone.DrawStill(c); return; }
            for (int i = 0; i < screens; i++) parts.Add(new PicturePart(new PictureScene(chosen[i % chosen.Count]), c, i));
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            if (alone != null) alone.DrawMoving(c, still, t);
            else foreach (PicturePart p in parts) p.Move(c, t);
        }
    }
}
