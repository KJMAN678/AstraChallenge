using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        // Outside the walking routes the river meanders through low hills.
        // A separate seed leaves the streets, gardens and buildings unchanged.
        void Valley()
        {
            var land=Town.Outdoor;
            var seed=new Seed(4479+Region*123);
            var woods=Add("Valley pines",Surface.Canopy).mesh;
            const int apron=34,across=11;
            const float grass=-.06f,level=-.49f;
            int rows=(int)Math.Ceiling((land.z1-land.z0)/4);
            float Beyond(int i)=>i<=16?4*i:i<=32?64+8*(i-16):192+128*(i-32)*(i-32);
            float Row(int j)=>j<0?land.z0-Beyond(-j):j>rows?land.z1+Beyond(j-rows):
                land.z0+(land.z1-land.z0)*j/rows;
            float Bank(float z,int side)
            {
                float offset=z-Math.Clamp(z,land.z0,land.z1);
                float d=Math.Abs(offset);
                float bend=Sin(offset*.097f)*6+Sin(offset*.024f)*5;
                float width=.86f*Sin(d*.33f)+Math.Min(d*.047f,3);
                return (side<0?Town.NearBank:Town.FarBank)-bend*Math.Min(1,d/14)+side*width;
            }
            void Channel(float z,float next)
            {
                V Edge(float at,int side)=>P(Bank(at,side)+side*.15f,level,at);
                water.Face(Edge(z,-1),Edge(next,-1),Edge(next,1),Edge(z,1),seed.Tone(palette.river,.039f));
            }
            // The stone-lined stretch is built with the bridge.
            Channel(land.z0,-27);Channel(37,land.z1);
            for(int j=-apron;j<rows+apron;j++)
                if(j<0 || j>=rows)Channel(Row(j),Row(j+1));

            void Meadow(V a,V b,V c,int color)
            {
                var mid=(a+b+c)/3;
                float outlying=Math.Max(Math.Max(land.x0-mid.X,mid.X-land.x1),
                    Math.Max(land.z0-mid.Z,mid.Z-land.z1));
                if(outlying<=0){terrain.Tri(a,b,c,color);return;}
                float grove=.5f+.24f*Sin(mid.X*.29f+mid.Z*.12f)+.22f*Cos(mid.Z*.38f-mid.X*.14f);
                float tint=Math.Min(1,outlying/12);
                int turf=Mix(color,Mix(0x9eaa57,0x476542,grove),tint);
                terrain.Tri(a,b,c,seed.Tone(turf,.069f*tint));
                if(outlying<3 || outlying>168 || seed.Value()>grove*.59f)return;
                if(outlying>63)
                {
                    // A single silhouette per distant group keeps the skyline
                    // continuous in portrait views without drawing full trees.
                    float size=seed.Range(2.4f,5.4f);
                    woods.Pole(mid-Y(.35f),mid+Y(size),.38f*size,0,seed.Tone(0x345b3d,.22f),5);
                    return;
                }
                int trees=1+seed.Next(3);
                for(int i=0;i<trees;i++)
                {
                    var root=V.Lerp(V.Lerp(a,b,seed.Value()),c,seed.Range(.08f,.79f));
                    float h=seed.Range(1.75f,4.81f);
                    int green=seed.Tone(0x345b3d,.25f);
                    woods.Pole(root-Y(.23f),root+Y(h*.75f),.31f*h,0,green,6);
                    woods.Pole(root+Y(.31f*h),root+Y(h),.226f*h,0,Shade(green,1.21f),6);
                }
            }

            // Adjacent rows share the bank and every slope vertex. Increase
            // spacing in the distance so even narrow windows have a horizon.
            for(int side=-1;side<=1;side+=2)
            {
                int color=side<0?0x859044:0x789341;
                float border=side<0?land.x0:land.x1;
                var last=new V[across+apron+1];var line=new V[last.Length];
                for(int j=-apron;j<=rows+apron;j++)
                {
                    float z=Row(j),bank=Bank(z,side);
                    for(int i=0;i<line.Length;i++)
                    {
                        float x=i<across?bank+(border-bank)*i/across:border+side*Beyond(i-across);
                        float distance=Math.Max(Math.Abs(z-Math.Clamp(z,land.z0,land.z1)),(x-border)*side);
                        float rise=Math.Min(1,distance/18)*Math.Min(1,Math.Abs(x-bank)/10);
                        float hill=3.1f+1.55f*Sin(x*.13f+z*.11f)+1.19f*Cos(z*.239f-x*.057f);
                        line[i]=P(x,grass+rise*hill,z);
                    }
                    if(j>-apron)
                    {
                        terrain.Face(last[0],line[0],line[0]-Y(.8f),last[0]-Y(.8f),0x67603d);
                        for(int i=1;i<line.Length;i++)
                        {
                            V a=last[i-1],b=line[i-1],c=line[i],d=last[i];
                            if(side<0)(b,d)=(d,b);
                            Meadow(a,b,c,color);Meadow(a,c,d,color);
                        }
                    }
                    (last,line)=(line,last);
                }
            }
        }
    }
}
