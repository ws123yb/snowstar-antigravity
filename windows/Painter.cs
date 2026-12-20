using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.IO;

namespace Snowstar {
    public class Painter : IDisposable {
        internal Atlas Current;
        internal void Select(int index,string path) {
            if(index>0 && !Atlas.Verified(index,Atlas.FileFor(index)))throw new InvalidDataException("请重新获取该角色包。");
            var next=index==0?null:Atlas.Load(index<0?path:Atlas.FileFor(index));
            if(Current!=null)Current.Dispose();
            Current=next;
        }
        public void Dispose() {
            if(Current!=null)Current.Dispose();
            foreach(var p in poses)p.Dispose();
            star.Dispose();
        }
        private readonly Bitmap[] poses=new Bitmap[12];
        private readonly Bitmap star;
        private readonly int[] x={154,391,638,153,384,638,146,389,643,148,386,640};
        private readonly int[] y={237,237,237,496,497,486,219,219,217,475,459,475};

        private static Bitmap Read(string resource) {
            using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            using(var source=new Bitmap(stream)) return new Bitmap(source);
        }
        // Layered windows give all fully transparent pixels back to the host.
        // Clear stray near-transparent pixels from the exported art.
        private static void Clean(Bitmap bmp) {
            var bits=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            try {
                var data=new int[bmp.Width*bmp.Height];
                Marshal.Copy(bits.Scan0,data,0,data.Length);
                for(int i=0;i<data.Length;i++) if((uint)data[i]>>24 < 32) data[i]=0;
                Marshal.Copy(data,0,bits.Scan0,data.Length);
            } finally {bmp.UnlockBits(bits);}
        }
        public Painter() {
            star=Read("star.png");
            using(var walk=Read("walk.png"))
            using(var run=Read("cat.png")) {
                Clean(walk); Clean(run);
                for(int i=0;i<12;i++) {
                    int n=i%6, left=n%3*256, top=n<3?0:(i<6?256:230);
                    var rect=new Rectangle(left,top,256,(i<6?256:(n<3?230:282)));
                    poses[i]=(i<6?walk:run).Clone(rect,PixelFormat.Format32bppPArgb);
                    x[i]-=left; y[i]-=top;
                }
            }
        }
        public static Bitmap Snow(int width,int depth) {
            var bmp=new Bitmap(width,depth,PixelFormat.Format32bppPArgb);
            var random=new Random(71);
            using(var g=Graphics.FromImage(bmp)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                var pts=new PointF[width/5+2];
                for(int i=0;i<pts.Length-1;i++) pts[i]=new PointF(i*5,(float)(depth*(.24+.08*Math.Cos(i*.54)+random.NextDouble()*.23)));
                pts[pts.Length-1]=new PointF(width,depth-1);
                pts[0]=new PointF(0,depth-1);
                using(var tint=new LinearGradientBrush(new Rectangle(0,0,width,depth),Color.White,Color.FromArgb(212,189,216,255),90f))
                    g.FillPolygon(tint,pts);
            }
            return bmp;
        }

        public static RectangleF StarBounds(Motion m, double now, float h, float cx, float floor) {
            float size=h*.31f;
            return new RectangleF(cx+(float)m.StarX*h-size/2,floor-h*(float)(.34+.065*Math.Sin(now*3.2))-size/2,size,size);
        }
        private static void Heart(Graphics g, float x, float y, float r, int a) {
            using(var path=new GraphicsPath())
            using(var fill=new SolidBrush(Color.FromArgb(a,255,144,188))) {
                path.AddBezier(x,y+r,x-2*r,y-r*.35f,x-.65f*r,y-r*1.5f,x,y-.48f*r);
                path.AddBezier(x,y-.48f*r,x+.65f*r,y-r*1.5f,x+2*r,y-.35f*r,x,y+r);
                g.FillPath(fill,path);
            }
        }
        public void Paint(Bitmap target, Motion m, double now, int h) {
            using(var g=Graphics.FromImage(target)) {
                g.Clear(Color.Transparent);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                float mid=target.Width/2f, floor=target.Height-1;
                var box=StarBounds(m,now,h,mid,floor);
                var state=g.Save();
                g.TranslateTransform(box.X+box.Width/2,box.Y+box.Height/2);
                g.RotateTransform((float)(13*Math.Sin(now*3.3)+(m.DashUntil>now?(m.DashUntil-now)*360:0)));
                g.DrawImage(star,-box.Width/2,-box.Height/2,box.Width,box.Height);
                g.Restore(state);

                if(Current!=null) {
                    bool flip;
                    var src=Current.Source(m,now,out flip);
                    state=g.Save();
                    g.TranslateTransform(mid,floor-(float)m.Lift);
                    if(flip)g.ScaleTransform(-1,1);
                    float height=h*Math.Min(1f,src.Height/(float)src.Width);
                    float w=height*src.Width/(float)src.Height;
                    g.DrawImage(Current.Sheet,new RectangleF(-w/2,-height*Current.Ground,w,height),src,GraphicsUnit.Pixel);
                    g.Restore(state);
                }else{
                int n=m.Frame==Pose.Read?(int)Pose.Idle:(int)m.Frame;
                var sprite=poses[n];
                float scale=h/(n<6?230f:215f);
                state=g.Save();
                g.TranslateTransform(mid,floor-(float)m.Lift);
                g.ScaleTransform((m.Direction<0?-1:1)*scale,scale);
                g.DrawImage(sprite,new Rectangle(-x[n],-y[n],sprite.Width,sprite.Height),0,0,sprite.Width,sprite.Height,GraphicsUnit.Pixel);
                g.Restore(state);

                }

                if(now<m.HeartUntil) {
                    float t=(float)(1-Motion.Clamp(m.HeartUntil-now));
                    int a=(int)Math.Min(255,(1-t)*720);
                    for(int i=-1;i<=1;i++) Heart(g,mid+i*h*(.19f+t*.14f),floor-(float)m.Lift-h*(1.02f+t*.25f-.08f*Math.Abs(i)),h*(.053f-.012f*Math.Abs(i)),a);
                }
                if(m.Sleeping) {
                    using(var font=new Font("Segoe UI",h*.10f,FontStyle.Bold,GraphicsUnit.Pixel)) {
                        g.DrawString("z Z",font,Brushes.LightCyan,mid+h*.18f,floor-h*(float)(.88+.035*Math.Sin(now*2)));
                    }
                }
                if(m.DashUntil>now) {
                    for(int i=0;i<8;i++) {
                        float life=(float)((now*3+i*.125)%1);
                        float radius=h*.022f*(1-life);
                        g.FillEllipse(Brushes.LightCyan,mid-m.Direction*h*(.23f+.6f*life),floor-h*life*(i%2==0?.13f:.24f)-3,radius,radius);
                    }
                }
            }
        }
    }
}
