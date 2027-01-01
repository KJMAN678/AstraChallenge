using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Art;
using Lune.Play;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

static partial class Program
{
    static void RoofChecks()
    {
        string folder=Path.Combine(Path.GetTempPath(),"Lune.Roofs."+Guid.NewGuid().ToString("N"));
        try
        {
            var disk=new Archive(Path.Combine(folder,"saves"));
            var game=new Game(Scenario.Morning,folder){Saves=disk};
            int w=1280,h=800;
            void Frame(double seconds=0)=>game.Frame(seconds,w,h);
            void Key(char key){game.Input(5,0,0,0,key);Frame();}
            bool Seen(string name)=>game.Drawables.Any(p=>p.visible && p.mesh.label==name);
            void Inspect(bool up)
            {
                Check(game.RoofsVisible==up,"chosen roof mode");
                for(int i=0;i<Town.Houses.Length;i++)
                {
                    string name=Town.Houses[i].name;
                    bool built=game.World.Available(i);
                    Check(Seen(name)==(up && built),name+" exterior");
                    bool palace=i==(int)Place.Castle && game.World.IsRealm;
                    Check(Seen(name+"・室内")==(!up && built && !palace),name+" interior");
                }
                if(game.World.IsRealm)foreach(string castle in new[]{"Lune","Obsidian"})
                {
                    bool intact=castle=="Obsidian" || game.World.Available((int)Place.Castle);
                    Check(Seen(castle+" · roof and curtain walls")== (up && intact),castle+" roof");
                    foreach(string part in new[]{"chambers","council","households"})
                        Check(Seen(castle+" · "+part)==(!up && intact),castle+" "+part);
                }
                Check(Seen("Striped awning")==game.World.Available((int)Place.Weapon),"weapon awning retained");
                foreach(Place shop in new[]{Place.Bakery,Place.Armour,Place.Goods})
                {
                    string name=Town.Houses[(int)shop].name+"・売り台";
                    var stall=game.Drawables.Single(p=>p.mesh.label==name);
                    Check(stall.visible==game.World.Available((int)shop) && stall.mesh.points.Max(p=>p.Y)>2.5f,"stall and canopy "+shop);
                }
            }
            Frame();Inspect(true);
            Check(!Directory.Exists(folder),"first launch needs no preference write");
            game.Music.Enable();game.clock.Rate=0;
            var snapshot=JsonSerializer.Serialize(game.Snapshot(),Json);
            var focus=game.Camera.focus;
            foreach(var (width,height) in new[]{(1250,780),(1440,900),(1920,1080),(920,610)})
            {
                w=width;h=height;
                foreach(var (x,y) in new[]{(w/2,1),(w/2,h-1),(1,h/2),(w-1,h/2)})
                {
                    game.Input(0,x,y,0,0);Frame(.31);
                    var button=game.Hud.Single(t=>t.text=="屋根");
                    bool before=game.RoofsVisible;
                    Check(game.PanelVisible && game.Hud.Any(t=>t.text==(before?"表示中":"非表示")),"roof button state");
                    Check(button.x>=0 && button.y>=0 && button.x+button.w<=w && button.y+button.h<=h,"button in bounds");
                    float px=button.x+button.w/2,py=button.y+button.h/2;
                    game.Input(1,px,py,0,0);game.Input(2,px,py,0,0);Frame();
                    Inspect(!before);
                    Check(!game.MenuVisible && game.Camera.focus==focus && game.World.Now==0 && game.clock.Rate==0,
                        "toggle never moves the view, changes time or opens a page");
                    game.Input(0,w/2,h/2,0,0);Frame(.4);
                    Check(!game.PanelVisible,"leaving the panel hides it");
                }
            }
            w=1280;h=800;
            Check(snapshot==JsonSerializer.Serialize(game.Snapshot(),Json),"preferences are absent from the archive");
            Check(game.Save(Archive.Quick,true),"save exterior");
            var bytes=File.ReadAllBytes(disk.PathFor(Archive.Quick));
            Key('o');Inspect(false);
            Check(bytes.SequenceEqual(File.ReadAllBytes(disk.PathFor(Archive.Quick))),"roof key never rewrites the saved story");
            Check(game.Load(Archive.Quick,true),"load earlier story");Frame();Inspect(false);
            game=new Game(Scenario.Provinces,folder){Saves=disk};Frame();Inspect(false);
            Check(game.VisitRegion(1,false),"travel to another town");Frame();Inspect(false);
            Key('O');Inspect(true);
            Check(game.VisitRegion(0,false),"return to capital");Frame();Inspect(true);
            Check(game.TryEvent(EventKind.Storm,1),"start isolated event");Frame();Inspect(true);
            Key('o');game.EndTrial();Frame();Inspect(false);
            game=new Game(Scenario.Council,folder);Frame();Inspect(false);
            Key('o');Inspect(true);
            Check(new Game(Scenario.Legacy,folder).RoofsVisible,"restore on after restart");
            Check(new Game(Scenario.Morning).RoofsVisible,"diagnostics never read player settings");
            File.WriteAllText(Path.Combine(folder,"roofs.txt"),"bad value");
            game=new Game(Scenario.Kingdom,folder);Frame();Inspect(true);
            game.Focus(game.World.King.id,true);Frame();Inspect(true);
            game.Input(4,640,400,-100,0);Frame();Inspect(true);
            Check(game.Camera.Overview,"overview reached");
            Key('o');game.Input(4,640,400,100,0);Frame();Inspect(false);
            Check(game.Following==game.World.King.id && game.Camera.height==2.2f,"tracking survives the switch");
            var world=game.World;
            Check(world.Destroy((int)Place.Weapon,world.Ruler),"destroy the weapon shop");
            Frame();Inspect(false);Key('o');Inspect(true);
            Check(world.Destroy((int)Place.Castle,world.Ruler),"destroy the royal palace");
            Frame();Inspect(true);Key('o');Inspect(false);
            Check(world.RestoreBuilding((int)Place.Castle,world.PersonAt(3)),"restore the royal palace");
            Frame();Inspect(false);Key('o');Inspect(true);
            world.Data.newHomes=1;
            world.Data.lofts|=1UL<<Town.OriginalBuildings;
            string loft="Attic • "+Town.Houses[Town.OriginalBuildings].name;
            Frame();Inspect(true);Check(Seen(loft),"newly built attic");
            Key('o');Inspect(false);Check(!Seen(loft),"loft hidden with roof");
            var clash=world.BeginEncounter(new[]{0},new[]{2});
            Check(clash!=null,"start battle under manual roof control");
            game.Focus(0,true);Frame();Inspect(false);Key('o');Inspect(true);
            Check(!clash.ended && game.Following==0,"combat and follow don't override the roof choice");
            foreach(var story in new[]{Scenario.Council,Scenario.Hatchling,Scenario.Legacy})
            {
                game=new Game(story);Frame();
                bool dark=story==Scenario.Hatchling;
                Check(game.RoofsVisible && game.Camera.height>20 && game.Hud.Any(c=>c.text?.Contains("屋根")??false),
                    story+" starts with an exterior and a roof hint");
                var place=dark?CastlePlan.Black:CastlePlan.Royal;
                var ruler=dark?game.World.Ruler:game.World.King;
                Check(game.World.Possess(ruler.id),"commanding "+story);
                var uv=game.Camera.Project(P(place.table,.93f));
                game.Input(0,uv.X*w,uv.Y*h,0,0);Frame();
                Check(!game.Hud.Any(c=>c.text=="軍議卓を開く"),"no table through the roof");
                var before=game.Camera.focus;float height=game.Camera.height;
                Key('o');
                Check(before==game.Camera.focus && height==game.Camera.height && game.Hud.Any(c=>c.text=="軍議卓を開く"),
                    "a visible table is available without another zoom");
                game.Input(1,uv.X*w,uv.Y*h,0,0);game.Input(2,uv.X*w,uv.Y*h,0,0);Frame();
                Check(game.MenuVisible && game.Hud.Any(c=>c.text=="配給のみ"),"open the table from the same view");
                game.SetWorld(World.NewStory(story));Frame();
                Check(!game.RoofsVisible && game.Camera.height<5,"open-roof story retains the original close-up");
            }
            Console.WriteLine("Roofs • four edges, keyboard, both castles, preferences, save, trial, travel, battle and rebuilding passed");
        }
        finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
        RoomChecks();
    }

    static void RoomChecks()
    {
        const int w=1440,h=900;
        var game=new Game(Scenario.Kingdom);
        void Draw()=>game.Frame(0,w,h);
        void Key(int key){game.Input(5,0,0,0,key);Draw();}
        void Room(string camera,int time,int site,int count,int beds)
        {
            game.StartPreview(time-game.World.Now/(double)World.Hz,camera,"none",w,h);
            Draw();
            var world=game.World;
            var guests=world.Living.Where(p=>p.inside==site).ToList();
            Check(guests.Count==count,"room is occupied: "+guests.Count+" at "+time+"s");
            var layout=new RoomLayout();layout.Arrange(world);
            bool Furniture(Piece p)=>p.visible && p.mesh.label=="寝台" &&
                Town.Houses[site].Bounds.Contains(new Spot(p.position.X,p.position.Z));
            Check(!game.Drawables.Any(Furniture),"beds hidden behind the roof");
            Key('o');
            var cots=game.Drawables.Where(Furniture).ToArray();
            Check(cots.Length==beds,$"beds in room {site} at {time}s: {cots.Length}");
            var people=new List<Person>();
            foreach(var p in guests)
            {
                var at=layout.At(p);
                float scale=layout.Scale(p);
                Check(Town.Houses[site].Bounds.Contains(at) && scale>0 && scale<=1,"inside bounds "+p.name);
                var screen=game.Position(p);
                Check(screen.X>0 && screen.X<w && screen.Y>0 && screen.Y<h,p.name+" on screen");
                foreach(var other in people)
                {
                    Check(at.Distance(layout.At(other))>.62f*scale,p.name+" keeps a distinct place from "+other.name);
                    var d=screen-game.Position(other);
                    Check(d.X*d.X+d.Y*d.Y>14*14,"screen space between "+p.name+" and "+other.name);
                }
                people.Add(p);
                var body=game.Drawables.Single(m=>m.visible && m.mesh.label==p.name+" torso" &&
                    Math.Abs(m.position.X-at.x)<.3f && Math.Abs(m.position.Z-at.z)<.3f);
                Check(Math.Abs(body.scale-p.Stature*scale)<.001f,"uniform scale "+p.name);
                if(p.act==Intent.Sleep)Check(cots.Count(m=>V.Distance(m.position,P(at,m.position.Y))<.01f)==1,"one cot for "+p.name);
                game.Input(3,screen.X,screen.Y,0,0);Draw();
                Check(game.MenuVisible && game.Selected==p.id,"pick "+p.name+" at "+time+"s");
                Key(27);
                if(p.act==Intent.Sleep)foreach(int end in new[]{-1,1})
                {
                    var point=game.Camera.Project(layout.Root(p)+P(0,.613f*scale,end*.68f*p.Stature*scale));
                    game.Input(3,point.X*w,point.Y*h,0,0);Draw();
                    Check(game.MenuVisible && game.Selected==p.id,"pick either end of "+p.name+"'s bed");
                    Key(27);
                }
            }
            var guest=guests.First();
            var originalScale=game.Drawables.First(m=>m.visible && m.mesh.label==guest.name+" torso").scale;
            Draw();Draw();
            Check(Math.Abs(game.Drawables.First(m=>m.visible && m.mesh.label==guest.name+" torso").scale-originalScale)<.0001f,
                "repeated draws cannot shrink a resident");
            game.Focus(guest.id,true);Draw();
            var focus=game.Camera.focus;long now=world.Now;
            int pool=game.Drawables.Count;
            for(int j=0;j<6;j++)
            {
                Key('o');
                Check(game.RoofsVisible==(j%2==0) && game.Following==guest.id && game.Camera.focus==focus &&
                    world.Now==now && game.Drawables.Count==pool,"no camera shift, advancing time or growing model list");
                Check(game.Drawables.Any(Furniture)!=game.RoofsVisible,"cot switch");
                Check(game.Drawables.Any(p=>p.visible && p.mesh.label==guest.name+" torso")!=game.RoofsVisible,"body switch");
            }
            Key('o');
            var hidden=game.Position(guest);
            game.Input(3,hidden.X,hidden.Y,0,0);Draw();
            Check(!game.MenuVisible || game.Selected!=guest.id,"cannot pick an invisible resident");
            Key(27);Key('c');
        }
        Room("home",564,(int)Place.Vine,5,4);
        Room("inn",653,(int)Place.Inn,5,1);
        game=new Game(Scenario.Continent);
        Check(game.VisitRegion(9,false),"visit Norn");
        Room("inn",711,(int)Place.Inn,13,5);
        // Purchasing equipment changes travel plans. Locate an actual full
        // dormitory instead of assuming a particular family is asleep at 2205s.
        World dormitory=null;
        for(int time=712;time<=2600 && dormitory==null;time++)
        {
            Tick(game.World,1);
            dormitory=game.World.Towns.FirstOrDefault(t=>
                t.Living.Count(p=>p.inside==(int)Place.Inn && p.act==Intent.Sleep)==11 &&
                t.Living.All(p=>p.inside!=(int)Place.Inn || p.act==Intent.Sleep));
        }
        Check(dormitory!=null && game.VisitRegion(dormitory.Region,false),"visit a full dormitory");
        Room("inn",(int)(game.World.Now/World.Hz),(int)Place.Inn,11,11);
        Console.WriteLine("Rooms • 5 family members, 4 diners, mixed party of 13 and 11 sleepers individually selectable");
    }
}
