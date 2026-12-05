using System;
using System.Linq;

namespace AtlasDisplay.Core
{
    /// <summary>Three digit slots (0-9, or 0x20 for blank) and an optional decimal point.</summary>
    public readonly struct Digits
    {
        public readonly byte A, B, C;
        public readonly bool Dot;

        public Digits(byte a, byte b, byte c, bool dot) { A = a; B = b; C = c; Dot = dot; }

        public static Digits Zero => new Digits(0, 0, 0, false);

        public static Digits Parse(string text)
        {
            text = (text ?? "").Trim().Replace(',', '.');
            bool dot = text.Contains('.');
            string raw = text.Replace(".", "");
            if (raw.Length == 0 || raw.Length > 3 || !raw.All(c => c >= '0' && c <= '9'))
                throw new FormatException("Enter one to three digits, with an optional decimal point. Example: 123 or 12.3");
            raw = raw.PadLeft(3, '0');
            return new Digits((byte)(raw[0] - '0'), (byte)(raw[1] - '0'), (byte)(raw[2] - '0'), dot);
        }

        public static Digits FromValue(int v, bool dot)
        {
            v = Math.Clamp(v, 0, 999);
            return new Digits((byte)(v / 100), (byte)(v / 10 % 10), (byte)(v % 10), dot);
        }

        /// <summary>
        /// Celsius: 48.7 shows as 48.7.
        /// Fahrenheit: tenths below 100, whole degrees from 100 up (as the display firmware expects).
        /// </summary>
        public static Digits FromTemperature(double celsius, bool fahrenheit)
        {
            if (!fahrenheit) return FromValue((int)Math.Round(celsius * 10), true);
            double f = celsius * 9.0 / 5.0 + 32.0;
            return f < 99.95 ? FromValue((int)Math.Round(f * 10), true) : FromValue((int)Math.Round(f), false);
        }

        public static Digits FromWholePercent(double p) => FromValue((int)Math.Round(p), false);

        public static Digits FromTenthPercent(double p) =>
            p >= 99.95 ? FromValue(100, false) : FromValue((int)Math.Round(p * 10), true);

        public override string ToString() => Slot(A) + Slot(B) + Slot(C) + (Dot ? "." : "");
        static string Slot(byte v) => v == 0x20 ? "_" : v.ToString();
    }

    public readonly struct DisplayFrame
    {
        public readonly Digits Cpu, Gpu;
        public readonly bool Flash;

        public DisplayFrame(Digits cpu, Digits gpu, bool flash) { Cpu = cpu; Gpu = gpu; Flash = flash; }
        public DisplayFrame(Digits both, bool flash = false) : this(both, both, flash) { }

        public static DisplayFrame Zero => new DisplayFrame(Digits.Zero);
    }
}
