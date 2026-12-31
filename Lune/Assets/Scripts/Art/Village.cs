using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village : Model
    {
        const int Pine=0x445828, Moss=0x73903b, Sap=0x98af42, Gold=0xe0a449, brass=0xbf8038,
            Planks=0x995631, Cedar=0x613626, Oak=0x73422c, Dark=0x3f2821,
            Slate=0x677986, Metal=0x4f5252, Pearl=0xffe9be, Plaster=0xe1c69b, Stone=0xad9a84,
            Clay=0xbd5c34, Brick=0x95432c, Oxblood=0x922927, Ivory=0xffe6b1, Shadow=0x33292b;
        readonly Seed r;
        public readonly int Region;
        public readonly bool HasCourts;
        readonly Landmark identity;
        readonly Palette palette;
        Geo terrain, leaves, glow, water, streams, detail;
        public readonly List<Piece> masks=new List<Piece>();
        readonly List<Piece> glints=new List<Piece>();
        Piece rack, bell, awning;
        public Village(int region=0,bool courts=false)
        {
            Region=region;HasCourts=courts && region==0;identity=World.Signature(region);
            r=new Seed(37373+region*44711);palette=new Palette(region);
            terrain=Add("Riverside").mesh;
            leaves=Add("Leaves",Surface.Canopy).mesh;
            glow=Add("Lanterns",Surface.Glow).mesh;
            water=Add("River",Surface.Water).mesh;
            streams=Add("Cascade",Surface.Stream).mesh;
            detail=Add("Furnishings").mesh;
            LayGround(); RiverBridge();
            for(int i=0;i<Town.OriginalBuildings;i++)HouseRow(Town.Houses[i]);
            Market();
            Spring();
            Foliage();
            Outskirts();
            for(int i=0;i<Town.OriginalBuildings;i++)Room(Town.Houses[i]);
            District();
            Weather();
            Frontier();
            BuildRuins();
            BuildExtension();
            FurnishDistrict();
            FurnishLofts();
            if(HasCourts)BuildCourts();
        }

        public void Update(World world,float seconds,Lens lens,Spot? tracked,float fraction=0)
        {
            MovePosts(world,fraction);
            AnimateDistrict(seconds);
            RevealBattles(world,lens,tracked);
            UpdateFrontier(world,lens,tracked,seconds);
            Clouds(world,seconds,lens);
            awning.visible=!world.Destroyed((int)Place.Weapon);
            if(rack!=null)rack.visible=awning.visible && world.Data.shop.swords>0;
            if(bell!=null)bell.visible=!world.Destroyed((int)Place.Tower);
            ShowWork(world,seconds);
            if(bell!=null)bell.rotation=Rotation(0,0,Sin(seconds*4.4f)*3);
            for(int i=0;i<glints.Count;i++)
            {
                float h=(seconds*.87f+i*.7234f)%1, a=i*1.39f+seconds*.05f;
                glints[i].position=P(Town.Fountain,.45f+1.8f*h*(1-h))+Rad(a)*(.28f+.51f*h);
                glints[i].scale=.5f+Sin(i*1.6f+seconds*3)*.25f;
            }
            for(int i=0;i<masks.Count;i++)
            {
                var m=masks[i];
                m.visible=world.Available(i);rooms[i].visible=false;
                if(!m.visible)continue;
                if(ConcealsFight(i)){m.visible=false;continue;}
                if(!tracked.HasValue)continue;
                Spot t=tracked.Value;var h=Town.Houses[i];
                V f=Lens.Forward;
                // Project from the ankle towards the camera, testing against the building's footprint.
                var ray=t-new Spot(f.X,f.Z)*((h.wall+2.7f)/(-f.Y));
                var broader=new Footprint(h.Bounds.x0-.44f,h.Bounds.x1+.44f,h.Bounds.z0-.35f,h.Bounds.z1+.35f);
                m.visible=t.z<h.Bounds.z0 || !broader.Intersects(t,ray);
                rooms[i].visible=!m.visible && h.Bounds.Contains(t);
            }
            foreach(int site in Town.Homes)if(loftWindows[site]!=null)
                loftWindows[site].visible=masks[site].visible && world.HasLoft(site);
            if(forgeEmbers!=null)forgeEmbers.visible=masks[(int)Place.Forge].visible;
            UpdateLandmarks(world,seconds);
            if(HasCourts)RevealCourts(world,lens,tracked,fraction);
        }
        void ShadowRing(V p,float x,float z)
        {
            var g=shade??(shade=Add("Occlusion",Surface.Shade).mesh);
            for(int i=0;i<12;i++)
            {
                int first=g.Count;
                V a=Rad(i*Tau/12), b=Rad((i+1)*Tau/12);
                g.Tri(p,p+P(a.X*x,0,a.Z*z),p+P(b.X*x,0,b.Z*z),0xc8c8c8);
                if(g.Count-first==3) {g.colors[first+1]=0;g.colors[first+2]=0;}
            }
        }
        Geo shade;
        static void Paver(Geo g,V p,float sx,float sz,float bevel,int c,float yaw,float baseY)
        {
            int n=g.Count;
            float x=sx*.5f,z=sz*.5f,b=bevel;
            var v=new [] {P(-x,0,-z+b),P(-x,0,z-b),P(-x+b,0,z),P(x-b,0,z),
                           P(x,0,z-b),P(x,0,-z+b),P(x-b,0,-z),P(-x+b,0,-z)};
            int lower=Shade(c,.65f);
            for(int j=0;j<8;j++)
            {
                V a=v[j],d=v[(j+1)%8],l=p+a*1.04f+Y(baseY-p.Y),h=p+d*1.04f+Y(baseY-p.Y);
                g.Tri(p,p+a,p+d,c);
                g.Face(p+d,p+a,l,h,Shade(c,.90f),lower);
            }
            if(yaw!=0)g.Spin(n,p,Rotation(yaw));
        }

        void LayGround()
        {
            // Wide turf banks and a gently irregular apron of individually bevelled limestone setts.
            terrain.Box(P((-65+Town.NearBank)*.5f,-.84f,6),65+Town.NearBank,1.56f,110,0x859044);
            terrain.Box(P((105+Town.FarBank)*.5f,-.84f,6),105-Town.FarBank,1.56f,110,0x789341);
            var road=Add("Flagstones").mesh;
            for(int row=-24;row<37;row++)
            {
                float z=row*.362f;
                float x=-13+r.Range(-.28f,.16f);
                while(x<Town.NearBank-.25f)
                {
                    float w=r.Range(.377f,.771f);
                    float mid=x+w*.5f;
                    x+=w;
                    float distance=(float)Math.Sqrt(mid*mid+1.25f*(z+.1f)*(z+.1f));
                    bool lane=(Math.Abs(z-Town.BridgeZ)<1.13f || Math.Abs(mid+2.2f)<1.12f || Math.Abs(mid)<.97f && z<0);
                    if((!lane && distance>r.Range(5.15f,6.09f)) || x>Town.NearBank+.06f)continue;
                    if(Math.Abs(mid)<4.1f && z>5.1f && !lane)continue;
                    int col=r.Next(5) switch{0=>0xb8a58e,1=>0xbaab9d,2=>0xb29e87,3=>0xaa9885,_=>0xb7a08a};
                    float h=r.Range(-.011f,.007f);
                    Paver(road,P(mid,h,z),w-.028f,.336f,.041f,r.Tone(col,.076f),r.Range(-1.5f,1.5f),-.052f);
                }
            }
            terrain.Box(P(-1.45f,-.082f,.47f),13.47f,.098f,8.18f,0x7b6a55);
            terrain.Box(P(-1.48f,-.083f,-2.5f),5,.098f,13,0x947653);
            terrain.Box(P(-1.48f,-.085f,3.54f),8.5f,.095f,3.35f,0x806852);
            V fp=P(Town.Fountain);
            for(int ring=0;ring<=2;ring++)
            for(int j=0;j<20;j++)
            {
                float angle=Tau*j/20;
                road.Box(fp+Rad(angle)*(1.02f+ring*.185f)+Y(.028f),.314f+ring*.056f,.058f,.17f,
                          r.Tone(ring==1?0x867769:0xd0b790),angle/Deg);
            }
            terrain.Box(P(20.6f,-.079f,1.45f),20,.103f,2.5f,0xbe975c);
            for(int j=0;j<320;j++)
            {
                bool east=j<160;
                var p=P(east?r.Range(10.76f,27):r.Range(-14,5.1f),-.038f,east?r.Range(.18f,2.75f):r.Range(-10,10));
                terrain.Ball(p,r.Range(.04f,.28f),r.Range(.031f,.064f),r.Range(.045f,.21f),
                    r.Tone(east?0xc39b69:0xb39d7b,.15f),5,2);
            }
        }
        void RiverBridge()
        {
            const float mid=8f, z=Town.BridgeZ;
            for(int i=0;i<64;i++)
            {
                float a=-27+i;
                for(int j=0;j<5;j++)
                {
                    float x=5.25f+j*1.1f;
                    water.Face(P(x,-.49f,a),P(x,-.49f,a+1),P(x+1.1f,-.49f,a+1),P(x+1.1f,-.49f,a),r.Tone(palette.river,.034f));
                }
                foreach(int dir in new [] {-1,1})
                {
                    float x=mid+dir*2.69f;
                    terrain.Box(P(x,-.30f,a),.38f,.58f,.979f,r.Tone(Stone,.17f),r.Range(-4,4));
                    terrain.Box(P(x,-.012f,a),.44f,.10f,.96f,r.Tone(0xc2b29d),r.Range(-3,3));
                    if(r.Next(3)==0)terrain.Ball(P(x-dir*.31f,-.46f,a),.39f,r.Range(.16f,.48f),.37f,r.Tone(0x89877a),7,3);
                }
            }
            var bridge=Add("The eastern bridge").mesh;
            for(int j=0;j<18;j++)
            {
                float x=Town.NearBank+(j+.5f)*5.2f/18;
                float y=Town.Height(new Spot(x,z));
                float roll=(float)Math.Atan(.56f*4/5.2f*(1-(x-Town.NearBank)/2.6f))/Deg;
                bridge.Box(P(x,y-.104f,z),.325f,.18f,2.45f,Stone,0,0,roll);
                for(int i=-2;i<=2;i++)
                    bridge.Box(P(x,y-.03f,z+i*.407f),.283f/Cos(roll*Deg),.067f,.394f,r.Tone(0xc0ac94,.12f),0,0,roll);
                foreach(int side in new[]{-1,1})
                {
                    float zz=z+side*1.135f;
                    var p=P(x,y,zz);
                    bridge.Box(p-Y(.20f),.306f,.38f,.32f,r.Tone(0x938574),0,0,roll);
                    bridge.Box(p+Y(.153f),.292f,.331f,.23f,r.Tone(0xb1a48e),0,0,roll);
                    bridge.Box(p+Y(.353f),.299f,.124f,.31f,r.Tone(0xdbc4a7),0,0,roll);
                }
            }
            foreach(int side in new[]{-1,1})
            foreach(int dir in new[]{-1,1})
            {
                var p=P(mid+dir*2.49f,.125f,z+side*1.155f);
                bridge.Box(p,.438f,1.15f,.4f,Stone);
                bridge.Box(p+Y(.573f),.50f,.13f,.47f,0xdbc4a7);
                if((dir==1&&side==1)||(dir==-1&&side==1))
                    Lantern(bridge,p+Y(.79f),.92f);
            }
        }
    }
}
