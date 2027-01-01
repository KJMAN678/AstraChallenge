using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        partial void Outpost()
        {
            upperGate=Add("Dragon keepers' lodge");
            var g=Add("Court of basalt").mesh;
            if(Region>0){Waystation(g);return;}
            var c=new Heraldry(true);
            var gate=HasCourts?(obsidianGate=Add("Black gatehouse",Surface.House)).mesh:g;
            Keep(gate,P(49.36f,0,10.42f),10.27f,2.66f,5.5f,true);
            foreach(var sign in new[]{-1,1})
            {
                float xx=49.3f+sign*5.7f;
                Turret(gate,P(xx,0,7.22f),1.056f,6.75f,c,true,true);
                for(int i=0;i<13;i++)
                {
                    V curb=P(xx,-.05f,5.58f-i*.563f);
                    g.Box(curb,.553f,.461f,.539f,r.Tone(c.edge,.163f));
                    if(i%6==0)
                    {
                        g.Box(curb+Y(.512f),.473f,.756f,.482f,c.rock);
                        g.Box(curb+Y(.949f),.617f,.16f,.631f,c.edge);
                        Lantern(g,curb+Y(1.559f),1.343f);
                    }
                }
            }
            for(int i=-8;i<=8;i++)
            for(int j=0;j<16;j++)
            {
                V pos=P(49.33f+i*.697f,-.062f,j*.73f-1.488f);
                int color=i==0 || j%7==0?0x736474:0x655f70;
                g.Box(pos,.683f,.101f,.718f,r.Tone(color,.129f));
            }
            var courtyard=Add("Twin moons").mesh;
            V centre=P(Town.Arena,-.004f);
            for(int i=0;i<36;i++)
            {
                V a=Rad(Tau*i/36),b=Rad(Tau*(i+1)/36);
                courtyard.Tri(centre,centre+a*2.82f,centre+b*2.82f,r.Tone(i%2==0?0x473d51:0x3f394d,.04f));
                foreach(float rad in new[]{2.936f,2.646f,1.299f})
                {
                    V o=centre+Y(.003f);
                    courtyard.Face(o+a*rad,o+b*rad,o+b*(rad-.055f),o+a*(rad-.055f),0xb88752);
                }
                V v=centre+Y(.005f)+a*2.787f;
                if(i%3==0)courtyard.Box(v,.139f,.009f,.139f,brass,45+10*i);
                else courtyard.Box(v,.057f,.009f,.057f,Stone,45+10*i);
                if(i%6==0)
                {
                    V n=Rad(i*Tau/36+Tau/4),o=centre+Y(.005f);
                    courtyard.Tri(o+a*1.13f+n*.383f,o+a*2.35f,o+a*1.13f-n*.383f,0x845650);
                    courtyard.Tri(o+a*1.12f+n*.27f,o+a*2.212f,o+a*1.12f-n*.27f,0xb68a55);
                }
            }
            // A long narrow runner leads from the court into the hall.
            g.Box(P(49.35f,.011f,6.11f),2.83f,.028f,5.75f,0x8a2639);
            for(int sign=-1;sign<=1;sign+=2)
            {
                g.Box(P(49.35f+1.307f*sign,.029f,6.11f),.041f,.012f,5.71f,Gold);
                g.Box(P(49.35f+1.219f*sign,.029f,6.11f),.022f,.012f,5.71f,Gold);
                for(int i=0;i<3;i++)
                {
                    V p=P(49.36f+2.086f*sign,-.02f,4.08f+i*1.89f);
                    g.Pole(p,p+Y(.27f),.346f,.275f,c.edge,8);
                    g.Pole(p+Y(.251f),p+Y(1.107f),.17f,.103f,c.dark,8);
                    g.Pole(p+Y(1.042f),p+Y(1.387f),.152f,.377f,brass,10);
                    g.Pole(p+Y(1.3f),p+Y(1.432f),.391f,.391f,c.dark,10);
                    for(int j=0;j<6;j++)
                    {
                        V flame=p+Rad(j*2.61f)*.126f;
                        glow.Pole(flame+Y(1.43f),flame+P(.111f,r.Range(1.716f,2.14f),0),.152f,.01f,
                            j%2==0?0xff782d:0xffbf40,6);
                    }
                }
            }
            var lodge=upperGate.mesh;
            V den=P(51.5f,0,-6.68f);
            lodge.Box(den+Y(1.475f),4.293f,2.969f,3.105f,0x7b5553);
            for(int j=0;j<7;j++)
            {
                float t=1-j/7f;
                lodge.Box(den+Y(3.03f+j*.205f),4.833f-.38f*(1-t),.259f,3.884f*t,r.Tone(0x463448,.135f));
            }
            for(int s=-1;s<=1;s+=2)
            {
                lodge.Box(den+P(s*1.988f,1.50f,-1.534f),.148f,2.95f,.195f,Dark);
                Window(lodge,den+P(s*1.35f,1.47f,-1.55f),0,false);
                lodge.Box(den+P(0,s*1.175f+1.580f,-1.56f),4.398f,.17f,.22f,Dark);
            }
            Door(lodge,den-Z(1.57f),true);
            Barrel(lodge,den+P(1.85f,0,-1.84f),.878f);
            for(int j=0;j<18;j++)
            {
                V post=P(44.67f+(j%9-4)*.57f,0,j>8?-5.91f:-3.06f);
                g.Pole(post,post+Y(1.02f),.075f,.063f,Oak);
                if(j%9!=8)for(int i=0;i<2;i++)g.Box(post+P(.285f,.38f+i*.396f,0),.598f,.087f,.086f,Oak);
            }
            for(int i=0;i<51;i++)
            {
                V v=P(r.Range(HasCourts?60.8f:58.78f,73),-.35f,r.Range(-8.37f,25.47f));
                float top=r.Range(3.5f,9);
                g.Pole(v,v+P(1.54f,top,0),r.Range(1.61f,3.9f),.14f,r.Tone(0x595364,.29f),6);
                if(i%5==0)g.Pole(v+P(1.28f,top*.71f,0),v+P(1.65f,top+.25f,0),.98f,.038f,0xcad1d9,6);
            }
            for(int i=0;i<68;i++)
            {
                float x=r.Range(39.9f,60.52f),z=i%2==0?(HasCourts?r.Range(33.4f,38.71f):r.Range(12.09f,17.31f)):r.Range(-13.27f,-8.76f);
                if(z<0 && x<43.32f)x+=4.2f;
                if(i%4<2)PineTree(P(x,-.056f,z),r.Range(.77f,1.65f));
                else g.Ball(P(x,-.08f,z),r.Range(.59f,1.52f),r.Range(.74f,3.43f),1.27f,r.Tone(c.edge,.184f),7,3);
            }
            for(int j=0;j<26;j++)
            {
                float x=r.Range(HasCourts?58.67f:55.74f,HasCourts?60f:58.9f),z=r.Range(-9.3f,11.75f);
                if(j%3==0)PineTree(P(x,-.045f,z),r.Range(.74f,1.21f));
                else Bush(P(x,-.069f,z),r.Range(.39f,.82f));
            }
        }
    }
}
