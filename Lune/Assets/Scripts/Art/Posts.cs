using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        const int Shreds=14;
        readonly Piece[] spares=new Piece[Town.Posts];
        readonly Piece[] posts=new Piece[Town.Posts];
        readonly Piece[,] straw=new Piece[Town.Posts,Shreds];
        readonly float[] normals=new float[Town.Posts];
        // One sword per post. The rack reflects the active drills themselves:
        // it contains no inventory to copy into a save, shop or adventuring party.
        void AddRack(Geo g)
        {
            V basePoint=P(Town.BladeRack);
            for(int i=-1;i<=1;i+=2)
            {
                V upright=basePoint+X(i*1.076f);
                g.Box(upright+Y(.041f),.186f,.127f,.645f,Oak);
                g.Box(upright+Y(.683f),.119f,1.28f,.119f,Cedar);
                g.Box(upright+Y(1.294f),.135f,.066f,.136f,LeatherBand);
                g.Box(upright+Y(1.333f),.119f,.021f,.119f,Gold);
                g.Beam(upright+Y(.423f),upright+P(0,.073f,-.274f),.075f,.075f,Oak);
            }
            g.Box(basePoint+Y(.29f),2.23f,.136f,.109f,Oak);
            g.Box(basePoint+Y(1.186f),2.32f,.135f,.103f,Oak);
            for(int j=0;j<Town.Posts;j++)
            {
                V slot=basePoint+X((j-1)*.658f);
                for(int side=-1;side<=1;side+=2)
                {
                    var peg=slot+P(side*.143f,1.245f,0);
                    g.Box(peg-Z(.091f),.042f,.053f,.19f,LeatherBand);
                    g.Box(peg+P(0,.01f,-.185f),.047f,.077f,.021f,Gold);
                }
                var sword=spares[j]=Add("Stored greatsword");
                TrainingBlade.Build(sword.mesh);
                sword.position=slot+P(0,1.414f,-.119f);
                sword.rotation=Rotation(0,4);
            }
        }
        void AddPracticePosts(Geo ground)
        {
            AddRack(ground);
            var seed=new Seed(7491);
            for(int j=0;j<Town.Posts;j++)
            {
                V basePoint=P(Town.StrawPost(j));
                Spot to=Town.Mark(j)-Town.StrawPost(j);
                normals[j]=(float)Math.Atan2(to.x,to.z)/Deg;
                var post=posts[j]=Add("Willow and straw");
                post.position=basePoint;
                post.rotation=Rotation(normals[j]);
                ground.Pole(basePoint-Y(.052f),basePoint+Y(.092f),.18f,.15f,Oak);
                ground.Pole(basePoint+Y(.046f),basePoint+Y(.084f),.167f,.168f,LeatherBand);
                var g=post.mesh;
                g.Pole(Y(.046f),Y(1.73f),.082f,.051f,Oak);
                g.Box(P(-.045f,1.295f,-.14f),1.21f,.093f,.109f,Cedar,-62);
                g.Pole(Y(.655f),Y(1.405f),.174f,.232f,0xc1843a,14);
                g.Ball(Y(1.592f),.186f,.199f,.177f,0xe8a848,11,5);
                for(int k=0;k<42;k++)
                {
                    V r=Rad(k*Tau/42);
                    g.Pole(Y(seed.Range(.57f,.694f))+r*.175f,Y(seed.Range(1.36f,1.445f))+r*.222f,
                        .0205f,.0198f,seed.Tone(0xd49442,.215f),5);
                }
                for(int k=0;k<3;k++)
                {
                    float h=.747f+.279f*k,rad=.207f+.0215f*k;
                    g.Pole(Y(h),Y(h+.058f),rad,rad+.004f,LeatherBand,14);
                    g.Pole(Y(h+.008f),Y(h+.017f),rad+.003f,rad+.004f,Cedar,14);
                }
                g.Pole(Y(1.422f),Y(1.463f),.119f,.107f,LeatherBand);
                for(int i=0;i<Shreds;i++)
                {
                    var reed=straw[j,i]=Add("Flying straw");
                    reed.visible=false;reed.casts=false;
                    float h=seed.Range(.033f,.077f);
                    reed.mesh.Pole(-Y(h),Y(h),.014f,.007f,seed.Tone(0xeeb44f,.18f),4);
                }
            }
        }

        void MovePosts(World world,float fraction)
        {
            for(int j=0;j<Town.Posts;j++)
            {
                spares[j].visible=true;
                posts[j].rotation=Rotation(normals[j]);
                for(int i=0;i<Shreds;i++)straw[j,i].visible=false;
            }
            var actors=world.Living;
            for(int n=0;n<actors.Count;n++)
            {
                var p=actors[n];
                int j=Town.Practising(p);
                if(j<0)continue;
                spares[j].visible=false;
                var drill=new Drill(world,p,fraction);
                float t=drill.fromHit;
                if(t<0 || t>=1.4f)continue;
                float give=Drill.Kick(t);
                float across=Sin(drill.Slash);
                Q facing=Rotation(normals[j]);
                posts[j].rotation=facing*Rotation(-.71f*give*across,-give,-.49f*give*across);
                if(t>.83f)continue;
                V centre=posts[j].position+V.Transform(P(drill.crown?-.025f:-.213f,drill.ImpactY(p.Stature),drill.crown?.111f:.028f),facing);
                for(int i=0;i<Shreds;i++)
                {
                    float dt=t-(i%3)*.0105f;
                    if(dt<0)continue;
                    float k=drill.sequence*7+i*3.83f;
                    var part=straw[j,i];
                    var v=P(.83f*across+Sin(k)*1.82f,1.03f+Cos(k*1.81f)*1.76f,.90f+1.17f*Cos(k*1.4f));
                    part.position=centre+V.Transform(v*dt+P(Sin(k)*.062f,.115f*Cos(k)-4.905f*dt*dt,0),facing);
                    part.rotation=facing*Rotation(96*k,dt*(295+274*Cos(k)),k*49+dt*612);
                    part.scale=Math.Clamp((.806f-dt)*4.25f,0,1);
                    part.visible=part.scale>0 && part.position.Y>.034f;
                }
            }
        }
    }
}
