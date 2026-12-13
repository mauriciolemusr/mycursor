using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace MyCursor
{
    // Draws the cursor sprite from the settings. The hotspot is always the middle of the bitmap.
    public static class CursorRenderer
    {
        const int Pad = 3; // room around the shape for the soft edge

        // Set when a custom image could not be loaded; the ring is drawn instead.
        public static string LastImageError = "";

        public static Bitmap Render(Settings s)
        {
            Settings c = s.Clone();
            c.Clamp();
            LastImageError = "";
            switch (c.Shape)
            {
                case CursorShape.Dot: return RenderDot(c);
                case CursorShape.Crosshair: return RenderCrosshair(c);
                case CursorShape.Image:
                    Bitmap img = RenderImage(c);
                    if (img != null) return img;
                    return RenderRing(c);
                default: return RenderRing(c);
            }
        }

        static Bitmap NewCanvas(int diameter, out Graphics g)
        {
            int w = diameter + 2 * Pad;
            if (w % 2 == 0) w++; // odd size, so there is one true centre pixel
            Bitmap bmp = new Bitmap(w, w, PixelFormat.Format32bppArgb);
            g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            return bmp;
        }

        static Bitmap RenderRing(Settings s)
        {
            Graphics g;
            Bitmap bmp = NewCanvas(s.Size, out g);
            using (g)
            {
                float centre = bmp.Width / 2f;
                float ow = s.Outline ? 1f : 0f;                        // outline width on each side
                float t = Math.Min(s.Thickness, s.Size / 2f - ow);
                if (t < 1f) t = 1f;
                float rc = s.Size / 2f - ow - t / 2f;                  // radius of the middle of the band
                if (rc < 0.5f) rc = 0.5f;
                float rin = rc - t / 2f;                               // inner radius of the band

                if (s.FillPercent > 0 && rin > 0.5f)
                    using (Brush b = new SolidBrush(Color.FromArgb(s.FillPercent * 255 / 100, s.CursorColor)))
                        g.FillEllipse(b, centre - rin, centre - rin, 2 * rin, 2 * rin);
                if (s.Outline)
                    using (Pen p = new Pen(s.OutlineColor, t + 2 * ow))
                        g.DrawEllipse(p, centre - rc, centre - rc, 2 * rc, 2 * rc);
                using (Pen p = new Pen(s.CursorColor, t))
                    g.DrawEllipse(p, centre - rc, centre - rc, 2 * rc, 2 * rc);
            }
            return bmp;
        }

        static Bitmap RenderDot(Settings s)
        {
            Graphics g;
            Bitmap bmp = NewCanvas(s.Size, out g);
            using (g)
            {
                float centre = bmp.Width / 2f;
                float r = s.Size / 2f;
                if (s.Outline)
                {
                    using (Brush b = new SolidBrush(s.OutlineColor))
                        g.FillEllipse(b, centre - r, centre - r, 2 * r, 2 * r);
                    r -= 1f;
                }
                if (r < 0.5f) r = 0.5f;
                using (Brush b = new SolidBrush(s.CursorColor))
                    g.FillEllipse(b, centre - r, centre - r, 2 * r, 2 * r);
            }
            return bmp;
        }

        static Bitmap RenderCrosshair(Settings s)
        {
            Graphics g;
            Bitmap bmp = NewCanvas(s.Size, out g);
            using (g)
            {
                g.SmoothingMode = SmoothingMode.None; // straight lines stay sharp
                float centre = bmp.Width / 2f;
                float arm = s.Size / 2f;
                float gap = Math.Max(2f, s.Size / 5f);
                float t = s.Thickness;
                float ow = s.Outline ? 1f : 0f;
                // Four arms with a gap in the middle. The outline is the same arm, a pixel larger.
                for (int pass = 0; pass < (s.Outline ? 2 : 1); pass++)
                {
                    float grow = pass == 0 && s.Outline ? ow : 0f;
                    Color col = pass == 0 && s.Outline ? s.OutlineColor : s.CursorColor;
                    using (Brush b = new SolidBrush(col))
                    {
                        g.FillRectangle(b, centre - arm - grow, centre - t / 2f - grow, (arm - gap) + 2 * grow, t + 2 * grow);
                        g.FillRectangle(b, centre + gap - grow, centre - t / 2f - grow, (arm - gap) + 2 * grow, t + 2 * grow);
                        g.FillRectangle(b, centre - t / 2f - grow, centre - arm - grow, t + 2 * grow, (arm - gap) + 2 * grow);
                        g.FillRectangle(b, centre - t / 2f - grow, centre + gap - grow, t + 2 * grow, (arm - gap) + 2 * grow);
                    }
                }
            }
            return bmp;
        }

        // A PNG chosen by the user, scaled so its width is Size. Returns null when it cannot be read.
        static Bitmap RenderImage(Settings s)
        {
            if (string.IsNullOrEmpty(s.ImagePath) || !File.Exists(s.ImagePath))
            {
                LastImageError = "Image file not found.";
                return null;
            }
            try
            {
                using (Image src = Image.FromFile(s.ImagePath))
                {
                    int w = s.Size;
                    int h = Math.Max(1, (int)Math.Round(s.Size * (double)src.Height / src.Width));
                    if (w % 2 == 0) w++;
                    if (h % 2 == 0) h++;
                    Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.Transparent);
                        g.DrawImage(src, new Rectangle(0, 0, w, h));
                    }
                    return bmp;
                }
            }
            catch (Exception e)
            {
                if (e is OutOfMemoryException || e is ArgumentException || e is IOException || e is ExternalException)
                {
                    LastImageError = "Could not read the image.";
                    return null;
                }
                throw;
            }
        }
    }
}
