using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        // Fixed pools: the number of meshes never depends on the age of a story.
        readonly Piece[] dust=new Piece[24],shards=new Piece[24],sparksOfDawn=new Piece[16],moonFire=new Piece[24];
        Piece fault;
        void BuildOmens()
        {
            var noise=new Seed(19981);
            fault=Add("Broken paving");
            fault.casts=false;
            for(int i=0;i<6;i++)
            {
                V along=Rad(i*Tau/6+.3f),side=P(along.Z,0,-along.X);
                V b=default,w=side*.063f;
                for(int j=0;j<11;j++)
                {
                    V end=b+along*noise.Range(.23f,.58f)+side*noise.Range(-.47f,.47f);
                    V tip=side*(.006f*(10-j));
                    fault.mesh.Face(b-w,b+w,end+tip,end-tip,0x48372b);
                    fault.mesh.Face(b+w,b+w*1.57f,end+tip*1.57f,end+tip,0xb58c61);
                    if(j%4==1)fault.mesh.Tri(b-w,b+w,b-along*.14f-side*.74f,0x5c4936);
                    b=end;w=tip;
                }
            }
            for(int i=0;i<dust.Length;i++)
            {
                var d=dust[i]=Add("Plaster dust",Surface.Weather);
                d.mesh.Ball(default,.54f,.43f,.5f,noise.Tone(0xd1b48d),7,3);
                var stone=shards[i]=Add("Loose tiles");
                stone.mesh.Box(default,.116f,.09f,.19f,noise.Tone(i%2==0?Clay:Stone));
            }
            for(int i=0;i<sparksOfDawn.Length;i++)
            {
                var glint=sparksOfDawn[i]=Add("Starlight",Surface.Glow);
                int color=i%3==0?0xffac27:0xffe895;
                glint.mesh.Ball(default,.022f,.051f,.022f,color,5,2);
                glint.mesh.Ball(default,.047f,.016f,.016f,color,5,2);
            }
            for(int i=0;i<moonFire.Length;i++)
            {
                var flicker=moonFire[i]=Add("Moonfire",Surface.Glow);
                for(int j=0;j<3;j++)
                {
                    var c=Rad(j*Tau/3+1.2f*i)*.47f+Y(.16f*j);
                    flicker.mesh.Pole(c-Y(.09f),c,.001f,.039f,0xb2253f,5);
                    flicker.mesh.Pole(c,c+Y(.068f),.039f,.001f,j==0?0xff9573:0xfb3f48,5);
                }
            }
        }

        void UpdateOmens(World world,float fraction)
        {
            var s=world.Events;
            float t=(world.Now-s.started+fraction)/World.Hz;
            fault.visible=false;
            foreach(var x in dust)x.visible=false;
            foreach(var x in shards)x.visible=false;
            foreach(var x in sparksOfDawn)x.visible=false;
            foreach(var x in moonFire)x.visible=false;
            if(world.Here==EventKind.Quake || world.Storming)
            {
                bool quake=!world.Storming;
                float impact=t-(quake?3:10);
                if(quake && t>.8f)
                {
                    fault.visible=true;fault.position=P(s.centre,.084f);
                    fault.scale=Math.Min(1,(t-.8f)*.59f)*(.47f+.24f*s.grade);
                }
                if(impact>12 || !quake && impact<0)return;
                for(int i=0;i<dust.Length;i++)
                {
                    var offset=Rad(i*2.4f);
                    V start=P(s.centre)+offset*(.17f*s.grade*(i%7+1));
                    if(impact>=0 && world.Data.works.Count!=0)
                    {
                        int id=world.Data.works[i%world.Data.works.Count].site;
                        var house=Town.Houses[id];
                        start=P(house.x,0,house.z)+offset*.97f;
                    }
                    var puff=dust[i];var shard=shards[i];
                    float h=(Math.Max(0,impact)*.28f+t*.045f+.31415f*i)%1;
                    puff.visible=impact>=0 && quake;
                    puff.scale=Sin(h*Tau*.5f)*(1-Math.Max(0,impact)/12)*1.39f;
                    puff.position=start+offset*h+P(h*.62f,.29f+h*2.54f,0);
                    float a=(t*1.14f+i*.33f)%1;
                    shard.visible=impact<3.74f && i<9*s.grade;
                    shard.scale=impact<0?.57f:1;
                    shard.position=start+offset*(a*.7f)+Y(.01f+a*(1-a)*(impact<0?1.49f:5.52f));
                    shard.rotation=Rotation(51*i+490*a,300*a,45*i);
                }
            }
            else if(world.Here==EventKind.Legend)
            {
                var chosen=world.PersonAt(s.anchor);
                if(chosen==null || !chosen.Alive || t>25)return;
                var source=Indoors.Carried(world,chosen,out var adult)?adult:chosen;
                var pos=layout.Root(source)+P(source.Velocity)*(fraction/World.Hz);
                for(int j=0;j<sparksOfDawn.Length;j++)
                {
                    var star=sparksOfDawn[j];star.visible=true;
                    float u=(t*.52f+j*.573f)%1;
                    star.position=pos+Rad(j*1.58f+t*1.2f)*(.42f+u*.37f)+Y(u*(chosen.Infant?1.76f:2.61f)+.04f);
                    star.scale=Sin(u*Tau*.5f)*Math.Min(1,25-t);
                }
            }
            else if(world.Crimson)
            {
                int j=0;
                foreach(var p in world.Living)
                {
                    if(p.species!=Species.Demon || p.inside>=0 || !p.Alive)continue;
                    var pos=Indoors.Root(p)+P(p.Velocity)*(fraction/World.Hz);
                    for(int i=0;i<2;i++)
                    {
                        var flame=moonFire[j];
                        float u=(t*.39f+j*.59f)%1;
                        flame.visible=true;flame.position=pos+Y(u*1.74f+.04f);
                        flame.rotation=Rotation(j*46+t*62);
                        flame.scale=Sin(u*Tau*.5f);
                        if(++j>=moonFire.Length)return;
                    }
                }
            }
        }
    }
}
