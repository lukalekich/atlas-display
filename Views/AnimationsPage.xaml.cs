using System;
using System.Windows;
using System.Windows.Controls;
using AtlasDisplay.Core;

namespace AtlasDisplay.Views
{
    public partial class AnimationsPage : UserControl, IPage
    {
        bool _loading = true;

        public AnimationsPage()
        {
            InitializeComponent();
            AnimList.ItemsSource = Animations.Library;
            LoopToggle.IsChecked = Services.Settings.LoopAnimations;
            CustomBox.Text = Services.Settings.CustomFrames;
            _loading = false;

            Services.Source.Changed += Sync;
            Sync();
        }

        public void Refresh() { }

        void Sync()
        {
            bool playing = Services.Source.Kind == SourceKind.Animation;
            NowPlaying.Text = playing ? "Playing: " + Services.Source.Detail : "Nothing playing";
            StopButton.IsEnabled = playing;
        }

        void Loop_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            Services.Settings.LoopAnimations = LoopToggle.IsChecked == true;
            SettingsStore.Save(Services.Settings);
        }

        void Play_Click(object sender, RoutedEventArgs e)
        {
            var info = (AnimationInfo)((Button)sender).DataContext;
            Services.Source.Play(info.Title, info.Frames, info.Name == "sixes_nines" || LoopToggle.IsChecked == true);
        }

        void PlayCustom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string frames = CustomBox.Text.Trim();
                Services.Source.Play("Custom", frames, LoopToggle.IsChecked == true);
                CustomError.Visibility = Visibility.Collapsed;
                Services.Settings.CustomFrames = frames;
                SettingsStore.Save(Services.Settings);
            }
            catch (FormatException ex)
            {
                CustomError.Text = ex.Message;
                CustomError.Visibility = Visibility.Visible;
            }
        }

        void Stop_Click(object sender, RoutedEventArgs e) => Services.Source.Off();
    }
}
