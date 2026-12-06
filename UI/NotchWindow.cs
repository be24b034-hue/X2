// WindX² — the living notch. Made by Bharath.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using WindX2.Core;

namespace WindX2.UI
{
    public class NotchWindow : Window
    {
        public static NotchWindow Instance;
        const double WinW = 780, WinH = 440;
        Grid wrap; Border island; Grid compact, activity, full;
        TextBlock cTime; StackPanel cRight; TextBlock peekText;
        string state = "collapsed"; bool pinned; DispatcherTimer hoverT, leaveT, actT;
        readonly Queue<(double w, UIElement content, int ms)> acts = new(); bool actOn;
        // expanded parts
        Border art; TextBlock mTitle, mArtist, wxTemp, wxCity, wxCond, upTime; Ring rCpu, rRam, rBat; TextBlock tCpu, tRam, tBat; System.Windows.Shapes.Path playIc, wxIc;

        static readonly Brush Ink = Theme.Fz(Color.FromRgb(245, 245, 247)), InkMut = Theme.Fz(Color.FromArgb(140, 245, 245, 247)), Card = Theme.Fz(Color.FromArgb(16, 255, 255, 255)), CardLine = Theme.Fz(Color.FromArgb(18, 255, 255, 255));

        public NotchWindow()
        {
            Instance = this;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Width = WinW; Height = WinH; Title = "WindX² Notch"; UseLayoutRounding = true;
            SourceInitialized += (s, e) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle, true);
            TextElement.SetFontFamily(this, Theme.Font);
            Build(); Place();
            hoverT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(420) }; hoverT.Tick += (s, e) => { hoverT.Stop(); SetState("expanded"); };
            leaveT = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) }; leaveT.Tick += (s, e) => { leaveT.Stop(); if (!pinned) SetState("collapsed"); };
            actT = new DispatcherTimer(); actT.Tick += (s, e) => { actT.Stop(); actOn = false; if (state == "collapsed") Size(236, 34, 17); FadeLayers(); NextAct(); };
            Media.TrackChanged += () => { if (Media.Title != "") Activity(430, ActMedia(), 4200); };
            Timers.Finished += (t, b) => Activity(420, ActText(Icons.Check, Theme.GreenB, t, b), 5000);
        }

        public void Place() { var b = App.ScreenBounds(); var wa = App.WorkArea(); Left = Math.Round(b.Left + (b.Width - WinW) / 2); Top = Store.S.Taskbar == "keep" ? wa.Top : b.Top; }

        void Build()
        {
            island = new Border { Background = Store.S.Look == "white" ? Theme.Fz(Color.FromRgb(245, 245, 247)) : Brushes.Black, CornerRadius = new CornerRadius(0, 0, 17, 17), ClipToBounds = true };
            var root = new Grid();
            compact = Compact(); activity = new Grid { Opacity = 0 }; full = Full(); full.Opacity = 0; full.IsHitTestVisible = false;
            root.Children.Add(compact); root.Children.Add(activity); root.Children.Add(full);
            island.Child = root;
            // inverse "ears" so the notch flows out of the screen edge
            Brush earFill = island.Background;
            var earL = new Path { Data = Geometry.Parse("M0,0 L14,0 L14,14 A14,14 0 0 0 0,0 Z"), Fill = earFill, Width = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(-14, 0, 0, 0) };
            var earR = new Path { Data = Geometry.Parse("M14,0 L0,0 L0,14 A14,14 0 0 1 14,0 Z"), Fill = earFill, Width = 14, Height = 14, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, -14, 0) };
            wrap = new Grid { Width = 236, Height = 34, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, ClipToBounds = false };
            wrap.Children.Add(island); wrap.Children.Add(earL); wrap.Children.Add(earR);
            wrap.MouseEnter += (s, e) => { leaveT.Stop(); if (state == "collapsed" && !actOn) SetState("peek"); if (state != "expanded") hoverT.Start(); };
            wrap.MouseLeave += (s, e) => { hoverT.Stop(); if (state != "collapsed") leaveT.Start(); };
            wrap.MouseLeftButtonUp += (s, e) => { if (state != "expanded") { hoverT.Stop(); SetState("expanded"); } };
            var shadow = new Grid(); shadow.Children.Add(wrap);
            Content = shadow;
        }

        Grid Compact()
        {
            var g = new Grid { Margin = new Thickness(16, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top, Height = 34 };
            cTime = K.T("", 13, Ink, FontWeights.SemiBold);
            var left = K.Row(7, Icons.Make(Icons.Mark, Ink, 14, 2.4), cTime); left.HorizontalAlignment = HorizontalAlignment.Left;
            cRight = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            peekText = K.T("", 12, InkMut); peekText.HorizontalAlignment = HorizontalAlignment.Center; peekText.Opacity = 0; peekText.MaxWidth = 170;
            g.Children.Add(left); g.Children.Add(peekText); g.Children.Add(cRight);
            return g;
        }

        Grid Full()
        {
            var g = new Grid { Margin = new Thickness(18, 12, 18, 16) };
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) }); g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(178) }); g.RowDefinitions.Add(new RowDefinition());
            // header
            var head = new Grid();
            var brand = K.Row(8, Icons.Make(Icons.Mark, Ink, 16, 2.4), K.T("WindX²", 14, Ink, FontWeights.SemiBold), K.T("by Bharath", 11, InkMut)); brand.HorizontalAlignment = HorizontalAlignment.Left;
            var pin = K.Btn(K.T("Pin", 11, Ink, FontWeights.SemiBold), null, 0, Card, 10); pin.Width = 44; pin.Height = 26;
            K.Press(pin, () => { pinned = !pinned; pin.Background = pinned ? Theme.BlueB : Card; });
            var settings = K.Btn(Icons.Make(Icons.Gear, Ink, 14, 2), () => { pinned = false; SetState("collapsed"); App.ShowSettings(); }, 26, Card, 10); settings.Margin = new Thickness(6, 0, 0, 0);
            upTime = K.T("", 17, Ink, FontWeights.SemiBold);
            var right = K.Row(10, upTime, pin, settings); right.HorizontalAlignment = HorizontalAlignment.Right;
            head.Children.Add(brand); head.Children.Add(right);
            g.Children.Add(head);
            // media + weather
            var mid = new Grid { Margin = new Thickness(0, 6, 0, 0) }; mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.55, GridUnitType.Star) }); mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) }); mid.ColumnDefinitions.Add(new ColumnDefinition());
            art = new Border { Width = 118, Height = 118, CornerRadius = new CornerRadius(18), Background = new LinearGradientBrush(Theme.Blue, Color.FromRgb(100, 210, 255), 45), Child = Icons.Make(Icons.Music, Theme.White, 40, 2) };
            mTitle = K.T("Nothing playing", 17, Ink, FontWeights.SemiBold); mArtist = K.T("Spotify · YouTube · any app", 12.5, InkMut);
            playIc = Icons.Auto(Icons.Play, Brushes.Black, 18);
            var ctl = K.Row(6, K.Btn(Icons.Auto(Icons.Prev, Ink, 15), Media.Prev, 36, Brushes.Transparent), K.Btn(playIc, Media.Toggle, 46, Theme.White), K.Btn(Icons.Auto(Icons.Next, Ink, 15), Media.Next, 36, Brushes.Transparent)); ctl.Margin = new Thickness(0, 12, 0, 0);
            var info = K.Col(mTitle, mArtist, ctl); info.Margin = new Thickness(16, 0, 0, 0);
            var media = new Border { Background = Card, BorderBrush = CardLine, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(16), Child = K.Row(0, art, info) };
            wxCity = K.T("", 13, Ink, FontWeights.SemiBold); wxCond = K.T("", 11.5, InkMut); wxTemp = K.T("--°", 42, Ink, FontWeights.Light); wxIc = Icons.Make(Icons.Sun, Theme.YellowB, 36, 1.8);
            var wxHead = new Grid(); var wxL = K.Col(wxCity, wxCond); wxL.VerticalAlignment = VerticalAlignment.Top; wxIc.HorizontalAlignment = HorizontalAlignment.Right; wxIc.VerticalAlignment = VerticalAlignment.Top; wxHead.Children.Add(wxL); wxHead.Children.Add(wxIc);
            var wx = new Border { Background = Card, BorderBrush = CardLine, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(16), Child = K.Col(wxHead, wxTemp) };
            mid.Children.Add(media); Grid.SetColumn(wx, 2); mid.Children.Add(wx);
            Grid.SetRow(mid, 1); g.Children.Add(mid);
            // rings + quick launch
            var bot = new Grid { Margin = new Thickness(0, 10, 0, 0) }; bot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.55, GridUnitType.Star) }); bot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) }); bot.ColumnDefinitions.Add(new ColumnDefinition());
            tCpu = K.T("", 14, Ink, FontWeights.SemiBold); tRam = K.T("", 14, Ink, FontWeights.SemiBold); tBat = K.T("", 14, Ink, FontWeights.SemiBold);
            rCpu = new Ring(64, 6, tCpu); rRam = new Ring(64, 6, tRam); rBat = new Ring(64, 6, tBat);
            StackPanel Lbl(Ring r, string s) { var t = K.T(s, 10, InkMut, FontWeights.SemiBold); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 4, 0, 0); return K.Col(r, t); }
            var rings = K.Row(26, Lbl(rCpu, "CPU"), Lbl(rRam, "MEMORY"), Lbl(rBat, "BATTERY")); rings.HorizontalAlignment = HorizontalAlignment.Center;
            var sys = new Border { Background = Card, BorderBrush = CardLine, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(12), Child = rings };
            var launch = new UniformGrid2(4);
            foreach (var (ic, name, act) in new (Geometry, string, Action)[] { (Icons.Folder, "Files", () => Hub.Launch("explorer.exe")), (Icons.Download, "Downloads", () => Hub.Launch(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"))), (Icons.Terminal, "Terminal", () => Hub.Launch("wt.exe")), (Icons.Gear, "Settings", () => Hub.Launch("ms-settings:")), (Icons.Pulse, "Tasks", () => Hub.Launch("taskmgr.exe")), (Icons.Snip, "Snip", () => Hub.Launch("ms-screenclip:")), (Icons.Desktop, "Desktop", () => Native.Keys("win+d")), (Icons.Lock, "Lock", () => Native.LockWorkStation()) })
            {
                var t = K.T(name, 10, InkMut); t.HorizontalAlignment = HorizontalAlignment.Center; var ico = Icons.Make(ic, Ink, 18, 1.9); ico.HorizontalAlignment = HorizontalAlignment.Center;
                var b = new Border { Background = Brushes.Transparent, CornerRadius = new CornerRadius(12), Padding = new Thickness(0, 6, 0, 4), Cursor = Cursors.Hand, Child = K.Col(ico, t) };
                b.MouseEnter += (s, e) => b.Background = Card; b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
                K.Press(b, () => { act(); if (!pinned) SetState("collapsed"); }); b.Margin = new Thickness(0); launch.Children.Add(b);
            }
            var lb = new Border { Background = Card, BorderBrush = CardLine, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(20), Padding = new Thickness(8), Child = launch };
            bot.Children.Add(sys); Grid.SetColumn(lb, 2); bot.Children.Add(lb);
            Grid.SetRow(bot, 2); g.Children.Add(bot);
            return g;
        }

        // ---------------- states ----------------
        void SetState(string s)
        {
            if (state == s) return; state = s;
            if (s == "expanded") { RefreshAll(); Size(740, 410, 34); }
            else if (s == "peek") Size(350, 40, 20);
            else { if (actOn) return; Size(236, 34, 17); }
            FadeLayers();
        }
        void FadeLayers()
        {
            Fade(compact, state != "expanded" && !actOn ? 1 : 0);
            Fade(activity, actOn && state != "expanded" ? 1 : 0);
            Fade(full, state == "expanded" ? 1 : 0); full.IsHitTestVisible = state == "expanded";
            Fade(peekText, state == "peek" && !actOn ? 1 : 0);
        }
        static void Fade(UIElement e, double to) => e.BeginAnimation(OpacityProperty, new DoubleAnimation(to, TimeSpan.FromMilliseconds(to > 0 ? 260 : 120)) { BeginTime = TimeSpan.FromMilliseconds(to > 0 ? 90 : 0) });
        void Size(double w, double h, double r)
        {
            var d = TimeSpan.FromMilliseconds(420); var e = new BackEase { Amplitude = .22, EasingMode = EasingMode.EaseOut };
            wrap.BeginAnimation(WidthProperty, new DoubleAnimation(w, d) { EasingFunction = e });
            wrap.BeginAnimation(HeightProperty, new DoubleAnimation(h, d) { EasingFunction = e });
            island.CornerRadius = new CornerRadius(0, 0, r, r);
        }

        // ---------------- live activities ----------------
        public void Activity(double w, UIElement content, int ms) { acts.Enqueue((w, content, ms)); if (!actOn) NextAct(); }
        void NextAct()
        {
            if (acts.Count == 0 || state == "expanded") return;
            var (w, c, ms) = acts.Dequeue(); actOn = true;
            activity.Children.Clear(); activity.Children.Add(c);
            Size(w, 48, 24); FadeLayers();
            actT.Interval = TimeSpan.FromMilliseconds(ms); actT.Start();
        }
        UIElement ActText(Geometry ic, Brush tint, string title, string sub)
        {
            var icon = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(9), Background = Theme.Fz(Color.FromArgb(50, ((SolidColorBrush)tint).Color.R, ((SolidColorBrush)tint).Color.G, ((SolidColorBrush)tint).Color.B)), Child = Icons.Auto(ic, tint, 15) };
            var r = K.Row(12, icon, K.Col(K.T(title, 13, Ink, FontWeights.SemiBold), K.T(sub, 11.5, InkMut))); r.Margin = new Thickness(18, 0, 18, 0); r.HorizontalAlignment = HorizontalAlignment.Left; return r;
        }
        UIElement ActMedia()
        {
            var img = NowPlayingTile.ArtImage(Media.Art, 72);
            var a = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(10), Background = img != null ? new ImageBrush(img) { Stretch = Stretch.UniformToFill } : Theme.BlueB, Child = img == null ? Icons.Make(Icons.Music, Theme.White, 16, 2) : null };
            var t = K.T(Media.Title, 13, Ink, FontWeights.SemiBold); t.MaxWidth = 300; var s = K.T(Media.Artist != "" ? Media.Artist : Media.AppName(), 11.5, InkMut); s.MaxWidth = 300;
            var r = K.Row(12, a, K.Col(t, s)); r.Margin = new Thickness(16, 0, 16, 0); r.HorizontalAlignment = HorizontalAlignment.Left; return r;
        }
        public void Greet()
        {
            int h = DateTime.Now.Hour; string g = h < 5 ? "Up late" : h < 12 ? "Good morning" : h < 17 ? "Good afternoon" : "Good evening";
            Activity(340, ActText(Icons.Mark, Theme.White, "WindX²", $"{g} · made by Bharath"), 3600);
        }
        public void Charging(bool on, int pct) => Activity(300, ActText(Icons.Bolt, on ? Theme.GreenB : Theme.White, on ? "Charging" : "On battery", $"{pct}%"), 3000);

        // ---------------- refresh ----------------
        public void Tick()
        {
            var now = DateTime.Now; cTime.Text = Tiles.Clock(now); upTime.Text = Tiles.Clock(now) + (Store.S.Clock24 ? "" : " " + now.ToString("tt"));
            cRight.Children.Clear();
            if (Timers.PomoRunning) cRight.Children.Add(K.Row(6, new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Theme.RedB }, K.T(K.Mmss(Timers.PomoLeft), 12.5, Ink, FontWeights.SemiBold)));
            else if (Media.Active && Media.Playing) cRight.Children.Add(Eq());
            else if (Hub.Battery >= 0) cRight.Children.Add(K.T($"{(Hub.Charging ? "⚡" : "")}{Hub.Battery}%", 12, Ink, FontWeights.SemiBold));
            else if (Weather.Ok) cRight.Children.Add(K.T($"{Weather.Temp:0}°", 12.5, Ink, FontWeights.SemiBold));
            peekText.Text = Media.Active && Media.Title != "" ? Media.Title : now.ToString("dddd, d MMM") + (Weather.Ok ? $"  ·  {Weather.Temp:0}° {Weather.Condition(Weather.Code)}" : "");
            if (state == "expanded") RefreshAll();
        }
        UIElement Eq()
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Height = 14, VerticalAlignment = VerticalAlignment.Center };
            var rnd = new Random();
            for (int i = 0; i < 4; i++)
            {
                var b = new Border { Width = 3, Height = 5, Background = Theme.GreenB, CornerRadius = new CornerRadius(1.5), Margin = new Thickness(0, 0, 2, 0), VerticalAlignment = VerticalAlignment.Bottom };
                b.BeginAnimation(HeightProperty, new DoubleAnimation(4, 14, TimeSpan.FromMilliseconds(380 + rnd.Next(300))) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
                p.Children.Add(b);
            }
            return p;
        }
        public void RefreshAll()
        {
            mTitle.Text = Media.Active && Media.Title != "" ? Media.Title : "Nothing playing"; mArtist.Text = Media.Active ? $"{Media.Artist}  ·  {Media.AppName()}" : "Spotify · YouTube · any app";
            playIc.Data = Media.Playing ? Icons.Pause : Icons.Play;
            var img = NowPlayingTile.ArtImage(Media.Art, 240);
            if (img != null) { art.Background = new ImageBrush(img) { Stretch = Stretch.UniformToFill }; art.Child = null; }
            if (Weather.Ok) { wxCity.Text = Weather.City; wxCond.Text = $"{Weather.Condition(Weather.Code)} · feels {Weather.Feels:0}°"; wxTemp.Text = $"{Weather.Temp:0}°"; wxIc.Data = Tiles.WxIcon(Weather.Code); wxIc.Stroke = Weather.Code == 0 ? Theme.YellowB : Ink; }
            tCpu.Text = $"{Hub.Cpu:0}%"; tRam.Text = $"{Hub.MemPct:0}%"; tBat.Text = Hub.Battery < 0 ? "AC" : $"{Hub.Battery}%";
            rCpu.Set(Hub.Cpu, Hub.Cpu > 85 ? Theme.RedB : Hub.Cpu > 65 ? Theme.OrangeB : Theme.GreenB); rRam.Set(Hub.MemPct, Hub.MemPct > 90 ? Theme.RedB : Theme.BlueB); rBat.Set(Hub.Battery < 0 ? 100 : Hub.Battery, Hub.Charging || Hub.Battery < 0 ? Theme.GreenB : Hub.Battery <= 20 ? Theme.RedB : Theme.BlueB);
        }
        public void ApplyLook() { Build(); Tick(); }
    }
}
