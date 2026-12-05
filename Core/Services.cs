namespace AtlasDisplay.Core
{
    /// <summary>The few long-lived objects the whole app shares.</summary>
    public static class Services
    {
        public static AppSettings Settings = new AppSettings();
        public static SensorService Sensors;
        public static DisplayService Display;
        public static SourceManager Source;

        public static void Init()
        {
            Settings = SettingsStore.Load();
            Sensors = new SensorService();
            Display = new DisplayService();
            Source = new SourceManager(Display);

            switch (Settings.DefaultSource)
            {
                case SourceKind.Live:
                case SourceKind.CpuLoad:
                case SourceKind.Ram:
                    Source.Start(Settings.DefaultSource);
                    break;
                default:
                    Source.Off();
                    break;
            }
        }

        public static void Shutdown()
        {
            Display?.Dispose();
            Sensors?.Dispose();
        }
    }
}
