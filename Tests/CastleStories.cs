using System;
using System.Collections.Generic;
using System.Linq;
using Lune;
using Lune.Play;

static partial class Program
{
    static void BeforeCastleInteriors()
    {
        // Recreate a 3-person market save with a player crossing the hill
        // from one side to the other. Both endpoints remain outdoors.
        var old=new World(Scenario.Morning);
        old.Possess(0);
        var save=old.Data.CopyForSave();
        save.people.RemoveRange(3,save.people.Count-3);
        save.purses.RemoveRange(3,save.purses.Count-3);
        save.journal.RemoveRange(1,save.journal.Count-1);
        save.eventCount=1;save.court=null;save.army=new Host();
        var p=save.people[0];
        p.pos=new Spot(-32,26);
        var goal=new Spot(-11,26);
        Check(p.MoveTo(goal,Town.GateMask(false)) && p.path.Count==1 &&
            !Town.Clear(p.pos,goal,old.PassableSites),"old route now crosses the palace");
        p.approach.Add(goal);p.leg=0;p.pace=p.speed;p.foot=p.pos;p.anchor=goal;
        var mira=save.people[2];
        mira.pos=CastlePlan.Black.table;mira.Stay();
        var upgraded=new World(save);
        Check(upgraded.King!=null && upgraded.Ruler!=null && upgraded.Count==27 && upgraded.Living.Count(upgraded.Soldier)==5 &&
            upgraded.Data.controlled==0 && p.manual && p.target.Distance(goal)<.001f && !p.Reached &&
            Town.Walkable(mira.Ground,upgraded.PassableSites),"restore old shop, possession, both courts and safe footing");
        var again=Clone(upgraded);
        Check(again.Count==upgraded.Count && again.Data.eventCount==upgraded.Data.eventCount &&
            again.Court.king==upgraded.Court.king && again.Ruler.id==upgraded.Ruler.id,
            "reopening a market save does not add another court or replay the migration");
        for(int i=0;!again.Hero.Reached && i<World.Hz*45;i++)
        {
            var previous=again.Hero.Ground;
            again.Step();
            Check(Town.Clear(previous,again.Hero.Ground,again.PassableSites),"no walking through new walls");
        }
        Check(again.Hero.Reached && again.Hero.Ground.Distance(goal)<.01f,"original order completed around the castle");
    }

    static bool InitiallyPeaceful(Scenario scene)=>new[]{1,2,3,4,5,6,11,13,14}.Contains((int)scene+1);
    // Test all defaults, then explicitly enable the nine quiet starts.
    // Chapel begins with a past battle, so count only new deployments.
    static int StoryRaids()
    {
        int passed=0,raids=0,quiet=0;
        foreach(Scenario scene in Enum.GetValues(typeof(Scenario)))
        for(int run=0;run<(InitiallyPeaceful(scene)?2:1);run++)
        {
            var world=new World(scene);
            bool enabled=!InitiallyPeaceful(scene) || run==1;
            if(run==1){world.SetAutoAttack(false,true);world.SetAutoAttack(true,true);}
            Check(world.AutoAttack(false)==enabled && world.AutoAttack(true)==enabled && !world.TrucePending,"starting orders "+scene);
            var host=world.Data.army;
            int before=host.attacks;
            long first=-1,opening=0;
            for(int i=0;i<World.YearTicks;i++)
            {
                world.Step();
                if(world.OpeningUnderway)
                {
                    opening=world.Now;
                    if(host.attacks!=before)throw new Exception(scene+" raid during the opening");
                }
                if(first<0 && host.attacks>before)first=world.Now;
                if(!enabled && world.Now%World.Hz==0)
                    foreach(var party in world.Data.companies)
                        if(party.royalOrder || party.mission==Mission.Raid || party.mission==Mission.Castle &&
                            party.roster.Exists(id=>world.PersonAt(id).dream!=Dream.DefeatKing))
                            throw new Exception(scene+" unexpected automatic attack while disabled");
            }
            int departures=host.attacks-before;
            int deaths=world.Data.journal.Count(e=>e.fact==Fact.Loss && e.time>0 && world.PersonAt(e.who).cause!=Cause.Age);
            var court=world.Court;
            Console.WriteLine($"LUNE_RAIDS {scene} enabled={enabled} opening_s={opening/(float)World.Hz:F2} first_s={first/(float)World.Hz:F2} raids={departures} losses={deaths} councils={court.royal.meetings}/{court.black.meetings} alive={world.Population}");
            Check(court.royal.meetings>0 && court.black.meetings>0,"both councils remain active in "+scene);
            if(enabled && first>opening && departures>0)passed++;
            if(!enabled && first<0 && departures==0)quiet++;
            raids+=departures;
        }
        int stories=Enum.GetValues(typeof(Scenario)).Length;
        Check(passed==stories,$"autonomous raids after opening in {passed}/{stories} stories");
        Check(quiet==9,"nine defaults without automatic attacks");
        Console.WriteLine($"STORY_RAIDS PASS enabled={passed} raids={raids} quiet={quiet}");
        return 0;
    }

    // Start every story through the same buttons as the player. The map has
    // to reveal real rooms, residents and a working table on both sides.
    static void CastleStories()
    {
        BeforeCastleInteriors();
        const int width=1280,height=720;
        var g=new Game(Scenario.Morning);
        void Frame()=>g.Frame(0,width,height);
        void Key(char key){g.Input(5,0,0,0,key);Frame();}
        void Tap(string label)
        {
            var button=g.Hud.Find(c=>c.kind==1 && c.text==label);
            Check(button.text!=null,"castle map button "+label+" in "+g.World.Data.scene);
            float x=button.x+button.w/2,y=button.y+button.h/2;
            g.Input(1,x,y,0,0);g.Input(2,x,y,0,0);Frame();
        }
        bool Visible(string name)=>g.Drawables.Exists(p=>p.visible && p.mesh.label==name);
        void Inspect(bool dark)
        {
            string here=dark?"Obsidian":"Lune", other=dark?"Lune":"Obsidian";
            bool Inside(string site)=>Visible(site+" · chambers") && Visible(site+" · households") &&
                Visible(site+" · council") && !Visible(site+" · roof and curtain walls");
            Check(!g.MenuVisible && g.OnScreen>0 && Inside(here) && Inside(other),
                g.World.Data.scene+" open "+here+" with inhabitants");
            g.Input(4,width/2,height/2,-6,0);Frame();
            Check(Inside(here) && Inside(other),"zoom out keeps both interiors");
            Key('o');
            g.Input(4,width/2,height/2,6,0);Frame();
            Check(Visible(here+" · roof and curtain walls") && !Visible(here+" · chambers") &&
                !Inside(other),"zoom in keeps both exteriors");
            Key('o');Check(Inside(here) && Inside(other),"manually reveal both interiors");
        }
        Frame();
        Check(g.RoofsVisible,"first visit starts outside");
        Key('o');
        var scenes=Enum.GetValues(typeof(Scenario));
        foreach(Scenario story in scenes)
        {
            Key('n');Tap(((int)story+1).ToString("00"));
            var w=g.World;
            bool on=!InitiallyPeaceful(story);
            Check(w.AutoAttack(false)==on && w.AutoAttack(true)==on && !w.TrucePending,"scenario policy "+story);
            Check(w.Data.scene==story && w.Now==0 && w.IsRealm && w.Court.founded && w.King!=null && w.Captain!=null,
                "living royal court in "+story);
            Check(w.Towns.All(t=>t.Living.SequenceEqual(t.Data.people.Where(p=>p.Alive))) &&
                w.Population==w.Towns.Sum(t=>t.Data.people.Count(p=>p.Alive)),"living population before the first tick in "+story);
            if(story==Scenario.Succession || story==Scenario.Chapel)
            {
                int fallen=story==Scenario.Succession?w.Data.army.predecessor:14;
                Check(w.Count==75 && w.Population==74 && w.PersonAt(fallen)?.act==Intent.Dead,
                    "opening death stays in the register in "+story);
                var restored=Clone(w);
                Check(restored.Now==0 && restored.Population==74 && restored.PersonAt(fallen)?.act==Intent.Dead,
                    "opening population survives reload in "+story);
            }
            bool crown=story==Scenario.Succession
                ?w.Ruler==null && w.Data.army.predecessor>=0 && w.Candidates().Count>=2:w.Ruler!=null;
            Check(w.Towns.Count(t=>t.Court.founded)==1 && crown
                && w.PersonAt(w.Court.dragon)?.form==BeastKind.Dragon && w.Living.Any(w.IsKeeper),"one capital with a garrison in "+story);
            Check(w.Living.All(p=>Town.Walkable(p.Ground,w.PassableSites)),"opening terrain "+story);
            var path=new List<Spot>();
            Check(w.OpenRoute(CastlePlan.Royal.Chair,CastlePlan.Black.Chair,path) &&
                path.Contains(CastlePlan.Royal.gate) && path.Contains(CastlePlan.Black.gate),"connected courts in "+story);
            Key('m');Tap("王城");Inspect(false);
            Key('r');
            if(!on)
            {
                Tap("自動攻撃  OFF");
                Check(w.AutoAttack(false) && !w.AutoAttack(true) && !w.TrucePending,"royal switch only "+story);
                Tap("自動攻撃  ON");
            }
            Tap("軍議卓へ");Check(Visible("Lune · council") && g.Camera.height<5,"royal table "+story);
            Key('m');Tap("魔王城");Inspect(true);
            Key('k');Tap(on?"自動攻撃  ON":"自動攻撃  OFF");
            Check(w.AutoAttack(true)!=on && (on || !w.AutoAttack(false) && !w.TrucePending),"dark switch "+story);
            Tap("軍議卓へ");Check(Visible("Obsidian · council") && g.Camera.height<5,"dark table "+story);
            Key('m');Tap("全景を見る");
            Check(Visible("Lune · chambers") && Visible("Obsidian · chambers"),"overview keeps interiors in "+story);
            Key('o');
            Check(g.Camera.Overview && !g.MenuVisible && g.Following<0 &&
                Visible("Lune · roof and curtain walls") && Visible("Obsidian · roof and curtain walls") &&
                !Visible("Lune · chambers") && !Visible("Obsidian · chambers"),"both castles from overhead in "+story);
            Key('o');Key('m');Tap("竜の巣");
            Check(Visible("Amber dragon") && g.Camera.height<5,"mother at the nest in "+story);
            Key('t');Check(g.Hud.Exists(x=>x.text=="相棒の世話"),"keeper "+story);Key((char)27);
            Check(g.World==w && w.Now==0,"unchanged story and time after visiting both courts");
            if(story==Scenario.Succession || story==Scenario.Chapel)
            {
                w.Step();
                Check(w.Now==1 && w.Living.Count==74 && w.Population==74,"stable population after the first tick in "+story);
            }
            if(w.Towns.Count>1)
            {
                Key('5');g.Frame(.25,width,height);
                long now=w.Now;
                foreach(bool dark in new[]{false,true})
                {
                    Key('b');Tap("港町ベルナ");
                    Check(g.World.Region==3 && !g.World.IsRealm && !g.World.Court.founded,"one sovereign across multiple towns");
                    Key('m');Tap(dark?"王都の魔王城":"王都の王城");
                    Check(g.World==w && g.clock.Rate==5 && w.Now==now,"return from province preserves the simulation");
                    Inspect(dark);
                }
                Key('b');Tap("港町ベルナ");Key('m');Tap("王都の全景");
                Check(g.World==w && g.clock.Rate==5 && w.Now==now && g.Camera.Overview,
                    "view the whole capital from a province without resetting the clock");
            }
        }
        Console.WriteLine($"Castle map • {scenes.Length} story openings, both interiors, overview, tables, nest, keeper and provincial travel passed");
    }
}
