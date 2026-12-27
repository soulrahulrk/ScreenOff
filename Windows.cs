using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScreenOff
{
    internal static class Win
    {
        internal const uint Continuous=0x80000000, SystemRequired=1, DisplayRequired=2;
        internal const int PowerBroadcast=0x218, PowerChanged=0x8013, Hotkey=0x312, DisplayChange=0x7e;
        internal const int PrivacyKey=0x534F;
        internal static readonly Guid ConsoleDisplay=new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        [DllImport("kernel32.dll")] internal static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr SendMessage(IntPtr window,int msg,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window,int id);
        [DllImport("user32.dll",SetLastError=true)] internal static extern IntPtr RegisterPowerSettingNotification(IntPtr window,ref Guid setting,int flags);
        [DllImport("user32.dll")] internal static extern bool UnregisterPowerSettingNotification(IntPtr token);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetLayeredWindowAttributes(IntPtr handle,uint key,byte alpha,uint flags);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetWindowDisplayAffinity(IntPtr handle,uint flags);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput info);
        [StructLayout(LayoutKind.Sequential)] private struct LastInput { public uint size,time; }
        internal static uint LastInputTime()
        {
            LastInput info=new LastInput { size=8 };
            return GetLastInputInfo(ref info) ? info.time : 0;
        }
        internal static void Monitor(IntPtr target,bool on)
        {
            // Have the default window procedure handle SC_MONITORPOWER once, locally.
            if(on) SetThreadExecutionState(DisplayRequired);
            SendMessage(target,0x0112,new IntPtr(0xF170),new IntPtr(on ? -1 : 2));
        }
        internal static int DisplayValue(Message m)
        {
            if(m.Msg!=PowerBroadcast || m.WParam.ToInt64()!=PowerChanged || m.LParam==IntPtr.Zero) return -1;
            Guid id=(Guid)Marshal.PtrToStructure(m.LParam,typeof(Guid));
            if(id!=ConsoleDisplay || Marshal.ReadInt32(m.LParam,16)!=4) return -1;
            return Marshal.ReadInt32(m.LParam,20);
        }
    }

    // Adapted from FaQxD233/ScreenOff's OverlayForm. See the embedded MIT license.
    internal sealed class Curtain : Form
    {
        private readonly Rectangle area;
        public Curtain(Rectangle bounds)
        {
            area=bounds; StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None;
            Bounds=area; BackColor=Color.Black; ShowInTaskbar=false;
            Text="Screen Off privacy mode";
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp=base.CreateParams;
                // Topmost, tool window, no activation, layered and click-through.
                cp.ExStyle|=0x8|0x80|0x08000000|0x00080000|0x20;
                return cp;
            }
        }
        internal void Cover()
        {
            IntPtr h=Handle;
            if(!Win.SetLayeredWindowAttributes(h,0,255,2)) throw new Win32Exception();
            // Keep the black window out of supported capture APIs. Other capture
            // methods may still show black. No capture or remote service runs here.
            if(!Win.SetWindowDisplayAffinity(h,0x11))
                throw new InvalidOperationException("Windows could not exclude the black screen from capture. Try Turn display off instead.");
            Show();
            if(!Win.SetWindowPos(h,new IntPtr(-1),area.Left,area.Top,area.Width,area.Height,0x10))
                throw new Win32Exception();
        }
        internal void StayOnTop()
        {
            Win.SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
        }
    }
}
