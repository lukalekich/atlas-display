using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using AtlasDisplay.Core;

namespace AtlasDisplay.Views
{
    public partial class DisplayPage : UserControl, IPage
    {
        static readonly Brush Green = new SolidColorBrush(Color.FromRgb(76, 194, 105));
        static readonly Brush Amber = new SolidColorBrush(Color.FromRgb(255, 176, 32));
        static readonly Brush Red = new SolidColorBrush(Color.FromRgb(255, 59, 48));

        int _tick;

        public DisplayPage()
        {
            InitializeComponent();
            NumberBox.Text = Services.Settings.CustomNumber;
            Services.Source.Changed += SyncSource;
            SyncSource();
        }

        static string ModeName(int mode)
        {
            switch (mode)
            {
                case 0: return "off";
                case 1: return "CPU";
                case 2: return "GPU";
                case 3: return "ambient";
                default: return "unknown";
            }
        }

        // ---------- Refresh (called by the main window timer) ----------
        public void Refresh()
        {
            var svc = Services.Display;
            Segments.Show(svc.Current);

            switch (svc.State)
            {
                case LinkState.Connected: LinkDot.Fill = Green; LinkText.Text = LanguageService.Translate("Connected", Services.Settings.Language); break;
                case LinkState.Connecting: LinkDot.Fill = Amber; LinkText.Text = LanguageService.Translate("Connecting...", Services.Settings.Language); break;
                default: LinkDot.Fill = Red; LinkText.Text = LanguageService.Translate("Display not found", Services.Settings.Language); break;
            }

            ModeText.Text = LanguageService.Translate("Display mode: ", Services.Settings.Language) + LanguageService.Translate(ModeName(svc.Mode), Services.Settings.Language);
            SourceText.Text = LanguageService.Translate("Source: ", Services.Settings.Language) + Services.Source.Describe();

            var reply = svc.LastReply;
            if (reply != null && svc.State == LinkState.Connected)
            {
                AmbientChip.Visibility = Visibility.Visible;
                AmbientText.Text = "Ambient " + reply.Ambient.ToString("0.0", CultureInfo.InvariantCulture)
                                   + (reply.Fahrenheit ? " °F" : " °C");
            }
            else AmbientChip.Visibility = Visibility.Collapsed;

            int m = svc.Mode;
            ModeCpu.IsChecked = m == 1;
            ModeGpu.IsChecked = m == 2;
            ModeAmbient.IsChecked = m == 3;
            ModeOff.IsChecked = m == 0;

            if (_tick++ % 30 == 0) UpdateConflicts();
        }

        void UpdateConflicts()
        {
            var others = ConflictDetector.Find(false);
            if (others.Count == 0)
            {
                ConflictBanner.Visibility = Visibility.Collapsed;
                return;
            }
            ConflictText.Text = string.Join(", ", others) + " is running and may also be sending data to the display. "
                                + "Two programs writing at once make the display flicker. Close it, then try again.";
            ConflictBanner.Visibility = Visibility.Visible;
        }

        // ---------- Source ----------
        void SyncSource()
        {
            TileLive.IsChecked = false;
            TileCpu.IsChecked = false;
            TileRam.IsChecked = false;
            TileOff.IsChecked = false;
            switch (Services.Source.Kind)
            {
                case SourceKind.Live: TileLive.IsChecked = true; break;
                case SourceKind.CpuLoad: TileCpu.IsChecked = true; break;
                case SourceKind.Ram: TileRam.IsChecked = true; break;
                case SourceKind.Off: TileOff.IsChecked = true; break;
            }
        }

        void Tile_Click(object sender, RoutedEventArgs e)
        {
            var kind = (SourceKind)Enum.Parse(typeof(SourceKind), (string)((RadioButton)sender).Tag);
            Services.Source.Start(kind);
        }

        void Apply_Click(object sender, RoutedEventArgs e) => ApplyNumber();

        void NumberBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) ApplyNumber();
        }

        void ApplyNumber()
        {
            try
            {
                string text = NumberBox.Text.Trim().Replace(',', '.');
                var d = Digits.Parse(text);
                ErrorText.Visibility = Visibility.Collapsed;
                Services.Source.Number(d, text);
                Segments.Show(d);
                Services.Settings.CustomNumber = text;
                SettingsStore.Save(Services.Settings);
            }
            catch (FormatException ex)
            {
                ErrorText.Text = ex.Message;
                ErrorText.Visibility = Visibility.Visible;
            }
        }

        // ---------- Case display mode and blink ----------
        void Mode_Click(object sender, RoutedEventArgs e)
        {
            byte mode = byte.Parse((string)((RadioButton)sender).Tag);
            Services.Display.SetMode(mode);
        }

        void Blink_Changed(object sender, RoutedEventArgs e)
        {
            Services.Display.ManualFlash = BlinkToggle.IsChecked == true;
        }
    }
}
