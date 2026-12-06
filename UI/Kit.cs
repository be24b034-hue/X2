// WindX² — tiny UI kit: text, rows, progress bars, rings, round buttons. Made by Bharath.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace WindX2.UI
{
    public static class K
    {
        public static TextBlock T(string text, double size, Brush fg, FontWeight? w = null, double opacity = 1)
            => new TextBlock { Text = text, FontSize = size, Foreground = fg, FontWeight = w ?? FontWeights.Normal, FontFamily = Theme.Font, Opacity = opacity, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        public static StackPanel Row(double gap, params UIElement[] kids)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < kids.Length; i++) { if (kids[i] is FrameworkElement f && i > 0) f.Margin = new Thickness(gap, f.Margin.Top, f.Margin.Right, f.Margin.Bottom); p.Children.Add(kids[i]); }
            return p;
        }
        public static StackPanel Col(params UIElement[] kids) { var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; foreach (var k in kids) p.Children.Add(k); return p; }

        /// <summary>A rounded button with hover/press feedback.</summary>
        public static Border Btn(UIElement content, Action click, double size, Brush bg, double radius = -1)
        {
            var b = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(radius < 0 ? size / 2 : radius), Background = bg, Child = content, Cursor = Cursors.Hand, RenderTransformOrigin = new Point(.5, .5), RenderTransform = new ScaleTransform(1, 1) };
            if (content is FrameworkElement f) { f.HorizontalAlignment = HorizontalAlignment.Center; f.VerticalAlignment = VerticalAlignment.Center; }
            Press(b, click);
            return b;
        }
        public static void Press(FrameworkElement el, Action click)
        {
            el.MouseLeftButtonDown += (s, e) => { Scale(el, .9, 90); e.Handled = true; };
            el.MouseLeftButtonUp += (s, e) => { Scale(el, 1, 220); e.Handled = true; click?.Invoke(); };
            el.MouseLeave += (s, e) => Scale(el, 1, 160);
        }
        public static void Scale(FrameworkElement el, double to, int ms)
        {
            if (el.RenderTransform is not ScaleTransform st) { st = new ScaleTransform(1, 1); el.RenderTransform = st; el.RenderTransformOrigin = new Point(.5, .5); }
            var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new BackEase { Amplitude = .3, EasingMode = EasingMode.EaseOut } };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, a); st.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }
        public static string Bytes(double b) { string[] u = { "B", "KB", "MB", "GB", "TB" }; int i = 0; while (b >= 1024 && i < 4) { b /= 1024; i++; } return i >= 3 ? $"{b:0.#} {u[i]}" : $"{b:0} {u[i]}"; }
        public static string Kfmt(double n) => n >= 1e9 ? $"{n / 1e9:0.#}B" : n >= 1e6 ? $"{n / 1e6:0.#}M" : n >= 1e4 ? $"{n / 1e3:0.#}K" : $"{n:0}";
        public static string Hm(double sec) { int s = (int)sec, h = s / 3600, m = s % 3600 / 60; return h > 0 ? $"{h}h {m}m" : m > 0 ? $"{m}m" : $"{s}s"; }
        public static string Mmss(int s) => $"{s / 60:00}:{s % 60:00}";
    }

    /// <summary>Thin progress bar.</summary>
    public class Bar : FrameworkElement
    {
        double v; public Brush Fill = Theme.GreenB; public Brush Track;
        public double Value { get => v; set { v = Math.Clamp(value, 0, 1); InvalidateVisual(); } }
        protected override void OnRender(DrawingContext dc)
        {
            double r = ActualHeight / 2;
            dc.DrawRoundedRectangle(Track ?? Theme.Current.LineB, null, new Rect(0, 0, ActualWidth, ActualHeight), r, r);
            if (v > 0) dc.DrawRoundedRectangle(Fill, null, new Rect(0, 0, Math.Max(ActualHeight, ActualWidth * v), ActualHeight), r, r);
        }
    }

    /// <summary>Progress ring with centered content.</summary>
    public class Ring : Grid
    {
        readonly RingArc arc = new();
        public Ring(double size, double thickness, UIElement inner) { Width = Height = size; arc.Thickness = thickness; Children.Add(arc); if (inner is FrameworkElement f) { f.HorizontalAlignment = HorizontalAlignment.Center; f.VerticalAlignment = VerticalAlignment.Center; } if (inner != null) Children.Add(inner); }
        public void Set(double pct, Brush b) { arc.Pct = Math.Clamp(pct, 0, 100); arc.Fill = b; arc.InvalidateVisual(); }
        class RingArc : FrameworkElement
        {
            public double Pct, Thickness = 3; public Brush Fill = Theme.GreenB;
            protected override void OnRender(DrawingContext dc)
            {
                double s = Math.Min(ActualWidth, ActualHeight), r = (s - Thickness) / 2; var c = new Point(ActualWidth / 2, ActualHeight / 2);
                dc.DrawEllipse(null, new Pen(Theme.Current.LineB, Thickness), c, r, r);
                if (Pct <= 0) return;
                double a = Math.Min(359.99, Pct * 3.6) * Math.PI / 180;
                var start = new Point(c.X, c.Y - r); var end = new Point(c.X + r * Math.Sin(a), c.Y - r * Math.Cos(a));
                var g = new StreamGeometry();
                using (var ctx = g.Open()) { ctx.BeginFigure(start, false, false); ctx.ArcTo(end, new Size(r, r), 0, a > Math.PI, SweepDirection.Clockwise, true, false); }
                g.Freeze();
                dc.DrawGeometry(null, new Pen(Fill, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, g);
            }
        }
    }
}
