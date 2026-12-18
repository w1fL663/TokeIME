using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using System.Windows.Forms;

namespace TokeIME
{
    internal static class ElevationHelper
    {
        internal const string RestartElevatedArgument = "--restart-elevated";
        private const int ErrorCancelled = 1223;

        public static bool IsElevated()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool RestartElevated()
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = Application.ExecutablePath;
                startInfo.Arguments = RestartElevatedArgument;
                startInfo.UseShellExecute = true;
                startInfo.Verb = "runas";

                System.Diagnostics.Process process = System.Diagnostics.Process.Start(startInfo);
                if (process != null)
                {
                    process.Dispose();
                }
                return true;
            }
            catch (Win32Exception exception)
            {
                if (exception.NativeErrorCode != ErrorCancelled)
                {
                    ShowRestartError(exception.Message);
                }
                return false;
            }
            catch (Exception exception)
            {
                ShowRestartError(exception.Message);
                return false;
            }
        }

        private static void ShowRestartError(string message)
        {
            MessageBox.Show(
                "Unable to restart TokeIME as administrator:\r\n" + message,
                "TokeIME",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
