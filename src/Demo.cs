using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace MyCursor
{
    // Makes the README pictures. It draws a mock scene and the real settings window.
    // No game is captured, so the pictures hold no game footage.
    static class Demo
    {
        static Settings Make(CursorShape shape, Color color, int size, int thickness, int fill, bool outline)
        {
            Settings s = new Settings();
            s.ApplyShapeDefaults(shape);
            s.CursorColor = color;
            s.Size = size;
            s.Thickness = thickness;
            s.FillPercent = fill;
            s.Outline = outline;
            s.Clamp();
            return s;
        }

        static void Caption(Graphics g, string text, float x, float y, float sizePt, bool center, Rectangle bounds)
        {
            using (Font f = new Font("Segoe UI", sizePt, FontStyle.Bold))
            using (Brush b = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                SizeF m = g.MeasureString(text, f);
                float px = center ? bounds.Left + (bounds.Width - m.Width) / 2f : x;
                g.DrawString(text, f, b, px, y);
            }
        }

        static void SaveScene(string file, int w, int h, Action<Graphics, Rectangle> draw)
        {
            using (Bitmap bmp = new Bitmap(w, h))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Rectangle r = new Rectangle(0, 0, w, h);
                    PreviewPanel.PaintScene(g, r);
                    draw(g, r);
                }
                bmp.Save(file, ImageFormat.Png);
            }
        }

        static void ShootForm(TrayApp app, string file, int tab, int game)
        {
            using (SettingsForm f = new SettingsForm(app))
            {
                f.SelectTab(tab);
                if (game >= 0) f.SelectGame(game);
                f.StartPosition = FormStartPosition.Manual;
                f.Location = new Point(-12000, -12000);
                f.ShowInTaskbar = false;
                f.Show();
                for (int i = 0; i < 6; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(40); }
                using (Bitmap bmp = new Bitmap(f.ClientSize.Width, f.ClientSize.Height + 14))
                {
                    f.DrawToBitmap(bmp, new Rectangle(Point.Empty, f.ClientSize));
                    bmp.Save(file, ImageFormat.Png);
                }
                f.Close();
            }
        }

        public static int WriteShots(string dir)
        {
            string tmp = Path.Combine(Path.GetTempPath(), "mycursor-shots-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(dir);
                Directory.CreateDirectory(tmp);

                // 1. Hero: the default ring on the mock scene.
                using (Bitmap ring = CursorRenderer.Render(new Settings()))
                    SaveScene(Path.Combine(dir, "hero.png"), 900, 460, delegate(Graphics g, Rectangle r)
                    {
                        PreviewPanel.DrawSprite(g, ring, 100, r.Width / 2f, r.Height / 2f);
                        Caption(g, "MyCursor", 0, 28, 20f, true, r);
                        Caption(g, "A cursor you can see, in the games and apps you pick", 0, r.Height - 52, 12f, true, r);
                    });

                // 2. Shapes.
                Settings[] set =
                {
                    Make(CursorShape.Ring, Color.FromArgb(255, 61, 165), 84, 4, 22, true),
                    Make(CursorShape.Dot, Color.FromArgb(255, 230, 60), 22, 2, 0, true),
                    Make(CursorShape.Crosshair, Color.FromArgb(90, 230, 90), 56, 2, 0, true),
                    Make(CursorShape.Ring, Color.FromArgb(40, 220, 220), 100, 8, 0, true)
                };
                string[] names = { "Ring", "Dot", "Crosshair", "Thick ring" };
                SaveScene(Path.Combine(dir, "shapes.png"), 900, 260, delegate(Graphics g, Rectangle r)
                {
                    for (int i = 0; i < set.Length; i++)
                    {
                        float cx = r.Width * (i + 0.5f) / set.Length;
                        using (Bitmap b = CursorRenderer.Render(set[i]))
                            PreviewPanel.DrawSprite(g, b, 100, cx, r.Height / 2f - 10);
                        using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold))
                        using (Brush br = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                        {
                            SizeF m = g.MeasureString(names[i], f);
                            g.DrawString(names[i], f, br, cx - m.Width / 2f, r.Height - 48);
                        }
                    }
                });

                // 3. The real settings window, both tabs.
                string ini = Path.Combine(tmp, "settings.ini");
                Settings demo = new Settings();
                demo.Games.Add(new GameEntry("Path of Exile 2", "POEWindowClass", "Path of Exile 2"));
                demo.Games.Add(new GameEntry("Old School RuneScape", "SunAwtFrame", "Old School RuneScape"));
                demo.Games.Add(new GameEntry("Krita (art app)", "Qt5152QWindowIcon", "Krita"));
                demo.Games[2].Enabled = false;
                TrayApp app = new TrayApp(ini, demo, false);
                try
                {
                    ShootForm(app, Path.Combine(dir, "settings.png"), 0, -1);
                    ShootForm(app, Path.Combine(dir, "settings-games.png"), 1, 1);
                    app.Apply(Make(CursorShape.Crosshair, Color.FromArgb(90, 230, 90), 44, 2, 0, true));
                    ShootForm(app, Path.Combine(dir, "settings-crosshair.png"), 0, -1);
                }
                finally { app.Cleanup(); }
                return 0;
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch (IOException) { }
            }
        }
    }
}
