using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void Courtyard(CourtView v,Heraldry c)
        {
            var a=v.plan;
            var g=v.courtyard.mesh;
            float mid=a.gate.x;
            // A narrow inlay marks the path from the portcullis to the audience hall.
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<16;i++)
                {
                    float z=10.37f+i*.742f;
                    int tint=a.dark?0x987762:0xc3ad7a;
                    var p=P(mid+s*1.02f,.004f,z);
                    g.Box(p,.103f,.012f,.709f,tint);
                    g.Box(p+X(.116f*s),.112f,.011f,.713f,a.dark?0x452d3c:0x65766a);
                    g.Box(p+P(.065f*s,.008f,.351f),.157f,.009f,.157f,c.edge,45);
                }
            }
            if(!a.dark)
            {
                for(int k=0;k<10;k++)
                {
                    float phi=k*Tau/10;
                    var p=P(a.centre,.013f)+Rad(phi)*1.21f;
                    g.Box(p,.426f,.018f,.34f,0x647568,k*36);
                    g.Box(p+Y(.015f),.164f,.013f,.164f,0xe4cb8b,k*36+45);
                }
                var star=P(mid,.011f,12.93f);
                g.Disc(star,.865f,0x616558,12);
                g.Disc(star+Y(.002f),.786f,0xbd985b,12);
                g.Disc(star+Y(.004f),.723f,0x616e64,12);
                for(int k=0;k<8;k++)
                {
                    float phi=k*Tau/8;
                    var q=star+Y(.008f);
                    g.Tri(q+Rad(phi-.39f)*.18f,q+Rad(phi)*(k%2==0?.64f:.44f),q+Rad(phi+.39f)*.18f,Ivory);
                }
                g.Disc(star+Y(.012f),.138f,brass,8);
                Provisions(v,c);
                return;
            }
            // The volcanic ground breaks into pockets of reeds, slate and loose straw.
            var scatter=Add("Obsidian · reed beds").mesh;
            var seed=new Seed(4451);
            void Patch(Spot place,float radius,int soil,int grass)
            {
                var center=P(place,.0015f);
                scatter.Disc(center,radius,soil,11);
                for(int i=0;i<46;i++)
                {
                    var p=center+Rad(i*2.372f)*seed.Range(radius*.66f,radius*1.042f);
                    if(i%5==0)
                    {
                        var s=seed.Range(.074f,.164f);
                        scatter.Ball(p+Y(.073f),s,.087f,s*.831f,seed.Tone(c.rock,.22f),5,2);
                    }
                    else
                    {
                        for(int j=0;j<3;j++)
                        {
                            var u=p+Rad(2.41f*j)*.053f;
                            var d=u+Rad(2.41f*j)*.074f+Y(seed.Range(.064f,.206f));
                            scatter.Pole(u,d,.039f,.002f,seed.Tone(grass,.33f),3);
                        }
                    }
                }
            }
            Patch(CastlePlan.Perch,1.64f,0x514340,0x8c824e);
            Patch(CastlePlan.Kennel,1.62f,0x604634,0xba9152);
            Patch(CastlePlan.Nest,1.41f,0x774934,0xd79a4c);
            Patch(CastlePlan.Lair,1.48f,0x673e37,0x965e48);
            for(int i=0;i<42;i++)
            {
                float z=11.67f+.29f*i;
                if(z>13.2f && z<16.2f)continue;
                float x=a.bounds.x0+seed.Range(.32f,.84f);
                scatter.Ball(P(x,.04f,z),seed.Range(.19f,.391f),seed.Range(.152f,.56f),.227f,seed.Tone(c.rock,.27f),6,3);
            }
            var nest=P(CastlePlan.Nest);
            for(int i=0;i<75;i++)
            {
                float phi=2.41f*i;
                V twig=nest+Rad(phi)*seed.Range(1.083f,1.658f);
                scatter.Box(twig+Y(seed.Range(.015f,.029f)),seed.Range(.088f,.213f),.012f,.032f,seed.Tone(0xc18740,.38f),i*23);
            }
            // Woven fences with an opening on the main path to each habitat.
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<3;j++)
            {
                V post=P(mid+side*(.82f+1.38f+j*.77f),0,23.41f);
                g.Pole(post,post+Y(.8f),.094f,.081f,Cedar,6);
                g.Pole(post+Y(.8f),post+Y(.94f),.084f,.018f,brass,6);
                if(j==2)continue;
                g.Box(post+P(.385f*side,.456f,0),.761f,.102f,.098f,Planks);
                g.Box(post+P(.385f*side,.215f,0),.761f,.115f,.098f,Oak);
            }
            // Water for the animals between the exercise ring and the perch.
            for(int s=-1;s<=1;s+=2)
            {
                var well=P(mid+2.446f*s,.012f,19.216f);
                g.Pole(well,well+Y(.244f),.349f,.463f,c.dark,10);
                g.Pole(well+Y(.226f),well+Y(.307f),.467f,.493f,c.edge,10);
                g.Disc(well+Y(.319f),.394f,0x3c7c80,10);
                g.Box(well+P(.05f,.329f,.199f),.283f,.009f,.032f,0x8cc0b7,7);
            }
        }
        void Provisions(CourtView v,Heraldry c)
        {
            var g=v.garden.mesh;
            var shelf=P(-28.15f,0,15.04f);
            g.Box(shelf+Y(.627f),3.183f,1.234f,.207f,Dark);
            for(int i=0;i<3;i++)
            {
                var row=shelf+P(0,.212f+.403f*i,-.098f);
                g.Box(row,3.258f,.076f,.508f,Oak);
                for(int j=0;j<7;j++)
                {
                    int colour=i==0?Clay:j%2==0?Plaster:0x527061;
                    var pot=row+P(-1.323f+j*.439f,.041f,-.066f);
                    g.Pole(pot,pot+Y(.174f),.103f,.17f,colour,7);
                    g.Pole(pot+Y(.174f),pot+Y(.274f),.17f,.102f,colour,7);
                    g.Pole(pot+Y(.274f),pot+Y(.315f),.117f,.119f,brass,7);
                    g.Disc(pot+Y(.325f),.089f,Dark,7);
                }
            }
            for(int i=0;i<2;i++)for(int j=0;j<3;j++)
            {
                var bag=P(-30.47f+i*.56f,.016f,10.72f+.579f*j);
                g.Pole(bag,bag+Y(.464f),.311f,.276f,i==0?0xb08a54:0x946643,9);
                g.Pole(bag+Y(.454f),bag+Y(.531f),.29f,.3f,0xd1ab72,9);
                g.Ball(bag+Y(.529f),.261f,.112f,.262f,j==0?Moss:j==1?0xd1a054:0xc74f39);
            }
        }
    }
}
