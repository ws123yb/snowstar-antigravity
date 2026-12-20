using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System.Windows.Forms;

namespace Snowstar {
    internal sealed class Companion : ApplicationContext {
        private readonly Locator locator=new Locator();
        private readonly Layer pet=new Layer(false), snow=new Layer(true);
        private readonly Painter artist=new Painter();
        internal readonly Motion motion=new Motion();
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        private Bitmap buffer;
        private int h, first, span, grab, hoverX, rub;
        private bool down, onStar;
        private double previous;
        private Point pressed;
        private Rectangle snowBounds;
        internal bool ShowSnow, Hidden;
        internal void Select(int index,string file){artist.Select(index,file);motion.Sleep(false);motion.RestUntil=Now+.7;}
        internal readonly Effort effort=new Effort();
        internal double ScaleFactor=1;
        private double Now {get {return clock.Elapsed.TotalSeconds;}}

        internal Companion() {
            pet.MouseDown+=Press;
            pet.MouseUp+=Release;
            pet.MouseMove+=Move;
            pet.MouseCaptureChanged+=delegate {
                if(down && !pet.Capture && Control.MouseButtons==MouseButtons.None) {
                    // WinForms may release capture just before sending MouseUp.
                    pet.BeginInvoke((Action)delegate {if(down && !pet.Capture) CancelDrag();});
                }
            };
            timer.Interval=33;
            timer.Tick+=Update;
        }
        internal void Start() {locator.Start(); timer.Start();}
        private void CancelDrag() {
            down=false;
            if(motion.Dragging) motion.Drop(Now);
        }
        private void Hide() {
            CancelDrag();
            effort.HideEntry();
            if(pet.Visible) pet.Hide();
            if(snow.Visible) snow.Hide();
        }
        internal void Press(object sender,MouseEventArgs e) {
            if(e.Button==MouseButtons.Right){
                if(buffer!=null && Painter.StarBounds(motion,Now,h,buffer.Width/2f,buffer.Height-1).Contains(e.Location)) effort.Open(locator.Latest);
                else motion.Sleep(!motion.Sleeping);
                return;
            }
            if(e.Button!=MouseButtons.Left || buffer==null) return;
            down=true; pressed=Cursor.Position;
            grab=pressed.X-(first+(int)Math.Round(span*motion.Position));
            onStar=Painter.StarBounds(motion,Now,h,buffer.Width/2f,buffer.Height-1).Contains(e.Location);
            if(pet.Visible) pet.Capture=true;
            motion.HoverUntil=Now+.5;
        }
        internal void Move(object sender,MouseEventArgs e) {
            if(down && !onStar) {
                var cursor=Cursor.Position;
                if(motion.Dragging || Math.Abs(cursor.X-pressed.X)+Math.Abs(cursor.Y-pressed.Y)>5)
                    motion.Drag((double)(cursor.X-first-grab)/span);
            } else if(!down && buffer!=null) {
                motion.HoverUntil=Now+.36;
                motion.Look=((int)Math.Round(Math.Atan2(e.X-buffer.Width*.5,buffer.Height-h*.6-e.Y)*8/Math.PI)+16)%16;
                if(e.Y<buffer.Height-h*.46 && Math.Abs(e.X-buffer.Width*.5)<h*.35) {
                    int x=Cursor.Position.X;
                    if(Math.Abs(x-hoverX)<h*.5) rub+=Math.Abs(x-hoverX);
                    hoverX=x;
                    if(rub>h*.15) {motion.Pat(Now); rub=0;}
                }
            }
        }
        internal void Release(object sender,MouseEventArgs e) {
            if(!down || e.Button!=MouseButtons.Left) return;
            down=false;
            if(pet.Capture) pet.Capture=false;
            if(motion.Dragging) motion.Drop(Now);
            else if(onStar) motion.Chase(Now);
            else motion.Jump(Now);
        }
        private void Update(object sender,EventArgs e) {
            Anchor a=locator.Latest;
            var current=Win.GetForegroundWindow();
            Win.RectangleEdges bounds;
            if(Hidden || a==null || current!=a.Host || !a.Fresh || Win.IsIconic(current) ||
                !Win.GetWindowRect(current,out bounds)) {Hide();return;}
            if(bounds.Value!=a.Window){Hide();return;}
            effort.ShowEntry(a);
            if(effort.Active && pet.Visible){
                if(effort.Covers(pet.Bounds))pet.Hide();
                return;
            }
            Draw(a.Card,bounds.Top,Win.GetDpiForWindow(current)/96.0,true);
        }
        internal void Draw(Rectangle card,int top,double dpi,bool visible) {
            double now=Now,dt=now-previous;
            previous=now;
            h=(int)Math.Min(Math.Min(122*dpi*ScaleFactor,card.Width*Math.Min(.245,.19*ScaleFactor)),(card.Top-top-8)/1.88);
            if(h<32){Hide();return;}
            int reserve=visible?effort.ReservedWidth(card):0;
            if(reserve>0)h=Math.Min(h,Math.Max(30,(card.Width-reserve)/2));
            first=card.Left+h;
            span=Math.Max(1,card.Width-h*2-reserve);
            motion.Tick(now,dt,span,h);
            int pad=(int)Math.Round(17*dpi), depth=Math.Max(3,(int)Math.Round(4*dpi));
            if(!ShowSnow && snow.Visible) snow.Hide();
            if(!ShowSnow) depth=0;
            var rail=new Rectangle(card.Left+pad,card.Top-depth,card.Width-2*pad,depth);
            if(visible && ShowSnow && (!snow.Visible || rail!=snowBounds)) {
                using(var line=Painter.Snow(rail.Width,rail.Height)) snow.Present(line,rail.Location);
                snowBounds=rail;
            }
            if(buffer==null || buffer.Width!=h*2) {
                if(buffer!=null) buffer.Dispose();
                buffer=new Bitmap(h*2,(int)Math.Ceiling(h*1.84),PixelFormat.Format32bppPArgb);
            }
            artist.Paint(buffer,motion,now,h);
            var location=new Point(first+(int)Math.Round(motion.Position*span)-h,rail.Top+depth/2-buffer.Height);
            if(visible && !effort.Covers(new Rectangle(location,buffer.Size))) pet.Present(buffer,location);
        }
        protected override void Dispose(bool disposing) {
            if(disposing) {effort.Dispose(); artist.Dispose(); timer.Dispose(); pet.Dispose(); snow.Dispose(); if(buffer!=null) buffer.Dispose();}
            base.Dispose(disposing);
        }
    }

    internal static class Program {
        [STAThread] static int Main(string[] args) {
            Win.SetProcessDpiAwarenessContext(new IntPtr(-4));
            if(Array.IndexOf(args,"--self-test")>=0) {
                try{using(var test=new Companion()) {test.ShowSnow=false;return Portable.SelfTest(test);}}
                catch(Exception ex){if(args.Length==2)System.IO.File.WriteAllText(args[1],ex.ToString());return 9;}
            }
            bool first;
            using(var single=new Mutex(true,@"Local\Snowstar.Antigravity.Companion.v2",out first)) {
                if(!first) {
                    if(args.Length==0) MessageBox.Show("Snowstar 已在运行。右键托盘星星可切换角色，升级前请先退出旧版本。","Snowstar",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    if(Array.IndexOf(args,"--test-singleton")>=0) return 11;
                    return 0;
                }
                Application.EnableVisualStyles();
                using(var companion=new Companion()){
                    companion.ShowSnow=false;
                    if(Array.IndexOf(args,"--test-singleton")>=0) return 12;
                    using(var tray=new Portable(companion,Array.IndexOf(args,"--sidecar")>=0)) {
                        companion.Start();Application.Run(companion);
                    }
                }
            }
            return 0;
        }
    }
}
