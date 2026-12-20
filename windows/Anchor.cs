using System;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Windows.Automation;
using System.Runtime.InteropServices;

namespace Snowstar {
    internal static class Win {
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RectangleEdges bounds);
        [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr hwnd, out int id);
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [StructLayout(LayoutKind.Sequential)]
        public struct RectangleEdges {
            public int Left,Top,Right,Bottom;
            public Rectangle Value {get { return Rectangle.FromLTRB(Left,Top,Right,Bottom); }}
        }
        public static bool IsApp(IntPtr h) {
            if(h==IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h)) return false;
            int id;
            GetWindowThreadProcessId(h,out id);
            try {using(var p=Process.GetProcessById(id)) return String.Equals(p.ProcessName,"Antigravity",StringComparison.OrdinalIgnoreCase);}
            catch(ArgumentException){return false;}
            catch(InvalidOperationException){return false;}
        }
    }

    internal sealed class Anchor {
        public readonly IntPtr Host;
        public readonly Rectangle Window, Card, Entry;
        public readonly long Stamp;
        public Anchor(IntPtr host, Rectangle window, Rectangle card, Rectangle entry=default(Rectangle)) {
            Host=host; Window=window; Card=card; Entry=entry; Stamp=Stopwatch.GetTimestamp();
        }
        public bool Fresh {get {return (Stopwatch.GetTimestamp()-Stamp)<Stopwatch.Frequency*2;}}
    }

    // Run UIA calls off the drawing thread. No names, values, text, screenshots,
    // keystrokes, focus changes or input injection are needed to track the card.
    internal sealed class Locator {
        public volatile Anchor Latest;
        private AutomationElement cached;
        private IntPtr host;
        private int lookups;
        private static readonly Condition fields=new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ComboBox),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));

        private static bool Has(string styles,string token) {
            return (" "+styles+" ").Contains(" "+token+" ");
        }
        private static Rectangle Bounds(AutomationElement element) {
            var b=element.Current.BoundingRectangle;
            if(b.IsEmpty || b.Width<1 || b.Height<1 || b.Width>32000 || b.Height>32000) return Rectangle.Empty;
            return Rectangle.FromLTRB((int)Math.Round(b.Left),(int)Math.Round(b.Top),(int)Math.Round(b.Right),(int)Math.Round(b.Bottom));
        }
        public static bool Valid(Rectangle frame, Rectangle field, Rectangle card) {
            return field.Width>=140 && field.Height>=12 && frame.IntersectsWith(card) &&
                card.Width>=field.Width-2 && card.Width<=field.Width+110 &&
                card.Left<=field.Left+2 && card.Top<=field.Top+2 && card.Bottom>=field.Bottom+15 &&
                card.Bottom>frame.Top+frame.Height*.48 && card.Bottom<=frame.Bottom+5 &&
                card.Top>frame.Top+65 && card.Height<=frame.Height*.88;
        }
        private Rectangle lastCard,entry;
        private int refresh;
        static readonly Condition buttons=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button);
        // Fit between native footer controls, leaving the model selector itself clickable.
        internal static Rectangle EntryBounds(Rectangle card,Rectangle[] controls,double scale) {
            int width=(int)Math.Round(112*scale),height=(int)Math.Round(26*scale);
            int gap=(int)Math.Ceiling(6*scale);
            var model=Rectangle.Empty;
            foreach(var b in controls) {
                if(b.Top<card.Bottom-42*scale || b.Left>card.Left+card.Width*.4 ||
                    b.Width<52*scale || b.Height<height*.72 || !card.Contains(b))continue;
                if(model.IsEmpty || b.Left<model.Left)model=b;
            }
            if(!model.IsEmpty){
                int right=card.Right;
                foreach(var b in controls)
                    if(b.Right>model.Right && b.Bottom>model.Top && b.Top<model.Bottom)
                        right=Math.Min(b.Left,right);
                if(right-model.Right>=width+gap*2)
                    return new Rectangle(model.Right+gap,model.Top+(model.Height-height)/2,width,height);
            }
            // Narrow layout or collapsed model selector. Keep clear of the editor.
            return new Rectangle(card.Right-width-gap,card.Top-height-gap,width,height);
        }
        Anchor Located(IntPtr hwnd,Rectangle frame,Rectangle card,bool force) {
            if(force || card!=lastCard || ++refresh>=5){
                double scale=Win.GetDpiForWindow(hwnd)/96.0;
                var row=new System.Collections.Generic.List<Rectangle>();
                try{
                    foreach(AutomationElement el in cached.FindAll(TreeScope.Descendants,buttons)){
                        var b=Bounds(el);
                        if(!b.IsEmpty && !el.Current.IsOffscreen)row.Add(b);
                    }
                }catch(ElementNotAvailableException){row.Clear();}
                entry=EntryBounds(card,row.ToArray(),scale);
                lastCard=card;refresh=0;
            }
            return new Anchor(hwnd,frame,card,entry);
        }
        public Anchor Find(IntPtr hwnd) {
            Win.RectangleEdges wr;
            if(!Win.IsApp(hwnd) || !Win.GetWindowRect(hwnd,out wr)) return null;
            Rectangle frame=wr.Value;
            if(host!=hwnd) {host=hwnd; cached=null;}
            if(cached!=null && ++lookups%18!=0) {
                if(!cached.Current.IsOffscreen) {
                    var b=Bounds(cached);
                    if(frame.Contains(b) && b.Width>142 && b.Height>38 && b.Top>frame.Top+65)
                        return Located(hwnd,frame,b,false);
                }
            }
            cached=null;
            var root=AutomationElement.FromHandle(hwnd);
            if(root==null) return null;
            var candidates=root.FindAll(TreeScope.Descendants,fields);
            AutomationElement best=null;
            int score=Int32.MinValue;
            Rectangle card=Rectangle.Empty;
            foreach(AutomationElement input in candidates) {
                if(input.Current.IsOffscreen || !input.Current.IsKeyboardFocusable) continue;
                Rectangle field=Bounds(input);
                if(field.Width<140 || field.Bottom<frame.Top+frame.Height*.35) continue;
                var node=input;
                AutomationElement match=null;
                for(int i=0;i<12;i++) {
                    node=TreeWalker.RawViewWalker.GetParent(node);
                    if(node==null) break;
                    string css=node.Current.ClassName;
                    bool outer=Has(css,"bg-card-border");
                    if(!outer && !Has(css,"bg-card")) continue;
                    Rectangle b=Bounds(node);
                    if(!Valid(frame,field,b)) continue;
                    match=node;
                    if(outer) break;
                }
                if(match==null) continue;
                Rectangle found=Bounds(match);
                int weight=found.Bottom+found.Width/12+(input.Current.HasKeyboardFocus?10000:0);
                if(weight>score){best=match; card=found; score=weight;}
            }
            if(best==null) return null;
            cached=best;
            return Located(hwnd,frame,card,true);
        }
        public void Start() {
            var worker=new Thread(delegate() {
                while(true) {
                    try { Latest=Find(Win.GetForegroundWindow()); }
                    catch(Exception) {cached=null; Latest=null;}
                    Thread.Sleep(Latest==null ? 410 : 125);
                }
            });
            worker.IsBackground=true;
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }
    }
}
