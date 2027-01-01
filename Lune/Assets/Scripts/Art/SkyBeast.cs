using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // A folding-wing skeleton shared by the amber dragons and the mountain birds.
    public sealed class SkyBeast : Actor
    {
        readonly Person p;
        readonly bool bird,young;
        readonly float size,headScale;
        readonly Piece body,neck,head,jaw,eyes,shade;
        readonly Piece[] wing=new Piece[2],tip=new Piece[2],tail=new Piece[5];
        readonly Piece[] arm=new Piece[4],leg=new Piece[4],paw=new Piece[4];
        readonly int hide,ridge,belly,web;
        const int Horn=0xffda91,Claw=0x382432,Inlay=0xf6a33f;
        public V Nose=>head.World(Snout);
        public V Foot(int index)=>paw[index].position;
        V Snout=>bird?P(0,-.082f,.35f):P(0,-.075f,.455f);
        public SkyBeast(Person person,bool ruler)
        {
            p=person;bird=p.form==BeastKind.Wing;young=!bird && p.age<3;
            size=bird?.748f:p.age<1?.383f:p.age==1?.54f:p.age==2?.712f:1.095f;
            headScale=young?1.32f:1;
            hide=bird?0x31536b:young?0xe8a238:0xa3472f;
            ridge=bird?0x192b50:young?0x943c29:0x5a2630;
            belly=bird?0xe8dbc1:young?0xffdf88:0xe89642;
            web=bird?0x3c8c94:young?0xdb6332:0xc96337;
            body=Add(person.name+" · breast");neck=Add("Keeled neck");
            head=Add(bird?"Moon owl":"Amber dragon");eyes=Add("Blinks");jaw=Add("Jaw");
            shade=Add("Folded wing shadow",Surface.Shade);
            BuildBody();BuildHead(ruler);
            for(int i=0;i<2;i++)BuildWing(i);
            BuildTail();
            for(int i=0;i<(bird?2:4);i++)BuildLeg(i);
            yaw=p.heading;
        }
        void BuildBody()
        {
            var g=body.mesh;
            g.Ball(P(0,.016f,-.077f),.334f,.338f,bird?.48f:.612f,hide,12,6);
            g.Ball(P(0,.082f,.25f),.312f,.349f,.349f,hide,10,6);
            g.Ball(P(0,-.092f,.184f),.273f,.294f,.441f,belly,10,6);
            for(int j=0;j<6;j++)
            {
                float r=j/5f;
                var s=P(0,.313f-.115f*r*r,.228f-.784f*r);
                if(!bird)g.Pole(s-Y(.052f),s+P(0,.225f-.063f*r,-.133f),.102f-r*.031f,.005f,ridge,5);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var root=P(sign*(.306f-.035f*r),.02f-r*.057f,.32f-r*.704f);
                    g.Ball(root,.049f,.093f,.083f,j%2==0?web:Shade(hide,.83f),6,3);
                }
            }
            var n=neck.mesh;
            n.Pole(Y(-.103f),Y(.651f),.243f,.164f,hide,10);
            n.Pole(P(0,-.035f,.057f),P(0,.591f,.076f),.211f,.129f,belly,9);
            if(!bird)for(int i=0;i<4;i++)
            {
                var root=P(0,.104f+.128f*i,-.154f);
                n.Pole(root,root+P(0,.088f,-.168f),.091f,.006f,ridge,5);
            }
            for(int i=0;i<18;i++)
            {
                var s=shade.mesh;
                V Rim(int j)=>P(.69f*Sin(j*Tau/18),0,.98f*Cos(j*Tau/18));
                int start=s.Count;
                s.Tri(V.Zero,Rim(i),Rim(i+1),0xdcdcdc);
                s.colors[start+1]=s.colors[start+2]=0;
            }
        }
        void BuildHead(bool ruler)
        {
            var g=head.mesh;
            g.Ball(Y(.035f),.26f,.239f,.266f,hide,11,6);
            if(bird)
            {
                g.Pole(Z(.183f),P(0,-.082f,.353f),.113f,.014f,Inlay,6);
                jaw.mesh.Pole(V.Zero,P(0,-.034f,.178f),.085f,.018f,0xb36624,6);
            }
            else
            {
                g.Ball(P(0,-.032f,.242f),.164f,.128f,.226f,hide,10,5);
                g.Ball(P(0,-.082f,.355f),.137f,.084f,.113f,ridge,9,4);
                jaw.mesh.Ball(P(0,-.027f,.108f),.148f,.067f,.182f,belly,9,4);
                if(!young)g.Pole(P(0,.068f,.351f),P(0,.173f,.384f),.052f,.002f,Horn,6);
                for(int i=0;i<3;i++)
                {
                    var baseAt=P(0,.191f+.034f*i,.171f-.086f*i);
                    g.Box(baseAt,.124f,.063f,.115f,belly,45,16);
                }
            }
            for(int s=-1;s<2;s+=2)
            {
                var root=P(.153f*s,.177f,-.083f);
                var horn=root+P(.089f*s,.165f,-.176f)*(young?.56f:1);
                g.Pole(root,horn,.086f,.053f,bird?ridge:0xaf6c34,7);
                g.Pole(horn,horn+P(-.02f*s,.156f,-.154f)*(young?.51f:1),.056f,.002f,bird?web:Horn,7);
                var ear=P(.191f*s,.038f,-.082f);
                g.Pole(ear,ear+P(.226f*s,.103f,-.245f),.126f,.012f,ridge,6);
                g.Pole(ear+Z(.051f),ear+P(.203f*s,.091f,-.188f),.088f,.004f,web,6);
                if(bird)g.Ball(P(s*.124f,.033f,.162f),.133f,.154f,.11f,belly,9,5);
                else
                {
                    g.Ball(P(.059f*s,-.034f,.441f),.022f,.014f,.014f,0x1d1620,7,3);
                    g.Pole(P(s*.106f,-.122f,.316f),P(s*.111f,-.189f,.351f),.026f,.003f,Horn,5);
                    g.Pole(P(s*.182f,-.065f,.002f),P(s*.339f,-.158f,-.159f),.103f,.006f,web,6);
                }
                V eye=bird?P(s*.132f,.056f,.244f):P(s*.169f,.065f,.185f);
                float radius=bird?.082f:young?.068f:.052f;
                var ball=eyes.mesh;
                ball.Ball(eye,radius,radius,radius,Claw,9,5);
                var iris=eye+P(s*.29f,0,.67f)*radius;
                ball.Ball(iris,radius*.73f,radius*.75f,radius*.46f,bird?Inlay:0x62c3b4,9,5);
                ball.Ball(iris+Z(.303f*radius),.32f*radius,.66f*radius,.263f*radius,0x101a25,7,4);
                ball.Ball(iris+P(-.22f,.29f,.53f)*radius,radius*.176f,radius*.187f,radius*.155f,0xfff5c1,6,3);
                g.Beam(eye+P(s*-.054f,radius*.97f,.021f),eye+P(s*.094f,radius*1.33f,-.053f),.059f,.068f,ridge);
            }
            if(ruler)Regalia.Crown(g,P(0,.211f,0),1.12f);
        }
        void BuildWing(int i)
        {
            int side=i==0?-1:1;
            var humerus=(wing[i]=Add("Wing · shoulder")).mesh;
            var fan=(tip[i]=Add("Wing · fold")).mesh;
            var hinge=P(side*.429f,.31f,-.141f);
            humerus.Pole(V.Zero,hinge,.097f,.067f,ridge,7);
            humerus.Ball(hinge,.086f,.095f,.082f,hide);
            if(bird)humerus.Ball(hinge*.5f-Z(.144f),.234f,.16f,.33f,hide,8,5);
            else
            {
                humerus.Pole(hinge,hinge+P(.062f*side,.131f,.045f),.047f,.003f,Horn,5);
                humerus.Tri(V.Zero,hinge,P(0,.011f,-.629f),web);
                humerus.Tri(V.Zero,P(0,.011f,-.629f),hinge,web);
            }
            V Rib(int j)
            {
                float f=j*.2f;
                return P(side*(.837f-.821f*f),.184f-.483f*f,-.254f-.621f*Sin(f*Tau*.31f));
            }
            for(int j=0;j<=5;j++)
            {
                var ray=Rib(j);
                if(bird)
                {
                    fan.Pole(ray*.042f,ray*.56f,.057f,.126f,web,6);
                    fan.Pole(ray*.55f,ray,.128f,.014f,j%2==0?ridge:hide,6);
                    fan.Pole(ray*.86f,ray*.89f,.051f,.047f,0xebb461,6);
                    continue;
                }
                fan.Pole(V.Zero,ray,.04f,.011f,ridge,6);
                if(j==5)continue;
                var end=Rib(j+1);var crest=(ray+end)*.423f-Y(.016f);
                int tint=Shade(web,.78f+j*.071f);
                fan.Face(V.Zero,ray,crest,end,tint);
                fan.Face(V.Zero,end,crest,ray,tint);
            }
        }
        void BuildTail()
        {
            for(int j=0;j<tail.Length;j++)
            {
                var g=(tail[j]=Add("Tail · "+j)).mesh;
                if(bird)
                {
                    var d=P((j-2)*.155f,.217f,-.775f+Math.Abs(j-2)*.096f);
                    g.Pole(V.Zero,d*.75f,.097f,.126f,hide,6);
                    g.Pole(d*.75f,d,.126f,.011f,web,6);
                    g.Pole(d*.82f,d*.88f,.099f,.081f,belly,6);
                    continue;
                }
                float rad=.195f-j*.032f;
                g.Pole(Z(.049f),Z(-.244f),rad,rad-.033f,j%2==0?hide:Shade(hide,.94f),9);
                g.Pole(P(0,rad*.7f,-.122f),P(0,rad*1.8f,-.199f),rad*.43f,.003f,ridge,5);
                if(j==4)g.Pole(-Z(.184f),-Z(.461f),.083f,.004f,Inlay,6);
            }
        }
        void BuildLeg(int i)
        {
            var upper=(arm[i]=Add("Haunch")).mesh;
            var shin=(leg[i]=Add("Hock")).mesh;
            var foot=(paw[i]=Add("Talons")).mesh;
            float r=bird?.087f:i>1?.172f:.132f;
            upper.Pole(Y(.064f),Y(-.334f),r,r*.63f,hide,8);
            upper.Ball(-Y(.06f),r*1.23f,r*1.46f,r*1.23f,hide,8,4);
            shin.Pole(Y(.056f),Y(-.318f),r*.69f,r*.464f,bird?Inlay:ridge,8);
            foot.Ball(Z(.054f),.123f,.079f,.156f,bird?0xc17432:hide,8,4);
            for(int j=-1;j<2;j++)
            {
                var toe=P(j*.064f,-.011f,.127f);
                foot.Pole(toe,toe+P(j*.03f,-.052f,.133f),.036f,.002f,bird?Claw:Horn,5);
            }
        }
        static float Smooth(float t)
        {
            t=Math.Clamp(t,0,1);return t*t*(3-2*t);
        }
        float yaw,walk;
        static float Direction(Spot v)=>(float)Math.Atan2(v.x,v.z)/Deg;
        void Feet(float cycle,float height,float level,Q facing,V origin)
        {
            for(int i=0;i<(bird?2:4);i++)
            {
                int side=i%2==0?-1:1;
                float sign=bird?1:i<2?1:-1;
                float phase=cycle+(i==0 || i==3?0:.5f);
                phase-=(float)Math.Floor(phase);
                float right=bird?.148f:.256f;
                float f=Math.Max(0,phase*2-1);
                float stride=phase>.5f?(.39f*Smooth(f)-.195f):(.195f-phase*.78f);
                float along=walk*stride;
                float h=height-level-.074f-Sin(f*Tau*.5f)*walk*.114f;
                float ang=-(float)Math.Atan2(along,h)/Deg;
                float flex=(float)Math.Acos(Math.Clamp(Math.Sqrt(along*along+h*h)/.636f,0,.999f))/Deg;
                var limb=arm[i];
                limb.position=origin+V.Transform(P(right*side,height,bird?0:sign*.356f)*size,facing);
                limb.scale=size;limb.rotation=facing*Rotation(0,ang+sign*flex);
                leg[i].Place(limb,-Y(.318f),Rotation(0,-2*flex*sign));
                paw[i].Place(leg[i],-Y(.318f));paw[i].rotation=facing*Rotation(side*6);
            }
        }
        public override void Pose(World w,float dt,float fraction=0)
        {
            float t=(w.Now+fraction)/World.Hz;
            bool mother=p.id==w.Court.dragon;
            bool baby=p.id==w.Court.hatchling;
            bool beside=w.NestActive && p.act==Intent.Nest && (mother || baby);
            float age=beside?w.NestTime+fraction/World.Hz:0;
            float tremble=beside?Smooth((age-4.24f)/.77f)*(1-Smooth((age-8.9f)/.61f)):0;
            float nuzzle=beside?Smooth((age-8.34f)/1.34f)*(1-Smooth((age-13.36f)/2.16f)):0;
            var other=w.PersonAt(mother?w.Court.hatchling:w.Court.dragon);
            if(other?.act!=Intent.Nest || other.Ground.Distance(p.Ground)>2.18f)nuzzle=0;
            float soon=beside && baby?Smooth((age-5)*.55f):1;
            float noseBow=beside && mother?Smooth((age-.7f)/3.32f)*(1-Smooth((age-6)/2)):0;
            bool falling=CombatMotion.Dropping(p,w.Now);
            float fall=falling?Smooth(((w.Now-p.fallenAt+fraction)/World.Hz-.08f)/.32f):0;
            bool asleep=(!falling && p.act==Intent.Fallen) || p.act==Intent.Sleep || p.act==Intent.Camp;
            bool eating=p.act==Intent.Eat;
            bool play=p.act==Intent.Play && !p.Walking;
            bool nestling=young && beside;
            float blend=1-(float)Math.Exp(-dt*16);
            float delta=(p.Facing-yaw)%360;
            if(delta>180)delta-=360;if(delta< -180)delta+=360;
            yaw+=delta*blend;
            walk+=((p.Walking?1:0)-walk)*blend;
            float cycle=(p.WalkDistance+p.Velocity.Length*fraction/World.Hz)/(.78f*size);
            float phase=cycle*Tau;
            float breath=Sin(t*(young?4.3f:2.46f)+p.id);
            var attack=new CombatMotion(p,w.Now,fraction);
            float hit=attack.drive,load=attack.coil,leap=attack.air,kick=attack.recoil;
            float flap=bird?Sin((walk>.3f?13.9f:3.36f)*t):Sin(t*(young?8.3f:3.14f));
            float perch=bird && asleep && p.Ground.Distance(CastlePlan.Perch)<.53f?1:0;
            float level=perch*2.28f+(bird?walk*(.545f+.066f*flap):0);
            level+=leap*(bird?.84f:.41f);
            if(nestling)level+=(1-soon)*.44f+.14f*Sin(soon*Tau*.5f);
            float height=level+(asleep?.311f:.627f)+.018f*breath-.023f*walk*Cos(phase*2)-.096f*hit-.103f*load-.322f*fall;
            V origin=BodyRoot(p)+P(p.Velocity)*(fraction/World.Hz);
            if(perch>0)origin+=Z(.87f*perch);
            if(nestling)origin=V.Lerp(P(CastlePlan.Nest,.024f),origin,soon);
            var facing=Rotation(yaw);
            var rotation=facing*Rotation(walk*Sin(phase)*3,hit*22-17*leap-13*load-17*kick+9*fall+walk*2.3f*Cos(phase*2),
                (walk*3.8f+1.4f)*Sin(phase)+(nestling?10*Sin(t*6.67f)*tremble:0));
            var basePoint=origin+V.Transform(Z(size*(.231f*hit-.13f*load-.12f*kick)),facing);
            var root=basePoint+Y(height*size);
            body.position=root;body.rotation=rotation;body.scale=size;
            shade.position=origin+Y(.013f);shade.scale=size;shade.rotation=facing;
            Feet(cycle,height,level,facing,basePoint);
            float idle=asleep?0:1;
            float spread=bird?walk+.5f*(1-walk)*(play?.6f:0):
                hit*.74f+(play?.372f:0)+(nestling?.42f:.09f)*tremble;
            if(attack.active)
            {
                spread=Math.Max(spread,.96f*attack.weight);
                flap=load+.65f*leap-hit;
            }
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                wing[i].Place(body,P(s*.2f,.151f,.14f),
                    Rotation(s*(37-47*spread),-11+11*spread,s*(7+idle*(3+flap*(2+spread*39))-13*spread)));
                tip[i].Place(wing[i],P(s*.429f,.31f,-.141f),
                    Rotation(s*(38-29*spread),-31+35*spread,-s*(13+18*spread*flap)));
            }
            for(int j=0;j<tail.Length;j++)
            {
                if(bird)tail[j].Place(body,-Z(.24f),Rotation(0,13+walk*18));
                else
                {
                    float wag=Sin(t*2.2f+p.id-.52f*j);
                    float swing=asleep?31:(5+8*walk+(play?9:0))*wag;
                    var rot=Rotation(swing,(j==0?-25:10)+idle*3.3f*breath);
                    if(j==0)tail[j].Place(body,P(0,.015f,-.482f),rot);
                    else tail[j].Place(tail[j-1],-Z(.219f),rot);
                }
            }
            var high=bird?P(0,.55f,.287f):P(0,.55f,.701f);
            if(asleep)high=P(.187f,.06f,bird?.281f:.631f);
            else if(eating)high=P(0,(bird?.16f:.032f)+Sin(t*5.92f)*.091f,.77f);
            high=V.Lerp(high,P(.187f,.06f,bird?.281f:.631f),fall);
            high+=P(.029f*breath,.019f*Cos(t*3.73f)-.235f*noseBow,.119f*hit);
            float nod=asleep?37:eating?39:6+breath*2.83f+18*noseBow-13*hit;
            var look=rotation*Rotation(beside?0:Sin(t*1.71f)*9*idle,nod,nestling?14*Sin(t*5.5f)*tremble:0);
            head.scale=headScale*size;head.position=body.World(high);head.rotation=look;
            if(nuzzle>0)
            {
                var axis=(CastlePlan.Lair-World.HatchMark).Unit;
                var contact=P(World.HatchMark+axis*(.475f+.036f*Sin(4.51f*age)),.568f+.039f*Sin(3.78f*age));
                var to=Rotation(Direction(axis)+(mother?180:0),mother?28.4f:-22.5f,(mother?-1:1)*Sin(4.6f*age)*9);
                var position=contact-V.Transform(Snout*head.scale,to);
                head.position=V.Lerp(head.position,position,nuzzle);head.rotation=Q.Slerp(look,to,nuzzle);
            }
            var throat=body.World(P(0,.194f,.268f));
            var axisNeck=head.position-throat;
            var local=V.Transform(axisNeck,Q.Conjugate(facing));
            neck.position=throat;neck.rotation=facing*Rotation(0,(float)Math.Atan2(local.Z,local.Y)/Deg);
            neck.scale=Math.Max(.43f*size,axisNeck.Length()/.655f);
            eyes.Place(head,V.Zero);eyes.visible=!asleep && (t+.319f*p.id)%4.75f>.126f;
            jaw.Place(head,P(0,-.123f,.134f),Rotation(0,hit*17+load*31+(eating?11+10*breath:2)+(nestling?tremble*18:0)));
        }
    }
}
