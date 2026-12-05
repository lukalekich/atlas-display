using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using LibreHardwareMonitor.Hardware;

namespace AtlasDisplay.Core
{
    public sealed class SensorInfo
    {
        public string Hardware, Name, Type;
        public double Value;
    }

    public sealed class SensorSnapshot
    {
        public double? CpuTemp, GpuTemp, CpuLoad, RamLoad;
        public string Error = "";
        public bool Ready;
        public List<SensorInfo> All = new List<SensorInfo>();
    }

    /// <summary>
    /// Reads sensors on its own thread so the display loop never waits on hardware.
    /// A value that disappears for a moment is held for a few seconds instead of dropping to zero.
    /// </summary>
    public sealed class SensorService : IDisposable
    {
        static readonly string[] CpuPrefs =
        {
            "CPU Package", "Core (Tctl/Tdie)", "CPU (Tctl/Tdie)", "Core Average", "Core Max", "CPU Die (average)"
        };
        static readonly string[] GpuPrefs = { "GPU Core", "GPU Hot Spot" };

        sealed class Held
        {
            double? _v;
            long _at;

            public double? Update(double? fresh, long nowMs, long maxAgeMs = 10000)
            {
                if (fresh.HasValue) { _v = fresh; _at = nowMs; return fresh; }
                return (_v.HasValue && nowMs - _at <= maxAgeMs) ? _v : null;
            }
        }

        sealed class Raw
        {
            public double? CpuTemp, GpuTemp, CpuLoad, RamLoad;
            public List<SensorInfo> All = new List<SensorInfo>();
        }

        readonly object _lock = new object();
        Thread _thread;
        volatile bool _stop;
        SensorSnapshot _snap = new SensorSnapshot();

        public SensorSnapshot Snapshot { get { lock (_lock) return _snap; } }

        public void Start()
        {
            lock (_lock)
            {
                if (_thread != null) return;
                _thread = new Thread(Run) { IsBackground = true, Name = "Sensors" };
                _thread.Start();
            }
        }

        void SleepStoppable(int ms)
        {
            for (int t = 0; t < ms && !_stop; t += 100) Thread.Sleep(100);
        }

        void Run()
        {
            var clock = Stopwatch.StartNew();
            var cpuT = new Held(); var gpuT = new Held(); var cpuL = new Held(); var ram = new Held();
            Computer pc = null;

            while (!_stop)
            {
                string error = "";
                Raw raw = null;
                try
                {
                    if (!LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled)
                        throw new InvalidOperationException("The signed PawnIO driver is required for CPU temperature readings. Install it from Settings.");
                    if (pc == null)
                    {
                        pc = new Computer { IsCpuEnabled = true, IsGpuEnabled = true, IsMemoryEnabled = true };
                        pc.Open();
                    }
                    raw = Poll(pc);
                }
                catch (Exception e)
                {
                    error = e.Message;
                    Log.Write("Sensor poll failed: " + e.Message);
                    try { pc?.Close(); } catch { }
                    pc = null;
                }

                long now = clock.ElapsedMilliseconds;
                var snap = new SensorSnapshot
                {
                    CpuTemp = cpuT.Update(raw?.CpuTemp, now),
                    GpuTemp = gpuT.Update(raw?.GpuTemp, now),
                    CpuLoad = cpuL.Update(raw?.CpuLoad, now),
                    RamLoad = ram.Update(raw?.RamLoad, now),
                    All = raw?.All ?? new List<SensorInfo>(),
                    Ready = true,
                    Error = error,
                };
                if (error == "" && snap.CpuTemp == null)
                    snap.Error = "No CPU temperature sensor found. The app must run as administrator.";
                lock (_lock) _snap = snap;

                SleepStoppable(error == "" ? 1000 : 5000);
            }

            try { pc?.Close(); } catch { }
        }

        static IEnumerable<IHardware> Flatten(Computer pc)
        {
            foreach (var h in pc.Hardware)
            {
                yield return h;
                foreach (var s in h.SubHardware) yield return s;
            }
        }

        static bool IsGpu(HardwareType t) =>
            t == HardwareType.GpuNvidia || t == HardwareType.GpuAmd || t == HardwareType.GpuIntel;

        static double? Pick(List<(string name, float v)> list, string[] prefs)
        {
            foreach (var p in prefs)
                foreach (var s in list)
                    if (s.name == p) return s.v;
            return list.Count > 0 ? (double?)list[0].v : null;
        }

        static Raw Poll(Computer pc)
        {
            var cpuT = new List<(string, float)>();
            var gpuT = new List<(string, float)>();
            var r = new Raw();

            foreach (var hw in Flatten(pc))
            {
                hw.Update();
                foreach (var s in hw.Sensors)
                {
                    if (!s.Value.HasValue) continue;
                    float v = s.Value.Value;

                    if (s.SensorType == SensorType.Temperature || s.SensorType == SensorType.Load)
                        r.All.Add(new SensorInfo { Hardware = hw.Name, Name = s.Name, Type = s.SensorType.ToString(), Value = v });

                    if (hw.HardwareType == HardwareType.Cpu)
                    {
                        if (s.SensorType == SensorType.Temperature) cpuT.Add((s.Name, v));
                        else if (s.SensorType == SensorType.Load && s.Name == "CPU Total") r.CpuLoad = v;
                    }
                    else if (IsGpu(hw.HardwareType))
                    {
                        if (s.SensorType == SensorType.Temperature) gpuT.Add((s.Name, v));
                    }
                    else if (hw.HardwareType == HardwareType.Memory)
                    {
                        if (s.SensorType == SensorType.Load && s.Name == "Memory") r.RamLoad = v;
                    }
                }
            }

            r.CpuTemp = Pick(cpuT, CpuPrefs);
            r.GpuTemp = Pick(gpuT, GpuPrefs);
            return r;
        }

        public void Dispose() { _stop = true; }
    }
}
