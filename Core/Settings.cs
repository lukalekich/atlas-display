using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AtlasDisplay.Core
{
    public enum SourceKind { Live, Number, Clock, CpuLoad, Ram, Animation, Off }

    public sealed class AppSettings
    {
        public bool LaunchMinimizedOnStartup { get; set; } = true;
        public bool CloseToTray { get; set; } = true;
        public bool ShowAmbientInTray { get; set; }
        public string Language { get; set; } = "en";
        public bool PawnIOSetupPrompted { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public SourceKind DefaultSource { get; set; } = SourceKind.Live;

        public bool Fahrenheit { get; set; }
        public bool AlarmEnabled { get; set; }
        public int AlarmThresholdC { get; set; } = 85;
        public bool LoopAnimations { get; set; } = true;
        public string CustomNumber { get; set; } = "123";
        public string CustomFrames { get; set; } = "123 12.3 ???*5 888!*10";
    }

    public static class SettingsStore
    {
        static string FilePath => Path.Combine(Log.Folder, "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath));
                    if (s != null) return s;
                }
            }
            catch (Exception e) { Log.Write("Could not read settings: " + e.Message); }
            return new AppSettings();
        }

        public static void Save(AppSettings s)
        {
            try
            {
                Directory.CreateDirectory(Log.Folder);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception e) { Log.Write("Could not save settings: " + e.Message); }
        }
    }
}
