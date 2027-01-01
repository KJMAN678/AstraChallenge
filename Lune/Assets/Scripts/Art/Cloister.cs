using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        partial void Cloister()
        {
            int wall=0x524e64,cut=0x716a7b,paving=0x67657b,gold=0xd39b5a;
            var g=Add("The moon gallery",Surface.Vault).mesh;
            caveRoof=Add("Basalt hill");
            caveFront=Add("South gallery",Surface.Vault);
            crystals=Add("Blue fluorite",Surface.Rune);
            var light=crystals.mesh;
            g.Box(P(34,-.125f,1.93f),11.87f,.218f,9.42f,0x37364a);
            for(int i=0;i<21;i++)for(int j=0;j<15;j++)
            {
                float x=28.33f+i*.561f,z=-2.25f+j*.596f;
                g.Box(P(x,r.Range(-.041f,-.027f),z),.544f,.065f,.583f,r.Tone(paving,.18f),r.Range(-.7f,.7f));
            }
            V heart=P(34.55f,.023f,2.17f);
            for(int j=0;j<42;j++)
            {
                float a=j*Tau/42;
                g.Box(heart+Rad(a)*1.568f,.209f,.015f,.204f,r.Tone(0x8e7b72,.16f),a/Deg);
                g.Box(heart+Rad(a)*1.44f,.218f,.022f,.048f,gold,a/Deg);
                if(j%7==0)
                {
                    V v=heart+Rad(a)*1.39f;
                    light.Box(v+Y(.021f),.101f,.011f,.101f,0x69dccb,45);
                    g.Beam(v,heart+Rad(a+Tau/3)*1.39f,.035f,.021f,0x8f7653);
                }
            }
            void Wall(Geo stone,float x,float z,float length,int rows, bool alongX)
            {
                int count=(int)(length/.674f+1);
                for(int j=0;j<rows;j++)
                {
                    for(int i=0;i<count;i++)
                    {
                        float f=((i+.5f)/count-.5f)*length;
                        float dx=alongX?f:0,dz=alongX?0:f;
                        stone.Box(P(x+dx,.171f+j*.346f,z+dz),alongX?length/count-.012f:.66f,.338f,
                            alongX?.66f:length/count-.012f,r.Tone(j==rows-1?cut:wall,.158f));
                    }
                }
                stone.Box(P(x,rows*.346f+.062f,z),alongX?length+.144f:.826f,.141f,alongX?.85f:length+.11f,cut);
            }
            Wall(g,34,6.34f,11.61f,11,true);
            Wall(g,31.81f,.06f,3.88f,3,false);
            Wall(g,37.41f,4.6f,2.77f,5,false);
            Wall(g,34.51f,4.72f,1.46f,2,true);
            Wall(g,35.79f,-.56f,1.61f,1,true);
            for(int i=0;i<2;i++)
            {
                float x=i==0?28.62f:39.41f;
                Wall(g,x,-1.08f,2.45f,4,false);Wall(g,x,4.79f,2.82f,10,false);
                for(int j=0;j<2;j++)
                {
                    V o=P(x,0,j==0?.04f:3.44f);
                    Geo col=j==0?caveFront.mesh:g;
                    col.Pole(o,o+Y(2.48f),.431f,.382f,cut,9);
                    col.Pole(o+Y(2.429f),o+Y(2.615f),.50f,.46f,wall,9);
                    g.Pole(o,o+Y(.496f),.471f,.452f,cut,9);
                }
                for(int j=0;j<13;j++)
                {
                    float a=(j+.5f)*Tau/26;
                    caveRoof.mesh.Box(P(x,2.41f+Sin(a)*1.7f,1.74f+Cos(a)*1.7f),1.041f,.403f,.536f,
                        r.Tone(cut,.178f),0,-a/Deg);
                }
            }
            for(int i=0;i<5;i++)
            {
                V col=P(29.34f+i*2.34f,0,5.8f);
                g.Box(col+Y(1.8f),.472f,3.61f,.455f,cut);
                for(int j=0;j<4;j++)
                    g.Box(col+Y(.196f+j*1.10f),.577f,.215f,.638f,r.Tone(0x8b827e));
                if(i%2==1)
                {
                    g.Box(col+P(0,1.45f,-.482f),.161f,.189f,.818f,Oak);
                    g.Pole(col+P(0,1.436f,-.697f),col+P(0,1.61f,-.697f),.137f,.238f,Metal);
                    light.Pole(col+P(0,1.576f,-.697f),col+P(.082f,2.06f,-.697f),.16f,0,0xffb42a,7);
                }
            }
            // The lid is culled on approach. The ground and every actor remain continuous.
            for(int i=0;i<51;i++)
            {
                V o=P(r.Range(29.25f,38.72f),r.Range(2.85f,3.43f),r.Range(-1.94f,5.72f));
                caveRoof.mesh.Ball(o,r.Range(1.1f,2.28f),r.Range(1.33f,2.92f),r.Range(1.34f,2.35f),r.Tone(0x635f60,.23f),7,4);
            }
            for(int j=0;j<12;j++)
            {
                V o=P(r.Range(29.34f,38.82f),-.05f,j%2==0?5.53f:-2.03f);
                if(o.Z<0 && (o.X<31.68f || o.X>36.08f))continue;
                for(int k=0;k<4;k++)
                {
                    var a=o+Rad(k*1.659f)*.24f;
                    var b=a+P(r.Range(-.182f,.182f),r.Range(.348f,1.12f),r.Range(-.1f,.1f));
                    light.Pole(a,b,.098f,.078f,r.Tone(0x2684a7,.18f),5);
                    light.Pole(b,b+(b-a)*.25f,.084f,0,0x82e0ec,5);
                }
            }
            for(int j=0;j<67;j++)
            {
                V o=P(r.Range(28.9f,39),.007f,j%2==0?r.Range(4.84f,5.66f):r.Range(-2.11f,-1.49f));
                if(o.Z<0 && (o.X<31.68f || o.X>36.08f))continue;
                g.Ball(o,.26f,r.Range(.12f,.31f),.19f,r.Tone(cut,.23f),6,3);
            }
        }
    }
}
