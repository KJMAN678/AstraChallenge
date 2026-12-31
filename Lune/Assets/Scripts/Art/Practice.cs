using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    readonly struct Drill
    {
        public const float Period=World.PracticeTicks/(float)World.Hz, CrossCut=3.06f, CrownCut=9.07f;
        public readonly bool crown;
        public readonly float fromHit,seconds,duration;
        public readonly int sequence;
        public Drill(World w,Person p,float fraction)
        {
            // A shift always finishes on a complete pair of swings. Keep this
            // calculation common to the actor, the straw and the moving post.
            long ticks=Math.Max(1L,p.next-p.begun);
            int pairs=Math.Max(1,(int)Math.Round(ticks/(double)World.Hz/Period));
            duration=pairs*Period;
            seconds=(w.Now-p.begun+fraction)*duration/ticks;
            int round=(int)Math.Floor(seconds/Period);
            float t=seconds-round*Period;
            crown=t>=5.96f;
            fromHit=t-(crown?CrownCut:CrossCut);
            sequence=2*round+(crown?1:0);
        }
        public float ImpactY(float height)=>crown?1.74f:.974f*height-.024f;
        public float Slash=>crown?0:.77f;
        public static float Kick(float t)=>t<0 || t>=1.52f?0:
            21.3f*Sin(17.7f*t)*(float)Math.Exp(-4.29f*t);
    }

    public sealed partial class Walker
    {
        readonly Piece greatsword;

        // Keys define the arc in the actor's local space. The edge, not the
        // point, is aimed at the target. Tangents do not overshoot the keys.
        readonly struct SwingKey
        {
            public readonly float t;
            public readonly V grip,angles;
            public SwingKey(float at,float x,float y,float z,float angle,float plane)
            {
                t=at;grip=P(x,y,z);angles=P(angle,plane,0);
            }
        }
        static readonly SwingKey[] diagonal={
            new SwingKey(-3.06f,.312f,.957f,.38f,-34,-14),
            new SwingKey(-2.459f,.324f,.971f,.355f,-34,-15),
            new SwingKey(-2.198f,.363f,1.016f,.425f,1,7),
            new SwingKey(-1.991f,.227f,1.107f,.45f,38,14),
            new SwingKey(-1.85f,.24f,1.169f,.437f,59,-4),
            new SwingKey(-1.32f,.362f,1.487f,.244f,103,9),
            new SwingKey(-.922f,.37f,1.675f,.122f,133,6),
            new SwingKey(-.649f,.39f,1.655f,.106f,141,3),
            new SwingKey(-.483f,.416f,1.698f,.138f,145,3),
            new SwingKey(-.346f,.404f,1.715f,.326f,132,7),
            new SwingKey(-.242f,.362f,1.612f,.545f,109,11),
            new SwingKey(-.161f,.356f,1.416f,.717f,80,17),
            new SwingKey(-.085f,.336f,1.185f,.802f,46,21),
            new SwingKey(-.026f,.288f,1.022f,.852f,13,19),
            new SwingKey(0,.227f,.975f,.857f,0,19),
            new SwingKey(.079f,.228f,.97f,.854f,-.31f,19),
            new SwingKey(.213f,.35f,.889f,.767f,-10,9),
            new SwingKey(.476f,.35f,.795f,.659f,-18,-8),
            new SwingKey(.835f,.33f,.818f,.575f,-20,-11),
            new SwingKey(1.114f,.352f,.893f,.494f,-16,-17),
            new SwingKey(1.406f,.392f,1.009f,.455f,4,2),
            new SwingKey(1.78f,.176f,1.206f,.469f,52,17),
            new SwingKey(2.18f,.048f,1.132f,.48f,55,-12),
            new SwingKey(2.61f,.056f,1.109f,.478f,48,-17),
        };
        static readonly SwingKey[] overhead={
            new SwingKey(-2.85f, .056f,1.109f,.478f,48,-17),
            new SwingKey(-2.383f, .074f,1.037f,.473f,39,-10),
            new SwingKey(-1.826f, .057f,1.362f,.503f,56,4),
            new SwingKey(-1.23f, .077f,1.846f,.313f,107,9),
            new SwingKey(-.848f, .046f,1.962f,.094f,145,7),
            new SwingKey(-.562f, .036f,1.927f,.072f,155,6),
            new SwingKey(-.424f, .034f,1.958f,.181f,158,5),
            new SwingKey(-.301f,.025f,1.951f,.391f,151,4),
            new SwingKey(-.196f,.035f,1.807f,.624f,129,3),
            new SwingKey(-.112f,.043f,1.66f,.797f,101,2),
            new SwingKey(-.066f,.045f,1.52f,.868f,73,-1),
            new SwingKey(-.024f,.038f,1.347f,.878f,47,-2),
            new SwingKey(0,.032f,1.295f,.868f,34.35f,-3),
            new SwingKey(.126f,.031f,1.289f,.867f,34.3f,-3),
            new SwingKey(.24f,.036f,1.228f,.811f,44,-3),
            new SwingKey(.54f,.062f,.977f,.75f,46,-4),
            new SwingKey(.796f,.093f,.974f,.643f,42,-7),
            new SwingKey(1.161f,.135f,1.158f,.551f,49,-10),
            new SwingKey(1.797f,.069f,1.192f,.499f,58,-14),
            new SwingKey(2.312f,.213f,1.101f,.476f,33,11),
            new SwingKey(2.701f,.316f,.999f,.47f,4,9),
            new SwingKey(3.185f,.309f,.945f,.389f,-33,-16),
            new SwingKey(3.546f,.312f,.957f,.38f,-34,-14),
        };
        static float Limited(float a,float b)
        {
            return a*b<=0?0:2*a*b/(a+b);
        }
        static V Slope(V a,V b,V c,float dt,float ds)
        {
            if(dt<.0001f || ds<.0001f)return default;
            V l=(b-a)/dt,r=(c-b)/ds;
            return P(Limited(l.X,r.X),Limited(l.Y,r.Y),Limited(l.Z,r.Z));
        }
        static void Swing(SwingKey[] keys,float time,out V grip,out V angles)
        {
            int a=0,b=keys.Length-1;
            while(a+1<b)
            {
                int m=(a+b)/2;
                if(keys[m].t<=time)a=m;else b=m;
            }
            var prev=keys[Math.Max(0,a-1)];var start=keys[a];var end=keys[b];
            var next=keys[Math.Min(keys.Length-1,b+1)];
            float dt=start.t-prev.t,span=end.t-start.t,ds=next.t-end.t;
            float s=Clamp((time-start.t)/span);
            V Sample(V l,V p,V q,V r)=>Cubic(p,q,Slope(l,p,q,dt,span),Slope(p,q,r,span,ds),s,span);
            grip=Sample(prev.grip,start.grip,end.grip,next.grip);
            angles=Sample(prev.angles,start.angles,end.angles,next.angles);
        }
        static V LimitReach(V grip,V shoulder)
        {
            V offset=grip-shoulder;
            return offset.LengthSquared()>.625f*.625f?shoulder+.625f*V.Normalize(offset):grip;
        }

        void SwordPractice(Drill move,int station)
        {
            float seconds=move.seconds;
            Spot towards=Town.StrawPost(station)-person.pos;
            float bearing=(float)Math.Atan2(towards.x,towards.z)/Deg;
            float turn=(bearing-person.heading+540)%360-180;
            float entry=Rise(seconds,.021f,.79f);
            yaw=person.heading+turn*Rise(seconds,.115f,.741f);
            frame=Rotation(yaw);
            origin.Y=-.024f;
            float t=move.fromHit;
            bool crown=move.crown;
            float ready=entry*(1-Rise(seconds,move.duration-.51f,move.duration));
            float loaded=Window(t,-2.2f,-.927f,-.523f,-.085f)*ready;
            float lifted=Window(t,-1.958f,-.658f,-.339f,.008f)*ready;
            float planted=Window(t,-.656f,-.148f,.993f,1.625f)*ready;
            float drive=Window(t,-.509f,-.046f,.506f,1.395f)*ready;
            float reach=Window(t,-.347f,.058f,.437f,1.282f)*ready;
            float down=Window(t,-.154f,.182f,.46f,1.13f)*ready;
            float twist=Window(t,-.467f,.127f,.383f,1.57f)*ready;
            float pull=Window(t,.487f,1.19f,1.341f,1.957f)*ready;
            float exhale=Window(t,1.378f,2.17f,2.259f,2.86f);
            float air=Sin(seconds*3.437f);
            float hard=Window(t,-.266f,.149f,.299f,.927f);
            float settle=Window(t,.012f,.128f,.166f,.513f);
            float fatigue=crown?Rise(t,1.959f,3.058f):1-Rise(t,-2.917f,-2.286f);
            float gasp=.006f*air+.022f*exhale;
            float weight=Window(t,-1.979f,-.786f,-.709f,-.305f);
            float hip=.896f-.061f*ready-(crown?.051f:.095f)*weight-.051f*drive
                -(crown?.037f:.092f)*down-.022f*settle+.008f*lifted+gasp;
            V basePos=P(.052f*loaded+.019f*drive-.035f*pull,hip,
                         -.137f*loaded+.211f*drive+.068f*reach-.065f*pull);
            float waist=6*ready+(crown?12:46)*loaded+(crown?-7:-24)*twist-7*pull;
            float pitch=2+3*ready-(crown?15:9)*lifted+(crown?5:20)*reach+2*settle-6*pull+3*exhale+7*fatigue;
            float side=(crown?2:-10)*loaded+(crown?-2:-7)*hard;
            var chest=Rotation(waist,pitch,side);
            var headAim=Rotation(-waist*.83f,-pitch*.74f-(crown?12:5)*lifted+7*down+air-3*pull+8*fatigue,-side*.73f);
            float kick=Drill.Kick(t);
            var cloth=Rotation(-.55f*waist+7*lifted,10+8*loaded+47*hard-.78f*pitch-.55f*kick,
                               5*lifted-14*hard+3*Sin(4*seconds));
            Trunk(basePos,chest,headAim,cloth);
            // The lead foot lands before the sword accelerates. The heel of
            // the trailing foot rolls around the toe, releasing the hips.
            float stepping=Sin(Tau*.5f*planted), piv=Sin(Tau*.5f*ready);
            float lead=ready*.162f+.023f;
            PlaceLeg(1,P(.115f+.094f*ready+.04f*planted,.154f*stepping+.082f*piv,lead+.399f*planted),
                     6+12*ready-12*planted,-13*stepping);
            PlaceLeg(0,P(-.112f-.09f*ready,.042f*piv,-.019f-.177f*ready),
                     -9-33*ready+13*drive,21*drive);

            Swing(crown?overhead:diagonal,t,out var grip,out var angles);
            grip+=Y(gasp);
            // The target stays full size. Shorter students stand nearer to it
            // and lift the edge to the same crown, keeping the elbows bent.
            if(crown)
            {
                float rise=1.616f/size-1.295f;
                float run=Town.DrillReach-.868f;
                float span=(float)Math.Sqrt(run*run+rise*rise);
                // A shorter student hits farther down the taper. Clear the
                // rebound of the crown as the wrists draw the blade back.
                float width=.075f+(.986f-span)*.044f;
                float tangent=(float)(Math.Atan2(rise,run)+Math.Asin((.186f/size+width)/span));
                angles.X+=(tangent/Deg-34.35f)*Window(t,-.314f,-.075f,.91f,1.52f)
                         +1.1f*Window(t,.135f,.205f,.325f,.494f);
            }
            else
            {
                grip.X+=.14f*(1/size-1)*Window(t,-.279f,-.057f,.31f,.68f)
                       +Math.Max(0,.96f-size)*.17f*Window(t,1.14f,1.34f,1.48f,1.71f);
            }
            float angle=angles.X*Deg,bank=angles.Y*Deg;
            V across=P(Sin(bank),Cos(bank),0);
            V blade=Z(Cos(angle))+across*Sin(angle);
            V edge=across*Cos(angle)-Z(Sin(angle));
            V sr=Local(body.World(P(.24f,.433f,0)));
            V sl=Local(body.World(P(-.24f,.433f,0)));
            V gap=blade*TrainingBlade.Grip;
            for(int j=0;j<5;j++)
            {
                grip=LimitReach(grip,sr);
                grip=LimitReach(grip,sl+gap);
            }
            V actual=PlaceArm(1,grip,.182f+.188f*lifted);
            PlaceArm(0,actual-gap,.243f+.26f*lifted);
            float roll=Window(t,-1.44f,-.844f,-.328f,-.125f)*(crown?-16:-10);
            edge=V.Transform(edge,Q.CreateFromAxisAngle(blade,roll*Deg));
            greatsword.position=Palm(1);
            greatsword.scale=size;
            greatsword.rotation=frame*Along(blade,edge);
        }
    }
}
