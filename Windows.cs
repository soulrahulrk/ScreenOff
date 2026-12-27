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
        internal const int Hotkey=0x312, DisplayChange=0x7e, ToggleKey=0x534F;
        [DllImport("kernel32.dll")] internal static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr SendMessage(IntPtr window,int msg,IntPtr w,IntPtr l);
        [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr window,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr window,int id);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetLayeredWindowAttributes(IntPtr handle,uint key,byte alpha,uint flags);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetWindowDisplayAffinity(IntPtr handle,uint flags);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h,uint command);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string type,string title);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out WindowBounds bounds);
        [StructLayout(LayoutKind.Sequential)] internal struct WindowBounds
        {
            public int left,top,right,bottom;
            public Rectangle Area { get { return Rectangle.FromLTRB(left,top,right,bottom); } }
        }
        internal static bool IsAbove(IntPtr a,IntPtr b)
        {
            IntPtr next=b;
            for(int i=0;i<1024;i++)
            {
                next=GetWindow(next,3); // GW_HWNDPREV
                if(next==IntPtr.Zero) break;
                if(next==a) return true;
            }
            return false;
        }
    }

    // Mark the controller and the black windows as full-screen for the Windows
    // shell. This leaves Explorer's visibility and auto-hide preferences intact.
    [ComImport,Guid("602D4995-B13A-429B-A66E-1935E44F4317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ITaskbarList2
    {
        void HrInit();
        void AddTab(IntPtr h);
        void DeleteTab(IntPtr h);
        void ActivateTab(IntPtr h);
        void SetActiveAlt(IntPtr h);
        void MarkFullscreenWindow(IntPtr h,[MarshalAs(UnmanagedType.Bool)] bool full);
    }
    internal sealed class Fullscreen : IDisposable
    {
        private ITaskbarList2 api;
        internal Fullscreen()
        {
            try
            {
                Type taskbar=Type.GetTypeFromCLSID(new Guid("56FDF344-FD6D-11D0-958A-006097C9A090"));
                api=(ITaskbarList2)Activator.CreateInstance(taskbar);
                api.HrInit();
            }
            catch(COMException) { Dispose(); }
        }
        internal void Mark(IntPtr h,bool full)
        {
            if(api==null || h==IntPtr.Zero) return;
            try { api.MarkFullscreenWindow(h,full); }
            catch(COMException) { } // Explorer can be restarting.
        }
        public void Dispose()
        {
            if(api!=null) { Marshal.ReleaseComObject(api); api=null; }
        }
    }

    // Adapted from FaQxD233/ScreenOff's OverlayForm. See the embedded MIT license.
    internal sealed class Curtain : Form
    {
        private readonly Rectangle area;
        private readonly Fullscreen shell;
        private bool marked;
        internal Curtain(Rectangle bounds,Fullscreen shell)
        {
            area=bounds; this.shell=shell;
            AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.Manual;
            BackColor=Color.Black; ShowInTaskbar=false; TopMost=true;
            Bounds=area; Text="Screen Off cover";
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
            if(!Win.SetWindowDisplayAffinity(h,0x11))
                throw new InvalidOperationException("Windows could not exclude the cover from screen capture. The display is still on.");
            Show();
            shell.Mark(h,true); marked=true;
            Raise();
        }
        internal void Raise()
        {
            // Always cover the full monitor, including the taskbar, and preserve
            // input focus in the remote user's foreground app.
            const uint flags=0x10|0x40|0x200; // NOACTIVATE | SHOWWINDOW | NOOWNERZORDER
            if(!Win.SetWindowPos(Handle,new IntPtr(-1),area.Left,area.Top,area.Width,area.Height,flags))
                throw new Win32Exception();
        }
        internal bool NeedsRepair()
        {
            IntPtr h=Handle;
            Win.WindowBounds bounds;
            if(!Win.IsWindowVisible(h) || !Win.GetWindowRect(h,out bounds) || bounds.Area!=area) return true;
            // Check only real, visible windows above this cover, including Explorer.
            for(int i=0;i<128;i++)
            {
                h=Win.GetWindow(h,3);
                if(h==IntPtr.Zero) break;
                if(Win.IsWindowVisible(h) && !Win.IsIconic(h) && Win.GetWindowRect(h,out bounds)
                    && area.IntersectsWith(bounds.Area)) return true;
            }
            return false;
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing && marked && IsHandleCreated) { shell.Mark(Handle,false); marked=false; }
            base.Dispose(disposing);
        }
    }
}
