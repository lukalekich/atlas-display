using System;
using System.Collections.Generic;

namespace AtlasDisplay.Core
{
    /// <summary>Tracks which source is active and switches between them.</summary>
    public sealed class SourceManager
    {
        /// <summary>Set by the UI so events raised from the display thread are delivered on the UI thread.</summary>
        public static Action<Action> UiInvoke = a => a();

        readonly DisplayService _display;

        public SourceKind Kind { get; private set; } = SourceKind.Off;
        public string Detail { get; private set; } = "";
        public event Action Changed;

        public SourceManager(DisplayService display)
        {
            _display = display;
            _display.SourceEnded += () => UiInvoke(Off);
        }

        void Set(SourceKind kind, string detail, Func<DisplayService, IEnumerable<DisplayFrame>> factory)
        {
            Kind = kind;
            Detail = detail;
            _display.SetSource(factory);
            Changed?.Invoke();
        }

        public void Start(SourceKind kind)
        {
            switch (kind)
            {
                case SourceKind.Live: Live(); break;
                case SourceKind.CpuLoad: CpuLoad(); break;
                case SourceKind.Ram: Ram(); break;
                default: Off(); break;
            }
        }

        public void Live() { Services.Sensors.Start(); Set(SourceKind.Live, "", s => Sources.Live(s)); }
        public void CpuLoad() { Services.Sensors.Start(); Set(SourceKind.CpuLoad, "", s => Sources.Load(false)); }
        public void Ram() { Services.Sensors.Start(); Set(SourceKind.Ram, "", s => Sources.Load(true)); }
        public void Off() { Set(SourceKind.Off, "", s => Sources.Static(Digits.Zero)); }

        public void Number(Digits d, string text) { Set(SourceKind.Number, text, s => Sources.Static(d)); }

        /// <summary>Throws FormatException (and changes nothing) if the frames are invalid.</summary>
        public void Play(string name, string frames, bool loop)
        {
            var toks = Animations.ParseAll(frames);
            Set(SourceKind.Animation, name, s => Sources.Play(toks, loop));
        }

        public string Describe()
        {
            switch (Kind)
            {
                case SourceKind.Live: return "Live temperatures";
                case SourceKind.Number: return "Number " + Detail;
                case SourceKind.CpuLoad: return "CPU load";
                case SourceKind.Ram: return "RAM usage";
                case SourceKind.Animation: return "Animation: " + Detail;
                default: return "Off (000)";
            }
        }
    }
}
