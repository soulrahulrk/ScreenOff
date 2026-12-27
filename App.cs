using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Timer=System.Windows.Forms.Timer;

[assembly: AssemblyTitle("Screen Off")]
[assembly: AssemblyProduct("Screen Off")]
[assembly: AssemblyDescription("Toggle a local black screen while your PC remains awake.")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace ScreenOff
{
    internal static class Program
    {
        internal const string SignalName=@"Local\ScreenOff.Toggle.35b8d5bf-81cc-448c-a7ca-857067a179c9";
        [STAThread]
        static int Main()
        {
            try
            {
                bool first;
                using(var showPanel=new EventWaitHandle(false,EventResetMode.AutoReset,SignalName,out first))
                {
                    if(!first) { showPanel.Set(); return 0; }
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    float dpi;
                    using(Graphics g=Graphics.FromHwnd(IntPtr.Zero)) dpi=g.DpiX/96f;
                    using(var panel=new SwitchPanel(dpi))
                    {
                        panel.Start(showPanel);
                        Application.Run(panel);
                    }
                }
                return 0;
            }
            catch(Exception error)
            {
                MessageBox.Show(error.Message,"Screen Off",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return 1;
            }
        }
    }

    internal sealed partial class SwitchPanel
    {
        private EventWaitHandle showSignal;
        private readonly Timer pulse=new Timer();
        private readonly Stopwatch sinceClick=new Stopwatch();
        private List<Curtain> covers=new List<Curtain>();
        private Fullscreen shell;
        private bool shortcut, request, displayChanged, finished, busy;
        internal bool IsOff { get; private set; }

        internal void Start(EventWaitHandle show)
        {
            showSignal=show;
            shortcut=Win.RegisterHotKey(Handle,Win.ToggleKey,0x4003,(uint)Keys.P);
            SetStatus();
            pulse.Interval=260; pulse.Tick+=Tick; pulse.Start();
        }
        private void ToggleFromButton()
        {
            // Do not undo the first click when someone double-clicks the button.
            if(sinceClick.IsRunning && sinceClick.ElapsedMilliseconds<SystemInformation.DoubleClickTime) return;
            sinceClick.Restart();
            Toggle();
        }
        private void Toggle()
        {
            if(busy || finished) return;
            busy=true;
            try
            {
                if(IsOff) Uncover();
                else
                {
                    if(!shortcut) shortcut=Win.RegisterHotKey(Handle,Win.ToggleKey,0x4003,(uint)Keys.P);
                    if(!shortcut) throw new InvalidOperationException("Another app is using Ctrl + Alt + P. Free the shortcut and try again. Your display is still on.");
                    if(Win.SetThreadExecutionState(Win.Continuous|Win.SystemRequired|Win.DisplayRequired)==0)
                        throw new InvalidOperationException("Windows could not keep the PC awake.");
                    request=true;
                    shell=new Fullscreen();
                    shell.Mark(Handle,true);
                    CoverDisplays();
                    IsOff=true;
                    pulse.Interval=75;
                }
                SetStatus();
            }
            catch(Exception error) { Recover(error); }
            finally { busy=false; }
        }
        private void Uncover()
        {
            IsOff=false;
            if(!finished) pulse.Interval=260;
            foreach(Curtain c in covers) c.Dispose();
            covers.Clear();
            if(shell!=null)
            {
                if(IsHandleCreated) shell.Mark(Handle,false);
                shell.Dispose(); shell=null;
            }
            if(request) { Win.SetThreadExecutionState(Win.Continuous); request=false; }
        }
        internal Func<IEnumerable<Rectangle>> DisplayAreas=AllDisplays;
        private static IEnumerable<Rectangle> AllDisplays()
        {
            foreach(Screen screen in Screen.AllScreens) yield return screen.Bounds;
        }
        private void CoverDisplays()
        {
            displayChanged=false;
            List<Curtain> fresh=new List<Curtain>();
            try
            {
                foreach(Rectangle bounds in DisplayAreas())
                {
                    Curtain c=new Curtain(bounds,shell);
                    fresh.Add(c); c.Cover();
                }
                if(fresh.Count==0) throw new InvalidOperationException("Windows could not find a display.");
            }
            catch { foreach(Curtain c in fresh) c.Dispose(); throw; }
            foreach(Curtain c in covers) c.Dispose();
            covers=fresh;
        }
        private void Tick(object sender,EventArgs e)
        {
            if(finished || busy) return;
            if(showSignal.WaitOne(0))
            {
                if(WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
                Show(); Activate();
            }
            if(!IsOff) return;
            try
            {
                if(displayChanged) CoverDisplays();
                foreach(Curtain c in covers)
                    if(c.NeedsRepair()) c.Raise();
            }
            catch(Exception error) { Recover(error); }
        }
        protected override void WndProc(ref Message m)
        {
            if(!finished && m.Msg==Win.Hotkey && m.WParam.ToInt64()==Win.ToggleKey && shortcut)
            {
                BeginInvoke(new Action(Toggle));
                return;
            }
            if(m.Msg==Win.DisplayChange && IsOff) displayChanged=true;
            base.WndProc(ref m);
        }
        private void Recover(Exception error)
        {
            Uncover(); SetStatus();
            MessageBox.Show(this,error.Message,"Screen Off",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        private void CleanUp()
        {
            if(finished) return;
            finished=true;
            pulse.Dispose();
            Uncover();
            if(shortcut && IsHandleCreated) Win.UnregisterHotKey(Handle,Win.ToggleKey);
            shortcut=false;
        }
    }
}
