using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void Habitats(CourtView v,Heraldry c)
        {
            var g=v.courtyard.mesh;
            var den=P(CastlePlan.Kennel);
            g.Disc(den+Y(.012f),1.38f,0x876749,14);
            for(int i=0;i<15;i++)
            {
                var d=Rad((i/14f-.5f)*4.17f);
                g.Ball(den+d*1.34f+Y(.088f),.396f,.386f,.378f,r.Tone(0x73514a,.22f));
            }
            for(int i=0;i<24;i++)
            {
                var t=den+Rad(i*2.27f)*r.Range(.73f,1.25f);
                g.Box(t+Y(.043f),.593f,.052f,.128f,r.Tone(0xaf8046),i*29);
            }
            var roost=P(CastlePlan.Perch)+Z(.87f);
            foreach(int sign in new[]{-1,1})
            {
                var root=roost+X(sign*1.12f);
                g.Pole(root,root+Y(2.37f),.11f,.077f,Cedar);
                g.Pole(root+Y(1.39f),root+P(-sign*.616f,2.17f,0),.065f,.061f,Planks);
                g.Ball(root+Y(2.486f),.138f,.197f,.14f,Gold);
            }
            g.Pole(roost+P(-1.58f,2.18f,0),roost+P(1.58f,2.18f,0),.119f,.091f,Oak);
            for(int i=0;i<13;i++)
            {
                var t=roost+P(i*.177f-1.04f,2.1f,0);
                g.Box(t,.103f,.361f,.09f,i%2==0?Gold:c.cloth,0,0,-14);
            }
            var feed=P(CastlePlan.Feeding);
            g.Box(feed+Y(.285f),1.977f,.31f,.627f,Cedar);
            for(int s=-1;s<=1;s+=2)
            {
                g.Box(feed+P(0,.442f,s*.316f),1.98f,.137f,.066f,Planks);
                g.Box(feed+P(.928f*s,.279f,0),.119f,.51f,.739f,Oak);
            }
            for(int i=0;i<21;i++)
            {
                var at=feed+P((i%7-3)*.222f,.467f,(i/7-1)*.154f);
                g.Ball(at,.126f,.111f,.107f,i%3==0?Moss:i%2==0?Gold:Brick,7,3);
            }
            var nest=P(CastlePlan.Nest);
            var lair=P(CastlePlan.Lair);
            g.Disc(lair+Y(.009f),1.29f,0x643e3d,16);
            g.Disc(lair+Y(.011f),1.06f,0x8d5950,16);
            for(int i=0;i<11;i++)
            {
                var at=lair+Rad((i/10f-.5f)*3.13f)*1.65f;
                g.Ball(at,.411f,r.Range(.19f,.58f),.341f,r.Tone(c.rock,.28f),6,3);
            }
            // A volcanic nest of basalt, amber crystals, twigs and straw.
            g.Disc(nest+Y(.013f),1.23f,0x57382f,16);
            g.Pole(nest,nest+Y(.143f),.877f,.732f,0x8a592c,16);
            for(int i=0;i<32;i++)
            {
                float angle=i*Tau/32;
                float k=r.Range(.108f,.228f);
                var at=nest+Rad(angle)*1.012f;
                g.Ball(at+Y(.056f),k*1.23f,k,k*.94f,r.Tone(c.rock,.32f),6,3);
                for(int j=0;j<3;j++)
                {
                    var twig=nest+Rad(angle)*r.Range(.534f,.793f)+Y(.164f+.04f*j);
                    g.Box(twig,r.Range(.381f,.684f),.054f,.072f,r.Tone(j==0?Oak:0xd0944a,.26f),
                        angle/Deg+r.Range(-13.5f,19.4f),0,r.Range(-13,13));
                }
            }
            for(int j=0;j<4;j++)
            {
                var baseAt=j==0?nest+P(.23f,0,2.46f):nest+Rad(.84f+j*1.41f)*(j%2==0?2.62f:2.31f);
                for(int i=0;i<4;i++)
                {
                    var root=baseAt+Rad(i*1.66f)*.211f;
                    var top=root+Y(r.Range(.26f,.68f))+Rad(i*1.66f)*.118f;
                    g.Pole(root,top,.145f,.112f,0x793e56,5);
                    v.light.mesh.Pole(top,top+Y(.204f),.113f,.001f,i%2==0?0xed744d:0xf7af66,5);
                }
            }
        }
        const int Petals=8;
        readonly Piece[] shell=new Piece[Petals+1],shellCracks=new Piece[Petals];
        void MakeEgg()
        {
            // Each piece has the same jagged edge as its neighbour. Rotate about that
            // piece's lower hinge so that the inside lining shows as it falls.
            const int rings=7;
            V Edge(int i,int j,float shrink=1)
            {
                float theta=(i%24)*Tau/24+(j==0?0:((j%2==0?1:-1)*.098f));
                float t=j>=0?-.36f+(1.57f+.36f)*j/rings:-.36f+1.21f*j/4;
                return Rad(theta)*(.475f*Cos(t)*(1-.183f*Sin(t))*shrink)+Y(.672f*Sin(t)*shrink);
            }
            var lower=(shell[Petals]=Add("Firestone · lower shell")).mesh;
            for(int i=0;i<24;i++)
            for(int j=-4;j<0;j++)
            {
                lower.Face(Edge(i,j),Edge(i+1,j),Edge(i+1,j+1),Edge(i,j+1),r.Tone(0x8c4931,.11f));
                lower.Face(Edge(i+1,j,.94f),Edge(i,j,.94f),Edge(i,j+1,.94f),Edge(i+1,j+1,.94f),0xe1b080);
                if(j==-1)lower.Face(Edge(i,0),Edge(i+1,0),Edge(i+1,0,.94f),Edge(i,0,.94f),Pearl);
            }
            for(int k=0;k<Petals;k++)
            {
                var part=(shell[k]=Add("Firestone · shard")).mesh;
                var line=(shellCracks[k]=Add("First light · crack",Surface.Glow)).mesh;
                int first=k*3;
                for(int j=0;j<rings;j++)
                {
                    var u=Edge(first,j,1.012f);var end=Edge(first,j+1,1.012f);
                    line.Pole(u,end,.012f,.017f,0xffc75a,5);
                    for(int i=first;i<first+3;i++)
                    {
                        int tint=(i+j*11)%7==0?0x6e4433:j==1?0xfcce76:j<2?0xb87338:j==6?0xffde93:0xe49a4e;
                        part.Face(Edge(i,j),Edge(i+1,j),Edge(i+1,j+1),Edge(i,j+1),r.Tone(tint,.106f));
                        part.Face(Edge(i+1,j,.93f),Edge(i,j,.93f),Edge(i,j+1,.93f),Edge(i+1,j+1,.93f),0xffe1ab);
                        if(j==0)part.Face(Edge(i,j),Edge(i+1,j),Edge(i+1,j,.93f),Edge(i,j,.93f),0xffedc6);
                    }
                    foreach(int edge in new[]{first,first+3})
                        part.Face(Edge(edge,j),Edge(edge,j+1),Edge(edge,j+1,.93f),Edge(edge,j,.93f),Pearl);
                }
            }
        }
        void RockEgg(World world,float fraction)
        {
            float t=world.NestTime+fraction/World.Hz;
            float Ramp(float start,float duration)
            {
                var f=Math.Clamp((t-start)/duration,0f,1f);return f*f*(3-2*f);
            }
            bool visible=fort.courtyard.visible && world.NestActive && t<16;
            foreach(var p in shell)p.visible=visible;
            foreach(var p in shellCracks)p.visible=false;
            if(!visible)return;
            float sway=(Ramp(.27f,.41f)-Ramp(1.48f,.36f))*.79f+
                Ramp(2.17f,.48f)-Ramp(4.81f,.35f);
            float angle=Sin(t*9)*sway;
            var wobble=Rotation(8*angle,7*sway*Cos(6*t),angle*12);
            var origin=P(CastlePlan.Nest,.818f)+V.Transform(Y(.446f),wobble)-Y(.446f);
            var bottom=shell[Petals];
            bottom.scale=1-.71f*Ramp(5,1.3f)-.28f*Ramp(14,2);
            bottom.position=origin-Y((1-bottom.scale)*.671f);bottom.rotation=wobble;
            for(int i=0;i<Petals;i++)
            {
                float a=Tau*(i+.5f)/Petals;
                var d=Rad(a);var pivot=d*.466f-Y(.237f);
                var p=shell[i];var crack=shellCracks[i];
                var spread=Ramp(4.24f+.06f*(i%4),.916f);
                var swing=System.Numerics.Quaternion.CreateFromAxisAngle(Rad(a+Tau*.25f),(1.85f+i%3*.20f)*spread);
                p.rotation=wobble*swing;
                p.scale=1-.636f*spread-.36f*Ramp(13.5f,2.32f);
                p.position=origin+V.Transform(pivot,wobble)-V.Transform(pivot*p.scale,p.rotation)+
                    d*(.31f*spread)+Y(.41f*Sin(spread*Tau*.5f)-.23f*spread);
                crack.visible=t>2.96f+(i%5)*.235f && t<4.91f;
                if(crack.visible)crack.Place(p,V.Zero);
            }
        }
    }
}
