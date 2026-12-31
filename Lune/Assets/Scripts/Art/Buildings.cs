using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void HouseRow(House h)
        {
            Piece part=Add(h.name,Surface.House);
            masks.Add(part);
            Geo g=part.mesh;
            V p=P(h.x,0,h.z);
            float w=h.width, d=h.depth, H=h.wall;
            if(h.name==Town.Houses[(int)Place.Castle].name)
            {
                if(Region>0)Manor(g,p,w,d);
                else Keep(g,p,w,d,H,false);
                return;
            }
            bool tower=h.style==2;
            int roof=tower||h.style==4?0x4b6476:(h.style==1?0xb54f2f:0xb6653e);
            int paint=h.style==3?0xecd5ac:tower?0xe6cfa4:0xe6bf88;
            if(Region>0)
            {
                if(tower){TownCentre(g,p);return;}
                int stage=(int)(Math.Abs(h.x*19+h.z*137)+Region)%7;
                if(h.style!=4 || stage<2)roof=stage<3?palette.tiled:palette.roof;
                paint=Mix(paint,palette.lime,stage%2==0?.83f:.55f);
            }
            float front=-d/2;
            g.Box(p+Y(H/2),w,H,d,paint);
            g.Box(p+Y(.183f),w+.13f,.43f,d+.13f,0x7a6957);
            for(int level=0;level<3;level++)
            {
                int n=(int)Math.Ceiling(w/.42f);
                for(int i=0;i<n;i++)
                {
                    var v=p+P((i-(n-1)*.5f)*w/n,.035f+level*.15f,front-.041f);
                    g.Box(v,w/n-.014f,.146f,.106f,r.Tone(0x97826c,.15f));
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(p+P(side*(w/2-.02f),H/2,front),.175f,H,.226f,tower?Stone:Oak);
                g.Box(p+P(side*(w/2-.02f),H/2,-front),.175f,H,.226f,tower?Stone:Oak);
            }
            if(tower)
            {
                g.Box(p+Y(H-.06f),w+.28f,.22f,d+.28f,Stone);
                g.Box(p+Y(H-.24f),w+.1f,.105f,d+.1f,0xb69c73);
                for(int i=0;i<4;i++)
                {
                    int start=g.Count;
                    g.Box(p+P(0,H-1.56f,front-.01f),.826f,1.32f,.095f,0x3c3027);
                    g.Pole(p+P(0,H-.91f,front+.05f),p+P(0,H-.91f,front-.065f),.415f,.415f,0x453328,16);
                    for(int j=0;j<9;j++)
                    {
                        float a=(j-4)*.35f;
                        g.Box(p+P(.49f*Sin(a),H-.91f+.49f*Cos(a),front-.08f),.16f,.165f,.208f,r.Tone(Stone),0,0,-a/Deg);
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        g.Box(p+P(side*.49f,H-1.62f,front-.053f),.153f,1.41f,.21f,r.Tone(Stone));
                        g.Box(p+P(side*.49f,H-.91f,front-.062f),.26f,.1f,.255f,Stone);
                        g.Box(p+P(side*.49f,H-2.31f,front-.062f),.26f,.13f,.255f,Stone);
                    }
                    g.Box(p+P(0,H-2.39f,front-.065f),1.49f,.16f,.31f,Stone);
                    g.Box(p+P(0,H-.98f,front-.1f),1.04f,.129f,.152f,Oak);
                    if(i==0)
                    {
                        bell=Add("Chapel bell");bell.position=p+P(0,H-1,front-.14f);
                        bell.mesh.Pole(Y(-.82f),Y(0),.039f,.037f,Dark);
                        bell.mesh.Lathe(default,brass,12,new Band(-.81f,.326f),new Band(-.68f,.319f),
                            new Band(-.56f,.24f), new Band(-.285f,.177f),new Band(-.206f,.10f));
                        bell.mesh.Pole(Y(-.761f),Y(-.715f),.34f,.328f,Gold,12);
                        bell.mesh.Ball(Y(-.874f),.07f,.095f,.07f,Dark);
                    }
                    else g.Pole(p+P(0,H-1.82f,front-.1f),p+P(0,H-1.23f,front-.1f),.31f,.14f,brass);
                    g.Spin(start,p,Rotation(90*i));
                }
                float rt=w*.765f;
                for(int i=0;i<8;i++)
                {
                    float r0=rt*(1-i/8f),r1=rt*(1-(i+1)/8f);
                    int k=g.Count;
                    g.Pole(p+Y(H+i*.265f),p+Y(H+(i+1)*.265f+.04f),r0+.168f,r1+.057f,r.Tone(roof,.14f),4);
                    g.Spin(k,p,Rotation(45));
                }
                g.Pole(p+Y(H+2.12f),p+Y(H+2.96f),.038f,.024f,brass);
                g.Ball(p+Y(H+2.25f),.12f,.13f,.12f,Gold);
                g.Beam(p+P(-.29f,H+2.66f,0),p+P(.29f,H+2.66f,0),.064f,.066f,Gold);
                Door(g,p+Z(front),true);
                return;
            }
            bool upper=H>3.51f;
            foreach(float lev in upper?new[]{.47f,2.12f,H-.06f}:new[]{.48f,H-.07f})
                g.Box(p+Y(lev),w+.205f,.128f,d+.2f,Oak);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<2;i++)
                {
                    int start=g.Count;
                    V v=p+P(side*w*.15f,i==0?1.22f:2.85f,-w*.5f);
                    if(i==0||upper)Window(g,v,h.style,i==0);
                    g.Spin(start,p,Rotation(90*side));
                }
                if(upper)
                {
                    g.Box(p+P(side*w*.279f,H/2,front-.023f),.102f,H,.14f,Oak);
                    g.Beam(p+P(side*w*.48f,2.2f,front-.048f),p+P(side*w*.28f,H-.08f,front-.048f),.11f,.121f,Oak);
                    Window(g,p+P(side*w*.143f,3.025f,front-.062f),h.style,true);
                }
            }
            Door(g,p+Z(front),false);
            if(w>3.05f)
            {
                Window(g,p+P(w*.312f,1.31f,front-.06f),h.style,true);
                if(w>3.4f)Window(g,p+P(-w*.312f,1.31f,front-.06f),h.style,false);
            }
            Lantern(g,p+P(-.632f,1.71f,front-.33f),.7f);
            g.Beam(p+P(-.632f,2.13f,front-.012f),p+P(-.632f,2.13f,front-.45f),.07f,.08f,Dark);

            float rise=w*.48f;
            float ridge=H+rise;
            for(int s=-1;s<=1;s+=2)
            {
                V l=p+P(-w/2,H-.065f,s*d/2), b=p+P(w/2,H-.065f,s*d/2), t=p+P(0,ridge,s*d/2);
                if(s<0)g.Tri(b,l,t,paint);else g.Tri(l,b,t,paint);
                g.Beam(t+Z(s*.023f),p+P(0,H,s*(d/2+.023f)),.13f,.12f,Oak);
                foreach(int dir in new[]{1,-1})
                {
                    g.Beam(t+P(dir*.38f,-.48f,s*.015f),p+P(dir*w*.32f,H,s*(d/2+.03f)),.105f,.1f,Oak);
                    g.Beam(t+Z(s*.254f),p+P(dir*(w/2+.29f),H-.23f,s*(d/2+.254f)),.14f,.16f,Cedar);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                V step=P(s*(w/2+.32f),-rise-.24f,0);
                float angle=(float)Math.Atan2(step.Y,Math.Abs(step.X))/Deg*s;
                var len=step.Length();
                var mid=p+Y(ridge)+step*.5f;
                g.Box(mid,len,.124f,d+.51f,0x623831,0,0,angle);
                int rows=(int)Math.Ceiling(len/.31f);
                int cols=(int)Math.Ceiling((d+.57f)/.254f);
                for(int k=0;k<rows;k++)
                for(int j=0;j<cols;j++)
                {
                    V v=p+Y(ridge+.093f)+step*((k+.5f)/rows)+Z(((j+.5f)/cols-.5f)*(d+.57f));
                    g.Box(v+Y(r.Range(-.014f,.014f)),len/rows+.028f,.078f,(d+.57f)/cols-.007f,
                        r.Tone(roof,.17f),0,0,angle+4*s);
                }
            }
            for(int i=0;i<11;i++)g.Pole(p+P(0,ridge+.146f,(i/11f-.5f)*(d+.68f)),
                p+P(0,ridge+.146f,((i+1)/11f-.5f)*(d+.68f)),.133f,.108f,Shade(roof,1.06f),8);
            V chimney=p+P(w*.278f,ridge-.42f,.61f);
            g.Box(chimney,.46f,1.78f,.51f,Stone);
            g.Box(chimney+Y(.9f),.56f,.195f,.61f,Shade(Stone,.8f));
            for(int i=0;i<4;i++)g.Box(chimney+P(r.Range(-.13f,.12f),i*.224f-.06f,-.265f),.162f,.094f,.043f,0xab694f);
        }

        void Door(Geo g,V p,bool arch)
        {
            g.Box(p+P(0,.857f,-.086f),1.045f,1.87f,.094f,Dark);
            for(int j=0;j<7;j++)
            {
                float x=(j-3)*.123f,h=1.83f-.098f*Math.Abs(x*2.3f);
                g.Box(p+P(x,h/2,-.151f),.116f,h,.06f,r.Tone(Planks,.08f));
            }
            foreach(int side in new[]{1,-1})
            {
                g.Box(p+P(side*.509f,.951f,-.11f),.115f,1.95f,.248f,arch?Stone:Oak);
                g.Box(p+P(0,.89f+side*.55f,-.191f),.88f,.051f,.045f,Dark);
            }
            g.Box(p+P(0,1.914f,-.12f),1.23f,.16f,.26f,arch?Stone:Oak);
            g.Ball(p+P(.249f,.897f,-.228f),.049f,.049f,.049f,Gold);
            g.Box(p+P(0,.044f,-.203f),1.27f,.127f,.37f,Stone);
        }
        void Window(Geo g,V v,int style,bool planter)
        {
            int accent=Region>0?palette.trim:style==1?0x436564:style==3?0x506679:0x8d422d;
            g.Box(v,.682f,.85f,.126f,Dark);
            for(int j=0;j<2;j++)
            for(int k=0;k<3;k++)
                g.Box(v+P(j*.282f-.141f,.234f*(k-1),-.075f),.249f,.20f,.044f,0x375983);
            foreach(int side in new[]{-1,1})
            {
                g.Box(v+P(side*.457f,0,-.048f),.198f,.805f,.059f,accent);
                for(int j=-1;j<=1;j++)g.Box(v+P(side*.457f,j*.287f,-.085f),.211f,.046f,.032f,Shade(accent,1.21f));
            }
            g.Box(v-Y(.46f),.82f,.094f,.32f,Oak);
            if(!planter)return;
            g.Box(v+P(0,-.39f,-.19f),.74f,.181f,.169f,Planks);
            for(int i=0;i<13;i++)
            {
                V a=v+P(r.Range(-.34f,.34f),r.Range(-.33f,-.246f),r.Range(-.291f,-.17f));
                g.Ball(a,.078f,.069f,.077f,r.Tone(Moss,.32f),5,2);
                if(i%2==1)g.Ball(a+P(0,.058f,-.042f),.046f,.045f,.041f,i%3==0?Ivory:0xe3613d,5,3);
            }
        }
        void Lantern(Geo g,V v,float k)
        {
            g.Box(v+Y(k*.082f),k*.176f,k*.231f,k*.181f,0xffc157);
            g.Box(v+Y(k*.082f),k*.19f,k*.26f,k*.126f,0xffdd79);
            foreach(int s in new[]{1,-1})
            foreach(int j in new[]{-1,1})
                g.Box(v+P(s*.089f,.078f,.088f*j)*k,.025f*k,.308f*k,.025f*k,Dark);
            g.Box(v-Y(.058f*k),.246f*k,.057f*k,.242f*k,Metal);
            g.Box(v+Y(.219f*k),.257f*k,.041f*k,.247f*k,Dark);
            int top=g.Count;
            g.Pole(v+Y(.234f*k),v+Y(.369f*k),.181f*k,.044f*k,Metal,4);
            g.Spin(top,v,Rotation(45));
            g.Pole(v+Y(.338f*k),v+Y(.515f*k),.011f,.009f,Dark);
            g.Ball(v+Y(.38f*k),.035f,.039f,.035f,brass);
        }
    }
}
