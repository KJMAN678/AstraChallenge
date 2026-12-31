using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        // Stone, trim, banner and pitch of the roofs vary between the two courts.
        readonly struct Heraldry
        {
            public readonly int rock,edge,cloth,tile,dark,light;
            public Heraldry(bool volcanic)
            {
                rock=volcanic?0x4d4861:0xb4a692;
                edge=volcanic?0x797384:0xd6c4a3;
                cloth=volcanic?0x9a2d42:0x285587;
                tile=volcanic?0x282338:0x405d78;
                dark=volcanic?0x26202d:0x655748;
                light=volcanic?0xff8645:0xffcd76;
            }
        }
        void Lancet(Geo g,V p,float scale,Heraldry c,bool gilded)
        {
            int color=gilded?c.light:c.dark;
            g.Box(p,.385f*scale,1.025f*scale,.081f,color);
            g.Pole(p+P(0,.515f*scale,.025f),p+P(0,.515f*scale,-.042f),.19f*scale,.19f*scale,color,9);
            g.Box(p+P(0,-.536f*scale,-.018f),.59f*scale,.118f*scale,.188f,c.edge);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(p+P(.225f*s*scale,.032f*scale,-.047f),.098f*scale,1.087f*scale,.141f,c.edge);
                g.Beam(p+P(.228f*s*scale,.527f*scale,-.047f),p+P(0,.857f*scale,-.047f),.115f*scale,.132f,c.edge);
            }
            g.Box(p+P(0,.086f*scale,-.052f),.038f*scale,1.16f*scale,.056f,c.dark);
            g.Box(p+P(0,.29f*scale,-.052f),.389f*scale,.051f*scale,.056f,c.dark);
        }
        void Turret(Geo g,V p,float radius,float height,Heraldry c,bool peak,bool streamer)
        {
            float R=radius,H=height;
            for(int j=0;j<9;j++)
            {
                float h=H/9;
                g.Pole(p+Y(h*j),p+Y(h*(j+1)),R*(j==0?1.18f:1.005f),R,r.Tone(c.rock,.079f),12);
            }
            g.Pole(p+Y(.27f),p+Y(.51f),R*1.18f,R*1.14f,c.edge,12);
            g.Pole(p+Y(H*.43f),p+Y(H*.43f+.128f),R*1.045f,R*1.057f,c.edge,12);
            g.Pole(p+Y(H-.51f),p+Y(H-.13f),R*1.05f,R*1.22f,c.edge,12);
            g.Pole(p+Y(H-.14f),p+Y(H+.27f),R*1.232f,R*1.233f,c.dark,12);
            for(int j=0;j<12;j++)
            {
                int n=g.Count;
                V s=p-Z(R);
                g.Box(s+P(0,H+.429f,-.139f*R),.346f*R,.613f,.368f*R,r.Tone(c.edge));
                g.Box(s+Y(H-.454f),.19f*R,.576f,.244f*R,c.rock);
                if(j%2==0)
                {
                    g.Box(s+Y(H*.275f),.135f*R,.66f,.074f,c.dark);
                    if(j!=0 || !streamer)Lancet(g,s+Y(H*.695f),.695f*R,c,j%4==0);
                }
                g.Spin(n,p,Rotation(j*30));
            }
            if(streamer)Banner(g,p+P(0,H-.584f,-1.068f*R),R*1.24f,c.cloth);
            if(!peak)return;
            float top=H+.398f;
            float rise=R*3.26f;
            for(int i=0;i<10;i++)
            {
                float a=i*.1f,b=a+.1f;
                float w=(1-a)*(1.18f-.21f*a);
                g.Pole(p+Y(top+a*rise),p+Y(top+b*rise+.044f),R*(w+.08f),R*(1-b)*(1.17f-.21f*b),r.Tone(c.tile,.149f),12);
            }
            V finial=p+Y(top+rise);
            g.Pole(finial-Y(.31f),finial+Y(1.279f),.046f,.029f,brass);
            g.Ball(finial,.106f,.168f,.106f,Gold,8,4);
            if(!streamer)return;
            V f=finial+Y(1.239f);
            g.Face(f,f-Y(.649f),f+P(.54f,-.524f,.122f),f+P(.54f,.023f,.122f),c.cloth);
            g.Tri(f+P(.54f,.023f,.122f),f+P(.54f,-.524f,.122f),f+P(1.37f,-.13f,-.122f),c.cloth);
            g.Ball(f+Y(.062f),.064f,.064f,.064f,Gold,6,3);
        }
        void Portcullis(Geo g,V o,float k,Heraldry c)
        {
            V a=o+Y(2.37f*k);
            g.Box(o+Y(1.17f*k),1.92f*k,2.4f*k,.135f,c.dark);
            g.Pole(a+Z(.051f),a-Z(.085f),.96f*k,.96f*k,c.dark,20);
            for(int j=-7;j<=7;j++)
            {
                float ang=j*Tau/30;
                g.Box(a+P(1.151f*Sin(ang),1.151f*Cos(ang),-.126f)*k,
                    .242f*k,(j==0?.68f:.446f)*k,.354f*k,r.Tone(c.edge,.113f),0,0,-ang/Deg);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<8;i++)g.Box(o+P(s*1.148f,.146f+.296f*i,-.141f)*k,
                    .45f*k,.291f*k,.416f*k,r.Tone(c.edge,.12f));
                g.Box(o+P(1.144f*s,2.373f,-.155f)*k,.607f*k,.189f*k,.524f*k,c.edge);
            }
            for(int i=-6;i<=6;i++)
            {
                float x=.133f*i,h=2.357f+(float)Math.Sqrt(.852f-x*x);
                g.Box(o+P(x,h*.5f,-.088f)*k,.13f*k,h*k,.057f,r.Tone(ChestWood(),.119f));
            }
            int ChestWood()=>c.rock==0x4d4861?0x663e41:0x92543a;
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(o+P(s*.433f,1.35f,-.132f)*k,.072f*k,2.65f*k,.074f,c.dark);
                for(int i=0;i<3;i++)
                {
                    g.Box(o+P(s*.442f,.434f+i*.886f,-.146f)*k,.857f*k,.112f*k,.077f,c.dark);
                    for(int t=0;t<3;t++)g.Ball(o+P(s*(.17f+.265f*t),.433f+i*.886f,-.202f)*k,.031f,.033f,.033f,Gold,4,2);
                }
                g.Ball(o+P(s*.175f,1.283f,-.242f)*k,.075f,.086f,.062f,Gold,8,4);
            }
        }
        void Keep(Geo g,V ground,float width,float depth,float height,bool dark)
        {
            var c=new Heraldry(dark);
            float w=width,d=depth,h=height;
            V front=ground-Z(d*.5f);
            g.Box(ground+Y(h/2),w,h,d,c.rock);
            for(int j=0;j<5;j++)
            {
                float step=w/14;
                for(int i=0;i<14;i++)
                {
                    float u=(i-6.5f)*step;
                    g.Box(front+P(u,.114f+j*.269f,-.053f),step-.017f,.256f,.183f,r.Tone(c.rock,.19f));
                }
            }
            foreach(float y in new[]{.25f,1.39f,h-.35f,h+.061f})
                g.Box(ground+Y(y),w+.347f,.206f,d+.386f,y<h-.2f?c.edge:c.dark);
            g.Box(ground+Y(h+.245f),w+.374f,.269f,d+.448f,c.edge);
            int n=(int)(w/.795f);
            for(int j=0;j<=n;j++)
            {
                float x=(j/(float)n-.5f)*w;
                foreach(int s in new[]{-1,1})
                {
                    var pos=ground+P(x,h+.543f,s*d*.49f);
                    g.Box(pos,.498f,.56f,.553f,r.Tone(c.edge));
                    g.Box(pos-Y(1.017f),.247f,.577f,.485f,c.rock);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=(w*.5f-.29f)*s;
                g.Box(front+P(s*1.823f,h*.5f,-.29f),.443f,h+.076f,.722f,c.edge);
                V post=front+P(s*1.823f,h+.121f,-.29f);
                g.Pole(post,post+Y(1.369f),.55f,.041f,c.tile,6);
                g.Ball(post+Y(1.36f),.071f,.097f,.073f,Gold);
                for(int j=0;j<(dark?3:1);j++)
                    Lancet(g,front+P(s*(2.539f+.78f*j),2.98f,-.055f),.893f,c,true);
                if(dark)Banner(g,front+P(s*3.34f,h-.457f,-.23f),.864f,c.cloth);
                Turret(g,ground+P(x,0,d*.309f),dark?1.29f:.958f,h+(dark?3.2f:2.656f),c,true,true);
                Turret(g,front+P(x,0,.195f),dark?1.024f:.876f,h+.351f,c,!dark,true);
            }
            Portcullis(g,front-Z(.218f),dark?1.24f:1.08f,c);
            Banner(g,front+P(0,h-.25f,-.294f),.773f,c.cloth);
            V keep=ground+Z(d*.071f);
            g.Box(keep+Y(h+1.376f),w*.555f,2.719f,d*.731f,c.rock);
            g.Box(keep+Y(h+2.697f),w*.594f,.271f,d*.802f,c.edge);
            for(int i=-1;i<=1;i++)
                Lancet(g,keep+P(i*(dark?1.34f:.96f),h+1.559f,-d*.367f),1.122f,c,i==0);
            for(int j=0;j<9;j++)
            {
                float t=1-j/9f;
                g.Box(keep+Y(h+2.916f+j*.251f),w*(.392f+.24f*t),.29f,d*.89f*t+.054f,r.Tone(c.tile,.107f));
            }
            g.Box(keep+Y(h+5.08f),w*.446f,.176f,.275f,brass);
            Turret(g,keep+P(-w*.14f,0,d*.229f),.811f,h+5.103f,c,true,false);
        }
    }
}
