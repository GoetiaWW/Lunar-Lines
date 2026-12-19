using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoonSweepGuide
{
    internal sealed class Overlay : NativeWindow, IDisposable
    {
        const int Layered = 0x80000, Transparent = 0x20, ToolWindow = 0x80;
        const int TopMost = 8, NoActivate = 0x08000000;
        [StructLayout(LayoutKind.Sequential)]
        struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, Pack=1)]
        struct Blend { public byte Op, Flags, Opacity, Alpha; }

        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window, ref Point p);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int cmd);
        [DllImport("user32.dll", SetLastError=true)]
        static extern bool UpdateLayeredWindow(IntPtr window, IntPtr screen, ref Point origin,
            ref Size size, IntPtr source, ref Point start, uint color, ref Blend blend, uint flags);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

        internal Overlay()
        {
            CreateHandle(new CreateParams {
                Caption = "Moon Sweep Guide | By Dev.Goetia",
                Style = unchecked((int)0x80000000), // WS_POPUP
                ExStyle = Layered | Transparent | ToolWindow | TopMost | NoActivate
            });
        }

        internal static Rectangle BoundsFor(IntPtr target)
        {
            Rect rect;
            Point origin = Point.Empty;
            if (!GetClientRect(target,out rect) || !ClientToScreen(target,ref origin)) return Rectangle.Empty;
            return new Rectangle(origin,new Size(rect.Right-rect.Left,rect.Bottom-rect.Top));
        }

        internal void Render(Rectangle bounds, Settings s, bool editing, bool notice)
        {
            Size size = bounds.Size;
            Point origin = bounds.Location, zero = Point.Empty;
            var blend = new Blend { Opacity=255, Alpha=1 };
            using (var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bitmap)) Guide.Draw(g,size,s,editing,notice);
                IntPtr dib = bitmap.GetHbitmap(Color.FromArgb(0));
                IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
                IntPtr previous = SelectObject(dc,dib);
                try
                {
                    if (!UpdateLayeredWindow(Handle,IntPtr.Zero,ref origin,ref size,
                        dc,ref zero,0,ref blend,2)) throw new Win32Exception();
                }
                finally
                {
                    SelectObject(dc,previous);
                    DeleteObject(dib);
                    DeleteDC(dc);
                }
            }
            ShowWindow(Handle,8); // SW_SHOWNA
        }

        internal void Hide() { ShowWindow(Handle,0); }
        public void Dispose() { DestroyHandle(); }
    }
}
