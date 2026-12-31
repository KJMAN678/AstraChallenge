using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        readonly Piece[] remains=new Piece[Town.Houses.Length],scaffold=new Piece[Town.Houses.Length];
        readonly Piece[] embers=new Piece[14];
        void BuildRuins()
        {
            for(int i=0;i<remains.Length;i++)
            {
                var b=Town.Houses[i];
                var wreck=remains[i]=Add("Fallen stone");
                V o=P(b.x,0,b.z);
                wreck.position=o;
                var g=wreck.mesh;
                int tile=b.style==4?0x566072:0x984937;
                g.Box(Y(-.041f),b.width+.061f,.113f,b.depth+.03f,0x574a45);
                for(int j=0;j<54;j++)
                {
                    float edge=j%2==0?.46f:-.46f;
                    V s=P((j%3==0?edge:r.Range(-.44f,.44f))*b.width,
                        r.Range(.02f,.192f),(j%3==0?r.Range(-.46f,.49f):edge)*b.depth);
                    g.Box(s,r.Range(.14f,.49f),r.Range(.138f,.38f),r.Range(.186f,.497f),
                        r.Tone(j%4==0?tile:0x867971,.22f),r.Range(0,90),r.Range(-12,12),r.Range(-18,18));
                }
                for(int j=0;j<8;j++)
                {
                    V s=P(r.Range(-.31f,.31f)*b.width,.134f,r.Range(-.33f,.33f)*b.depth);
                    g.Box(s,b.width*r.Range(.26f,.611f),.174f,.133f,r.Tone(0x483029,.18f),r.Range(-79,78),8,r.Range(-12,11));
                }
                for(int j=0;j<4;j++)
                {
                    V s=P((j%2==1?1:-1)*b.width*.44f,0,(j<2?1:-1)*b.depth*.443f);
                    g.Pole(s,s+P(.087f,r.Range(.698f,1.835f),-.14f),.15f,.098f,0x49352c,5);
                }
                if(i==(int)Place.Weapon)
                {
                    V stand=P(Town.Counter)-o;
                    g.Box(stand+Y(.177f),2.642f,.179f,.58f,0x76432e,-11,18,4);
                    for(int k=0;k<6;k++)
                        g.Box(stand+P((k-2)*.307f,.225f,.632f),.316f,.044f,1.12f,k%2==0?0x9c4737:0xd6b280,-8,18,-12);
                }
                var stage=scaffold[i]=Add("Timber frame");stage.position=o;
                var f=stage.mesh;
                foreach(int s in new[]{-1,1})
                {
                    var foot=P(b.width*.51f*s,0,0);
                    foreach(int t in new[]{-1,1})f.Box(foot+P(0,1.26f,b.depth*.512f*t),.106f,2.51f,.107f,Oak);
                    f.Beam(foot-Z(b.depth*.5f),foot+P(0,2.43f,b.depth*.5f),.086f,.114f,Planks);
                    f.Box(foot+Y(1.676f),.56f,.077f,b.depth+.47f,Planks);
                    f.Box(foot+Y(2.34f),.089f,.112f,b.depth+.53f,Cedar);
                    f.Box(P(0,2.312f,b.depth*.512f*s),b.width+.273f,.131f,.091f,Oak);
                }
                for(int j=0;j<3;j++)f.Box(P(b.width*.3f,.33f+j*.143f,0),.62f,.128f,b.depth*.861f,Planks);
            }
            for(int j=0;j<embers.Length;j++)
            {
                var spark=embers[j]=Add("Windblown cinders",Surface.Glow);
                spark.mesh.Ball(default,.026f,.053f,.021f,j%3==0?0xffc034:0xff7840,5,3);
            }
        }
        void ShowWork(World w,float seconds)
        {
            foreach(var item in additions)item.visible=false;
            for(int i=0;i<w.Data.newHomes;i++)additions[i].visible=true;
            foreach(var item in remains)item.visible=false;
            foreach(var item in scaffold)item.visible=false;
            foreach(var item in embers)item.visible=false;
            int n=0;
            foreach(var project in w.Data.works)
            {
                int i=project.site;
                if(project.loft){scaffold[i].visible=true;continue;}
                if(project.expansion){scaffold[i].visible=true;additions[i-Town.OriginalBuildings].visible=true;continue;}
                remains[i].visible=true;
                scaffold[i].visible=project.finish>=0;
                if(project.started+95*World.Hz<w.Now)continue;
                while(n<embers.Length)
                {
                    float a=n*2.71f;
                    float u=(seconds*.53f+n*.3933f)%1;
                    var e=embers[n++];
                    e.position=remains[i].position+P(1.36f*Cos(a)+u*.688f,.33f+u*1.74f,1.158f*Sin(a));
                    e.visible=true;e.scale=(1-u)*1.65f;
                }
            }
        }
    }
}
