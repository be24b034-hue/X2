// WindX² — glass surfaces. Made by Bharath.
// Smoked glass: the dock and cards are per-pixel transparent windows, so the REAL apps behind them
// show through softly, edges are perfectly curved and anti-aliased, and transparent pixels are
// click-through. (Windows' own blur always fills the whole square window, so it isn't used here.)
using System.Windows;
using System.Windows.Media;

namespace WindX2.UI
{
    public static class Glass
    {
        /// <summary>Per-pixel transparent borderless window.</summary>
        public static void Prepare(Window w)
        {
            w.WindowStyle = WindowStyle.None; w.AllowsTransparency = true; w.ResizeMode = ResizeMode.NoResize; w.Background = Brushes.Transparent;
        }
        public static void Init(Window w) { }

        /// <summary>The surface fill: smoked glass (see-through) for the glass looks, solid for the others.</summary>
        public static Brush Tint(Look l, bool card)
        {
            if (!l.Glass) return card ? l.CardSolidB : l.SolidB;
            var c = card ? l.CardTint : l.Tint;
            var top = Color.FromArgb(c.A, (byte)System.Math.Min(255, c.R + 14), (byte)System.Math.Min(255, c.G + 14), (byte)System.Math.Min(255, c.B + 16));
            var b = new LinearGradientBrush(top, c, 90); b.Freeze(); return b; // a touch lighter at the top, like real glass
        }

        public static void Apply(Window w, double radiusDip, Look l, bool card) { }
    }
}
