using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ScreenOff
{
    internal sealed partial class SwitchPanel
    {
        internal void Press() { power.PerformClick(); }
        internal string Caption { get { return power.Text; } }
        internal int CoverCount { get { return covers.Count; } }
        internal bool Shortcut { get { return shortcut; } }
        internal bool CoversVisible()
        {
            foreach(Curtain c in covers) if(!c.Visible || c.BackColor!=Color.Black) return false;
            return covers.Count>0;
        }
    }

    internal static class Checks
    {
        [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr w,out uint affinity);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
        static int passed;
        static void Assert(bool ok,string message)
        {
            if(!ok) throw new Exception("FAIL  "+message);
            Console.WriteLine("PASS  "+message); passed++;
        }
        static void Pump(int ms)
        {
            Stopwatch timer=Stopwatch.StartNew();
            do { Application.DoEvents(); Thread.Sleep(5); } while(timer.ElapsedMilliseconds<ms);
        }
        static Color Sample(Point p)
        {
            using(Bitmap b=new Bitmap(1,1))
            using(Graphics g=Graphics.FromImage(b))
            {
                g.CopyFromScreen(p,Point.Empty,b.Size,CopyPixelOperation.SourceCopy);
                return b.GetPixel(0,0);
            }
        }
        static void OpenOffscreen(SwitchPanel panel,EventWaitHandle signal)
        {
            panel.StartPosition=FormStartPosition.Manual;
            panel.ShowInTaskbar=false;
            panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-100,0);
            panel.Start(signal); panel.Show(); Pump(45);
            Assert(panel.Shortcut,"Ctrl + Alt + P is registered");
        }
        static void Preview(SwitchPanel panel,int percent)
        {
            using(var target=new Bitmap(panel.Width,panel.Height))
            {
                foreach(Control c in panel.Controls)
                    Assert(panel.ClientRectangle.Contains(c.Bounds),"control fits at "+percent+"%  "+c.Text);
                panel.DrawToBitmap(target,panel.ClientRectangle);
                target.Save("preview-"+percent+(panel.IsOff ? "-off" : "")+".png",ImageFormat.Png);
            }
        }
        static void Hotkey(SwitchPanel panel)
        {
            Win.SendMessage(panel.Handle,Win.Hotkey,new IntPtr(Win.ToggleKey),IntPtr.Zero);
            Pump(145);
        }
        static void Session()
        {
            uint original=Win.SetThreadExecutionState(Win.Continuous);
            bool first;
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,Program.SignalName,out first))
            using(var panel=new SwitchPanel(1))
            {
                Assert(first,"no other Screen Off instance");
                panel.DisplayAreas=delegate {return new[]{new Rectangle(23,23,20,20),new Rectangle(47,23,20,20)};};
                OpenOffscreen(panel,signal);
                Assert(panel.Visible && !panel.IsOff && panel.Caption=="Turn display off","starts with one off action");
                panel.Press(); panel.Press(); Pump(120);
                Assert(panel.Visible && panel.IsOff && panel.Caption=="Turn display on","double-click leaves the panel running with an on action");
                Assert(panel.CoverCount==2 && panel.CoversVisible(),"covers both test displays");
                uint state=Win.SetThreadExecutionState(Win.Continuous|Win.SystemRequired|Win.DisplayRequired);
                Assert((state&3)==3,"keeps the PC awake");
                Preview(panel,100);
                Win.SendMessage(panel.Handle,Win.DisplayChange,IntPtr.Zero,IntPtr.Zero);
                Pump(210);
                Assert(panel.CoverCount==2 && panel.CoversVisible(),"monitor change preserves both covers");
                using(var app=Process.Start(new ProcessStartInfo("Screen Off.exe",""){UseShellExecute=false}))
                    Assert(app.WaitForExit(5000) && app.ExitCode==0,"second launch signals the existing panel");
                Pump(350);
                Assert(panel.IsOff && panel.Visible,"reopening leaves the display state unchanged");
                Pump(SystemInformation.DoubleClickTime);
                panel.Press(); Pump(100);
                Assert(!panel.IsOff && panel.CoverCount==0 && panel.Visible && !panel.IsDisposed,"button restores the display and keeps the panel open");
                Assert((Win.SetThreadExecutionState(Win.Continuous)&3)==0,"released keep-awake request");
                for(int i=0;i<3;i++)
                {
                    Hotkey(panel);
                    Assert(panel.IsOff && panel.CoverCount==2,"hotkey turns off both displays");
                    Hotkey(panel);
                    Assert(!panel.IsOff && panel.CoverCount==0 && panel.Visible,"hotkey restores and leaves panel open");
                }
                Hotkey(panel); panel.Close(); Pump(100);
                Assert(panel.IsDisposed && Application.OpenForms.Count==0,"closing the app removes all covers");
                Assert((Win.SetThreadExecutionState(Win.Continuous)&3)==0,"no keep-awake request on exit");
            }
            Win.SetThreadExecutionState(original);
        }
        static void Swatch()
        {
            using(Form test=new Form())
            using(Fullscreen shell=new Fullscreen())
            {
                test.ShowInTaskbar=false; test.FormBorderStyle=FormBorderStyle.None;
                test.StartPosition=FormStartPosition.Manual;
                test.Bounds=new Rectangle(22,22,62,62);
                test.TopMost=true; test.BackColor=Color.FromArgb(92,109,189);
                test.Show(); Pump(120);
                Point point=new Point(50,50);
                Color before=Sample(point);
                Assert(before.ToArgb()==test.BackColor.ToArgb(),"test swatch is visible");
                using(Curtain c=new Curtain(new Rectangle(28,28,46,46),shell))
                {
                    c.Cover(); Pump(150);
                    uint affinity;
                    Assert(c.Visible && c.BackColor==Color.Black && c.Bounds.Contains(point),"black cover spans test area");
                    Assert(GetWindowDisplayAffinity(c.Handle,out affinity) && affinity==0x11,"capture exclusion accepted by Windows");
                    Assert(WindowFromPoint(point)==test.Handle,"mouse input reaches the window underneath");
                    Assert(Sample(point).ToArgb()==before.ToArgb(),"screen copy still sees the original pixel");
                    test.BringToFront(); Pump(80);
                    Assert(c.NeedsRepair(),"detects a topmost window above the cover");
                    c.Raise(); Pump(80);
                    Assert(Win.IsAbove(c.Handle,test.Handle),"puts the cover back above competing windows");
                }
                IntPtr taskbar=Win.FindWindowEx(IntPtr.Zero,IntPtr.Zero,"Shell_TrayWnd",null);
                Win.WindowBounds b;
                if(taskbar!=IntPtr.Zero && Win.GetWindowRect(taskbar,out b) && b.Area.Width>0 && b.Area.Height>0)
                {
                    Rectangle patch=new Rectangle(b.left+b.Area.Width/2-4,b.top+b.Area.Height/2-4,8,8);
                    using(var c=new Curtain(patch,shell))
                    {
                        c.Cover(); Pump(95);
                        if(c.NeedsRepair()) c.Raise();
                        Assert(Win.IsAbove(c.Handle,taskbar),"local black cover is above the Windows taskbar");
                    }
                }
            }
        }
        [STAThread] static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if(args.Length>0) { Swatch(); Session(); }
                else
                {
                    foreach(float scale in new[]{1f,1.25f,1.5f,2f})
                    using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset))
                    using(var form=new SwitchPanel(scale))
                    {
                        OpenOffscreen(form,signal);
                        Preview(form,(int)(scale*100));
                        form.Close();
                    }
                }
                Console.WriteLine("Passed {0} checks",passed); return 0;
            }
            catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
