// WindX² — settings. Made by Bharath.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using WindX2.Core;

namespace WindX2.UI
{
    public class SettingsWindow : Window
    {
        static SettingsWindow open;
        public static void ShowOrFocus() { if (open != null) { open.Activate(); return; } open = new SettingsWindow(); open.Closed += (s, e) => open = null; open.Show(); open.Activate(); }

        static readonly Brush Bg = Theme.Fz(Color.FromRgb(18, 18, 22)), Panel = Theme.Fz(Color.FromRgb(26, 26, 31)), Line = Theme.Fz(Color.FromArgb(22, 255, 255, 255)), Fg = Theme.Fz(Color.FromRgb(245, 245, 247)), Mut = Theme.Fz(Color.FromArgb(140, 245, 245, 247)), Chip = Theme.Fz(Color.FromArgb(22, 255, 255, 255));
        StackPanel body;

        SettingsWindow()
        {
            Title = "WindX² Settings"; Width = 720; Height = 640; MinWidth = 600; MinHeight = 480; Background = Bg; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            TextElement.SetFontFamily(this, Theme.Font); TextElement.SetForeground(this, Fg);
            try { Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/windx2.png")); } catch { }
            SourceInitialized += (s, e) => { try { int on = 1; DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle, 20, ref on, 4); } catch { } };
            body = new StackPanel { Margin = new Thickness(28, 22, 28, 28) };
            Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = body };
            Render();
        }
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s);

        void Render()
        {
            body.Children.Clear();
            var head = K.Row(12, new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(12), Background = Brushes.White, Child = Icons.Make(Icons.Mark, Brushes.Black, 24, 2.6) }, K.Col(K.T("WindX²", 24, Fg, FontWeights.SemiBold), K.T("A smart dock and living notch for Windows · made by Bharath", 12.5, Mut)));
            body.Children.Add(head);

            Section("Look");
            var looks = new WrapPanel();
            foreach (var l in Theme.Looks) { var lk = l; looks.Children.Add(Choice(l.Name, Store.S.Look == l.Key, () => { Store.S.Look = lk.Key; Store.Save(); App.ApplyLook(); Render(); })); }
            body.Children.Add(Card(looks, "Liquid Glass bends your real wallpaper behind the dock. It switches to plain glass when a maximized window covers it."));

            Section("Windows taskbar");
            var tb = new WrapPanel();
            foreach (var (k, n) in new[] { ("keep", "Keep Windows taskbar"), ("autohide", "Auto-hide it"), ("hide", "Hide it — WindX² is my taskbar") }) { var kk = k; tb.Children.Add(Choice(n, Store.S.Taskbar == k, () => { Store.S.Taskbar = kk; Store.Save(); App.ApplyTaskbar(); Render(); })); }
            body.Children.Add(Card(tb, "Keep leaves Windows exactly as it is. Whatever you choose, quitting WindX² always gives the taskbar back."));

            Section("Dock");
            var dk = new StackPanel();
            dk.Children.Add(Line2("Show the dock", Toggle(Store.S.DockEnabled, v => { Store.S.DockEnabled = v; Store.Save(); App.ApplyVisibility(); })));
            dk.Children.Add(Line2("Keep apps above the dock", Toggle(Store.S.ReserveSpace, v => { Store.S.ReserveSpace = v; Store.Save(); DockWindow.Instance?.Place(); })));
            dk.Children.Add(Line2("Position", Seg(new[] { ("bottom", "Bottom"), ("top", "Top") }, Store.S.DockPosition, v => { Store.S.DockPosition = v; Store.Save(); App.ApplyLook(); })));
            dk.Children.Add(Line2("Size", Seg(new[] { ("s", "S"), ("m", "M"), ("l", "L") }, Store.S.DockSize, v => { Store.S.DockSize = v; Store.Save(); App.ApplyLook(); })));
            body.Children.Add(Card(dk));

            Section("Widgets on the dock");
            var wl = new StackPanel();
            foreach (var kv in Tiles.All)
            {
                string id = kv.Key; string where = Store.S.Left.Contains(id) ? "left" : Store.S.Right.Contains(id) ? "right" : "off";
                wl.Children.Add(Line2(kv.Value.name, Seg(new[] { ("off", "Off"), ("left", "Left"), ("right", "Right") }, where, v =>
                {
                    Store.S.Left.Remove(id); Store.S.Right.Remove(id);
                    if (v == "left") Store.S.Left.Add(id); else if (v == "right") Store.S.Right.Add(id);
                    Store.Save(); DockWindow.Instance?.Build();
                })));
            }
            body.Children.Add(Card(wl, "More widgets from the full catalogue are coming in the next updates."));

            Section("Notch & general");
            var gn = new StackPanel();
            gn.Children.Add(Line2("Show the notch", Toggle(Store.S.NotchEnabled, v => { Store.S.NotchEnabled = v; Store.Save(); App.ApplyVisibility(); })));
            gn.Children.Add(Line2("24-hour clock", Toggle(Store.S.Clock24, v => { Store.S.Clock24 = v; Store.Save(); App.TickAll(); })));
            gn.Children.Add(Line2("Start with Windows", Toggle(Store.S.StartWithWindows, v => { Store.S.StartWithWindows = v; Store.Save(); App.ApplyStartup(); })));
            var city = new TextBox { Text = Store.S.City, Width = 200, FontSize = 13, Padding = new Thickness(8, 5, 8, 5), Background = Chip, Foreground = Fg, BorderBrush = Line, CaretBrush = Fg };
            city.LostFocus += (s, e) => { var v = city.Text.Trim(); if (v.Length > 0 && v != Store.S.City) { Store.S.City = v; Store.Save(); _ = Weather.Load(); } };
            city.KeyDown += (s, e) => { if (e.Key == Key.Enter) Keyboard.ClearFocus(); };
            gn.Children.Add(Line2("Weather city", city));
            body.Children.Add(Card(gn));

            Section("About");
            var quit = Pill("Quit WindX²", App.Quit, Theme.Fz(Color.FromArgb(40, 255, 59, 48)), Theme.RedB);
            body.Children.Add(Card(K.Col(K.T($"WindX² v{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)} · made with ♥ by Bharath", 13, Fg), K.T("Runs at low priority and never takes focus from your work. Everything stays on this PC.", 12, Mut), new Border { Height = 10 }, quit)));
        }

        void Section(string t) { var x = K.T(t.ToUpperInvariant(), 11, Mut, FontWeights.SemiBold); x.Margin = new Thickness(4, 22, 0, 8); body.Children.Add(x); }
        Border Card(UIElement c, string note = null)
        {
            var sp = new StackPanel(); sp.Children.Add(c);
            if (note != null) { var n = K.T(note, 11.5, Mut); n.TextWrapping = TextWrapping.Wrap; n.TextTrimming = TextTrimming.None; n.Margin = new Thickness(2, 10, 0, 0); sp.Children.Add(n); }
            return new Border { Background = Panel, CornerRadius = new CornerRadius(16), Padding = new Thickness(16), BorderBrush = Line, BorderThickness = new Thickness(1), Child = sp };
        }
        Border Choice(string text, bool on, Action a)
        {
            var b = new Border { Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(12), Background = on ? Theme.BlueB : Chip, Cursor = Cursors.Hand, Child = K.T(text, 12.5, on ? Brushes.White : Fg, FontWeights.SemiBold) };
            K.Press(b, a); return b;
        }
        Border Pill(string text, Action a, Brush bg, Brush fg) { var b = new Border { Padding = new Thickness(16, 8, 16, 8), CornerRadius = new CornerRadius(16), Background = bg, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left, Child = K.T(text, 12.5, fg, FontWeights.SemiBold) }; K.Press(b, a); return b; }
        Grid Line2(string label, UIElement ctrl)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 4), MinHeight = 34 }; g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(K.T(label, 13, Fg)); if (ctrl is FrameworkElement f) { f.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(f, 1); } g.Children.Add(ctrl); return g;
        }
        Border Toggle(bool on, Action<bool> set)
        {
            bool v = on;
            var knob = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = Brushes.White, HorizontalAlignment = v ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new Thickness(3, 0, 3, 0) };
            var b = new Border { Width = 42, Height = 24, CornerRadius = new CornerRadius(12), Background = v ? Theme.GreenB : Chip, Child = knob, Cursor = Cursors.Hand };
            K.Press(b, () => { v = !v; knob.HorizontalAlignment = v ? HorizontalAlignment.Right : HorizontalAlignment.Left; b.Background = v ? Theme.GreenB : Chip; set(v); });
            return b;
        }
        StackPanel Seg((string key, string label)[] opts, string cur, Action<string> set)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            var bs = new System.Collections.Generic.List<(string, Border)>();
            foreach (var (k, l) in opts)
            {
                var kk = k; var b = new Border { Padding = new Thickness(12, 5, 12, 5), CornerRadius = new CornerRadius(9), Margin = new Thickness(4, 0, 0, 0), Cursor = Cursors.Hand, Child = K.T(l, 12, Fg, FontWeights.SemiBold) };
                bs.Add((k, b)); p.Children.Add(b);
                K.Press(b, () => { foreach (var (kx, bx) in bs) bx.Background = kx == kk ? Theme.BlueB : Chip; set(kk); });
            }
            foreach (var (k, b) in bs) b.Background = k == cur ? Theme.BlueB : Chip;
            return p;
        }
    }
}
