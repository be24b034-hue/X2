// WindX² — media, audio, radios, taskbar, timers, screen time, Claude usage, weather. Made by Bharath.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Windows.Devices.Radios;
using Windows.Media.Control;

namespace WindX2.Core
{
    static class Ui { public static void Post(Action a) { var d = Application.Current?.Dispatcher; if (d != null) d.BeginInvoke(a); } }

    // ================= Media (event driven, no polling) =================
    public static class Media
    {
        public static bool Active, Playing; public static string Title = "", Artist = "", App = "";
        public static double Pos, Dur; public static DateTime Updated;
        public static byte[] Art; public static string Key = "";
        public static event Action Changed, TrackChanged;
        static GlobalSystemMediaTransportControlsSessionManager mgr;
        static GlobalSystemMediaTransportControlsSession cur;

        public static async void Start()
        {
            try
            {
                mgr = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                mgr.CurrentSessionChanged += (_, __) => Hook();
                Hook();
            }
            catch { }
        }
        static void Hook()
        {
            try
            {
                if (cur != null) { cur.MediaPropertiesChanged -= OnProps; cur.PlaybackInfoChanged -= OnPlay; cur.TimelinePropertiesChanged -= OnTime; }
                cur = mgr.GetCurrentSession();
                if (cur != null) { cur.MediaPropertiesChanged += OnProps; cur.PlaybackInfoChanged += OnPlay; cur.TimelinePropertiesChanged += OnTime; }
                Refresh(true);
            }
            catch { }
        }
        static void OnProps(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => Refresh(true);
        static void OnPlay(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => Refresh(false);
        static void OnTime(GlobalSystemMediaTransportControlsSession s, TimelinePropertiesChangedEventArgs e) => Refresh(false);

        static async void Refresh(bool props)
        {
            try
            {
                var s = cur;
                if (s == null) { Active = false; Playing = false; Ui.Post(() => Changed?.Invoke()); return; }
                var pb = s.GetPlaybackInfo(); var tl = s.GetTimelineProperties();
                Playing = pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                Pos = tl.Position.TotalSeconds; Dur = tl.EndTime.TotalSeconds; Updated = tl.LastUpdatedTime.UtcDateTime;
                App = s.SourceAppUserModelId ?? "";
                bool newTrack = false;
                if (props)
                {
                    var p = await s.TryGetMediaPropertiesAsync();
                    string key = p.Title + "|" + p.Artist;
                    Title = p.Title ?? ""; Artist = p.Artist ?? "";
                    if (key != Key) { Key = key; newTrack = Title.Length > 0; Art = await ReadArt(p); }
                    else if (Art == null) Art = await ReadArt(p);
                }
                Active = true;
                Ui.Post(() => { Changed?.Invoke(); if (newTrack) TrackChanged?.Invoke(); });
            }
            catch { }
        }
        static async Task<byte[]> ReadArt(GlobalSystemMediaTransportControlsSessionMediaProperties p)
        {
            try
            {
                if (p.Thumbnail == null) return null;
                using var rs = await p.Thumbnail.OpenReadAsync();
                using var st = rs.AsStreamForRead(); using var ms = new MemoryStream();
                await st.CopyToAsync(ms); return ms.Length > 100 ? ms.ToArray() : null;
            }
            catch { return null; }
        }
        public static double LivePos() { var p = Pos; if (Playing && Updated != default) p += (DateTime.UtcNow - Updated).TotalSeconds; return Math.Min(p, Dur > 0 ? Dur : p); }
        public static void Toggle() { if (cur != null) _ = cur.TryTogglePlayPauseAsync(); else Native.Tap(0xB3); }
        public static void Next() { if (cur != null) _ = cur.TrySkipNextAsync(); else Native.Tap(0xB0); }
        public static void Prev() { if (cur != null) _ = cur.TrySkipPreviousAsync(); else Native.Tap(0xB1); }
        public static void Pause() { if (cur != null) _ = cur.TryPauseAsync(); }
        public static string AppName()
        {
            var s = App.ToLowerInvariant();
            foreach (var (k, v) in new[] { ("spotify", "Spotify"), ("youtube", "YouTube"), ("chrome", "Chrome"), ("msedge", "Edge"), ("brave", "Brave"), ("firefox", "Firefox"), ("zune", "Media Player"), ("vlc", "VLC") }) if (s.Contains(k)) return v;
            return App.Split('!', '.', '\\')[0];
        }
    }

    // ================= Audio (Core Audio COM) =================
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { int EnumAudioEndpoints(int f, int m, out IntPtr d); int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice ep); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr n); int UnregisterControlChangeNotify(IntPtr n); int GetChannelCount(out uint c);
        int SetMasterVolumeLevel(float db, ref Guid g); int SetMasterVolumeLevelScalar(float l, ref Guid g); int GetMasterVolumeLevel(out float db); int GetMasterVolumeLevelScalar(out float l);
        int SetChannelVolumeLevel(uint c, float db, ref Guid g); int SetChannelVolumeLevelScalar(uint c, float l, ref Guid g); int GetChannelVolumeLevel(uint c, out float db); int GetChannelVolumeLevelScalar(uint c, out float l);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    public static class Audio
    {
        public static int Volume; public static bool Muted, MicMuted;
        static IAudioEndpointVolume Ep(bool capture)
        {
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo();
                if (en.GetDefaultAudioEndpoint(capture ? 1 : 0, 1, out var dev) != 0 || dev == null) return null;
                var iid = typeof(IAudioEndpointVolume).GUID; dev.Activate(ref iid, 23, IntPtr.Zero, out object o); return o as IAudioEndpointVolume;
            }
            catch { return null; }
        }
        public static void Read() { var e = Ep(false); if (e != null) { e.GetMasterVolumeLevelScalar(out float v); e.GetMute(out Muted); Volume = (int)Math.Round(v * 100); } var c = Ep(true); if (c != null) c.GetMute(out MicMuted); }
        public static void Set(int v) { var e = Ep(false); if (e == null) return; var g = Guid.Empty; e.SetMasterVolumeLevelScalar(Math.Clamp(v / 100f, 0, 1), ref g); if (v > 0) e.SetMute(false, ref g); Read(); }
        public static void ToggleMute(bool mic) { var e = Ep(mic); if (e == null) return; var g = Guid.Empty; e.GetMute(out bool m); e.SetMute(!m, ref g); Read(); }
    }

    // ================= Wi-Fi / Bluetooth =================
    public static class Radios
    {
        public static bool? WiFi, Bluetooth; public static event Action Changed;
        static bool asked;
        public static async Task Refresh()
        {
            try
            {
                if (!asked) { await Radio.RequestAccessAsync(); asked = true; }
                var rs = await Radio.GetRadiosAsync();
                WiFi = rs.FirstOrDefault(r => r.Kind == RadioKind.WiFi)?.State == RadioState.On;
                Bluetooth = rs.Any(r => r.Kind == RadioKind.Bluetooth) ? rs.First(r => r.Kind == RadioKind.Bluetooth).State == RadioState.On : null;
                Ui.Post(() => Changed?.Invoke());
            }
            catch { }
        }
        public static async void Toggle(RadioKind kind)
        {
            try { foreach (var r in await Radio.GetRadiosAsync()) if (r.Kind == kind) await r.SetStateAsync(r.State == RadioState.On ? RadioState.Off : RadioState.On); } catch { }
            await Refresh();
        }
    }

    // ================= Windows taskbar (safe by default) =================
    public static class Taskbar
    {
        static string mode = "keep"; static int orig = -1;
        static IntPtr Tray() => Native.FindWindow("Shell_TrayWnd", null);
        static void SetState(int st) { var a = new Native.APPBARDATA { cbSize = Marshal.SizeOf<Native.APPBARDATA>(), hWnd = Tray(), lParam = new IntPtr(st) }; Native.SHAppBarMessage(0x0A, ref a); }
        static int GetState() { var a = new Native.APPBARDATA { cbSize = Marshal.SizeOf<Native.APPBARDATA>() }; return (int)Native.SHAppBarMessage(0x04, ref a).ToInt64(); }
        /// <summary>keep = never touch it; autohide; hide (WindX² takes over). Always restored on exit.</summary>
        public static void Apply(string m)
        {
            if (m == mode) return;
            if (m != "keep" && orig < 0) orig = GetState();
            mode = m;
            if (m == "hide") { SetState(1); Native.ShowWindow(Tray(), 0); }
            else if (m == "autohide") { SetState(1); Native.ShowWindow(Tray(), 5); }
            else Restore();
        }
        public static void Guard() { if (mode == "hide" && Native.IsWindowVisible(Tray())) Native.ShowWindow(Tray(), 0); }
        public static void Restore()
        {
            try { Native.ShowWindow(Tray(), 5); if (orig >= 0) SetState(orig); } catch { }
            mode = "keep";
        }
    }

    // ================= Pomodoro / timer / stopwatch =================
    public static class Timers
    {
        public static string PomoMode = "focus"; public static bool PomoRunning; public static int PomoLeft, PomoTotal, PomoDone; static DateTime pomoEnd;
        public static bool TimerRunning; public static int TimerLeft, TimerTotal; static DateTime timerEnd;
        public static bool SwRunning; static DateTime swStart; static TimeSpan swAcc;
        public static event Action Tick; public static event Action<string, string> Finished;
        static System.Windows.Threading.DispatcherTimer t;

        public static void Init()
        {
            PomoTotal = PomoLeft = Store.S.FocusMinutes * 60; TimerTotal = TimerLeft = Store.S.TimerSeconds;
            t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            t.Tick += (_, __) => Step();
        }
        static void Ensure() { bool need = PomoRunning || TimerRunning || SwRunning; if (need && !t.IsEnabled) t.Start(); if (!need && t.IsEnabled) t.Stop(); Tick?.Invoke(); }
        static void Step()
        {
            var now = DateTime.UtcNow;
            if (PomoRunning) { PomoLeft = Math.Max(0, (int)Math.Ceiling((pomoEnd - now).TotalSeconds)); if (PomoLeft == 0) { bool f = PomoMode == "focus"; if (f) PomoDone++; PomoSwitch(); Finished?.Invoke(f ? "Focus session complete" : "Break is over", f ? $"Nice work — take {Store.S.BreakMinutes} minutes." : "Back to it."); } }
            if (TimerRunning) { TimerLeft = Math.Max(0, (int)Math.Ceiling((timerEnd - now).TotalSeconds)); if (TimerLeft == 0) { TimerRunning = false; Finished?.Invoke("Timer done", "Time's up."); } }
            Ensure();
        }
        public static void PomoToggle() { PomoRunning = !PomoRunning; if (PomoRunning) pomoEnd = DateTime.UtcNow.AddSeconds(PomoLeft); Ensure(); }
        public static void PomoReset() { PomoRunning = false; PomoTotal = PomoLeft = (PomoMode == "focus" ? Store.S.FocusMinutes : Store.S.BreakMinutes) * 60; Ensure(); }
        public static void PomoSwitch() { PomoMode = PomoMode == "focus" ? "break" : "focus"; PomoReset(); }
        public static void TimerToggle() { if (TimerLeft <= 0) TimerLeft = TimerTotal; TimerRunning = !TimerRunning; if (TimerRunning) timerEnd = DateTime.UtcNow.AddSeconds(TimerLeft); Ensure(); }
        public static void TimerSet(int s) { TimerRunning = false; TimerTotal = TimerLeft = Math.Max(1, s); Store.S.TimerSeconds = TimerTotal; Store.Save(); Ensure(); }
        public static void SwToggle() { if (SwRunning) { swAcc += DateTime.UtcNow - swStart; SwRunning = false; } else { swStart = DateTime.UtcNow; SwRunning = true; } Ensure(); }
        public static void SwReset() { SwRunning = false; swAcc = TimeSpan.Zero; Ensure(); }
        public static TimeSpan SwElapsed => swAcc + (SwRunning ? DateTime.UtcNow - swStart : TimeSpan.Zero);
    }

    // ================= Screen time =================
    public class DayUsage { public Dictionary<string, double> Apps { get; set; } = new(); public double[] Hours { get; set; } = new double[24]; public int Switches { get; set; } public string First { get; set; } }
    public static class ScreenTime
    {
        static readonly string File_ = Path.Combine(Store.Dir, "screentime.json");
        public static Dictionary<string, DayUsage> Days = new();
        static DateTime last = DateTime.UtcNow; static string lastApp = ""; static DateTime lastSave = DateTime.UtcNow;
        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static void Load() { try { if (File.Exists(File_)) Days = JsonSerializer.Deserialize<Dictionary<string, DayUsage>>(File.ReadAllText(File_)) ?? new(); } catch { } }
        public static void Save() { try { lock (Days) File.WriteAllText(File_, JsonSerializer.Serialize(Days)); } catch { } }
        static readonly Dictionary<string, string> Pretty = new(StringComparer.OrdinalIgnoreCase) { ["chrome"] = "Google Chrome", ["msedge"] = "Microsoft Edge", ["brave"] = "Brave", ["firefox"] = "Firefox", ["code"] = "VS Code", ["explorer"] = "File Explorer", ["windowsterminal"] = "Terminal", ["claude"] = "Claude", ["spotify"] = "Spotify", ["unity"] = "Unity", ["devenv"] = "Visual Studio", ["blender"] = "Blender", ["discord"] = "Discord", ["telegram"] = "Telegram", ["whatsapp"] = "WhatsApp", ["taskmgr"] = "Task Manager", ["steam"] = "Steam" };
        public static string Name(string path) { var b = Path.GetFileNameWithoutExtension(path ?? ""); if (Pretty.TryGetValue(b, out var p)) return p; return b.Length > 0 ? char.ToUpper(b[0]) + b[1..] : "App"; }
        public static void Track(string path, string title)
        {
            var now = DateTime.UtcNow; double dt = Math.Min(10, (now - last).TotalSeconds); last = now;
            if (string.IsNullOrEmpty(path) || IdleSeconds() > 120) return;
            lock (Days)
            {
                if (!Days.TryGetValue(Today, out var d)) { d = new DayUsage(); Days[Today] = d; foreach (var k in Days.Keys.OrderBy(k => k).SkipLast(14).ToList()) Days.Remove(k); }
                var n = Name(path); d.Apps[n] = d.Apps.GetValueOrDefault(n) + dt; d.Hours[DateTime.Now.Hour] += dt; d.First ??= DateTime.Now.ToString("HH:mm");
                if (n != lastApp) { d.Switches++; lastApp = n; }
            }
            if ((now - lastSave).TotalSeconds > 60) { lastSave = now; Save(); }
        }
        public static DayUsage Day(string key = null) { lock (Days) return Days.GetValueOrDefault(key ?? Today); }
        public static double Total(DayUsage d) => d == null ? 0 : d.Apps.Values.Sum();
        [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO i);
        static double IdleSeconds() { var i = new LASTINPUTINFO { cbSize = 8 }; return GetLastInputInfo(ref i) ? (Environment.TickCount - (int)i.dwTime) / 1000.0 : 0; }
    }

    // ================= Claude Code usage (local history, read-only, streamed) =================
    public static class ClaudeUsage
    {
        public static long Session, Week, Today; public static string TopModel = ""; public static DateTime? ResetAt; public static bool Found;
        static readonly Dictionary<string, long> offsets = new(); static readonly List<(DateTime t, long tok, string model)> entries = new();
        public static void Scan()
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects");
            var cutoff = DateTime.UtcNow.AddDays(-7);
            if (!Directory.Exists(root)) { Found = false; return; }
            Found = true;
            foreach (var f in Directory.EnumerateFiles(root, "*.jsonl", SearchOption.AllDirectories))
            {
                try
                {
                    var fi = new FileInfo(f); if (fi.LastWriteTimeUtc < cutoff) continue;
                    long off = offsets.GetValueOrDefault(f); if (fi.Length <= off) continue;
                    using var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); fs.Seek(off, SeekOrigin.Begin);
                    using var sr = new StreamReader(fs);
                    long pos = off; string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        pos += System.Text.Encoding.UTF8.GetByteCount(line) + 1;
                        if (!line.Contains("\"usage\"")) continue;
                        try
                        {
                            using var doc = JsonDocument.Parse(line); var r = doc.RootElement;
                            if (!r.TryGetProperty("message", out var m) || !m.TryGetProperty("usage", out var u)) continue;
                            if (!r.TryGetProperty("timestamp", out var ts) || !DateTime.TryParse(ts.GetString(), null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var t) || t < cutoff) continue;
                            long Get(string k) => u.TryGetProperty(k, out var v) && v.TryGetInt64(out var x) ? x : 0;
                            entries.Add((t, Get("input_tokens") + Get("output_tokens") + Get("cache_creation_input_tokens"), m.TryGetProperty("model", out var md) ? md.GetString() ?? "" : ""));
                        }
                        catch { }
                    }
                    offsets[f] = Math.Min(pos, fi.Length);
                }
                catch { }
            }
            entries.RemoveAll(e => e.t < cutoff);
            var now = DateTime.UtcNow; DateTime? block = null;
            foreach (var e in entries.OrderBy(e => e.t)) if (block == null || (e.t - block.Value).TotalHours >= 5) block = e.t;
            bool live = block.HasValue && (now - block.Value).TotalHours < 5;
            Session = live ? entries.Where(e => e.t >= block.Value).Sum(e => e.tok) : 0; ResetAt = live ? block.Value.AddHours(5) : null;
            Week = entries.Sum(e => e.tok); Today = entries.Where(e => (now - e.t).TotalHours < 24).Sum(e => e.tok);
            TopModel = entries.GroupBy(e => e.model.Replace("claude-", "")).Where(g => g.Key.Length > 0 && g.Key != "<synthetic>").OrderByDescending(g => g.Sum(x => x.tok)).Select(g => g.Key).FirstOrDefault() ?? "";
        }
    }

    // ================= Weather (Open-Meteo, no key) =================
    public static class Weather
    {
        public static bool Ok; public static string City = ""; public static double Temp, Feels, High, Low, Wind; public static int Code, Humidity, RainChance;
        public static List<(DateTime day, int code, double hi, double lo)> Days = new();
        public static List<(DateTime hour, int code, double t)> Hours = new();
        public static event Action Changed;
        static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };
        public static async Task Load()
        {
            try
            {
                var g = JsonDocument.Parse(await http.GetStringAsync($"https://geocoding-api.open-meteo.com/v1/search?count=1&name={Uri.EscapeDataString(Store.S.City)}")).RootElement;
                if (!g.TryGetProperty("results", out var rs) || rs.GetArrayLength() == 0) return;
                var loc = rs[0]; City = loc.GetProperty("name").GetString();
                var lat = loc.GetProperty("latitude").GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture); var lon = loc.GetProperty("longitude").GetDouble().ToString(System.Globalization.CultureInfo.InvariantCulture);
                var f = JsonDocument.Parse(await http.GetStringAsync($"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&current=temperature_2m,weather_code,apparent_temperature,wind_speed_10m,relative_humidity_2m&hourly=temperature_2m,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto&forecast_days=6")).RootElement;
                var c = f.GetProperty("current"); Temp = c.GetProperty("temperature_2m").GetDouble(); Feels = c.GetProperty("apparent_temperature").GetDouble(); Code = c.GetProperty("weather_code").GetInt32(); Wind = c.GetProperty("wind_speed_10m").GetDouble(); Humidity = c.GetProperty("relative_humidity_2m").GetInt32();
                var d = f.GetProperty("daily"); Days.Clear();
                for (int i = 0; i < d.GetProperty("time").GetArrayLength(); i++) Days.Add((DateTime.Parse(d.GetProperty("time")[i].GetString()), d.GetProperty("weather_code")[i].GetInt32(), d.GetProperty("temperature_2m_max")[i].GetDouble(), d.GetProperty("temperature_2m_min")[i].GetDouble()));
                High = Days[0].hi; Low = Days[0].lo; RainChance = d.GetProperty("precipitation_probability_max")[0].ValueKind == JsonValueKind.Number ? d.GetProperty("precipitation_probability_max")[0].GetInt32() : 0;
                var h = f.GetProperty("hourly"); Hours.Clear(); var now = DateTime.Now.AddHours(-1);
                for (int i = 0; i < h.GetProperty("time").GetArrayLength() && Hours.Count < 8; i++) { var t = DateTime.Parse(h.GetProperty("time")[i].GetString()); if (t >= now) Hours.Add((t, h.GetProperty("weather_code")[i].GetInt32(), h.GetProperty("temperature_2m")[i].GetDouble())); }
                Ok = true; Ui.Post(() => Changed?.Invoke());
            }
            catch { }
        }
        public static string Condition(int c) => c == 0 ? "Clear" : c <= 2 ? "Partly cloudy" : c == 3 ? "Overcast" : c is 45 or 48 ? "Foggy" : c is >= 51 and <= 67 ? "Rain" : c is >= 71 and <= 77 ? "Snow" : c is >= 80 and <= 82 ? "Showers" : c >= 95 ? "Thunderstorm" : "—";
    }
}
