// WindX² — settings and personal data, saved as JSON in %AppData%\WindX2. Made by Bharath.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace WindX2.Core
{
    public class PinnedApp { public string Name { get; set; } public string Path { get; set; } public string Args { get; set; } }
    public class TodoItem { public string Text { get; set; } public bool Done { get; set; } public long At { get; set; } }

    public class Settings
    {
        public string Look { get; set; } = "liquid";          // liquid | ios | glass | midnight | black | white
        public string Taskbar { get; set; } = "keep";         // keep | autohide | hide   (keep = never touch the Windows taskbar)
        public string DockPosition { get; set; } = "bottom";  // bottom | top
        public string DockSize { get; set; } = "m";           // s | m | l
        public bool DockEnabled { get; set; } = true;
        public bool NotchEnabled { get; set; } = true;
        public bool ReserveSpace { get; set; } = true;        // maximized apps stop above the dock
        public bool Clock24 { get; set; } = false;
        public bool Sounds { get; set; } = true;
        public bool StartWithWindows { get; set; } = false;
        public string City { get; set; } = "Bengaluru";
        public int FocusMinutes { get; set; } = 25;
        public int BreakMinutes { get; set; } = 5;
        public int TimerSeconds { get; set; } = 300;
        public List<string> Left { get; set; } = new() { "claude", "screentime" };
        public List<string> Right { get; set; } = new() { "nowplaying", "stats", "toggles", "timecard" };
        public List<PinnedApp> Pinned { get; set; } = new();
    }

    public class UserData
    {
        public List<TodoItem> Todos { get; set; } = new();
        public string Note { get; set; } = "";
    }

    public static class Store
    {
        public static readonly string Dir = Environment.GetEnvironmentVariable("WINDX2_DATA") ?? System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindX2");
        static readonly string SettingsFile = System.IO.Path.Combine(Dir, "settings.json");
        static readonly string DataFile = System.IO.Path.Combine(Dir, "data.json");
        static readonly JsonSerializerOptions Opt = new() { WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        public static Settings S { get; private set; } = new();
        public static UserData D { get; private set; } = new();
        public static event Action Changed;
        static Timer saveTimer;

        public static void Load()
        {
            Directory.CreateDirectory(Dir);
            try { if (File.Exists(SettingsFile)) S = JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsFile)) ?? new(); } catch { S = new(); }
            try { if (File.Exists(DataFile)) D = JsonSerializer.Deserialize<UserData>(File.ReadAllText(DataFile)) ?? new(); } catch { D = new(); }
            if (S.Pinned.Count == 0) S.Pinned = DefaultPins();
        }

        static List<PinnedApp> DefaultPins()
        {
            string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var cands = new List<PinnedApp>
            {
                new() { Name = "File Explorer", Path = @"C:\Windows\explorer.exe" },
                new() { Name = "Microsoft Edge", Path = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" },
                new() { Name = "Google Chrome", Path = @"C:\Program Files\Google\Chrome\Application\chrome.exe" },
                new() { Name = "Brave", Path = System.IO.Path.Combine(la, @"BraveSoftware\Brave-Browser\Application\brave.exe") },
                new() { Name = "VS Code", Path = System.IO.Path.Combine(la, @"Programs\Microsoft VS Code\Code.exe") },
            };
            return cands.FindAll(c => File.Exists(c.Path));
        }

        /// <summary>Notify the UI and save shortly after (batched, never on every keystroke).</summary>
        public static void Save()
        {
            Changed?.Invoke();
            saveTimer?.Dispose();
            saveTimer = new Timer(_ => SaveNow(), null, 400, Timeout.Infinite);
        }

        public static void SaveNow()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(SettingsFile, JsonSerializer.Serialize(S, Opt));
                File.WriteAllText(DataFile, JsonSerializer.Serialize(D, Opt));
            }
            catch { }
        }
    }
}
