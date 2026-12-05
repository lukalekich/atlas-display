using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace AtlasDisplay.Core
{
    public enum LinkState { Connecting, Connected, Disconnected }

    /// <summary>
    /// The only thing that writes to the display. It sends one frame every 150 ms on a fixed schedule,
    /// so a slow source can never make the display fall back to its own values.
    /// </summary>
    public sealed class DisplayService : IDisposable
    {
        const int TickMs = 250;
        const int HeartbeatMs = 1000;

        readonly object _lock = new object();
        readonly Thread _thread;

        Func<DisplayService, IEnumerable<DisplayFrame>> _factory = s => Sources.Static(Digits.Zero);
        int _version;
        bool _manualFlash;
        byte _pendingMode;
        int _pendingCount;
        volatile bool _stop;
        Digits _current = Digits.Zero;
        DeviceReply _lastReply;

        public volatile LinkState State = LinkState.Connecting;
        public volatile string Error = "";
        public volatile string Note = "";
        public volatile int Mode = -1;

        public long PacketsSent, RepliesOk, RepliesMissed;

        public event Action SourceEnded;

        public DisplayService()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "DisplayLoop" };
            _thread.Start();
        }

        public bool ManualFlash
        {
            get { lock (_lock) return _manualFlash; }
            set { lock (_lock) _manualFlash = value; }
        }

        public Digits Current { get { lock (_lock) return _current; } }

        public DeviceReply LastReply { get { lock (_lock) return _lastReply; } }

        public void SetSource(Func<DisplayService, IEnumerable<DisplayFrame>> factory)
        {
            lock (_lock) { _factory = factory; _version++; }
            Note = "";
        }

        /// <summary>Switches what the case display itself shows: 1 = CPU, 2 = GPU, 3 = ambient, 0 = off.</summary>
        public void SetMode(byte mode)
        {
            lock (_lock) { _pendingMode = mode; _pendingCount = 3; }
        }

        void SleepStoppable(int ms)
        {
            for (int t = 0; t < ms && !_stop; t += 100) Thread.Sleep(Math.Min(100, ms - t));
        }

        void Run()
        {
            DisplayDevice dev = null;
            IEnumerator<DisplayFrame> gen = null;
            int seen = -1;
            var clock = Stopwatch.StartNew();
            long next = 0;
            byte[] lastPayload = null;
            long lastSentAt = long.MinValue;

            while (!_stop)
            {
                if (dev == null)
                {
                    try
                    {
                        dev = DisplayDevice.Open();
                        State = LinkState.Connecting;
                        Error = "";
                        next = clock.ElapsedMilliseconds;
                    }
                    catch (Exception e)
                    {
                        State = LinkState.Disconnected;
                        Error = e.Message;
                        SleepStoppable(2000);
                        continue;
                    }
                }

                Func<DisplayService, IEnumerable<DisplayFrame>> factory;
                int ver;
                bool manualFlash;
                byte modeByte = DisplayDevice.KeepMode;
                lock (_lock)
                {
                    factory = _factory; ver = _version; manualFlash = _manualFlash;
                    if (_pendingCount > 0) { modeByte = _pendingMode; _pendingCount--; }
                }

                if (ver != seen)
                {
                    gen?.Dispose();
                    gen = factory(this).GetEnumerator();
                    seen = ver;
                }

                DisplayFrame fr;
                try
                {
                    if (!gen.MoveNext())
                    {
                        SetSource(s => Sources.Static(Digits.Zero));
                        SourceEnded?.Invoke();
                        continue;
                    }
                    fr = gen.Current;
                }
                catch (Exception e)
                {
                    Log.Write("Source failed: " + e);
                    SetSource(s => Sources.Static(Digits.Zero));
                    Note = e.Message;
                    SourceEnded?.Invoke();
                    continue;
                }

                try
                {
                    bool fahrenheit = Services.Settings.Fahrenheit;
                    bool flash = manualFlash || fr.Flash;
                    byte[] payload = DisplayDevice.BuildPayload(fr, flash, fahrenheit, modeByte);
                    bool changed = lastPayload == null || !System.Linq.Enumerable.SequenceEqual(payload, lastPayload);
                    if (changed || clock.ElapsedMilliseconds - lastSentAt >= HeartbeatMs)
                    {
                        var reply = dev.Send(fr, flash, fahrenheit, modeByte);
                        PacketsSent++;
                        lastPayload = payload;
                        lastSentAt = clock.ElapsedMilliseconds;
                        if (reply != null)
                        {
                            RepliesOk++;
                            Mode = reply.Mode;
                            lock (_lock) _lastReply = reply;
                        }
                        else RepliesMissed++;
                    }

                    State = LinkState.Connected;
                    var shown = Mode == 2 ? fr.Gpu : fr.Cpu;
                    lock (_lock) _current = shown;
                }
                catch (Exception e)
                {
                    State = LinkState.Disconnected;
                    Error = e.Message;
                    Log.Write("Display link lost: " + e.Message);
                    try { dev.Dispose(); } catch { }
                    dev = null;
                    continue;
                }

                next += TickMs;
                long wait = next - clock.ElapsedMilliseconds;
                if (wait > 0) Thread.Sleep((int)wait);
                else if (wait < -1000) next = clock.ElapsedMilliseconds;   // recover after a long stall
            }

            gen?.Dispose();
            if (dev != null)
            {
                try { dev.Send(new DisplayFrame(Digits.Parse("111")), false, Services.Settings.Fahrenheit, DisplayDevice.KeepMode); } catch { }
                dev.Dispose();
            }
        }

        public void Dispose()
        {
            _stop = true;
            _thread.Join(3000);
        }
    }
}
