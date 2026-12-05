
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using AtlasDisplay.Core;

namespace AtlasDisplay.Views
{
    public partial class AboutPage : UserControl, IPage
    {
        int _tick;

        public AboutPage()
        {
            InitializeComponent();

            var v = Assembly.GetExecutingAssembly().GetName().Version;
            VersionText.Text = "Version " + (v == null ? "1.0.0" : v.Major + "." + v.Minor + "." + v.Build);
        }

        public void Refresh()
        {
            if (_tick++ % 5 != 0) return;
            DiagText.Text = BuildReport();
        }

        static string Num(double? v, string unit) =>
            v.HasValue ? v.Value.ToString("0.0", CultureInfo.InvariantCulture) + unit : "none";

        static string BuildReport()
        {
            var svc = Services.Display;
            var snap = Services.Sensors.Snapshot;
            var reply = svc.LastReply;
            var sb = new StringBuilder();

            sb.AppendLine("Link:        " + svc.State + (svc.State == LinkState.Disconnected ? " (" + svc.Error + ")" : ""));
            sb.AppendLine("Device:      USB 1B80:B538" + (reply != null ? ", firmware " + reply.FwMajor + "." + reply.FwMinor : ""));
            sb.AppendLine("Last reply:  " + (reply != null ? reply.Hex : "none yet"));
            sb.AppendLine("Packets:     " + svc.PacketsSent + " sent, " + svc.RepliesOk + " answered, " + svc.RepliesMissed + " missed");
            sb.AppendLine("Source:      " + Services.Source.Describe() + (string.IsNullOrEmpty(svc.Note) ? "" : "  [" + svc.Note + "]"));
            sb.AppendLine();

            sb.AppendLine("CPU temp:    " + Num(snap.CpuTemp, " °C"));
            sb.AppendLine("GPU temp:    " + Num(snap.GpuTemp, " °C"));
            sb.AppendLine("CPU load:    " + Num(snap.CpuLoad, " %"));
            sb.AppendLine("RAM:         " + Num(snap.RamLoad, " %"));

            if (!string.IsNullOrEmpty(snap.Error))
                sb.AppendLine("Sensors:     " + snap.Error);

            var others = ConflictDetector.Find(true);

            sb.AppendLine();
            sb.AppendLine("Other programs that may control the display: " +
                          (others.Count == 0 ? "none found" : string.Join(", ", others)));

            if (snap.All.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Sensors found:");

                foreach (var s in snap.All.OrderBy(x => x.Hardware).ThenBy(x => x.Type).ThenBy(x => x.Name))
                    sb.AppendLine("  " + s.Hardware + " / " + s.Name + " (" + s.Type + "): " +
                                  s.Value.ToString("0.0", CultureInfo.InvariantCulture));
            }

            return sb.ToString().TrimEnd();
        }

        void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(BuildReport());
            }
            catch (Exception ex)
            {
                Log.Write("Clipboard failed: " + ex.Message);
            }
        }

        void OpenLog_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Log.Folder);
                Process.Start(new ProcessStartInfo(Log.Folder) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Log.Write("Could not open log folder: " + ex.Message);
            }
        }

        void GitHub_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://github.com/lukalekich")
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Write("Could not open GitHub profile: " + ex.Message);
            }
        }

        void Link_Navigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Write("Could not open link: " + ex.Message);
            }

            e.Handled = true;
        }
    }
}
