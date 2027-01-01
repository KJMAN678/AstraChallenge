using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;
using static Lune.MoonHalls;

namespace Lune.Art
{
    public sealed partial class Village
    {
        const int Basalt=0x443e58,Granite=0x70667c,Vein=0x968490,Inlay=0xe6ae57;
        readonly Seed mine=new Seed(54777);
        Piece cofferLid,treasureGleam;
        void DeepHalls()
        {
            var g=Add("Cutaway • the lower cloister",Surface.Vault).mesh;
            var light=Add("Moonstone & fire",Surface.Rune).mesh;
            var river=Add("The sunless river",Surface.Water).mesh;
            // Pave the two banks separately. The old gallery meets this floor
            // flush at both doorways, including in an uninterrupted follow shot.
            void Pave(float lo,float hi,int tiles,int tint)
            {
                g.Box(P((West+East)/2,-.084f,(lo+hi)/2),East-West,.162f,hi-lo,0x272036);
                float step=(hi-lo)/tiles;
                for(int i=0;i<27;i++)for(int j=0;j<tiles;j++)
                {
                    var o=P(West+(i+.5f)*2/3,.001f,lo+(j+.5f)*step);
                    float a=.324f,b=step*.483f;
                    int stone=mine.Tone(tint,.12f);
                    if(i==0 || i==26 || j==tiles-1 || j==0)stone=mine.Tone(Granite,.15f);
                    g.Face(o+P(-a,0,-b),o+P(-a,0,b),o+P(a,0,b),o+P(a,0,-b),stone);
                }
            }
            Pave(Near,North,12,0x766e7f);Pave(South,Far,11,0x71617a);
            for(int i=0;i<Walls.Length;i++)
            {
                var w=Walls[i];
                int rows=i==4?5:i==0||i==2?4:i==1?3:i==6?3:1;
                Masonry(g,w,rows);
                if(i<3)Masonry(caveFront.mesh,w,10,rows);
            }
            // Partial arches read as gates even with the upper masonry hidden.
            foreach(float door in new[]{30.125f,37.74f})
            {
                float half=door<Divide?1.31f:1.43f;
                for(int edge=-1;edge<=1;edge+=2)
                {
                    V o=P(door+edge*half,0,North);
                    Column(g,o,1.32f);
                    light.Box(o+P(0,1.39f,0),.226f,.19f,.226f,door<Divide?0x49dded:0xffb53d,45);
                    caveFront.mesh.Pole(o+Y(1.33f),o+Y(2.28f),.28f,.28f,Granite);
                }
                for(int j=0;j<11;j++)
                {
                    float angle=(j+.5f)*Tau/22;
                    caveFront.mesh.Box(P(door+half*Cos(angle),2.26f+half*Sin(angle),North),
                        .56f,.409f,.93f,j==5?Inlay:mine.Tone(Vein),0,0,angle/Deg);
                }
                for(int j=0;j<3;j++)g.Box(P(door,.013f,North-.42f+j*.42f),2.38f,.026f,.38f,0x978579);
            }
            for(int i=0;i<=10;i++)
            {
                V o=P(West+i*1.8f,0,South);
                g.Box(o+Y(.28f),.71f,.56f,.81f,Basalt);
                g.Box(o+Y(.60f),.77f,.12f,.85f,Vein);
                if(i%2==1)light.Box(o+P(0,.55f,-.433f),.16f,.16f,.035f,0x51bad3,0,0,45);
            }
            UndergroundRiver(g,river,light);
            CrystalSpring(g,river,light);
            ArchiveRoom(g,light);
            Reliquary(g,light);
            WeatheredStone(g,light);
        }

        void Masonry(Geo g,Footprint b,int rows,int start=0)
        {
            float dx=b.x1-b.x0,dz=b.z1-b.z0,x=(b.x0+b.x1)/2,z=(b.z0+b.z1)/2;
            bool across=dx>dz;
            int count=(int)Math.Ceiling(Math.Max(dx,dz)/.81f);
            for(int j=start;j<rows;j++)
            for(int i=0;i<count;i++)
            {
                float t=(i+.5f)/count-.5f;
                g.Box(P(x+(across?dx*t:0),.171f+j*.348f,z+(across?0:dz*t)),
                    (across?dx/count:dx)-.016f,.336f,(across?dz:dz/count)-.016f,
                    mine.Tone(j==rows-1?Granite:Basalt,.182f));
            }
            g.Box(P(x,.348f*rows+.045f,z),dx+.083f,.102f,dz+.083f,Vein);
        }
        void Column(Geo g,V o,float h)
        {
            g.Box(o+Y(.113f),.67f,.226f,.68f,Basalt);
            g.Pole(o+Y(.224f),o+Y(h-.19f),.294f,.241f,Granite,8);
            g.Pole(o+Y(h-.28f),o+Y(h-.222f),.273f,.27f,Inlay,8);
            g.Box(o+Y(h-.104f),.63f,.212f,.63f,Vein);
        }
        static void Beacon(Geo g,Geo light,V v,float k=1)
        {
            g.Pole(v,v+Y(.16f*k),.278f*k,.369f*k,0x614238,8);
            g.Pole(v+Y(.147f*k),v+Y(.219f*k),.367f*k,.359f*k,Inlay,8);
            for(int j=0;j<4;j++)
            {
                V a=v+Y(.213f*k)+Rad(2.27f*j)*(.102f*k);
                light.Pole(a,a+P(.097f*k,(.42f+.125f*Sin(3.7f*j))*k,.028f*k),.138f*k,.004f,
                    j==0?0xffda72:0xe36a17,6);
            }
        }
        void UndergroundRiver(Geo g,Geo river,Geo light)
        {
            river.Face(P(West,-.024f,Far),P(West,-.024f,Near),P(East,-.024f,Near),P(East,-.024f,Far),
                0x1b4860,0x163151);
            foreach(var bank in Channel)
            {
                float span=bank.x1-bank.x0;
                foreach(float z in new[]{Near,Far})
                {
                    g.Box(P(bank.x0+span*.5f,.073f,z),span,.177f,.25f,Basalt);
                    for(int i=0;i<(int)(span/.4f);i++)
                    {
                        float f=(i+.5f)/(int)(span/.4f);
                        V v=P(bank.x0+f*span,-.047f,z+(z==Near?-1:1)*mine.Range(.23f,.53f));
                        g.Ball(v,.29f,mine.Range(.10f,.38f),.338f,mine.Tone(Granite,.24f),6,3);
                    }
                }
            }
            // One jointed timber span and one shallow masonry arch. Their
            // crown heights come from the same function as the walkers' feet.
            void Cross(float x,bool wood)
            {
                float lo=Far-.4f,span=Near+.4f-lo;
                int count=wood?24:14;
                V At(float dx,float t,float h=0)
                {
                    float z=lo+t*span;
                    return P(x+dx,MoonHalls.Height(new Spot(x,z))+h,z);
                }
                for(int j=0;j<count;j++)
                {
                    float t=(j+.5f)/count;
                    float tilt=(float)Math.Atan2(At(0,j/(float)count).Y-At(0,(j+1f)/count).Y,span/count)/Deg;
                    if(wood)
                    {
                        g.Box(At(0,t,-.058f),mine.Range(2.45f,2.61f),.134f,span/count-.015f,
                            mine.Tone(0xb77543,.225f),mine.Range(-.49f,.49f),tilt);
                    }
                    else for(int i=-1;i<=1;i++)
                        g.Box(At(i*.862f,t,-.094f),.846f,.213f,span/count-.011f,mine.Tone(0x9d91a1),0,tilt);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        float edge=sign*1.175f;
                        if(wood)g.Box(At(sign*.958f,t,.013f),.063f,.016f,.06f,Metal);
                        else g.Box(At(edge,t,.104f),.251f,.208f,span/count-.012f,Granite,0,tilt);
                    }
                }
                for(int side=-1;side<=1;side+=2)
                {
                    float edge=1.19f*side;
                    for(int j=0;j<=4;j++)
                    {
                        V post=At(edge,j*.25f);
                        if(wood)
                        {
                            g.Box(post+Y(.383f),.147f,.976f,.156f,Cedar);
                            g.Box(post+Y(.783f),.169f,.084f,.178f,0xe2b878);
                            if(j==4)continue;
                            for(int rope=0;rope<2;rope++)
                            for(int n=0;n<4;n++)
                            {
                                V Knot(int k)=>At(edge,j*.25f+k/16f,.38f+rope*.356f-Sin(k*Tau/8)*.096f);
                                g.Beam(Knot(n),Knot(n+1),.041f,.041f,0xd19656);
                            }
                        }
                        else
                        {
                            g.Box(post+Y(.18f),.347f,.5f,.31f,Basalt);
                            g.Box(post+Y(.423f),.363f,.094f,.33f,Vein);
                            light.Box(post+Y(.49f),.122f,.046f,.122f,0x55cae4,45);
                        }
                    }
                }
            }
            Cross(Wood,true);Cross(MoonHalls.Stone,false);
        }

        void WeatheredStone(Geo g,Geo light)
        {
            // Expose the coarse outer strata on the cutaway. Only low scree
            // extends beyond the wall, where a traveller may be walking.
            var rock=Add("Shale & patches of moss").mesh;
            void Border(V start,V end,V outwards,int n,float height)
            {
                for(int j=0;j<n;j++)
                {
                    V v=V.Lerp(start,end,(j+mine.Value()*.48f)/n);
                    float w=mine.Range(.38f,.94f),h=mine.Range(.37f,1.19f)*height;
                    int tone=mine.Tone(j%3==0?0x69646a:0x494557,.21f);
                    rock.Ball(v+outwards*.25f,w,h,w*.96f,tone,6,3);
                    for(int i=0;i<4;i++)
                    {
                        V chip=v+outwards*mine.Range(.55f,1.71f)+Rad(i*2.4f)*.34f;
                        float size=mine.Range(.21f,.53f);
                        rock.Ball(chip,size,size*.47f,size*.86f,mine.Tone(i==0?0x717a50:tone,.23f),6,3);
                    }
                    if(j%4!=0)continue;
                    for(int i=0;i<7;i++)
                    {
                        V tip=v+outwards*mine.Range(.42f,1.14f)+Rad(i*2.399f)*.42f;
                        rock.Pole(tip,tip+Y(mine.Range(.23f,.61f))+Rad(i)*.15f,.111f,.021f,
                            mine.Tone(i==0?0xb8c075:0x597148,.26f),5);
                    }
                }
            }
            V sw=P(West,-.06f,South),se=P(East,-.06f,South);
            Border(sw,se,-Z(1),31,.62f);
            Border(sw,P(West,-.06f,North),-X(1),32,.93f);
            Border(se,P(East,-.06f,North-1.6f),X(1),30,1.78f);
            Border(P(West,-.06f,North),P(28.33f,-.06f,North),Z(1),10,1.64f);
            // Mineral seams, worn stones and silt break up the regular paving.
            for(int j=0;j<50;j++)
            {
                V v=j<24?P(mine.Range(24,32.92f),.02f,mine.Range(-9.56f,-3.23f)):
                    P(mine.Range(24.3f,40.64f),.02f,mine.Range(-21.78f,-15.59f));
                if(v.Z<Far && Math.Abs(v.X-Chest.x)<3.17f)continue;
                for(int i=0;i<4;i++)
                {
                    float size=mine.Range(.041f,.16f);
                    g.Ball(v+Rad(i*1.62f)*mine.Range(.042f,.37f),size,.44f*size,size*.75f,
                        mine.Tone(i%2==0?0x888091:0x49465a,.26f),5,2);
                }
            }
            for(int j=0;j<6;j++)
            {
                V v=P(30.06f+j*1.178f,.01f,Near-.32f);
                for(int i=0;i<3;i++)
                {
                    V a=v+Rad(i*2.4f)*.22f;
                    V b=a+Y(mine.Range(.21f,.59f))+Rad(i*2.4f)*.19f;
                    light.Pole(a,b,.09f,.06f,0x216598,5);
                    light.Pole(b,b+(b-a)*.36f,.06f,0,0x58c6cf,5);
                }
            }
            // A fall of water hides the upstream end of the river.
            for(int j=0;j<12;j++)
            {
                V v=P(East-.52f,.005f,Far+.37f+j*.376f);
                float h=mine.Range(.47f,2.14f);
                g.Pole(v,v+Y(h),.53f,.348f,mine.Tone(Granite,.25f),7);
                if(j<3 || j>7)continue;
                V baseAt=v-X(.822f);
                streams.Face(baseAt-Z(.195f),baseAt+Z(.195f),v+Y(h)+Z(.189f),v+Y(h)-Z(.189f),0x4ca1bc);
                for(int k=0;k<4;k++)water.Ball(baseAt+Rad(k*2.4f)*.22f,.29f,mine.Range(.066f,.154f),.24f,
                    mine.Tone(0x8ad3d3,.14f),6,2);
            }
        }
    }
}
