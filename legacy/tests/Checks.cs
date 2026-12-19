using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MoonSweepGuide
{
    static class Checks
    {
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
        static extern int GetStyle(IntPtr window, int index);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);

        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine("PASS  " + name);
        }

        static void Geometry()
        {
            var s = new Settings();
            var v = s.Active;
            var p = Guide.Corners(new Size(2560,1440),v);
            Check(p[0].X==1130 && p[3].X==1430 && p[0].Y==647, "1440p starting alignment");
            v.Upgrade = 140;
            for (int i=0; i<5; i++)
            {
                v.Level = i;
                Check(v.Width == 280+i*70, "Shared upgrade / " + Settings.Modes[i]);
            }
            v.Widths[4] = 440;
            Check(v.Width==616 && v.Widths[3]==350 && s.Vehicles[1].Widths[4]==400,
                "Independent mode and vehicle settings");
            p = Guide.Corners(new Size(1720,720),v);
            Check(p[0].X==706 && p[3].X==1014, "Ultrawide scaling and centering");
            string file = Path.GetFullPath(@"build\roundtrip.xml");
            s.Save(file);
            s.Slot = 3;
            s.LinesOnly = true;
            s.Save(file);
            var copy = Settings.Load(file);
            Check(copy.Slot==3 && copy.LinesOnly && copy.Vehicles[0].Width==616, "Save, replace and reload");
            copy.Active.Upgrade = -1;
            copy.Active.BrushY = 20;
            copy.Active.Reach = 800;
            copy.Normalize();
            Check(copy.Active.Upgrade>0 && copy.Active.Reach<copy.Active.BrushY, "Invalid value bounds");
        }

        static void WindowTest()
        {
            using (var w = new Overlay())
            {
                const int required = 0x08080028;
                Check((GetStyle(w.Handle,-20) & required)==required,"Click-through, no activation, topmost, layered");
                w.Render(new Rectangle(-20000,-20000,1280,720),new Settings(),true,true);
                Check(IsWindowVisible(w.Handle), "Layered window rendered offscreen");
                w.Hide();
                Check(!IsWindowVisible(w.Handle), "Hide window");
            }
            Check(!Controller.IsTarget((uint)Process.GetCurrentProcess().Id),"Ignore unrelated processes");
            foreach (var game in Process.GetProcessesByName("MoonSweepers"))
            using (game)
            {
                Check(Controller.IsTarget((uint)game.Id),"Recognize running game");
                Rectangle r = Overlay.BoundsFor(game.MainWindowHandle);
                Console.WriteLine("Game client: " + r.Size);
            }
        }

        static void MakeIcon()
        {
            using (var b = new Bitmap(64,64))
            using (var g = Graphics.FromImage(b))
            using (var stream = new MemoryStream())
            using (var output = new BinaryWriter(File.Create(@"build\Guide.ico")))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var ink = new SolidBrush(Guide.Ink)) g.FillEllipse(ink,0,0,63,63);
                using (var pen = new Pen(Guide.Mint,5))
                {
                    g.DrawLines(pen,new [] { new Point(24,12), new Point(14,46),
                                             new Point(50,46), new Point(40,12) });
                    g.DrawLine(pen,31,23,33,23);
                    g.DrawLine(pen,30,34,34,34);
                }
                b.Save(stream,ImageFormat.Png);
                output.Write(new byte[]{0,0,1,0,1,0,64,64,0,0,1,0,32,0});
                output.Write((int)stream.Length);
                output.Write(22);
                output.Write(stream.ToArray());
            }
        }

        // An original schematic for the repository. Never captures the game or desktop.
        static void Preview()
        {
            var s = new Settings();
            s.Active.Widths[2] = 460;
            s.Active.Upgrade = 120;
            s.Active.BrushY = 780;
            s.Active.Reach = 550;
            s.Active.Offset = -235;
            using (var b = new Bitmap(1440,810))
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var bg = new LinearGradientBrush(new Rectangle(0,0,1440,810),
                    Color.FromArgb(15,23,41),Color.FromArgb(51,68,86),90f))
                    g.FillRectangle(bg,0,0,1440,810);
                var rng = new Random(74);
                using (var sand = new SolidBrush(Color.FromArgb(70,9,17,34)))
                using (var light = new SolidBrush(Color.FromArgb(36,188,200,220)))
                {
                    for (int i=0;i<14500;i++)
                    {
                        int x=rng.Next(1440),y=rng.Next(810);
                        float r=(float)rng.NextDouble()*(1+y/230f);
                        g.FillEllipse(light,x,y+r*.35f,r*1.3f,r);
                        g.FillEllipse(sand,x,y,r*1.3f,r);
                    }
                }
                var p=Guide.Corners(b.Size,s.Active);
                float center = (p[0].X+p[3].X)/2;
                float ext = (810-p[0].Y)*(p[1].X-p[0].X)/(p[0].Y-p[1].Y);
                using (var clean = new SolidBrush(Color.FromArgb(55,73,92)))
                    g.FillPolygon(clean,new[]{p[0],p[3],new PointF(p[3].X+ext,810),new PointF(p[0].X-ext,810)});
                var state = g.Save();
                g.TranslateTransform(center,455);
                using (var black = new SolidBrush(Guide.Ink))
                using (var shell = new SolidBrush(Color.FromArgb(199,211,221)))
                using (var blue = new SolidBrush(Color.FromArgb(64,85,115)))
                {
                    for (int i=-1; i<=1; i+=2)
                    {
                        g.FillRectangle(black,i*87-14,26,28,64);
                        g.FillRectangle(black,i*87-14,122,28,64);
                        g.FillEllipse(black,i*95-26,-13,52,43);
                    }
                    g.FillRectangle(blue,-86,3,172,206);
                    g.FillRectangle(shell,-78,13,156,187);
                    g.FillRectangle(black,-66,25,132,70);
                    g.FillRectangle(blue,-58,32,116,45);
                    g.FillRectangle(blue,-58,113,116,57);
                    for (int i=0;i<5;i++) g.FillRectangle(black,-42,122+i*9,84,4);
                    g.FillRectangle(Brushes.OrangeRed,-70,184,34,9);
                    g.FillRectangle(Brushes.OrangeRed,36,184,34,9);
                }
                g.Restore(state);
                Guide.Draw(g,b.Size,s,true,true);
                Guide.Label(g,"GUIDE PREVIEW",37,30,16,Guide.Mint,true);
                Guide.Label(g,"By Dev.Goetia",37,55,17,Color.White,false);
                b.Save(@"docs\preview.png",ImageFormat.Png);
            }
        }

        [STAThread]
        static void Main()
        {
            Geometry();
            WindowTest();
            MakeIcon();
            Preview();
        }
    }
}
