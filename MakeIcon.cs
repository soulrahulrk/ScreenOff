using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace ScreenOff
{
    static class MakeIcon
    {
        static void Main()
        {
            int[] sizes={16,20,24,32,40,48,64,128,256};
            byte[][] images=new byte[sizes.Length][];
            using(BinaryWriter output=new BinaryWriter(File.Create("ScreenOff.ico")))
            {
                output.Write((short)0); output.Write((short)1); output.Write((short)sizes.Length);
                int offset=6+16*sizes.Length;
                for(int i=0;i<sizes.Length;i++)
                {
                    int size=sizes[i];
                    using(Bitmap image=Art.IconImage(size))
                    using(MemoryStream data=new MemoryStream())
                    using(BinaryWriter b=new BinaryWriter(data))
                    {
                        if(size>=64) image.Save(data,ImageFormat.Png);
                        else
                        {
                            b.Write(40); b.Write(size); b.Write(2*size);
                            b.Write((short)1); b.Write((short)32);
                            b.Write(0); b.Write(size*size*4);
                            b.Write(new byte[16]);
                            for(int y=size-1;y>=0;y--)
                                for(int x=0;x<size;x++) b.Write(image.GetPixel(x,y).ToArgb());
                            b.Write(new byte[((size+31)/32)*4*size]);
                        }
                        images[i]=data.ToArray();
                    }
                    output.Write((byte)size); output.Write((byte)size); output.Write((short)0);
                    output.Write((short)1); output.Write((short)32);
                    output.Write(images[i].Length); output.Write(offset);
                    offset+=images[i].Length;
                }
                foreach(byte[] image in images) output.Write(image);
            }
        }
    }
}
