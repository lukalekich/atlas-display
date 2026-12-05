using System;
using System.Linq;
using HidSharp;

namespace AtlasDisplay.Core
{
    /// <summary>What the display reports back after every packet.</summary>
    public sealed class DeviceReply
    {
        public byte[] Raw;          // 12 bytes, starting at the 38 B5 header
        public int Mode;            // 1 = CPU, 2 = GPU, 3 = ambient, 0 = off
        public int FwMajor, FwMinor;
        public bool Fahrenheit;
        public double Ambient;      // the display's own ambient sensor

        public string Hex => BitConverter.ToString(Raw).Replace('-', ' ');
    }

    /// <summary>HID link to the case display (USB 1B80:B538). Protocol: github.com/rozbh/gamdias-atlas</summary>
    public sealed class DisplayDevice : IDisposable
    {
        public const int Vid = 0x1B80, Pid = 0xB538;
        public const byte KeepMode = 0xFF;

        readonly HidStream _stream;
        readonly int _outLen, _inLen;

        DisplayDevice(HidStream stream, int outLen, int inLen)
        {
            _stream = stream; _outLen = outLen; _inLen = inLen;
        }

        public static DisplayDevice Open()
        {
            var dev = DeviceList.Local.GetHidDevices(Vid, Pid).FirstOrDefault();
            if (dev == null)
                throw new InvalidOperationException("Display not found (USB 1B80:B538). Check the case USB cable.");
            if (!dev.TryOpen(out HidStream s))
                throw new InvalidOperationException("Could not open the display. Close ZEUS CAST and SignalRGB.");
            s.ReadTimeout = 120;
            s.WriteTimeout = 500;
            return new DisplayDevice(s, dev.GetMaxOutputReportLength(), dev.GetMaxInputReportLength());
        }

        /// <summary>The 64-byte payload. Checksum is the low byte of the sum of bytes 0-15.</summary>
        public static byte[] BuildPayload(DisplayFrame f, bool flash, bool fahrenheit, byte mode)
        {
            var p = new byte[64];
            p[0] = 0x38; p[1] = 0xB5; p[2] = 0x01;                                        // header, "set"
            p[3] = 0x01; p[4] = f.Cpu.A; p[5] = f.Cpu.B; p[6] = f.Cpu.C; p[7] = (byte)(f.Cpu.Dot ? 1 : 0);
            p[8] = 0x02; p[9] = f.Gpu.A; p[10] = f.Gpu.B; p[11] = f.Gpu.C; p[12] = (byte)(f.Gpu.Dot ? 1 : 0);
            p[13] = (byte)(flash ? 1 : 0);
            p[14] = (byte)(fahrenheit ? 0 : 1);                                           // 1 = Celsius
            p[15] = mode;                                                                 // FF = keep current mode
            byte sum = 0;
            for (int i = 0; i < 16; i++) sum += p[i];
            p[16] = sum;
            return p;
        }

        public static DeviceReply ParseReply(byte[] r, int o)
        {
            if (r == null || o < 0 || r.Length < o + 12) return null;
            byte sum = 0;
            for (int i = 0; i < 11; i++) sum += r[o + i];
            if (sum != r[o + 11]) return null;

            var raw = new byte[12];
            Array.Copy(r, o, raw, 0, 12);
            return new DeviceReply
            {
                Raw = raw,
                FwMajor = r[o + 3],
                FwMinor = r[o + 4],
                Mode = r[o + 5],
                Fahrenheit = r[o + 6] == 0,
                Ambient = (r[o + 7] * 100 + r[o + 8] * 10 + r[o + 9]) / (r[o + 10] == 1 ? 10.0 : 1.0),
            };
        }

        /// <summary>Sends one frame. Returns the display's reply, or null if none arrived in time.</summary>
        public DeviceReply Send(DisplayFrame f, bool flash, bool fahrenheit, byte mode)
        {
            var buf = new byte[Math.Max(_outLen, 65)];                // buf[0] = report ID (0)
            Array.Copy(BuildPayload(f, flash, fahrenheit, mode), 0, buf, 1, 64);
            _stream.Write(buf);

            try
            {
                var r = new byte[Math.Max(_inLen, 65)];
                _stream.Read(r);
                int o = (r[0] == 0x38 && r[1] == 0xB5) ? 0 : (r[1] == 0x38 && r[2] == 0xB5 ? 1 : -1);
                return ParseReply(r, o);
            }
            catch (TimeoutException) { return null; }
        }

        public void Dispose() { try { _stream.Dispose(); } catch { } }
    }
}
