using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        float yaw, walk, sit, thronePose, interact, salutation, draw;
        public float Facing=>yaw;
        public V Eye=>head.World(Z(.1f));
        public V Hip=>body.position;
        public V Ankle(int leg)=>feet[leg].position;
        static float Dampen(float v,float target,float speed,float dt)
            =>v+(target-v)*(1-(float)Math.Exp(-speed*dt));
        static float Clamp(float f)=>Math.Max(0,Math.Min(1,f));
        void TurnTo(float facing,float dt)
        {
            float delta=(facing-yaw)%360;
            if(delta>180)delta-=360;
            if(delta<-180)delta+=360;
            yaw=Dampen(yaw,yaw+delta,14,dt);
        }
        public override void Pose(World world,float dt,float fraction=0)
        {
            PoseBody(world,dt,fraction);
            if(stowedHilt!=null)
            {
                stowedHilt.visible=shield.visible && !sword.visible;
                if(stowedHilt.visible)stowedHilt.Place(shield,Y(.096f));
            }
            if(crown!=null && !holdingCrown)
            {
                crown.visible=person!=world.King || world.Court.ceremony==null;
                crown.Place(head,CrownSeat);
            }
        }
        void PoseBody(World world,float dt,float fraction)
        {
            holdingCrown=false;
            Person p=person;
            float t=(world.Now+fraction)/(float)World.Hz;
            if(p.age<3){PoseYoung(world,t,fraction);return;}
            if(baton!=null)baton.visible=false;
            if(jobProp!=null)jobProp.visible=false;
            if(jobLight!=null)jobLight.visible=false;
            if(p.act==Intent.Coronation && CeremonyPose(world,p,dt,fraction) ||
               Performance(world,p,fraction,dt) || CourtGesture(world,p,fraction) ||
               (p.act==Intent.Rest || p.act==Intent.Play) && p.companion>=0 && Fans(world,p,fraction,dt))
            {thronePose=0;return;}
            if(CombatMotion.Dropping(p,world.Now))
            {
                BuckleAtKnees(p,dt,(world.Now-p.fallenAt+fraction)/World.Hz);return;
            }
            if(BattlePose(world,p,dt,fraction))return;
            float recoil=Clamp(1-(world.Now-p.hitAt+fraction)/6f);
            bool reading=p.act==Intent.Read && !p.Walking && p.Ground.Distance(Town.Seat)<.27f;
            bool studying=!p.Walking && (p.act==Intent.Study || p.act==Intent.Read && !reading);
            bool sleeping=p.act==Intent.Sleep || p.act==Intent.Camp || p.act==Intent.Fallen;
            var court=world.IsRealm && !p.Walking?Town.CourtAt(p.Ground,world.PassableSites):null;
            bool atTable=court!=null && p.Ground.Distance(court.dining)<1.85f &&
                (p.act==Intent.Eat || p.act==Intent.Mess || p.form==BeastKind.Hearth && p.act==Intent.Play);
            // A ruler can already be seated when an audience begins. A
            // zero-length trip to the same chair shouldn't make them stand.
            bool throne=court!=null && p==(court.dark?world.Ruler:world.King) &&
                p.Reached && p.battle<0 && p.Ground.Distance(court.throne)<.24f &&
                (p.act==Intent.Work || p.act==Intent.Audience || p.act==Intent.Rest ||
                 p.act==Intent.Manual || p.act==Intent.Travel);
            if(!throne && WorkPose(world,p,dt,fraction))return;
            bool dining=atTable || p.inside>=0 && (p.act==Intent.Cook || p.act==Intent.Eat);
            bool usingSword=p.equipped && (p.act==Intent.Train || p.act==Intent.Battle || p.act==Intent.Duel);
            bool paying=p.act==Intent.Shop || p.act==Intent.Pay;
            float conversation=0;
            if((p.act==Intent.Invite || p.act==Intent.Join || p.act==Intent.Social || p.act==Intent.Affection ||
                p.act==Intent.Audience || p.act==Intent.Rest || p.act==Intent.Manual) && world.InDialogue(p) &&
                p.dialogue.Speaking(world.PersonAt(p.dialogue.other).dialogue.subject,world.Now,fraction,out float turn))
                conversation=Window(turn,0,.18f,.52f,.89f);
            float seconds=(world.Now-p.begun+fraction)/World.Hz;
            float equipped=p.act==Intent.Fit?Clamp(1f-Math.Abs(seconds-1)*.69f):0;
            float restYaw=p.inside>=0 && dining && layout!=null?layout.DiningYaw(p):180;
            TurnTo(p.Walking?p.Facing:atTable?p.Ground.z>court.dining.z?180:0:throne||dining||sleeping?restYaw:p.act==Intent.Forge?188:p.heading,dt);
            walk=Dampen(walk,p.Walking?1:0,17,dt);
            sit=Dampen(sit,reading||dining||throne?1:0,9,dt);
            if(throne || thronePose>0)
            {
                thronePose=Dampen(thronePose,throne?1:0,10,dt);
                if(thronePose<.001f || sleeping || p.battle>=0)thronePose=0;
            }
            float regal=Ease(thronePose);
            // The invitation can precede the visitor's arrival by several seconds.
            float greeting=throne && p.act==Intent.Audience && p.togetherUntil>world.Now
                ?Window((world.Now-p.thoughtAt+fraction)/World.Hz,.1f,.76f,1.48f,2.38f):0;
            interact=Dampen(interact,paying?1:0,9,dt);
            salutation=Dampen(salutation,conversation,7,dt);
            draw=Dampen(draw,equipped,12,dt);

            var advance=p.Velocity*(fraction/World.Hz);
            float cycle=(p.WalkDistance+advance.Length)/(1.23f*size);
            float step=cycle*Tau;
            float breath=Sin(t*2.23f+p.id*1.76f);
            Q face=Rotation(yaw);
            V root=BodyRoot(p)+P(advance);
            root+=V.Transform(Z(-recoil*.109f),face);
            if(reading)root+=Z(.354f*sit);
            if(dining)root+=Y(.555f*(1-size)*sit);
            V InWorld(V d)=>root+V.Transform(d*size,face);
            bool sick=p.act==Intent.Infirm && !p.Walking,help=p.act==Intent.Nurse && p.Reached && p.herbStop==0;
            float stoop=sick?18+3*breath:help?10+3*Sin(t*3):p.act==Intent.Shelter?7:0;
            float hip=.911f-stoop*.0034f-.317f*sit-.039f*walk*(1+Cos(step*2))*.5f+.005f*breath;
            if(regal>0)
            {
                // Shorter successors sit nearer the front edge of the same cushion.
                var seat=(p.army?CastlePlan.Black:CastlePlan.Royal).throne;
                root=V.Lerp(root,P(seat,Village.RugTop)+Z(ThroneDepth),regal);
                hip+=((Village.ThroneCushionTop-Village.RugTop)/size+.083f-hip)*regal;
                origin=root;frame=face;
            }
            body.position=InWorld(P(.027f*Sin(step)*walk,hip,0));
            body.rotation=face*Rotation(4*Sin(step)*walk,stoop+2*walk+interact*11+sit*4-13*regal+breath*.73f-recoil*9,2.2f*Sin(step)*walk);
            body.scale=size;
            shade.position=root+Y(.002f);shade.scale=size;
            shade.visible=!sleeping && Math.Abs(p.Ground.x-8)>2.65f;
            head.Place(body,P(0,.661f,.01f),Rotation((6*Sin(t*.71f+p.id)+2*Cos(step)*walk)*(1-interact),
                stoop*.47f+sit*9+interact*9+draw*14+2*Sin(t*1.3f)+5*salutation*Sin(t*4.75f),1.4f*breath));
            if(p.Child)head.scale*=1+(18-p.age)*.024f;
            if(apron)wrap.Place(body,default,Rotation(0,walk*(6+2*Sin(step*2))-interact*11));
            else wrap.Place(body,Y(.46f),Rotation(0,5+walk*(12+3*Sin(step*2))-sit*4,2.7f*Sin(t*2.06f)));
            wrap.visible=!sleeping && (!apron ||sit<.2f);
            book.visible=reading || studying;
            book.Place(body,P(0,.151f,.312f),Rotation(0,-24+2*breath));
            shield.visible=p.inside<0 && p.equipped && !sleeping && !dining && !throne && regal<.2f;
            shield.Place(body,P(-.22f,.118f,.042f),Rotation(2,39+walk*5*Cos(step),-3));
            sword.visible=p.hasSword&&(!p.equipped&&p.act==Intent.Fit||usingSword);
            float carry=p.battle>=0?.32f+.12f*Cos(step):.5f+.5f*Sin(t*4);
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                float phase=cycle+i*.5f;
                phase-=(float)Math.Floor(phase);
                bool swing=phase>.5f;
                float swingT=2*phase-1;
                float stride=swing?(.5f*1.23f*(swingT*swingT*(3-2*swingT)-.5f)):(.25f-phase)*1.23f;
                float zFoot=stride*walk+side*.029f*(1-walk)+sit*.48f;
                float lift=(swing?Sin(swingT*Tau*.5f)*.133f*walk:0);
                float xo=side*.099f;
                V kneeBase=InWorld(P(xo,hip,0));
                Spot footLocation=p.Ground+new Spot(Sin(yaw*Deg)*zFoot+Cos(yaw*Deg)*xo,Cos(yaw*Deg)*zFoot-Sin(yaw*Deg)*xo)*size;
                float height=(Town.Height(footLocation)-Town.Height(p.Ground))/size;
                // Two-link inverse kinematics locks the planted foot to the ground throughout stance.
                float down=hip-.105f-lift-height;
                float d=Math.Max(.135f,Math.Min(.83998f,(float)Math.Sqrt(down*down+zFoot*zFoot)));
                float bend=(float)Math.Acos(d/.84f)/Deg;
                float incline=(float)Math.Atan2(zFoot,down)/Deg;
                var thigh=thighs[i];thigh.position=kneeBase;thigh.scale=size;thigh.rotation=face*Rotation(0,-incline-bend);
                calves[i].Place(thigh,Y(-.42f),Rotation(0,2*bend));
                feet[i].Place(calves[i],Y(-.42f));
                feet[i].rotation=face*Rotation(4*side,swing?Sin(swingT*Tau)*12*walk:0);

                float shoulder=armour?.24f:(woman?.194f:.214f);
                float armSwing=26*walk*side*Cos(step);
                float gesture=side==1?interact:0;
                float wave=side==-1?salutation:0;
                float present=side==1?draw:0;
                float up=6+armSwing-sit*28-gesture*62-wave*36-present*58+2*breath;
                float elbow=-17-6*walk-sit*53-gesture*39-wave*(57+11*Sin(t*6))-present*42;
                float twist=-side*(sit*6+gesture*12+3+present*17);
                float outwards=side*((armour?12:8)+wave*19+present*9-sit*9);
                if(p.act==Intent.Fetch){up=24;elbow=-14;outwards=side*5;twist=0;}
                if(p.act==Intent.Pray || studying)
                    {up=-19;elbow=-86;twist=-side*(p.act==Intent.Pray?29:12);outwards=-2*side;}
                if(dining && side>0){up=-39-17*Cos(t*3);elbow=-84+38*Cos(t*3);twist=-23;}
                if(sick)
                {
                    up=side>0?-42+4*breath:-29;elbow=side>0?-112:-89;
                    twist=-side*26;outwards=-side*8;
                }
                if(help){up=-58+side*9*Sin(t*2.3f);elbow=-45-side*9*Sin(t*2.3f);twist=-side*11;outwards=side*6;}
                if(p.act==Intent.Shelter && side==1){up=-111;elbow=-54;twist=-16;outwards=17;}
                if(p.guarding && side<0){up=-64;elbow=-41;outwards=-8;}
                if(usingSword && side>0)
                {
                    up=-77+39*carry;elbow=-46+32*carry;twist=-17+29*carry;outwards=22-17*carry;
                }
                sleeves[i].Place(body,P(side*shoulder,.433f,0),Rotation(twist,up,outwards));
                bracers[i].Place(sleeves[i],Y(-.306f),Rotation(0,elbow));
                hands[i].Place(bracers[i],Y(-.266f),Rotation(0,7));
                if(regal>0)RestOnThrone(i,regal,greeting);
            }
            sword.position=hands[1].World(Y(-.064f));sword.scale=size;
            sword.rotation=usingSword?face*Rotation(6,-157+79*carry,22-25*carry):face*Rotation(0,-123-47*draw,12);
            tool.visible=!help && !sick && p.act!=Intent.Shelter && p.Adult && p.act!=Intent.Fetch && !sleeping && !dining && (((wizard||person.job==Profession.Priest||
                p.job==Profession.Tamer)&& sit<.4f && !studying && p.act!=Intent.Pray) || p.job==Profession.Merchant&&interact>.17f);
            tool.position=hands[1].World(Y(-.054f));tool.scale=size;
            tool.rotation=face*Rotation(0,-7+4*walk*Cos(step),8);
            if(p.act==Intent.Care && p.Adult && world.Here==EventKind.Legend)
            {
                var child=world.PersonAt(world.Events.anchor);
                if(Indoors.InArms(p,child) && Indoors.Carried(world,child,out _))
                    WelcomeChild(world,child,fraction);
            }
            if(sleeping)
            {
                Q sleep=Rotation(180,-90,0)*Q.Inverse(face);
                V pivot=body.position;
                V c=root+Y(p.inside>=0 || world.IsRealm && p.act==Intent.Sleep && Town.CourtAt(p.Ground,world.PassableSites)!=null?.613f:.178f*size);
                foreach(var part in pieces)
                {
                    part.position=c+V.Transform(part.position-pivot,sleep);
                    part.rotation=sleep*part.rotation;
                }
            }
        }
    }
}
