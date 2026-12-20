using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Snowstar {
    internal sealed partial class Effort {
        readonly Layer entry=new Layer(false);
        Anchor latest;
        Rectangle displayed;
        string caption;
        bool hover,paintedHover;
        internal void HideEntry(){
            latest=null;
            if(entry.Visible)entry.Hide();
            if(panel.Visible)Close();
        }
        internal int ReservedWidth(Rectangle card){
            return entry.Visible && displayed.Bottom<=card.Top ? card.Right-displayed.Left : 0;
        }
        void BindEntry(){
            entry.Text="Snowstar · 思考强度";
            entry.AccessibleName="思考强度";
            entry.AccessibleRole=AccessibleRole.PushButton;
            entry.MouseEnter+=delegate{hover=true;};
            entry.MouseLeave+=delegate{hover=false;};
            entry.MouseUp+=EntryRelease;
        }
        internal void EntryRelease(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left && entry.ClientRectangle.Contains(e.Location))
                Open(latest);
        }
        internal void ShowEntry(Anchor a){
            latest=a;
            if(a.Entry.IsEmpty)return;
            if(panel.Visible && (a.Host!=owner.Host || a.Card!=owner.Card))Close();
            string title=loading?"读取中…":"思考强度";
            if(entry.Visible && displayed==a.Entry && paintedHover==hover && caption==title)return;
            displayed=a.Entry;paintedHover=hover;caption=title;
            using(var bmp=EntryImage(displayed.Size,title,hover || loading))
                entry.Present(bmp,displayed.Location);
        }
        internal static Bitmap EntryImage(Size size,string title,bool active) {
            var bmp=new Bitmap(size.Width,size.Height);
            using(var g=Graphics.FromImage(bmp))
            using(var back=new SolidBrush(active?Color.FromArgb(49,47,78):Color.FromArgb(34,35,51)))
            using(var line=new Pen(active?Color.FromArgb(163,142,255):Color.FromArgb(85,83,129)))
            using(var tint=new LinearGradientBrush(new PointF(10,0),new PointF(26,0),Color.FromArgb(107,178,255),Color.FromArgb(201,145,255)))
            using(var path=Round(.5f,.5f,111,25,9))
            using(var ink=new SolidBrush(Color.FromArgb(235,236,255)))
            using(var chevron=new Pen(Color.FromArgb(178,180,221),1.5f))
            using(var text=new Font("Microsoft YaHei UI",12,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(size.Width/112f,size.Height/26f);
                g.FillPath(back,path);g.DrawPath(line,path);
                for(int i=0;i<4;i++)using(var bar=Round(11+i*4,15-i*3,2.6f,5+i*3,1.3f))g.FillPath(tint,bar);
                g.DrawString(title,text,ink,new PointF(58,13),center);
                chevron.LineJoin=LineJoin.Round;
                g.DrawLines(chevron,new[]{new PointF(93,11),new PointF(97,15),new PointF(101,11)});
            }
            return bmp;
        }
    }
}
