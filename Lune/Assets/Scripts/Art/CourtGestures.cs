using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        float SeatReach=>Clamp((size-.79f)/.21f);
        float ThroneDepth=>.135f+.165f*SeatReach;
        void RestOnThrone(int i,float weight,float greeting)
        {
            int side=2*i-1;
            // Turn the knees and toes out together. Both heels clear the
            // dais, with one boot slightly ahead of the other.
            var sole=P(side*(.31f+.095f*SeatReach),0,(ThroneDepth+.113f+.025f*SeatReach+side*.017f)/size);
            var start=Local(feet[i].position)-Y(.104f);
            PlaceLeg(i,V.Lerp(start,sole,weight),side*(4+33*weight));

            // Bend the elbows back so both forearms rest along the gold rails.
            var rest=P((Village.ArmrestX-.024f)*side,1.106f-Village.RugTop,ThroneDepth-.145f+.019f*side)/size;
            var hint=V.Lerp(P(side*.61f,-1,-.76f),P(side,-.02f-.18f*SeatReach,-.84f),weight);
            PlaceArm(i,V.Lerp(Local(Palm(i)),rest,weight),elbowHint:hint);
            // Pivot the forearm about the supported elbow when greeting a guest.
            if(i==0 && greeting>0)
            {
                var raise=Rotation(0,-(50+23*SeatReach)*greeting*weight);
                bracers[i].rotation=frame*raise*Q.Conjugate(frame)*bracers[i].rotation;
                hands[i].Place(bracers[i],Y(-.266f));
            }
        }

        Piece baton;
        void MakeBaton()
        {
            baton=Add("Council · map pointer");
            var g=baton.mesh;
            g.Pole(Y(.164f),Y(-.7f),.021f,.012f,Chestnut);
            g.Pole(Y(.052f),Y(-.082f),.024f,.024f,Leather);
            g.Pole(Y(-.578f),Y(-.703f),.018f,.013f,Buckle);
            g.Ball(Y(-.702f),.027f,.033f,.027f,0xffcb64,7,4);
            g.Ball(Y(.16f),.031f,.034f,.031f,Buckle);
            baton.visible=false;
        }
        void CourtDress(Person p,bool ruler,bool captain)
        {
            var g=head.mesh;
            if(ruler || captain)
            {
                var cloth=body.mesh;
                for(int i=-1;i<=1;i+=2)
                {
                    var shoulder=P(i*.179f,.47f,.089f);
                    cloth.Ball(shoulder,.041f,.042f,.038f,Buckle,8,4);
                    for(int j=0;j<=6;j++)
                    {
                        float t=j/6f;
                        cloth.Ball(P((1-t)*i*.172f,.474f-.134f*Sin(t*Tau*.25f),.115f+.063f*t),
                            .019f,.019f,.018f,0xf6be5a,6,3);
                    }
                }
                cloth.Box(P(0,.325f,.185f),.083f,.083f,.038f,0xd99134,0,0,45);
                cloth.Box(P(0,.325f,.208f),.055f,.055f,.021f,p.army?0xd83529:0x05738a,0,0,45);
            }
            if(captain && !ruler)
            {
                g.Pole(Y(.204f),Y(.291f),.047f,.051f,Buckle);
                g.Beam(Y(.25f),P(0,.38f,-.095f),.083f,.072f,0xab2231);
                for(int j=0;j<5;j++)
                {
                    var f=P(0,.37f-j*.009f,-.091f);
                    g.Beam(f,f+P(.017f*j,-.03f-j*.052f,-.147f-j*.016f),.064f,.056f,j%2==0?0xbe3542:0x8b263c);
                }
            }
            if(p.royal && p.Child && p.age>=6)
            {
                g.Pole(Y(.051f),Y(.065f),.157f,.157f,Buckle,14);
                g.Box(P(0,.062f,.154f),.046f,.046f,.026f,0x4da69e,0,0,45);
                body.mesh.Ball(P(0,.435f,.137f),.043f,.056f,.029f,Buckle);
            }
            if(p.form!=BeastKind.Hearth)return;
            for(int i=-1;i<=1;i+=2)
            {
                g.Pole(P(i*.087f,.001f,0),P(i*.274f,.087f,-.062f),.081f,.012f,skin,6);
                g.Pole(P(i*.096f,.073f,.038f),P(i*.162f,.187f,.087f),.048f,.004f,Thread,6);
                g.Pole(P(i*.045f,-.076f,.089f),P(i*.057f,-.018f,.161f),.024f,.002f,Linen,6);
            }
            if(!ruler)
            {
                g.Pole(Y(.081f),Y(.17f),.157f,.181f,Linen,12);
                for(int i=0;i<6;i++)g.Ball(Y(.176f)+Rad(i*Tau/6)*.11f,.099f,.103f,.097f,Linen);
                g.Ball(Y(.239f),.14f,.078f,.137f,Linen);
            }
        }
        bool CourtGesture(World w,Person p,float fraction)
        {
            if(!w.IsRealm || p.Walking || !p.Reached || p.battle>=0)return false;
            bool nest=p.act==Intent.Nest && p.id==w.Court.keeper && w.NestActive;
            if(!nest && (p.act!=Intent.Council || !w.Council(p.army).Active))return false;
            shade.visible=true;wrap.visible=true;
            sword.visible=shield.visible=tool.visible=book.visible=false;
            walk=sit=interact=salutation=draw=0;
            origin=Indoors.Root(p);
            if(nest)KeepWatch(w.NestTime+fraction/World.Hz);
            else Report(w,p,fraction);
            return true;
        }
        void KeepWatch(float t)
        {
            yaw=108;frame=Rotation(yaw);
            float stoop=Window(t,.47f,2.31f,13.72f,16.57f);
            float hatch=Window(t,4.4f,5.23f,6.52f,8.37f);
            float reach=Window(t,2.13f,3.06f,4.36f,4.99f);
            float watch=Window(t,6.16f,9.58f,13.87f,15.9f);
            float breath=Sin(2.66f*t);
            var hip=P(-.051f*stoop,.901f-.329f*stoop+.005f*breath,-.073f*stoop-.049f*hatch);
            Trunk(hip,Rotation(-12*watch,4+21*stoop-13*hatch+breath,-4*stoop),
                Rotation(-30*watch+3*breath,21-9*stoop-8*hatch-8*watch,4*watch),Rotation(0,3));
            PlaceLeg(0,P(-.187f,0,.216f*stoop),-18);
            PlaceLeg(1,P(.179f,0,-.254f*stoop),19,stoop*15);
            PlaceArm(0,P(-.166f,.83f-.225f*stoop+.42f*hatch,.114f+.221f*stoop-.131f*hatch));
            var palm=P(.238f,.897f-.243f*stoop+.496f*hatch,.127f+.235f*stoop-.189f*hatch);
            PlaceArm(1,V.Lerp(palm,P(.108f,.873f,.84f),reach));
        }
        void Report(World world,Person p,float fraction)
        {
            float t=Math.Max(0,world.CouncilTime(p.army)+fraction/World.Hz);
            var meeting=world.Council(p.army);
            var area=p.army?CastlePlan.Black:CastlePlan.Royal;
            V centre=P(area.table)-origin;
            yaw=(float)Math.Atan2(centre.X,centre.Z)/Deg;
            frame=Rotation(yaw);
            float exhale=Sin(2.42f*t+p.id);
            float nod=Window(t,2.14f,2.59f,2.83f,3.37f)+Window(t,11.53f,12.01f,12.19f,12.61f);
            float listen=Window(t,1,3,7.79f,9.79f);
            float decide=Window(t,10.76f,12.02f,13.33f,14.62f);
            float trace=Window(t,.92f,2.66f,8.32f,9.65f);
            bool chair=meeting.chair==p.id;
            float lean,turn,twist;
            if(meeting.speaker==p.id && baton!=null)
            {
                float bow=Window(t,11.87f,12.67f,13.11f,14.25f);
                lean=4+14*trace+18*bow;
                Trunk(P(.036f*trace,.891f-.035f*trace-.04f*bow+.004f*exhale,.042f*trace),
                    Rotation(-13*trace,lean,-4*trace),Rotation(27*(1-trace)+10*bow,4*trace+3*exhale,0),Rotation(0,5-lean));
                PlaceLeg(0,P(-.161f,0,-.13f),-23);
                PlaceLeg(1,P(.161f,0,.142f),8);
                PlaceArm(0,P(-.216f,.824f+.18f*trace+.33f*bow,.126f+.16f*trace+.13f*bow));
                float slide=Rise(t,3.4f,5.76f);
                var mark=P(area.table,1.169f)+P(.646f-.327f*slide+.012f*exhale,.114f*Window(t,3.2f,4.28f,4.78f,5.93f),.067f-.042f*slide);
                var rest=P(.288f,1.015f,.24f);
                var grip=V.Lerp(rest,P(.081f+.092f*slide,1.412f,.282f+.311f*slide),trace);
                grip.Y+=.123f*Window(t,.88f,1.59f,1.82f,2.64f);
                var salute=Window(t,9.46f,10.79f,12.22f,14.15f);
                grip=V.Lerp(grip,P(.076f,1.278f,.269f),salute);
                PlaceArm(1,grip);
                var palm=Palm(1);
                // Lift the free end before crossing the lip of the table, then lower
                // it only once the forearm has withdrawn past the edge.
                float lift=Window(t,.36f,1.36f,9.51f,10.37f);
                float point=Window(t,1.31f,2.58f,8.39f,9.26f);
                var raised=V.Lerp(P(.397f,-.89f,-.21f),P(.637f,.234f,.596f),lift);
                var axis=V.Normalize(V.Lerp(V.Transform(raised,frame),V.Normalize(mark-palm),point));
                baton.position=palm;baton.rotation=Along(axis,V.Transform(V.UnitX,frame));
                baton.scale=1;baton.visible=true;
                return;
            }
            float atChild=Window(t,.06f,.66f,1.1f,2.23f)+Window(t,7.57f,8.39f,9.42f,10.77f);
            var study=Window(t,5.07f,6.83f,8.38f,9.47f);
            lean=chair?2+10*listen+2*decide:4+6*trace+7*study;
            twist=chair?11*atChild-9*decide:-9*(1-listen);
            turn=chair?43*atChild-21*(1-study):-29*(1-listen);
            Trunk(P((chair?-.014f:.034f)*listen,.901f+.005f*exhale-.018f*listen,.025f*listen),
                Rotation(twist,lean+exhale,1.67f*exhale),Rotation(turn,7+9*study+8*nod+exhale,3*exhale),
                Rotation(0,6-lean,exhale));
            if(p.Child)head.scale*=1+(18-p.age)*.024f;
            PlaceLeg(0,P(-.137f,0,.11f),-16);
            PlaceLeg(1,P(.137f,0,-.067f),14);
            if(chair)
            {
                float weigh=Window(t,6.45f,7.62f,9.98f,11.26f);
                PlaceArm(0,V.Lerp(P(-.237f,.855f,.103f),P(-.186f,1.022f,.519f),listen));
                PlaceArm(1,V.Lerp(V.Lerp(P(.251f,.876f,.127f),P(.029f,1.478f,.258f),weigh),
                    P(.16f,1.21f,.593f),decide));
            }
            else
            {
                var hand=Window(t,5.5f,6.7f,8.6f,9.68f);
                PlaceArm(0,P(-.038f,1.018f,.281f));
                PlaceArm(1,V.Lerp(P(.043f,1.021f,.271f),P(.095f,1.321f,.542f),hand));
            }
        }
    }
}
