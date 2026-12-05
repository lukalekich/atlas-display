using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace AtlasDisplay.Core
{
    public sealed class Token
    {
        public char[] Chars;
        public bool Dot, Flash;
        public int Count = 1;
    }

    public sealed class AnimationInfo
    {
        public string Name { get; }
        public string Title { get; }
        public string Description { get; }
        public string Frames { get; }

        public AnimationInfo(string name, string title, string description, string frames)
        {
            Name = name; Title = title; Description = description; Frames = frames;
        }
    }

    public static class Animations
    {
        // Frame language: 123  12.3  ???  888!  *N holds a frame for N ticks (150 ms each).
        // ? is a random digit, and a trailing ! makes the display blink.
        public static readonly List<AnimationInfo> Library = new List<AnimationInfo>
        {
            new AnimationInfo("fill", "Fill up",
                "Segments fill and drain like a progress bar.",
                "000*2 800*2 880*2 888*4 088*2 008*2 000*2"),
            new AnimationInfo("ball", "Bouncing ball",
                "A lit digit bounces from side to side.",
                "800*2 080*2 008*2 080*2 800*2 080*2 008*2 080*2"),
            new AnimationInfo("wave", "Wave",
                "A brightness wave rolls across the digits.",
                "018*2 801*2 180*2 018*2 801*2 180*2 018*2 801*2 180*2"),
            new AnimationInfo("slot", "Slot machine",
                "Random digits spin, then land on 777 and blink.",
                string.Join(" ", Enumerable.Repeat("???", 18)) + " 777!*15"),
            new AnimationInfo("sos", "SOS",
                "Blinks 505, which reads as SOS.",
                "505!*20"),
            new AnimationInfo("words", "Calculator words",
                "Spells BOO, BOB, BIG, ZOO and TOY with digits.",
                "800*8 808*8 816*8 200*8 704*8"),
            new AnimationInfo("eyes", "Eyes",
                "Two eyes that look left and right.",
                "606*6 909*6 606*6 909*6 606*6 909*6"),
            new AnimationInfo("sixes_nines", "Sixes and nines",
                "Alternates between 666 and 999.",
                "666*8 999*8"),
            new AnimationInfo("pi", "Pi",
                "Scrolls through the digits of pi.",
                PiFrames()),
        };

        static string PiFrames()
        {
            const string pi = "31415926535897932384626433832795028841971693993751";
            var sb = new StringBuilder();
            for (int i = 0; i < pi.Length - 2; i++)
                sb.Append(pi.Substring(i, 3)).Append("*3 ");
            return sb.ToString().Trim();
        }

        public static List<Token> ParseAll(string frames)
        {
            var list = new List<Token>();
            var parts = (frames ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) throw new FormatException("Add at least one frame, for example: 123 12.3 888!*10");

            foreach (var raw in parts)
            {
                string t = raw;
                int count = 1;
                int star = t.IndexOf('*');
                if (star >= 0)
                {
                    if (!int.TryParse(t.Substring(star + 1), out count) || count < 1 || count > 1000)
                        throw new FormatException("The hold time in '" + raw + "' must be a number from 1 to 1000.");
                    t = t.Substring(0, star);
                }
                bool flash = t.EndsWith("!");
                if (flash) t = t.Substring(0, t.Length - 1);
                bool dot = t.Contains('.');
                t = t.Replace(".", "");
                if (t.Length != 3 || t.Any(c => c != '?' && (c < '0' || c > '9')))
                    throw new FormatException("'" + raw + "' is not a valid frame. Use three digits or ?, like 123 or 8?8.");

                list.Add(new Token { Chars = t.ToCharArray(), Dot = dot, Flash = flash, Count = count });
            }
            return list;
        }
    }
}
