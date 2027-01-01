using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        Piece jobProp,jobLight;
        static readonly Geo coinGleam=LightShapes.Star("Coin glint",LightShapes.Gold);
        static readonly Geo hammerSparks=LightShapes.Burst("Hammer sparks",0xff8629);
        static readonly Geo glyph=LightShapes.Ring("Practice sigil",0x75caff,24,true);
        void WorkProps()
        {
            switch(person.job)
            {
                case Profession.Smith:
                    jobProp=Add("Smith tongs");
                    for(int s=-1;s<=1;s+=2)
                    {
                        jobProp.mesh.Beam(X(.038f*s),P(-.026f*s,-.437f,0),.019f,.019f,Chain);
                        jobProp.mesh.Beam(P(-.026f*s,-.437f,0),P(-.043f*s,-.5f,0),.032f,.021f,Iron);
                    }
                    jobProp.mesh.Ball(Y(-.26f),.026f,.022f,.024f,Buckle,6,3);
                    jobLight=Add(hammerSparks,Surface.Flare);break;
                case Profession.Merchant:jobLight=Add(coinGleam,Surface.Flare);break;
                case Profession.Mage:
                    jobProp=Add("Turning page");
                    jobProp.mesh.Box(X(.1f),.20f,.004f,.256f,Linen);
                    for(int k=0;k<5;k++)jobProp.mesh.Box(P(.10f,.003f,.084f-.033f*k),.137f,.001f,.008f,Leather);
                    jobLight=Add(glyph,Surface.Flare);break;
            }
        }
        bool WorkPose(World world,Person p,float dt,float fraction)
        {
            if(!p.Adult || p.Walking || !p.Reached || p.battle>=0 || p.IsCreature)return false;
            float since=(world.Now-p.begun+fraction)/World.Hz;
            switch(p.act)
            {
                case Intent.Forge when p.job==Profession.Smith:
                case Intent.Rebuild when p.job==Profession.Smith:
                    bool anvil=p.act==Intent.Forge && p.Ground.Distance(Town.At(Place.Forge))<.14f;
                    ActionRig(p,dt,anvil?188:p.heading);
                    Hammer(since%4.2f,anvil,p.act==Intent.Rebuild);break;
                case Intent.Pay:
                case Intent.Shop:
                    if(!world.InDialogue(p) || world.PersonAt(p.dialogue.other).act!=Intent.Tend)return false;
                    ActionRig(p,dt);
                    BuyAtCounter(Clamp(since*World.Hz/Math.Max(1,p.next-p.begun)));break;
                case Intent.Tend when p.job==Profession.Merchant:
                    ActionRig(p,dt);
                    bool selling=world.InDialogue(p) && p.dialogue.subject==Topic.Coins &&
                        (world.PersonAt(p.dialogue.other).act==Intent.Shop || world.PersonAt(p.dialogue.other).act==Intent.Pay);
                    bool story=p==world.Seller && world.Hero.act==Intent.Pay && world.Open &&
                        world.Hero.Ground.Distance(p.Ground)<2.85f;
                    float elapsed=selling?world.Now-p.dialogue.start+fraction:world.Now-world.Hero.begun+fraction;
                    float length=selling?p.dialogue.end-p.dialogue.start:world.Hero.next-world.Hero.begun;
                    Serve(since%5.4f,selling||story?Clamp(elapsed/Math.Max(1,length)):-1);break;
                case Intent.Pray when p.job==Profession.Priest:
                    ActionRig(p,dt);Pray(since%5.6f);break;
                case Intent.Study when p.job==Profession.Mage:
                    ActionRig(p,dt);Study(since%5.2f);break;
                case Intent.Patrol when p.job==Profession.Guard:
                case Intent.Watch when p.job==Profession.Guard:
                case Intent.Guard when p.job==Profession.Guard:
                    ActionRig(p,dt);KeepGuard((since+p.id*.47f)%6.4f);break;
                case Intent.Train when armour:
                    var area=p.army?CastlePlan.Black:CastlePlan.Royal;
                    if(world.IsRealm && TargetDrill.At(p,area))
                    {
                        var drill=new TargetDrill(world,p,area,fraction);
                        ActionRig(p,dt,drill.heading);StrikeTarget(drill);
                    }
                    else {ActionRig(p,dt);SoloDrill(since%4.4f);}
                    break;
                case Intent.Work when p.job==Profession.Tamer:
                case Intent.Hunt when p.job==Profession.Tamer:
                    ActionRig(p,dt,PetDirection(world,p));CallCompanion(since%4.7f);break;
                default:return false;
            }
            return true;
        }

        void Stand(V hips,Q torso,Q gaze,float stride=0)
        {
            ActionTorso(hips,torso,gaze,stride*11);
            PlaceLeg(0,P(-.148f,0,.055f+.15f*stride),-13);
            PlaceLeg(1,P(.151f,0,-.063f-.133f*stride),17);
        }
        void HandTool(Q turn)
        {
            tool.visible=true;tool.position=Palm(1);
            tool.rotation=frame*turn;tool.scale=size;
        }
        void Hammer(float t,bool anvil,bool rebuild)
        {
            // Two quick taps, a high finishing blow, then a pause to inspect.
            float beat=t<1.02f?t-.71f:t<1.94f?t-1.58f:t-2.82f;
            float high=Window(beat,t<1.94f?-.56f:-.84f,-.224f,-.171f,0);
            float stop=Window(beat,-.165f,0,.059f,.29f);
            float inspect=Window(t,3.14f,3.58f,3.81f,4.2f);
            float lift=high*(t<1.94f?.76f:1);
            float crouch=rebuild?.28f:0;
            var contact=anvil?Local(Village.HotBar+P(.079f,.022f,.031f)):P(.224f,rebuild?.265f:.875f,.607f);
            Stand(P(0,.827f-crouch+.061f*lift-.077f*stop,.035f+.082f*stop),
                Rotation(23*lift-11*stop,11+21*stop-17*lift+16*inspect+68*crouch,-6*lift),
                Rotation(-15*lift,17+13*lift-9*stop,-8*inspect),.71f);
            var turn=Rotation(0,90-119*lift-32*inspect-9*(1-stop),-14*lift);
            var grip=contact-V.Transform(P(0,.31f,.143f),Rotation(0,90));
            grip+=P(.16f*lift,.081f*(1-stop)+.455f*lift+.104f*inspect,-.249f*lift-.087f*inspect);
            PlaceArm(1,grip,.41f);HandTool(turn);
            V hold=PlaceArm(0,P(-.23f,1.016f-.81f*crouch+.056f*lift,.332f));
            jobProp.visible=!rebuild;
            var bar=anvil?Local(Village.HotBar+P(.188f,0,.072f)):contact;
            jobProp.position=Palm(0);jobProp.rotation=frame*Along(bar-hold,Y(1));
            jobProp.scale=size*V.Distance(bar,hold)/.5f;
            jobLight.visible=beat>=0 && beat<.213f;
            jobLight.position=Here(contact)+Y(.033f);
            jobLight.rotation=Lens.Orientation*Rotation(0,0,47*beat);
            jobLight.scale=size*.53f*Rise(beat,-.049f,.189f);
            jobLight.brightness=1-Rise(beat,.077f,.213f);
        }

        void BuyAtCounter(float progress)
        {
            float inspect=Window(progress,.01f,.16f,.25f,.39f);
            float offer=Window(progress,.14f,.39f,.54f,.82f);
            float nod=Window(progress,.64f,.81f,.88f,1);
            Stand(P(0,.872f-.056f*nod,.08f*offer),Rotation(-16*offer,15*inspect+9*offer+11*nod),
                Rotation(8*offer,16*inspect+9*nod));
            PlaceArm(0,P(-.255f,1.041f+.135f*inspect,.182f+.36f*inspect));
            PlaceArm(1,P(.234f-.161f*offer,1.01f+.12f*offer,.161f+.557f*offer));
            shield.visible=person.equipped;
        }
        void Serve(float t,float sale)
        {
            bool customer=sale>=0;
            float wave=customer?0:Window(t,.22f,.72f,1.63f,2.12f);
            float show=customer?Window(sale,0,.22f,.62f,.98f):Window(t,2.3f,2.91f,3.53f,4.13f);
            float take=customer?Window(sale,.08f,.4f,.56f,.78f):0;
            float bow=customer?Window(sale,.56f,.78f,.84f,1):Window(t,4.07f,4.39f,4.58f,5.12f);
            Stand(P(0,.89f-.048f*bow,.06f*take),Rotation(9*wave-17*take,17*bow+9*take,-4*wave),
                Rotation(-12*wave,7*bow+11*show,-5*wave));
            PlaceArm(0,V.Lerp(P(-.262f,1.035f,.27f+.25f*take),
                P(-.462f+.116f*Sin(t*12),1.719f,.193f),wave));
            PlaceArm(1,P(.288f-.178f*show,1.018f+.314f*show-.224f*take,.241f+.165f*show+.229f*take));
            HandTool(Rotation(0,53+34*show,-15));
            tool.visible=show>.06f && (!customer || sale>=.44f);
            jobLight.visible=tool.visible;
            jobLight.rotation=Lens.Orientation;
            jobLight.position=tool.position-Lens.Forward*(.051f*size);
            jobLight.scale=size*.19f*show*(.58f+.42f*Sin(9*(customer?sale:t)));
        }
        void Pray(float t)
        {
            float bow=Window(t,.45f,1.53f,2.07f,3.11f);
            float bless=Window(t,2.85f,3.88f,4.36f,5.55f);
            Stand(P(0,.89f-.097f*bow,-.072f*bow),Rotation(0,4+31*bow-9*bless),
                Rotation(0,12+13*bow-21*bless));
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                var prayer=Local(body.World(P(.048f*s,.386f,.313f)));
                PlaceArm(i,V.Lerp(prayer,P(.587f*s,1.592f,.339f),bless),.14f);
            }
        }
        void Study(float t)
        {
            float turn=Rise(t,1.03f,1.84f);
            float rune=Window(t,2.54f,3.27f,4.17f,5.08f);
            float trace=Window(t,.03f,.32f,1.85f,2.46f);
            Stand(P(0,.89f+.006f*Sin(t*2.8f),0),Rotation(-6,9-14*rune),
                Rotation(-12*turn+13*rune,25-22*rune,4*Sin(t*2)));
            var center=P(-.076f,1.153f+.056f*rune,.415f);
            var tilt=Rotation(0,-24+9*rune);
            book.visible=true;book.position=Here(center);book.rotation=frame*tilt;book.scale=size;
            PlaceArm(0,center+V.Transform(P(-.107f,-.072f,0),tilt));
            jobProp.visible=turn>0 && turn<1;
            jobProp.Place(book,Y(.034f),Rotation(0,0,13+154*turn));
            var finger=Local(jobProp.World(X(.173f)))+Y(.057f);
            float a=(t-2.56f)*4.18f;
            var write=P(.247f+.133f*Cos(a),1.44f+.12f*Sin(a),.541f);
            PlaceArm(1,V.Lerp(V.Lerp(P(.29f,1.08f,.255f),finger,trace),write,rune));
            jobLight.visible=rune>0;jobLight.position=Here(P(.243f,1.456f,.58f));
            jobLight.rotation=frame*Rotation(0,80,69*t);jobLight.scale=.224f*size*rune;
        }
        void KeepGuard(float t)
        {
            float watch=Window(t,.25f,.79f,2.78f,3.33f);
            float look=watch*(1-2*Rise(t,1.26f,2.49f));
            float salute=Window(t,3.91f,4.34f,5.15f,5.62f);
            Stand(P(.044f*look,.89f+.017f*salute,0),Rotation(17*look,5*watch-3*salute),
                Rotation(30*look,-7*watch+9*salute));
            shield.visible=person.equipped;
            PlaceArm(0,P(-.258f,.867f,.091f));
            V brow=Local(head.World(P(.084f,.068f,.236f)));
            PlaceArm(1,V.Lerp(V.Lerp(P(.278f,.872f,.136f),brow,watch),P(-.072f,1.27f,.223f),salute),.47f);
        }
        void SoloDrill(float t)
        {
            float set=Window(t,.22f,.98f,1.08f,1.44f);
            float cut=Window(t,1.05f,1.39f,1.65f,2.37f);
            float parry=Window(t,2.21f,2.56f,3.15f,3.54f);
            float salute=Window(t,3.34f,3.73f,3.94f,4.4f);
            float step=Window(t,.99f,1.38f,1.78f,2.42f);
            ActionTorso(P(.024f*set,.831f-.116f*cut+.034f*salute,.145f*step),
                Rotation(43*set-35*cut+26*parry,5+17*cut-11*set),Rotation(-32*set+29*cut-16*parry,-9*cut),16*cut);
            PlaceLeg(0,P(-.174f,0,-.18f),-31,17*cut);
            PlaceLeg(1,P(.171f,.113f*Window(t,.98f,1.17f,1.2f,1.38f)+.065f*Window(t,1.78f,2,2.05f,2.42f),.095f+.289f*step),6);
            PlaceArm(0,P(-.286f-.19f*cut,1.17f+.123f*parry,.332f-.548f*cut));
            var palm=P(.277f+.217f*set-.242f*cut-.18f*salute,
                1.081f+.547f*set+.29f*parry+.161f*salute,.346f-.272f*set+.34f*cut+.117f*parry);
            PlaceArm(1,palm,.27f);
            if(person.equipped && person.hasSword)
                GripSword(Rotation(0,12,47)*Rotation(47+67*set-97*cut-28*parry+41*salute));
        }
        static float PetDirection(World w,Person p)
        {
            Spot aim=default;
            float best=3.5f;
            for(int i=0;i<w.Living.Count;i++)
            {
                var animal=w.Living[i];
                if(!animal.IsCreature || animal.battle>=0 || animal.deployed ||
                    (p.taming>=0?animal.id!=p.taming:animal.raisedBy!=p.id))continue;
                var d=animal.Ground-p.Ground;
                if(d.Length<.1f || d.Length>=best)continue;
                best=d.Length;aim=d;
            }
            return aim.Length>0?(float)Math.Atan2(aim.x,aim.z)/Deg:p.heading;
        }
        void CallCompanion(float t)
        {
            float low=Window(t,.17f,1.17f,2.38f,3.36f);
            float cue=Window(t,2.74f,3.34f,3.77f,4.55f);
            float beckon=low*(.5f+.5f*Sin(t*9));
            Stand(P(0,.881f-.307f*low,.068f*low),Rotation(-12*cue,22*low-4*cue),
                Rotation(9*cue,12*low+7*beckon),.67f);
            PlaceArm(0,P(-.251f,.967f-.24f*low+.137f*beckon,.221f+.546f*low-.177f*beckon));
            PlaceArm(1,P(.362f,1.112f-.301f*low+.371f*cue,.298f+.146f*cue));
            HandTool(Rotation(0,5+49*cue,-13-14*low));
        }
    }
}
