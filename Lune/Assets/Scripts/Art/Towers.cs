using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void Gallery(Geo g,V p,float radius,int hue)
        {
            g.Pole(p-Y(.075f),p+Y(.06f),radius+.06f,radius+.06f,hue,16);
            for(int i=0;i<16;i++)
            {
                V a=Rad(Tau*i/16)*radius,b=Rad(Tau*(i+1)/16)*radius;
                g.Beam(p+a+Y(.49f),p+b+Y(.49f),.065f,.053f,hue);
                g.Beam(p+a+Y(.24f),p+b+Y(.24f),.041f,.047f,hue);
                g.Pole(p+a,p+a+Y(.54f),.032f,.032f,hue,5);
                if(i%2==0)g.Pole(p+a*.55f-Y(.5f),p+a*.96f,.074f,.071f,hue,5);
            }
        }
        void Cap(Geo g,V p,float width,float height,int color,int n=12)
        {
            for(int j=0;j<7;j++)
            {
                float a=j/7f,b=(j+1)/7f;
                g.Pole(p+Y(a*height),p+Y(b*height),width*(1-a)+.063f,width*(1-b)+.024f,r.Tone(color),n);
            }
            g.Pole(p+Y(height-.08f),p+Y(height+.43f),.044f,.023f,brass,7);
            g.Ball(p+Y(height+.13f),.098f,.116f,.097f,Gold,8,4);
        }
        void Mill(Geo g,V p)
        {
            const int side=12;
            g.Pole(p-Y(.071f),p+Y(4.41f),1.22f,.817f,palette.lime,side);
            g.Pole(p,p+Y(.64f),1.275f,1.192f,Stone,side);
            for(int i=0;i<side;i++)
            {
                var dir=Rad(i*Tau/side);
                g.Pole(p+dir*1.13f+Y(.77f),p+dir*.839f+Y(4.48f),.047f,.033f,Oak,5);
                g.Pole(p+dir*1.018f+Y(2.47f),p+dir*1.38f+Y(2.91f),.087f,.079f,Oak,5);
            }
            Gallery(g,p+Y(2.92f),1.32f,Cedar);
            Door(g,p-Z(1.16f),true);
            for(int j=0;j<4;j++)g.Pole(p+Y(3+j*.35f),p+Y(3.088f+j*.35f),1.024f-j*.048f,.998f-j*.048f,Oak,side);
            for(int j=0;j<7;j++)g.Pole(p+Y(4.4f+j*.141f),p+Y(4.55f+j*.14f),
                1.13f-.019f*j*j,1.022f-.019f*j*j,r.Tone(0x6a4333),side);
            V centre=p+P(0,4.36f,-1.81f);
            g.Pole(centre+Z(-.24f),centre+Z(1.52f),.181f,.213f,Oak,10);
            rotor=Add("Woven sails");rotor.position=centre;
            var g2=rotor.mesh;
            g2.Pole(Z(-.221f),Z(.09f),.262f,.274f,brass,10);
            g2.Pole(Z(-.265f),Z(-.218f),.121f,.11f,Dark,7);
            float tip=Region==10?2.47f:2.68f;
            for(int blade=0;blade<4;blade++)
            {
                int start=g2.Count;
                g2.Box(Y(tip*.5f),.111f,tip+.08f,.103f,Oak);
                g2.Box(P(.564f,(tip+.71f)*.5f,.056f),.062f,tip-.65f,.069f,Cedar);
                for(int k=0;k<8;k++)
                {
                    float bottom=.737f+(tip-.737f)*k/8,top=.737f+(tip-.737f)*(k+1)/8;
                    g2.Beam(Y(bottom),P(.581f,bottom,.054f),.04f,.045f,Oak);
                    int tint=k==0||k==7?palette.awning:r.Tone(Ivory,.056f);
                    for(int t=0;t<5;t++)
                    {
                        V Sail(int j,float h)=>P(.026f+.103f*j,h,.011f*j-.079f*Sin(j*.6283f)-.023f);
                        g2.Face(Sail(t,bottom),Sail(t,top),Sail(t+1,top),Sail(t+1,bottom),tint);
                    }
                }
                g2.Beam(Y(tip),P(.598f,tip,.061f),.063f,.059f,Cedar);
                g2.Spin(start,default,Rotation(0,0,blade*90+29));
            }
            for(int j=0;j<5;j++)
            {
                var bag=p+P(.99f+j%2*.41f,.013f+j/4*.428f,-.88f+j/2%2*.444f);
                g.Lathe(bag,r.Tone(0xc68e49),7,new Band(0,.168f),new Band(.224f,.239f),new Band(.404f,.161f),new Band(.461f,.069f),new Band(.501f,.136f));
            }
        }
        void Lighthouse(Geo g,V p)
        {
            g.Pole(p,p+Y(.55f),1.294f,1.194f,0x727471,12);
            for(int k=0;k<8;k++)
            {
                float lo=.55f+k*.476f;
                int hue=k==3||k==4||k==7?palette.awning:0xe9dfbf;
                g.Pole(p+Y(lo),p+Y(lo+.48f),1.194f-.057f*k,1.14f-.057f*k,hue,12);
                if(k%2==1)g.Pole(p+Y(lo+.437f),p+Y(lo+.518f),1.169f-.057f*k,1.16f-.057f*k,Shade(hue,.719f),12);
            }
            Door(g,p-Z(1.109f),true);
            Window(g,p+P(0,3.39f,-.845f),4,false);
            Gallery(g,p+Y(4.39f),1.207f,0x394c52);
            g.Pole(p+Y(4.46f),p+Y(4.74f),.841f,.794f,palette.roof,10);
            for(int j=0;j<10;j++)
            {
                V v=p+Rad(Tau*j/10)*.773f;
                g.Pole(v+Y(4.65f),v+Y(5.92f),.056f,.052f,0x385558,6);
            }
            beacon=Add("Beacon glass",Surface.Glow);
            beacon.mesh.Pole(p+Y(4.742f),p+Y(5.84f),.647f,.67f,0xffc55d,10);
            for(int k=0;k<5;k++)
                g.Pole(p+Y(4.79f+k*.247f),p+Y(4.82f+k*.247f),.699f,.699f,brass,10);
            Cap(g,p+Y(5.742f),.983f,1.046f,0x377878,10);
        }
    }
}
