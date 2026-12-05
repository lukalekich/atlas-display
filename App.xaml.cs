using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using AtlasDisplay.Core;

namespace AtlasDisplay
{
    public partial class App : System.Windows.Application
    {
        Mutex _mutex;
        EventWaitHandle _showEvent;

        protected override void OnStartup(StartupEventArgs e)
        {
            // One copy only. Two copies writing to the same display make it flicker.
            bool created;
            _mutex = new Mutex(true, "AtlasDisplay.SingleInstance", out created);
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "AtlasDisplay.ShowWindow");
            if (!created)
            {
                _showEvent.Set();     // ask the running copy to show its window
                Shutdown();
                return;
            }

            base.OnStartup(e);

            DispatcherUnhandledException += (s, a) =>
            {
                Log.Write("UI error: " + a.Exception);
                a.Handled = true;
                MessageBox.Show("Something went wrong: " + a.Exception.Message + "\n\nDetails were saved to the log file (About page).",
                    "ATLAS Display", MessageBoxButton.OK, MessageBoxImage.Warning);
            };
            AppDomain.CurrentDomain.UnhandledException += (s, a) => Log.Write("Fatal: " + a.ExceptionObject);
            AppDomain.CurrentDomain.FirstChanceException += (s, a) =>
            {
                if (a.Exception is DllNotFoundException || a.Exception is EntryPointNotFoundException || a.Exception is BadImageFormatException)
                    Log.Write("Native load failure: " + a.Exception);
            };

            SourceManager.UiInvoke = a => Dispatcher.InvokeAsync(a);

            Services.Settings = SettingsStore.Load();
            Services.Settings.Language = "en";
            SettingsStore.Save(Services.Settings);
            // Driver setup is user initiated from Settings; startup must never wait on an installer.
            Services.Init();

            bool autostart = e.Args.Contains("--autostart");
            var window = new MainWindow();
            MainWindow = window;
            if (!(autostart && Services.Settings.LaunchMinimizedOnStartup))
                window.Show();

            var listener = new Thread(() =>
            {
                while (_showEvent.WaitOne())
                    Dispatcher.InvokeAsync(() => ((MainWindow)MainWindow)?.ShowFromTray());
            }) { IsBackground = true, Name = "ShowListener" };
            listener.Start();

            // Keep the startup task pointing at this copy of the program (it may have moved or been updated).
            Task.Run(() =>
            {
                try { if (StartupManager.IsEnabled()) StartupManager.Enable(); }
                catch (Exception ex) { Log.Write("Could not refresh startup task: " + ex.Message); }
            });
        }

        void EnsurePawnIO()
        {
            bool installed;
            try { installed = LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled; }
            catch (Exception ex) { Log.Write("Could not check PawnIO: " + ex.Message); return; }
            if (installed || Services.Settings.PawnIOSetupPrompted) return;

            Services.Settings.PawnIOSetupPrompted = true;
            SettingsStore.Save(Services.Settings);
            var answer = MessageBox.Show(
                "CPU temperature readings require the official signed PawnIO hardware driver. It is separate from ATLAS Display and will be installed only if you choose Yes. Install it now?",
                "CPU sensor support", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (answer == MessageBoxResult.Yes) InstallPawnIO();
        }

        public static bool InstallPawnIO()
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "PawnIO_setup-" + Guid.NewGuid().ToString("N") + ".exe");
            try
            {
                var resource = GetResourceStream(new Uri("pack://application:,,,/Assets/PawnIO_setup.exe"));
                if (resource == null) throw new FileNotFoundException("Bundled official PawnIO installer is missing.");
                using (resource.Stream)
                using (var output = File.Create(tempFile)) resource.Stream.CopyTo(output);

                var start = new ProcessStartInfo(tempFile, "-install -silent") { UseShellExecute = true };
                using (var process = Process.Start(start))
                {
                    process?.WaitForExit();
                    if (process == null) throw new InvalidOperationException("PawnIO setup could not be started.");
                    if (process.ExitCode != 0 && !LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled)
                        throw new InvalidOperationException("PawnIO setup returned exit code " + process.ExitCode + ".");
                }
                bool installed = LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled;
                if (!installed) throw new InvalidOperationException("PawnIO setup finished, but Windows does not report the driver as installed.");
                Log.Write("PawnIO installed successfully.");
                return true;
            }
            catch (Exception ex)
            {
                Log.Write("PawnIO setup failed: " + ex);
                MessageBox.Show("CPU sensor support could not be installed. " + ex.Message,
                    "CPU sensor support", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            finally { try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { } }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Services.Shutdown();
            try { _mutex?.ReleaseMutex(); } catch { }
            base.OnExit(e);
        }
    }
}
