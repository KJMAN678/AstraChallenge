using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;

namespace Lune.Art
{
    public static class Draw
    {
        public const float Tau=6.28318530718f, Deg=Tau/360;
        public static V P(float x,float y,float z)=>new V(x,y,z);
        public static V X(float x)=>new V(x,0,0);
        public static V Y(float y)=>new V(0,y,0);
        public static V Z(float z)=>new V(0,0,z);
        public static V P(Spot s,float h=0)=>new V(s.x,h,s.z);
        public static float Cos(float f)=>(float)Math.Cos(f);
        public static float Sin(float f)=>(float)Math.Sin(f);
        public static int Shade(int rgb,float factor)
        {
            int r=(int)(((rgb>>16)&255)*factor), g=(int)(((rgb>>8)&255)*factor),b=(int)((rgb&255)*factor);
            return Math.Min(255,r)<<16 | Math.Min(255,g)<<8 | Math.Min(255,b);
        }
        public static int Mix(int a,int b,float t)
        {
            int Channel(int shift)=>(int)(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t+.5f);
            return Channel(16)<<16|Channel(8)<<8|Channel(0);
        }
        public static V Rad(float a)=>new V(Sin(a),0,Cos(a));
        public static Q Rotation(float yaw=0,float pitch=0,float roll=0)
            =>Q.CreateFromYawPitchRoll(yaw*Deg,pitch*Deg,roll*Deg);
    }

    public sealed class Seed
    {
        uint state;
        public Seed(int seed){state=(uint)seed|1;}
        public float Value()
        {
            state^=state<<13;state^=state>>17;state^=state<<5;
            return (state>>8)*(1f/16777216);
        }
        public float Range(float lo,float hi)=>lo+(hi-lo)*Value();
        public int Next(int n)=>(int)(Value()*n);
        public int Tone(int color,float variation=.08f)=>Draw.Shade(color,Range(1-variation,1+variation));
    }

    // Cross section of a turned or tailored piece, with independent width, depth and lean.
    public readonly struct Band
    {
        public readonly float y,rx,rz,x,z;
        public Band(float y,float r):this(y,r,r){}
        public Band(float y,float rx,float rz,float z=0,float x=0)
        {this.y=y;this.rx=rx;this.rz=rz;this.z=z;this.x=x;}
        public V At(V p,float a)=>p+new V(x+rx*Draw.Sin(a),y,z+rz*Draw.Cos(a));
        public V Centre(V p)=>p+new V(x,y,z);
    }

    // Winding follows Unity's front face convention. Each plane has its own vertex normal.
    public sealed class Geo
    {
        public readonly List<V> points=new List<V>();
        public readonly List<V> normals=new List<V>();
        public readonly List<int> colors=new List<int>();
        public readonly List<int> indices=new List<int>();
        public string label;
        public Geo(string label="solid"){this.label=label;}
        public int Count => points.Count;
        void Vertex(V v,V n,int tint){points.Add(v);normals.Add(n);colors.Add(tint);}
        public void Tri(V a,V b,V c,int tint)
        {
            var n=V.Cross(b-a,c-a);
            if(n.LengthSquared()<1e-15f)return;
            n=V.Normalize(n);
            int s=Count;
            Vertex(a,n,tint);Vertex(b,n,tint);Vertex(c,n,tint);
            indices.Add(s);indices.Add(s+1);indices.Add(s+2);
        }
        public void Face(V a,V b,V c,V d,int tint,int top=-1)
        {
            V n=V.Cross(b-a,d-a);
            if(n.LengthSquared()<1e-15f){Tri(a,b,c,tint);Tri(a,c,d,tint);return;}
            n=V.Normalize(n);
            int s=Count;
            Vertex(a,n,tint);Vertex(b,n,tint);Vertex(c,n,top<0?tint:top);Vertex(d,n,top<0?tint:top);
            indices.Add(s);indices.Add(s+1);indices.Add(s+2);
            indices.Add(s+2);indices.Add(s+3);indices.Add(s);
        }
        public void Append(Geo part,V pos,Q rotation,float scale=1)
        {
            int start=Count;
            foreach(var v in part.points)points.Add(pos+V.Transform(v*scale,rotation));
            foreach(var normal in part.normals)normals.Add(V.Transform(normal,rotation));
            colors.AddRange(part.colors);
            foreach(var i in part.indices)indices.Add(i+start);
        }
        public void Spin(int first,V pivot,Q rotation)
        {
            for(int i=first;i<Count;i++)
            {
                points[i]=pivot+V.Transform(points[i]-pivot,rotation);
                normals[i]=V.Transform(normals[i],rotation);
            }
        }
        public void Box(V centre,float w,float h,float d,int color,float yaw=0,float pitch=0,float roll=0)
        {
            V x=Draw.X(w*.5f),y=Draw.Y(h*.5f),z=Draw.Z(d*.5f);
            if(yaw!=0||pitch!=0||roll!=0)
            {
                Q q=Draw.Rotation(yaw,pitch,roll);
                x=V.Transform(x,q);y=V.Transform(y,q);z=V.Transform(z,q);
            }
            Cuboid(centre,x,y,z,color);
        }
        public void Cuboid(V p,V x,V y,V z,int color)
        {
            V a=p-x-y-z,b=p+x-y-z,c=p+x-y+z,d=p-x-y+z;
            V aa=a+2*y,bb=b+2*y,cc=c+2*y,dd=d+2*y;
            Face(b,a,aa,bb,color);
            Face(c,b,bb,cc,color);
            Face(d,c,cc,dd,color);
            Face(a,d,dd,aa,color);
            Face(aa,dd,cc,bb,color);
            Face(a,b,c,d,color);
        }
        public void Beam(V a,V b,float width,float depth,int color)
        {
            V dy=(b-a)*.5f;
            if(dy.LengthSquared()<1e-10f)return;
            V up=V.Normalize(dy);
            V right=V.Normalize(V.Cross(up,Math.Abs(up.Z)<.94f?V.UnitZ:V.UnitX));
            V front=V.Cross(right,up);
            Cuboid((a+b)*.5f,right*(width*.5f),dy,front*(depth*.5f),color);
        }
        public void Pole(V bottom,V top,float r,float rt,int color,int n=8)
        {
            V delta=top-bottom;
            if(delta.LengthSquared()<1e-10f)return;
            V axis=V.Normalize(delta);
            V right=V.Normalize(V.Cross(axis,Math.Abs(axis.Z)<.94f?V.UnitZ:V.UnitX));
            V front=V.Cross(right,axis);
            V prev=front;
            for(int i=1;i<=n;i++)
            {
                float angle=i*Draw.Tau/n;
                V step=i==n?front:right*Draw.Sin(angle)+front*Draw.Cos(angle);
                if(rt>0 && r>0)Face(bottom+prev*r,bottom+step*r,top+step*rt,top+prev*rt,color);
                else if(r>0)Tri(bottom+prev*r,bottom+step*r,top,color);
                else Tri(bottom,top+step*rt,top+prev*rt,color);
                if(r>0)Tri(bottom,bottom+step*r,bottom+prev*r,color);
                if(rt>0)Tri(top,top+prev*rt,top+step*rt,color);
                prev=step;
            }
        }
        public void Lathe(V p,int tint,int sides,params Band[] bands)
        {
            for(int i=0;i<sides;i++)
            {
                float a=Draw.Tau*(i-.5f)/sides,b=Draw.Tau*(i+.5f)/sides;
                Band prev=bands[0];
                if(prev.rx>0)Tri(prev.Centre(p),prev.At(p,b),prev.At(p,a),tint);
                for(int j=1;j<bands.Length;j++)
                {
                    Band next=bands[j];
                    var l=prev.At(p,a);var r=prev.At(p,b);var t=next.At(p,b);var s=next.At(p,a);
                    if(next.rx==0)Tri(l,r,t,tint);
                    else if(prev.rx==0)Tri(l,t,s,tint);
                    else Face(l,r,t,s,tint);
                    prev=next;
                }
                if(prev.rx>0)Tri(prev.Centre(p),prev.At(p,a),prev.At(p,b),tint);
            }
        }
        public void Ball(V p,float rx,float ry,float rz,int tint,int sides=7,int rows=4)
        {
            var bands=new Band[rows+1];
            for(int j=0;j<=rows;j++)
            {
                float a=Draw.Tau*(j/(float)rows-.5f)*.5f;
                float radius=(j==0||j==rows)?0:Draw.Cos(a);
                bands[j]=new Band(ry*Draw.Sin(a),rx*radius,rz*radius);
            }
            Lathe(p,tint,sides,bands);
        }
        public void Disc(V p,float r,int tint,int sides=16)
        {
            for(int i=0;i<sides;i++)Tri(p,p+Draw.Rad(i*Draw.Tau/sides)*r,p+Draw.Rad((i+1)*Draw.Tau/sides)*r,tint);
        }
    }
}
