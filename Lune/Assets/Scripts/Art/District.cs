using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        readonly List<Piece> smoke=new List<Piece>();
        readonly List<(int site,Piece counter)> booths=new List<(int,Piece)>();
        void District()
        {
            var ground=Add("The western lanes").mesh;
            // Ribbons of compacted earth follow each row of doorsteps. Small stones soften the edge.
            void Way(float left,float right,float from,float to)
            {
                float w=right-left,d=to-from;
                ground.Box(P((left+right)*.5f,-.064f+r.Range(-.005f,.005f),(from+to)*.5f),w,.043f,d,r.Tone(0xb6a079,.029f));
                int count=(int)((w+d)*3);
                for(int i=0;i<count;i++)
                {
                    float x=w>d?r.Range(left,right):i%2==0?left:right;
                    float z=w>d?i%2==0?from:to:r.Range(from,to);
                    var pos=P(x+r.Range(-.18f,.18f),r.Range(-.055f,-.048f),z+r.Range(-.19f,.19f));
                    ground.Box(pos,r.Range(.19f,.47f),.034f,r.Range(.15f,.39f),r.Tone(0xb1a182,.087f),r.Range(-20,20));
                }
            }
            Way(-24.7f,-4,-2.88f,-.97f);Way(-24.8f,-19.3f,-7.2f,9.44f);
            Way(-11.23f,-9.42f,-17.36f,9.9f);Way(-18.4f,3.84f,-9.017f,-7.35f);
            Way(-21.81f,4.41f,-15.35f,-13.45f);Way(-1.22f,.61f,-17f,-7.8f);
            Way(-24.7f,3.2f,8.93f,10.512f);Way(-18.7f,-4,2.57f,4.19f);
            Way(-16.67f,-15.39f,-17.35f,-6.84f);
            Way(11.73f,14.1f,-19.26f,9.39f);
            Way(-24.91f,3.4f,-19.94f,-18.96f);Way(-19.36f,3.56f,-25.47f,-24.15f);
            Way(-21.2f,-20.35f,-24.91f,-7.2f);Way(-5.51f,-4.37f,-24.91f,-15.59f);
            Way(-15.18f,-14.31f,-25.33f,-18.84f);
            for(int building=0;building<Town.OriginalBuildings;building++)
            {
                var home=Town.Houses[building];
                if(home.x>-6&&home.z>-6 &&home.x<8&&home.z<9)continue;
                V pos=P(home.Door);
                for(int j=0;j<5;j++)for(int k=0;k<3;k++)
                    ground.Box(pos+P((k-1)*.464f,r.Range(-.044f,-.037f),.391f-j*.379f),
                        .45f,.058f,.357f,r.Tone(0xbba888),r.Range(-2,2));
            }
            void Booth(int idx,int shade,int food)
            {
                var counter=Add(Town.Houses[idx].name+"・売り台");
                booths.Add((idx,counter));
                var g=counter.mesh;
                var stall=P(Town.Door(idx))+P(.41f,0,-.494f);
                for(int j=-2;j<=2;j++)
                {
                    var pos=stall+X(j*.38f);
                    g.Box(pos+Y(.73f),.374f,.091f,.478f,r.Tone(Planks));
                    g.Box(pos+P(0,.383f,-.21f),.368f,.72f,.057f,r.Tone(Oak));
                    if(food!=0)
                    {
                        g.Ball(pos+Y(.847f),.128f,.088f,.12f,r.Tone(food,.23f),7,3);
                        g.Ball(pos+P(-.115f,.813f,-.11f),.081f,.055f,.075f,r.Tone(food,.32f),7,3);
                    }
                    else
                    {
                        g.Pole(pos+Y(.774f),pos+Y(.936f),.126f,.082f,Metal,8);
                        g.Pole(pos+Y(.818f),pos+Y(.857f),.138f,.132f,brass,8);
                    }
                }
                foreach(int s in new[]{-1,1})g.Box(stall+P(.87f*s,.387f,.18f),.101f,.75f,.092f,Cedar);
                foreach(int s in new[]{-1,1})g.Box(stall+P(.88f*s,1.31f,0),.082f,2.66f,.08f,Cedar);
                for(int k=-3;k<=3;k++)
                {
                    int color=k%2==0?Ivory:shade;
                    g.Box(stall+P(k*.308f,2.713f,.41f),.31f,.058f,1.43f,color,0,-12);
                    g.Box(stall+P(k*.308f,2.481f,-.281f),.31f,.212f,.064f,Shade(color,.88f));
                }
            }
            Booth((int)Place.Bakery,0x457557,0xdd8835);
            Booth((int)Place.Armour,0x3b6075,0);
            Booth((int)Place.Goods,0x8872a2,0x9874bd);
            Workshop(masks[(int)Place.Forge].mesh);
            Chapel(masks[(int)Place.Church].mesh);
            Yard(ground);
            var inns=masks[0].mesh;V inn=P(Town.Inn)+P(-1.35f,1.66f,-.17f);
            inns.Beam(inn+Z(.81f),inn+Z(-.236f),.109f,.084f,Cedar);
            inns.Box(inn-Y(.35f),.6f,.561f,.092f,0x275951);
            inns.Pole(inn-Y(.21f),inn-Y(.49f),.13f,.107f,0xf8d481,8);
            inns.Ball(inn+P(.13f,-.31f,-.063f),.089f,.077f,.041f,Ivory,6,3);
            var guild=masks[(int)Place.Guild].mesh;
            V door=P(Town.At(Place.Guild));
            for(int s=-1;s<=1;s+=2)
            {
                V edge=door+P(1.81f*s,0,.126f);
                guild.Pole(edge,edge+Y(3.71f),.066f,.055f,Oak);
                guild.Ball(edge+Y(3.75f),.105f,.115f,.105f,Gold);
                Banner(guild,edge+Y(3.52f),.87f,0x253e62);
            }
            var bath=masks[(int)Place.Bath].mesh;
            V bathDoor=P(Town.At(Place.Bath));
            for(int j=-2;j<=2;j++)bath.Box(bathDoor+P(j*.242f,1.601f,.241f),.23f,.733f,.066f,
                j%2==0?0x3d706b:0x346262);
            for(int j=-1;j<=1;j++)bath.Ball(bathDoor+P(j*.239f,1.55f,.195f),.065f,.107f,.031f,Ivory);
            for(int i=0;i<9;i++)
            {
                var plume=Add("Furnace sparks",Surface.Glow);
                plume.mesh.Ball(default,.022f,.035f,.024f,0xffb52a,4,2);
                smoke.Add(plume);
            }
        }
        Piece forgeEmbers;
        internal static V HotBar=>P(Town.At(Place.Forge))+P(-.38f,.924f,-.61f);
        void Workshop(Geo g)
        {
            V forge=P(Town.At(Place.Forge));
            forgeEmbers=Add("Forge fire",Surface.Glow);
            var oven=forge+P(1.16f,0,-.223f);
            g.Box(oven+Y(.356f),1.28f,.713f,1.45f,Stone);
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=0;j<5;j++)g.Box(oven+P(.524f*i,.805f+j*.185f,.135f),.274f,.18f,1.10f,r.Tone(Brick));
                g.Beam(oven+P(.56f*i,1.673f,.126f),oven+P(.263f*i,2.15f,.13f),.24f,1.056f,Brick);
            }
            g.Box(oven+Y(2.49f),.616f,.981f,.971f,Brick);
            g.Box(oven+P(0,1.584f,.119f),1.269f,.173f,1.19f,Oak);
            g.Box(oven+P(0,1.13f,.15f),.88f,.815f,.195f,0x362724);
            g.Box(oven+P(0,.751f,-.29f),.751f,.105f,.594f,0xeb5222);
            for(int j=0;j<14;j++)
            {
                var a=oven+P(r.Range(-.31f,.31f),.783f,r.Range(-.482f,-.168f));
                forgeEmbers.mesh.Pole(a,a+P(.065f,r.Range(.08f,.51f),0),.115f,.002f,j%3==0?0xfe7322:0xffc234,6);
            }
            var workbench=Add("Blacksmith workbench");
            booths.Add(((int)Place.Forge,workbench));
            g=workbench.mesh;
            V anvil=forge+P(-.19f,0,-.61f);
            g.Pole(anvil,anvil+Y(.562f),.309f,.29f,Cedar);
            g.Pole(anvil+Y(.402f),anvil+Y(.476f),.321f,.31f,Dark);
            g.Box(anvil+Y(.557f),.55f,.132f,.381f,Metal);
            g.Box(anvil+Y(.701f),.334f,.246f,.23f,0x383c46);
            g.Box(anvil+Y(.827f),.679f,.147f,.319f,Metal);
            g.Pole(anvil+P(.32f,.818f,0),anvil+P(.65f,.842f,0),.116f,.023f,Metal);
            g.Box(HotBar,.521f,.044f,.089f,0xeb6730,-21);
            Barrel(g,forge+P(-1.37f,0,-.096f),.82f);
        }
        void Yard(Geo g)
        {
            var o=P(Town.Training);
            g.Box(o+P(.19f,-.046f,-1.08f),8.7f,.033f,5.5f,0xbd965e);
            AddPracticePosts(g);
        }
        const int LeatherBand=0x694128;
        void Banner(Geo g,V p,float k,int shade)
        {
            g.Box(p,.87f*k,.067f*k,.075f*k,Oak);
            g.Box(p-Y(.64f*k),.695f*k,1.22f*k,.046f,shade);
            g.Tri(p+P(-.348f,-1.235f,-.021f)*k,p+P(.348f,-1.235f,-.021f)*k,p+P(0,-1.65f,-.021f)*k,shade);
            g.Box(p+P(0,-.64f,-.031f)*k,.37f*k,.37f*k,.025f,Gold,0,0,45);
            g.Box(p+P(0,-.64f,-.054f)*k,.215f*k,.215f*k,.034f,shade,0,0,45);
        }
        void Chapel(Geo g)
        {
            var h=Town.Houses[(int)Place.Church];
            V peak=P(h.x,h.wall+2.53f,h.z-h.depth*.5f);
            g.Box(peak,.131f,1.289f,.143f,brass);
            g.Box(peak+Y(.16f),.741f,.116f,.174f,Gold);
            V o=P(h.Door)+P(0,3.346f,.216f);
            for(int j=0;j<3;j++)g.Pole(o-Z(j*.047f),o-Z(.058f+j*.047f),.923f-j*.117f,.925f-j*.117f,j==0?Stone:j==1?Oak:0x466582,16);
            for(int j=0;j<8;j++)
                g.Beam(o-Z(.157f),o+P(.672f*Sin(j*Tau/8),.672f*Cos(j*Tau/8),-.157f),.052f,.072f,brass);
            g.Ball(o-Z(.195f),.223f,.223f,.062f,Gold,8,3);
        }
        void AnimateDistrict(float seconds)
        {
            V origin=P(Town.At(Place.Forge))+P(1.16f,.797f,-.53f);
            for(int i=0;i<smoke.Count;i++)
            {
                float t=(seconds*.77f+i*.164f)%1;
                smoke[i].position=origin+P(.265f*Sin(seconds*3.8f+i*6.57f),t*.83f,.166f*Cos(i*9));
                smoke[i].scale=1-t;
            }
        }
    }
}
