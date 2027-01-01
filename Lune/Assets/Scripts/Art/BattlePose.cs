using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        // The light pass reads these after IK. +Z runs from guard to point,
        // +X points back along the plane of the cut.
        internal Q edgeFrame;
        internal V CastingPoint=>tool.visible?tool.World(Y(.831f)):Palm(1);
        internal bool Drawn=>sword.visible;
        internal V Hilt=>sword.position;
        internal float Scale=>size;

        void ActionRig(Person p,float dt,float? facing=null)
        {
            TurnTo(facing??p.Facing,dt);
            origin=BodyRoot(p);frame=Rotation(yaw);
            shade.visible=wrap.visible=true;
            tool.visible=book.visible=shield.visible=sword.visible=false;
            walk=sit=thronePose=interact=salutation=draw=0;
        }
        void ActionTorso(V hip,Q torso,Q neck,float flutter)
        {
            Trunk(hip,torso,neck,Rotation(0,6+flutter,-flutter*.28f));
            if(apron)wrap.Place(body,default,Rotation(0,-flutter*.25f));
            if(person.Child)head.scale*=1+(18-person.age)*.024f;
        }
        void GripSword(Q edge)
        {
            edgeFrame=frame*edge;
            sword.position=Palm(1);
            sword.rotation=edgeFrame*Rotation(0,-90);
            sword.scale=size;sword.visible=true;
        }
        void BuckleAtKnees(Person p,float dt,float t)
        {
            ActionRig(p,dt);
            float hit=Window(t,-.04f,.075f,.093f,.256f);
            float sink=Rise(t,.043f,.35f);
            float brace=Rise(t,.178f,.44f);
            ActionTorso(P(0,.81f-.49f*sink,-.123f*hit-.09f*sink),
                Rotation(8*hit,6-29*hit+49*brace,11*hit),Rotation(0,14*brace-8*hit),hit*24);
            PlaceLeg(0,P(-.176f,0,.21f-.22f*sink),-18);
            PlaceLeg(1,P(.159f,0,-.184f-.369f*sink),18,64*sink);
            for(int i=0;i<2;i++)
                PlaceArm(i,P((i*2-1)*(.31f+.14f*hit),1.08f-.956f*brace,.261f+.24f*brace));
        }

        bool BattlePose(World world,Person p,float dt,float fraction)
        {
            if(!p.CanFight || p.battle<0 && world.Now-Math.Max(p.contactAt,p.interruptedAt)>11)return false;
            var m=new CombatMotion(p,world.Now,fraction);
            if(!m.active && (p.Walking || p.battle<0))return false;
            bool committed=m.interrupted || m.active && p.contactAt==p.resolveAt && m.time<.21f;
            ActionRig(p,dt,committed?p.attackFacing:p.Facing);
            origin+=P(p.Velocity)*(fraction/World.Hz);
            float t=m.time;
            float breath=Sin(((world.Now%1200)+fraction)*.161f+p.id);
            float block=p.guarding?1:0;
            float recoil=m.recoil;
            var attacker=world.PersonAt(p.lastHurtBy);
            V push=attacker==null?-Z(1):V.Transform(P((p.Ground-attacker.Ground).Unit),Q.Conjugate(frame));
            bool magic=m.active && m.spell;
            bool healer=magic && p.technique==AttackKind.Heal;
            float swing=magic?0:m.drive;
            float charge=m.coil,jump=m.leap?m.air:0;
            float sink=m.leap?Window(t,-.5f,-.37f,-.35f,-.24f)+Window(t,-.11f,.02f,.1f,.37f):0;
            if(m.interrupted)sink*=m.weight;
            float stretch=Window(t,-.3f,-.075f,.24f,.51f)*m.weight;
            float step=magic?0:stretch;
            float turn=m.reverse?-1:1;
            float land=.11f*step-.065f*charge;
            float lift=.67f*jump;
            V hip=P(.023f*charge*turn-.03f*swing,
                .806f+.012f*breath-.047f*block-.064f*swing-.042f*charge-.115f*sink+lift,
                land)+push*(recoil*.071f);
            float twist=magic?22*charge-30*m.drive:turn*(43*charge-37*swing);
            float lean=6+block*10+17*swing-16*charge+sink*11+recoil*push.Z*24;
            if(magic)lean+=healer?-11*m.drive:8*m.drive;
            ActionTorso(hip,Rotation(twist-8,lean,3*turn*charge-19*recoil*push.X),
                Rotation(6-twist*.8f,-lean*.76f+7*recoil,-4*charge),8*charge+23*jump+12*swing+5*recoil);
            // The right boot leads. The left heel peels off the ground in a
            // lunge. Both feet tuck up during a leap and brace on landing.
            float pass=m.leap?0:m.weight*(Window(t,-.28f,-.19f,-.18f,-.07f)+Window(t,.25f,.34f,.36f,.5f));
            PlaceLeg(0,P(-.196f,lift+.153f*jump,-.185f-.104f*jump),-38,13*step+26*jump);
            PlaceLeg(1,P(.179f,lift+.223f*jump+.092f*pass,.144f+.18f*step+.142f*jump),12,-18*jump);

            if(magic || (wizard || p.job==Profession.Priest) && !m.active && !p.equipped)
            {
                SpellPose(m,healer,breath,block);
                return true;
            }
            bool armed=p.Adult && p.hasSword && p.equipped;
            float low=breath*.024f-.05f*block;
            var guard=P(.301f-.105f*block,1.135f+low,.352f+.093f*block);
            float follow=Rise(t,.055f,.239f);
            V wind=m.leap?P(.29f,1.714f,.083f):m.reverse?P(-.238f,1.315f,.372f):P(.558f,1.51f,-.122f);
            V finish=m.leap?P(-.17f,.799f,.531f):m.reverse?P(.675f,1.316f,.319f):P(-.284f,.912f,.387f);
            V strike=P(.07f,1.113f-.066f*sink,.643f);
            float sweep=Rise(t,m.leap?-.202f:-.236f,0);
            var grip=V.Lerp(V.Lerp(wind,strike,sweep),finish,follow);
            grip=V.Lerp(guard,grip,m.weight)+Y(lift-.068f*sink*(1-sweep));
            V free=V.Lerp(P(-.245f,1.16f+low,.339f),P(-.074f,1.436f,.49f),block);
            free=V.Lerp(free,P(m.reverse?-.53f:-.351f,1.39f,.522f),charge);
            free=V.Lerp(free,P(-.532f,.955f,-.225f),swing);
            if(m.reverse)free=V.Lerp(free,P(-.313f,1.112f,.213f),swing);
            PlaceArm(0,free+Y(lift));
            if(!armed)
            {
                // A punch or a claw swipe has its own contact, no phantom blade.
                grip=V.Lerp(P(.242f,1.311f,.353f),P(.393f,1.52f,-.042f),charge);
                grip=V.Lerp(grip,P(.04f,1.175f,.838f),swing);
                if(p.IsCreature)grip+=P(-.253f*follow,-.24f*follow,0)*m.weight;
                PlaceArm(1,grip+Y(lift));
                return true;
            }
            PlaceArm(1,grip,.33f);
            float angle=(m.leap?117:104)*(1-sweep)-(m.leap?48:67)*follow;
            Q plane=Rotation(0,m.leap?17:10,m.leap?73:m.reverse?178:37);
            Q ready=Rotation(-12-37*block,-48+12*block,12);
            GripSword(Q.Slerp(ready,plane*Rotation(angle),m.weight));
            return true;
        }

        void SpellPose(CombatMotion m,bool heal,float breath,float block)
        {
            float wind=m.coil;
            float cast=m.drive;
            float up=heal?.41f:0;
            var grip=P(.341f,1.048f+breath*.021f,.26f);
            grip=V.Lerp(grip,P(.505f,1.55f,-.022f),wind);
            grip=V.Lerp(grip,P(.188f,1.303f+up,.584f-up*.49f),cast);
            PlaceArm(1,grip,.21f);
            PlaceArm(0,V.Lerp(P(-.248f,1.02f+.26f*block,.35f),
                P(-.463f,1.42f+up*.51f,.388f),m.weight)+P(.30f*wind,0,.082f*cast));
            tool.visible=wizard || person.job==Profession.Priest;
            tool.position=Palm(1);tool.scale=size;
            tool.rotation=frame*Rotation(-6,9-32*wind+(heal?7:61)*cast,-9+10*cast);
        }
    }
}
