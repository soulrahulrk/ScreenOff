using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ScreenOff
{
    internal static class Art
    {
        public static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }
        public static GraphicsPath Round(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            float d = r * 2;
            p.AddArc(x,y,d,d,180,90); p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90); p.AddArc(x,y+h-d,d,d,90,90);
            p.CloseFigure();
            return p;
        }
        static void Star(Graphics g, float x, float y, float radius)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                for (int i=0; i<8; i++)
                {
                    double a=i*Math.PI/4;
                    float r = i%2==0 ? radius : radius*.29f;
                    float px=x+r*(float)Math.Cos(a), py=y+r*(float)Math.Sin(a);
                    if (i==0) p.StartFigure();
                    p.AddLine(px,py,px,py);
                }
                p.CloseFigure();
                g.FillPath(Brushes.White,p);
            }
        }
        static void Moon(Graphics g,float x,float y,float r)
        {
            // A luminous crescent with a curved inner edge.
            GraphicsState s=g.Save();
            g.TranslateTransform(x,y); g.ScaleTransform(r,r);
            using (GraphicsPath p=new GraphicsPath())
            using (Brush b=new LinearGradientBrush(new PointF(0,-1),new PointF(0,1),C(0xFFFFFF),C(0xBDDFFC)))
            {
                p.AddArc(-1,-1,2,2,12,242);
                p.AddBezier(-.276f,-.961f,-.52f,-.11f,.18f,.56f,.979f,.208f);
                p.CloseFigure(); g.FillPath(b,p);
            }
            Star(g,.55f,-.5f,.185f);
            g.Restore(s);
        }
        static void Halo(Graphics g, float x, float y, float r, Color tint)
        {
            using(GraphicsPath p=new GraphicsPath())
            {
                p.AddEllipse(x-r,y-r,r*2,r*2);
                using (PathGradientBrush b=new PathGradientBrush(p))
                {
                    b.CenterColor=tint;
                    b.SurroundColors=new Color[]{Color.FromArgb(0,tint)};
                    g.FillPath(b,p);
                }
            }
        }
        static void Ridge(Graphics g,int color,params int[] points)
        {
            Point[] p=new Point[points.Length/2+2];
            for(int i=0;i<points.Length/2;i++) p[i]=new Point(points[i*2],points[i*2+1]);
            p[p.Length-2]=new Point(442,157); p[p.Length-1]=new Point(-2,157);
            using(Brush b=new SolidBrush(C(color))) g.FillPolygon(b,p);
        }
        static void Pine(Graphics g, float x, float y, float h, Brush b)
        {
            for(int j=0;j<4;j++)
            {
                float w=h*(.07f+j*.028f), top=y-h+j*h*.17f;
                g.FillPolygon(b,new PointF[]{new PointF(x,top),new PointF(x-w,top+h*.42f),new PointF(x+w,top+h*.42f)});
            }
            g.FillRectangle(b,x-h*.016f,y-h*.24f,h*.032f,h*.25f);
        }
        // The header is cached, so drawing it never adds work while a screen is blank.
        public static Bitmap Header(int width,int height)
        {
            Bitmap result=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
            using(Bitmap big=new Bitmap(1320,468))
            using(Graphics g=Graphics.FromImage(big))
            {
                g.ScaleTransform(3,3);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(Brush b=new LinearGradientBrush(new Point(225,0),new Point(225,152),C(0x171C40),C(0x787AE1)))
                    g.FillRectangle(b,0,0,440,156);
                Halo(g,344,81,147,Color.FromArgb(180,127,142,255));
                Halo(g,341,58,45,Color.FromArgb(107,197,232,255));
                Random r=new Random(2026);
                for(int i=0;i<92;i++)
                {
                    float x=r.Next(8,439), y=r.Next(4,103);
                    if((x-341)*(x-341)+(y-57)*(y-57)<630 || (x>389 && y<45)) continue;
                    float d=(float)r.NextDouble()*1.2f+.45f;
                    using(Brush star=new SolidBrush(Color.FromArgb(r.Next(80,231),242,244,255)))
                        g.FillEllipse(star,x,y,d,d);
                }
                Star(g,276,32,3.8f); Star(g,388,61,2.6f); Star(g,235,66,2.2f);
                Moon(g,341,55,21);
                Ridge(g,0x535CAD,-2,105,182,112,223,94,245,99,277,79,292,89,307,84,334,101,361,90,380,96,407,74,442,83);
                Ridge(g,0x374584,-2,105,163,101,189,109,215,104,231,108,260,95,287,105,302,101,332,111,373,94,394,88,415,94,442,76);
                Ridge(g,0x242F61,-2,116,147,91,213,117,235,112,263,116,292,109,311,115,343,119,368,111,399,107,428,94,442,91);
                using(Brush water=new LinearGradientBrush(new Point(0,119),new Point(0,155),C(0x576DC0),C(0x151E39)))
                    g.FillRectangle(water,0,119,440,38);
                for(int i=0;i<58;i++)
                {
                    int y=r.Next(119,149),x=341+r.Next(-1-(y-116),y-115);
                    using(Pen p=new Pen(Color.FromArgb(r.Next(45,145),190,212,255),.6f))
                        g.DrawLine(p,x-4,y,x+r.Next(3,13),y);
                }
                using(Brush b=new SolidBrush(C(0x151F40)))
                {
                    for(int x=370;x<444;x+=3) Pine(g,x,125-(x-370)*.25f,(x-370)*.24f+r.Next(2,11),b);
                    for(int x=226;x<305;x+=3) Pine(g,x,126-(305-x)*.13f,(305-x)*.19f+r.Next(1,8),b);
                }
                Ridge(g,0x151F40,-2,100,171,105,247,114,302,123,324,128,303,130,351,142,394,129,368,125,407,117,442,103);
                using(Brush b=new SolidBrush(C(0x0D1428)))
                {
                    for(int x=391;x<446;x+=5) Pine(g,x,136-(x-391)*.31f,r.Next(6,22)+(x-391)*.28f,b);
                    Pine(g,410,136,46,b);
                }
                Ridge(g,0x0D1428,-2,136,142,121,214,128,248,140,313,151,369,142,396,134,442,114);
                using(LinearGradientBrush fade=new LinearGradientBrush(new Point(0,0),new Point(442,0),C(0x10162F),Color.FromArgb(0,16,22,47)))
                {
                    fade.Blend=new Blend { Positions=new[]{0f,.21f,.45f,.70f,1f}, Factors=new[]{.045f,.07f,.46f,1f,1f} };
                    g.FillRectangle(fade,0,0,440,156);
                }
                using(Brush fade=new LinearGradientBrush(new Point(0,123),new Point(0,156),Color.FromArgb(0,14,20,36),C(0x0E1424)))
                    g.FillRectangle(fade,0,123,440,33);
                using(Graphics target=Graphics.FromImage(result))
                {
                    target.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    target.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    target.DrawImage(big,new Rectangle(0,0,width,height));
                }
            }
            return result;
        }
        public static Bitmap IconImage(int size)
        {
            Bitmap result=new Bitmap(size,size,PixelFormat.Format32bppArgb);
            using(Bitmap big=new Bitmap(768,768))
            using(Graphics g=Graphics.FromImage(big))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(3,3);
                using(GraphicsPath tile=Round(7,7,242,242,57))
                using(Brush bg=new LinearGradientBrush(new PointF(54,8),new PointF(198,248),C(0x5968D5),C(0x131939)))
                using(Pen edge=new Pen(C(0x858EF6),4))
                {
                    g.FillPath(bg,tile); g.DrawPath(edge,tile);
                }
                using(GraphicsPath panel=Round(37,52,182,125,16))
                using(Brush bg=new LinearGradientBrush(new PointF(0,50),new PointF(0,180),C(0x1A234B),C(0x6D82EF)))
                using(Pen edge=new Pen(C(0xEFF6FF),size<=24 ? 16 : 12))
                {
                    g.FillPath(bg,panel); g.DrawPath(edge,panel);
                    edge.StartCap=edge.EndCap=LineCap.Round;
                    g.DrawLine(edge,128,180,128,205); g.DrawLine(edge,96,205,160,205);
                }
                Moon(g,128,112,41);
                if(size>24) { Star(g,73,91,6); Star(g,189,126,5); }
                using(Graphics target=Graphics.FromImage(result))
                {
                    target.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    target.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    target.DrawImage(big,new Rectangle(0,0,size,size));
                }
            }
            return result;
        }
    }
}
