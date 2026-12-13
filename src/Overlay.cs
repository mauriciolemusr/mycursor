using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MyCursor
{
    // A click-through, never-focused, always-on-top window that shows the cursor sprite.
    // It reads the global pointer position and draws into its own window. It does not open a
    // handle to the game, hook anything, read memory or synthesize input.
    public class Overlay : Form
    {
        int spriteW = 1, spriteH = 1, hotX, hotY;
        bool shown;

        public bool IsShown { get { return shown; } }

        public Overlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Text = "MyCursor.exe overlay";
            Size = new Size(1, 1);
            IntPtr unused = Handle; // creates the window now, with the extended styles below
            GC.KeepAlive(unused);
        }

        // The window is never activated, so it cannot take focus from the game.
        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT |
                              Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        // Pushes a new sprite into the layered window. The middle of the sprite sits on the pointer.
        public void SetSprite(Bitmap src, int opacityPercent)
        {
            spriteW = src.Width;
            spriteH = src.Height;
            hotX = spriteW / 2;
            hotY = spriteH / 2;
            Blit(src, opacityPercent);
            if (shown) MoveToCursor();
        }

        void Blit(Bitmap src, int opacityPercent)
        {
            byte[] px = new byte[spriteW * spriteH * 4];
            BitmapData bd = src.LockBits(new Rectangle(0, 0, spriteW, spriteH),
                                         ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < spriteH; y++)
                    Marshal.Copy(IntPtr.Add(bd.Scan0, y * bd.Stride), px, y * spriteW * 4, spriteW * 4);
            }
            finally { src.UnlockBits(bd); }

            // UpdateLayeredWindow wants premultiplied alpha. A normal bitmap has straight alpha.
            // Skipping this step leaves bright halos around the shape.
            for (int i = 0; i < px.Length; i += 4)
            {
                byte a = px[i + 3];
                if (a == 255) continue;
                px[i] = (byte)(px[i] * a / 255);
                px[i + 1] = (byte)(px[i + 1] * a / 255);
                px[i + 2] = (byte)(px[i + 2] * a / 255);
            }

            IntPtr screenDC = Native.GetDC(IntPtr.Zero);
            IntPtr memDC = Native.CreateCompatibleDC(screenDC);
            IntPtr hbmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                Native.BITMAPINFOHEADER bmi = new Native.BITMAPINFOHEADER();
                bmi.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
                bmi.biWidth = spriteW;
                bmi.biHeight = -spriteH; // negative: top-down rows
                bmi.biPlanes = 1;
                bmi.biBitCount = 32;
                bmi.biCompression = 0;   // BI_RGB

                IntPtr bits;
                hbmp = Native.CreateDIBSection(screenDC, ref bmi, 0, out bits, IntPtr.Zero, 0);
                if (hbmp == IntPtr.Zero) throw new InvalidOperationException("CreateDIBSection failed");
                Marshal.Copy(px, 0, bits, px.Length);
                old = Native.SelectObject(memDC, hbmp);

                Native.POINT dst = new Native.POINT();
                dst.X = Left;
                dst.Y = Top;
                Native.POINT srcPt = new Native.POINT();
                Native.SIZE sz = new Native.SIZE();
                sz.cx = spriteW;
                sz.cy = spriteH;
                Native.BLENDFUNCTION bf = new Native.BLENDFUNCTION();
                bf.BlendOp = Native.AC_SRC_OVER;
                bf.SourceConstantAlpha = (byte)(255 * Math.Max(0, Math.Min(100, opacityPercent)) / 100);
                bf.AlphaFormat = Native.AC_SRC_ALPHA;

                if (!Native.UpdateLayeredWindow(Handle, screenDC, ref dst, ref sz, memDC, ref srcPt, 0, ref bf, Native.ULW_ALPHA))
                    throw new InvalidOperationException("UpdateLayeredWindow failed, win32=" + Marshal.GetLastWin32Error());
            }
            finally
            {
                if (old != IntPtr.Zero) Native.SelectObject(memDC, old);
                if (hbmp != IntPtr.Zero) Native.DeleteObject(hbmp);
                Native.DeleteDC(memDC);
                Native.ReleaseDC(IntPtr.Zero, screenDC);
            }
        }

        public void MoveToCursor()
        {
            Native.POINT p;
            if (!Native.GetCursorPos(out p)) return;
            // No clamping: a virtual desktop can have negative coordinates (a monitor left of the main one).
            Native.SetWindowPos(Handle, IntPtr.Zero, p.X - hotX, p.Y - hotY, 0, 0,
                                Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_NOZORDER);
        }

        // Other topmost windows can climb above the overlay. Call this now and then, not every frame.
        public void KeepOnTop()
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        public void SetShown(bool want)
        {
            if (want == shown) return;
            // Move before showing. While hidden the window does not follow the pointer, so showing
            // first would flash the sprite at the old spot for one frame.
            if (want) MoveToCursor();
            Native.ShowWindow(Handle, want ? Native.SW_SHOWNOACTIVATE : Native.SW_HIDE);
            shown = want;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && IsHandleCreated) Native.ShowWindow(Handle, Native.SW_HIDE);
            base.Dispose(disposing);
        }
    }
}
