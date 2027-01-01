using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        Piece crown;
        bool holdingCrown;
        static readonly V CrownSeat=P(0,.083f,-.016f);

        bool CeremonyPose(World world,Person p,float dt,float fraction)
        {
            var c=world.Court.ceremony;
            if(c==null || !p.Reached || p.Walking || p.battle>=0 || p.manual)return false;
            bool sovereign=p==world.King;
            if(sovereign?crown==null:!c.guests.Contains(p.id))return false;
            float t=c.started<0?0:(world.Now-c.started+fraction)/World.Hz;
            var sight=Coronation.Dais-p.Ground;
            ActionRig(p,dt,sovereign?180:(float)Math.Atan2(sight.x,sight.z)/Deg);
            if(sovereign)TakeCrown(t);
            else Cheer(t,world.Soldier(p));
            return true;
        }

        void TakeCrown(float t)
        {
            float kneel=Window(t,.58f,2.14f,5.6f,7.15f);
            float shift=Window(t,.04f,1.55f,6.18f,7.82f);
            float bow=Window(t,1.49f,2.6f,4.54f,5.71f);
            float wave=Window(t,7.96f,8.87f,10.82f,11.98f);
            float chest=Sin(t*2);
            ActionTorso(P(.03f*kneel,.898f-.397f*kneel+.005f*chest,-.074f*kneel),
                Rotation(-10*wave,2+14*bow+5*kneel),Rotation(19*wave*Sin(t*2.65f),13*bow-6*wave),15*kneel);
            PlaceLeg(0,P(-.159f,0,.056f+.262f*shift),-11);
            PlaceLeg(1,P(.171f,0,-.059f-.661f*shift),4,69*shift);
            // Carry the circlet clear of the brow before lowering it. Both hands
            // follow the same rim until it is resting on the animated head.
            var seat=Local(head.World(CrownSeat));
            float raise=Rise(t,2.43f,3.83f),over=Rise(t,3.55f,4.67f),settle=Rise(t,4.48f,5.07f);
            var lift=V.Lerp(P(0,1.096f-.397f*kneel,.413f),seat+P(0,.19f,.319f),raise);
            var centre=V.Lerp(lift,seat+Y(.178f*(1-settle)),over);
            crown.position=Here(centre);crown.rotation=Q.Slerp(frame,head.rotation,over);
            holdingCrown=crown.visible=true;crown.scale=size;
            float release=Rise(t,5.21f,6.46f);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                var rim=Local(crown.World(P(side*.174f,.023f,0)));
                var rest=P(side*.288f,.818f-.28f*kneel,.146f);
                var hand=V.Lerp(rim,rest,release)+X(side*.187f*Sin(release*Tau*.5f));
                if(i==1)hand=V.Lerp(hand,P(.373f+.126f*Sin(9*t),1.78f,.262f),wave);
                PlaceArm(i,hand,.48f);
            }
        }

        void Cheer(float t,bool guard)
        {
            float s=t-.07f*(person.id%6);
            float salute=Window(s,1.75f,2.63f,9.97f,11.25f);
            float clap=Window(s,5.05f,5.68f,10.54f,11.41f);
            float beat=.5f+.5f*Cos(s*Tau*(2.29f+.13f*(person.id%5))+person.id);
            float bow=Window(s,3.94f,4.89f,5.32f,6.37f);
            float nod=guard?10*bow:4*clap*beat;
            ActionTorso(P(0,.898f-.021f*bow+.004f*Sin(t*2+person.id),0),
                Rotation(0,guard?10*bow:3+nod),Rotation(0,3+nod-8*clap),3*bow);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                PlaceLeg(i,P(side*.141f,0,.037f*side),side*10);
                var hand=P(.283f*side,.824f,.114f);
                if(guard)
                {
                    if(i==1)hand=V.Lerp(hand,P(-.097f,1.279f,.282f),salute);
                }
                else hand=V.Lerp(hand,P(side*(.043f+.177f*beat),1.248f+.055f*beat,.398f),clap);
                PlaceArm(i,hand);
            }
        }
    }
}
