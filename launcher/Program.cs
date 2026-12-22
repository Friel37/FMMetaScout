// FMMetaScout launcher — starts the local Node server hidden and lets it open the app window.
//
// Compiled to FMMetaScout.exe with the .NET Framework compiler that ships with Windows
// (tools\build-launcher.ps1). No runtime dependency beyond .NET Framework 4.8, which is
// present on every supported Windows 10/11 install.
//
// Behaviour:
//   FMMetaScout.exe            hidden server + chromeless Edge app window (default)
//   FMMetaScout.exe /browser   server in a console window + default browser (debugging)
//
// The server owns single-instance handling: a second launch makes the new server exit
// immediately after re-opening the app window (port 8765 already bound), which this
// launcher treats as success.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;

namespace FMMetaScoutLauncher
{
    internal static class Program
    {
        private const int DefaultPort = 8765;
        private const string AppName = "FMMetaScout";

        // Same override as the server: PORT env var wins, default 8765.
        private static int GetPort()
        {
            int port;
            string raw = Environment.GetEnvironmentVariable("PORT");
            if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, out port) && port > 0 && port < 65536)
                return port;
            return DefaultPort;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        private const uint MB_OK = 0x00000000;
        private const uint MB_ICONERROR = 0x00000010;

        [STAThread]
        private static int Main(string[] args)
        {
            bool browserMode = false;
            foreach (string arg in args)
            {
                string a = (arg ?? string.Empty).Trim().ToLowerInvariant();
                if (a == "/browser" || a == "--browser" || a == "-b") browserMode = true;
            }

            int port = GetPort();

            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            string node = Path.Combine(baseDir, @"dist\runtime\node.exe");
            string serverJs = Path.Combine(baseDir, @"app\server.js");

            if (!File.Exists(node) || !File.Exists(serverJs))
            {
                Fail("FMMetaScout is incomplete.\n\nMissing:\n  " + node + "\n  " + serverJs +
                     "\n\nRe-extract the release ZIP or reinstall FMMetaScout.");
                return 1;
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = node;
            psi.Arguments = "\"" + serverJs + "\"";
            psi.WorkingDirectory = baseDir;
            psi.UseShellExecute = false;
            if (browserMode)
            {
                // Visible console that belongs to the server: closing it stops the server,
                // like Start FMMetaScout.cmd. The default browser is opened below.
                psi.CreateNoWindow = false;
                psi.WindowStyle = ProcessWindowStyle.Normal;
            }
            else
            {
                // Hidden console, same as WScript.Shell.Run(..., 0, False): the server keeps
                // stdout/stderr attached to a window nobody sees, and opens the Edge app window.
                psi.CreateNoWindow = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.EnvironmentVariables["FMMS_APP"] = "1";
            }

            Process proc;
            try { proc = Process.Start(psi); }
            catch (Exception ex)
            {
                Fail("Could not start the local server:\n\n" + ex.Message);
                return 1;
            }
            if (proc == null)
            {
                Fail("Could not start the local server.");
                return 1;
            }

            // Wait until /api/status answers (the server opens the window itself in app mode),
            // or until the process exits (port already in use: it re-opened the window and quit).
            bool up = false;
            DateTime deadline = DateTime.UtcNow.AddSeconds(15);
            while (DateTime.UtcNow < deadline)
            {
                if (proc.HasExited)
                {
                    if (proc.ExitCode == 0) return 0;   // existing instance re-opened the window
                    Fail("The local server stopped unexpectedly (exit code " + proc.ExitCode +
                         ").\n\nRun Start FMMetaScout.cmd to see the error output.");
                    return 1;
                }
                if (Probe(port)) { up = true; break; }
                Thread.Sleep(200);
            }

            if (!up)
            {
                Fail("FMMetaScout did not start within 15 seconds.\n\n" +
                     "Run Start FMMetaScout.cmd to see the error output.");
                return 1;
            }

            if (browserMode)
            {
                try { Process.Start("http://127.0.0.1:" + port + "/"); } catch { /* browser open failed: user can open the URL */ }
            }
            return 0;
        }

        private static bool Probe(int port)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/api/status");
                req.Timeout = 1000;
                req.ReadWriteTimeout = 1000;
                req.Proxy = null;
                using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
                {
                    return (int)res.StatusCode == 200;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void Fail(string message)
        {
            MessageBoxW(IntPtr.Zero, message, AppName, MB_OK | MB_ICONERROR);
        }
    }
}
