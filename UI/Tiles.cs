// WindX² — dock tiles and their pop-up cards. Made by Bharath.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WindX2.Core;

namespace WindX2.UI
{
    public abstract class Tile : Border
    {
        public string Id; public double W = 2.5; public string Name;
        protected double Th, Fs; protected Look L => Theme.Current;
        public virtual bool NeedsClock => false;
        public virtual bool HasCard => false;
        public virtual double CardWidth => 340;
        public virtual FrameworkElement BuildCard(out Action refresh) { refresh = null; return null; }
        public virtual void OnClick() { if (HasCard) DockWindow.Instance?.ToggleCard(this); }
        public virtual void OnWheel(int delta) { }
        public virtual Brush LiveBorder => null;
        public void Setup(double th)
        {
            Th = th; Fs = th * 0.28; Height = th; Width = Math.Round(th * W); CornerRadius = new CornerRadius(th * 0.3);
            Padding = new Thickness(W <= 1.3 ? th * .08 : th * .22, 0, W <= 1.3 ? th * .08 : th * .22, 0);
            Background = L.TileB; BorderBrush = L.TileBorderB; BorderThickness = new Thickness(1); Cursor = Cursors.Hand; ClipToBounds = false;
            Child = Build(); Refresh();
            ToolTip = Name;
            K.Press(this, OnClick);
            MouseWheel += (s, e) => OnWheel(e.Delta);
        }
        protected abstract UIElement Build();
        public virtual void Refresh() { }
        public void RefreshBorder() { var lb = LiveBorder; BorderBrush = lb ?? L.TileBorderB; BorderThickness = new Thickness(lb != null ? 1.5 : 1); }
        protected TextBlock Lab(string t, Brush b = null) => K.T(t, Fs * .92, b ?? L.MutB, FontWeights.Medium);
        protected TextBlock Big(string t) => K.T(t, Fs * 1.62, L.FgB, FontWeights.SemiBold);
        protected TextBlock Mid(string t) => K.T(t, Fs * 1.25, L.FgB, FontWeights.SemiBold);
        protected Border Logo(Geometry g, Brush bg, Brush fg, double scale = .72)
        {
            double s = Th * scale;
            return new Border { Width = s, Height = s, CornerRadius = new CornerRadius(s * .24), Background = bg, Child = Icons.Auto(g, fg, s * .55, 2.2), VerticalAlignment = VerticalAlignment.Center };
        }
        protected Border Play(bool playing, Brush color, Action a) => K.Btn(Icons.Auto(playing ? Icons.Pause : Icons.Play, Theme.White, Th * .26), a, Th * .64, color);
        protected Border Mini(Geometry g, Action a) => K.Btn(Icons.Auto(g, L.FgB, Th * .22), a, Th * .5, Theme.Fz(Color.FromArgb(30, L.Fg.R, L.Fg.G, L.Fg.B)));
        protected static Grid Two(UIElement left, UIElement right) { var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.Children.Add(left); Grid.SetColumn(right as FrameworkElement, 1); g.Children.Add(right); return g; }

        // card helpers
        protected TextBlock CT(string t, double size, Brush b = null, FontWeight? w = null) => K.T(t, size, b ?? L.FgB, w ?? FontWeights.Normal);
        protected Border PillBtn(string text, Action a, Brush bg = null, Brush fg = null)
        {
            var b = new Border { Padding = new Thickness(16, 7, 16, 7), CornerRadius = new CornerRadius(16), Background = bg ?? Theme.Fz(Color.FromArgb(24, L.Fg.R, L.Fg.G, L.Fg.B)), Child = K.T(text, 12.5, fg ?? L.FgB, FontWeights.SemiBold), Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 8, 0) };
            K.Press(b, a); return b;
        }
    }

    public static class Tiles
    {
        public static readonly Dictionary<string, (string name, Func<Tile> make)> All = new()
        {
            ["claude"] = ("Claude Code Usage", () => new ClaudeTile()),
            ["screentime"] = ("Screen Time", () => new ScreenTimeTile()),
            ["pomodoro"] = ("Pomodoro", () => new PomodoroTile()),
            ["timer"] = ("Timer", () => new TimerTile()),
            ["stopwatch"] = ("Stopwatch", () => new StopwatchTile()),
            ["nowplaying"] = ("Now Playing", () => new NowPlayingTile()),
            ["stats"] = ("System Stats", () => new StatsTile()),
            ["toggles"] = ("Quick Toggles", () => new TogglesTile()),
            ["battery"] = ("Battery", () => new BatteryTile()),
            ["timecard"] = ("Clock & Date", () => new TimeCardTile()),
            ["clock"] = ("Clock", () => new ClockTile()),
            ["weather"] = ("Weather", () => new WeatherTile()),
            ["storage"] = ("Storage", () => new StorageTile()),
            ["todos"] = ("Todos", () => new TodosTile()),
            ["volume"] = ("Audio Output", () => new VolumeTile()),
        };
        public static Tile Make(string id) { if (!All.TryGetValue(id, out var d)) return null; var t = d.make(); t.Id = id; t.Name = d.name; return t; }
        public static string Clock(DateTime d) => Store.S.Clock24 ? d.ToString("HH:mm") : d.ToString("h:mm");
        public static string AmPm(DateTime d) => Store.S.Clock24 ? "" : d.ToString("tt");
        public static Geometry WxIcon(int c) => c == 0 ? (DateTime.Now.Hour is >= 19 or < 6 ? Icons.Moon : Icons.Sun) : c is >= 51 and <= 99 && c != 71 ? Icons.Rain : Icons.Cloud;
    }

    // ---------------- Claude Code usage ----------------
    class ClaudeTile : Tile
    {
        Bar s1, s2; TextBlock v1, v2;
        public ClaudeTile() { W = 3.9; }
        public override bool HasCard => true;
        protected override UIElement Build()
        {
            s1 = new Bar { Height = Th * .09, Width = Th * .8 }; s2 = new Bar { Height = Th * .09, Width = Th * .8 };
            v1 = Lab("0"); v2 = Lab("0");
            var rows = K.Col(K.Row(6, Lab("Session", L.FgB), s1, v1), K.Row(6, Lab("Weekly ", L.FgB), s2, v2));
            rows.Margin = new Thickness(Th * .18, 0, 0, 0);
            return K.Row(0, Logo(Icons.Spark, Theme.Fz(Color.FromRgb(217, 119, 87)), Theme.White), rows);
        }
        public override void Refresh() { v1.Text = K.Kfmt(ClaudeUsage.Session); v2.Text = K.Kfmt(ClaudeUsage.Week); s1.Value = ClaudeUsage.Session / 50e6; s2.Value = ClaudeUsage.Week / 600e6; }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var g = new UniformGrid2(2); TextBlock a = CT("", 22, null, FontWeights.SemiBold), b = CT("", 22, null, FontWeights.SemiBold), c = CT("", 22, null, FontWeights.SemiBold), d = CT("", 14, null, FontWeights.SemiBold), reset = CT("", 11.5, L.MutB);
            g.Add(K.Col(CT("SESSION (5H)", 10.5, L.MutB, FontWeights.SemiBold), a, reset)); g.Add(K.Col(CT("TODAY", 10.5, L.MutB, FontWeights.SemiBold), b));
            g.Add(K.Col(CT("7 DAYS", 10.5, L.MutB, FontWeights.SemiBold), c)); g.Add(K.Col(CT("TOP MODEL", 10.5, L.MutB, FontWeights.SemiBold), d));
            refresh = () => { a.Text = K.Kfmt(ClaudeUsage.Session); b.Text = K.Kfmt(ClaudeUsage.Today); c.Text = K.Kfmt(ClaudeUsage.Week); d.Text = ClaudeUsage.TopModel == "" ? "—" : ClaudeUsage.TopModel; reset.Text = ClaudeUsage.ResetAt is DateTime r ? $"resets in {K.Hm((r - DateTime.UtcNow).TotalSeconds)}" : "no active session"; };
            refresh();
            return K.Col(CT(ClaudeUsage.Found ? "From your local Claude Code history · read-only" : "No Claude Code history found on this PC", 11.5, L.MutB), g);
        }
    }

    // ---------------- Screen time ----------------
    class ScreenTimeTile : Tile
    {
        TextBlock total; StackPanel bars;
        public ScreenTimeTile() { W = 3.4; }
        public override bool HasCard => true; public override double CardWidth => 420;
        protected override UIElement Build()
        {
            total = Mid("0m"); bars = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Height = Th * .42, Margin = new Thickness(Th * .2, 0, 0, Th * .14) };
            var left = K.Row(Th * .16, Icons.Make(Icons.Phone, Theme.BlueB, Th * .46, 2.2), K.Col(Lab("Screen Time"), total));
            return Two(left, bars);
        }
        public override void Refresh()
        {
            var d = ScreenTime.Day(); total.Text = K.Hm(ScreenTime.Total(d));
            var h = d?.Hours ?? new double[24]; double mx = Math.Max(1, h.Max()); bars.Children.Clear();
            for (int i = 8; i < 24; i++) bars.Children.Add(new Border { Width = Th * .045, Height = Math.Max(1.5, h[i] / mx * Th * .42), Background = Theme.BlueB, Margin = new Thickness(0, 0, 1, 0), VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(1) });
        }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var big = CT("", 26, null, FontWeights.SemiBold); var chart = new StackPanel { Orientation = Orientation.Horizontal, Height = 90, Margin = new Thickness(0, 8, 0, 8) }; var list = new StackPanel();
            refresh = () =>
            {
                var d = ScreenTime.Day(); big.Text = K.Hm(ScreenTime.Total(d)); var h = d?.Hours ?? new double[24]; double mx = Math.Max(1, h.Max());
                chart.Children.Clear(); for (int i = 0; i < 24; i++) chart.Children.Add(new Border { Width = 11, Height = Math.Max(1.5, h[i] / mx * 88), Background = Theme.BlueB, Margin = new Thickness(0, 0, 3, 0), VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(2, 2, 0, 0) });
                list.Children.Clear(); if (d == null) { list.Children.Add(CT("No data yet — WindX² is tracking.", 12, L.MutB)); return; }
                double top = d.Apps.Values.DefaultIfEmpty(1).Max();
                foreach (var kv in d.Apps.OrderByDescending(x => x.Value).Take(6))
                {
                    var bar = new Bar { Height = 4, Fill = Theme.BlueB, Value = kv.Value / top, Margin = new Thickness(0, 4, 0, 0) };
                    list.Children.Add(new StackPanel { Margin = new Thickness(0, 6, 0, 0), Children = { Two(CT(kv.Key, 12.5), CT(K.Hm(kv.Value), 12, L.MutB)), bar } });
                }
            };
            refresh();
            return K.Col(CT("TODAY", 10.5, L.MutB, FontWeights.SemiBold), big, chart, CT("MOST USED", 10.5, L.MutB, FontWeights.SemiBold), list);
        }
    }

    // ---------------- Pomodoro / timer / stopwatch ----------------
    class PomodoroTile : Tile
    {
        TextBlock lab, time; Border play;
        public PomodoroTile() { W = 3; }
        public override bool NeedsClock => true; public override bool HasCard => true; public override double CardWidth => 300;
        public override Brush LiveBorder => Timers.PomoRunning ? Theme.RedB : null;
        protected override UIElement Build()
        {
            lab = Lab("Focus", Theme.RedB); time = Big("25:00"); play = Play(false, Theme.RedB, Timers.PomoToggle);
            return Two(K.Col(lab, time), K.Row(Th * .12, Mini(Icons.Skip, Timers.PomoSwitch), play));
        }
        public override void Refresh() { lab.Text = (Timers.PomoMode == "focus" ? "Focus " : "Break ") + $"{Timers.PomoDone % 4 + 1}/4"; time.Text = K.Mmss(Timers.PomoLeft); ((System.Windows.Shapes.Path)play.Child).Data = Timers.PomoRunning ? Icons.Pause : Icons.Play; RefreshBorder(); }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var big = CT("", 44, null, FontWeights.Light); big.HorizontalAlignment = HorizontalAlignment.Center; var start = CT("", 12.5, Theme.White, FontWeights.SemiBold);
            var startB = new Border { Padding = new Thickness(22, 8, 22, 8), CornerRadius = new CornerRadius(16), Background = Theme.RedB, Child = start, Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 8, 0) }; K.Press(startB, Timers.PomoToggle);
            var mins = CT("", 12, L.MutB); var ring = new Ring(150, 8, big);
            refresh = () => { big.Text = K.Mmss(Timers.PomoLeft); start.Text = Timers.PomoRunning ? "Pause" : "Start"; ring.Set(100.0 * Timers.PomoLeft / Math.Max(1, Timers.PomoTotal), Timers.PomoMode == "focus" ? Theme.RedB : Theme.GreenB); mins.Text = $"Focus {Store.S.FocusMinutes} min · Break {Store.S.BreakMinutes} min · {Timers.PomoDone} done today"; };
            refresh(); ring.HorizontalAlignment = HorizontalAlignment.Center;
            var btns = K.Row(0, PillBtn("Reset", Timers.PomoReset), startB, PillBtn("Skip", Timers.PomoSwitch)); btns.HorizontalAlignment = HorizontalAlignment.Center; btns.Margin = new Thickness(0, 12, 0, 6);
            var adj = K.Row(0, PillBtn("Focus −5", () => { Store.S.FocusMinutes = Math.Max(5, Store.S.FocusMinutes - 5); Store.Save(); if (!Timers.PomoRunning) Timers.PomoReset(); }), PillBtn("Focus +5", () => { Store.S.FocusMinutes = Math.Min(120, Store.S.FocusMinutes + 5); Store.Save(); if (!Timers.PomoRunning) Timers.PomoReset(); }));
            adj.HorizontalAlignment = HorizontalAlignment.Center; mins.HorizontalAlignment = HorizontalAlignment.Center;
            return K.Col(ring, btns, adj, mins);
        }
    }
    class TimerTile : Tile
    {
        TextBlock time; Border play;
        public TimerTile() { W = 2.8; }
        public override bool NeedsClock => true; public override bool HasCard => true; public override double CardWidth => 300;
        public override Brush LiveBorder => Timers.TimerRunning ? Theme.BlueB : null;
        protected override UIElement Build() { time = Big("5:00"); play = Play(false, Theme.BlueB, Timers.TimerToggle); return Two(K.Col(Lab("Timer", Theme.BlueB), time), play); }
        public override void Refresh() { int s = Timers.TimerLeft; time.Text = s >= 3600 ? $"{s / 3600}:{s % 3600 / 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}"; ((System.Windows.Shapes.Path)play.Child).Data = Timers.TimerRunning ? Icons.Pause : Icons.Play; RefreshBorder(); }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var big = CT("", 40, null, FontWeights.Light); big.HorizontalAlignment = HorizontalAlignment.Center;
            refresh = () => { int s = Timers.TimerLeft; big.Text = $"{s / 60}:{s % 60:00}"; }; refresh();
            var wrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            foreach (var m in new[] { 1, 3, 5, 10, 15, 25, 45, 60 }) { int mm = m; var b = PillBtn($"{m}m", () => Timers.TimerSet(mm * 60)); b.Margin = new Thickness(0, 0, 6, 6); wrap.Children.Add(b); }
            var go = PillBtn("Start / Pause", Timers.TimerToggle, Theme.BlueB, Theme.White);
            return K.Col(big, wrap, go);
        }
    }
    class StopwatchTile : Tile
    {
        TextBlock time; Border play;
        public StopwatchTile() { W = 2.8; }
        public override bool NeedsClock => true;
        public override Brush LiveBorder => Timers.SwRunning ? Theme.OrangeB : null;
        protected override UIElement Build() { time = Big("0:00"); play = Play(false, Theme.OrangeB, Timers.SwToggle); return Two(K.Col(Lab("Stopwatch", Theme.OrangeB), time), play); }
        public override void Refresh() { var e = Timers.SwElapsed; time.Text = e.TotalHours >= 1 ? e.ToString(@"h\:mm\:ss") : e.ToString(@"m\:ss"); ((System.Windows.Shapes.Path)play.Child).Data = Timers.SwRunning ? Icons.Pause : Icons.Play; RefreshBorder(); }
        public override void OnClick() { if (!Timers.SwRunning && Timers.SwElapsed.TotalSeconds > 0) Timers.SwReset(); }
    }

    // ---------------- Now playing ----------------
    class NowPlayingTile : Tile
    {
        Border art; TextBlock title, artist; Border play; byte[] lastArt;
        public NowPlayingTile() { W = 4.8; }
        public override bool HasCard => true; public override double CardWidth => 320;
        protected override UIElement Build()
        {
            double s = Th * .72; art = new Border { Width = s, Height = s, CornerRadius = new CornerRadius(s * .2), Background = new LinearGradientBrush(Theme.Blue, Color.FromRgb(100, 210, 255), 45), Child = Icons.Make(Icons.Music, Theme.White, s * .5, 2.2) };
            title = K.T("Not playing", Fs * 1.05, L.FgB, FontWeights.SemiBold); artist = Lab("Play any music"); title.MaxWidth = artist.MaxWidth = Th * 2.1;
            play = Play(false, Theme.BlueB, Media.Toggle);
            var info = K.Col(title, artist); info.Margin = new Thickness(Th * .18, 0, 0, 0);
            return Two(K.Row(0, art, info), K.Row(Th * .06, Mini(Icons.Prev, Media.Prev), play, Mini(Icons.Next, Media.Next)));
        }
        public override void Refresh()
        {
            title.Text = Media.Active && Media.Title != "" ? Media.Title : "Not playing"; artist.Text = Media.Active ? (Media.Artist != "" ? Media.Artist : Media.AppName()) : "Play music";
            ((System.Windows.Shapes.Path)play.Child).Data = Media.Playing ? Icons.Pause : Icons.Play;
            if (Media.Art != lastArt) { lastArt = Media.Art; var img = ArtImage(Media.Art, 96); if (img != null) { art.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill }; art.Child = null; } else { art.Background = new LinearGradientBrush(Theme.Blue, Color.FromRgb(100, 210, 255), 45); art.Child = Icons.Make(Icons.Music, Theme.White, art.Width * .5, 2.2); } }
        }
        public static BitmapImage ArtImage(byte[] data, int px)
        {
            if (data == null) return null;
            try { var b = new BitmapImage(); b.BeginInit(); b.StreamSource = new MemoryStream(data); b.DecodePixelWidth = px; b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze(); return b; } catch { return null; }
        }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var art = new Border { Height = 180, CornerRadius = new CornerRadius(16), Background = new LinearGradientBrush(Theme.Blue, Color.FromRgb(100, 210, 255), 45) };
            var t = CT("", 16, null, FontWeights.SemiBold); var a = CT("", 12.5, L.MutB); var bar = new Bar { Height = 4, Fill = Theme.White, Margin = new Thickness(0, 10, 0, 4) };
            var pos = CT("", 11, L.MutB); var dur = CT("", 11, L.MutB); var vol = new Slider { Minimum = 0, Maximum = 100, Width = 220, VerticalAlignment = VerticalAlignment.Center };
            var playB = K.Btn(Icons.Auto(Icons.Play, Brushes.Black, 18), Media.Toggle, 52, Theme.White);
            bool dragging = false; vol.PreviewMouseDown += (s, e) => dragging = true; vol.PreviewMouseUp += (s, e) => { dragging = false; Audio.Set((int)vol.Value); };
            refresh = () =>
            {
                t.Text = Media.Active ? Media.Title : "Nothing playing"; a.Text = Media.Active ? $"{Media.Artist}  ·  {Media.AppName()}" : "Spotify · YouTube · any app";
                var img = ArtImage(Media.Art, 320); art.Background = img != null ? new ImageBrush(img) { Stretch = Stretch.UniformToFill } : new LinearGradientBrush(Theme.Blue, Color.FromRgb(100, 210, 255), 45);
                double p = Media.LivePos(); bar.Value = Media.Dur > 0 ? p / Media.Dur : 0; pos.Text = TimeSpan.FromSeconds(p).ToString(@"m\:ss"); dur.Text = TimeSpan.FromSeconds(Media.Dur).ToString(@"m\:ss");
                ((System.Windows.Shapes.Path)playB.Child).Data = Media.Playing ? Icons.Pause : Icons.Play;
                if (!dragging) { Audio.Read(); vol.Value = Audio.Volume; }
            };
            refresh();
            var ctl = K.Row(18, K.Btn(Icons.Auto(Icons.Prev, L.FgB, 16), Media.Prev, 40, Brushes.Transparent), playB, K.Btn(Icons.Auto(Icons.Next, L.FgB, 16), Media.Next, 40, Brushes.Transparent)); ctl.HorizontalAlignment = HorizontalAlignment.Center; ctl.Margin = new Thickness(0, 8, 0, 8);
            return K.Col(art, new Border { Height = 10 }, t, a, bar, Two(pos, dur), ctl, K.Row(10, Icons.Make(Icons.Vol, L.FgB, 16), vol));
        }
    }

    // ---------------- System stats ----------------
    class StatsTile : Tile
    {
        Ring cpu, ram; TextBlock ct, rt;
        public StatsTile() { W = 2.1; }
        public override bool HasCard => true;
        protected override UIElement Build()
        {
            ct = K.T("0", Fs, L.FgB, FontWeights.SemiBold); rt = K.T("0", Fs, L.FgB, FontWeights.SemiBold);
            cpu = new Ring(Th * .8, Th * .075, K.Col(Center(ct), Center(K.T("CPU", Fs * .5, L.MutB, FontWeights.SemiBold)))); ram = new Ring(Th * .8, Th * .075, K.Col(Center(rt), Center(K.T("RAM", Fs * .5, L.MutB, FontWeights.SemiBold))));
            var r = K.Row(Th * .1, cpu, ram); r.HorizontalAlignment = HorizontalAlignment.Center; return r;
        }
        static TextBlock Center(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
        static Brush Heat(double p) => p > 85 ? Theme.RedB : p > 65 ? Theme.OrangeB : Theme.GreenB;
        public override void Refresh() { ct.Text = $"{Hub.Cpu:0}"; rt.Text = $"{Hub.MemPct:0}"; cpu.Set(Hub.Cpu, Heat(Hub.Cpu)); ram.Set(Hub.MemPct, Theme.BlueB); }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var c = CT("", 26, null, FontWeights.SemiBold); var m = CT("", 26, null, FontWeights.SemiBold); var ms = CT("", 11.5, L.MutB); var hist = new StackPanel { Orientation = Orientation.Horizontal, Height = 60, Margin = new Thickness(0, 10, 0, 10) }; var drives = new StackPanel();
            refresh = () =>
            {
                c.Text = $"{Hub.Cpu:0}%"; m.Text = $"{Hub.MemPct:0}%"; ms.Text = $"{K.Bytes(Hub.MemUsed)} of {K.Bytes(Hub.MemTotal)}";
                hist.Children.Clear(); foreach (var v in Hub.CpuHist) hist.Children.Add(new Border { Width = 4, Height = Math.Max(1, v / 100 * 58), Background = Heat(v), Margin = new Thickness(0, 0, 1, 0), VerticalAlignment = VerticalAlignment.Bottom });
                drives.Children.Clear(); foreach (var d in Hub.Drives) drives.Children.Add(new StackPanel { Margin = new Thickness(0, 6, 0, 0), Children = { Two(CT($"{(d.Label == "" ? "Local Disk" : d.Label)} ({d.Name})", 12.5), CT($"{K.Bytes(d.Free)} free", 12, L.MutB)), new Bar { Height = 5, Margin = new Thickness(0, 4, 0, 0), Value = 1 - (double)d.Free / d.Total, Fill = Theme.BlueB } } });
            };
            refresh();
            var top = new UniformGrid2(2); top.Add(K.Col(CT("CPU", 10.5, L.MutB, FontWeights.SemiBold), c)); top.Add(K.Col(CT("MEMORY", 10.5, L.MutB, FontWeights.SemiBold), m, ms));
            var tm = PillBtn("Task Manager", () => Hub.Launch("taskmgr.exe")); tm.HorizontalAlignment = HorizontalAlignment.Left; tm.Margin = new Thickness(0, 12, 0, 0);
            return K.Col(top, hist, CT("STORAGE", 10.5, L.MutB, FontWeights.SemiBold), drives, tm);
        }
    }

    // ---------------- Quick toggles ----------------
    class TogglesTile : Tile
    {
        Border wifi, bt;
        public TogglesTile() { W = 3.4; }
        public override bool HasCard => true; public override double CardWidth => 300;
        protected override UIElement Build()
        {
            wifi = Pill(Icons.Wifi, () => Radios.Toggle(Windows.Devices.Radios.RadioKind.WiFi)); bt = Pill(Icons.Bt, () => Radios.Toggle(Windows.Devices.Radios.RadioKind.Bluetooth));
            var grid = K.Btn(Icons.Make(Icons.Grid, L.FgB, Th * .26), () => DockWindow.Instance?.ToggleCard(this), Th * .54, Theme.Fz(Color.FromArgb(24, L.Fg.R, L.Fg.G, L.Fg.B)), Th * .16);
            return K.Row(Th * .1, wifi, bt, grid);
        }
        Border Pill(Geometry g, Action a) { var b = new Border { Width = Th * 1.1, Height = Th * .54, CornerRadius = new CornerRadius(Th * .27), Child = Icons.Make(g, L.FgB, Th * .26, 2.2), Cursor = Cursors.Hand }; K.Press(b, a); return b; }
        public override void Refresh()
        {
            Style(wifi, Radios.WiFi == true); Style(bt, Radios.Bluetooth == true);
            void Style(Border b, bool on) { b.Background = on ? Theme.Fz(Color.FromArgb(70, 10, 132, 255)) : Theme.Fz(Color.FromArgb(24, L.Fg.R, L.Fg.G, L.Fg.B)); ((System.Windows.Shapes.Path)b.Child).Stroke = on ? Theme.Fz(Color.FromRgb(90, 169, 255)) : L.FgB; }
        }
        public override void OnClick() { }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var list = new StackPanel();
            refresh = () =>
            {
                list.Children.Clear(); Audio.Read();
                Row(Icons.Wifi, "Wi-Fi", Radios.WiFi == true, () => Radios.Toggle(Windows.Devices.Radios.RadioKind.WiFi));
                if (Radios.Bluetooth != null) Row(Icons.Bt, "Bluetooth", Radios.Bluetooth == true, () => Radios.Toggle(Windows.Devices.Radios.RadioKind.Bluetooth));
                Row(Icons.Mic, "Microphone", !Audio.MicMuted, () => Audio.ToggleMute(true));
                Row(Icons.Vol, "Sound", !Audio.Muted, () => Audio.ToggleMute(false));
                Link(Icons.Desktop, "Show desktop", () => Native.Keys("win+d"));
                Link(Icons.Gear, "Windows quick settings", () => Native.Keys("win+a"));
                Link(Icons.Lock, "Lock PC", () => Native.LockWorkStation());
            };
            void Row(Geometry g, string name, bool on, Action a)
            {
                var sw = new Border { Width = 38, Height = 22, CornerRadius = new CornerRadius(11), Background = on ? Theme.GreenB : L.LineB, Cursor = Cursors.Hand, Child = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = Theme.White, HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new Thickness(3, 0, 3, 0) } };
                K.Press(sw, () => { a(); System.Threading.Tasks.Task.Delay(700).ContinueWith(_ => Ui.Post(() => DockWindow.Instance?.RefreshCard())); });
                list.Children.Add(new Border { Padding = new Thickness(0, 8, 0, 8), BorderBrush = L.LineB, BorderThickness = new Thickness(0, 0, 0, 1), Child = Two(K.Row(12, Circle(g, on), CT(name, 13)), sw) });
            }
            void Link(Geometry g, string name, Action a)
            {
                var row = new Border { Padding = new Thickness(0, 8, 0, 8), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = K.Row(12, Circle(g, false), CT(name, 13)) }; K.Press(row, a); list.Children.Add(row);
            }
            Border Circle(Geometry g, bool on) => new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = on ? Theme.BlueB : Theme.Fz(Color.FromArgb(24, L.Fg.R, L.Fg.G, L.Fg.B)), Child = Icons.Make(g, on ? Theme.White : L.FgB, 14, 2) };
            refresh(); return list;
        }
    }

    // ---------------- Battery ----------------
    class BatteryTile : Tile
    {
        Border fill; TextBlock pct; Grid box;
        public BatteryTile() { W = 1.1; }
        protected override UIElement Build()
        {
            fill = new Border { VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(0, 0, Th * .18, Th * .18) };
            pct = K.T("", Fs * 1.05, Theme.White, FontWeights.Bold); pct.HorizontalAlignment = HorizontalAlignment.Center;
            box = new Grid { Width = Th * .82, Height = Th * .82, ClipToBounds = true }; box.Children.Add(new Border { CornerRadius = new CornerRadius(Th * .2), Background = Theme.Fz(Color.FromArgb(60, 10, 132, 255)) }); box.Children.Add(fill); box.Children.Add(pct);
            box.Clip = new RectangleGeometry(new Rect(0, 0, Th * .82, Th * .82), Th * .2, Th * .2);
            return box;
        }
        public override void Refresh()
        {
            int b = Hub.Battery; bool ac = b < 0;
            fill.Height = Th * .82 * (ac ? 1 : b / 100.0);
            fill.Background = ac ? Theme.BlueB : Hub.Charging ? Theme.GreenB : b <= 20 ? Theme.RedB : Theme.BlueB;
            pct.Text = ac ? "AC" : (Hub.Charging ? "⚡" : "") + b;
            ToolTip = ac ? "Plugged in (no battery)" : $"Battery {b}%{(Hub.Charging ? ", charging" : "")}";
        }
    }

    // ---------------- Clocks ----------------
    class TimeCardTile : Tile
    {
        TextBlock time, day, num, temp;
        public TimeCardTile() { W = 1.7; }
        public override bool NeedsClock => true;
        protected override UIElement Build()
        {
            Padding = new Thickness(0); Background = Theme.Black; BorderThickness = new Thickness(0); ClipToBounds = true;
            time = K.T("", Fs * 1.15, Theme.White, FontWeights.Bold); time.HorizontalAlignment = HorizontalAlignment.Center;
            day = K.T("", Fs * .72, Theme.White, FontWeights.Bold); num = K.T("", Fs * .72, Theme.Fz(Color.FromArgb(190, 255, 255, 255)), FontWeights.SemiBold);
            temp = K.T("", Fs * .72, Theme.Black, FontWeights.Bold); temp.HorizontalAlignment = HorizontalAlignment.Center;
            var circle = new Border { Width = Th * .34, Height = Th * .34, CornerRadius = new CornerRadius(Th * .17), Background = Theme.Fz(Color.FromRgb(229, 229, 234)), Child = temp };
            var g = new Grid(); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.15, GridUnitType.Star) }); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var top = new Border { Background = Theme.RedB, CornerRadius = new CornerRadius(Th * .3, Th * .3, 0, 0), Child = time };
            var bottom = Two(K.Row(3, day, num), circle); bottom.Margin = new Thickness(Th * .14, 0, Th * .08, 0);
            g.Children.Add(top); Grid.SetRow(bottom, 1); g.Children.Add(bottom);
            return g;
        }
        public override void Refresh() { var d = DateTime.Now; time.Text = Tiles.Clock(d); day.Text = d.ToString("ddd"); num.Text = d.Day.ToString(); temp.Text = Weather.Ok ? $"{Weather.Temp:0}°" : "--"; }
        public override void OnClick() { var w = Tiles.Make("weather"); if (w != null) { w.Setup(Th); DockWindow.Instance?.ToggleCard(w, this); } }
    }
    class ClockTile : Tile
    {
        TextBlock time, ampm, date;
        public ClockTile() { W = 2.3; }
        public override bool NeedsClock => true;
        protected override UIElement Build() { time = Big(""); ampm = Lab(""); ampm.Margin = new Thickness(2, Fs * .5, 0, 0); date = Lab(""); return K.Col(K.Row(0, time, ampm), date); }
        public override void Refresh() { var d = DateTime.Now; time.Text = Tiles.Clock(d); ampm.Text = Tiles.AmPm(d); date.Text = d.ToString("ddd, MMM d"); }
    }

    // ---------------- Weather ----------------
    class WeatherTile : Tile
    {
        System.Windows.Shapes.Path ic; TextBlock temp, hl;
        public WeatherTile() { W = 2.2; }
        public override bool HasCard => true; public override double CardWidth => 340;
        protected override UIElement Build() { ic = Icons.Make(Icons.Sun, Theme.YellowB, Th * .5, 2); temp = Mid("--°"); hl = Lab(""); var c = K.Col(temp, hl); c.Margin = new Thickness(Th * .15, 0, 0, 0); return K.Row(0, ic, c); }
        public override void Refresh() { if (!Weather.Ok) return; ic.Data = Tiles.WxIcon(Weather.Code); ic.Stroke = Weather.Code == 0 ? Theme.YellowB : L.FgB; temp.Text = $"{Weather.Temp:0}°"; hl.Text = $"H{Weather.High:0}° L{Weather.Low:0}°"; }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            refresh = null;
            if (!Weather.Ok) return CT("Loading weather…", 13, L.MutB);
            var hours = new UniformGrid2(Math.Max(1, Weather.Hours.Count));
            foreach (var h in Weather.Hours) hours.Add(Center(CT(h.hour.ToString("htt").ToLower(), 11, L.MutB), Icons.Make(Tiles.WxIcon(h.code), L.FgB, 18, 1.8), CT($"{h.t:0}°", 12.5, null, FontWeights.SemiBold)));
            var days = new StackPanel();
            foreach (var d in Weather.Days.Take(6)) days.Children.Add(new Border { Padding = new Thickness(0, 5, 0, 5), Child = Two(K.Row(10, CT(d.day.Date == DateTime.Today ? "Today" : d.day.ToString("ddd"), 12.5), Icons.Make(Tiles.WxIcon(d.code), L.FgB, 16, 1.8)), CT($"{d.lo:0}°  /  {d.hi:0}°", 12.5, null, FontWeights.SemiBold)) });
            var head = Two(K.Col(CT(Weather.City, 15, null, FontWeights.SemiBold), CT($"{Weather.Condition(Weather.Code)} · feels {Weather.Feels:0}°", 12, L.MutB), CT($"{Weather.Temp:0}°", 48, null, FontWeights.Light)), Icons.Make(Tiles.WxIcon(Weather.Code), Weather.Code == 0 ? Theme.YellowB : L.FgB, 56, 1.6));
            var stats = CT($"Wind {Weather.Wind:0} km/h  ·  Humidity {Weather.Humidity}%  ·  Rain {Weather.RainChance}%", 11.5, L.MutB);
            return K.Col(head, stats, new Border { Height = 1, Background = L.LineB, Margin = new Thickness(0, 10, 0, 10) }, hours, new Border { Height = 1, Background = L.LineB, Margin = new Thickness(0, 10, 0, 6) }, days);
            static StackPanel Center(params UIElement[] e) { var s = K.Col(e); foreach (FrameworkElement f in e) f.HorizontalAlignment = HorizontalAlignment.Center; return s; }
        }
    }

    // ---------------- Storage ----------------
    class StorageTile : Tile
    {
        TextBlock free, pct; Bar bar;
        public StorageTile() { W = 3.2; }
        protected override UIElement Build() { free = K.T("", Fs * 1.05, L.FgB, FontWeights.SemiBold); pct = Lab(""); bar = new Bar { Height = Th * .09, Margin = new Thickness(0, Th * .06, 0, 0), Fill = Theme.RedB }; return K.Col(Two(Lab("Storage"), pct), free, bar); }
        public override void Refresh() { var c = Hub.Drives.FirstOrDefault(d => d.Name.StartsWith("C", StringComparison.OrdinalIgnoreCase)) ?? Hub.Drives.FirstOrDefault(); if (c == null) return; double used = 1 - (double)c.Free / c.Total; free.Text = $"{K.Bytes(c.Free)} free of {K.Bytes(c.Total)}"; pct.Text = $"{used * 100:0}%"; bar.Value = used; bar.Fill = used > .9 ? Theme.RedB : Theme.BlueB; }
        public override void OnClick() => Hub.Launch("explorer.exe", "shell:MyComputerFolder");
    }

    // ---------------- Todos ----------------
    class TodosTile : Tile
    {
        Ring ring; TextBlock title, sub, count;
        public TodosTile() { W = 3; }
        public override bool HasCard => true; public override double CardWidth => 320;
        protected override UIElement Build() { count = K.T("", Fs * .85, L.FgB, FontWeights.SemiBold); ring = new Ring(Th * .62, Th * .07, count); title = K.T("", Fs * 1.02, L.FgB, FontWeights.SemiBold); title.MaxWidth = Th * 1.9; sub = Lab(""); var c = K.Col(title, sub); c.Margin = new Thickness(Th * .16, 0, 0, 0); return K.Row(0, ring, c); }
        public override void Refresh()
        {
            var t = Store.D.Todos; int done = t.Count(x => x.Done); var next = t.FirstOrDefault(x => !x.Done);
            ring.Set(t.Count == 0 ? 100 : 100.0 * done / t.Count, Theme.GreenB); count.Text = t.Count == 0 || next == null ? "✓" : $"{t.Count - done}";
            title.Text = next?.Text ?? "All done"; sub.Text = next != null ? $"{done}/{t.Count} done" : "Click to add one";
        }
        public override FrameworkElement BuildCard(out Action refresh)
        {
            var box = new TextBox { FontSize = 13, Padding = new Thickness(10, 7, 10, 7), Background = Theme.Fz(Color.FromArgb(20, L.Fg.R, L.Fg.G, L.Fg.B)), Foreground = L.FgB, CaretBrush = L.FgB, BorderBrush = L.LineB, BorderThickness = new Thickness(1) };
            var list = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            Action r = null;
            r = () =>
            {
                list.Children.Clear();
                if (Store.D.Todos.Count == 0) list.Children.Add(CT("Nothing yet. A clear list is a clear mind.", 12, L.MutB));
                foreach (var item in Store.D.Todos.ToList())
                {
                    var chk = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(7), BorderBrush = item.Done ? Theme.GreenB : L.MutB, BorderThickness = new Thickness(1.5), Background = item.Done ? Theme.GreenB : Brushes.Transparent, Cursor = Cursors.Hand, Child = item.Done ? Icons.Make(Icons.Check, Theme.White, 12, 3) : null };
                    K.Press(chk, () => { item.Done = !item.Done; Store.Save(); r(); });
                    var del = K.Btn(Icons.Make(Icons.Close, L.MutB, 10, 2), () => { Store.D.Todos.Remove(item); Store.Save(); r(); }, 22, Brushes.Transparent);
                    var txt = CT(item.Text, 13, item.Done ? L.MutB : L.FgB); if (item.Done) txt.TextDecorations = TextDecorations.Strikethrough;
                    list.Children.Add(new Border { Padding = new Thickness(0, 7, 0, 7), BorderBrush = L.LineB, BorderThickness = new Thickness(0, 0, 0, 1), Child = Two(K.Row(10, chk, txt), del) });
                }
            };
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter && box.Text.Trim().Length > 0) { Store.D.Todos.Add(new TodoItem { Text = box.Text.Trim(), At = DateTimeOffset.Now.ToUnixTimeMilliseconds() }); box.Text = ""; Store.Save(); r(); } };
            r(); refresh = null;
            box.Loaded += (s, e) => box.Focus();
            return K.Col(CT("Type a task and press Enter", 11.5, L.MutB), box, list);
        }
    }

    // ---------------- Volume ----------------
    class VolumeTile : Tile
    {
        TextBlock pct; Bar bar; System.Windows.Shapes.Path ic;
        public VolumeTile() { W = 3; }
        protected override UIElement Build() { ic = Icons.Make(Icons.Vol, L.FgB, Th * .3, 2); pct = Lab(""); bar = new Bar { Height = Th * .14, Fill = Theme.BlueB, Margin = new Thickness(0, Th * .08, 0, 0) }; return K.Col(Two(K.Row(6, ic, K.T("Speakers", Fs, L.FgB, FontWeights.SemiBold)), pct), bar); }
        public override void Refresh() { Audio.Read(); pct.Text = $"{Audio.Volume}%"; bar.Value = Audio.Muted ? 0 : Audio.Volume / 100.0; ic.Data = Audio.Muted ? Icons.Mute : Icons.Vol; }
        public override void OnWheel(int d) { Audio.Set(Math.Clamp(Audio.Volume + (d > 0 ? 4 : -4), 0, 100)); Refresh(); }
        public override void OnClick() { Audio.ToggleMute(false); Refresh(); }
    }

    /// <summary>Simple equal-width grid.</summary>
    public class UniformGrid2 : System.Windows.Controls.Primitives.UniformGrid
    {
        public UniformGrid2(int cols) { Columns = cols; }
        public void Add(UIElement e) { if (e is FrameworkElement f) f.Margin = new Thickness(0, 0, 10, 10); Children.Add(e); }
    }
}
