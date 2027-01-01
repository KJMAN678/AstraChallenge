using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // Black is transparent in the additive pass. Keep a narrow hot edge and
    // grade the light down to zero without a full-screen bloom filter.
    internal static class LightShapes
    {
        internal const int Gold=0xffa329,Blue=0x35baff,Green=0x39eb85,Fire=0xff5012;
        internal const float Radius=1.42f;
        static void Ray(Geo g,V a,V b,V c,int color)
        {
            int start=g.Count;
            g.Tri(a,b,c,color);
            if(g.Count==start)return;
            g.colors[start+1]=g.colors[start+2]=0;
        }
        internal static Geo Star(string label,int tint)
        {
            var g=new Geo(label);
            for(int j=0;j<20;j++)
            {
                V Aim(float k)=>P(Sin(k*Tau/20),Cos(k*Tau/20),0);
                Ray(g,default,Aim(j)*.67f,Aim(j+1)*.67f,Shade(tint,.58f));
                if(j%5!=0)continue;
                V tip=Aim(j)*(j%10==0?1:.77f);
                Ray(g,default,tip,Aim(j+5)*.113f,0xfff9da);
                Ray(g,default,Aim(j-5)*.113f,tip,0xfff9da);
            }
            return g;
        }
        internal static Geo Scratches()
        {
            var g=new Geo("Claw marks");
            for(int k=-1;k<=1;k++)
            for(int j=0;j<14;j++)
            {
                V Furrow(int n,float offset)
                {
                    float y=n/7f-1;
                    return P(k*.164f+.12f*y*y+offset*(1-y*y),y*(k==0?.61f:.48f),0);
                }
                g.Face(Furrow(j,0),Furrow(j+1,0),Furrow(j+1,.066f),Furrow(j,.066f),0xffccb1,0);
                g.Face(Furrow(j,0),Furrow(j+1,0),Furrow(j+1,-.085f),Furrow(j,-.085f),0xff4612,0);
            }
            return g;
        }
        internal static Geo Slash(string label,int tint)
        {
            var g=new Geo(label);
            // The first vertices coincide with the blade tip. The curve trails
            // behind the rotating sword rather than orbiting its owner's feet.
            for(int band=0;band<3;band++)
            {
                float length=band==0?2.01f:band==1?1.54f:1.12f;
                for(int j=0;j<24;j++)
                {
                    V Edge(int k,float width)
                    {
                        float t=k/24f;
                        float a=t*length+band*.095f;
                        float taper=(.33f+.67f*Sin((.17f+.83f*t)*Tau*.5f))*(1-t);
                        float r=Radius+(band==1?.103f*t:-.129f*band*t)-.23f*t*t;
                        return Rad(a)*(r+width*taper)+Y(.038f*band);
                    }
                    float width=band==0?.112f:.038f;
                    int light=Shade(Mix(0xfff7cb,tint,Math.Min(1,j*.095f)),(1-j/24f)*(band==0?1:.73f));
                    // A second tapered ridge keeps edge-on cuts readable in the fixed camera.
                    if(band==0)
                    {
                        var a=Edge(j,0);var b=Edge(j+1,0);
                        var u=Y(.112f*(1-j/24f));var v=Y(.112f*(1-(j+1)/24f));
                        g.Face(a,b,b+v,a+u,light,0);
                        g.Face(a,b,b-v,a-u,light,0);
                    }
                    g.Face(Edge(j,0),Edge(j+1,0),Edge(j+1,-width),Edge(j,-width),light,Shade(tint,(1-j/24f)*.64f));
                    g.Face(Edge(j,0),Edge(j+1,0),Edge(j+1,width*.93f),Edge(j,width*.93f),light,0);
                    g.Face(Edge(j,-width),Edge(j+1,-width),Edge(j+1,-width*3),Edge(j,-width*3),Shade(tint,(1-j/24f)*.64f),0);
                }
            }
            return g;
        }
        internal static Geo Ring(string label,int tint,int sides,bool sigil=false)
        {
            var g=new Geo(label);
            for(int j=0;j<sides;j++)
            {
                var a=Rad(Tau*j/sides);var b=Rad(Tau*(j+1)/sides);
                g.Face(a,b,b*.966f,a*.966f,tint);
                g.Face(a*.966f,b*.966f,b*.81f,a*.81f,Shade(tint,.51f),0);
                if(!sigil)continue;
                g.Face(a*.72f,b*.72f,b*.701f,a*.701f,0xffe9bb);
                if(j%4==0)
                {
                    var side=Rad(Tau*(j/(float)sides+.25f))*.069f;
                    g.Face(a*1.132f,a*.85f+side,a*.53f,a*.85f-side,0xfff4cc,tint);
                    g.Beam(a*.68f,Rad(Tau*(j+8)/sides)*.68f,.019f,.014f,tint);
                }
            }
            return g;
        }
        internal static Geo Burst(string label,int tint,bool frost=false)
        {
            var g=new Geo(label);
            for(int j=0;j<17;j++)
            {
                float a=j*2.4f;
                V line=P(Cos(a),Sin(a),.48f*Sin(3.19f*j));
                float d=.57f+.38f*Sin(j*1.38f);
                V side=P(-Sin(a),Cos(a),0)*(frost?.087f:.033f);
                var b=line*d;var mid=b*.56f;
                g.Tri(mid+side,b,mid-side,j%3==0?0xffefc3:tint);
                g.Tri(mid-side,b*(frost?.23f:.063f),mid+side,Shade(tint,.81f));
                g.Tri(b+line*.14f,b+side*.48f,b-side*.48f,tint);
            }
            return g;
        }
        internal static Geo Comet(string label,int color,bool ice)
        {
            var g=new Geo(label);
            g.Ball(default,.112f,.121f,ice?.315f:.14f,0xfff4cb,7,3);
            for(int j=0;j<8;j++)
            {
                float a=j*Tau/8;
                var p=P(Cos(a),Sin(a),0)*.16f;
                float length=.54f+.34f*Sin(2.35f*j);
                g.Pole(p*.79f-Z(length),p,.003f,.055f,color,4);
                g.Pole(p,p*.2f+Z(ice?.42f:.163f),.055f,0,j%2==0?0xffebc1:color,4);
            }
            return g;
        }
        internal static Geo Petals()
        {
            var g=new Geo("Healing motes");
            for(int j=0;j<12;j++)
            {
                var c=Rad(2.39f*j)*(.41f+.17f*Sin(j))+Y((j%6)*.14f);
                var x=X(.053f);var y=Y(.096f);
                g.Face(c+x,c+y,c-x,c-y,j%2==0?0xfff0a4:Green);
            }
            return g;
        }
    }
}
