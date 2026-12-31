using System;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Play;

static partial class Program
{
    // Pin a single draw, not the outcome of movement or combat.
    static void NextAnswer(World w,bool accept)
    {
        var roll=new State();
        for(uint seed=1;;seed++)
        {
            roll.rng=seed;
            if(roll.Roll()%100!=(accept?0:99))continue;
            w.Data.rng=seed;return;
        }
    }

    static void TruceChecks()
    {
        foreach(bool dark in new[]{false,true})
        {
            var w=new World(Scenario.Village);
            w.SetAutoAttack(dark,true);
            w=Clone(w);Tick(w,155);
            Check(w.AutoAttack(dark) && !w.AutoAttack(!dark) && !w.TrucePending &&
                !w.Data.journal.Any(e=>e.fact==Fact.Truce),"voluntary one-sided policy persists "+dark);
            Check((w.Data.army.attacks>0)==dark,"independent dark launch policy");
            w.SetAutoAttack(!dark,true);
            NextAnswer(w,true);w.SetAutoAttack(dark,false);
            Check(!w.AutoAttack(true) && !w.AutoAttack(false) && !w.TrucePending &&
                w.Data.journal.Last().line.Contains("受け入れ"),"immediate agreement "+dark);

            w=new World(Scenario.Kingdom);
            Tick(w,1.35);
            long time=w.Now;
            NextAnswer(w,false);
            w.SetAutoAttack(dark,false);
            Check(!w.AutoAttack(dark) && w.AutoAttack(!dark) && w.TrucePending && w.Court.refusals==1 &&
                w.Court.nextTruce==time+15*World.Hz,"immediate refusal with exact subsecond timer");
            uint rng=w.Data.rng;w.SetAutoAttack(dark,false);
            Check(rng==w.Data.rng && w.Court.refusals==1,"no reroll on repeated OFF");
            var restored=Clone(w);
            Tick(restored,14.95);
            Check(restored.Court.refusals==1 && restored.TrucePending,"no early retry");
            int chance=restored.TruceChance(!dark);
            NextAnswer(restored,false);restored.Step();
            Check(restored.Court.refusals==2 && restored.TruceChance(!dark)==chance+12 &&
                restored.Court.nextTruce==time+30*World.Hz,"repeat and war weariness");
            Tick(restored,14.95);NextAnswer(restored,true);restored.Step();
            Check(!restored.AutoAttack(false) && !restored.AutoAttack(true) && !restored.TrucePending &&
                restored.Court.refusals==0 && restored.Now==time+30*World.Hz,"accept at the second deadline");
            w.SetAutoAttack(dark,true);
            Check(!w.TrucePending && w.AutoAttack(true) && w.AutoAttack(false),"withdraw a request");
            NextAnswer(w,false);w.SetAutoAttack(dark,false);w.SetAutoAttack(!dark,false);
            Check(!w.TrucePending && !w.AutoAttack(false) && !w.AutoAttack(true),"manual agreement clears pending timer");
        }

        var choice=new World(Scenario.Kingdom);
        var king=choice.King;king.empathy=.2f;king.courage=.8f;
        int baseChance=choice.TruceChance(false);
        king.empathy=.8f;king.courage=.2f;
        int gentle=choice.TruceChance(false);
        var unit=choice.Living.First(choice.Soldier);
        unit.hp-=2;int hurt=choice.TruceChance(false);
        unit.hp=1;int weak=choice.TruceChance(false);
        choice.Court.stores=5;
        Check(baseChance<gentle && gentle<hurt && hurt<weak && weak<choice.TruceChance(false),
            "temperament, casualties, remaining strength, supplies all affect acceptance");
        var trip=new World(Scenario.Expedition);
        Check(trip.Gather(trip.Hero,Mission.Castle)==null,"ordinary expedition cannot attack when OFF");
        trip.GiveDream(0,Dream.DefeatKing);
        var quest=trip.Gather(trip.Hero,Mission.Castle);
        Check(quest!=null && !trip.Invite(quest,trip.Mage),"personal vow exception only");
        trip.GiveDream(2,Dream.DefeatKing);
        Check(trip.Invite(quest,trip.Mage) && trip.Dispatch(quest),"two dreamers may depart");
        trip.SetAutoAttack(false,true);trip.SetAutoAttack(false,false);
        Check(quest.stage==Journey.Going && !quest.recalled,"personal vows survive a recall");
        trip=new World(Scenario.Village);
        trip.SetAutoAttack(false,true);
        quest=trip.Gather(trip.Hero,Mission.Castle);
        trip.SetAutoAttack(false,false);
        Check(quest!=null && !trip.Dispatch(quest),"recheck an ordinary expedition assembled before OFF");
        foreach(bool dark in new[]{false,true})
        {
            var w=new World(Scenario.Village);
            var lord=dark?w.Ruler:w.King;
            var ids=w.Living.Where(p=>w.AvailableForOrders(p,dark) && (!dark || w.RaidReady(p))).Take(2).Select(p=>p.id).ToArray();
            Check(ids.Length==2 && w.Possess(lord.id) && w.IssueOrders(lord,Directive.Advance,
                dark?(int)Place.Forge:World.Keep,ids,80),"manual sortie allowed with switch OFF");
            w=Clone(w);
            var cmd=w.Party(w.PersonAt(ids[0]));
            Check(cmd.playerOrder && cmd.stage==Journey.Going && !w.AutoAttack(dark),"fresh manual order works while OFF");
            w.SetAutoAttack(dark,true);w.SetAutoAttack(dark,false);
            Check(cmd.recalled && cmd.stage==Journey.Returning,"including a player order already marching at switch-off");

            w=new World(Scenario.Village);
            w.SetAutoAttack(dark,true);
            lord=dark?w.Ruler:w.King;
            Check(w.Possess(lord.id) && w.IssueOrders(lord,Directive.Advance,dark?(int)Place.Forge:World.Field,ids,80),
                "player column before combat");
            cmd=w.Party(w.PersonAt(ids[0]));
            var foe=dark?w.Hero:w.Ruler;
            var combat=w.BeginEncounter(ids,new[]{foe.id});
            w.SetAutoAttack(dark,false);
            Check(cmd.recalled && cmd.stage==Journey.Engage && !combat.ended,"player column finishes the current fight");
            foe.hp=0;w.ResolveEncounter(combat);
            Check(cmd.stage==Journey.Returning && !w.Destroyed((int)Place.Forge),"player column retreats on resolution");
        }
        CheckPursuits();
        Console.WriteLine("Truce • both sides, one-sided play, exact 15s retries, acceptance factors, saves, vows, manual orders and pursuit passed");
    }
    static void CheckPursuits()
    {
        static (World world,Company column,Person runner) Muster(bool dark,float x,float gap)
        {
            // Start a real army mission, then arrange a reproducible stretch of road.
            var w=new World(Scenario.Council);
            w.King.courage=dark?0:1;w.King.empathy=0;w.Captain.courage=.96f;
            Tick(w,15.35);
            var column=dark?w.LaunchRaid((int)Place.Forge):w.Data.companies.Single(c=>c.royalOrder);
            Check(column!=null && !column.playerOrder && column.FromFort==dark,"automatic column on the road");
            void PlaceRunner(Person p,float dx,float dz,float speed)
            {
                p.pos=new Spot(x+dx,Town.BridgeZ+dz);p.ClearApproach();p.Stay();
                p.speed=speed;p.hunger=p.tired=.1f;
            }
            int n=0;
            foreach(int id in column.roster)PlaceRunner(w.PersonAt(id),0,(n++%4-1.5f)*.45f,1.1f);
            var runner=dark?w.PersonAt(5):w.PersonAt(20);
            runner.posting=Posting.Free;runner.gathering=-1;runner.inside=-1;
            w.SetAct(runner,Intent.Rest,5);
            PlaceRunner(runner,dark?-gap:gap,0,1.4f);
            return (w,column,runner);
        }
        foreach(bool dark in new[]{true,false})
        {
            var (w,c,runner)=Muster(dark,18,4);
            var lead=w.PersonAt(c.leader);
            Spot before=runner.Ground;
            NextAnswer(w,false);w.SetAutoAttack(dark,false);
            var chase=w.Party(runner);
            Check(w.TrucePending && c.stage==Journey.Returning && c.recalled && c.retreat &&
                chase!=null && chase.Pursuing && runner.Ground.Distance(before)<.001f && lead.battle<0,
                "no instant contact, real pursuit "+dark);
            CheckWithdrawalReplay(w);
            CheckChaseView(w,runner.id,lead.id);
            var copy=Clone(w);
            for(int i=0;i<World.Hz*12 && lead.battle<0;i++)
            {
                Spot p=runner.Ground;
                w.Step();copy.Step();
                Check(runner.Ground.Distance(p)<.14f,$"pursuit step {dark} tick {i} {p} → {runner.Ground} {runner.act}, sim {runner.pos} foe {lead.Ground}");
            }
            Check(lead.battle>=0 && runner.battle==lead.battle && runner.pos.Distance(lead.pos)<2.2f &&
                runner.pos.Distance(before)>1 && c.stage==Journey.Engage && chase.stage==Journey.Engage &&
                !w.ReachedSafety(lead),"close distance before re-engaging "+dark);
            Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),"deterministic pursuit after reload");
            var fight=w.Fight(lead);
            w.SetAutoAttack(!dark,false);
            Check(!w.TrucePending && !fight.ended && chase.stage==Journey.Engage && chase.recalled,"do not break a live battle");
            w=Clone(w);
            fight=w.Data.encounters[fight.id];chase=w.Data.companies[chase.id];c=w.Data.companies[c.id];
            foreach(int id in fight.left)w.PersonAt(id).hp=0;
            w.ResolveEncounter(fight);
            Check(fight.ended && c.stage==Journey.Returning && chase.stage==Journey.Lost &&
                !w.Destroyed((int)Place.Forge),"survivors return, no second assault");
            Tick(w,58);
            Check(c.stage==Journey.Complete && c.roster.TrueForAll(id=>w.PersonAt(id).party<0),"survivors reach home");

            (w,c,runner)=Muster(dark,dark?43:8.4f,8);
            lead=w.PersonAt(c.leader);
            NextAnswer(w,false);w.SetAutoAttack(dark,false);
            chase=w.Party(runner);
            Check(chase!=null && chase.Pursuing,"pursuit starts outside sanctuary");
            for(int i=0;i<World.Hz*10 && chase.Pursuing;i++)w.Step();
            Check(w.ReachedSafety(lead) && chase.stage==Journey.Returning && !chase.Pursuing &&
                lead.battle<0 && !w.Destroyed((int)Place.Forge),"safe behind town or fortress boundary "+dark);

            (w,c,runner)=Muster(dark,18,6);
            NextAnswer(w,false);w.SetAutoAttack(dark,false);chase=w.Party(runner);
            w.SetAutoAttack(!dark,false);
            Check(!w.TrucePending && !chase.Pursuing && chase.stage==Journey.Returning && c.stage==Journey.Returning,
                "stop a chase immediately when the second side switches off");

            (w,c,runner)=Muster(dark,20,1);
            var active=w.BeginEncounter(c.roster.ToArray(),new[]{runner.id});
            NextAnswer(w,true);w.SetAutoAttack(dark,false);
            Check(!w.TrucePending && c.recalled && c.stage==Journey.Engage && !active.ended,"finish an ongoing attack first");
            runner.hp=0;w.ResolveEncounter(active);
            Check(c.stage==Journey.Returning && !w.Destroyed((int)Place.Forge),"end attack after combat at the current location");
        }
        var (parallel,returning,_)=Muster(false,22,5);
        var advancing=parallel.LaunchRaid((int)Place.Forge);
        NextAnswer(parallel,false);parallel.SetAutoAttack(false,false);
        Check(advancing!=null && advancing.pursuit==returning.leader+1 &&
            parallel.Data.companies.Count(team=>team.Pursuing)==1,
            "redirect the active counterattack instead of launching a second one");
        parallel.SetAutoAttack(true,false);
        Check(advancing.stage==Journey.Returning && !advancing.Pursuing && !parallel.TrucePending,
            "no automatic attack left in progress after bilateral stand-down");
    }

    static void CheckWithdrawalReplay(World start)
    {
        // Use uninterrupted play as the reference. Compare the resulting
        // world, including every combatant, without prescribing who must win.
        const int seconds=120;
        var reference=Clone(start);
        var checkpoints=new World[20];
        for(int i=0;i<checkpoints.Length;i++)
        {
            checkpoints[i]=Clone(reference);
            Tick(reference,seconds/checkpoints.Length);
        }
        string result=JsonSerializer.Serialize(reference.Data,Json);
        foreach(var resumed in checkpoints)
        {
            while(resumed.Now<reference.Now)resumed.Step();
            Check(JsonSerializer.Serialize(resumed.Data,Json)==result,"save and resume across a withdrawal");
        }
        // Ten frames each at pause, 1x, 2x, 5x and 10x give three game seconds.
        foreach(int speed in Playback.Speeds)
        {
            var replay=Clone(start);
            var clock=new Playback();
            int count=speed==0?seconds/3*50:seconds*60/speed;
            for(int frame=0;frame<count;frame++)
            {
                clock.Rate=speed==0?Playback.Speeds[frame/10%Playback.Speeds.Length]:speed;
                clock.Advance(replay,1d/60);
            }
            Check(replay.Now==reference.Now && JsonSerializer.Serialize(replay.Data,Json)==result,
                "withdrawal at speed "+(speed==0?"mixed":speed.ToString()));
        }
    }

    static void CheckChaseView(World w,int pursuer,int target)
    {
        const int width=1050,height=700;
        var folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"Lune.Pursuit."+Guid.NewGuid().ToString("N"));
        try
        {
            var g=new Game(Scenario.Morning){Saves=new Archive(folder)};
            g.SetWorld(Clone(w));g.Camera.height=2.2f;
            g.Input(5,0,0,0,'k');g.Frame(0,width,height);
            var button=g.Hud.Find(t=>t.text=="追撃を見る");
            Check(button.text!=null && g.Hud.Exists(t=>t.text?.Contains("次の判定まで 15秒")==true),"pursuit status and shortcut");
            for(int k=1;k<=2;k++)g.Input(k,button.x+button.w/2,button.y+button.h/2,0,0);
            g.Frame(.1,width,height);
            Check(!g.MenuVisible && g.Following==pursuer && g.Snapshot().watchingPursuit,"follow both formations");
            Check(g.Save(Archive.Quick,true) && g.Load(Archive.Quick,true) && g.Snapshot().watchingPursuit,"resume pursuit view");
            for(int frame=0;frame<32;frame++)
            {
                g.Frame(.05,width,height);
                foreach(int id in new[]{pursuer,target})
                {
                    var point=g.Position(g.World.PersonAt(id));
                    Check(point.X>30 && point.X<width-30 && point.Y>45 && point.Y<height-45,"both sides fit on screen");
                }
            }
            g.Input(4,width/2,height/2,2,0);g.Frame(0,width,height);
            Check(!g.Snapshot().watchingPursuit && g.Following==pursuer,"manual zoom takes priority");
        }
        finally
        {
            if(System.IO.Directory.Exists(folder))System.IO.Directory.Delete(folder,true);
        }
    }
}
