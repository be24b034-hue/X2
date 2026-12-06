// WindX² — the six looks, colours, fonts and icons. Made by Bharath.
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace WindX2.UI
{
    public class Look
    {
        public string Key, Name; public bool Glass;
        public Color Tint, CardTint, Tile, TileBorder, Fg, Mut, Line, Rim, Solid;
        public double Refract, Blur, CardBlur, Saturate;
        public Brush FgB, MutB, TileB, TileBorderB, LineB, RimB, SolidB, CardSolidB;
        public void Freeze()
        {
            Brush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
            FgB = B(Fg); MutB = B(Mut); TileB = B(Tile); TileBorderB = B(TileBorder); LineB = B(Line); RimB = B(Rim); SolidB = B(Solid); CardSolidB = B(Color.FromArgb(245, Solid.R, Solid.G, Solid.B));
        }
    }

    public static class Theme
    {
        static Color C(byte a, byte r, byte g, byte b) => Color.FromArgb(a, r, g, b);
        public static readonly Color Red = C(255, 255, 59, 48), Orange = C(255, 255, 159, 10), Green = C(255, 48, 209, 88), Blue = C(255, 10, 132, 255), Yellow = C(255, 255, 214, 10), Purple = C(255, 191, 90, 242);
        public static readonly Brush RedB = Fz(Red), OrangeB = Fz(Orange), GreenB = Fz(Green), BlueB = Fz(Blue), YellowB = Fz(Yellow), White = Fz(Colors.White), Black = Fz(Color.FromRgb(13, 13, 15));
        public static Brush Fz(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        public static readonly FontFamily Font = new("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily Mono = new("Cascadia Code, Consolas");

        public static readonly List<Look> Looks = new()
        {
            new Look { Key = "liquid", Name = "Liquid Glass", Glass = true, Tint = C(196, 20, 20, 24), CardTint = C(232, 22, 22, 26), Tile = C(87, 10, 10, 12), TileBorder = C(26, 255, 255, 255), Fg = Colors.White, Mut = C(153, 255, 255, 255), Line = C(31, 255, 255, 255), Rim = C(110, 255, 255, 255), Solid = C(225, 28, 28, 32), Refract = 18, Blur = 1, CardBlur = 14, Saturate = 1.45 },
            new Look { Key = "ios", Name = "iOS Glass", Glass = true, Tint = C(170, 52, 52, 60), CardTint = C(225, 44, 44, 52), Tile = C(34, 255, 255, 255), TileBorder = C(41, 255, 255, 255), Fg = Colors.White, Mut = C(173, 255, 255, 255), Line = C(41, 255, 255, 255), Rim = C(140, 255, 255, 255), Solid = C(215, 60, 60, 68), Refract = 13, Blur = 4, CardBlur = 16, Saturate = 1.6 },
            new Look { Key = "glass", Name = "Glass", Glass = true, Tint = C(214, 30, 30, 36), CardTint = C(238, 28, 28, 34), Tile = C(18, 255, 255, 255), TileBorder = C(26, 255, 255, 255), Fg = Colors.White, Mut = C(153, 255, 255, 255), Line = C(28, 255, 255, 255), Rim = C(72, 255, 255, 255), Solid = C(232, 34, 34, 40), Refract = 5, Blur = 16, CardBlur = 20, Saturate = 1.3 },
            new Look { Key = "midnight", Name = "Midnight", Tile = C(255, 27, 30, 39), TileBorder = C(15, 255, 255, 255), Fg = C(255, 245, 246, 248), Mut = C(140, 245, 246, 248), Line = C(20, 255, 255, 255), Rim = C(20, 255, 255, 255), Solid = C(255, 16, 18, 25) },
            new Look { Key = "black", Name = "Black", Tile = C(255, 20, 20, 21), TileBorder = C(18, 255, 255, 255), Fg = C(255, 250, 250, 250), Mut = C(133, 250, 250, 250), Line = C(23, 255, 255, 255), Rim = C(15, 255, 255, 255), Solid = C(255, 0, 0, 0) },
            new Look { Key = "white", Name = "White", Tile = Colors.White, TileBorder = C(15, 0, 0, 0), Fg = C(255, 17, 17, 20), Mut = C(133, 17, 17, 20), Line = C(20, 0, 0, 0), Rim = C(230, 255, 255, 255), Solid = C(255, 245, 245, 247) },
        };
        static Theme() { foreach (var l in Looks) l.Freeze(); }
        public static Look Current => Looks.Find(l => l.Key == Core.Store.S.Look) ?? Looks[0];
    }

    /// <summary>Stroke icons as WPF geometries (24×24 grid).</summary>
    public static class Icons
    {
        static Geometry G(string d) { var g = Geometry.Parse(d); g.Freeze(); return g; }
        public static readonly Geometry Play = G("M7 4.6 L19.5 12 L7 19.4 Z");
        public static readonly Geometry Pause = G("M6.5 4.5 H10 V19.5 H6.5 Z M14 4.5 H17.5 V19.5 H14 Z");
        public static readonly Geometry Next = G("M5 5 L15 12 L5 19 Z M17 5 H19.5 V19 H17 Z");
        public static readonly Geometry Prev = G("M19 5 L9 12 L19 19 Z M4.5 5 H7 V19 H4.5 Z");
        public static readonly Geometry Skip = G("M5 5 L14 12 L5 19 Z M16 5 H18.5 V19 H16 Z");
        public static readonly Geometry Wifi = G("M2 8.5 C7.5 3.5 16.5 3.5 22 8.5 M5 12 C9 8.4 15 8.4 19 12 M8.5 15.5 C10.5 13.8 13.5 13.8 15.5 15.5 M12 19.2 L12 19.3");
        public static readonly Geometry Bt = G("M7 7 L17 17 L12 22 V2 L17 7 L7 17");
        public static readonly Geometry Grid = G("M4 4 H10 V10 H4 Z M14 4 H20 V10 H14 Z M4 14 H10 V20 H4 Z M14 14 H20 V20 H14 Z");
        public static readonly Geometry Chevron = G("M9 6 L15 12 L9 18");
        public static readonly Geometry Phone = G("M8 2.5 H16 A2 2 0 0 1 18 4.5 V19.5 A2 2 0 0 1 16 21.5 H8 A2 2 0 0 1 6 19.5 V4.5 A2 2 0 0 1 8 2.5 Z M11 18.5 H13");
        public static readonly Geometry Spark = G("M12 2.5 L12 21.5 M2.5 12 L21.5 12 M5.3 5.3 L18.7 18.7 M18.7 5.3 L5.3 18.7 M12 2.5 L12 21.5");
        public static readonly Geometry Music = G("M9 18 V5 L20 3 V16 M9 18 A3 3 0 1 1 3 18 A3 3 0 1 1 9 18 M20 16 A3 3 0 1 1 14 16 A3 3 0 1 1 20 16");
        public static readonly Geometry Bolt = G("M13 2 L4 14 H11 L10 22 L19 10 H12 Z");
        public static readonly Geometry Gear = G("M12 9 A3 3 0 1 1 12 15 A3 3 0 1 1 12 9 M12 2 V5 M12 19 V22 M4.9 4.9 L7 7 M17 17 L19.1 19.1 M2 12 H5 M19 12 H22 M4.9 19.1 L7 17 M17 7 L19.1 4.9");
        public static readonly Geometry Close = G("M6 6 L18 18 M18 6 L6 18");
        public static readonly Geometry Check = G("M5 12.5 L10 17 L19 7");
        public static readonly Geometry Plus = G("M12 5 V19 M5 12 H19");
        public static readonly Geometry Minus = G("M5 12 H19");
        public static readonly Geometry Reset = G("M3 12 A9 9 0 1 0 6 5.3 L3 8 M3 3 V8 H8");
        public static readonly Geometry Vol = G("M4 9 H7.5 L12 5 V19 L7.5 15 H4 Z M16 9 A4 4 0 0 1 16 15 M18.5 6.5 A8 8 0 0 1 18.5 17.5");
        public static readonly Geometry Mute = G("M4 9 H7.5 L12 5 V19 L7.5 15 H4 Z M16 9 L21 15 M21 9 L16 15");
        public static readonly Geometry Mic = G("M9 6 A3 3 0 0 1 15 6 V11 A3 3 0 0 1 9 11 Z M5 11 A7 7 0 0 0 19 11 M12 18 V21");
        public static readonly Geometry Folder = G("M3 7 A2 2 0 0 1 5 5 H9 L11 7.5 H19 A2 2 0 0 1 21 9.5 V18 A2 2 0 0 1 19 20 H5 A2 2 0 0 1 3 18 Z");
        public static readonly Geometry Search = G("M11 4 A7 7 0 1 1 11 18 A7 7 0 1 1 11 4 M21 21 L16.2 16.2");
        public static readonly Geometry Trash = G("M4 7 H20 M10 11 V17 M14 11 V17 M5 7 L6 20 H18 L19 7 M9 7 V4 H15 V7");
        public static readonly Geometry Lock = G("M5 11 H19 V21 H5 Z M8 11 V7 A4 4 0 0 1 16 7 V11");
        public static readonly Geometry Desktop = G("M2 4 H22 V17 H2 Z M8 21 H16 M12 17 V21");
        public static readonly Geometry Snip = G("M6 3 A3 3 0 1 1 6 9 A3 3 0 1 1 6 3 M6 15 A3 3 0 1 1 6 21 A3 3 0 1 1 6 15 M8.1 8.1 L20 20 M8.1 15.9 L20 4");
        public static readonly Geometry Terminal = G("M3 4 H21 V20 H3 Z M7 9 L10 12 L7 15 M13 15 H17");
        public static readonly Geometry Pulse = G("M3 12 H7 L10 4 L14 20 L17 12 H21");
        public static readonly Geometry Download = G("M12 3 V15 M7.5 10.5 L12 15 L16.5 10.5 M4 17 V19 A2 2 0 0 0 6 21 H18 A2 2 0 0 0 20 19 V17");
        public static readonly Geometry Sun = G("M12 8 A4 4 0 1 1 12 16 A4 4 0 1 1 12 8 M12 2 V4 M12 20 V22 M4.9 4.9 L6.3 6.3 M17.7 17.7 L19.1 19.1 M2 12 H4 M20 12 H22 M4.9 19.1 L6.3 17.7 M17.7 6.3 L19.1 4.9");
        public static readonly Geometry Cloud = G("M7 19 H17.5 A4.5 4.5 0 0 0 17.9 10 A6 6 0 0 0 6.6 12.2 A3.5 3.5 0 0 0 7 19 Z");
        public static readonly Geometry Rain = G("M7 15 H17.5 A4.5 4.5 0 0 0 17.9 6 A6 6 0 0 0 6.6 8.2 A3.5 3.5 0 0 0 7 15 Z M8 18 L7 21 M12 18 L11 21 M16 18 L15 21");
        public static readonly Geometry Moon = G("M21 12.8 A9 9 0 1 1 11.2 3 A7 7 0 0 0 21 12.8 Z");
        public static readonly Geometry Coffee = G("M4 8 H17 V14 A5 5 0 0 1 12 19 H9 A5 5 0 0 1 4 14 Z M17 10 H18.5 A2.5 2.5 0 0 1 18.5 15 H17 M8 2 V5 M12 2 V5");
        public static readonly Geometry Plane = G("M10 3.5 A2 2 0 0 1 14 3.5 V9 L21 13 V15 L14 13 V17 L16 18.5 V20 L12 19 L8 20 V18.5 L10 17 V13 L3 15 V13 L10 9 Z");
        public static readonly Geometry Todo = G("M3 4 H21 V21 H3 Z M8 12 L10.5 14.5 L16 9");
        public static readonly Geometry Hdd = G("M2 13 H22 V21 H2 Z M5 13 L7.5 4 H16.5 L19 13 M6 17 L6.1 17");
        public static readonly Geometry Windows = G("M3 5.5 L10.5 4.5 V11.5 H3 Z M12 4.3 L21 3 V11.5 H12 Z M3 12.5 H10.5 V19.5 L3 18.5 Z M12 12.5 H21 V21 L12 19.7 Z");
        public static readonly Geometry Mark = G("M5 7 L13.5 18 M13.5 7 L5 18 M15.6 5.2 A1.9 1.9 0 1 1 18.7 6.7 L15.8 9.4 H19.3");

        public static System.Windows.Shapes.Path Make(Geometry g, Brush stroke, double size, double thickness = 2, Brush fill = null)
        {
            var p = new System.Windows.Shapes.Path { Data = g, Stroke = fill == null ? stroke : null, Fill = fill, StrokeThickness = thickness, Width = size, Height = size, Stretch = Stretch.Uniform, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, SnapsToDevicePixels = true };
            return p;
        }
        public static readonly HashSet<Geometry> Filled = new() { Play, Pause, Next, Prev, Skip, Bolt };
        public static System.Windows.Shapes.Path Auto(Geometry g, Brush b, double size, double th = 2) => Filled.Contains(g) ? Make(g, null, size, 0, b) : Make(g, b, size, th);
    }
}
