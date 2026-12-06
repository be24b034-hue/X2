// WindX² — the dock. Made by Bharath.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using WindX2.Core;

namespace WindX2.UI
{
    public class DockWindow : Window
    {
        public static DockWindow Instance;
        Border bar, shadow; StackPanel row, appsPanel;
        readonly List<Tile> tiles = new();
        CardWindow card; Tile cardTile;
        double th = 40;
        const double Shade = 16; // room for the shadow

        public DockWindow()
        {
            Instance = this;
            Glass.Prepare(this);
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; SizeToContent = SizeToContent.WidthAndHeight; Title = "WindX² Dock";
            UseLayoutRounding = true; SnapsToDevicePixels = true;
            SourceInitialized += (s, e) => { Native.MakeToolWindow(new WindowInteropHelper(this).Handle, true); Glass.Init(this); appBar = new AppBar(this); appBar.Changed += OnBarsChanged; };
            SizeChanged += (s, e) => { Place(); RebakeSoon(); };
            Build();
            ContextMenu = DockMenu();
        }

        public void Build()
        {
            th = Store.S.DockSize switch { "s" => 34, "l" => 48, _ => 40 };
            var L = Theme.Current;
            foreach (var t in tiles) t.Child = null;
            tiles.Clear();
            row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(StartButton());
            foreach (var id in Store.S.Left) AddTile(id);
            appsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 0, 4, 0) };
            row.Children.Add(appsPanel);
            foreach (var id in Store.S.Right) AddTile(id);
            RenderApps();

            double rad = Math.Round((th + 12) / 2); // true capsule: fully curved ends
            bar = new Border { CornerRadius = new CornerRadius(rad), Padding = new Thickness(5), Child = row, BorderThickness = new Thickness(1), SnapsToDevicePixels = true };
            bar.BorderBrush = new LinearGradientBrush(new GradientStopCollection { new(L.Rim, 0), new(Color.FromArgb((byte)(L.Rim.A / 4), L.Rim.R, L.Rim.G, L.Rim.B), .5), new(Color.FromArgb((byte)(L.Rim.A / 2), L.Rim.R, L.Rim.G, L.Rim.B), 1) }, 90);
            // live glass: Windows blurs the real windows behind the dock; we only add a light tint + rim
            bar.Background = Glass.Tint(L, false);
            var shadow = new Border { CornerRadius = new CornerRadius(rad), Background = Brushes.Black, Opacity = Store.S.Look == "white" ? .16 : .38, Margin = new Thickness(3, 7, 3, -3), Effect = new BlurEffect { Radius = 16, RenderingBias = RenderingBias.Performance }, CacheMode = new BitmapCache() };
            var root = new Grid { Margin = new Thickness(Shade) }; root.Children.Add(shadow); root.Children.Add(bar);
            Content = root;
            foreach (var t in tiles) t.Refresh();
            RebakeSoon();
        }

        void AddTile(string id)
        {
            var t = Tiles.Make(id); if (t == null) return;
            t.Setup(th); t.Margin = new Thickness(5, 0, 0, 0);
            tiles.Add(t); row.Children.Add(t);
            t.MouseRightButtonUp += (s, e) => { e.Handled = true; var m = DockMenu(); m.Items.Insert(0, Item($"Remove “{t.Name}”", () => { Store.S.Left.Remove(id); Store.S.Right.Remove(id); Store.Save(); Build(); })); m.Items.Insert(1, new Separator()); m.IsOpen = true; };
        }

        Border StartButton()
        {
            var L = Theme.Current; double s = th;
            var logo = Icons.Make(Icons.Mark, L.FgB, s * .5, 2.4);
            var b = new Border { Width = s, Height = s, CornerRadius = new CornerRadius(s * .3), Background = L.TileB, BorderBrush = L.TileBorderB, BorderThickness = new Thickness(1), Child = logo, Cursor = Cursors.Hand, ToolTip = "Start · right-click for more" };
            K.Press(b, () => Native.Keys("win"));
            b.MouseRightButtonUp += (o, e) => { e.Handled = true; var m = new ContextMenu(); m.Items.Add(Item("WindX² settings", App.ShowSettings)); m.Items.Add(Item("Task Manager", () => Hub.Launch("taskmgr.exe"))); m.Items.Add(Item("File Explorer", () => Hub.Launch("explorer.exe"))); m.Items.Add(new Separator()); m.Items.Add(Item("Lock", () => Native.LockWorkStation())); m.Items.Add(Item("Sign out", () => Hub.Launch("shutdown.exe", "/l"))); m.IsOpen = true; };
            return b;
        }

        // ---------------- apps ----------------
        class AppItem { public PinnedApp Pin; public string Path, Name; public List<WinInfo> Wins = new(); }
        List<AppItem> items = new(); string appsKey = "";

        public void RenderApps()
        {
            var wins = Hub.Windows; var used = new HashSet<IntPtr>(); var list = new List<AppItem>();
            foreach (var p in Store.S.Pinned)
            {
                var it = new AppItem { Pin = p, Path = p.Path, Name = p.Name };
                foreach (var w in wins) if (!used.Contains(w.Hwnd) && string.Equals(w.Path, p.Path, StringComparison.OrdinalIgnoreCase)) { it.Wins.Add(w); used.Add(w.Hwnd); }
                list.Add(it);
            }
            foreach (var g in wins.Where(w => !used.Contains(w.Hwnd)).GroupBy(w => (w.Path ?? w.Title).ToLowerInvariant()))
                list.Add(new AppItem { Path = g.First().Path, Name = ScreenTime.Name(g.First().Path), Wins = g.ToList() });
            var key = string.Join("|", list.Select(i => $"{i.Path}:{i.Wins.Count}:{i.Wins.Any(w => w.Active)}"));
            if (key == appsKey && appsPanel.Children.Count > 0) { items = list; return; }
            appsKey = key; items = list;
            appsPanel.Children.Clear();
            int pinned = Store.S.Pinned.Count;
            for (int i = 0; i < list.Count; i++)
            {
                if (i == pinned && pinned > 0) appsPanel.Children.Add(new Border { Width = 1, Height = th * .5, Background = Theme.Current.LineB, Margin = new Thickness(4, 0, 4, 0) });
                appsPanel.Children.Add(AppButton(list[i]));
            }
        }

        FrameworkElement AppButton(AppItem it)
        {
            double s = th;
            var img = new Image { Source = AppIcons.Get(it.Path), Width = s * .72, Height = s * .72, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            bool active = it.Wins.Any(w => w.Active);
            var dot = new Border { Width = active ? 12 : 4, Height = 4, CornerRadius = new CornerRadius(2), Background = it.Wins.Count > 0 ? Theme.BlueB : Brushes.Transparent, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, -1) };
            var g = new Grid { Width = s * 1.02, Height = s, Background = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = it.Name, RenderTransformOrigin = new Point(.5, 1) };
            g.Children.Add(img); g.Children.Add(dot);
            g.MouseEnter += (o, e) => K.Scale(g, 1.12, 160); g.MouseLeave += (o, e) => K.Scale(g, 1, 200);
            g.MouseLeftButtonUp += (o, e) => { K.Scale(g, 1, 200); Open(it, false); };
            g.MouseDown += (o, e) => { if (e.ChangedButton == MouseButton.Middle) Open(it, true); };
            g.MouseRightButtonUp += (o, e) => { e.Handled = true; AppMenu(it).IsOpen = true; };
            g.AllowDrop = true;
            g.Drop += (o, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] files && it.Path != null) Hub.Launch(it.Path, string.Join(" ", files.Select(f => $"\"{f}\""))); };
            return g;
        }

        void Open(AppItem it, bool newWindow)
        {
            if (newWindow || it.Wins.Count == 0) { if (!string.IsNullOrEmpty(it.Path)) Hub.Launch(it.Path); return; }
            if (it.Wins.Count == 1) { Hub.Activate(it.Wins[0].Hwnd); return; }
            int a = it.Wins.FindIndex(w => w.Active);
            Hub.Activate(it.Wins[(a + 1) % it.Wins.Count].Hwnd);
        }

        ContextMenu AppMenu(AppItem it)
        {
            var m = new ContextMenu();
            foreach (var w in it.Wins) { var ww = w; m.Items.Add(Item((w.Active ? "● " : "") + (w.Title.Length > 60 ? w.Title[..60] + "…" : w.Title), () => Hub.Activate(ww.Hwnd))); }
            if (it.Wins.Count > 0) m.Items.Add(new Separator());
            m.Items.Add(Item("New window", () => Open(it, true)));
            if (it.Pin != null) m.Items.Add(Item("Unpin from dock", () => { Store.S.Pinned.Remove(it.Pin); Store.Save(); appsKey = ""; RenderApps(); }));
            else if (!string.IsNullOrEmpty(it.Path)) m.Items.Add(Item("Pin to dock", () => { Store.S.Pinned.Add(new PinnedApp { Name = it.Name, Path = it.Path }); Store.Save(); appsKey = ""; RenderApps(); }));
            if (!string.IsNullOrEmpty(it.Path) && File.Exists(it.Path)) m.Items.Add(Item("Open file location", () => Hub.Launch("explorer.exe", $"/select,\"{it.Path}\"")));
            if (it.Wins.Count > 0) m.Items.Add(Item(it.Wins.Count > 1 ? "Close all windows" : "Close window", () => it.Wins.ForEach(w => Hub.CloseWindow(w.Hwnd))));
            return m;
        }

        static MenuItem Item(string text, Action a) { var i = new MenuItem { Header = text }; i.Click += (s, e) => a(); return i; }
        ContextMenu DockMenu()
        {
            var m = new ContextMenu();
            m.Items.Add(Item("Widgets & settings…", App.ShowSettings));
            var looks = new MenuItem { Header = "Look" };
            foreach (var l in Theme.Looks) { var lk = l; var i = Item(l.Name, () => { Store.S.Look = lk.Key; Store.Save(); App.ApplyLook(); }); i.IsChecked = Store.S.Look == l.Key; looks.Items.Add(i); }
            m.Items.Add(looks);
            m.Items.Add(new Separator());
            m.Items.Add(Item("Task Manager", () => Hub.Launch("taskmgr.exe")));
            m.Items.Add(new Separator());
            m.Items.Add(Item("Quit WindX²", App.Quit));
            return m;
        }

        // ---------------- placement + glass ----------------
        // ---- reserved screen space (maximized apps stop above the dock) ----
        AppBar appBar; string reservedKey = ""; DateTime lastSet;
        void OnBarsChanged() { if ((DateTime.UtcNow - lastSet).TotalMilliseconds < 600) return; Dispatcher.BeginInvoke(new Action(() => { reservedKey = ""; Place(); })); }
        public void ReleaseSpace() { appBar?.Release(); reservedKey = ""; }

        public void Place()
        {
            if (bar == null) return;
            bool top = Store.S.DockPosition == "top"; double barH = bar.ActualHeight > 0 ? bar.ActualHeight : th + 12;
            var b = App.ScreenBounds(); double scale = App.DpiScale();
            Left = Math.Round(b.Left + (b.Width - ActualWidth) / 2);
            if (Store.S.ReserveSpace && IsVisible && appBar != null)
            {
                int px = (int)Math.Round((barH + 16) * scale); string key = $"{top}:{px}";
                if (key != reservedKey) { reservedKey = key; lastSet = DateTime.UtcNow; appBar.Reserve(top, px); }
                double rTop = appBar.Rect.Top / scale, rBottom = appBar.Rect.Bottom / scale;
                Top = top ? rTop + 8 - Shade : rBottom - 8 - barH - Shade;
            }
            else
            {
                ReleaseSpace(); var wa = App.WorkArea();
                Top = top ? wa.Top + 8 - Shade : wa.Bottom - 8 - barH - Shade;
            }
        }
        /// <summary>Re-apply the live blur + rounded clip (only needed when the dock's size or look changes).</summary>
        public void RebakeSoon() => Dispatcher.BeginInvoke(new Action(Rebake), System.Windows.Threading.DispatcherPriority.Background);
        public void Rebake()
        {
            if (bar == null || !IsVisible || ActualWidth < 4) return;
            Glass.Apply(this, bar.CornerRadius.TopLeft, Theme.Current, false);
        }

        // ---------------- updates ----------------
        public void RefreshTiles(bool clockOnly)
        {
            foreach (var t in tiles) if (!clockOnly || t.NeedsClock) t.Refresh();
        }

        // ---------------- cards ----------------
        public void ToggleCard(Tile t, FrameworkElement anchor = null)
        {
            if (card != null && cardTile?.Id == t.Id) { CloseCard(); return; }
            CloseCard();
            cardTile = t; card = new CardWindow(t, anchor ?? t);
            card.Closed += (s, e) => { if (card == s) { card = null; cardTile = null; } };
            card.Show();
        }
        public void CloseCard() { if (card != null) { var c = card; card = null; cardTile = null; c.FadeClose(); } }
        public void RefreshCard() => card?.RefreshContent();
    }

    /// <summary>Pop-up card shown above a tile, with frosted Liquid Glass.</summary>
    public class CardWindow : Window
    {
        readonly Tile tile; readonly FrameworkElement anchor; Border panel; StackPanel inner; Action refresh; bool closing, hadFocus;
        public CardWindow(Tile t, FrameworkElement anchor)
        {
            tile = t; this.anchor = anchor;
            Glass.Prepare(this);
            Topmost = true; ShowInTaskbar = false; SizeToContent = SizeToContent.WidthAndHeight; UseLayoutRounding = true; Title = "WindX²";
            SourceInitialized += (s, e) => { Native.MakeToolWindow(new WindowInteropHelper(this).Handle, false); Glass.Init(this); };
            var L = Theme.Current;
            var content = t.BuildCard(out refresh);
            var close = K.Btn(Icons.Make(Icons.Close, L.MutB, 11, 2), () => DockWindow.Instance?.CloseCard(), 26, Theme.Fz(Color.FromArgb(20, L.Fg.R, L.Fg.G, L.Fg.B)));
            var head = new Grid { Margin = new Thickness(0, 0, 0, 12) }; head.ColumnDefinitions.Add(new ColumnDefinition()); head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(K.T(t.Name, 14, L.FgB, FontWeights.SemiBold)); Grid.SetColumn(close, 1); head.Children.Add(close);
            inner = new StackPanel { Children = { head, content }, RenderTransform = new TranslateTransform(0, 8), Opacity = 0 };
            panel = new Border { Width = t.CardWidth, Padding = new Thickness(18), CornerRadius = new CornerRadius(22), Background = Glass.Tint(L, true), BorderThickness = new Thickness(1), BorderBrush = L.TileBorderB, Child = inner };
            TextElement.SetFontFamily(panel, Theme.Font);
            var sh = new Border { CornerRadius = new CornerRadius(22), Background = Brushes.Black, Opacity = .34, Margin = new Thickness(4, 10, 4, -4), Effect = new BlurEffect { Radius = 20, RenderingBias = RenderingBias.Performance }, CacheMode = new BitmapCache() };
            var g = new Grid { Margin = new Thickness(16) }; g.Children.Add(sh); g.Children.Add(panel);
            Content = g;
            Loaded += (s, e) => { Position(); Bake(); Animate(true); Activate(); };
            SizeChanged += (s, e) => { if (IsLoaded) Bake(); };
            // close only after the card really had focus and then lost it (a click elsewhere)
            Activated += (s, e) => hadFocus = true;
            Deactivated += (s, e) => { if (!closing && hadFocus && !Core.SelfTest.Active) DockWindow.Instance?.CloseCard(); };
            KeyDown += (s, e) => { if (e.Key == Key.Escape) DockWindow.Instance?.CloseCard(); };
        }
        void Position()
        {
            var dpi = VisualTreeHelper.GetDpi(this); var p = anchor.PointToScreen(new Point(anchor.ActualWidth / 2, 0));
            double cx = p.X / dpi.DpiScaleX, top = p.Y / dpi.DpiScaleY; var wa = App.WorkArea();
            Left = Math.Clamp(cx - ActualWidth / 2, wa.Left, wa.Right - ActualWidth);
            Top = Store.S.DockPosition == "top" ? top + anchor.ActualHeight + 2 : top - ActualHeight - 2;
        }
        void Bake() => Glass.Apply(this, 22, Theme.Current, true); // live blur of the real windows behind
        void Animate(bool open)
        {
            var e = new CubicEase { EasingMode = EasingMode.EaseOut }; var d = TimeSpan.FromMilliseconds(open ? 200 : 140);
            inner.BeginAnimation(OpacityProperty, new DoubleAnimation(open ? 1 : 0, d) { EasingFunction = e });
            ((TranslateTransform)inner.RenderTransform).BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(open ? 0 : 8, d) { EasingFunction = e });
        }
        public void RefreshContent() { refresh?.Invoke(); }
        public void FadeClose() { if (closing) return; closing = true; Animate(false); var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; t.Tick += (s, e) => { t.Stop(); Close(); }; t.Start(); }
    }

    /// <summary>App icons from the shell, cached.</summary>
    public static class AppIcons
    {
        static readonly Dictionary<string, BitmapSource> cache = new(StringComparer.OrdinalIgnoreCase);
        public static BitmapSource Get(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (cache.TryGetValue(path, out var b)) return b;
            try
            {
                var info = new Native.SHFILEINFO();
                Native.SHGetFileInfo(path, 0, ref info, (uint)System.Runtime.InteropServices.Marshal.SizeOf(info), 0x100 /*SHGFI_ICON*/ | 0x0 /*LARGE*/);
                if (info.hIcon != IntPtr.Zero)
                {
                    b = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    b.Freeze(); Native.DestroyIcon(info.hIcon);
                }
            }
            catch { }
            cache[path] = b; return b;
        }
    }
}
