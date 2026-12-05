using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using AtlasDisplay.Core;

namespace AtlasDisplay.Views
{
    public partial class SettingsPage : UserControl, IPage
    {
        static readonly SourceKind[] StartChoices =
        {
            SourceKind.Live, SourceKind.CpuLoad, SourceKind.Ram, SourceKind.Off
        };

        bool _loading = true;
        bool _startupChecked;

        public SettingsPage()
        {
            InitializeComponent();
            var s = Services.Settings;

            MinimizedToggle.IsChecked = s.LaunchMinimizedOnStartup;
            TrayToggle.IsChecked = s.CloseToTray;
            AmbientTrayToggle.IsChecked = s.ShowAmbientInTray;
            DefaultCombo.SelectedIndex = Math.Max(0, Array.IndexOf(StartChoices, s.DefaultSource));
            UnitCombo.SelectedIndex = s.Fahrenheit ? 1 : 0;
            AlarmToggle.IsChecked = s.AlarmEnabled;
            LimitSlider.Value = s.AlarmThresholdC;
            LimitText.Text = s.AlarmThresholdC + " °C";
            SyncPawnIONote();
            StartupToggle.IsEnabled = false;

            _loading = false;
        }

        // Asking Task Scheduler takes a moment, so it is done off the UI thread the first time the page is shown.
        public async void Refresh()
        {
            if (_startupChecked) return;
            _startupChecked = true;

            bool enabled = await Task.Run(() => StartupManager.IsEnabled());
            _loading = true;
            StartupToggle.IsChecked = enabled;
            StartupToggle.IsEnabled = true;
            _loading = false;
        }

        static void Save() => SettingsStore.Save(Services.Settings);

        void SyncPawnIONote()
        {
            try 
            { 
                bool installed = LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;
                PawnIONote.Text = installed ? "PawnIO driver is installed." : "PawnIO driver is not installed."; 
                PawnIONote.Foreground = installed ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.Red;
            }
            catch 
            { 
                PawnIONote.Text = "PawnIO driver status is unavailable."; 
                PawnIONote.Foreground = System.Windows.Media.Brushes.Gray;
            }
        }

        void PawnIO_Click(object sender, RoutedEventArgs e)
        {
            if (LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled)
            {
                MessageBox.Show("PawnIO is already installed. If readings still show 000, restart ATLAS Display.", "CPU sensor support", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (App.InstallPawnIO()) SyncPawnIONote();
        }

        async void Startup_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            bool want = StartupToggle.IsChecked == true;
            StartupToggle.IsEnabled = false;
            try
            {
                await Task.Run(() =>
                {
                    if (want) StartupManager.Enable();
                    else StartupManager.Disable();
                });
                StartupNote.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                Log.Write("Startup task change failed: " + ex.Message);
                _loading = true;
                StartupToggle.IsChecked = !want;
                _loading = false;
                StartupNote.Text = "Couldn't change the startup task: " + ex.Message;
                StartupNote.Visibility = Visibility.Visible;
            }
            finally
            {
                StartupToggle.IsEnabled = true;
            }
        }

        void Minimized_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            Services.Settings.LaunchMinimizedOnStartup = MinimizedToggle.IsChecked == true;
            Save();
        }

        void Tray_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            Services.Settings.CloseToTray = TrayToggle.IsChecked == true;
            Save();
        }

        void AmbientTray_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            Services.Settings.ShowAmbientInTray = AmbientTrayToggle.IsChecked == true;
            Save();
        }

        void Default_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || DefaultCombo.SelectedIndex < 0) return;
            Services.Settings.DefaultSource = StartChoices[DefaultCombo.SelectedIndex];
            Save();
        }

        void Unit_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || UnitCombo.SelectedIndex < 0) return;
            Services.Settings.Fahrenheit = UnitCombo.SelectedIndex == 1;
            Save();
        }

        void Alarm_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            Services.Settings.AlarmEnabled = AlarmToggle.IsChecked == true;
            Save();
        }

        void Limit_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_loading || LimitText == null) return;
            int v = (int)Math.Round(LimitSlider.Value);
            LimitText.Text = v + " °C";
            Services.Settings.AlarmThresholdC = v;
            Save();
        }
    }
}
