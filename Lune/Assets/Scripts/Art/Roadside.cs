using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        Piece caveRoof,caveFront,crystals,upperGate;
        readonly List<Piece> vanes=new List<Piece>();
        readonly List<(Piece part,Spot point)> scenery=new List<(Piece,Spot)>();
        void Frontier()
        {
            var g=Add("Heather, stones & bracken").mesh;
            var fern=Add("Windswept weeds",Surface.Grass).mesh;
            void Crop(V loc,float height,int tint)
            {
                for(int j=0;j<6;j++)
                {
                    V d=Rad(j*2.37f),across=Rad(j*2.37f+Tau*.25f);
                    var a=loc+d*r.Range(.014f,.179f);
                    var blade=a+Y(height*r.Range(.45f,1.21f))+d*(.62f*height);
                    fern.Tri(a+across*.036f,a-across*.036f,blade,r.Tone(tint,.18f));
                    if(j==2 && r.Next(5)==0)fern.Ball(blade,.033f,.022f,.038f,r.Next(2)==0?0xf8e7c0:0xf4b32e,5,2);
                }
            }
            for(int i=0;i<1160;i++)
            {
                float x=r.Range(12,52),z=r.Range(-13,14);
                if(x>41 && z>-2 && (z<13 || HasCourts) || Math.Abs(z-1.45f)<1.34f&&x<41 || x>26&&x<41&&z>-3.5f&&z<7.51f)continue;
                var loc=P(x,-.057f,z);
                if(MoonHalls.Inside(new Spot(x,z),.66f) || !Town.Walkable(new Spot(x,z)))continue;
                Crop(loc,r.Range(.125f,.395f),x>39?0x917553:0x748235);
                if(r.Next(12)==0)g.Ball(loc,.177f,.087f,.154f,r.Tone(Stone,.19f),6,3);
            }
            for(int j=0;j<125;j++)
            {
                float x=r.Range(16,28),z=Town.BridgeZ+(j%2==0?1:-1)*r.Range(1.12f,1.62f);
                var point=P(x,-.032f,z);
                if(j%5==0)Crop(point,.26f,Moss);
                else g.Ball(point,r.Range(.071f,.23f),.033f,.137f,r.Tone(0xb29871,.12f),6,3);
            }
            for(int j=0;j<70;j++)
            {
                float x=r.Range(16.6f,28.2f);
                float z=j%2==0?r.Range(4.9f,14.1f):r.Range(-13.5f,-4.81f);
                if(x<21 && z>5.9f&&z<9.5f)continue;
                if(MoonHalls.Inside(new Spot(x,z),1.51f))continue;
                float k=r.Range(.64f,1.35f);
                PineTree(P(x,-.056f,z),k);
            }
            for(int i=0;i<46;i++)
            {
                var v=P(r.Range(16.98f,28.26f),-.061f,i%2==1?r.Range(3.72f,7.11f):r.Range(-4.2f,-1.37f));
                if(MoonHalls.Inside(new Spot(v.X,v.Z),.82f))continue;
                float scale=r.Range(.28f,.81f);
                if(i%3==0)g.Ball(v,scale*1.27f,.81f*scale,.95f*scale,r.Tone(0x70796a,.18f),7,4);
                else Bush(v,scale*.49f);
                for(int j=0;j<5;j++)
                {
                    V cap=v+Rad(j*2.27f)*r.Range(.35f,.731f);
                    g.Pole(cap,cap+Y(.168f),.026f,.019f,0xe6d098,5);
                    g.Ball(cap+Y(.167f),.074f,.053f,.078f,r.Tone(0xc94925,.16f),6,3);
                }
            }
            for(int j=0;j<15;j++)
            {
                V v=P(18.71f+j*.516f,-.056f,3.77f+.296f*Cos(j*.5f));
                g.Box(v+Y(.445f),.089f,.895f,.078f,r.Tone(Oak),0,0,r.Range(-10,10));
                if(j<14)for(int t=0;t<2;t++)g.Beam(v+Y(.282f+t*.406f),
                    v+P(.53f,.303f+t*.406f,.294f*(Cos((j+1)*.5f)-Cos(j*.5f))),.07f,.09f,r.Tone(Planks));
            }
            var log=P(23,.16f,-.95f);
            g.Pole(log,log+P(2.2f,.005f,-.61f),.251f,.198f,Oak,9);
            g.Pole(log,log+P(-.02f,0,.007f),.183f,.176f,0xbf8d54,9);
            g.Pole(log+X(.69f),log+P(.82f,.56f,-.271f),.134f,.092f,Oak,7);
            V marker=P(17.82f,0,-.21f);
            g.Pole(marker,marker+Y(1.887f),.064f,.07f,Cedar);
            g.Box(marker+P(.08f,1.542f,0),1.107f,.34f,.147f,Planks);
            for(int i=0;i<2;i++)g.Beam(marker+P(.17f,1.544f+.09f*(2*i-1),-.086f),marker+P(.427f,1.53f,-.086f),.044f,.044f,Ivory);
            g.Box(marker+P(-.072f,1.54f,-.084f),.607f,.039f,.047f,Ivory);
            Lantern(g,marker+Y(2.035f),1.24f);
            // The shores and ridge remain part of the same world.
            var lake=Add("Stag lake",Surface.Water).mesh;
            lake.Ball(P(24.25f,-.15f,15.96f),5.83f,.172f,3.83f,0x3f8584,36,5);
            for(int j=0;j<27;j++)
            {
                V v=P(19.73f+j*1.32f,-.31f,21+r.Range(-1.5f,7));
                if(HasCourts && v.X>36.4f)v+=Z(16.8f);
                float h=r.Range(3.1f,9.61f);
                g.Pole(v,v+P(.66f,h,0),r.Range(2.4f,4.3f),.43f,r.Tone(Slate,.31f),7);
                g.Pole(v+P(.424f,h*.75f,0),v+P(.76f,h+.41f,0),1.257f,.04f,0xe2e8df,6);
            }
            Cloister();
            DeepHalls();
            Outpost();
        }
        void PineTree(V root,float k)
        {
            var b=Add("Spruce",Surface.Canopy);
            b.position=root;b.scale=k;
            var g=b.mesh;
            g.Pole(default,Y(3.11f),.145f,.052f,Cedar,7);
            for(int i=0;i<6;i++)
            {
                float rad=1.013f-i*.114f;
                V tier=Y(.64f+.514f*i);
                int shade=r.Tone(i>3?0x467247:0x305942,.23f);
                g.Pole(tier,tier+Y(1.635f),rad,.041f,shade,8);
                for(int j=0;j<5;j++)
                {
                    V tip=Rad(j*Tau/5+i*1.17f)*rad;
                    g.Pole(tier+tip-Y(.169f),tier+tip*.18f+Y(.72f),rad*.26f,rad*.061f,r.Tone(shade),5);
                }
            }
            scenery.Add((b,new Spot(root.X,root.Z)));
        }
        void UpdateFrontier(World world,Lens lens,Spot? tracked,float seconds)
        {
            Spot t=tracked??new Spot(lens.focus.X,lens.focus.Z);
            bool near=MoonHalls.Inside(t,1.51f) || t.x>26.11f && t.x<41.23f && t.z>-4 && t.z<7.69f;
            caveRoof.visible=!near;
            caveFront.visible=!near;
            AnimateTreasure(world,seconds);
            upperGate.visible=!tracked.HasValue || t.x<48.89f || t.z< -7.84f || t.x>56 || t.z>1.97f;
            foreach(var o in scenery)
            {
                var screen=lens.Project(o.part.position+Y(2.1f));
                o.part.visible=screen.X>-.33f && screen.X<1.35f && screen.Y>-.66f && screen.Y<1.69f;
                if(tracked.HasValue && o.part.visible)
                {
                    V d=P(o.point)-P(t,1);
                    float horizontal=Math.Abs(V.Dot(d,Lens.Right));
                    float bottom=V.Dot(d,Lens.Up);
                    float top=bottom+(4.73f*o.part.scale)*Lens.Up.Y;
                    if(horizontal<2.47f && V.Dot(d,Lens.Forward)<0 && top>-.83f && bottom<1.2f)o.part.visible=false;
                }
            }
            foreach(var v in vanes)v.rotation=Rotation(0,0,Sin(seconds*.89f+v.position.X)*3.6f);
        }
        partial void Cloister();
        partial void Outpost();
    }
}
