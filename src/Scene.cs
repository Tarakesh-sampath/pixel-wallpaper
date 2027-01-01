using System;

namespace PixelDesk
{
    /// <summary>One wallpaper: a still picture drawn once, and moving parts drawn over it for frame t.</summary>
    abstract class Scene
    {
        public abstract string Name { get; }
        /// <summary>For saved pictures: different whenever the picture is.</summary>
        public virtual string FileName { get { return Name; } }
        /// <summary>The user chose this scene in the menu.</summary>
        public virtual void Picked() { }
        /// <summary>Another scene is shown now: let go of anything large that DrawStill makes again.</summary>
        public virtual void Left() { }
        /// <summary>True: one picture of 3 x 2 screens, and each screen shows the part where it stands. False: the scene draws a row with one picture for each screen.</summary>
        public virtual bool Large { get { return false; } }
        public abstract void DrawStill(Canvas c);
        /// <param name="still">The finished still picture, for reflections. Do not change it.</param>
        public abstract void DrawMoving(Canvas frame, Canvas still, int t);
    }

    /// <summary>Holds the loaded scene and builds each frame into one pixel array.</summary>
    sealed class ScenePlayer
    {
        public uint[] Pixels { get; private set; }
        public int Width { get { return still.Width; } }
        Cell[] cells;
        int top, bottom, left, right; // the part that the screens show
        Scene scene;
        Canvas still, frame;

        /// <param name="places">Where each screen stands, counted from the left.</param>
        public void Load(Scene next, Cell[] places)
        {
            var picture = next.Large ? new Canvas(Canvas.AllW, Canvas.AllH) : new Canvas(Canvas.W * places.Length);
            cells = new Cell[places.Length];
            for (int i = 0; i < cells.Length; i++) cells[i] = next.Large ? places[i] : new Cell { Column = i };
            Frame(i => true);
            if (scene != null && scene != next) scene.Left();
            next.DrawStill(picture);
            still = picture;
            if (Pixels == null || Pixels.Length != picture.Px.Length) Pixels = new uint[picture.Px.Length];
            Buffer.BlockCopy(picture.Px, 0, Pixels, 0, picture.Px.Length * 4);
            frame = new Canvas(picture, Pixels);
            frame.See(left, top, right, bottom);
            scene = next;
        }

        /// <summary>From now on, draws only what these screens show; the others keep their last picture. True if a part is seen again, and so needs a new step.</summary>
        public bool Watch(Predicate<int> seen)
        {
            int l = left, u = top, r = right, d = bottom;
            Frame(seen);
            frame.See(left, top, right, bottom);
            return left < l || top < u || right > r || bottom > d;
        }

        void Frame(Predicate<int> seen)
        {
            left = top = int.MaxValue; right = bottom = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (!seen(i)) continue;
                Cell at = cells[i];
                left = Math.Min(left, at.X); top = Math.Min(top, at.Y); right = Math.Max(right, at.X + Canvas.W); bottom = Math.Max(bottom, at.Y + Canvas.H);
            }
        }

        public void Step(int t)
        {
            for (int y = top; y < bottom; y++) Buffer.BlockCopy(still.Px, (y * Width + left) * 4, Pixels, (y * Width + left) * 4, (right - left) * 4);
            frame.Layer = 255;
            frame.Right = 0;
            frame.Down = still.Down = scene.Large ? Canvas.H : 0; // large scenes count from the lower row
            scene.DrawMoving(frame, still, t);
        }

        /// <summary>The part for this screen; screens count from the left.</summary>
        public Cell PartOf(int screen) { return cells[screen]; }
    }

    /// <summary>A wide strip of clouds that wraps around, made once and slid sideways each frame.</summary>
    sealed class CloudStrip
    {
        const int Length = 960;
        readonly int height;
        readonly float[] density;

        public CloudStrip(int height, double stretch, double cover, int seed)
        {
            this.height = height;
            density = new float[Length * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < Length; x++)
                {
                    double join = Math.Max(0, (x - Length + 160) / 160.0); // blend the last part into the start
                    double n = Canvas.Rough(x / stretch + seed, y / (stretch * 0.32));
                    if (join > 0) n += (Canvas.Rough((x - Length) / stretch + seed, y / (stretch * 0.32)) - n) * join;
                    double edge = Math.Min(1, Math.Min(y, height - 1 - y) / (height * 0.3));
                    density[y * Length + x] = (float)Math.Max(0, (n - 1 + cover) / cover * edge);
                }
        }

        public void Draw(Canvas c, int top, double shift, int lit, int shade, double strength)
        {
            int s = (int)shift % Length;
            for (int y = 0; y < height; y++)
            {
                if (!c.SeesRow(top + y)) continue;
                for (int x = c.From; x < c.To; x++)
                {
                    float d = density[y * Length + (x + s) % Length];
                    if (d <= 0.04f) continue;
                    float above = y > 1 ? density[(y - 2) * Length + (x + s) % Length] : 0;
                    double a = Canvas.Steps(Math.Min(1, d * 2.4), 3, x, y) * strength;
                    c.Blend(x, top + y, d - above > 0.015 ? lit : shade, a);
                }
            }
        }
    }
}
