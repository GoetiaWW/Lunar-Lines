using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("Moon Sweep Guide")]
[assembly: AssemblyProduct("Moon Sweep Guide")]
[assembly: AssemblyCompany("By Dev.Goetia")]
[assembly: AssemblyCopyright("By Dev.Goetia")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace MoonSweepGuide
{
    internal sealed class Controller : ApplicationContext
    {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(Keys key);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);

        readonly Overlay overlay = new Overlay();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly long[] repeat = new long[256];
        readonly string path = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "MoonSweepGuide", "settings.xml");
        Settings settings;
        uint lastPid;
        bool isGame, visible, editing, dirty, notice, warned, first = true, enabled = true;
        long noticeUntil, saveAt;
        Rectangle lastBounds;

        public Controller()
        {
            tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            tray.Text = "Moon Sweep Guide | By Dev.Goetia";
            menu.Items.Add("Moon Sweep Guide  /  By Dev.Goetia").Enabled = false;
            menu.Items.Add("Show or hide  (F8)", null, delegate { Toggle(); });
            menu.Items.Add("Calibrate  (F9)", null, delegate { Calibrate(); });
            menu.Items.Add("Next vehicle setup  (F7)", null, delegate { NextSlot(); });
            menu.Items.Add("Next suction level  (F10)", null, delegate { NextLevel(); });
            menu.Items.Add("Toggle fill  (F6)", null, delegate { Fill(); });
            menu.Items.Add("Reset current setup...", null, delegate {
                if (MessageBox.Show("Reset all five widths and the alignment of setup " +
                    (settings.Slot+1) + "?", "Moon Sweep Guide",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    settings.Vehicles[settings.Slot] = new Vehicle();
                    Changed();
                }
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitThread(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { Calibrate(); };
            tray.Visible = true;
            try { settings = Settings.Load(path); }
            catch (Exception)
            {
                settings = new Settings();
                tray.ShowBalloonTip(5000,"Moon Sweep Guide","Could not read settings. Using defaults.",ToolTipIcon.Warning);
            }
            timer.Interval = 33;
            timer.Tick += Tick;
            timer.Start();
        }

        void Changed()
        {
            settings.Normalize();
            dirty = true;
            saveAt = clock.ElapsedMilliseconds + 450;
            noticeUntil = 0;
        }

        void Flush()
        {
            if (saveAt == 0) return;
            saveAt = 0;
            try { settings.Save(path); }
            catch (Exception)
            {
                if (!warned) tray.ShowBalloonTip(5000,"Moon Sweep Guide",
                    "Settings could not be saved. Check LocalAppData permissions.",ToolTipIcon.Warning);
                warned = true;
            }
        }

        void Toggle() { enabled = !enabled; editing = false; dirty = true; noticeUntil = 0; }
        void Calibrate() { enabled = true; editing = !editing; dirty = true; noticeUntil = 0; Flush(); }
        void NextSlot() { settings.Slot = (settings.Slot+1)%4; Changed(); }
        void NextLevel() { settings.Active.Level = (settings.Active.Level+1)%5; Changed(); }
        void Fill() { settings.LinesOnly = !settings.LinesOnly; Changed(); }

        static bool Down(Keys k) { return GetAsyncKeyState(k) < 0; }
        bool Press(Keys key, bool hold = false)
        {
            int i = (int)key;
            if (!Down(key)) { repeat[i]=0; return false; }
            long now = clock.ElapsedMilliseconds;
            if (repeat[i] > now) return false;
            repeat[i] = hold ? now + (repeat[i]==0 ? 320 : 50) : long.MaxValue;
            return true;
        }

        void Controls()
        {
            if (Press(Keys.F8)) Toggle();
            if (Press(Keys.F9)) Calibrate();
            if (!enabled) return;
            if (Press(Keys.F7)) NextSlot();
            if (Press(Keys.F10)) NextLevel();
            if (Press(Keys.F6)) Fill();
            if (!editing) return;
            int dx = (Press(Keys.Right,true) ? 1 : 0) - (Press(Keys.Left,true) ? 1 : 0);
            int dy = (Press(Keys.Down,true) ? 1 : 0) - (Press(Keys.Up,true) ? 1 : 0);
            int taper = (Press(Keys.PageUp,true) ? 1 : 0) - (Press(Keys.PageDown,true) ? 1 : 0);
            int upgrade = ((Press(Keys.Oemplus,true) | Press(Keys.Add,true)) ? 1 : 0)
                        - ((Press(Keys.OemMinus,true) | Press(Keys.Subtract,true)) ? 1 : 0);
            if (dx == 0 && dy == 0 && taper == 0 && upgrade == 0) return;
            Vehicle v = settings.Active;
            if (Down(Keys.ShiftKey)) { v.Offset += dx*3; v.Reach -= dy*5; }
            else { v.Widths[v.Level] += dx*3; v.BrushY += dy*3; }
            v.Taper += taper;
            v.Upgrade += upgrade;
            Changed();
        }

        internal static bool IsTarget(uint pid)
        {
            if (pid == 0) return false;
            try
            {
                using (var p = Process.GetProcessById((int)pid))
                    return string.Equals(p.ProcessName, "MoonSweepers", StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        void Hide()
        {
            if (visible) overlay.Hide();
            visible = false;
        }

        void Tick(object sender, EventArgs args)
        {
            long now = clock.ElapsedMilliseconds;
            if (saveAt != 0 && now >= saveAt) Flush();
            IntPtr window = GetForegroundWindow();
            uint pid;
            GetWindowThreadProcessId(window,out pid);
            if (lastPid != pid)
            {
                isGame = IsTarget(pid);
                lastPid = pid;
                Array.Clear(repeat,0,repeat.Length);
                timer.Interval = isGame ? 33 : 200;
            }
            if (!isGame || IsIconic(window)) { Hide(); return; }
            Controls();
            if (!enabled) { Hide(); return; }
            Rectangle bounds = Overlay.BoundsFor(window);
            if (bounds.Width < 480 || bounds.Height < 320) { Hide(); return; }
            if (first) { first = false; noticeUntil = now + 5500; }
            if (noticeUntil == 0 && dirty) noticeUntil = editing ? -1 : now + 2200;
            bool nextNotice = now < noticeUntil;
            if (!visible || dirty || bounds != lastBounds || nextNotice != notice)
            {
                overlay.Render(bounds,settings,editing,nextNotice);
                lastBounds = bounds;
                notice = nextNotice;
                dirty = false;
                visible = true;
            }
        }

        protected override void ExitThreadCore()
        {
            timer.Stop();
            Flush();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            timer.Dispose();
            overlay.Dispose();
            base.ExitThreadCore();
        }
    }

    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true,@"Local\MoonSweepGuide.DevGoetia",out created))
            {
                if (!created)
                {
                    MessageBox.Show("Already running. Press F9 in Moon Sweepers or use the green tray icon.",
                        "Moon Sweep Guide");
                    return;
                }
                Application.EnableVisualStyles();
                Application.Run(new Controller());
            }
        }
    }
}
