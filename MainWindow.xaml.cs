using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using AtlasDisplay.Core;
using AtlasDisplay.Views;

namespace AtlasDisplay
{
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        static readonly Brush Green = new SolidColorBrush(Color.FromRgb(76, 194, 105));
        static readonly Brush Amber = new SolidColorBrush(Color.FromRgb(255, 176, 32));
        static readonly Brush Red = new SolidColorBrush(Color.FromRgb(255, 59, 48));

        readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        readonly UserControl[] _pages;
        System.Windows.Forms.NotifyIcon _tray;
        System.Windows.Forms.NotifyIcon _ambientTray;
        int _page;
        bool _exiting;
        bool _hintShown;
        System.Drawing.Icon _baseTrayIcon;
        System.Drawing.Icon _ambientTrayIcon;
        string _lastAmbientIconText;

        sealed class DarkMenuRenderer : System.Windows.Forms.ToolStripProfessionalRenderer
        {
            sealed class DarkColors : System.Windows.Forms.ProfessionalColorTable
            {
                public override System.Drawing.Color ToolStripDropDownBackground => System.Drawing.Color.FromArgb(30, 31, 35);
                public override System.Drawing.Color MenuBorder => System.Drawing.Color.FromArgb(64, 66, 72);
                public override System.Drawing.Color MenuItemSelected => System.Drawing.Color.FromArgb(58, 60, 67);
                public override System.Drawing.Color MenuItemBorder => System.Drawing.Color.FromArgb(75, 78, 86);
                public override System.Drawing.Color MenuItemPressedGradientBegin => System.Drawing.Color.FromArgb(58, 60, 67);
                public override System.Drawing.Color MenuItemPressedGradientMiddle => System.Drawing.Color.FromArgb(58, 60, 67);
                public override System.Drawing.Color MenuItemPressedGradientEnd => System.Drawing.Color.FromArgb(58, 60, 67);
                public override System.Drawing.Color ImageMarginGradientBegin => System.Drawing.Color.FromArgb(30, 31, 35);
                public override System.Drawing.Color ImageMarginGradientMiddle => System.Drawing.Color.FromArgb(30, 31, 35);
                public override System.Drawing.Color ImageMarginGradientEnd => System.Drawing.Color.FromArgb(30, 31, 35);
                public override System.Drawing.Color SeparatorDark => System.Drawing.Color.FromArgb(70, 72, 78);
                public override System.Drawing.Color SeparatorLight => System.Drawing.Color.FromArgb(70, 72, 78);
            }
            public DarkMenuRenderer() : base(new DarkColors()) { RoundedEdges = true; }
        }

        public MainWindow()
        {
            InitializeComponent();
            _pages = new UserControl[] { PageDisplay, PageAnimations, PageSettings, PageAbout };
            NavDisplay.IsChecked = true;
            ApplyLanguage();

            BuildTray();
            _timer.Tick += (s, e) => OnTick();
            _timer.Start();
        }

        public void ApplyLanguage()
        {
            Services.Settings.Language = "en";
        }

        // ---------- Navigation ----------
        void Nav_Click(object sender, RoutedEventArgs e)
        {
            _page = int.Parse((string)((RadioButton)sender).Tag);
            for (int i = 0; i < _pages.Length; i++)
                _pages[i].Visibility = i == _page ? Visibility.Visible : Visibility.Collapsed;
            (_pages[_page] as IPage)?.Refresh();
        }

        void OnTick()
        {
            var svc = Services.Display;
            UpdateTrayText();
            switch (svc.State)
            {
                case LinkState.Connected: SideDot.Fill = Green; SideStatus.Text = LanguageService.Translate("Display connected", Services.Settings.Language); break;
                case LinkState.Connecting: SideDot.Fill = Amber; SideStatus.Text = LanguageService.Translate("Connecting...", Services.Settings.Language); break;
                default: SideDot.Fill = Red; SideStatus.Text = LanguageService.Translate("Display not found", Services.Settings.Language); break;
            }

            if (IsVisible) (_pages[_page] as IPage)?.Refresh();
        }

        void UpdateTrayText()
        {
            if (_tray == null) return;
            string text = "ATLAS Display";
            var reply = Services.Display.LastReply;
            bool hasAmbient = Services.Settings.ShowAmbientInTray && reply != null && Services.Display.State == LinkState.Connected;
            if (hasAmbient)
            {
                var value = reply.Ambient.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
                if (value != _lastAmbientIconText)
                {
                    var nextIcon = MakeAmbientIcon(value);
                    var previous = _ambientTrayIcon;
                    _ambientTrayIcon = nextIcon;
                    _lastAmbientIconText = value;
                    if (_ambientTray != null) _ambientTray.Icon = nextIcon;
                    if (previous != null) previous.Dispose();
                }
            }
            else
            {
                _lastAmbientIconText = null;
                if (_ambientTrayIcon != null)
                {
                    _ambientTray.Visible = false;
                    _ambientTray.Icon = _baseTrayIcon;
                    _ambientTrayIcon.Dispose();
                    _ambientTrayIcon = null;
                }
            }
            if (_ambientTray != null)
            {
                _ambientTray.Visible = Services.Settings.ShowAmbientInTray;
                _ambientTray.Text = hasAmbient
                    ? "Ambient temperature: " + reply.Ambient.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + (reply.Fahrenheit ? " °F" : " °C")
                    : "Ambient temperature: waiting for display";
            }
            _tray.Text = text.Length <= 63 ? text : text.Substring(0, 63);
        }

        static System.Drawing.Icon MakeAmbientIcon(string value)
        {
            using (var bitmap = new System.Drawing.Bitmap(64, 64))
            using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
            using (var background = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(24, 24, 28)))
            using (var accent = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 75, 67)))
            using (var font = new System.Drawing.Font("Segoe UI", value.Length > 2 ? 34 : 42, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel))
            using (var format = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center, LineAlignment = System.Drawing.StringAlignment.Center })
            {
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                graphics.FillEllipse(background, 0, 0, 64, 64);
                graphics.DrawString(value, font, accent, new System.Drawing.RectangleF(0, 3, 64, 58), format);
                IntPtr handle = bitmap.GetHicon();
                try { return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(handle).Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool DestroyIcon(IntPtr handle);

        // ---------- Tray ----------
        void BuildTray()
        {
            System.Drawing.Icon icon;
            try
            {
                var res = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
                icon = new System.Drawing.Icon(res.Stream);
            }
            catch { icon = System.Drawing.SystemIcons.Application; }

            _baseTrayIcon = icon;
            _tray = new System.Windows.Forms.NotifyIcon { Icon = icon, Text = "ATLAS Display", Visible = true };
            _tray.DoubleClick += (s, e) => ShowFromTray();

            _ambientTray = new System.Windows.Forms.NotifyIcon
            {
                Icon = _baseTrayIcon,
                Text = "Ambient temperature: waiting for display",
                Visible = Services.Settings.ShowAmbientInTray,
            };
            _ambientTray.DoubleClick += (s, e) => ShowFromTray();

            var menu = new System.Windows.Forms.ContextMenuStrip();
            menu.RenderMode = System.Windows.Forms.ToolStripRenderMode.Professional;
            menu.Renderer = new DarkMenuRenderer();
            menu.BackColor = System.Drawing.Color.FromArgb(30, 31, 35);
            menu.ForeColor = System.Drawing.Color.FromArgb(242, 243, 245);
            menu.Font = new System.Drawing.Font("Segoe UI", 10f);
            menu.Padding = new System.Windows.Forms.Padding(6, 6, 6, 6);
            menu.Items.Add("Open ATLAS Display", null, (s, e) => ShowFromTray());
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Live temperatures", null, (s, e) => Services.Source.Live());
            menu.Items.Add("Off (000)", null, (s, e) => Services.Source.Off());
            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
            menu.Items.Add("Exit", null, (s, e) => ExitApp());
            foreach (System.Windows.Forms.ToolStripItem item in menu.Items)
            {
                item.ForeColor = menu.ForeColor;
                if (!(item is System.Windows.Forms.ToolStripSeparator)) item.Padding = new System.Windows.Forms.Padding(10, 5, 10, 5);
            }
            _tray.ContextMenuStrip = menu;
            _ambientTray.ContextMenuStrip = menu;
        }

        public void ShowFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        public void ExitApp()
        {
            _exiting = true;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_exiting && Services.Settings.CloseToTray)
            {
                e.Cancel = true;
                Hide();
                if (!_hintShown)
                {
                    _hintShown = true;
                    _tray.ShowBalloonTip(2500, "ATLAS Display", "Still running in the tray. Right-click the icon to exit.",
                        System.Windows.Forms.ToolTipIcon.Info);
                }
                return;
            }

            _exiting = true;
            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _ambientTray.Visible = false;
                _ambientTray.Dispose();
                _ambientTrayIcon?.Dispose();
                _baseTrayIcon?.Dispose();
            }
            base.OnClosed(e);
            System.Windows.Application.Current.Shutdown();
        }
    }
}
