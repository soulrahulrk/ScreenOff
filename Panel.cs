using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ScreenOff
{
    internal sealed class ActionButton : Button
    {
        public enum Kind { Power, Minimize, Close }
        private readonly Kind kind;
        private readonly float scale;
        private bool over, down;
        public ActionButton(Kind kind, float scale, string caption)
        {
            this.kind=kind; this.scale=scale;
            BackColor=Art.C(0x0E1424);
            Text=caption; AccessibleName=caption;
            Cursor=Cursors.Hand;
            FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
            UseVisualStyleBackColor=false;
            SetStyle(ControlStyles.Opaque|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
        }
        protected override void OnMouseEnter(EventArgs e) { over=true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over=down=false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down=true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down=false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            float w=Width/scale, h=Height/scale;
            g.ScaleTransform(scale,scale);
            bool focus=Focused && ShowFocusCues;
            if(kind!=Kind.Power)
            {
                g.ResetTransform();
                g.DrawImage(((SwitchPanel)Parent).Header,ClientRectangle,Bounds,GraphicsUnit.Pixel);
                g.ScaleTransform(scale,scale);
                if(over || focus) using(Brush b=new SolidBrush(Color.FromArgb(65,255,255,255))) g.FillEllipse(b,1,1,w-2,h-2);
                using(Pen pen=new Pen(Art.C(0xEEF2FF),1.6f))
                {
                    float x=w/2,y=h/2;
                    if(kind==Kind.Minimize) g.DrawLine(pen,x-5,y+2,x+5,y+2);
                    else { g.DrawLine(pen,x-5,y-5,x+5,y+5); g.DrawLine(pen,x+5,y-5,x-5,y+5); }
                }
                return;
            }
            g.Clear(BackColor);
            bool covered=((SwitchPanel)Parent).IsOff;
            Color fill=Art.C(covered ? (down ? 0x84CBBF : over ? 0xB5F5DF : 0x98EAD3) :
                (down ? 0x969FEA : over ? 0xC2C9FF : 0xACB8FF));
            Color ink=Art.C(0x101938);
            using(GraphicsPath p=Art.Round(1,1,w-2,h-2,12))
            using(Brush b=new SolidBrush(fill))
            using(Pen pen=new Pen(focus ? Color.White : fill,focus ? 2 : 1))
            {
                g.FillPath(b,p); g.DrawPath(pen,p);
            }
            using(Font font=new Font("Segoe UI Semibold",16*scale,FontStyle.Regular,GraphicsUnit.Pixel))
            {
                const TextFormatFlags flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
                int textW=TextRenderer.MeasureText(Text,font,Size.Empty,flags).Width;
                float ix=(w-textW/scale-32)/2;
                float iy=h/2;
                using(Pen pen=new Pen(ink,1.8f))
                {
                    pen.StartCap=pen.EndCap=LineCap.Round; pen.LineJoin=LineJoin.Round;
                    g.DrawArc(pen,ix+2,iy-7.5f,16,16,-53,286);
                    g.DrawLine(pen,ix+10,iy-9,ix+10,iy-.5f);
                }
                g.ResetTransform();
                TextRenderer.DrawText(g,Text,font,new Rectangle((int)Math.Round((ix+32)*scale),0,textW+4,Height),ink,flags);
            }
        }
    }

    internal sealed partial class SwitchPanel : Form
    {
        private const int PanelWidth=440, PanelHeight=280;
        private readonly float scale;
        internal readonly Bitmap Header;
        private readonly ActionButton power;

        private int D(float value) { return (int)Math.Round(value*scale); }
        private ActionButton AddButton(ActionButton.Kind k,string label,int x,int y,int w,int h,int index, EventHandler click)
        {
            ActionButton b=new ActionButton(k,scale,label);
            b.SetBounds(D(x),D(y),D(w),D(h)); b.TabIndex=index;
            Controls.Add(b); b.Click+=click;
            return b;
        }
        internal SwitchPanel(float dpiScale)
        {
            scale=dpiScale;
            AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.None;
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(D(PanelWidth),D(PanelHeight));
            Text="Screen Off";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor=Art.C(0x0E1424);
            DoubleBuffered=true; KeyPreview=true;
            using(GraphicsPath p=Art.Round(0,0,Width,Height,D(17))) Region=new Region(p);
            Header=Art.Header(Width,D(156));
            power=AddButton(ActionButton.Kind.Power,"Turn display off",25,157,390,57,0,delegate { ToggleFromButton(); });
            AddButton(ActionButton.Kind.Minimize,"Minimize",358,10,34,34,1,
                delegate { WindowState=FormWindowState.Minimized; });
            AddButton(ActionButton.Kind.Close,"Close",394,10,34,34,2,delegate { Close(); });
            AccessibleDescription="Toggle the local display with Control Alt P. Remote input stays active.";
            SetStatus();
            FormClosed+=delegate { CleanUp(); };
        }
        private void SetStatus()
        {
            string action=IsOff ? "Turn display on" : "Turn display off";
            power.Text=power.AccessibleName=action;
            power.AccessibleDescription="Ctrl + Alt + P";
            Text=IsOff ? "Screen Off  •  Display off" : "Screen Off  •  Display on";
            Invalidate(true);
        }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp=base.CreateParams; cp.ClassStyle|=0x20000; return cp; }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if(e.Button==MouseButtons.Left && e.Y<D(156))
            {
                Win.ReleaseCapture();
                Win.SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);
            }
            base.OnMouseDown(e);
        }
        private void LabelAt(Graphics g,string text,float x,float y,float size,int color,bool strong)
        {
            using(Font f=new Font(strong ? "Segoe UI Semibold" : "Segoe UI",size*scale,FontStyle.Regular,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,text,f,new Point(D(x),D(y)),Art.C(color),TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
        }
        private void KeyCap(Graphics g,int x,int width,string key)
        {
            using(GraphicsPath shape=Art.Round(D(x),D(233),D(width),D(24),D(5)))
            using(Brush b=new SolidBrush(Art.C(0x1C263D)))
            using(Pen p=new Pen(Art.C(0x3A4662),scale))
            {
                g.FillPath(b,shape); g.DrawPath(p,shape);
            }
            using(Font f=new Font("Segoe UI Semibold",12*scale,FontStyle.Regular,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,key,f,new Rectangle(D(x),D(233),D(width),D(24)),Art.C(0xE3E8FF),
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawImageUnscaled(Header,0,0);
            LabelAt(g,IsOff ? "Display off" : "Display on",26,41,31,0xFFFFFF,true);
            LabelAt(g,IsOff ? "Your PC is still awake." : "Your PC will stay awake.",28,89,15,0xD4DCFB,false);
            if(shortcut)
            {
                LabelAt(g,"Toggle with",108,235,14,0xC1CAE2,false);
                KeyCap(g,193,39,"Ctrl"); LabelAt(g,"+",238,235,13,0x93A1BF,false);
                KeyCap(g,254,34,"Alt"); LabelAt(g,"+",294,235,13,0x93A1BF,false);
                KeyCap(g,310,25,"P");
            }
            else LabelAt(g,"Ctrl + Alt + P is in use by another app.",93,235,14,0xFFD6AC,false);
            using(GraphicsPath p=Art.Round(.5f,.5f,Width-1,Height-1,D(17)))
            using(Pen border=new Pen(Art.C(0x394569),scale)) g.DrawPath(border,p);
            base.OnPaint(e);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing) { CleanUp(); if(Header!=null) Header.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
