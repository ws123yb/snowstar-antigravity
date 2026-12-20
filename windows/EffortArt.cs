// B style, ported from AGY Claude Style's Codex effort control.
// MIT · 0DNANCY and dsh-codex-effort-slider contributors. See THIRD_PARTY_NOTICES.txt.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Snowstar {
    internal sealed partial class Effort {
        const float TrackLeft=17, TrackTop=45.5f, TrackWidth=270, Diameter=28, Mid=TrackTop+14;
        // Vertical slots from the reference's 22-particle distribution.
        static readonly int[] Slots={11,19,14,2,21,9,17,12,20,8,7,15,10,18,6,5,13,1,16,4,3,0};
        static readonly Color Blue=Color.FromArgb(77,147,248),Purple=Color.FromArgb(147,51,234);
        static double Unit(double x){return Math.Max(0,Math.Min(1,x));}
        static double Variation(int index,int salt){
            return ((unchecked((uint)((index+1)*salt)*2654435761u)>>8)%1000)*.001;
        }
        static Color Mix(Color a,Color b,double t) {
            t=Unit(t);
            return Color.FromArgb((int)Math.Round(a.R+(b.R-a.R)*t),(int)Math.Round(a.G+(b.G-a.G)*t),(int)Math.Round(a.B+(b.B-a.B)*t));
        }
        static void Stars(Graphics g,float width,double t,double energy,double progress){
            using(var brush=new SolidBrush(Color.White)){
                for(int i=0;i<Slots.Length;i++){
                    double amount=Unit((progress-i/(double)Slots.Length)/.22);
                    if(amount<=0)break;
                    double period=2*(.92+.16*Variation(i,29));
                    double phase=(t/period+(i+1)*.6180339887498949+Variation(i,53)*.03)%1;
                    float x=TrackLeft+width*(float)(1-phase);
                    float y=TrackTop+Diameter*(.08f+.04f*Slots[i]);
                    double opacity=amount*(.6+.4*energy)*Unit(Math.Min(phase,1-phase)/.06);
                    float r=(float)(1.5*(.5+.5*Variation(i,61))*(.45+.55*progress));
                    for(int k=3;k>0;k--){
                        float blur=r*(1+k);
                        brush.Color=Color.FromArgb((int)(opacity*(48-12*k)),216,180,254);
                        g.FillEllipse(brush,x-blur,y-blur,2*blur,2*blur);
                    }
                    brush.Color=Color.FromArgb((int)(opacity*255),245,243,255);
                    g.FillEllipse(brush,x-r,y-r,r*2,r*2);
                }
            }
        }
        static void Energy(Graphics g,float width,double gain,double elapsed,bool animated) {
            if(gain<=0)return;
            int opacity=(int)(gain*255);
            var area=new RectangleF(TrackLeft,TrackTop,width,Diameter);
            using(var energy=new LinearGradientBrush(area,Blue,Purple,0f)){
                energy.InterpolationColors=new ColorBlend(4){
                    Positions=new[]{0f,.30f,.62f,1f},
                    Colors=new[]{Color.FromArgb(opacity,59,17,120),Color.FromArgb(opacity,109,40,217),
                        Color.FromArgb(opacity,147,51,234),Color.FromArgb(opacity,192,132,252)}};
                g.FillRectangle(energy,area);
            }
            if(!animated)return;
            area.X+=width*(float)(1-2*((elapsed/2.4)%1));
            using(var wave=new LinearGradientBrush(area,Color.Transparent,Color.Transparent,10f)){
                wave.InterpolationColors=new ColorBlend(5){
                    Positions=new[]{0f,.18f,.5f,.82f,1f},
                    Colors=new[]{Color.Transparent,Color.Transparent,Color.FromArgb((int)(gain*77),Color.White),
                        Color.Transparent,Color.Transparent}};
                g.FillRectangle(wave,area);
            }
        }
        static void Track(Graphics g,int count,int selected,double p,double gain,double stars,double elapsed,bool animated) {
            float x=Padding+Span*(float)p,width=x-TrackLeft;
            using(var brush=new SolidBrush(Color.White))
            using(var bar=Round(TrackLeft,TrackTop,TrackWidth,Diameter,14)){
                for(int i=12;i>=1 && gain>0;i--){
                    float d=(float)(i*gain);
                    brush.Color=Color.FromArgb((int)((13-i)*gain),168,85,247);
                    using(var glow=Round(TrackLeft-d,TrackTop-d,TrackWidth+d*2,Diameter+d*2,14+d))
                        g.FillPath(brush,glow);
                }
                brush.Color=Color.FromArgb(47,48,55);g.FillPath(brush,bar);
                var saved=g.Save();
                g.SetClip(bar);
                g.SetClip(new RectangleF(TrackLeft,TrackTop,width,Diameter),CombineMode.Intersect);
                Color end=p<2.0/3?Mix(Blue,Purple,p*3-1):Mix(Purple,Color.FromArgb(76,29,149),p*3-2);
                using(var fill=new LinearGradientBrush(new PointF(TrackLeft,Mid),new PointF(x,Mid),Blue,end))
                    g.FillRectangle(fill,TrackLeft,TrackTop,width,Diameter);
                Energy(g,width,gain,elapsed,animated);
                if(gain>0 && count>2)Stars(g,width,stars,gain,Unit((p*(count-1)-1)/(count-2)));
                g.Restore(saved);
                for(int i=0;i<count;i++){
                    float tick=Padding+Span*i/(float)(count-1);
                    brush.Color=Color.FromArgb(i<=selected?140:71,Color.White);
                    g.FillEllipse(brush,tick-1.5f,Mid-1.5f,3,3);
                }
                for(int i=4;i>=1;i--){
                    brush.Color=Color.FromArgb(27-5*i,Color.Black);
                    g.FillEllipse(brush,x-14-i,TrackTop+1-i,Diameter+i*2,Diameter+i*2);
                }
                g.FillEllipse(Brushes.White,x-14,TrackTop,Diameter,Diameter);
            }
        }
        // The shadow has a separate click-through surface, painted once on open.
        internal static Bitmap Shadow(double scale,int h){
            var shade=new Bitmap((int)Math.Ceiling((Width+96)*scale),(int)Math.Ceiling((h+96)*scale));
            using(var g=Graphics.FromImage(shade))
            using(var ink=new SolidBrush(Color.Black)){
                g.ScaleTransform((float)scale,(float)scale);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                for(int i=46;i>=-32;i-=2){
                    int alpha=(int)Math.Round(8*Math.Exp(-i*i/960.0));
                    if(alpha==0)continue;
                    ink.Color=Color.FromArgb(alpha,Color.Black);
                    float r=Math.Min(Math.Max(6,14+i),(h+i*2)/2f);
                    using(var shape=Round(48-i,48-i,Width+2*i,h+2*i,r))g.FillPath(ink,shape);
                }
            }
            return shade;
        }
        internal static Bitmap Slider(double scale,int[] steps,int selected,string status,
                double position=-1,double stars=0,double elapsed=0,bool animated=true){
            int height=steps==null?75:90;
            var bmp=new Bitmap((int)Math.Ceiling(Width*scale),(int)Math.Ceiling(height*scale));
            double p=steps==null?0:position<0?(double)selected/(steps.Length-1):Unit(position);
            double gain=Unit((3*p-1)/2);
            using(var g=Graphics.FromImage(bmp))
            using(var bg=new LinearGradientBrush(new PointF(0,0),new PointF(0,height),Color.FromArgb(28,30,38),Color.FromArgb(20,22,29)))
            using(var edge=new Pen(Color.FromArgb(56,57,65)))
            using(var label=new Font("Microsoft YaHei UI",13,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var value=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
            using(var small=new Font("Microsoft YaHei UI",11,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var right=new StringFormat{Alignment=StringAlignment.Far})
            using(var shape=Round(.5f,.5f,Width-1,height-1,13.5f))
            using(var ink=new SolidBrush(Color.FromArgb(221,222,227))){
                g.ScaleTransform((float)scale,(float)scale);
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                g.FillPath(bg,shape);g.DrawPath(edge,shape);
                if(gain>0){
                    edge.Color=Color.FromArgb((int)(41+87*gain),168,85,247);
                    using(var ring=Round(1.5f,1.5f,Width-3,height-3,12.5f))g.DrawPath(edge,ring);
                }
                g.DrawString("思考强度",label,ink,15,14);
                if(steps==null){g.DrawString(status,label,ink,15,40);return bmp;}
                ink.Color=Color.FromArgb(151,157,174);
                g.DrawString(status,small,ink,76,16);
                ink.Color=Mix(Blue,Color.FromArgb(139,92,246),gain);
                g.DrawString(Tiers[steps[selected]],value,ink,Width-15,12,right);
                Track(g,steps.Length,selected,p,gain,stars,elapsed,animated);
            }
            return bmp;
        }
    }
}
