using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void GreatTree(Geo g,V p)
        {
            var tops=Add("Crown of the village tree",Surface.Canopy);
            var limbs=Add("Old branches");
            V basepoint=p+Y(4.16f);
            canopies.Add((limbs,tops,basepoint,2.13f));
            g.Lathe(p,0x746044,10,new Band(-.08f,1.04f),new Band(.55f,.636f),new Band(1.66f,.422f,.45f,.031f,-.136f),
                new Band(2.44f,.51f,.45f,.065f,.14f),new Band(3.57f,.29f));
            for(int k=0;k<10;k++)
            {
                var a=p+Rad(k*Tau/10)*.38f;
                g.Pole(a+Y(.76f),p+Rad(k*Tau/10)*1.39f,.22f,.069f,0x73604a,6);
            }
            for(int k=0;k<14;k++)
            {
                var offset=Rad(k*2.39f);
                V tip=basepoint+offset*r.Range(.56f,2.21f)+Y(r.Range(-.62f,1.62f)),knuckle=p+Y(2.56f)+.71f*offset;
                limbs.mesh.Pole(p+Y(1.97f),knuckle,.192f,.131f,r.Tone(0x6b5442),7);
                limbs.mesh.Pole(knuckle,tip,.138f,.077f,0x684d36,6);
                int hue=Region==14?(k%2==0?0x9e4219:0xc37326):Region==9?0x557046:k%2==0?0x6b8c46:0x4c7d5c;
                for(int j=0;j<8;j++)
                {
                    var leaf=tip+Rad(j*2.24f)*r.Range(.2f,.67f)+Y(r.Range(-.15f,.5f));
                    float radius=r.Range(.399f,.837f);
                    tops.mesh.Ball(leaf,radius,radius*.83f,radius,r.Tone(hue,.217f),7,4);
                    if(j%3==0)
                        tops.mesh.Ball(leaf+Y(.427f),radius*.65f,radius*.46f,radius*.66f,
                            r.Tone(Region==14?0xfaab33:Region==9?0x92a347:0xb6be63),6,3);
                }
                if(k%2==0)
                {
                    var tassel=tip+Y(-1.48f);
                    limbs.mesh.Beam(tip,tassel,.014f,.014f,0x825530);
                    Lantern(limbs.mesh,tassel,.81f);
                }
            }
            for(int j=0;j<22;j++)
            {
                var a=Tau*j/22;
                g.Box(p+Rad(a)*1.16f+Y(.22f),.323f,.451f,.204f,r.Tone(Stone),a/Deg);
                g.Box(p+Rad(a)*1.155f+Y(.473f),.337f,.117f,.233f,r.Tone(0xc8af8c),a/Deg);
                if(j%2==0)g.Ball(p+Rad(a)*.917f+Y(.51f),.16f,.185f,.144f,r.Tone(0xa8b054),6,3);
            }
        }

        void Sanctuary(Geo g,V p)
        {
            g.Pole(p,p+Y(.3f),1.414f,1.344f,Stone,12);
            for(int i=0;i<8;i++)
            {
                float a=(i+.5f)*Tau/8;
                var s=p+Rad(a)*1.08f;
                g.Lathe(s,0xeed3a4,8,new Band(.266f,.192f),new Band(.446f,.169f),new Band(.494f,.105f),
                    new Band(2.873f,.09f),new Band(2.935f,.161f),new Band(3.122f,.221f));
                g.Box(s+Y(3.173f),.449f,.143f,.415f,0xe8bd83,a/Deg);
            }
            g.Pole(p+Y(3.221f),p+Y(3.467f),1.417f,1.511f,palette.lime,12);
            g.Pole(p+Y(3.47f),p+Y(3.51f),1.559f,1.414f,Gold,12);
            g.Lathe(p,palette.roof,12,new Band(3.501f,1.442f),new Band(3.993f,1.37f),
                new Band(4.436f,1.169f),new Band(4.949f,.654f),new Band(5.12f,.285f));
            for(int k=0;k<12;k++)
            {
                var dir=Rad(k*Tau/12);
                var joint=p+dir*1.177f+Y(4.45f);
                g.Pole(p+dir*1.452f+Y(3.52f),p+dir*1.372f+Y(4),.031f,.03f,brass,6);
                g.Pole(p+dir*1.372f+Y(4),joint,.03f,.03f,brass,6);
                g.Pole(joint,p+dir*.66f+Y(4.95f),.031f,.031f,brass,6);
                g.Pole(p+dir*.66f+Y(4.95f),p+Y(5.27f),.035f,.033f,brass,6);
            }
            Cap(g,p+Y(5.13f),.296f,.852f,palette.awning);
            g.Pole(p+Y(.31f),p+Y(1.39f),.442f,.327f,Stone,8);
            beacon=Add("Votive light",Surface.Glow);
            beacon.mesh.Lathe(p,0xffbd59,6,new Band(1.27f,.064f),new Band(1.9f,.316f),new Band(2.589f,.017f));
        }

        void Clocktower(Geo g,V p)
        {
            StoneCourses(g,p,1.149f,1.157f,4.84f);
            Door(g,p-Z(1.2f),true);
            for(int k=0;k<4;k++)g.Box(p+Y(2.254f+k*.875f),2.557f,.149f,2.583f,0x674337);
            var pivot=p+P(0,3.39f,-1.464f);
            g.Pole(pivot+Z(.177f),pivot,.948f,.944f,0x513729,24);
            g.Pole(pivot,pivot-Z(.108f),.85f,.861f,Gold,28);
            g.Pole(pivot-Z(.108f),pivot-Z(.134f),.782f,.765f,0xffe9ae,28);
            for(int i=0;i<12;i++)
            {
                float a=i*Tau/12;
                g.Box(pivot+P(.647f*Sin(a),.647f*Cos(a),-.147f),.049f,i%3==0?.212f:.125f,.047f,Dark,0,0,-30*i);
            }
            hour=Add("Hour hand");minute=Add("Minute hand");hour.position=minute.position=pivot;
            minute.mesh.Box(P(0,.268f,-.221f),.055f,.741f,.056f,Dark);
            hour.mesh.Box(P(0,.18f,-.207f),.094f,.498f,.041f,Dark);
            g.Ball(pivot-Z(.273f),.105f,.107f,.061f,brass);
            g.Box(p+Y(4.91f),2.76f,.256f,2.71f,palette.trim);
            for(int k=0;k<8;k++)g.Box(p+Y(5.03f+.226f*k),2.98f-k*.357f,.274f,2.98f-k*.357f,r.Tone(palette.roof));
            Cap(g,p+Y(6.81f),.205f,.647f,brass);
        }
    }
}
