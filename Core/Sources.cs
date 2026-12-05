using System;
using System.Collections.Generic;
using System.Globalization;

namespace AtlasDisplay.Core
{
    /// <summary>Frame sources. Each yields one frame per tick and never blocks on hardware.</summary>
    public static class Sources
    {
        public static IEnumerable<DisplayFrame> Static(Digits d)
        {
            while (true) yield return new DisplayFrame(d);
        }

        public static IEnumerable<DisplayFrame> Play(List<Token> toks, bool loop)
        {
            var rng = new Random();
            do
            {
                foreach (var t in toks)
                {
                    for (int i = 0; i < t.Count; i++)
                    {
                        var d = new Digits(Pick(t.Chars[0], rng), Pick(t.Chars[1], rng), Pick(t.Chars[2], rng), t.Dot);
                        yield return new DisplayFrame(d, t.Flash);
                    }
                }
            } while (loop);
        }

        static byte Pick(char c, Random rng) => (byte)(c == '?' ? rng.Next(10) : c - '0');

        /// <summary>Live CPU/GPU temperature. Follows the mode the display reports, like ZEUS CAST.</summary>
        public static IEnumerable<DisplayFrame> Live(DisplayService svc)
        {
            while (true)
            {
                var s = Services.Sensors.Snapshot;
                var cfg = Services.Settings;

                if (s.CpuTemp == null)
                {
                    svc.Note = s.Ready ? s.Error : "Starting sensors...";
                    yield return DisplayFrame.Zero;
                    continue;
                }

                svc.Note = "";
                double t = svc.Mode == 2 ? (s.GpuTemp ?? s.CpuTemp.Value) : s.CpuTemp.Value;
                var d = Digits.FromTemperature(t, cfg.Fahrenheit);
                bool alarm = cfg.AlarmEnabled && t >= cfg.AlarmThresholdC;
                yield return new DisplayFrame(d, d, alarm);
            }
        }

        public static IEnumerable<DisplayFrame> Load(bool ram)
        {
            var d = Digits.Zero;
            while (true)
            {
                var s = Services.Sensors.Snapshot;
                double? v = ram ? s.RamLoad : s.CpuLoad;
                if (v.HasValue) d = ram ? Digits.FromTenthPercent(v.Value) : Digits.FromWholePercent(v.Value);
                yield return new DisplayFrame(d);
            }
        }
    }
}
