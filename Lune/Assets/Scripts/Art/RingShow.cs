using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        const float HoopRadius=.157f;
        Piece[] rings;
        Cascade act;
        void MakeRings()
        {
            rings=new[]{tool,Add("Sapphire hoop"),Add("Jade hoop")};
            tool.mesh.label="Vermilion hoop";
            for(int k=0;k<3;k++)
            {
                Geo g=rings[k].mesh;
                int tint=k==0?0xe92b2c:k==1?0x115cea:0x06ac54;
                const int segments=36;
                V Rim(int i,float r,float z)=>P(Sin(i*Tau/segments)*r,Cos(i*Tau/segments)*r,z);
                // Gold on both bevels. The three narrow binding bands reveal spin.
                for(int i=0;i<segments;i++)
                {
                    int enamel=i%12==0?0xffd062:tint;
                    int band=i%12==0?0xb9681b:Shade(tint,.60f);
                    void Band(float a,float z0,float b,float z1,int color)
                        =>g.Face(Rim(i,a,z0),Rim(i+1,a,z0),Rim(i+1,b,z1),Rim(i,b,z1),color);
                    Band(.132f,-.009f,.132f,.009f,0x9e5514);
                    Band(.132f,.009f,.139f,.015f,0xffca51);
                    Band(.139f,.015f,.174f,.015f,enamel);
                    Band(.174f,.015f,.181f,.009f,0xffdb77);
                    Band(.181f,.009f,.181f,-.009f,band);
                    Band(.181f,-.009f,.174f,-.015f,0xffc655);
                    Band(.174f,-.015f,.139f,-.015f,enamel);
                    Band(.139f,-.015f,.132f,-.009f,0xffdb77);
                }
            }
        }

        readonly struct PalmKey
        {
            public readonly float time;
            public readonly V pos,velocity;
            public PalmKey(float at,V point,V vel){time=at;pos=point;velocity=vel;}
        }
        sealed class PalmPath
        {
            readonly List<PalmKey> keys=new List<PalmKey>();
            public void Add(float at,V point,V vel=default)=>keys.Add(new PalmKey(at,point,vel));
            public void Sort()=>keys.Sort((a,b)=>a.time.CompareTo(b.time));
            public V At(float t)
            {
                if(t<=keys[0].time)return keys[0].pos;
                int a=0,b=keys.Count-1;
                if(t>=keys[b].time)return keys[b].pos;
                while(b>a+1)
                {
                    int middle=(a+b)/2;
                    if(keys[middle].time<=t)a=middle;else b=middle;
                }
                var first=keys[a];var last=keys[b];
                float span=last.time-first.time;
                return Cubic(first.pos,last.pos,first.velocity,last.velocity,(t-first.time)/span,span);
            }
        }

        // Every third launch belongs to the same object. On the high throw the
        // other two rings stay in the hands a little longer, preserving hand order.
        sealed class Cascade
        {
            const float Opening=1.74f, Hold=.337f, Late=.091f;
            const float Extra=.415f;
            public readonly int count,high;
            public readonly float duration,beat,final;
            public readonly PalmPath[] path={new PalmPath(),new PalmPath()};
            public static int Hand(int launch)=>1-(launch&1);
            public float Toss(int n)=>Opening+n*beat+(n>high?Extra:n==high?Late:0);
            public float Air(int n)=>3*beat-Hold+(n==high?Extra-Late:0);
            public float Land(int n)=>Toss(n)+Air(n);
            public float Phase(float t)=>Math.Max(0,(t-Opening-Extra*Rise(t,Toss(high)+.14f,Toss(high+1)-.12f))/beat);
            public V Release(int side,int n)=>P(side*(n==high?.048f:.154f),1.423f,.439f);
            public static V Receive(int side)=>P(side*.617f,1.208f,.323f);
            // Spectators use this same rhythm without building hand keyframes.
            static void Timing(float duration,out int count,out int high,out float beat)
            {
                float span=Math.Max(2.8f,duration-Opening-Extra+Hold-3.58f);
                count=Math.Max(5,(int)Math.Round(span/.449f)-2);
                beat=Math.Clamp(span/(count+2),.423f,.467f);
                high=(count/2)&~1;
            }
            public static float HighThrow(float duration)
            {
                Timing(duration,out _,out int n,out float beat);
                return Opening+n*beat+Late;
            }
            public int Latest(int ring,float t)
            {
                // Search only the launches of this ring, including the delayed
                // throws either side of the high catch. A negative index means
                // that the ring is still held in its original hand.
                int lo=-1,hi=(count+2-ring)/3;
                while(hi-lo>1)
                {
                    int mid=(hi+lo)/2;
                    if(Toss(ring+3*mid)<=t)lo=mid;else hi=mid;
                }
                return ring+3*lo;
            }
            public Cascade(float duration)
            {
                this.duration=duration;
                Timing(duration,out count,out high,out beat);
                final=Land(count-1);
                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    PalmPath hand=path[i];
                    hand.Add(0,P(s*.321f,.874f,.137f));
                    hand.Add(.26f,P(s*.407f,.993f,.226f));
                    hand.Add(.77f,P(s*.697f,1.498f,.21f));
                    hand.Add(1.03f,P(s*.658f,1.452f,.245f));
                    hand.Add(1.37f,P(s*.442f,1.195f,.33f));
                    if(i==0)hand.Add(1.84f,P(-.444f,1.057f,.313f));
                    else hand.Add(Toss(1)+.04f,P(.496f,1.142f,.321f));
                    hand.Add(final+.284f,P(s*.43f,.978f,.286f));
                    hand.Add(final+.79f,P(s*.692f,1.509f,.233f));
                    hand.Add(final+1.08f,P(s*.68f,1.455f,.261f));
                    hand.Add(final+1.50f,P(s*.451f,1.132f,.438f));
                    hand.Add(final+1.93f,P(s*.417f,.765f,.540f));
                    hand.Add(final+2.36f,P(s*.374f,.746f,.505f));
                    hand.Add(final+2.98f,P(s*.491f,1.092f,.271f));
                    hand.Add(final+3.48f,P(s*.297f,.871f,.128f));
                }
                for(int n=0;n<count;n++)
                {
                    int i=Hand(n),s=i*2-1;
                    var send=path[i];var take=path[1-i];
                    float at=Toss(n),air=Air(n),down=at+air;
                    V a=Release(s,n),b=Receive(-s);
                    V speed=(b-a)/air,vertical=Y(4.905f*air);
                    float wind=n==high?1.38f:1;
                    send.Add(at-.137f*wind,P(s*.306f,n==high?.89f:1.021f,.334f),P(-s*1.87f,.91f,.93f));
                    send.Add(at,a,speed+vertical);
                    send.Add(at+.101f,P(s*(n==high?.064f:.132f),n==high?1.708f:1.624f,.441f),P(s*.76f,-.21f,-.22f));
                    send.Add(at+.309f,P(s*.396f,1.338f,.339f),P(s*.63f,-.34f,-.406f));
                    take.Add(down-.092f,P(-s*.535f,n==high?1.523f:1.409f,.324f),P(-s*.62f,.03f,.131f));
                    take.Add(down,b,speed-vertical);
                    take.Add(down+.084f,P(-s*.562f,n==high?.934f:.978f,.253f),P(s*1.68f,-.40f,.12f));
                }
                path[0].Sort();path[1].Sort();
            }
        }
    }
}
