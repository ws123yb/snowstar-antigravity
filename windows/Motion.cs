using System;

namespace Snowstar {
    public enum Pose {Walk0,Walk1,Walk2,Walk3,Happy,Nap,Run0,Run1,Run2,Run3,Jump,Idle,Read}

    public sealed class Motion {
        public double Position=.28, Lift, StarX=.60;
        public int Direction=1, Look;
        public Pose Frame=Pose.Idle;
        public bool Sleeping, Dragging, Quiet;
        public double Speed=1;
        private double nextBreak=18,readingUntil;
        public double HeartUntil, DashUntil, RestUntil, JumpUntil, HoverUntil;
        private double steps, lastPat=-2;
        public static double Clamp(double x) {return Math.Max(0,Math.Min(1,x));}
        public void Pat(double now) {
            if(Dragging || Sleeping || now<lastPat+1.15 || JumpUntil>now || DashUntil>now) return;
            lastPat=now; HeartUntil=now+1.03; RestUntil=now+1.1;
        }
        public void Jump(double now) {
            Sleeping=false; DashUntil=0; JumpUntil=now+.71;
            HeartUntil=now+.95; RestUntil=now+.88;
        }
        public void Chase(double now) {
            readingUntil=0;
            Sleeping=false; JumpUntil=HeartUntil=RestUntil=HoverUntil=0;
            Direction=Position>.5?-1:1; DashUntil=now+1.75; steps=0;
        }
        public void Sleep(bool value) {
            Sleeping=value;
            HeartUntil=DashUntil=JumpUntil=RestUntil=HoverUntil=0;
        }
        public void Drag(double x) {
            Sleep(false); Dragging=true; Position=Clamp(x);
        }
        public void Drop(double now) {Dragging=false; RestUntil=now+.75;}
        public void Tick(double now,double dt,double span,double height) {
            dt=Math.Max(0,Math.Min(dt,.1)); Lift=0;
            if(Dragging){Frame=Pose.Jump; Lift=height*.08;}
            else if(Sleeping) Frame=Pose.Nap;
            else if(now<JumpUntil) {
                double t=Clamp((JumpUntil-now)/.71);
                Lift=height*1.74*t*(1-t); Frame=Pose.Jump;
            } else if(now<HeartUntil) Frame=Pose.Happy;
            else if(now<RestUntil || now<HoverUntil) Frame=Pose.Idle;
            else if(now>=DashUntil && (Quiet || now<readingUntil || now>nextBreak)) {
                if(now>nextBreak){nextBreak=now+22;readingUntil=now+3.6;}
                Frame=Pose.Read;
            }
            else {
                bool run=now<DashUntil;
                double distance=dt*height*(run?2.45:.86*Speed);
                steps+=distance/height*(run?4.15:6.6);
                Position+=Direction*distance/Math.Max(1,span);
                if(Position<=0 || Position>=1) {
                    Position=Clamp(Position);
                    Direction=Position==0?1:-1;
                    if(!run) RestUntil=now+.72;
                }
                Frame=(Pose)((int)steps%4+(run?6:0));
            }
            double target=Direction*(now<DashUntil?.80:.62);
            StarX+=(target-StarX)*(1-Math.Exp(-dt*10));
        }
    }
}
