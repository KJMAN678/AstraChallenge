using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        static Q HoopTilt(int side)=>Rotation(-6*side,-17,0);
        static V RimOffset(int side)=>V.Transform(Y(HoopRadius),HoopTilt(side));
        void PoseHoop(int k,float t)
        {
            var prop=rings[k];
            prop.scale=size;
            int n=act.Latest(k,t);
            int hand=Cascade.Hand(n);
            int s=2*hand-1;
            if(n>=0 && t<act.Land(n))
            {
                float air=act.Air(n);
                float elapsed=t-act.Toss(n),u=elapsed/air;
                V a=act.Release(s,n)+RimOffset(s);
                V b=Cascade.Receive(-s)+RimOffset(-s);
                V centre=V.Lerp(a,b,u)+Y(4.905f*elapsed*(air-elapsed));
                prop.position=Here(centre);
                float rim=Sin(u*Tau*.5f);
                Q turn=Q.Slerp(HoopTilt(s),HoopTilt(-s),u);
                prop.rotation=frame*turn*Rotation(s*rim*(n==act.high?31:14),rim*7,
                    s*(n==act.high?720:360)*u);
                return;
            }
            // Before the third throw and after the last catch two rings are
            // fanned about one palm, never snapped between arms.
            int holding=1-hand;
            int side=2*holding-1;
            float fan=0;
            if(k!=1 && t<act.Toss(2))
            {
                if(k==0)fan=1-Rise(t,act.Toss(0)-.38f,act.Toss(0));
                if(k==2)fan=-(1-Rise(t,act.Toss(2)-.37f,act.Toss(2)));
            }
            int tail=(act.count-1)%3;
            if(k==(tail+1)%3 && t>=act.Land(act.count-3))fan=Rise(t,act.final-.63f,act.final-.13f);
            if(k==tail && t>=act.final)fan=-Rise(t,act.final,act.final+.22f);
            float bow=Window(t,act.final+1.04f,act.final+1.89f,act.final+2.4f,act.final+3.01f);
            var rot=HoopTilt(side)*Rotation(fan*13,fan*17+bow*22,-side*(fan*37+bow*32));
            prop.rotation=frame*rot;
            prop.position=Palm(holding)+V.Transform(P(0,HoopRadius,fan*.021f)*size,prop.rotation);
        }

        void PerformRings(float t,float duration)
        {
            if(act==null || Math.Abs(act.duration-duration)>.01f)act=new Cascade(duration);
            float beat=act.Phase(t),wave=beat*Tau*.5f;
            float foot=Window(t,.17f,.64f,act.final+2.58f,act.final+3.2f);
            float active=Window(t,1.23f,act.Toss(0),act.final,act.final+.64f);
            float grand=act.Toss(act.high);
            float sky=Window(t,grand-.13f,grand+.24f,grand+.86f,grand+1.42f);
            float bow=Window(t,act.final+1.08f,act.final+1.91f,act.final+2.32f,act.final+3.06f);
            float prepare=Window(t,grand-.50f,grand-.17f,grand-.16f,grand+.07f);
            float flourish=Window(t,.16f,.70f,1.03f,1.52f)+Window(t,act.final+.13f,act.final+.72f,act.final+1.09f,act.final+1.51f);
            float lateral=-active*Cos(wave-.54f);
            float down=active*(.5f+.5f*Cos(2*wave-2.73f))*(1-sky*.51f);
            float rebound=.048f*Window(t,act.final-.15f,act.final+.073f,act.final+.14f,act.final+.36f);
            V hip=P(.052f*lateral,.895f-.044f*foot-.044f*down+.012f*flourish-.085f*prepare-.055f*bow-rebound,
                    -.034f-.064f*bow-.034f*prepare);
            var torso=Rotation(-8*lateral+7*flourish,3+4*down-6*sky+12*prepare+48*bow-5*flourish,
                -4*lateral-3*flourish);
            var neck=Rotation(21*lateral-6*flourish,-3-12*active-14*sky-7*prepare+17*bow+3*Sin(2*wave)*active,
                3*lateral-3*flourish);
            Trunk(hip,torso,neck,Q.Identity);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float start=i==1?.16f:.35f;
                float stance=Window(t,start,start+.32f,act.final+2.62f+start,act.final+2.92f+start);
                float lift=.081f*Sin(stance*Tau*.5f);
                float heel=active*9*Clamp(-side*lateral)+6*flourish;
                PlaceLeg(i,P(side*(.106f+.102f*stance),lift,side*(.018f+.048f*stance)),side*(7+10*stance),heel);
                PlaceArm(i,act.path[i].At(t),.19f);
            }
            for(int k=0;k<3;k++)PoseHoop(k,t);
        }
    }
}
