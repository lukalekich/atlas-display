using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace AtlasDisplay.Core
{
    /// <summary>
    /// "Start with Windows" through a scheduled task. The app needs administrator rights, and a normal
    /// startup entry would trigger a permission prompt at every sign-in; a task set to run with highest
    /// privileges does not. The task has no time limit (the schtasks default would stop it after 72 hours).
    /// </summary>
    public static class StartupManager
    {
        public const string TaskName = "ATLAS Display";

        const string Template = @"<?xml version=""1.0"" encoding=""UTF-16""?>
<Task version=""1.4"" xmlns=""http://schemas.microsoft.com/windows/2004/02/mit/task"">
  <RegistrationInfo>
    <Description>Starts ATLAS Display when you sign in.</Description>
  </RegistrationInfo>
  <Triggers>
    <LogonTrigger>
      <Enabled>true</Enabled>
      <UserId>{USER}</UserId>
      <Delay>PT10S</Delay>
    </LogonTrigger>
  </Triggers>
  <Principals>
    <Principal id=""Author"">
      <UserId>{USER}</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>HighestAvailable</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <AllowHardTerminate>true</AllowHardTerminate>
    <StartWhenAvailable>true</StartWhenAvailable>
    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <Enabled>true</Enabled>
    <Hidden>false</Hidden>
    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
    <Priority>7</Priority>
  </Settings>
  <Actions Context=""Author"">
    <Exec>
      <Command>{EXE}</Command>
      <Arguments>--autostart</Arguments>
      <WorkingDirectory>{DIR}</WorkingDirectory>
    </Exec>
  </Actions>
</Task>";

        static (int code, string output) Run(string args)
        {
            var psi = new ProcessStartInfo("schtasks.exe", args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                if (!p.WaitForExit(15000))
                {
                    try { p.Kill(); } catch { }
                    return (-1, "schtasks timed out");
                }
                return (p.ExitCode, output.Trim());
            }
        }

        public static bool IsEnabled()
        {
            try { return Run("/Query /TN \"" + TaskName + "\"").code == 0; }
            catch { return false; }
        }

        public static void Enable()
        {
            string exe = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot find the program path.");
            string xml = Template
                .Replace("{USER}", SecurityElement.Escape(WindowsIdentity.GetCurrent().Name))
                .Replace("{EXE}", SecurityElement.Escape(exe))
                .Replace("{DIR}", SecurityElement.Escape(Path.GetDirectoryName(exe)));

            string file = Path.Combine(Path.GetTempPath(), "atlasdisplay-task-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(file, xml, Encoding.Unicode);   // schtasks expects UTF-16
                var r = Run("/Create /TN \"" + TaskName + "\" /XML \"" + file + "\" /F");
                if (r.code != 0) throw new InvalidOperationException(r.output);
            }
            finally
            {
                try { File.Delete(file); } catch { }
            }
        }

        public static void Disable()
        {
            if (!IsEnabled()) return;
            var r = Run("/Delete /TN \"" + TaskName + "\" /F");
            if (r.code != 0) throw new InvalidOperationException(r.output);
        }
    }
}
