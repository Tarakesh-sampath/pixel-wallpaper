using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Lays out and draws the overview: a card per window, with room for its live picture.</summary>
    sealed class TaskView : CardView
    {
        public const int Most = 20;
        const int MostW = 900, MostH = 440, Pad = 10, Gap = 8, WidestCard = 300, NarrowestCard = 60;

        public int Columns = 1;

        public TaskView() : base(MostW, MostH) { }

        /// <summary>Finds the number of columns that gives the largest cards.</summary>
        public void Arrange(List<TaskCard> cards)
        {
            int best = 0, n = Math.Max(1, cards.Count);
            for (int columns = 1; columns <= n; columns++)
            {
                int rows = (n + columns - 1) / columns;
                int byWidth = (MostW - 2 * Pad + Gap) / columns - Gap, byHeight = ((MostH - 2 * Pad + Gap) / rows - Gap - HeadH) * 16 / 9;
                int w = Math.Max(NarrowestCard, Math.Min(WidestCard, Math.Min(byWidth, byHeight)));
                if (w >= best) { best = w; Columns = columns; } // side by side when both ways are equally large
            }
            int tall = best * 9 / 16, lines = (n + Columns - 1) / Columns;
            W = cards.Count == 0 ? 200 : 2 * Pad + Columns * (best + Gap) - Gap;
            H = cards.Count == 0 ? 2 * Pad + HeadH : 2 * Pad + lines * (HeadH + tall + Gap) - Gap;
            for (int i = 0; i < cards.Count; i++) cards[i].Preview = Rect.At(Pad + i % Columns * (best + Gap), Pad + i / Columns * (HeadH + tall + Gap) + HeadH, best, tall);
        }

        public void Draw(List<TaskCard> cards, int chosen)
        {
            Hits.Clear();
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            if (cards.Count == 0) { Sheet.Text("No open windows", Pad + 4, Pad, W - 2 * Pad, HeadH - 1, Dim); return; }
            for (int i = 0; i < cards.Count; i++) DrawCard(cards[i], i == chosen);
        }
    }
}
