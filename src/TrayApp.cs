using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace MyCursor
{
    // The resident part: a tray icon, the overlay window, and one loop that follows the pointer.
    // The overlay shows only while a window from the games list is the foreground window.
    public class TrayApp
    {
        public const string RepoUrl = "https://github.com/mauriciolemusr/mycursor";

        readonly string settingsPath;
        readonly Settings current;
        readonly Overlay overlay;
        readonly NotifyIcon tray;
        readonly ToolStripMenuItem enabledItem, everywhereItem, startupItem;
        Bitmap sprite;
        IntPtr trayIconHandle = IntPtr.Zero;
        volatile bool stop;
        bool showEverywhere, dirty;
        int dirtyAtMs;
        SettingsForm form;
        readonly bool firstRun;

        // Raised when the on/off switch or the test mode changes, so an open settings window can follow.
        public event EventHandler StateChanged;

        public Settings Current { get { return current; } }
        public Bitmap Sprite { get { return sprite; } }

        public bool ShowEverywhere
        {
            get { return showEverywhere; }
            set
            {
                if (showEverywhere == value) return;
                showEverywhere = value;
                everywhereItem.Checked = value;
                RaiseState();
            }
        }

        public bool CursorEnabled
        {
            get { return current.Enabled; }
            set
            {
                if (current.Enabled == value) return;
                current.Enabled = value;
                SyncMenu();
                MarkDirty();
                RaiseState();
            }
        }

        public TrayApp(string settingsFile, Settings initial, bool firstRunFlag)
        {
            settingsPath = settingsFile;
            current = initial;
            firstRun = firstRunFlag;
            overlay = new Overlay();

            ContextMenuStrip menu = new ContextMenuStrip();
            enabledItem = new ToolStripMenuItem("Cursor on");
            enabledItem.Checked = current.Enabled;
            enabledItem.Click += delegate { CursorEnabled = !current.Enabled; };
            ToolStripMenuItem settingsItem = new ToolStripMenuItem("Settings...");
            settingsItem.Font = new Font(settingsItem.Font, FontStyle.Bold);
            settingsItem.Click += delegate { OpenSettings(); };
            everywhereItem = new ToolStripMenuItem("Show everywhere (test)");
            everywhereItem.Click += delegate { ShowEverywhere = !showEverywhere; };
            startupItem = new ToolStripMenuItem("Start with Windows");
            startupItem.Checked = Startup.IsEnabled();
            startupItem.Click += delegate { SetStartup(!Startup.IsEnabled()); };
            ToolStripMenuItem aboutItem = new ToolStripMenuItem("About / GitHub");
            aboutItem.Click += delegate { OpenUrl(RepoUrl); };
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { stop = true; };
            menu.Items.Add(enabledItem);
            menu.Items.Add(settingsItem);
            menu.Items.Add(everywhereItem);
            menu.Items.Add(startupItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(aboutItem);
            menu.Items.Add(exitItem);

            tray = new NotifyIcon();
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { OpenSettings(); };
            tray.Visible = true;

            Rebuild();
            SyncMenu();
        }

        void RaiseState()
        {
            if (StateChanged != null) StateChanged(this, EventArgs.Empty);
        }

        void MarkDirty()
        {
            dirty = true;
            dirtyAtMs = Environment.TickCount;
        }

        void SyncMenu()
        {
            enabledItem.Checked = current.Enabled;
            tray.Text = current.Enabled ? "MyCursor (on)" : "MyCursor (off)";
        }

        public bool SetStartup(bool enable)
        {
            bool ok = Startup.Set(enable);
            startupItem.Checked = Startup.IsEnabled();
            if (!ok) tray.ShowBalloonTip(4000, "MyCursor", "Windows did not allow the change.", ToolTipIcon.Warning);
            return ok;
        }

        public static void OpenUrl(string url)
        {
            try { Process.Start(url); }
            catch (System.ComponentModel.Win32Exception) { }
        }

        public void OpenSettings() { OpenSettings(0); }

        public void OpenSettings(int tab)
        {
            if (form != null && !form.IsDisposed) { form.SelectTab(tab); form.Activate(); return; }
            form = new SettingsForm(this);
            form.SelectTab(tab);
            form.FormClosed += delegate { form = null; };
            form.Show();
        }

        // Takes new settings from the settings window. Draws the new sprite at once and saves soon.
        public void Apply(Settings s)
        {
            current.CopyFrom(s);
            current.Clamp();
            Rebuild();
            SyncMenu();
            MarkDirty();
        }

        void Rebuild()
        {
            Bitmap next = CursorRenderer.Render(current);
            try { overlay.SetSprite(next, current.OpacityPercent); }
            catch (InvalidOperationException e)
            {
                next.Dispose();
                tray.ShowBalloonTip(5000, "MyCursor", "Could not draw the cursor: " + e.Message, ToolTipIcon.Error);
                return;
            }
            Bitmap old = sprite;
            sprite = next;
            if (old != null) old.Dispose();
            UpdateTrayIcon();
        }

        void UpdateTrayIcon()
        {
            using (Bitmap small = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    float scale = Math.Min(30f / sprite.Width, 30f / sprite.Height);
                    float w = sprite.Width * scale, h = sprite.Height * scale;
                    g.DrawImage(sprite, (32 - w) / 2f, (32 - h) / 2f, w, h);
                }
                IntPtr handle = small.GetHicon();
                tray.Icon = Icon.FromHandle(handle);
                if (trayIconHandle != IntPtr.Zero) Native.DestroyIcon(trayIconHandle);
                trayIconHandle = handle;
            }
        }

        public void SaveNow()
        {
            if (!current.Save(settingsPath))
                tray.ShowBalloonTip(4000, "MyCursor", "Could not save the settings file.", ToolTipIcon.Warning);
            dirty = false;
        }

        // Hand the working set back to Windows. The overlay is hidden most of the day.
        static void TrimWorkingSet()
        {
            try { Native.SetProcessWorkingSetSize(Native.GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1)); }
            catch (EntryPointNotFoundException) { }
        }

        // True when the cursor should be on screen now.
        bool WantShown()
        {
            if (showEverywhere) return true;
            if (!current.Enabled) return false;
            string cls, title;
            if (!Native.GetForegroundInfo(out cls, out title)) return false;
            return current.MatchesForeground(cls, title);
        }

        public void Run(int seconds, bool openSettings, int tab)
        {
            if (firstRun)
                tray.ShowBalloonTip(6000, "MyCursor is running",
                    "Your cursor shows while a game or app from your list is in front. Right-click this icon for settings.",
                    ToolTipIcon.Info);
            if (openSettings) OpenSettings(tab);

            Native.timeBeginPeriod(1);
            Stopwatch clock = Stopwatch.StartNew();
            long untilCheck = 0, nextTop = 0;
            long deadline = seconds > 0 ? seconds * 1000L : long.MaxValue;
            try
            {
                while (!stop && clock.ElapsedMilliseconds < deadline)
                {
                    Application.DoEvents();
                    long now = clock.ElapsedMilliseconds;

                    if (now >= untilCheck)
                    {
                        bool want = WantShown();
                        bool was = overlay.IsShown;
                        overlay.SetShown(want);
                        if (was && !want) TrimWorkingSet();
                        untilCheck = now + 250;
                    }

                    if (overlay.IsShown)
                    {
                        overlay.MoveToCursor();
                        if (now >= nextTop) { overlay.KeepOnTop(); nextTop = now + 500; }
                        Thread.Sleep(8);
                    }
                    else Thread.Sleep(30);

                    if (dirty && unchecked(Environment.TickCount - dirtyAtMs) > 600) SaveNow();
                }
            }
            finally
            {
                Native.timeEndPeriod(1);
                Cleanup();
            }
        }

        // Saves, hides the overlay and removes the tray icon. Safe to call once at the end.
        public void Cleanup()
        {
            if (dirty) SaveNow();
            if (form != null && !form.IsDisposed) form.Close();
            overlay.Dispose();
            tray.Visible = false;
            tray.Dispose();
            if (trayIconHandle != IntPtr.Zero) { Native.DestroyIcon(trayIconHandle); trayIconHandle = IntPtr.Zero; }
        }
    }
}
