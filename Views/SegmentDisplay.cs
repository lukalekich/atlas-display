using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using AtlasDisplay.Core;

namespace AtlasDisplay.Views
{
    /// <summary>A three-digit seven-segment display drawn in the red of the real one.</summary>
    public sealed class SegmentDisplay : Canvas
    {
        const double W = 56, H = 100, T = 10, G = 2, Pitch = 72, Pad = 10;
        const string Order = "abcdefg";

        static readonly string[] Map =
        {
            "abcdef", "bc", "abdeg", "abcdg", "bcfg", "acdfg", "acdefg", "abc", "abcdefg", "abcdfg"
        };

        static T Freeze<T>(T f) where T : Freezable { f.Freeze(); return f; }

        static readonly Brush On = Freeze(new SolidColorBrush(Color.FromRgb(255, 59, 48)));
        static readonly Brush Off = Freeze(new SolidColorBrush(Color.FromArgb(0x24, 255, 59, 48)));
        static readonly Effect Glow = Freeze(new DropShadowEffect
        {
            Color = Color.FromRgb(255, 59, 48),
            BlurRadius = 18,
            ShadowDepth = 0,
            Opacity = 0.9,
        });

        readonly Polygon[,] _seg = new Polygon[3, 7];
        readonly Ellipse _dot;
        string _last;

        public SegmentDisplay()
        {
            Width = Pad * 2 + Pitch * 2 + W;
            Height = H + Pad * 2;
            RenderTransform = new SkewTransform(-5, 0);
            RenderTransformOrigin = new Point(0.5, 1);

            for (int i = 0; i < 3; i++)
            {
                double ox = Pad + i * Pitch;
                for (int s = 0; s < 7; s++)
                {
                    var p = new Polygon { Points = Shape(Order[s], ox, Pad), Fill = Off };
                    _seg[i, s] = p;
                    Children.Add(p);
                }
            }

            _dot = new Ellipse { Width = 11, Height = 11, Fill = Off };
            SetLeft(_dot, Pad + 2 * Pitch - 15);
            SetTop(_dot, Pad + H - 10);
            Children.Add(_dot);
        }

        static PointCollection Shape(char seg, double ox, double oy)
        {
            double h = T / 2;
            switch (seg)
            {
                case 'a': return Horizontal(ox, oy + h);
                case 'g': return Horizontal(ox, oy + H / 2);
                case 'd': return Horizontal(ox, oy + H - h);
                case 'f': return Vertical(ox + h, oy + h + G, oy + H / 2 - G);
                case 'b': return Vertical(ox + W - h, oy + h + G, oy + H / 2 - G);
                case 'e': return Vertical(ox + h, oy + H / 2 + G, oy + H - h - G);
                default: return Vertical(ox + W - h, oy + H / 2 + G, oy + H - h - G);   // 'c'
            }
        }

        static PointCollection Horizontal(double ox, double yc)
        {
            double h = T / 2, x0 = ox + h + G, x1 = ox + W - h - G;
            return new PointCollection
            {
                new Point(x0, yc), new Point(x0 + h, yc - h), new Point(x1 - h, yc - h),
                new Point(x1, yc), new Point(x1 - h, yc + h), new Point(x0 + h, yc + h),
            };
        }

        static PointCollection Vertical(double xc, double y0, double y1)
        {
            double h = T / 2;
            return new PointCollection
            {
                new Point(xc, y0), new Point(xc + h, y0 + h), new Point(xc + h, y1 - h),
                new Point(xc, y1), new Point(xc - h, y1 - h), new Point(xc - h, y0 + h),
            };
        }

        public void Show(Digits d)
        {
            string key = d.ToString();
            if (key == _last) return;
            _last = key;

            var values = new[] { (int)d.A, d.B, d.C };
            for (int i = 0; i < 3; i++)
            {
                if (values[i] == 0x20)
                {
                    for (int s = 0; s < 7; s++) { _seg[i, s].Fill = Off; _seg[i, s].Effect = null; }
                    continue;
                }
                string lit = Map[values[i]];
                for (int s = 0; s < 7; s++)
                {
                    bool on = lit.IndexOf(Order[s]) >= 0;
                    _seg[i, s].Fill = on ? On : Off;
                    _seg[i, s].Effect = on ? Glow : null;
                }
            }
            _dot.Fill = d.Dot ? On : Off;
            _dot.Effect = d.Dot ? Glow : null;
        }
    }
}
