using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public abstract class Actor : Model
    {
        internal RoomLayout layout;
        protected V BodyRoot(Person p)=>layout?.Root(p)??Indoors.Root(p);
        public abstract void Pose(World world,float dt,float fraction=0);
    }

    // Hoofed deer and wolves use four independent two-link chains and paired diagonal steps.
    public sealed class Beast : Actor
    {
        readonly Person p;
        readonly Piece trunk,head,tail,shade,collar;
        readonly Piece[] thigh=new Piece[4],shin=new Piece[4],paw=new Piece[4];
        readonly bool deer;
        readonly int fur,dark,face,foot;
        readonly float scale;
        float yaw,walk;
        public Beast(Person person,bool ruler=false)
        {
            p=person;
            deer=p.species==Species.Wildlife;
            fur=deer?0xae6841:p.name==World.SilverWolf?0x8193a5:p.id%3==0?0x596274:p.id%3==1?0x714659:0x4b525a;
            dark=Shade(fur,.63f);face=deer?0xffe5b1:0xbfc6c0;foot=deer?0x453531:0x313340;
            scale=(ruler?1.16f:1f)*(deer?1.09f:1f)*(p.age<1?.54f:p.age==1?.82f:1f)*(p.talent==Talent.Defender?1.21f:1);
            trunk=Add(p.name+" body");head=Add("Muzzle");tail=Add("Tail");collar=Add("Leather band");
            shade=Add("Paw shadows",Surface.Shade);
            var body=trunk.mesh;
            body.Ball(P(0,.035f,-.053f),.241f,.321f,.657f,fur,10,5);
            body.Ball(P(0,.105f,.31f),.284f,.352f,.344f,fur,9,4);
            body.Ball(P(0,-.012f,.404f),.211f,.298f,.295f,face,7,4);
            body.Ball(P(0,.067f,-.419f),.232f,.29f,.268f,Shade(fur,.91f),8,4);
            body.Pole(P(0,.061f,.303f),P(0,deer?.654f:.368f,.565f),.232f,.172f,fur,9);
            float neck=deer?.478f:.288f;
            collar.mesh.Pole(P(0,neck-.094f,.477f),P(0,neck-.024f,.501f),.246f,.232f,0x922e25,10);
            collar.mesh.Ball(P(0,neck-.066f,.706f),.048f,.065f,.044f,0xf7bf56);
            for(int side=-1;side<=1;side+=2)
            {
                if(!deer)
                {
                    for(int i=0;i<7;i++)
                        body.Pole(P(.138f*side,.258f-i*.059f,.348f),P(.285f*side,.329f-i*.081f,.119f),.109f,0,i%2==0?dark:fur,5);
                }
                else for(int i=0;i<8;i++)
                    body.Ball(P(side*(.193f+.017f*Cos(i)),.161f+.057f*Sin(i),-.035f-.048f*i),.035f,.032f,.035f,face,5,2);
            }
            var h=head.mesh;
            if(ruler)Regalia.Crown(h,P(0,.142f,.083f),1.315f);
            h.Ball(default,.196f,.194f,.223f,fur,9,5);
            h.Pole(P(0,-.061f,.09f),P(0,-.073f,.344f),.139f,.075f,face,8);
            h.Pole(P(0,-.031f,.106f),P(0,-.054f,.303f),.113f,.078f,fur,7);
            h.Ball(P(0,-.045f,.34f),.085f,.054f,.06f,foot,7,3);
            h.Ball(P(0,-.143f,.211f),.092f,.053f,.144f,face,7,3);
            for(int s=-1;s<=1;s+=2)
            {
                h.Pole(P(.122f*s,.104f,-.047f),P(s*(deer?.341f:.207f),deer?.204f:.322f,-.078f),.1f,0,fur,6);
                h.Tri(P(s*.069f,.126f,.044f),P(s*.175f,.105f,.046f),
                    P(s*(deer?.292f:.195f),deer?.176f:.281f,-.02f),deer?0xe3a27e:0xb47169);
                h.Ball(P(.112f*s,.022f,.173f),.033f,.026f,.027f,0x201e23,6,3);
                h.Ball(P(.119f*s,.025f,.186f),.022f,.017f,.015f,deer?0xcc9047:0xffaf44,5,2);
                h.Pole(P(.052f*s,.079f,.18f),P(.159f*s,.089f,.113f),.025f,.022f,dark,6);
                if(deer)
                {
                    V root=P(s*.091f,.16f,-.074f);
                    V mid=P(s*.191f,.478f,-.176f);
                    h.Pole(root,mid,.032f,.024f,0x674530,6);
                    h.Pole(mid,P(s*.287f,.62f,-.137f),.023f,0,0xd69c5d,6);
                    h.Pole(V.Lerp(root,mid,.43f),P(.29f*s,.471f,.077f),.028f,0,0xb48655,6);
                    h.Pole(mid,P(s*.125f,.627f,-.062f),.022f,0,0xb48655,6);
                }
                else
                {
                    h.Pole(P(s*.092f,-.132f,.229f),P(s*.087f,-.191f,.232f),.019f,.006f,0xffedcf,5);
                    h.Pole(P(s*.109f,-.047f,.037f),P(s*.25f,-.186f,-.062f),.093f,0,face,7);
                }
            }
            if(deer)tail.mesh.Pole(default,P(0,.121f,-.204f),.099f,.065f,face);
            else
            {
                tail.mesh.Pole(default,P(0,-.157f,-.38f),.085f,.131f,fur);
                tail.mesh.Pole(P(0,-.157f,-.38f),P(0,-.27f,-.617f),.13f,.076f,dark);
                tail.mesh.Pole(P(0,-.27f,-.617f),P(0,-.31f,-.78f),.079f,0,face);
            }
            for(int i=0;i<4;i++)
            {
                thigh[i]=Add("Hip");shin[i]=Add("Shank");paw[i]=Add(deer?"Hoof":"Paw");
                thigh[i].mesh.Pole(Y(.06f),Y(-.325f),i>=2?.16f:.122f,deer?.047f:.086f,fur,7);
                shin[i].mesh.Pole(Y(.019f),Y(-.316f),deer?.05f:.076f,deer?.034f:.058f,Shade(fur,.8f),7);
                paw[i].mesh.Ball(P(0,-.012f,.045f),deer?.055f:.081f,.068f,deer?.083f:.126f,foot,7,3);
            }
            for(int i=0;i<14;i++)
            {
                var g=shade.mesh;
                V Fade(int j)=>P(.507f*Sin(j*Tau/14),0,.884f*Cos(j*Tau/14));
                int n=g.Count;
                g.Tri(default,Fade(i),Fade(i+1),0xededed);g.colors[n+1]=0;g.colors[n+2]=0;
            }
            yaw=p.heading;
        }

        public override void Pose(World world,float dt,float fraction=0)
        {
            float sec=(world.Now+fraction)/World.Hz;
            var keeper=world.PersonAt(p.raisedBy);
            bool called=keeper!=null && keeper.Alive && !deer && !p.deployed && !p.Walking && p.battle<0 &&
                (p.act==Intent.Follow || p.act==Intent.Rest || p.act==Intent.Play) &&
                keeper.job==Profession.Tamer && keeper.act==Intent.Work && !keeper.Walking &&
                keeper.Ground.Distance(p.Ground)<3.5f;
            var direction=called?keeper.Ground-p.Ground:default;
            float facing=called?(float)Math.Atan2(direction.x,direction.z)/Deg:p.Facing;
            float delta=(facing-yaw)%360;
            if(delta>180)delta-=360;if(delta<-180)delta+=360;
            yaw+=delta*(1-(float)Math.Exp(-dt*17));
            walk+=((p.Walking?1:0)-walk)*(1-(float)Math.Exp(-dt*13));
            float cycle=(p.WalkDistance+p.Velocity.Length*fraction/World.Hz)/(.87f*scale);
            float phase=cycle*Tau;
            var attack=new CombatMotion(p,world.Now,fraction);
            float hit=attack.drive,load=attack.coil,leap=attack.air,kick=attack.recoil;
            float fall=CombatMotion.Dropping(p,world.Now)?CombatMotion.Rise((world.Now-p.fallenAt+fraction)/World.Hz,.07f,.39f):
                p.act==Intent.Fallen?1:0;
            float down=p.act==Intent.Camp?.346f:fall*.346f;
            float h=.623f-.026f*Cos(phase*2)*walk+.011f*Sin(sec*2.4f)-down+.284f*leap-.164f*load-.083f*hit;
            V root=BodyRoot(p)+P(p.Velocity)*(fraction/World.Hz);
            Q rot=Rotation(yaw);
            float lunge=.359f*hit-.145f*load-.117f*kick-.166f*fall;
            trunk.position=root+V.Transform(P(0,h,lunge)*scale,rot);trunk.scale=scale;
            trunk.rotation=rot*Rotation(0,10*hit-16*leap+8*load-16*kick+2.4f*Sin(phase*2)*walk,2*Sin(phase)*walk+6*kick+24*fall);
            tail.Place(trunk,P(0,.139f,-.571f),Rotation(called?44*Sin(10*sec):18*Sin(2.68f*sec+p.id),-14+12*walk-18*load+15*leap+(called?25:0)));
            bool eat=p.act==Intent.Eat;
            head.Place(trunk,P(0,(deer?.658f:.395f)-(eat?.324f:.3f*fall),.599f),Rotation(4*Sin(sec*1.31f),eat?46:called?-12+6*Sin(sec*8):5-15*hit-12*load+11*kick+13*fall));
            collar.visible=p.raisedBy>=0 ||p.army;collar.Place(trunk,default);
            shade.position=root+Y(.008f);shade.rotation=rot;shade.scale=scale;
            for(int i=0;i<4;i++)
            {
                bool front=i<2;
                int s=i%2==0?-1:1;
                float c=cycle+(i==1||i==2?.5f:0);c-=(float)Math.Floor(c);
                float swing=c>.5f?2*c-1:0;
                float z=(c>.5f?.435f*(swing*swing*(3-2*swing)-.5f):(.25f-c)*.87f)*walk;
                z+=leap*(front?.359f:-.31f)+(front?.04f:-.27f)*hit+.118f*load;
                float pitch=front?-.354f:.358f;
                float y=h-.078f-Sin(swing*Tau*.5f)*.091f*walk-.398f*leap+
                    pitch*Sin((10*hit-16*leap+8*load-16*kick)*Deg);
                float angle=(float)Math.Atan2(z,y)/Deg;
                float bend=(float)Math.Acos(Math.Min(.998f,Math.Sqrt(z*z+y*y)/.62f))/Deg*(front?-1:1);
                var top=thigh[i];
                top.position=trunk.World(P(s*.145f,0,front?.354f:-.358f));top.scale=scale;
                top.rotation=rot*Rotation(0,-angle-bend);
                shin[i].Place(top,Y(-.31f),Rotation(0,2*bend));paw[i].Place(shin[i],Y(-.31f));paw[i].rotation=rot;
            }
        }
    }
}
