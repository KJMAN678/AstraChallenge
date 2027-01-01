using System;
using System.Collections.Generic;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public struct UIItem
    {
        public int kind, rgb, size, align;
        public float alpha, x, y, w, h, radius;
        public string text;
    }
    public sealed partial class Game
    {
        public readonly Lens Camera=new Lens();
        public readonly List<Piece> Drawables=new List<Piece>();
        public readonly List<UIItem> Hud=new List<UIItem>();
        public readonly Playback clock=new Playback();
        public World World {get; private set;}
        public int generation {get;private set;}
        public float Seconds => (float)World.Now/Lune.World.Hz;
        public float Daylight,Amber,Wet;
        public float SkyEffect=>World.Crimson?1:World.Storming?-1:0;
        public V Sun;
        Village town;
        readonly Sparks flashes;
        Spot? look=null;
        bool followHeir;
        public Game(Scenario scene,string preferencesDirectory=null)
        {
            flashes=new Sparks(VisibleWalker);
            ReadRoofSetting(preferencesDirectory);
            SetWorld(Lune.World.NewStory(scene));
        }
        public void SetWorld(World world)
        {
            bool enabled=!InTrial && World?.Oracle!=null;
            if(World!=null && World!=world && World!=suspended?.world)World.UseOracle(null);
            if(town==null || town.Region!=world.Region)town=new Village(world.Region);
            World=world;generation++;flashes.Reset();
            if(enabled)EnableLocal(true);
            Drawables.Clear();Drawables.AddRange(town.pieces);Drawables.AddRange(flashes.pieces);
            town.layout.Arrange(World);
            ResetView();
            followHeir=false;
            if(World.Now==0 && World.Data.scene==Scenario.Council){ViewCourt(16);Select(World.Court.royal.speaker);}
            if(World.Now==0 && World.Data.scene==Scenario.Hatchling){ViewCourt(17);Select(World.Court.keeper);}
            if(World.Data.scene==Scenario.Legacy && World.Now==0 && World.King!=null)
            {
                if(RoofsVisible)ViewCourt(1);
                else
                {
                    Camera.focus=P(CastlePlan.Royal.throne+new Spot(-.18f,-1.08f),1.12f);
                    Camera.height=4.98f;
                }
                Select(World.King.id);followHeir=true;
            }
            if(World.Data.scene==Scenario.Sparring && World.Now==0)
            {
                Camera.focus=FollowPoint(World.Hero);Camera.height=3.53f;
            }
            if(World.Data.scene==Scenario.Juggling && World.Now==0)
            {
                Camera.focus=FollowPoint(World.PersonAt(6));Camera.height=3.68f;
            }
            if(World.Data.scene==Scenario.Hearth && World.Now==0)
            {
                Camera.focus=P(-1.52f,.83f,-1.24f);Camera.height=3.65f;
            }
            if(World.Data.scene==Scenario.Chapel && World.Now==0)
            {
                Camera.height=5.6f;Camera.focus=FollowPoint(World.Hero);
            }
            if(World.Data.scene==Scenario.Succession && World.Now==0)
            {
                Camera.focus=P(Town.Arena,1.61f);Camera.height=9.57f;
            }
        }
        partial void ResetView();
        partial void Animate(float dt);
        partial void React(int kind,float x,float y,float delta,int key);
        partial void Layout(float dt,int width,int height);
        partial void PreviewUI(string camera,string mode,int w,int h);
        public void Input(int kind,float x,float y,float delta,int key)
        {
            React(kind,x,y,delta,key);
        }
        public void StartPreview(double seconds,string camera,string mode,int w,int h)
        {
            if(mode=="rooms" || mode=="rooms-panel")
            {
                RoofsVisible=false;
                if(mode=="rooms-panel")mode="panel";
            }
            // A capture can jump past an entire conversation without rendering a frame.
            // Let the usual HUD logic pick the current thought once the clock has advanced.
            if(camera!=null && camera.StartsWith("event-") && int.TryParse(camera.Substring(6),out int choice))
                TryEvent((EventKind)(choice/10),choice%10);
            long start=World.Now;
            clock.Advance(World,seconds);
            if(!string.IsNullOrEmpty(camera) && camera!="opening")followHeir=false;
            if(World.Now>start)bubbleTime=Math.Max(0,bubbleTime-(World.Now-start)/(float)Lune.World.Hz);
            if(camera=="square"){Camera.height=5.7f;Camera.focus=P(-1.27f,.80f,.86f);}
            if(camera=="bridge"){Camera.height=6.59f;Camera.focus=P(6.57f,.61f,1.69f);}
            if(camera=="landmark"){Camera.height=10.6f;Camera.focus=P(.45f,2.17f,4.26f);}
            if(camera=="quay"){Camera.height=9.84f;Camera.focus=P(6.76f,1.01f,5.91f);}
            if(camera=="wide"){Camera.height=16.5f;Camera.focus=P(.1f,1.92f,.56f);}
            if(camera=="inn"){Camera.height=5.05f;Camera.focus=P(-4.32f,.62f,5.65f);}
            if(camera=="home"){Camera.height=4.52f;Camera.focus=P(13.58f,.67f,11.34f);}
            if(camera=="shop"){Camera.height=3.7f;Camera.focus=P(-3.41f,1.07f,1.379f);}
            if(camera=="damage"){Camera.height=9.64f;Camera.focus=P(-6.62f,.74f,1.86f);}
            if(camera=="yard")ViewYard();
            if(camera=="palace")ViewCourt(1);
            if(camera=="fort")ViewCourt(3);
            if(camera=="council")ViewCourt(16);
            if(camera=="hatch")ViewCourt(17);
            if(camera=="warchamber")ViewCourt(18);
            if(camera=="forge"){Camera.height=5.3f;Camera.focus=P(Town.At(Place.Forge),.91f);}
            if(camera=="castle"){Camera.height=19.5f;Camera.focus=P(Town.At(Place.Castle),6.83f);}
            if(camera=="church"){Camera.height=11;Camera.focus=P(Town.At(Place.Church),2);}
            if(camera=="sky"){Camera.height=23;Camera.focus=P(-6,1.4f,-.7f);}
            if(camera=="close")Camera.height=4.71f;
            if(camera=="keep"){Camera.height=22.85f;Camera.focus=P(Town.Citadel,7.42f);}
            if(camera=="arena"){Camera.height=7.73f;Camera.focus=P(Town.Arena,1.15f);}
            if(camera=="loft"){Camera.height=6.88f;Camera.focus=P(-22.81f,2.43f,-22.82f);}
            if(camera=="estates"){Camera.height=13.52f;Camera.focus=P(-24.44f,1.71f,-21.43f);}
            if(camera=="south"){Camera.height=19.61f;Camera.focus=P(-10.35f,1.77f,-19.2f);}
            if(camera=="vault"){Camera.height=8.1f;Camera.focus=P(Town.Vault,.8f);}
            if(camera=="depths")ViewDungeon(w/(float)Math.Max(1,h));
            if(camera=="treasure")ViewTreasure();
            if(camera=="library"){Camera.height=6.25f;Camera.focus=P(37.43f,.78f,-6.08f);}
            if(camera=="grotto"){Camera.height=7.23f;Camera.focus=P(28.3f,.84f,-6.62f);}
            if(camera=="crossing"){Camera.height=6.27f;Camera.focus=P(MoonHalls.Wood,.73f,-12.5f);}
            if(camera=="hero"){Camera.height=2.82f;Camera.focus=P(World.Hero.Ground,1+Town.Height(World.Hero.Ground));}
            if(camera=="overview")Camera.ShowMap();
            Camera.Resize(w,h);
            PreviewUI(camera,mode,w,h);
        }
        public void Frame(double dt,int width,int height)
        {
            World.Watched=follow>=0?follow:selected;
            if(page!=Page.Strategy && page!=Page.Trials)clock.Advance(World,dt);
            if(page!=Page.Trials && clock.Rate>0 && World.Pending>0)World.PumpDecisions();
            if(followHeir && World.Now>=11*Lune.World.Hz && page==Page.None)
            {
                followHeir=false;
                // Keep the adopted heir in sight after they leave the throne room.
                if(follow<0 && selected==World.Court.founder && World.Data.controlled<0)
                {
                    var child=World.Data.people.Find(p=>p.AdoptedBy(selected) && p.Alive);
                    if(child!=null)Focus(child.id);
                }
            }
            Camera.Resize(width,height);
            float sunAngle=((float)World.Hour-6f)*Tau/24;
            float level=Sin(sunAngle);
            Daylight=Math.Clamp(level*4+.2f,0f,1f);
            Amber=Math.Clamp(1-level*1.83f,0f,1f);
            Wet=World.WeatherIndex==0?0:(World.WeatherIndex==1?.42f:.84f);
            Sun=V.Normalize(P(-.82f*Cos(sunAngle),Math.Max(.45f,.32f+level*1.025f),-.445f));
            town.layout.Arrange(World);
            Hud.Clear();
            Layout((float)dt,width,height);
            Animate((float)dt);
            int previous=town.pieces.Count;
            town.Update(World,Seconds,Camera,look,(float)clock.Remainder,RoofsVisible);
            for(int i=previous;i<town.pieces.Count;i++)Drawables.Add(town.pieces[i]);
            GatherLight();flashes.Tick(World,Camera,(float)clock.Remainder);
        }
    }
}
