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
    internal sealed partial class Effort : IDisposable {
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

        const int Width=304, Padding=31, Span=Width-2*Padding;
        readonly Layer panel=new Layer(false),shadow=new Layer(true);
        readonly Timer timer=new Timer{Interval=120};
        Anchor owner;
        Menu menu;
        bool loading,disposed,dragging;
        double position,target,velocity,previous,stars;
        int pending=-1;
        readonly Timer animation=new Timer{Interval=16};
        readonly System.Diagnostics.Stopwatch motion=new System.Diagnostics.Stopwatch();
        int highlight,ttl;
        double scale;
        string status="";
        internal bool Active { get {return loading || panel.Visible;} }
        internal bool Covers(Rectangle rect){return loading || (panel.Visible && panel.Bounds.IntersectsWith(rect));}

        internal Effort(){
            BindEntry();
            animation.Tick+=delegate {
                if(menu==null || !panel.Visible){animation.Stop();return;}
                double now=motion.Elapsed.TotalSeconds;
                double dt=Math.Min(.05,now-previous);previous=now;
                if(!SystemInformation.IsMenuAnimationEnabled)position=target;
                else Advance(ref position,ref velocity,target,dt);
                stars+=dt*Math.Max(.55,Math.Min(2,3*position-1));
                if(position==target && pending>=0){
                    if(InHost(owner))Load(owner,menu,pending);else Close();
                    return;
                }
                Draw();
            };
            timer.Tick+=delegate {
                if(!InHost(owner) || (!dragging && (--ttl<1 ||
                    (Control.MouseButtons!=MouseButtons.None && !panel.Bounds.Contains(Cursor.Position) && !entry.Bounds.Contains(Cursor.Position)))))Close();
            };
            panel.MouseDown+=delegate(object sender,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left || menu==null || e.Y<38*scale){Close();return;}
                pending=-1;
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
                target=(double)highlight/(menu.Choices.Length-1);
                if(tier!=menu.Level)pending=tier;
                Draw();
            };
            panel.MouseCaptureChanged+=delegate {
                if(dragging && !panel.Capture)
                    panel.BeginInvoke((Action)delegate {if(!disposed && dragging && !panel.Capture)Close();});
            };
        }
        // Velocity-limited follow and release, matching the Codex reference.
        internal static void Advance(ref double x,ref double v,double goal,double dt){
            double error=goal-x, distance=Math.Abs(error);
            double speed=Math.Min(6,Math.Min(20*distance,Math.Sqrt(240*distance)));
            double a=Math.Max(-240,Math.Min(240,40*(Math.Sign(error)*speed-v)));
            v=Math.Max(-6,Math.Min(6,v+a*dt));
            if(distance<.0015 && Math.Abs(v)<.02 || (error*v>=0 && Math.Abs(v*dt)>=distance)){
                x=goal;v=0;return;
            }
            x=Math.Max(0,Math.Min(1,x+v*dt));
            if(x==0 || x==1)v=0;
        }
        internal static double Travel(double x){
            return Math.Max(0,Math.Min(1,(x-Padding)/Span));
        }
        void Move(int x){
            highlight=Detent(x/scale,menu.Choices.Length);
            target=Travel(x/scale);status="";ttl=90;
            Draw();
        }
        internal static int Detent(double x,int count) {
            return Math.Max(0,Math.Min(count-1,(int)Math.Round(Travel(x)*(count-1),MidpointRounding.AwayFromZero)));
        }
        void Close(){pending=-1;timer.Stop();animation.Stop();dragging=false;panel.Capture=false;panel.Hide();shadow.Hide();menu=null;}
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
            position=target=menu==null?0:(double)highlight/(menu.Choices.Length-1);
            velocity=previous=stars=0;
            motion.Restart();Draw();timer.Start();
        }
        void Draw(){
            bool animated=SystemInformation.IsMenuAnimationEnabled;
            if(!animated)position=target;
            if(menu!=null && (pending>=0 || position!=target || (animated && position>1.0/3))){
                if(!animation.Enabled)previous=motion.Elapsed.TotalSeconds;
                animation.Start();
            }else animation.Stop();
            using(var bmp=Slider(scale,menu==null?null:menu.Choices,highlight,status,position,stars,motion.Elapsed.TotalSeconds,animated)){
                var badge=menu==null?new Point(owner.Card.Left+bmp.Width/2,owner.Card.Top):menu.Badge;
                if(!owner.Entry.IsEmpty)badge=new Point(owner.Entry.Left+owner.Entry.Width/2,owner.Entry.Top);
                var dest=new Point(badge.X-bmp.Width/2,badge.Y-bmp.Height-(int)(10*scale));
                var area=Screen.FromHandle(owner.Host).WorkingArea;
                dest.X=Math.Max(area.Left,Math.Min(dest.X,area.Right-bmp.Width));
                dest.Y=Math.Max(area.Top,Math.Max(owner.Window.Top,dest.Y));
                if(!shadow.Visible){
                    using(var shade=Shadow(scale,menu==null?75:90))
                        shadow.Present(shade,new Point(dest.X-(int)Math.Round(48*scale),dest.Y-(int)Math.Round(30*scale)));
                }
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

        public void Dispose(){disposed=true;timer.Dispose();animation.Dispose();entry.Dispose();panel.Dispose();shadow.Dispose();}
    }
}
