using System;

namespace PixelDesk
{
    /// <summary>One wallpaper: a still picture drawn once, and moving parts drawn over it for frame t.</summary>
    abstract class Scene
    {
        public abstract string Name { get; }
        public abstract void DrawStill(Canvas c);
        /// <param name="still">The finished still picture, for reflections. Do not change it.</param>
        public abstract void DrawMoving(Canvas frame, Canvas still, int t);
    }

    /// <summary>Holds the loaded scene and builds each frame into one fixed pixel array.</summary>
    sealed class ScenePlayer
    {
        public readonly uint[] Pixels = new uint[Canvas.W * Canvas.H];
        Scene scene;
        Canvas still, frame;

        public void Load(Scene next)
        {
            var picture = new Canvas();
            next.DrawStill(picture);
            still = picture;
            frame = new Canvas(picture, Pixels);
            scene = next;
        }

        public void Step(int t)
        {
            Buffer.BlockCopy(still.Px, 0, frame.Px, 0, still.Px.Length * 4);
            frame.Layer = 255;
            scene.DrawMoving(frame, still, t);
        }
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
                for (int x = 0; x < Canvas.W; x++)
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
