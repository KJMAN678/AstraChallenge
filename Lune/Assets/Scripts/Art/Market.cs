using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        Piece swordSign;
        V signCentre;
        void Market()
        {
            awning=Add("Striped awning");var g=awning.mesh;
            var p=P(Town.Counter);
            for(int i=0;i<9;i++)
            {
                g.Box(p+P((i-4)*.287f,.435f,0),.28f,.883f,.641f,r.Tone(0x945032,.17f));
                g.Box(p+P((i-4)*.293f,.886f,0),.288f,.085f,.819f,r.Tone(0xb47746,.11f));
            }
            foreach(int s in new[]{-1,1})
            {
                g.Box(p+P(0,.414f+s*.291f,-.339f),2.675f,.097f,.077f,Cedar);
                g.Box(p+P(s*1.277f,.427f,-.342f),.094f,.88f,.079f,Oak);
                g.Box(p+P(s*1.31f,1.38f,.18f),.109f,2.74f,.108f,Oak);
                g.Box(p+P(s*1.31f,1.484f,1.372f),.12f,2.995f,.12f,Cedar);
                g.Beam(p+P(s*1.31f,2.64f,.053f),p+P(s*1.31f,2.93f,1.31f),.102f,.111f,Planks);
                g.Beam(p+P(s*1.31f,1.722f,.18f),p+P(s*1.31f,2.66f,.071f),.084f,.091f,Oak);
                for(int i=0;i<4;i++)g.Box(p+P(s*1.31f,1.85f+i*.033f,.179f),.124f,.025f,.127f,0xc48c51);
                g.Box(p+P(s*1.377f,.928f,1.27f),.461f,1.81f,.086f,Planks);
                g.Ball(p+P(s*1.314f,3.045f,1.382f),.091f,.143f,.094f,brass);
            }
            g.Box(p+P(0,2.695f,.081f),3.04f,.088f,.085f,Oak);
            g.Box(p+P(0,2.95f,1.377f),2.92f,.132f,.118f,Oak);
            // Curved cloth slats and scalloped ends.
            for(int i=0;i<9;i++)
            {
                int tint=i%2==1?0xffeac2:palette.awning;
                float x=(i-4)*.35f;
                for(int j=0;j<5;j++)
                {
                    float l=x+((j/5f)-.5f)*.35f, h=l+.07f;
                    V A(float u,float f)=>p+P(u,2.777f+.262f*f-.064f*Sin(f*3.14159f)+.018f*Cos((u-x)*17.95f),f*1.307f+.048f);
                    for(int k=0;k<6;k++)
                    {
                        float f=k/6f,t=(k+1)/6f;
                        g.Face(A(l,f),A(l,t),A(h,t),A(h,f),r.Tone(tint,.018f));
                    }
                    V Down(float u)=>A(u,0)-Y(.162f+.102f*Cos((u-x)*8.976f));
                    g.Face(Down(h),Down(l),A(l,0),A(h,0),Shade(tint,.91f),tint);
                    g.Beam(Down(l),Down(h),.012f,.016f,0xe1b05d);
                }
            }
            g.Beam(p+P(-1.31f,2.335f,.18f),p+P(-1.31f,2.335f,-.533f),.06f,.068f,Oak);
            // Weapon stand, a saddle blanket, a scabbard and accessories.
            g.Box(p+P(.44f,.934f,0),1.316f,.012f,.764f,0x25545a);
            g.Box(p+P(.44f,.663f,-.418f),1.316f,.549f,.021f,0x2e6061);
            foreach(int s in new[]{-1,1})
                g.Box(p+P(.44f+s*.59f,.663f,-.431f),.043f,.531f,.012f,brass);
            for(int i=-2;i<=2;i++)
            {
                V a=p+P(.44f+.153f*i,.545f,-.433f);
                g.Box(a,.088f,.088f,.012f,Gold,0,0,45);
            }
            for(int i=0;i<2;i++)g.Box(p+P(.27f+.67f*i,.979f,.02f),.074f,.09f,.295f,Dark);
            rack=Add("Forged iron sword");
            Forge.Sword(rack.mesh);
            rack.position=p+P(.966f,1.057f,.018f);
            rack.rotation=Rotation(0,0,-90);
            for(int j=0;j<4;j++)Vial(g,p+P(-1.14f+j*.15f,.932f,.17f-r.Range(0,.371f)),.87f+r.Range(0,.29f),
                                      j==0?0x237b81:j==1?0x8f2f47:0x514485);
            for(int j=0;j<9;j++)
            {
                V coin=p+P(r.Range(-.51f,-.245f),.936f,r.Range(-.267f,.12f));
                g.Pole(coin,coin+Y(.024f),.045f,.045f,r.Tone(Gold),9);
            }
            Lantern(g,p+P(-1.315f,1.697f,-.505f),1.06f);
            g.Box(p+P(-1.315f,1.783f,-.505f),.204f,.208f,.2f,0xffd785);
            // Hanging sword sign visible from either side of the road.
            swordSign=Add("Weapon shop sign");
            g=swordSign.mesh;
            V a0=signCentre=p+P(1.77f,1.664f,-.018f);
            g.Box(a0+P(-.203f,.55f,0),1.05f,.077f,.077f,Oak);
            foreach(int s in new[]{-1,1})g.Box(a0+P(s*.153f,.36f,0),.015f,.336f,.018f,Metal);
            g.Pole(a0-Z(.061f),a0+Z(.051f),.368f,.368f,Gold,10);
            g.Pole(a0-Z(.082f),a0+Z(.075f),.318f,.318f,0x213e46,10);
            g.Box(a0-Z(.083f),.041f,.455f,.044f,Ivory,0,0,36);
            g.Box(a0+P(.08f,-.11f,-.11f),.25f,.029f,.039f,Gold,0,0,36);
            g=awning.mesh;
            Barrel(g,p+P(-1.7f,.023f,-.28f),.86f);
            Barrel(g,p+P(-1.84f,.023f,.586f),1.05f);
            Crate(g,p+P(1.36f,.022f,1.245f),.69f);
            Crate(g,p+P(1.38f,.711f,1.245f),.54f);
            Barrel(g,P(-5.33f,.022f,3.77f),.825f);
            Crate(g,P(-2.777f,.022f,3.953f),.545f);
            Crate(g,P(-2.228f,.022f,3.853f),.432f);
            Barrel(g,P(3.99f,.02f,3.48f),1.06f);
            Barrel(g,P(3.45f,.02f,3.74f),.783f);
            ShadowRing(p+Y(.029f),2.36f,.87f);
        }
        void Vial(Geo g,V p,float k,int color)
        {
            g.Lathe(p,color,8,new Band(0,.055f*k),new Band(.078f*k,.085f*k),new Band(.152f*k,.062f*k),
                new Band(.18f*k,.031f*k),new Band(.237f*k,.031f*k));
            g.Pole(p+Y(.205f*k),p+Y(.226f*k),.044f*k,.042f*k,Gold);
            g.Pole(p+Y(.227f*k),p+Y(.265f*k),.027f*k,.032f*k,Oak);
            g.Ball(p+P(-.043f,.113f,-.058f)*k,.011f,.022f,.012f,Ivory,5,3);
        }
        void Barrel(Geo g,V p,float k)
        {
            int s=g.Count;
            g.Lathe(p,Oak,12,new Band(0,.292f),new Band(.433f,.328f),new Band(.804f,.292f));
            for(int i=0;i<12;i++)
            {
                float a=i*Tau/12;
                int c=r.Tone(Planks,.18f);
                g.Box(p+Rad(a)*.292f+Y(.592f),.153f,.415f,.038f,c,a/Deg,-5);
                g.Box(p+Rad(a)*.292f+Y(.203f),.153f,.415f,.038f,c,a/Deg,5);
            }
            foreach(float h in new[]{.091f,.381f,.711f})
            {
                float rad=h==.381f?.347f:.326f;
                g.Pole(p+Y(h),p+Y(h+.041f),rad,rad,Metal,12);
            }
            g.Pole(p+Y(.803f),p+Y(.816f),.28f,.28f,Planks,12);
            for(int i=s;i<g.Count;i++)g.points[i]=p+(g.points[i]-p)*k;
            ShadowRing(p+Y(.013f),.69f*k,.54f*k);
        }
        void Crate(Geo g,V p,float k)
        {
            V a=p+Y(k*.5f);
            g.Box(a,k*.95f,k*.94f,k*.95f,Planks);
            for(int j=0;j<4;j++)
            {
                int s=g.Count;
                foreach(int dir in new[]{-1,1})
                {
                    g.Box(a+P(.441f*dir,0,.472f)*k,.116f*k,k,.08f*k,Oak);
                    g.Box(a+P(0,.441f*dir,.471f)*k,k,.116f*k,.078f*k,Oak);
                }
                g.Box(a+Z(.474f*k),1.22f*k,.109f*k,.065f*k,0xb37540,0,0,45);
                g.Spin(s,a,Rotation(j*90));
            }
        }
        void Spring()
        {
            var g=Add("The spring").mesh;V p=P(Town.Fountain);
            ShadowRing(p+Y(.075f),1.39f,1.29f);
            g.Pole(p,p+Y(.185f),1.04f,.966f,0x857468,16);
            for(int i=0;i<16;i++)
            {
                float a=i*Tau/16;
                V foot=p+Rad(a)*.912f;
                g.Box(foot+Y(.272f),.361f,.334f,.167f,r.Tone(0xaf9d84,.11f),a/Deg);
                g.Box(foot+Y(.473f),.371f,.105f,.221f,r.Tone(0xd0b698,.085f),a/Deg);
                g.Box(foot+Y(.422f),.36f,.049f,.192f,0x9d8468,a/Deg);
            }
            water.Disc(p+Y(.402f),.874f,0x469a9a,26);
            g.Lathe(p,Stone,12,new Band(.364f,.31f),new Band(.58f,.252f),new Band(.63f,.18f),
                new Band(.91f,.154f),new Band(1.014f,.29f),new Band(1.19f,.54f),new Band(1.254f,.547f));
            water.Disc(p+Y(1.275f),.499f,0x54aeae,18);
            g.Pole(p+Y(1.221f),p+Y(1.35f),.125f,.134f,Stone);
            g.Ball(p+Y(1.414f),.122f,.177f,.122f,0xd2b797,9,6);
            streams.Pole(p+Y(1.46f),p+Y(1.83f),.042f,.017f,0xb0e5e6);
            for(int i=0;i<7;i++)
            {
                V dir=Rad(Tau*i/7);
                for(int k=0;k<2;k++)
                for(int j=0;j<9;j++)
                {
                    V At(float f)=>k==0 ?
                        p+dir*(.329f*f)+Y(1.8f+.29f*f-.824f*f*f):
                        p+dir*(.476f+.288f*f)+Y(1.264f+.128f*f-1.026f*f*f);
                    streams.Pole(At(j/9f),At((j+1)/9f),k==0?.011f:.023f,k==0?.011f:.023f,0x83c6cd,5);
                }
                streams.Disc(p+dir*.73f+Y(.407f),.062f,0xb6dfde,9);
            }
            for(int i=0;i<27;i++)
            {
                var spark=Add("Foam",Surface.Stream);
                spark.mesh.Ball(default,.022f,.029f,.022f,0xd9ffff,4,2);
                glints.Add(spark);
            }
            V seat=P(Town.Seat)+Z(.41f);
            foreach(int s in new[]{-1,1})
            {
                g.Box(seat+X(s*.403f)+Y(.252f),.112f,.491f,.365f,Oak);
                g.Box(seat+X(s*.403f)+Y(.581f)+Z(.227f),.084f,.707f,.082f,Cedar);
                g.Box(seat+Z(s*.104f)+Y(.465f),1.21f,.077f,.192f,Planks);
            }
            g.Box(seat+Y(.814f)+Z(.254f),1.21f,.144f,.076f,Planks);
        }
    }
    public static class Forge
    {
        internal static void SwordGrip(Geo g)
        {
            const int gold=0xeab44f;
            g.Pole(Y(-.156f),Y(.168f),.022f,.029f,0x473026,9);
            for(int i=0;i<7;i++)g.Pole(Y(.021f*i-.053f),Y(.021f*i-.045f),.029f,.029f,0x916244,7);
            g.Ball(Y(.153f),.041f,.057f,.042f,gold,7,4);
            g.Box(Y(-.093f),.285f,.039f,.056f,gold);
            g.Box(Y(-.087f),.081f,.081f,.069f,0xd28b33,0,0,45);
            g.Box(Y(-.087f),.044f,.044f,.075f,0x24798c,0,0,45);
        }
        // The stowed grip has the same shape and pivot as the sword in the hand.
        public static void Sword(Geo g,int tier=0)
        {
            const int gold=0xeab44f;
            SwordGrip(g);
            g.Lathe(default,tier==2?0x9fdcf7:tier==1?0xe7eef4:0xd3dfe6,6,new Band(-.973f,0),new Band(-.833f,.039f,.018f),
                new Band(-.213f,.055f,.018f),new Band(-.103f,.05f,.021f));
            g.Box(Y(-.47f),.015f,.703f,.036f,tier==2?0x3979a5:0x7e979e);
            if(tier>0)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    g.Beam(P(.071f*side,-.09f,0),P(.172f*side,-.161f,0),.026f,.036f,gold);
                    g.Box(P(0,-.128f,.041f*side),.08f,.08f,.025f,tier==2?0x61eeff:0xc65436,0,0,45);
                }
                if(tier==2)for(int n=0;n<4;n++)g.Box(Y(-.24f-n*.085f),.036f,.036f,.044f,0xfef5c7,0,0,45);
            }
        }
    }
}
