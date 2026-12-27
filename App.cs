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
[assembly: AssemblyDescription("Black out your local display or turn off the monitor while your PC stays awake.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace ScreenOff
{
    internal static class Program
    {
        internal const string SignalName=@"Local\ScreenOff.Privacy.6581498c-56ee-4252-b4b3-f6817e278e5c";
        [STAThread]
        static int Main(string[] args)
        {
            string command=args.Length>0 ? args[0].ToLowerInvariant() : "";
            if(args.Length>1 || (command!="" && command!="--off" && command!="--wake" && command!="--privacy")) return 2;
            try
            {
                bool first;
                using(var restore=new EventWaitHandle(false,EventResetMode.AutoReset,SignalName,out first))
                {
                    if(!first) { restore.Set(); return 0; }
                    if(command=="--wake") return 0;
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    float dpi;
                    using(Graphics g=Graphics.FromHwnd(IntPtr.Zero)) dpi=g.DpiX/96f;
                    using(var panel=new SwitchPanel(dpi))
                    using(var context=new ApplicationContext(panel))
                    {
                        panel.Start(restore,command);
                        Application.Run(context);
                        return panel.ExitCode;
                    }
                }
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
        enum Mode { Ready, Privacy, Delay, ScreenOff, Closing }
        private Mode mode;
        private EventWaitHandle restore;
        private readonly Timer pulse=new Timer();
        private readonly Stopwatch elapsed=new Stopwatch();
        private List<Curtain> covers=new List<Curtain>();
        private IntPtr shortcutWindow, displayNotification;
        private NotifyIcon tray;
        private bool dark, request, displayChanged, finished;
        private long lastTop;
        private uint inputTime;
        internal int ExitCode { get; private set; }

        internal void Start(EventWaitHandle signal,string command)
        {
            restore=signal;
            pulse.Interval=200; pulse.Tick+=Tick; pulse.Start();
            IntPtr h=Handle;
            if(command=="") Show();
            else if(command=="--off") SchedulePowerOff();
            else BeginInvoke(new Action(BeginPrivacy));
        }

        private void KeepAwake(bool withDisplay)
        {
            uint flags=Win.Continuous|Win.SystemRequired;
            if(withDisplay) flags|=Win.DisplayRequired;
            if(Win.SetThreadExecutionState(flags)==0)
                throw new InvalidOperationException("Windows could not keep the PC awake.");
            request=true;
        }
        private void BeginPrivacy()
        {
            if(mode!=Mode.Ready) return;
            try
            {
                // Ctrl + Alt + P, no auto-repeat. Never start without a way back.
                if(!Win.RegisterHotKey(Handle,Win.PrivacyKey,0x4003,(uint)Keys.P))
                    throw new InvalidOperationException("Ctrl + Alt + P is already in use. Free that shortcut before starting privacy mode.");
                shortcutWindow=Handle;
                KeepAwake(true);
                mode=Mode.Privacy;
                tray=new NotifyIcon { Icon=Icon,Text="Screen Off  •  Click to restore or press Ctrl + Alt + P" };
                tray.MouseClick+=delegate { Finish(); };
                tray.Visible=true;
                Hide();
                CoverDisplays();
                pulse.Interval=350;
            }
            catch(Exception error) { Fail(error); }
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
                    Curtain c=new Curtain(bounds);
                    fresh.Add(c); c.Cover();
                }
                if(fresh.Count==0) throw new InvalidOperationException("Windows could not find a display.");
            }
            catch { foreach(Curtain c in fresh) c.Dispose(); throw; }
            foreach(Curtain c in covers) c.Dispose();
            covers=fresh;
        }
        private void SchedulePowerOff()
        {
            if(mode!=Mode.Ready) return;
            mode=Mode.Delay;
            Guid id=Win.ConsoleDisplay;
            displayNotification=Win.RegisterPowerSettingNotification(Handle,ref id,0);
            power.Text="Turning off…  Esc to cancel";
            privacy.Enabled=power.Enabled=false;
            dismiss.Focus();
            elapsed.Restart();
        }
        private void TurnOff()
        {
            try
            {
                Hide();
                KeepAwake(false);
                mode=Mode.ScreenOff;
                // Some power plans and other apps relight the panel immediately.
                // Lay down a black cover before changing power to avoid a visible flash.
                // Only use the cover if we can detect the user's next input.
                inputTime=Win.LastInputTime();
                if(inputTime!=0)
                {
                    try { CoverDisplays(); }
                    catch(InvalidOperationException) { } // Native power is still available.
                    catch(System.ComponentModel.Win32Exception) { }
                }
                inputTime=Win.LastInputTime();
                if(inputTime==0 && covers.Count>0) { Finish(); return; }
                elapsed.Restart(); pulse.Interval=130;
                Win.Monitor(Handle,false);
            }
            catch(Exception error) { Fail(error); }
        }
        private void CheckDisplay(uint lastInput)
        {
            // A wake notification alone is not evidence of mouse or keyboard input.
            // Only request a timestamp. Do not intercept keys or mouse events.
            if(lastInput!=inputTime) { Finish(); return; }
            if(covers.Count==0 || dark) return;
            if(displayChanged || elapsed.ElapsedMilliseconds-lastTop>400)
            {
                lastTop=elapsed.ElapsedMilliseconds;
                try
                {
                    if(displayChanged) CoverDisplays();
                    else foreach(Curtain c in covers) c.StayOnTop();
                }
                catch(Exception error) { Fail(error); }
            }
        }
        private void Tick(object sender,EventArgs e)
        {
            if(mode==Mode.Closing) return;
            if(restore.WaitOne(0))
            {
                if(mode==Mode.Ready)
                {
                    if(WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
                    Activate();
                }
                else
                {
                    if(mode==Mode.ScreenOff) Win.Monitor(Handle,true);
                    Finish();
                }
                return;
            }
            switch(mode)
            {
                case Mode.Delay:
                    // Let the launching click or keystroke finish before sending the power command.
                    if(elapsed.ElapsedMilliseconds>=1100) TurnOff();
                    break;
                case Mode.ScreenOff:
                    CheckDisplay(Win.LastInputTime());
                    break;
                case Mode.Privacy:
                    try
                    {
                        if(displayChanged) CoverDisplays();
                        else foreach(Curtain c in covers) c.StayOnTop();
                    }
                    catch(Exception error) { Fail(error); }
                    break;
            }
        }
        protected override void WndProc(ref Message m)
        {
            if(!finished && m.Msg==Win.Hotkey && m.WParam.ToInt64()==Win.PrivacyKey && mode==Mode.Privacy)
            {
                BeginInvoke(new Action(Finish));
                return;
            }
            if(m.Msg==Win.DisplayChange && (mode==Mode.Privacy || mode==Mode.ScreenOff)) displayChanged=true;
            if(m.Msg==Win.PowerBroadcast && mode==Mode.ScreenOff)
            {
                int state=Win.DisplayValue(m);
                if(state==0) { dark=true; pulse.Interval=700; }
                if(state==1 && dark)
                {
                    dark=false; pulse.Interval=130;
                    if(covers.Count==0) BeginInvoke(new Action(Finish));
                    else BeginInvoke(new Action(delegate {
                        if(!finished) CheckDisplay(Win.LastInputTime());
                    }));
                }
            }
            base.WndProc(ref m);
        }
        private void Fail(Exception error)
        {
            ExitCode=1;
            CleanUp();
            MessageBox.Show(error.Message,"Screen Off",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            Close();
        }
        private void Finish() { if(!finished) Close(); }
        private void CleanUp()
        {
            if(finished) return;
            finished=true; mode=Mode.Closing;
            pulse.Dispose();
            foreach(Curtain c in covers) c.Dispose();
            covers.Clear();
            if(tray!=null) { tray.Visible=false; tray.Dispose(); }
            if(shortcutWindow!=IntPtr.Zero) Win.UnregisterHotKey(shortcutWindow,Win.PrivacyKey);
            if(displayNotification!=IntPtr.Zero) Win.UnregisterPowerSettingNotification(displayNotification);
            if(request) Win.SetThreadExecutionState(Win.Continuous);
        }
    }
}
