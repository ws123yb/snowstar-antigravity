using System;
using System.Threading;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
namespace Snowstar {
    internal static class Tests {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point point);
        private static void Expect(bool value,string msg) {
            if(!value) throw new Exception(msg);
            Console.WriteLine("OK "+msg);
        }
        static MouseEventArgs Click(MouseButtons button,int x,int y) {
            return new MouseEventArgs(button,1,x,y,0);
        }
        [STAThread] public static int Main(string[] args) {
            try {return Run(args);}
            catch(Exception ex) {Console.WriteLine("FAILED: "+ex);return 1;}
        }
        static int Run(string[] args) {
            Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
            var a=new Rectangle(359,0,2212,1361);
            var b=new Rectangle(780,1125,855,177);
            Expect(Locator.Valid(a,new Rectangle(788,1186,840,61),b),"accept outer composer with toolbar");
            Expect(!Locator.Valid(a,new Rectangle(1694,129,819,47),new Rectangle(1694,129,819,47)),"reject side panel search");
            var form=new Rectangle(891,1370,1153,123);
            var fields=new[]{new Rectangle(901,1440,43,43),new Rectangle(943,1440,235,43),new Rectangle(1827,1440,110,43)};
            var entry=Locator.EntryBounds(form,fields,1.5);
            Expect(entry.Left>fields[1].Right && entry.Right<fields[2].Left && form.Contains(entry),"entry beside model with no overlap");
            fields[2].X=1210;
            Expect(Locator.EntryBounds(form,fields,1.5).Bottom<form.Top,"entry clears a crowded toolbar");
            using(var icon=Effort.EntryImage(entry.Size,"思考强度",false)){
                Expect(icon.GetPixel(icon.Width/2,icon.Height/2).A==255,"visible effort entry");
                if(args.Length>0)icon.Save(System.IO.Path.Combine(args[0],"entry.png"));
            }
            string key;
            Expect(Effort.Parse("Gemini 4 Neon High",out key)==5 && key=="gemini 4 neon","effort picker matches named model");
            Expect(Effort.Parse("Gemini 4 Neon (Low) 1M",out key)==3 && key=="gemini 4 neon 1m","effort respects context size");
            Expect(Effort.Parse("Send now",out key)<0 && Effort.Detent(-1,3)==0 && Effort.Detent(300,3)==2,"reject unrelated control and clamp");
            Expect(Effort.Parse("Select model, current: Gemini Helium Extra High",out key)==7 &&
                   key=="gemini helium" && Effort.ShortLabel("Extra High")==7,"native extra high tier");
            Expect(Effort.GroupLabel("Gemini Helium Medium New","gemini helium",4) &&
                   !Effort.GroupLabel("Gemini Helium Medium New","gemini helium",3) &&
                   !Effort.GroupLabel("Gemini Helium Medium New","gemini 4 neon",4),"match current model and tier only");
            for(int n=2;n<=10;n++)
                for(int i=0;i<n;i++)
                    if(Effort.Detent(31+242.0*i/(n-1),n)!=i)throw new Exception("bad slider mapping");
            using(var slider=Effort.Slider(1.5,new[]{3,4,5,7},2,"",-1,1.64,1.64)){
                Expect(slider.GetPixel(0,0).A==0 && slider.GetPixel(288,89).R==255,"slider rendering and DPI");
                if(args.Length>0)slider.Save(System.IO.Path.Combine(args[0],"slider.png"));
            }
            using(var apex=Effort.Slider(1.5,new[]{3,4,5,7},3,"",-1,3.28,1.64)){
                if(args.Length>0)apex.Save(System.IO.Path.Combine(args[0],"apex.png"));
                Expect(apex.GetPixel(409,89).R==255,"highest tier handle");
            }
            double prior=-1;
            for(int x=0;x<316;x++){
                double p=Effort.Travel(x)*3;
                if(p<prior || p>3 || Effort.Detent(x,4)!=(int)Math.Floor(p+.5))
                    throw new Exception("slider drag tracking");
                prior=p;
            }
            using(var shade=Effort.Shadow(1.5,90)){
                if(args.Length>0)shade.Save(System.IO.Path.Combine(args[0],"shadow.png"));
                Expect(shade.GetPixel(300,180).A>15,"effort shadow rendered");
            }
            double progress=0,velocity=0;
            foreach(double target in new[]{1.0,0,1.0/3,2.0/3}){
                for(int i=0;i<40;i++)Effort.Advance(ref progress,ref velocity,target,.016);
                Expect(progress==target && velocity==0,"slider snaps to "+target);
            }
            using(var f1=Effort.Slider(1,new[]{3,4,5,7},3,"",-1,.1))
            using(var f2=Effort.Slider(1,new[]{3,4,5,7},3,"",-1,.45)){
                int changed=0;
                for(int y=46;y<73;y++)for(int x=26;x<256;x++)if(f1.GetPixel(x,y)!=f2.GetPixel(x,y))changed++;
                Expect(f1.Size==new Size(304,90) && changed>40,"animated starfield on original 304px panel");
            }
            var m=new Motion();
            for(int i=0;i<96;i++) m.Tick(i*.05,.05,500,122);
            Expect(m.Position>=0 && m.Position<1 && m.Direction<0,"turn at edge");
            m.Pat(7);m.Tick(7.1,.03,500,122);
            Expect(m.Frame==Pose.Happy,"pat");
            m.Drag(.8);m.Tick(8,.05,500,122);
            Expect(m.Dragging && m.Position==.8,"drag");
            m.Drag(2);m.Drop(8.1);
            Expect(m.Position==1 && !m.Dragging,"clamp and release");
            m.Chase(9);m.Tick(9.1,.05,500,122);
            Expect(m.Direction<0 && m.Position<1 && m.Frame>=Pose.Run0,"star chase");
            using(var app=new Companion()) {
                app.Draw(b,0,1.5,false);
                var left=Click(MouseButtons.Left,160,150);
                app.Press(null,left);app.Release(null,left);
                Expect(app.motion.JumpUntil>0,"left click triggers jump");
                app.Draw(b,0,1.5,false);
                var right=Click(MouseButtons.Right,160,150);
                app.Press(null,right);app.Draw(b,0,1.5,false);
                Expect(app.motion.Frame==Pose.Nap,"right click sleeps");
                app.Press(null,right);
                Expect(!app.motion.Sleeping,"wake");
                app.Draw(new Rectangle(0,210,360,230),0,1,false);
                app.Draw(new Rectangle(0,305,960,100),0,1.25,false);
            }
            var painter=new Painter();
            using(var img=new Bitmap(400,360,PixelFormat.Format32bppPArgb)) {
                foreach(Pose pose in Enum.GetValues(typeof(Pose))) {
                    m.Frame=pose;m.Direction=1;m.Lift=0;m.StarX=.66;m.DashUntil=0;
                    painter.Paint(img,m,12,184);
                    if(args.Length>0) img.Save(System.IO.Path.Combine(args[0],pose+".png"));
                    if(img.GetPixel(0,0).A>0 || img.GetPixel(200,265).A==0) throw new Exception("bad alpha "+pose);
                }
            }
            Console.WriteLine("OK 12 original poses");
            using(var frame=new Bitmap(320,300,PixelFormat.Format32bppPArgb)){
                foreach(var id in new[]{"deepseek","claude","gpt"}) {
                    var path=System.IO.Path.Combine(".work","companions",id+".zip");
                    if(!System.IO.File.Exists(path))continue;
                    Expect(Atlas.Verified(Array.IndexOf(Atlas.Images,id),path),id+" verified ZIP");
                    painter.Select(-1,path);
                    foreach(Pose pose in Enum.GetValues(typeof(Pose))){
                        m.Frame=pose;m.Sleeping=pose==Pose.Nap;
                        for(int d=-1;d<=1;d+=2){
                            m.Direction=d;
                            for(int i=0;i<8;i++){
                                painter.Paint(frame,m,15+i*.12,152);
                                bool opaque=false;
                                for(int y=170;y<295;y+=6)opaque|=frame.GetPixel(160,y).A>100;
                                if(!opaque || frame.GetPixel(0,0).A!=0)throw new Exception(id+" frame "+pose);
                            }
                        }
                        if(args.Length>0)frame.Save(System.IO.Path.Combine(args[0],id+"-"+pose+".png"));
                    }
                }
            }
            painter.Select(0,null);
            if(Array.IndexOf(args,"--live")>=0) {
                var locator=new Locator();
                int pid;
                Win.GetWindowThreadProcessId(Win.GetForegroundWindow(),out pid);
                if(pid==0 || Process.GetProcessById(pid).ProcessName=="LockApp") {
                    Console.WriteLine("SKIP live tests: no unlocked desktop.");return 2;
                }
                if(Array.IndexOf(args,"--geometry-only")<0)
                using(var layer=new Layer(false))
                using(var line=new Layer(true))
                using(var bg=Painter.Snow(300,9))
                using(var test=new Bitmap(400,360,PixelFormat.Format32bppPArgb)) {
                    var foreground=Win.GetForegroundWindow();
                    var screen=Screen.PrimaryScreen.WorkingArea;
                    var at=new Point(screen.Left+screen.Width/2-200,screen.Top+screen.Height/2-230);
                    m.Frame=Pose.Happy;
                    painter.Paint(test,m,12,184);
                    line.Present(bg,new Point(at.X,at.Y+360));
                    layer.Present(test,at);
                    Application.DoEvents();
                    Thread.Sleep(120);
                    layer.Present(test,at);
                    Application.DoEvents();
                    Expect(Win.GetForegroundWindow()==foreground,"overlay does not take focus");
                    Expect(WindowFromPoint(new Point(at.X+200,at.Y+265))==layer.Handle,"pet hit target");
                    Expect(WindowFromPoint(new Point(at.X+30,at.Y+30))!=layer.Handle,"empty pixel click through");
                    Expect(WindowFromPoint(new Point(at.X+150,at.Y+367))!=line.Handle,"snow click through");
                    layer.Hide();line.Hide();
                    using(var shadow=Effort.Shadow(1,90))
                    using(var panel=Effort.Slider(1,new[]{3,4,5,7},2,"")){
                        line.Present(shadow,new Point(at.X-48,at.Y-30));
                        layer.Present(panel,at);
                        Application.DoEvents();
                        Expect(WindowFromPoint(new Point(at.X+192,at.Y+60))==layer.Handle,"effort thumb hit target");
                        Expect(WindowFromPoint(new Point(at.X+152,at.Y+98))!=line.Handle,"effort shadow click through");
                        Expect(Win.GetForegroundWindow()==foreground,"effort control does not take focus");
                    }
                    layer.Hide();line.Hide();
                }
                bool verified=false;
                foreach(var p in Process.GetProcessesByName("Antigravity")) {
                    if(p.MainWindowHandle==IntPtr.Zero)continue;
                    Console.WriteLine("Host minimized="+Win.IsIconic(p.MainWindowHandle)+" active="+(Win.GetForegroundWindow()==p.MainWindowHandle));
                    if(Win.IsIconic(p.MainWindowHandle)) continue;
                    Anchor found=null;
                    for(int i=0;i<6 && found==null;i++) {
                        found=locator.Find(p.MainWindowHandle);
                        if(found==null) Thread.Sleep(500);
                    }
                    if(found==null) {Console.WriteLine("no visible composer");continue;}
                    Console.WriteLine("Live: "+found.Card+" entry "+found.Entry);
                    Expect(locator.Find(p.MainWindowHandle).Card==found.Card,"live recheck");
                    if(Array.IndexOf(args,"--inspect-picker")>=0 && Win.GetForegroundWindow()==p.MainWindowHandle)Expect(Effort.CheckMenu(found),"native model menu");
                    verified=true;
                }
                if(!verified){Console.WriteLine("SKIP live locator: open a visible Antigravity chat.");return 2;}
            }
            painter.Dispose();
            return 0;
        }
    }
}
