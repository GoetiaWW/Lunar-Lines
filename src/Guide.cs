using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace MoonSweepGuide
{
    internal static class Guide
    {
        internal static readonly Color Mint = Color.FromArgb(79, 255, 171);
        internal static readonly Color Ink = Color.FromArgb(10, 18, 29);

        public static PointF[] Corners(Size size, Vehicle v)
        {
            float scale = size.Height / 1440f;
            float x = size.Width * .5f + scale * v.Offset;
            float y = scale * v.BrushY, top = y - scale * v.Reach;
            float half = v.Width * .5f * scale, far = half * v.Taper / 100f;
            return new[] { new PointF(x-half,y), new PointF(x-far,top),
                           new PointF(x+far,top), new PointF(x+half,y) };
        }

        public static void Draw(Graphics g, Size size, Settings s, bool editing, bool notice)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            var p = Corners(size, s.Active);
            float k = Math.Max(.7f, size.Height / 1440f);
            if (!s.LinesOnly)
            {
                using (var fill = new LinearGradientBrush(p[1], new PointF(p[1].X,p[0].Y),
                    Color.FromArgb(12, Mint), Color.FromArgb(56, Mint)))
                    g.FillPolygon(fill,p);
            }
            using (var shadow = new Pen(Color.FromArgb(150, Ink), 6*k))
            using (var rail = new Pen(Color.FromArgb(242, Mint), 3*k))
            using (var cross = new Pen(Color.FromArgb(190, Mint), 2*k))
            {
                cross.DashPattern = new float[] { 5, 4 };
                g.DrawLine(shadow, p[0], p[3]);
                g.DrawLine(rail, p[0], p[3]);
                g.DrawLine(cross, p[1], p[2]);
                for (int side = 0; side < 2; side++)
                {
                    PointF a = p[side*3], b = p[1+side];
                    g.DrawLine(shadow,a,b);
                    g.DrawLine(rail,a,b);
                    for (int i=0; i<4; i++)
                    {
                        float t = i / 4f;
                        float x = a.X + (b.X-a.X)*t;
                        float y = a.Y + (b.Y-a.Y)*t;
                        float end = x + (side == 0 ? 1 : -1) * (i == 0 ? 21 : 11) * k;
                        g.DrawLine(rail,x,y,end,y);
                    }
                    if (editing)
                    {
                        // Extend the calibrated edges over the visible strip behind the car.
                        float d = Math.Min(size.Height * .32f, size.Height-a.Y);
                        g.DrawLine(cross,a.X,a.Y,a.X+(a.X-b.X)*d/(a.Y-b.Y),a.Y+d);
                    }
                }
            }
            if (editing || notice) Panel(g,size,s,editing);
        }

        internal static void Label(Graphics g, string value, float x, float y, float px, Color c, bool bold)
        {
            using (var f = new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(c))
                g.DrawString(value, f, brush, x, y, StringFormat.GenericTypographic);
        }

        private static void Panel(Graphics g, Size size, Settings s, bool editing)
        {
            var state = g.Save();
            float k = Math.Min(size.Width / 980f, Math.Max(.8f, size.Height / 1120f));
            float w=354, h=editing ? 366 : 134;
            g.TranslateTransform(size.Width - (w + 25)*k, (size.Height-h*k)/2);
            g.ScaleTransform(k,k);
            using (var panel = new SolidBrush(Color.FromArgb(238, Ink)))
            using (var accent = new SolidBrush(Mint))
            {
                g.FillRectangle(panel,0,0,w,h);
                g.FillRectangle(accent,0,0,4,h);
            }
            var soft = Color.FromArgb(180,197,214);
            Vehicle v = s.Active;
            Label(g,"MOON SWEEP GUIDE",21,14,14,Mint,true);
            Label(g,"By Dev.Goetia",238,14,14,soft,false);
            Label(g,"Setup " + (s.Slot+1) + "   /   " + Settings.Modes[v.Level],20,39,24,Color.White,true);
            Label(g,"Width scale  " + v.Upgrade + "%     ·     " + Math.Round(v.Width * size.Height/1440f) + " px",21,73,16,soft,false);
            if (editing)
            {
                string[] keys = { "+  /  −", "←  /  →", "↑  /  ↓", "Shift + ← →", "Shift + ↑ ↓", "PgUp / PgDn", "F7  /  F10", "F6" };
                string[] actions = { "Scale all five widths", "Tune this width", "Move up / down", "Move left / right", "Extend / shorten", "Widen / narrow far end", "Setup / suction", "Fill on / off" };
                for (int i=0; i<keys.Length; i++)
                {
                    Label(g,keys[i],21,110+27*i,16,Mint,true);
                    Label(g,actions[i],143,110+27*i,16,Color.White,false);
                }
                Label(g,"F9   Finish calibration",21,332,16,Mint,true);
            }
            else Label(g,"F9   Calibrate       F8   Hide       F10   Suction",21,102,14,Mint,true);
            g.Restore(state);
        }
    }
}
