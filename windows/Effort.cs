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
    // Only inspect model controls after a deliberate right-click on the star.
    // An unsupported picker never triggers a keyboard or mouse fallback.
    internal sealed class Effort : IDisposable {
        internal static readonly string[] Tiers={"Off","Minimal","Light","Low","Medium","High","Extra","XHigh","Max","Ultra"};
        static readonly Regex Label=new Regex(
            @"^((?:Gemini|Claude|GPT|DeepSeek|Grok|Sonnet|Opus)[\w .+/()-]{0,64}?)\s+\(?(Off|Minimal|Light|Low|Medium|High|Extra|XHigh|Max|Ultra)(?: Thinking)?\)?(?:\s+(\(?(?:\d+[kKmM])\)?))?$",
            RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        internal static int Parse(string text,out string key) {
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
        static bool Invoke(AutomationElement item) {
            object pattern;
            if(!Available(item))return false;
            if(item.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out pattern)){
                var exp=(ExpandCollapsePattern)pattern;
                if(exp.Current.ExpandCollapseState==ExpandCollapseState.Collapsed)exp.Expand();
                return true;
            }
            if(item.TryGetCurrentPattern(SelectionItemPattern.Pattern,out pattern)) {
                ((SelectionItemPattern)pattern).Select();return true;
            }
            if(!item.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))return false;
            ((InvokePattern)pattern).Invoke();return true;
        }
        class Menu {
            internal string Name;
            internal int Level;
            internal AutomationElement Button,Group;
            internal readonly SortedDictionary<int,AutomationElement> Choices=new SortedDictionary<int,AutomationElement>();
        }
        static readonly Condition Options=new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.RadioButton));
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hwnd,ref Point point);
        // Chromium maps Expand on some menu rows to activating the model.
        // Hover inside the current host only. Never reposition the system cursor.
        static bool Reveal(Anchor anchor,AutomationElement group) {
            if(!InHost(anchor) || !Available(group) || group.Current.ControlType!=ControlType.MenuItem)return false;
            var r=group.Current.BoundingRectangle;
            var p=new Point((int)(r.Right-15),(int)(r.Top+r.Height/2));
            if(!anchor.Window.Contains(p) || !ScreenToClient(anchor.Host,ref p))return false;
            if(p.X<1 || p.Y<1 || p.X>32767 || p.Y>32767)return false;
            return PostMessage(anchor.Host,0x200,IntPtr.Zero,new IntPtr((p.Y<<16)|p.X));
        }
        static Menu Find(Anchor a,bool inspect=false) {
            if(!InHost(a))return null;
            var root=AutomationElement.FromHandle(a.Host);
            var buttons=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
            Menu info=null;
            foreach(AutomationElement b in buttons) {
                var r=b.Current.BoundingRectangle;
                if(r.IsEmpty || r.Left<a.Card.Left-1 || r.Right>a.Card.Right+1 ||
                    r.Top<a.Card.Bottom-68*Win.GetDpiForWindow(a.Host)/96.0 || r.Bottom>a.Card.Bottom+1 || !Available(b))continue;
                string name;
                int n=Parse(b.Current.Name,out name);
                if(n<0)continue;
                if(info!=null)return null;
                info=new Menu {Name=name,Level=n,Button=b};
            }
            if(info==null || !InHost(a) || !Invoke(info.Button))return null;
            bool requested=false;
            for(int i=0;i<11 && InHost(a);i++){
                System.Threading.Thread.Sleep(110);
                info.Choices.Clear();
                var options=root.FindAll(TreeScope.Descendants,Options).Cast<AutomationElement>().Where(Available).ToArray();
                var groups=options.Where(t=>GroupLabel(t.Current.Name,info.Name,info.Level) &&
                    t.GetSupportedPatterns().Contains(ExpandCollapsePattern.Pattern)).ToArray();
                if(groups.Length>1)return null;
                if(groups.Length==1){
                    info.Group=groups[0];
                    if(!requested && !IsOpen(info.Group)){
                        requested=Reveal(a,info.Group);
                        continue;
                    }
                }
                foreach(var opt in options){
                    if(opt.GetSupportedPatterns().Contains(ExpandCollapsePattern.Pattern))continue;
                    int level=Option(info,opt);
                    if(level<0)continue;
                    if(info.Choices.ContainsKey(level))return null;
                    info.Choices.Add(level,opt);
                }
                if(info.Choices.Count>=2 && info.Choices.ContainsKey(info.Level)){
                    if(inspect)Console.WriteLine("Detected effort: "+String.Join(", ",info.Choices.Keys.Select(k=>Tiers[k])));
                    return info;
                }
            }
            return null;
        }
        static bool IsOpen(AutomationElement e){
            object prop;
            return e!=null && Available(e) && e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern,out prop) &&
                ((ExpandCollapsePattern)prop).Current.ExpandCollapseState==ExpandCollapseState.Expanded;
        }
        static int Option(Menu info,AutomationElement opt) {
            string key;string label=opt.Current.Name.Trim();
            int level=Parse(label,out key);
            if(level>=0)return key==info.Name?level:-1;
            if(!IsOpen(info.Group) || !GroupLabel(info.Group.Current.Name,info.Name,info.Level))return -1;
            if(opt.Current.ControlType!=ControlType.MenuItem && opt.Current.ControlType!=ControlType.RadioButton)return -1;
            return Array.FindIndex(Tiers,t=>String.Equals(label,t,StringComparison.OrdinalIgnoreCase));
        }
        internal static bool CheckMenu(Anchor a){
            try{return Find(a,true)!=null;}
            finally{
                if(InHost(a)){
                    var root=AutomationElement.FromHandle(a.Host);
                    foreach(AutomationElement b in root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button))){
                        var r=b.Current.BoundingRectangle;string key;
                        if(r.IsEmpty || r.Left<a.Card.Left-1 || r.Right>a.Card.Right+1 || r.Bottom>a.Card.Bottom+1 ||
                           r.Top<a.Card.Top || Parse(b.Current.Name,out key)<0 || !IsOpen(b))continue;
                        ((ExpandCollapsePattern)b.GetCurrentPattern(ExpandCollapsePattern.Pattern)).Collapse();
                        break;
                    }
                }
            }
        }
        readonly Layer panel=new Layer(false);
        readonly Timer timer=new Timer{Interval=160};
        Anchor owner;
        Menu menu;
        bool loading,disposed,dragging;
        int highlight,ttl;
        double scale;
        internal Effort(){
            timer.Tick+=delegate {if(!InHost(owner) || --ttl<1)Close();};
            panel.MouseDown+=delegate(object sender,MouseEventArgs e){
                if(e.Button!=MouseButtons.Left || menu==null || e.Y<34*scale){Close();return;}
                dragging=true;panel.Capture=true;Move(e.X);
            };
            panel.MouseMove+=delegate(object sender,MouseEventArgs e){if(dragging)Move(e.X);};
            panel.MouseUp+=delegate(object sender,MouseEventArgs e){
                if(!dragging || menu==null)return;
                Move(e.X);
                var data=menu;var anchor=owner;
                var tier=data.Choices.Keys.ElementAt(highlight);
                Close();
                if(tier==data.Level)return;
                Task.Run(delegate{
                    try {
                        string a;
                        var item=data.Choices[tier];
                        if(InHost(anchor) && Available(data.Button) &&
                           Parse(data.Button.Current.Name,out a)==data.Level && a==data.Name &&
                           Option(data,item)==tier && InHost(anchor)) Invoke(item);
                    }catch(Exception){}
                });
            };
        }
        void Move(int x){
            highlight=Detent(x/scale,menu.Choices.Count);ttl=65;Draw();
        }
        internal static int Detent(double x,int count) {
            return Math.Max(0,Math.Min(count-1,(int)Math.Round((x-22)*(count-1)/212)));
        }
        void Close(){timer.Stop();dragging=false;panel.Capture=false;panel.Hide();menu=null;}
        internal async void Open(Anchor a){
            if(loading || disposed || !InHost(a) || !a.Fresh)return;
            if(panel.Visible){Close();return;}
            loading=true;owner=a;
            try{menu=await Task.Run(()=>Find(a));}catch(Exception){menu=null;}
            loading=false;
            if(disposed || !InHost(a))return;
            scale=Math.Min(Win.GetDpiForWindow(a.Host)/96.0,a.Card.Width/256.0);
            highlight=menu==null?0:menu.Choices.Keys.ToList().IndexOf(menu.Level);
            ttl=menu==null?18:65;
            Draw(); timer.Start();
        }
        void Draw(){
            using(var bmp=new Bitmap((int)Math.Ceiling(256*scale),(int)Math.Ceiling(88*scale)))
            using(var g=Graphics.FromImage(bmp))
            using(var bg=new SolidBrush(Color.FromArgb(252,42,42,46)))
            using(var accent=new SolidBrush(Color.FromArgb(241,180,137)))
            using(var font=new Font("Microsoft YaHei UI",12,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var shape=new GraphicsPath()){
                g.ScaleTransform((float)scale,(float)scale);g.SmoothingMode=SmoothingMode.AntiAlias;
                shape.AddArc(0,0,28,28,180,90);shape.AddArc(228,0,28,28,270,90);
                shape.AddArc(228,60,28,28,0,90);shape.AddArc(0,60,28,28,90,90);shape.CloseFigure();
                g.FillPath(bg,shape);
                g.DrawString("思考强度",font,Brushes.White,16,13);
                if(menu==null)g.DrawString("未识别同模型档位，请用原生菜单",font,Brushes.LightGray,16,46);
                else {
                    var steps=menu.Choices.Keys.ToArray();
                    g.DrawString(Tiers[steps[highlight]],font,accent,184,13);
                    float end=22+212f*highlight/(steps.Length-1);
                    for(int i=0;i<=53;i++){
                        float x=22+i*4;
                        for(int j=-2;j<=2;j++)
                            g.FillEllipse(x<=end?accent:Brushes.Gray,x-1,55+j*4,2,2);
                    }
                    g.FillRectangle(Brushes.White,end-3,44,6,24);
                    g.FillEllipse(Brushes.White,end-3,41,6,6);g.FillEllipse(Brushes.White,end-3,65,6,6);
                }
                panel.Present(bmp,new Point(owner.Card.Right-bmp.Width,owner.Card.Top-bmp.Height-6));
            }
        }
        public void Dispose(){disposed=true;timer.Dispose();panel.Dispose();}
    }
}
