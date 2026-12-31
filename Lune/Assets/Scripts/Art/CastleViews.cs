using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        sealed class CourtView
        {
            public CastlePlan plan;
            public Piece shell,ground,rooms,garden,table,light,courtyard;
            public readonly List<Piece> embers=new List<Piece>();
        }
        Piece obsidianGate;
        CourtView palace,fort;
        void BuildCourts()
        {
            palace=BuildCourt(CastlePlan.Royal);
            fort=BuildCourt(CastlePlan.Black);
            MakeEgg();
        }
        CourtView BuildCourt(CastlePlan a)
        {
            string prefix=a.dark?"Obsidian":"Lune";
            var v=new CourtView{
                plan=a,shell=Add(prefix+" · roof and curtain walls",Surface.House),
                ground=Add(prefix+" · galleries and yard"),rooms=Add(prefix+" · chambers"),
                garden=Add(prefix+" · households"),courtyard=Add(prefix+" · open air"),table=Add(prefix+" · council"),
                light=Add(prefix+" · candlelight",Surface.Glow)};
            var c=new Heraldry(a.dark);
            Ramparts(v,c);
            Pavement(v,c);
            Galleries(v,c);
            Bedrooms(v,c);
            CouncilTable(v,c);
            FurnishHall(v,c);
            AtHome(v,c);
            foreach(var sconce in a.sconces)LanternStand(v,P(sconce),.93f,c);
            Courtyard(v,c);
            if(a.dark)Habitats(v,c);else PalaceGarden(v,c);
            return v;
        }
        void RevealCourts(World w,Lens lens,Spot? tracked,float fraction)
        {
            var focus=new Spot(lens.focus.X,lens.focus.Z);
            void Reveal(CourtView v)
            {
                var a=v.plan;
                bool built=a.dark || w.Available((int)Place.Castle);
                bool open=built && (a.CutAway(focus,lens.height) ||
                    tracked.HasValue && a.CutAway(tracked.Value,lens.height));
                if(a.dark)obsidianGate.visible=!open;
                else
                {
                    int site=(int)Place.Castle;
                    masks[site].visible=built && !open;
                    rooms[site].visible=false;
                    if(open)
                    {
                        // Towers in the neighbouring precinct can otherwise hide the front rooms.
                        foreach(var landmark in new[]{(int)Place.Church,(int)Place.Barracks})
                            if(masks[landmark].visible && focus.z>10 && focus.z<25)masks[landmark].visible=false;
                    }
                }
                v.shell.visible=built && !open;
                v.ground.visible=v.courtyard.visible=built;
                v.garden.visible=v.rooms.visible=v.table.visible=open;
                v.light.visible=built;
                float t=(w.Now+fraction)/World.Hz;
                for(int j=0;j<v.embers.Count;j++)
                {
                    var f=v.embers[j];
                    f.visible=open;f.scale=.93f+.11f*Sin(9*t+j)+.076f*Sin(16.7f*t+j*3.7f);
                    f.rotation=Rotation(60*t,5*Sin(j+t*7),4*Sin(t*8));
                }
            }
            Reveal(palace);Reveal(fort);
            RockEgg(w,fraction);
        }
        void Ramparts(CourtView v,Heraldry c)
        {
            var a=v.plan;var b=a.bounds;var g=v.shell.mesh;
            float mid=a.gate.x,width=b.x1-b.x0,depth=b.z1-b.z0,height=a.dark?2.23f:3.04f;
            void Curtain(V root,float length,float turn,bool windows)
            {
                int mark=g.Count;
                g.Box(root+Y(height*.5f),length,height,.4f,c.rock);
                g.Box(root+Y(.32f),length+.08f,.24f,.55f,c.edge);
                g.Box(root+Y(height),length+.08f,.22f,.65f,c.edge);
                int n=(int)(length/.96f);
                for(int i=0;i<n;i++)
                {
                    var p=root+X(length*((i+.5f)/n-.5f));
                    g.Box(p+Y(height+.28f),.54f,.48f,.52f,r.Tone(c.edge));
                    if(i%3==1 && windows)Lancet(g,p+P(0,height*.58f,-.22f),.66f,c,true);
                }
                g.Spin(mark,root,Rotation(turn));
            }
            Curtain(P(mid,0,b.z1),width,180,false);
            foreach(int dir in new[]{-1,1})
            {
                float outer=mid+dir*(width*.5f-.14f);
                Curtain(P(outer,0,(b.z1+b.z0)/2),depth,-90*dir,!a.dark);
                Curtain(P(mid+dir*(width*.25f+1),0,b.z0),width*.5f-2,0,true);
                Turret(g,P(outer,0,b.z1-.32f),.96f,height+2.73f,c,true,true);
                Turret(g,P(outer,0,b.z0+.33f),.83f,height+1.75f,c,!a.dark,false);
                if(!a.dark)CourtRoof(g,P(mid+dir*6.04f,0,16.13f),12.48f,6.21f,3.26f,c,90);
            }
            CourtRoof(g,P(mid,0,b.z1-3.08f),width,6.56f,3.83f,c,0);
            if(a.dark)
            {
                CourtRoof(g,P(44.58f,0,10.44f),5.62f,2.6f,1.73f,c,0);
                CourtRoof(g,P(a.dining),5.6f,6.34f,2.56f,c,90);
                CourtRoof(g,P(CastlePlan.Kennel),4.91f,3.96f,2.14f,c,0);
            }
        }
        void CourtRoof(Geo g,V p,float width,float depth,float height,Heraldry c,float yaw)
        {
            int start=g.Count;
            g.Box(p+Y(height*.5f),width-.08f,height,depth-.12f,c.rock);
            for(float x=-width*.5f+1.17f;x<width*.5f-.35f;x+=2.18f)
                Lancet(g,p+P(x,height*.56f,-depth*.5f+.033f),.87f,c,true);
            g.Box(p+Y(height),width+.28f,.24f,depth+.23f,c.edge);
            for(int i=0;i<10;i++)
                g.Box(p+Y(height+.2f*i+.21f),width+.34f-i*.091f,.237f,depth*(1-i*.098f)+.3f,r.Tone(c.tile,.115f));
            g.Box(p+Y(height+2.19f),width-.52f,.14f,.34f,brass);
            g.Spin(start,p,Rotation(yaw));
        }
        void Pavement(CourtView v,Heraldry c)
        {
            var a=v.plan;var b=a.bounds;var floor=v.ground.mesh;
            float w=b.x1-b.x0,d=b.z1-b.z0,mid=a.gate.x,back=a.dark?24.4f:22.08f;
            floor.Box(P(mid,-.118f,(b.z0+b.z1)*.5f),w,.21f,d,c.dark);
            int nx=a.dark?25:29,nz=a.dark?35:29;
            float dx=w/nx,dz=d/nz;
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
            {
                float x=b.x0+dx*(i+.5f),z=b.z0+dz*(j+.5f);
                bool outer=z<back && (a.dark || Math.Abs(x-mid)<3.04f);
                int color=outer?(a.dark?0x655763:0x978a73):(a.dark?0x544351:0xb09879);
                if(outer && a.dark && Math.Abs(x-mid)>2.2f)color=i<nx/2?0x795a4c:0x5a4b48;
                if(!outer && (i%2)==(j%2))color=Shade(color,.913f);
                var p=P(x,-.003f,z);
                float kx=(dx-.014f)*.5f,kz=(dz-.014f)*.5f;
                floor.Face(p+P(-kx,0,-kz),p+P(-kx,0,kz),p+P(kx,0,kz),p+P(kx,0,-kz),r.Tone(color,.095f));
            }
            var g=v.rooms.mesh;
            foreach(int side in new[]{-1,1})
            {
                float x=mid+side*(w*.5f-.07f);
                g.Box(P(x,.22f,b.z0+d*.5f),.26f,.48f,d,c.rock);
                g.Box(P(x,.47f,b.z0+d*.5f),.32f,.096f,d,c.edge);
                float span=w*.5f-1.14f;
                var root=P(mid+side*(1.14f+span*.5f),.16f,b.z0);
                g.Box(root,span,.36f,.24f,c.rock);
                g.Box(root+Y(.194f),span,.079f,.31f,c.edge);
            }
            foreach(var f in a.walls)
            {
                float sx=f.x1-f.x0,sz=f.z1-f.z0;
                var root=P((f.x1+f.x0)*.5f,0,(f.z0+f.z1)*.5f);
                float h=sz>sx?.78f:.41f;
                g.Box(root+Y(h*.5f),sx,h,sz,c.rock);
                g.Box(root+Y(h),sx+.085f,.103f,sz+.085f,c.edge);
                g.Box(root+Y(.095f),sx+.055f,.19f,sz+.055f,c.dark);
                foreach(int side in new[]{-1,1})
                {
                    var post=root+(sx>sz?X((sx-.18f)*.5f):Z((sz-.18f)*.5f))*side;
                    g.Box(post+Y(h*.65f),.249f,h*1.3f,.249f,c.edge);
                    g.Box(post+Y(h*1.3f),.297f,.093f,.297f,brass);
                }
            }
        }
        void Galleries(CourtView v,Heraldry c)
        {
            var a=v.plan;var g=v.rooms.mesh;
            var b=a.bounds;float x=a.gate.x,z=b.z1,w=b.x1-b.x0;
            int count=(int)(w/.88f);
            g.Box(P(x,1.69f,z-.019f),w,3.4f,.29f,c.dark);
            for(int row=0;row<10;row++)
            for(int i=0;i<count+row%2;i++)
            {
                float lo=Math.Max(0,(i-.5f*(row%2))*w/count);
                float hi=Math.Min(w,(i+1-.5f*(row%2))*w/count);
                var p=P(x+(lo+hi-w)*.5f,row*.342f+.17f,z-.121f);
                g.Box(p,hi-lo-.019f,.333f,.147f,r.Tone(c.rock,.09f));
            }
            foreach(float y in new[]{.123f,.883f,2.97f,3.33f})
                g.Box(P(x,y,z-.113f),w,.147f,.357f,y>2?c.dark:c.edge);
            for(int side=-1;side<=1;side++)
            {
                float loc=x+side*(a.dark?5.22f:6.04f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var post=P(loc+sign*(a.dark?2.48f:2.88f),0,z-.304f);
                    g.Pole(post,post+Y(3.37f),.212f,.174f,c.edge,8);
                    foreach(float level in new[]{.32f,2.82f,3.16f})
                        g.Pole(post+Y(level),post+Y(level+.133f),.235f,.262f,c.dark,8);
                    Lancet(g,P(loc+sign*1.51f,1.9f,z-.216f),1.31f,c,true);
                    LanternStand(v,P(loc+sign*2.13f,.04f,z-.59f),.91f,c);
                }
                Banner(g,P(loc,3.02f,z-.272f),1.238f,c.cloth);
            }
        }
        void LanternStand(CourtView v,V p,float k,Heraldry c)
        {
            var g=v.rooms.mesh;
            g.Pole(p,p+Y(.15f*k),.239f*k,.113f*k,c.dark);
            g.Pole(p,p+Y(1.37f*k),.07f*k,.042f*k,brass);
            g.Pole(p+Y(1.23f*k),p+Y(1.44f*k),.077f*k,.196f*k,c.dark,10);
            g.Pole(p+Y(1.418f*k),p+Y(1.465f*k),.203f*k,.199f*k,Gold,10);
            var fire=Add("Amber · oil flame",Surface.Glow);
            fire.position=p+Y(1.47f*k);
            fire.mesh.Pole(V.Zero,Y(.26f*k)+X(.04f),.098f*k,.007f,0xffb043,6);
            fire.mesh.Ball(Y(.06f*k),.077f,.091f,.077f,0xffdf94,6,3);
            v.embers.Add(fire);
        }
    }
}
