using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Art;
using Lune.Play;
using static Lune.Art.Draw;

static partial class Program
{
    static void ExplorationChecks()
    {
        DialogueChecks();
        TownConversations();
        DungeonChecks();
        ExpeditionLoop();
    }

    static void DialogueChecks()
    {
        var g=new Game(Scenario.Expedition);
        void Frame(double dt=0)=>g.Frame(dt,1280,800);
        void Icon(int who,Topic subject)
        {
            Check(g.Conversations.Count==1 && g.Conversations[0].who==who &&
                g.Conversations[0].what==subject,"one visible speaker: "+subject+" "+who);
            Check(g.Hud.All(u=>u.kind!=1) && g.Hud.Count>25,"pictogram without text: "+subject);
            var c=g.Conversations[0];
            var pos=g.Position(g.World.PersonAt(who),1.7f);
            Check(Math.Abs(c.x-pos.X)<55 && c.y<pos.Y && c.y>24,"above the head");
        }
        Frame();
        Check(g.Hud.Count==0 && g.Conversations.Count==0,"no exchange at a distance");
        Frame(5.85);Icon(0,Topic.Sword);
        var w=g.World;
        Check(w.InDialogue(w.Seller) && w.InDialogue(w.Hero),"both know their partner");
        g.Focus(0,true);Frame(1);Icon(1,Topic.Coins);
        var during=Clone(w);
        g.clock.Rate=0;var frozen=g.Conversations[0];Frame(42);
        Check(g.Conversations[0]==frozen && w.Now==137,"speaker and position freeze");
        g.Input(5,0,0,0,'m');Frame();
        Check(g.MenuVisible && g.Conversations.Count==0,"menu hides the balloons");
        g.SetWorld(during);Frame();Icon(1,Topic.Coins);
        Frame(1.5);Check(g.Conversations.Count==0 && during.Hero.equipped==false,"conversation ends at payment");
        Frame(5.95);Icon(0,Topic.Adventure);Frame(2);Icon(2,Topic.Adventure);
        Frame(2);Check(g.Conversations.Count==0,"departure clears both turns");
        g.SetWorld(new World(Scenario.Council));Frame(6.75);
        Check(g.RoofsVisible && g.Conversations.Count==0,"closed roof hides the council dialogue");
        g.Input(5,0,0,0,'o');Frame();
        Check(g.Conversations.Any(c=>c.who==g.World.Captain.id && c.what==Topic.Adventure) &&
              !g.Hud.Exists(t=>t.text==g.World.Captain.thought),"the captain explains the map");
        g.SetWorld(new World(Scenario.Morning));Frame(5.8);
        w=g.World;
        foreach(Topic subject in Enum.GetValues(typeof(Topic)))
        {
            if(subject==Topic.None)continue;
            w.Hero.dialogue.subject=w.Seller.dialogue.subject=subject;
            Frame();Icon(0,subject);
        }
        w.Seller.act=Intent.Sleep;Frame();Check(g.Conversations.Count==0,"no sleeping interlocutor");
        w.Seller.act=Intent.Tend;
        w.Seller.dialogue.other=w.Mage.id;Frame();Check(g.Conversations.Count==0,"a one-sided old reference cannot speak");
        w.Seller.dialogue.other=w.Hero.id;
        g.Camera.ShowMap();Frame();Check(g.Conversations.Count==0 && w.InDialogue(w.Hero),"zoom does not affect the pair");
        w.Hero.pos=Town.Exit;w.Hero.ClearApproach();w.Hero.Stay();
        Check(!w.InDialogue(w.Hero),"no remote exchange");
        w=new World(Scenario.Morning);
        Check(w.Possess(w.Hero.id) && w.Direct(w.Mage.pos,w.Mage.id),"go and greet a seated resident");
        for(int i=0;i<15*World.Hz && !w.InDialogue(w.Mage);i++)w.Step();
        Check(w.InDialogue(w.Mage) && w.Hero.dialogue.subject==Topic.Book,"a manual greeting refers to her book");
        Check(w.Direct(Town.Exit) && !w.InDialogue(w.Mage),"new destination interrupts the greeting");
        Console.WriteLine("Dialogue • 17 topics, both turns, report, manual greeting, privacy, interruption, menu, pause and reload passed");
    }

    static void TownConversations()
    {
        // Observe ordinary residents without selecting a speaker or setting
        // their topics. Wait for two nearby conversations on the same screen.
        var g=new Game(Scenario.Village);
        var w=g.World;
        g.Camera.height=17;
        for(int i=0;i<World.DayTicks/World.Hz;i++)
        {
            Tick(w,1);
            if(w.Living.Count(p=>!p.dialogue.reply && w.InDialogue(p))<2)continue;
            g.Frame(0,1280,800);
            var shown=g.Conversations;
            if(shown.Count<2)continue;
            var pairs=new HashSet<int>();
            for(int j=0;j<shown.Count;j++)
            {
                var c=shown[j];
                var p=w.PersonAt(c.who);
                Check(w.InDialogue(p) && p.dialogue.subject==c.what && pairs.Add(Math.Min(p.id,p.dialogue.other)),
                    "a single speaker per nearby pair");
                for(int k=0;k<j;k++)
                    Check(Math.Abs(c.x-shown[k].x)>53 || Math.Abs(c.y-shown[k].y)>43,
                        "two conversations have separate balloons");
            }
            int who=shown[1].who;
            g.Focus(w.PersonAt(who).dialogue.other,true);
            g.Frame(0,1280,800);
            Check(g.Conversations.Count>0 && g.Conversations[0].who==who,
                "following the listener prioritises the actual speaker");
            Console.WriteLine("Town • concurrent conversations and listener focus passed");
            return;
        }
        Check(false,"two unscripted conversations are visible during the first day");
    }

    static void DungeonChecks()
    {
        var path=new List<Spot>();
        for(int i=0;i<4;i++)
        {
            var last=Town.Vault;
            float metres=0;
            for(Descent stage=Descent.Library;stage<=Descent.Exit;stage++)
            {
                var target=MoonHalls.Slot(stage,i);
                Check(Town.Walkable(target) && Town.Underground(target) && Town.Route(last,target,path),
                    "reachable slot "+target+" in "+stage);
                foreach(var p in path)
                {
                    Check(Town.Clear(last,p),"no clipping the walls or crossing the water");
                    metres+=last.Distance(p);last=p;
                }
            }
            Check(metres>38,"exploration loop has depth");
        }
        Check(!Town.Walkable(MoonHalls.Chest) && !Town.Walkable(new Spot(33,-12)),
            "the coffer and central channel are solid");
        Check(Town.Clear(new Spot(30.1f,-1),new Spot(30.1f,-4)) &&
            Town.Clear(new Spot(37.74f,-1),new Spot(37.74f,-4)) &&
            !Town.Clear(new Spot(34,-1),new Spot(34,-4)),"two separate south doors");
        for(float x=24;x<41;x+=.1f)
        {
            bool crossing=Town.Clear(new Spot(x,-9.5f),new Spot(x,-15.38f));
            bool bridge=Math.Min(Math.Abs(x-MoonHalls.Wood),Math.Abs(x-MoonHalls.Stone))<MoonHalls.HalfBridge-.19f;
            Check(crossing==bridge,"river crossing at "+x);
        }
        Check(Town.Height(new Spot(MoonHalls.Stone,-12.5f))>.28f &&
              Town.Height(new Spot(MoonHalls.Wood,-12.5f))>.10f,"both bridge crowns");
        var legacy=new World(Scenario.Expedition);
        legacy.Hero.pos=new Spot(33,-12.52f);legacy.Hero.ClearApproach();legacy.Hero.Stay();
        var restored=Clone(legacy);
        Check(Town.Walkable(restored.Hero.Ground) && restored.Hero.Ground.Distance(legacy.Hero.pos)<3,
            "a stop from before the underground river is repaired locally");
        var game=new Game(Scenario.Expedition);
        foreach(var (w,h) in new[]{(1280,800),(1920,1080),(900,1200)})
        {
            void Frame()=>game.Frame(0,w,h);
            void MapTo(string name)
            {
                game.Input(5,0,0,0,'m');Frame();
                var tag=game.Hud.First(t=>t.text==name);
                for(int k=1;k<=2;k++)game.Input(k,tag.x+tag.w*.5f,tag.y+tag.h*.5f,0,0);
                Frame();
                Check(!game.MenuVisible,"atlas: "+name);
            }
            Frame();MapTo("地下回廊");
            Check(!game.Drawables.First(p=>p.mesh.label=="Basalt hill").visible,"the original roof lifts");
            foreach(var v in new[]{P(23,.2f,-22.77f),P(41.88f,.2f,-22.77f),P(40,4,6.72f),P(28,4,6.72f)})
            {
                var p=game.Camera.Project(v);
                Check(p.X>.01f && p.X<.99f && p.Y>.01f && p.Y<.99f,"all chambers on screen "+w+"x"+h);
            }
            MapTo("宝物庫");
            Check(game.Camera.height<9 && game.Camera.Project(P(MoonHalls.Chest,.84f)).X==.5f,
                "the treasure is a direct destination");
        }
        Console.WriteLine("Dungeon • four formation slots, two doors, both river crossings, old save repair and three atlas sizes passed");
    }

    static void ExpeditionLoop()
    {
        var w=new World(Scenario.Expedition);var hero=w.Hero;var mage=w.Mage;
        bool wood=false,stone=false,spring=false,book=false,coins=false,treasure=false;
        World crossing=null,opened=null;
        for(int i=0;i<160*World.Hz && w.Data.returns==0;i++)
        {
            w.Step();
            if(hero.party<0)continue;
            foreach(var actor in new[]{hero,mage})
                Check(Town.Walkable(actor.Ground,w.PassableSites),"feet stay on the floor at "+actor.Ground);
            Spot pos=hero.Ground;
            if(pos.z<MoonHalls.Near && pos.z>MoonHalls.Far)
            {
                if(pos.x>MoonHalls.Divide){wood=true;crossing??=Clone(w);}
                else
                {
                    stone=true;
                    Check(hero.Ground.x-mage.Ground.x>1.1f && Math.Abs(hero.Ground.z-mage.Ground.z)<.7f,"two files on the way back");
                }
            }
            if(w.InDialogue(hero))
            {
                book|=hero.dialogue.subject==Topic.Book;
                treasure|=hero.dialogue.subject==Topic.Treasure;
                coins|=w.ChestOpen && mage.dialogue.subject==Topic.Coins;
                spring|=MoonHalls.Inside(pos) && pos.x<MoonHalls.Divide && pos.z>MoonHalls.Near;
            }
            if(w.ChestOpen)
            {
                opened??=Clone(w);
                Check(w.Data.chestAt==opened.Data.chestAt && w.Party(hero).spoils==27+World.ChestShare,"single claim");
            }
        }
        Check(wood && stone && spring && book && treasure && coins && w.Data.returns==1 &&
            w.Data.victories==3 && w.Wallet(hero).gold==74,"complete three-fight adventure");
        foreach(var copy in new[]{crossing,Clone(opened)})
        {
            while(copy.Now<w.Now)copy.Step();
            Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),
                "uninterrupted play equals a reload on the bridge or at the chest");
        }
        var halt=new World(Scenario.Expedition);
        Tick(halt,68);
        var c=halt.Party(halt.Hero);
        halt.Hero.hunger=.99f;halt.Mage.food=halt.Hero.food=0;
        Tick(halt,1);
        Check(c.retreat && c.depth==Descent.Road && c.stage==Journey.Returning,"supplies can force an early turn");
        for(int i=0;i<83*World.Hz && c.stage!=Journey.Complete;i++)halt.Step();
        Check(c.stage==Journey.Complete && !halt.ChestOpen && halt.Wallet(halt.Hero).gold==20,
            $"no treasure for retreat, {c.stage} {halt.Hero.Ground} {halt.Wallet(halt.Hero).gold}G");
        var turning=opened.Party(opened.Hero);
        opened.Hero.hunger=.99f;opened.Mage.food=opened.Hero.food=0;
        for(int i=0;i<95*World.Hz && turning.stage!=Journey.Complete;i++)opened.Step();
        Check(turning.stage==Journey.Complete && turning.retreat && opened.ChestOpen && opened.Wallet(opened.Hero).gold==20,
            "turning back after opening the chest forfeits the reward without resetting the chest");
        var rest=new World(Scenario.Expedition);Tick(rest,68);
        rest.Hero.tired=.96f;Tick(rest,.5);
        Check(rest.Party(rest.Hero).stage==Journey.Rest && rest.Hero.act==Intent.Camp,"camp without losing the route");
        var next=Clone(rest);Tick(next,110);
        Check(next.ChestOpen && next.Data.returns==1,"resume exploration after a night on the road");

        // Use a second party at the same coffer and a real day boundary.
        var second=new World(Scenario.Expedition);
        Tick(second,78);
        second.Data.chestDay=second.Day+1;second.Data.chestAt=second.Now-100;
        for(int i=0;i<75*World.Hz && second.Data.returns==0;i++)second.Step();
        Check(second.Data.returns==1 && second.Wallet(second.Hero).gold==62 &&
            !second.Data.journal.Any(e=>e.line.Contains("宝箱")),"an already open chest pays nothing");
        int today=second.Day;
        while(second.Day==today)second.Step();
        Check(!second.ChestOpen,"treasure available on the next day");
        var army=new World(Scenario.Expedition);army.Data.living=true;
        var squad=army.Gather(army.Hero,Mission.Dungeon);squad.royalOrder=true;
        army.Hero.pos=Town.Vault;army.Hero.Stay();
        Check(army.Dispatch(squad,3),"military expedition");
        for(int i=0;i<85*World.Hz && squad.stage!=Journey.Complete;i++)
        {
            army.Step();
            Check(squad.depth==Descent.Road && !MoonHalls.Inside(army.Hero.Ground),"a royal order stays on the road");
        }
        Check(squad.stage==Journey.Complete && !army.ChestOpen,"orders do not collect the chest");
        Console.WriteLine($"Exploration • bridges, three fights, chest at {w.Data.chestAt/20f}s, return at {w.Now/20f}s, two reloads, retreat, camp, daily reset and military orders passed");
    }
}
