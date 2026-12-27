using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ScreenOff
{
    internal sealed partial class SwitchPanel
    {
        internal void SimulateWake(bool input)
        {
            if(mode==Mode.Ready)
            {
                KeepAwake(false);
                mode=Mode.ScreenOff;
                inputTime=100;
                CoverDisplays();
            }
            CheckDisplay(input ? 101U : 100U);
        }
        internal void ClickForTest(bool usePrivacy)
        {
            if(usePrivacy) privacy.PerformClick();
            else power.PerformClick();
        }
        internal int CoverCount { get { return covers.Count; } }
    }
    internal static class Checks
    {
        [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr w,out uint affinity);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
        static int passed;
        static void Assert(bool condition,string message)
        {
            if(!condition) throw new Exception("FAIL  "+message);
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
        static void TestSession(bool hotkey)
        {
            uint original=Win.SetThreadExecutionState(Win.Continuous);
            Assert(original!=0,"can read current thread's power request");
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,Program.SignalName))
            using(var panel=new SwitchPanel(1))
            {
                panel.DisplayAreas=delegate { return new[]{new Rectangle(23,23,24,24),new Rectangle(48,23,24,24)}; };
                if(hotkey)
                {
                    panel.StartPosition=FormStartPosition.Manual;
                    panel.ShowInTaskbar=false;
                    panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-100,0);
                    panel.Start(signal,"");
                    Assert(panel.Visible,"normal launch opens the control panel");
                    panel.ClickForTest(true);
                }
                else panel.Start(signal,"--privacy");
                Pump(160);
                Assert(!panel.Visible && panel.CoverCount==2,"privacy uses two test displays with the controller hidden");
                uint state=Win.SetThreadExecutionState(Win.Continuous|Win.SystemRequired|Win.DisplayRequired);
                Assert((state&3)==3,"idle sleep and display timeout inhibited during privacy");
                Win.SendMessage(panel.Handle,Win.DisplayChange,IntPtr.Zero,IntPtr.Zero);
                Pump(390);
                Assert(panel.CoverCount==2,"display change replaces both test covers");
                if(hotkey) Win.SendMessage(panel.Handle,Win.Hotkey,new IntPtr(Win.PrivacyKey),IntPtr.Zero);
                else
                    using(var app=Process.Start(new ProcessStartInfo("Screen Off.exe",""){UseShellExecute=false}))
                        Assert(app.WaitForExit(3000) && app.ExitCode==0,"desktop relaunch signals the running app");
                Pump(550);
                Assert(panel.IsDisposed && Application.OpenForms.Count==0,(hotkey?"hotkey message":"relaunch")+" removed covers and closed the session");
                Assert((Win.SetThreadExecutionState(Win.Continuous)&3)==0,"keep-awake flags released");
            }
            Win.SetThreadExecutionState(original);
        }
        static void TestCurtain()
        {
            // A small test swatch covers only a patch owned by this process.
            using(Form test=new Form())
            {
                test.ShowInTaskbar=false; test.FormBorderStyle=FormBorderStyle.None;
                test.StartPosition=FormStartPosition.Manual;
                test.Bounds=new Rectangle(22,22,60,60);
                test.TopMost=true; test.BackColor=Color.FromArgb(92,109,189);
                test.Show(); Pump(120);
                Point point=new Point(50,50);
                Color before=Sample(point);
                Assert(before.ToArgb()==test.BackColor.ToArgb(),"test swatch is visible");
                using(Curtain c=new Curtain(new Rectangle(28,28,46,46)))
                {
                    c.Cover(); Pump(160);
                    uint affinity;
                    Assert(c.Visible && c.BackColor==Color.Black && c.Bounds.Contains(point),"black overlay covers test area");
                    Assert(GetWindowDisplayAffinity(c.Handle,out affinity) && affinity==0x11,"capture exclusion accepted by Windows");
                    Assert(WindowFromPoint(point)==test.Handle,"mouse hit test reaches window underneath");
                    Color after=Sample(point);
                    Console.WriteLine("GDI capture before {0} during {1}",before,after);
                    Assert(after.ToArgb()==before.ToArgb(),"Win32 screen copy still sees the original pixel");
                }
            }
            using(var panel=new SwitchPanel(1))
            {
                panel.DisplayAreas=delegate { return new[]{new Rectangle(23,23,20,20)}; };
                IntPtr owned=panel.Handle;
                panel.SimulateWake(false);
                Assert(!panel.IsDisposed && Application.OpenForms.Count==1,"spontaneous wake keeps the black cover");
                panel.SimulateWake(true);
                Assert(panel.IsDisposed && Application.OpenForms.Count==0,"new user input dismisses the power fallback");
                Assert((Win.SetThreadExecutionState(Win.Continuous)&3)==0,"power fallback releases idle request");
            }
        }
        [STAThread] static int Main(string[] args)
        {
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if(args.Length==1 && args[0]=="swatch") { TestCurtain(); TestSession(true); TestSession(false); return 0; }
                foreach(float scale in new[]{1f,1.25f,1.5f,2f})
                using(var form=new SwitchPanel(scale))
                using(var target=new Bitmap(form.Width,form.Height))
                {
                    form.StartPosition=FormStartPosition.Manual;
                    form.ShowInTaskbar=false;
                    form.Location=new Point(SystemInformation.VirtualScreen.Left-form.Width-100,0);
                    form.Show();
                    Pump(25);
                    foreach(Control c in form.Controls)
                        Assert(form.ClientRectangle.Contains(c.Bounds),"button fits at "+scale+"x  "+c.Text);
                    form.DrawToBitmap(target,form.ClientRectangle);
                    target.Save("preview-"+(int)(scale*100)+".png",ImageFormat.Png);
                }
                using(Bitmap image=Art.IconImage(96)) image.Save("icon.png",ImageFormat.Png);
                using(var cancel=new EventWaitHandle(false,EventResetMode.AutoReset))
                using(var panel=new SwitchPanel(1))
                {
                    IntPtr h=panel.Handle;
                    bool registered=Win.RegisterHotKey(h,Win.PrivacyKey,0x4003,(uint)Keys.P);
                    if(registered) Win.UnregisterHotKey(h,Win.PrivacyKey);
                    Assert(registered,"Ctrl + Alt + P available and released");
                    Guid id=Win.ConsoleDisplay;
                    IntPtr notification=Win.RegisterPowerSettingNotification(h,ref id,0);
                    Assert(notification!=IntPtr.Zero && Win.UnregisterPowerSettingNotification(notification),"power notifications work");
                    panel.StartPosition=FormStartPosition.Manual;
                    panel.ShowInTaskbar=false;
                    panel.Location=new Point(SystemInformation.VirtualScreen.Left-panel.Width-100,0);
                    panel.Start(cancel,"");
                    panel.ClickForTest(false);
                    cancel.Set(); Pump(460);
                    Assert(panel.IsDisposed,"relaunch cancels pending power off");
                }
                using(var app=Process.Start(new ProcessStartInfo("Screen Off.exe","--wake"){UseShellExecute=false}))
                    Assert(app.WaitForExit(3500) && app.ExitCode==0,"wake with no active session exits cleanly");
                using(var app=Process.Start(new ProcessStartInfo("Screen Off.exe","--invalid"){UseShellExecute=false}))
                    Assert(app.WaitForExit(3500) && app.ExitCode==2,"unknown option is rejected");
                Console.WriteLine("Passed {0} checks",passed); return 0;
            }
            catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
