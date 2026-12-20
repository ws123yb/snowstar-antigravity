using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Drawing.Drawing2D;

namespace Snowstar {
    // Read on demand. No references to closed Chromium menus are reused.
    internal sealed class Effort : IDisposable {
        internal static readonly string[] Tiers={"Off","Minimal","Light","Low","Medium","High","Extra","XHigh","Max","Ultra"};
        static readonly Regex Label=new Regex(
            @"^((?:Gemini|Claude|GPT|DeepSeek|Grok|Sonnet|Opus)[\w .+/()-]{0,64}?)\s+\(?(Off|Minimal|Light|Low|Medium|High|Extra|XHigh|Max|Ultra)(?: Thinking)?\)?(?:\s+(\(?(?:\d+[kKmM])\)?))?$",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        internal static int Parse(string text,out string key) {
            text=Regex.Replace(text,@"\bextra[ -]+high\b","XHigh",RegexOptions.IgnoreCase);
            var clean=Regex.Replace(text.Trim(),@"^(Select model, current:|选择模型[，,]\s*当前[：:]?)\s*","",RegexOptions.IgnoreCase);
            var m=Label.Match(Regex.Replace(clean,@"\s+(New|新)$","",RegexOptions.IgnoreCase));key="";
            if(!m.Success)return -1;
            key=(m.Groups[1].Value+" "+m.Groups[3].Value).Trim().ToLowerInvariant();
            return Array.FindIndex(Tiers,t=>String.Equals(t,m.Groups[2].Value,StringComparison.OrdinalIgnoreCase));
        }
        internal static bool GroupLabel(string text,string key,int tier) {
            string model;
            var label=Regex.Replace(text,@"\s+(For your hardest, long-horizon tasks|The precursor to Helium for speed and efficiency)$","");
            return Parse(label,out model)==tier && key==model;
        }
        static bool InHost(Anchor a) {
            Win.RectangleEdges frame;
            return a!=null && Win.GetForegroundWindow()==a.Host && Win.IsApp(a.Host) &&
                Win.GetWindowRect(a.Host,out frame) && a.Window==frame.Value;
        }
        static bool Available(AutomationElement e) {
            return e.Current.IsEnabled && !e.Current.IsOffscreen && !e.Current.BoundingRectangle.IsEmpty;
        }
        internal sealed class Menu {
            internal string Name;
            internal int Level;
            internal AutomationElement Button;
            internal Point Badge;
            internal int[] Choices;
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr WindowFromPoint(Point point);
        static readonly Condition Buttons=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button);
        static readonly Condition Options=new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.RadioButton));
        internal static int ShortLabel(string label) {
            label=Regex.Replace(label.Trim(),@"^extra[ -]+high$","XHigh",RegexOptions.IgnoreCase);
            return Array.FindIndex(Tiers,t=>String.Equals(label,t,StringComparison.OrdinalIgnoreCase));
        }
        static void Pause(int ms){System.Threading.Thread.Sleep(ms);}
        internal static Menu Read(Anchor a) {
            if(!InHost(a))return null;
            var root=AutomationElement.FromHandle(a.Host);
            Menu state=null;
            foreach(AutomationElement button in root.FindAll(TreeScope.Descendants,Buttons)) {
                var r=button.Current.BoundingRectangle;
                if(r.IsEmpty || r.Left<a.Card.Left-1 || r.Right>a.Card.Right+1 ||
                    r.Top<a.Card.Bottom-68*Win.GetDpiForWindow(a.Host)/96.0 || r.Bottom>a.Card.Bottom+1 || !Available(button))continue;
                string key;
                int level=Parse(button.Current.Name,out key);
                if(level<0)continue;
                if(state!=null)return null;
                state=new Menu {Name=key,Level=level,Button=button,Badge=new Point((int)r.Right-(int)(35*Win.GetDpiForWindow(a.Host)/96.0),(int)r.Top)};
            }
            return state;
        }
        static ExpandCollapsePattern Expander(AutomationElement e) {
            object pattern;
            return e!=null && e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out pattern)?(ExpandCollapsePattern)pattern:null;
        }
        static bool Expanded(AutomationElement e) {
            var exp=Expander(e);
            return exp!=null && exp.Current.ExpandCollapseState==ExpandCollapseState.Expanded;
        }
        static bool Activate(AutomationElement item){
            object p;
            if(!Available(item))return false;
            if(item.TryGetCurrentPattern(InvokePattern.Pattern,out p)){((InvokePattern)p).Invoke();return true;}
            if(item.TryGetCurrentPattern(SelectionItemPattern.Pattern,out p)){((SelectionItemPattern)p).Select();return true;}
            return false;
        }
        // The native picker only reveals the radio group on physical hover. Use
        // the exact, verified model row, and return the pointer unless the user moved it.
        static Menu Inspect(Anchor a,Menu expected,int request) {
            var state=Read(a);
            if(state==null || !InHost(a))return null;
            if(expected!=null && (state.Name!=expected.Name || state.Level!=expected.Level))return null;
            var root=AutomationElement.FromHandle(a.Host);
            var menu=Expander(state.Button);
            if(menu==null || menu.Current.ExpandCollapseState!=ExpandCollapseState.Collapsed)return null;
            Point original=Point.Empty,target=Point.Empty;
            bool moved=false;
            try{
                menu.Expand();
                for(int i=0;i<15 && InHost(a);i++){
                    // The opening animation moves rows by almost one full item.
                    Pause(i==0?360:85);
                    if(!InHost(a) || (moved && Cursor.Position!=target))return null;
                    var rows=root.FindAll(TreeScope.Descendants,Options).Cast<AutomationElement>().Where(Available).ToArray();
                    var groups=rows.Where(x=>x.Current.ControlType==ControlType.MenuItem &&
                        GroupLabel(x.Current.Name,state.Name,state.Level) && Expander(x)!=null).ToArray();
                    if(groups.Length>1)return null;
                    var group=groups.FirstOrDefault();
                    if(group!=null && !Expanded(group)){
                        if(moved){
                            if(i==6 && Cursor.Position==target){
                                // The pointer may have been over the row before the menu opened.
                                var next=new Point(target.X+2,target.Y);
                                if(group.Current.BoundingRectangle.Contains(next.X,next.Y))Cursor.Position=target=next;
                            }
                            continue;
                        }
                        var r=group.Current.BoundingRectangle;
                        target=new Point((int)(r.Left+r.Width/2),(int)(r.Top+r.Height/2));
                        int hostId,pointId;
                        Win.GetWindowThreadProcessId(a.Host,out hostId);
                        Win.GetWindowThreadProcessId(WindowFromPoint(target),out pointId);
                        if(pointId!=hostId || !a.Window.Contains(target) || !InHost(a) || Control.MouseButtons!=MouseButtons.None)continue;
                        original=Cursor.Position;
                        Cursor.Position=target;moved=true;
                        continue;
                    }
                    var choices=new SortedDictionary<int,AutomationElement>();
                    foreach(var row in rows){
                        if(Expander(row)!=null)continue;
                        string key;
                        int n=Parse(row.Current.Name,out key);
                        if(n>=0 && key!=state.Name)continue;
                        if(n<0 && group!=null && row.Current.ControlType==ControlType.RadioButton)
                            n=ShortLabel(row.Current.Name);
                        if(n<0)continue;
                        if(choices.ContainsKey(n))return null;
                        choices.Add(n,row);
                    }
                    if(choices.Count<2 || !choices.ContainsKey(state.Level))continue;
                    if(group!=null && !Expanded(group))continue;
                    state.Choices=choices.Keys.ToArray();
                    if(request<0){state.Button=null;return state;}
                    if(!choices.ContainsKey(request) || !InHost(a))return null;
                    string current;
                    if(Parse(state.Button.Current.Name,out current)!=state.Level || current!=state.Name)return null;
                    if(group!=null && (!Expanded(group)||!GroupLabel(group.Current.Name,state.Name,state.Level)))return null;
                    if(!InHost(a) || Control.MouseButtons!=MouseButtons.None ||
                       (moved && Cursor.Position!=target) || !Activate(choices[request]))return null;
                    for(int wait=0;wait<12;wait++){
                        Pause(70);
                        if(!InHost(a))return null;
                        var after=Read(a);
                        if(after==null)continue;
                        if(after.Name!=state.Name)return null;
                        if(after.Level==request){after.Button=null;after.Choices=state.Choices;return after;}
                    }
                    return null;
                }
                return null;
            }finally{
                try{
                    if(InHost(a) && menu.Current.ExpandCollapseState==ExpandCollapseState.Expanded)menu.Collapse();
                }catch(InvalidOperationException){}catch(ElementNotAvailableException){}
                finally{if(moved && Cursor.Position==target)Cursor.Position=original;}
            }
        }
        internal static Menu Discover(Anchor a){return Inspect(a,null,-1);}
        internal static Menu Apply(Anchor a,Menu before,int tier){
            if(before==null || before.Choices==null || !before.Choices.Contains(tier))return null;
            return Inspect(a,before,tier);
        }
        internal static bool CheckMenu(Anchor a){
            var result=Discover(a);
            if(result==null)return false;
            Console.WriteLine("Available: "+String.Join(", ",result.Choices.Select(t=>Tiers[t])));
            return true;
        }

        const int Width=264, Padding=25, Span=Width-2*Padding;
        static readonly string[] Labels={"关","最小","轻","低","中","高","加强","极高","最高","超高"};
        readonly Layer panel=new Layer(false);
        readonly Timer timer=new Timer{Interval=120};
        Anchor owner;
        Menu menu;
        bool loading,disposed,dragging;
        double position;
        readonly Timer animation=new Timer{Interval=35};
        readonly System.Diagnostics.Stopwatch motion=new System.Diagnostics.Stopwatch();
        int highlight,ttl;
        double scale;
        string status="";
        internal bool Active { get {return loading || panel.Visible;} }
        internal bool Covers(Rectangle rect){return loading || (panel.Visible && panel.Bounds.IntersectsWith(rect));}

        internal Effort(){
            animation.Tick+=delegate {
                if(panel.Visible && menu!=null && highlight==menu.Choices.Length-1)Draw();
                else animation.Stop();
            };
            timer.Tick+=delegate {
                if(!InHost(owner) || (!dragging && (--ttl<1 ||
                    (Control.MouseButtons!=MouseButtons.None && !panel.Bounds.Contains(Cursor.Position)))))Close();
            };
            panel.MouseDown+=delegate(object sender,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left || menu==null || e.Y<36*scale){Close();return;}
                if(e.Y<55*scale && e.X>54*scale && e.X<(Width-62)*scale)return;
                dragging=true;panel.Capture=true;Move(e.X);
            };
            panel.MouseMove+=delegate(object sender,MouseEventArgs e){
                if(dragging)Move(e.X);
                else if(menu!=null)ttl=90;
            };
            panel.MouseUp+=delegate(object sender,MouseEventArgs e){
                if(!dragging || menu==null || e.Button!=MouseButtons.Left)return;
                Move(e.X);
                int tier=menu.Choices[highlight];
                dragging=false;panel.Capture=false;
                if(tier==menu.Level){position=highlight;Draw();return;}
                Load(owner,menu,tier);
            };
            panel.MouseCaptureChanged+=delegate {
                if(dragging && !panel.Capture)
                    panel.BeginInvoke((Action)delegate {if(!disposed && dragging && !panel.Capture)Close();});
            };
        }
        internal static double Travel(double x,int count){
            double units=Math.Max(0,Math.Min(count-1,(x-Padding)*(count-1)/Span));
            double i=Math.Floor(units),f=units-i;
            return i+f*(.24+.76*f*(3-2*f));
        }
        void Move(int x){
            int n=Detent(x/scale,menu.Choices.Length);
            position=Travel(x/scale,menu.Choices.Length);
            if(n!=highlight)motion.Restart();
            highlight=n;status="";ttl=90;Draw();
        }
        internal static int Detent(double x,int count) {
            return Math.Max(0,Math.Min(count-1,(int)Math.Round((x-Padding)*(count-1)/Span,MidpointRounding.AwayFromZero)));
        }
        void Close(){timer.Stop();animation.Stop();dragging=false;panel.Capture=false;panel.Hide();menu=null;}
        internal void Open(Anchor a){
            if(loading || disposed)return;
            if(panel.Visible){Close();return;}
            if(!InHost(a) || !a.Fresh)return;
            owner=a;
            scale=Math.Min(Win.GetDpiForWindow(a.Host)/96.0,a.Card.Width/(double)Width);
            Load(a,null,-1);
        }
        async void Load(Anchor a,Menu before,int tier){
            // Keep the custom surface out of the native menu's hit-test area.
            Close();loading=true;
            Menu result=null,actual=null;
            try{
                for(int i=0;i<25 && Control.MouseButtons!=MouseButtons.None;i++)await Task.Delay(45);
                if(!disposed && InHost(a) && Control.MouseButtons==MouseButtons.None)
                    result=await Task.Run(()=>before==null?Discover(a):Apply(a,before,tier));
            }catch(Exception){ /* A Chromium menu can disappear mid-query. */ }
            if(result==null && before!=null && !disposed && InHost(a)){
                try{actual=await Task.Run(()=>Read(a));}catch(Exception){}
            }
            loading=false;
            if(disposed || !InHost(a))return;
            menu=result;
            status="";
            if(result!=null) {
                if(before!=null)status="已应用";
            } else if(before==null)status="未找到可调档位，请用模型菜单";
            else if(actual!=null && actual.Name==before.Name && before.Choices.Contains(actual.Level)){
                menu=actual;menu.Button=null;menu.Choices=before.Choices;
                status=actual.Level==tier?"已应用":"未切换";
            }else status="未能确认，请检查当前模型";
            highlight=menu==null?0:Array.IndexOf(menu.Choices,menu.Level);
            ttl=menu==null?28:status=="已应用"?15:90;
            position=highlight;
            motion.Restart();Draw();timer.Start();
        }
        void Draw(){
            bool apex=menu!=null && highlight==menu.Choices.Length-1;
            if(apex && SystemInformation.IsMenuAnimationEnabled)animation.Start();
            else animation.Stop();
            using(var bmp=Slider(scale,menu==null?null:menu.Choices,highlight,status,position,motion.Elapsed.TotalSeconds,dragging)){
                var badge=menu==null?new Point(owner.Card.Left+bmp.Width/2,owner.Card.Top):menu.Badge;
                var dest=new Point(badge.X-bmp.Width/2,badge.Y-bmp.Height-(int)(10*scale));
                var area=Screen.FromHandle(owner.Host).WorkingArea;
                dest.X=Math.Max(area.Left,Math.Min(dest.X,area.Right-bmp.Width));
                dest.Y=Math.Max(area.Top,Math.Max(owner.Window.Top,dest.Y));
                panel.Present(bmp,dest);
            }
        }
        static GraphicsPath Round(float x,float y,float w,float h,float radius){
            float d=2*radius;
            var shape=new GraphicsPath();
            shape.AddArc(x,y,d,d,180,90);shape.AddArc(x+w-d,y,d,d,270,90);
            shape.AddArc(x+w-d,y+h-d,d,d,0,90);shape.AddArc(x,y+h-d,d,d,90,90);
            shape.CloseFigure();return shape;
        }

        // A restrained tint at normal levels, animated five-row field at the top only.
        static void Field(Graphics g,double seconds){
            double wave=(seconds*90)%390-60;
            using(var dot=new SolidBrush(Color.White)){
                for(int x=0;x<46;x++)for(int y=0;y<5;y++){
                    double d=(x*5+2.5-wave+y*3)/29;
                    int value=((x*1297+y*751+x*y*419+x*x*187)%997)*22/996;
                    dot.Color=Color.FromArgb(81+value*5+(int)(64*Math.Exp(-d*d)),176,103,255);
                    g.FillRectangle(dot,18+x*5,64.5f+y*5,3,3);
                }
            }
        }
        static void Pill(Graphics g,float x,Color color,bool down){
            float w=down?17:16, h=down?32:30;
            using(var brush=new SolidBrush(Color.White)){
                for(int d=6;d>=1;d--){
                    brush.Color=Color.FromArgb(23-3*d,color);
                    using(var halo=Round(x-w/2-d,76-h/2-d,w+2*d,h+2*d,5+d))g.FillPath(brush,halo);
                }
                brush.Color=Color.FromArgb(76,0,0,0);
                using(var shadow=Round(x-w/2,78-h/2,w,h,5))g.FillPath(brush,shadow);
                using(var grip=Round(x-w/2,76-h/2,w,h,5))g.FillPath(Brushes.White,grip);
            }
        }
        internal static Bitmap Slider(double scale,int[] steps,int selected,string status,
                double position=-1,double seconds=0,bool dragging=false){
            int height=steps==null?75:107;
            var bmp=new Bitmap((int)Math.Ceiling(Width*scale),(int)Math.Ceiling(height*scale));
            using(var g=Graphics.FromImage(bmp))
            using(var bg=new SolidBrush(Color.FromArgb(34,34,37)))
            using(var edge=new Pen(Color.FromArgb(65,65,69)))
            using(var muted=new SolidBrush(Color.FromArgb(180,180,190)))
            using(var hint=new SolidBrush(Color.FromArgb(157,157,166)))
            using(var track=new SolidBrush(Color.FromArgb(53,53,57)))
            using(var small=new Font("Microsoft YaHei UI",12,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var label=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var value=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var right=new StringFormat{Alignment=StringAlignment.Far})
            using(var shape=Round(.5f,.5f,Width-1,height-1,14)){
                g.ScaleTransform((float)scale,(float)scale);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.FillPath(bg,shape);g.DrawPath(edge,shape);
                g.DrawString("思考强度",label,muted,15,13);
                if(steps==null){g.DrawString(status,small,muted,15,40);return bmp;}
                if(position<0)position=selected;
                int last=steps.Length-1;
                float step=Span/(float)last, end=Padding+(float)position*step;
                int shade=163-36*selected/last;
                Color ink=selected==last?Color.FromArgb(191,134,255):Color.FromArgb(shade,shade+6,255);
                using(var accent=new SolidBrush(ink))g.DrawString(Labels[steps[selected]],value,accent,75,12);
                g.DrawString(status,small,muted,Width-15,14,right);
                g.DrawString("更快",small,hint,15,38);
                g.DrawString("更智能",small,hint,Width-15,38,right);
                using(var bar=Round(17,63,230,26,8)){
                    g.FillPath(track,bar);
                    var saved=g.Save();
                    g.SetClip(bar);
                    if(selected==last)Field(g,seconds);
                    else {
                        using(var fill=new SolidBrush(Color.FromArgb(70,ink)))g.FillRectangle(fill,17,63,end-17,26);
                        using(var accent=new SolidBrush(ink)){
                            for(int i=0;i<steps.Length;i++)g.FillEllipse(i<=selected?accent:hint,Padding+i*step-2,74,4,4);
                        }
                    }
                    g.Restore(saved);
                }
                Pill(g,end,ink,dragging);
            }
            return bmp;
        }
        public void Dispose(){disposed=true;timer.Dispose();animation.Dispose();panel.Dispose();}
    }
}
