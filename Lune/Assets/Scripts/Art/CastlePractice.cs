using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // A single clock drives the palms, the point, and the sprung wooden post.
    // Use whole pairs so a normal shift ends with the blade lowered.
    readonly struct TargetDrill
    {
        const float Period=5.8f;
        public readonly float phase,hit,stance,draw,heading;
        public readonly bool backhand;
        public readonly V mark;

        public static bool At(Person p,CastlePlan court)
        {
            if(p.act!=Intent.Train || p.gathering>=0 || !p.Reached || p.Walking || !p.Adult ||
                p.battle>=0 || !p.hasSword || !p.equipped || p.IsCreature ||
                p.job!=Profession.Guard && p.job!=Profession.Warrior && p.job!=Profession.Hero)return false;
            var d=court.TargetFace-p.Ground;
            return d.z>.85f && d.Length>=1.34f*p.Stature && d.Length<=1.86f;
        }

        public TargetDrill(World w,Person p,CastlePlan area,float fraction)
        {
            float duration=Math.Max(1,(p.next-p.begun)/(float)World.Hz);
            float elapsed=(w.Now-p.begun+fraction)/World.Hz;
            int pairs=Math.Max(1,(int)Math.Round((duration-2)/Period));
            float t=Math.Clamp((elapsed-1)/(Math.Max(1,duration-2)),0,1)*pairs*Period;
            phase=t%Period;
            backhand=phase>=2.89f;
            hit=phase-(backhand?3.88f:1.63f);
            var vector=area.TargetFace-p.Ground;
            heading=(float)Math.Atan2(vector.x,vector.z)/Deg;
            // Shorter guards close the distance with their opening step.
            stance=vector.Length/p.Stature-1.735f;
            draw=Math.Clamp(Math.Min(elapsed,duration-elapsed)/.94f,0,1);
            float h=Math.Clamp(1.24f*p.Stature,1.18f,1.28f);
            mark=P(area.TargetFace,h+(backhand?-.044f:.048f));
        }
        public float Flex=>hit<0 || hit>1?0:6.9f*Sin(21*hit)*(float)Math.Exp(-5.6f*hit);
    }

    public sealed partial class Walker
    {
        void StrikeTarget(TargetDrill d)
        {
            float t=d.hit,dir=d.backhand?-1:1;
            float ready=Rise(d.draw,.04f,.98f);
            float wind=Window(t,-1.08f,-.39f,-.32f,0);
            float step=Window(t,-.52f,-.034f,.44f,1.08f);
            float drive=Window(t,-.34f,0,.09f,.73f);
            float weight=Window(t,-.47f,-.014f,.22f,.94f);
            float drawBack=Window(t,.112f,.39f,.56f,1.04f);
            float breath=Sin(d.phase*Tau/5.8f);
            float hipTwist=dir*(39*wind-25*drive-10*drawBack);
            float high=1-ready;
            float offset=d.stance*ready;
            ActionTorso(P(.038f*wind-.018f*weight,.844f+.058f*high-.11f*weight-.036f*wind+.006f*breath,
                    offset+.229f*weight-.046f*wind),
                Rotation(hipTwist,3*ready+15*drive-7*wind,-dir*(6*wind+3*drive)),
                Rotation(-hipTwist*.87f,3-12*drive+9*wind),12*drive+9*drawBack);
            float plant=Window(t,-.53f,-.305f,-.286f,-.034f)+.66f*Window(t,.44f,.73f,.78f,1.08f);
            float shift=Rise(d.draw,.06f,.43f),follow=Rise(d.draw,.49f,.93f);
            PlaceLeg(0,P(-.15f-.034f*ready,.066f*Sin(follow*Tau*.5f),d.stance*follow-.177f*follow),-8-25*ready,17*weight);
            PlaceLeg(1,P(.15f+.027f*ready,.08f*Sin(shift*Tau*.5f)+.103f*plant,
                (d.stance+.139f)*shift+.341f*step),8);
            var brace=V.Lerp(P(-.286f,.823f,.137f),P(-.308f,1.22f,.335f),ready);
            PlaceArm(0,V.Lerp(brace,P(-.46f,1.01f,-.204f),weight)+Z(offset)+X(-.125f*wind));
            var guard=P(.183f,1.116f+.016f*breath,.421f+offset);
            var chamber=d.backhand?P(-.241f,1.201f,.369f+offset):P(.544f,1.604f,.038f+offset);
            var recover=P(dir*.298f,1.104f-.18f*dir,.508f+offset);
            var grip=V.Lerp(V.Lerp(guard,chamber,wind),recover,drawBack);
            // Pivot the sword about the palm. Find the palm first, then aim
            // the tip exactly at the face, including its first few cm of give.
            var impact=Local(d.mark+Z(d.Flex*.017f));
            var line=V.Normalize(P(-.142f,.074f*dir,1));
            var contact=impact-line*.971f;
            float snap=Window(t,-.298f,0,.092f,.448f);
            grip=V.Lerp(grip,contact,snap);
            var hilt=Local(shield.World(Y(.096f)));
            var unsheathe=V.Lerp(hilt,P(.107f,1.406f,.48f),Rise(d.draw,.15f,.60f));
            PlaceArm(1,V.Lerp(unsheathe,grip,Rise(d.draw,.59f,.99f)),.28f);
            Q rest=Rotation(-11,-38,12);
            Q plane=Rotation(0,0,d.backhand?161:47);
            float angle=99*wind+37*drawBack;
            Q arc=plane*Rotation(angle);
            float tip=Window(t,-.27f,0,.094f,.31f);
            Q meet=Rotation(-8.08f,-4.18f*dir,d.backhand?161:47);
            var blade=Q.Slerp(rest,Q.Slerp(arc,meet,tip),Window(t,-1.1f,-.435f,.51f,1.06f));
            shield.visible=true;
            if(d.draw>.155f)
                GripSword(Q.Slerp(Q.Conjugate(frame)*shield.rotation*Rotation(0,90),blade,Rise(d.draw,.53f,.94f)));
        }
    }

    public sealed partial class Village
    {
        void MoveTarget(CourtView view,World w,float fraction,bool visible)
        {
            var board=view.target;
            board.visible=visible;board.rotation=Q.Identity;
            foreach(var chip in view.chips)chip.visible=false;
            if(!visible)return;
            float age=1;
            TargetDrill shot=default;
            for(int i=0;i<w.Living.Count;i++)
            {
                var p=w.Living[i];
                if(!TargetDrill.At(p,view.plan))continue;
                var d=new TargetDrill(w,p,view.plan,fraction);
                if(d.hit>=0 && d.hit<age){shot=d;age=d.hit;}
            }
            if(age>=1)return;
            board.rotation=Rotation(0,shot.Flex,(shot.backhand?-1:1)*shot.Flex*.4f);
            for(int i=0;i<view.chips.Length;i++)
            {
                float s=age-.007f*i;
                if(s<0 || s>.69f)continue;
                float a=i*2.4f+(shot.backhand?1:0);
                var chip=view.chips[i];
                chip.position=shot.mark+P(1.31f*Cos(a),1.21f+Sin(a)-4.905f*s,-.66f-.081f*i)*s;
                chip.rotation=Rotation(i*83,s*756,315*s+a*50);
                chip.scale=Math.Min(1,(.69f-s)*6);
                chip.visible=chip.position.Y>.057f;
            }
        }
    }
}
