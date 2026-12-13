using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MyCursor
{
    static class Program
    {
        const string Usage =
            "MyCursor\r\n\r\n" +
            "  MyCursor.exe                  start (tray icon, runs in the background)\r\n" +
            "  --settings <file>                 use another settings file\r\n" +
            "  --everywhere                      show the cursor in every window (test)\r\n" +
            "  --open-settings                   open the settings window at start\r\n" +
            "  --tab <n>                         with --open-settings: 0 = Cursor, 1 = Games\r\n" +
            "  --seconds <n>                     quit after n seconds (test)\r\n" +
            "  --shots <folder>                  write the README screenshots and quit\r\n" +
            "  --export-png <file> <size>        write the current cursor as a PNG and quit\r\n";

        [STAThread]
        static int Main(string[] args)
        {
            string settingsFile = Settings.DefaultPath, shotsDir = null, exportPng = null;
            int exportSize = 0, seconds = 0, tab = 0;
            bool everywhere = false, openSettings = false;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].ToLowerInvariant();
                int n;
                if (a == "--settings" && i + 1 < args.Length) settingsFile = args[++i];
                else if (a == "--shots" && i + 1 < args.Length) shotsDir = args[++i];
                else if (a == "--export-png" && i + 2 < args.Length && int.TryParse(args[i + 2], out n))
                { exportPng = args[++i]; exportSize = n; i++; }
                else if (a == "--seconds" && i + 1 < args.Length && int.TryParse(args[i + 1], out n)) { seconds = n; i++; }
                else if (a == "--tab" && i + 1 < args.Length && int.TryParse(args[i + 1], out n)) { tab = n; i++; }
                else if (a == "--everywhere") everywhere = true;
                else if (a == "--open-settings") openSettings = true;
                else
                {
                    MessageBox.Show(Usage, "MyCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return a == "--help" || a == "-h" || a == "/?" ? 0 : 2;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool firstRun = !File.Exists(settingsFile);
            Settings settings = Settings.Load(settingsFile);

            if (exportPng != null)
            {
                settings.Size = Math.Max(Settings.MinSize, Math.Min(Settings.MaxSize, exportSize));
                using (Bitmap bmp = CursorRenderer.Render(settings)) bmp.Save(exportPng, System.Drawing.Imaging.ImageFormat.Png);
                return 0;
            }
            if (shotsDir != null) return Demo.WriteShots(shotsDir);

            // One copy only. A second start tells the user where the first one is.
            bool created;
            using (Mutex mutex = new Mutex(true, @"Local\MyCursorOverlay", out created))
            {
                if (!created)
                {
                    MessageBox.Show("MyCursor is already running.\r\nLook for its icon in the tray (click the ^ near the clock).",
                                    "MyCursor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }
                if (firstRun) settings.Save(settingsFile);
                TrayApp app = new TrayApp(settingsFile, settings, firstRun);
                app.ShowEverywhere = everywhere;
                app.Run(seconds, openSettings, tab);
            }
            return 0;
        }
    }
}
