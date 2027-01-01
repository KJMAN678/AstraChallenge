using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Play;

static partial class Program
{
    static void EventChecks()
    {
        CalendarChecks();
        EventStories();
        TrialChecks();
        LocalNewsChecks();
        ImpactChecks();
        InvaderChecks();
        LegendChecks();
        MoonChecks();
    }

    static void CalendarChecks()
    {
        EventCalendar a=new EventCalendar{random=1203123},b=new EventCalendar{random=1203123};
        int[] kinds=new int[7];
        int today=0;
        const int draws=24000;
        bool repeatable=true,bounds=true,dusk=true;
        for(int i=0;i<draws;i++)
        {
            a.Schedule(today);b.Schedule(today);
            repeatable&=a.due==b.due && a.next==b.next && a.random==b.random;
            long absolute=a.due+World.Morning*World.Hz;
            int day=(int)(absolute/World.DayTicks);
            bounds&=day-today>=6 && day-today<=18;
            dusk&=a.next!=EventKind.RedMoon || absolute%World.DayTicks==World.DayTicks*3/4;
            today=day;kinds[(int)a.next]++;
        }
        double interval=(double)today/draws;
        Check(repeatable && bounds && dusk && Math.Abs(interval-12)<.08,"global annual interval and dusk");
        Check(kinds[0]==0 && kinds.Skip(1).Min()>900 && kinds[(int)EventKind.Legend]==kinds.Skip(1).Min(),"all six draws, legend rarest");
        var story=new World(Scenario.Juggling);
        var date=story.Events.due;
        story.Events.next=EventKind.Storm;story.Events.due=World.Hz;
        Tick(story,12);
        Check(story.OpeningUnderway && story.Events.count==0,"do not pre-empt the opening");
        Tick(story,22);
        Check(story.Storming && story.Events.count==1 && story.Events.due>story.Now,"deferred draw runs once");
        // Restore the 0.11 layout without losing job experience or resampling on the next load.
        var old=new World(Scenario.Juggling);
        Check(old.Events.due==date,"world seed reproducibility");
        var legacy=old.Data.CopyForSave();legacy.events=null;
        foreach(var p in legacy.people){Array.Resize(ref p.levels,8);Array.Resize(ref p.experience,8);}
        legacy.people[0].experience[0]=23;
        var loaded=new World(legacy);
        Check(loaded.Events.due>loaded.Now && loaded.Data.people.All(p=>p.experience.Length==9 && p.levels.Length==9 &&
            p.levels[8]==0) && loaded.Hero.experience[0]==23,"old eight-job save migration");
        var twice=Clone(loaded);
        Check(twice.Events.random==loaded.Events.random && twice.Events.due==loaded.Events.due && twice.Events.next==loaded.Events.next,
            "reload preserves next regional event");
        var bad=loaded.Data.CopyForSave();bad.events.region=16;
        bool rejected=false;
        try{_ = new World(bad);}catch(ArgumentException){rejected=true;}
        Check(rejected,"invalid event region rejected");
        Console.WriteLine($"Event calendar: {draws:N0} draws, mean {interval:0.000} days, counts {string.Join("/",kinds.Skip(1))}");
    }

    static World CopyDistricts(World w)
        =>World.Restore(w.Data.CopyForSave(),w.OtherTowns().ConvertAll(t=>t.CopyForSave()));

    static void EventStories()
    {
        int n=0;
        foreach(Scenario story in Enum.GetValues(typeof(Scenario)))
        {
            var baseWorld=new World(story);
            Tick(baseWorld,157);
            foreach(EventKind k in Enum.GetValues(typeof(EventKind)))
            {
                if(k==EventKind.None)continue;
                var w=CopyDistricts(baseWorld);
                // Only advance the deadline. Use the actual roll dispatcher.
                w.Events.due=w.Now+World.Hz;w.Events.next=k;
                var view=w.Towns[w.Towns.Count-1];
                Tick(view,1);
                var s=w.Events;
                Check(ReferenceEquals(view.Events,s) && s.count==1 && s.active==k && s.started==w.Now,
                    $"story {(int)story+1} {k} (got {s.active}, opening={w.OpeningUnderway})");
                Check(w.Towns.Sum(t=>t.Data.journal.Count(e=>e.happening==k && e.fact==Fact.WorldEvent))==1,
                    "one global announcement per occurrence "+story+" "+k);
                Check(!w.StartEvent(EventKind.Storm) && s.count==1,"no duplicate");
                var restored=CopyDistricts(view);
                Check(restored.Region==view.Region && restored.Events.active==k && restored.Events.due==s.due &&
                    restored.Events.started==s.started && restored.Events.random==s.random && restored.Events.region==s.region,
                    "live checkpoint "+story+" "+k);
                n++;
            }
        }
        Check(n==102,"six events in all seventeen stories");
        Console.WriteLine("Story dispatcher and in-progress reload: "+n+"/102");
    }

    static void PressEventUI(Game g,string label,int index=0)
    {
        var buttons=g.Hud.Where(u=>u.kind==1 && u.text.Contains(label)).ToList();
        Check(index<buttons.Count,"button visible "+label);
        var b=buttons[index];
        for(int k=1;k<=2;k++)g.Input(k,b.x+b.w*.5f,b.y+b.h*.5f,0,0);
    }

    static void TrialChecks()
    {
        var folder=Path.Combine(Path.GetTempPath(),"Lune.Events."+Guid.NewGuid().ToString("N"));
        var disk=new Archive(folder);
        var g=new Game(Scenario.Provinces){Saves=disk};
        void Frame(double dt=0)=>g.Frame(dt,1280,800);
        void Key(char key){g.Input(5,0,0,0,key);Frame();}
        try
        {
            Check(g.VisitRegion(2,false),"trial from an outlying town");
            g.Focus(2,true);g.clock.Rate=5;
            Frame(.012);
            var original=g.World;
            var normal=g.Snapshot().Freeze();
            foreach(var slot in new[]{Archive.Auto,Archive.Quick,Archive.Before})
                Check(g.Save(slot,true),"baseline slot "+slot);
            var files=Directory.GetFiles(folder).ToDictionary(f=>f,File.ReadAllBytes);
            Key('n');PressEventUI(g,"異変を試す");Frame(.65);
            Check(g.MenuVisible && !g.InTrial && original.Now==normal.town.tick,"menu freezes original");
            Check(g.Hud.Any(i=>i.text=="世界の異変を試す") && g.Hud.Count(i=>i.text=="大災害")==2,"trial picker");
            Check(!g.TryEvent(EventKind.Plague,9) && g.Saves==disk && g.World==original,"reject unknown trials");
            int count=0;
            foreach(var c in new[]{11,12,13,21,22,23,31,32,40,51,52,53,60})
            {
                EventKind k=(EventKind)(c/10);
                int v=c%10;
                string label=k switch{
                    EventKind.Quake or EventKind.Storm=>World.Magnitudes[v],
                    EventKind.Incursion=>v==1?"王城へ":"魔王城へ",
                    EventKind.Plague=>"発症を見守る",EventKind.RedMoon=>"月の出を見る",
                    _=>v==1?"誕生":v==2?"若者":"功績"
                };
                PressEventUI(g,label,k==EventKind.Storm?1:0);Frame(.12);
                var w=g.World;var e=w.Events;
                Check(g.InTrial && !g.MenuVisible && g.Saves==null && w!=original && e.active==k &&
                    e.count==1 && g.clock.Rate==1,"trial "+c);
                Check(g.Hud.Any(i=>i.text=="現地を見る  ›") && g.Hud.Any(i=>i.text=="元の世界へ"),
                    "clickable illustrated trial alert "+c);
                if(k==EventKind.Quake || k==EventKind.Storm)
                    Check(e.grade==v && w.Storming==(k==EventKind.Storm),"chosen intensity "+c);
                if(k==EventKind.Legend)
                    Check((int)w.PersonAt(e.anchor).legend==v && g.Following==e.anchor,"chosen origin "+c);
                if(k==EventKind.Incursion)
                    Check(w.ForeignColumn.targetFort==(v==2) && !w.AutoAttack(false) && !w.AutoAttack(true),"target "+c);
                if(k==EventKind.RedMoon)Check(w.Crimson && g.SkyEffect==1,"moonlight");
                if(k==EventKind.Plague)Check(w.PersonAt(e.anchor).Sick,"trial patient");
                Check(!g.BeginAutoSave() && !g.Save(Archive.Quick) && !g.Save(Archive.Before) && !g.Load(Archive.Auto),"no trial archive "+c);
                var seed=e.random;
                if(c==12)
                {
                    Key('s');Check(!g.MenuVisible,"manual save shortcut locked");
                    Frame(181);
                    Check(!g.AutoSaving && e.active==EventKind.None,"auto-save interval in trial");
                    PressEventUI(g,"現地を見る");Frame();
                }
                if(c==52)
                {
                    Frame(3.8);
                    Check(g.Drawables.Any(p=>p.visible && p.mesh.label=="Starlight"),"star particles");
                }
                if(c==53)
                    Check(w.Data.journal.Exists(entry=>entry.fact==Fact.Aid && entry.who==e.anchor),"heroic act in journal");
                if(c==60)
                {
                    Key('e');PressEventUI(g,"月の出を見る");Frame();
                    Check(g.World!=w && g.World.Events.random==seed,"repeat the same opening");
                    Frame(2.5);
                }
                if(c!=60){PressEventUI(g,"別の異変");Frame();}
                count++;
            }
            PressEventUI(g,"元の世界へ");
            Check(!g.InTrial && g.World==original && g.Saves==disk && !g.MenuVisible && count==13,"restore original references");
            Check(JsonSerializer.Serialize(normal,Json)==JsonSerializer.Serialize(g.Snapshot(),Json),
                "all towns including the camera, selection and fractional ticks are unchanged");
            Check(files.Count==Directory.GetFiles(folder).Length && files.All(f=>f.Value.SequenceEqual(File.ReadAllBytes(f.Key))),
                "trial did not write any slot or backup");
            Frame(.52);
            Check(original.Now>normal.town.tick,"story resumes");
            long resumed=original.Now;
            Key('e');PressEventUI(g,"発症を見守る");Frame(.6);g.Input(6,0,0,0,0);
            var exit=disk.Read(Archive.Auto,out bool backup);
            Check(!backup && exit.town.region==2 && exit.town.scene==Scenario.Provinces && exit.town.tick==resumed &&
                exit.restored.Events.count==0,"quit during trial writes only the suspended story");
            Console.WriteLine("Trial UI: all 13 choices, fresh restart, normal slots unchanged, quit recovered original");
        }
        finally{g.FinishAutoSave();if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }

    static void LocalNewsChecks()
    {
        var g=new Game(Scenario.Provinces);
        var w=g.World;
        Tick(w,155);
        g.SetWorld(w);g.clock.Rate=10;
        g.Frame(0,1280,800);
        var pos=g.Camera.focus;float height=g.Camera.height;
        Check(w.StartEvent(EventKind.Quake,3,2),"outlying town event");
        var local=w.Towns[3];
        var entry=local.Data.journal.Single(e=>e.happening==EventKind.Quake);
        g.Frame(.1,1280,800);
        Check(g.World==w && pos==g.Camera.focus && height==g.Camera.height && g.clock.Rate==10 &&
            local.Here==EventKind.Quake && w.Here==EventKind.None,"no forced change at 10x");
        Check(g.Hud.Any(u=>u.text==entry.line) && g.Hud.Any(u=>u.text?.Contains(local.RegionName)==true) &&
            g.Hud.Count(u=>u.kind==3)>8,"local alert with pictogram and correct place");
        PressEventUI(g,"現地を見る");
        Check(g.World==local && g.clock.Rate==10 && g.Camera.focus.X==entry.place.x && g.Camera.focus.Z==entry.place.z,
            "click navigates to remote town at the same rate");
        g.Frame(.23,1280,800);
        Check(local.Events.struck && local.Events.damage>=2 && w.Data.works.Count==0 &&
            g.Drawables.Exists(t=>t.visible && t.mesh.label=="Broken paving"),"only the target town is affected");
        g.Input(5,0,0,0,'j');g.Frame(0,1280,800);
        PressEventUI(g,"異変");g.Frame(0,1280,800);
        Check(g.MenuVisible && g.Hud.Any(u=>u.text==entry.line),"filter the yearbook by world events");
        var loaded=CopyDistricts(local);
        Check(loaded.Region==3 && loaded.Events.struck && loaded.Events.damage==local.Events.damage &&
              loaded.Data.journal.Single(z=>z.id==entry.id).happening==EventKind.Quake,"regional serialized event");
        Tick(loaded,45);
        Check(loaded.Events.active==EventKind.None && loaded.Events.count==1 && loaded.Towns.All(t=>t.Now==loaded.Now),"all regions continued");
    }

    static void ImpactChecks()
    {
        var g=new Game(Scenario.Village);
        foreach(var kind in new[]{EventKind.Quake,EventKind.Storm})
        {
            bool quake=kind==EventKind.Quake;
            Check(g.TryEvent(kind,3),"severe disaster");
            var w=g.World;var s=w.Events;
            Check(!s.struck && w.Living.Any(p=>p.act==Intent.Shelter),"time to seek shelter");
            Tick(w,quake?2:9);
            Check(!s.struck && !w.Data.abandoned,"warning before damage");
            var warning=Clone(w);
            Tick(w,1);Tick(warning,1);
            Check(s.struck && s.damage>=6 && s.damage<=8 && s.casualties>0 && w.Data.abandoned &&
                w.Data.collapses>0 && w.Data.works.Count>=6,"town collapse "+kind);
            Check(warning.Data.ruins==w.Data.ruins && warning.Events.casualties==s.casualties &&
                w.Data.people.Where(p=>p.cause==(quake?Cause.Quake:Cause.Storm)).Count(w.CanReturn)==s.casualties,
                "survivors, deterministic damage and rescue eligibility");
            var after=Clone(w);
            int damaged=w.Data.destroyed;
            Tick(after,24);
            Check(after.Data.destroyed==damaged && after.Events.casualties==s.casualties,"no duplicate damage after reload");
            Tick(after,870);
            Check(after.Events.active==EventKind.None && after.Data.rebuilt>=6 && after.Data.resettlements>0 &&
                !after.Data.abandoned,"rebuild "+kind);
            Check(g.TryEvent(kind,1),"minor incident");w=g.World;
            Tick(w,16);
            Check(w.Events.casualties==0 && w.Events.damage<=1 && !w.Data.abandoned,"minor "+kind);
            if(!quake)
            {
                var stock=w.Data.shop;int n=(int)TradeGood.Sword;
                int swords=stock.swords;
                stock.inbound[n]=3;stock.due[n]=w.Now;
                w.Unload(stock);
                Check(stock.inbound[n]==3 && stock.swords==swords && w.SkyName=="嵐" && w.WeatherIndex==2,"storm blocks deliveries");
                Tick(w,108);
                Check(!w.Storming && stock.inbound[n]==0 && w.Data.imports>=3,"resumption of deliveries");
            }
        }
        Check(g.TryEvent(EventKind.Plague,0),"plague");
        var town=g.World;var first=town.PersonAt(town.Events.anchor);
        var unattended=Clone(town);
        var lonely=unattended.PersonAt(first.id);
        lonely.herb=lonely.tended=false;lonely.feverUntil=unattended.Now+World.Hz;
        unattended.Events.random=1;
        var treated=Clone(unattended);var safe=treated.PersonAt(first.id);
        safe.tended=safe.herb=true;
        Tick(unattended,1);Tick(treated,1);
        Check(!lonely.Alive && unattended.CanReturn(lonely) && lonely.cause==Cause.Plague &&
            safe.Alive && !safe.Sick && treated.Events.cured==1,"different outcomes under the same roll");
        Tick(town,12);
        Check(first.Sick && town.Events.patients>=2 && town.Living.Any(p=>p.nursing==first.id+1 || p.tended),
            "care response and second case");
        var returning=Clone(town);
        Tick(town,295);Tick(returning,295);
        Check(town.Events.active==EventKind.None && town.Events.cared>0 &&
            town.Events.patients==town.Events.cured+town.Events.casualties && town.Events.patients<=12 &&
            town.Living.All(p=>!p.Sick && p.nursing==0),"no permanent fever or stuck helpers");
        Check(town.Data.journal.Exists(e=>e.line.Contains("家族の") && e.line.Contains("発症")) &&
            town.Data.journal.Exists(e=>e.line.Contains("近くにいた") && e.line.Contains("発症")) &&
            town.Data.journal.Exists(e=>e.fact==Fact.Aid && e.line.Contains("看病")),"both links and care are recorded");
        Check(town.Events.random==returning.Events.random && town.Events.cared==returning.Events.cared &&
            town.Events.cured==returning.Events.cured && town.Events.casualties==returning.Events.casualties,
            "care survives mid-visit save");
        foreach(Cause reason in new[]{Cause.Quake,Cause.Storm,Cause.Plague})
        {
            var world=new World(Scenario.Chapel);
            var patient=world.Mage;var priest=world.OnCall();var carrier=world.Hero;
            world.Die(patient,reason);
            Check(world.CanReturn(patient) && !world.Resurrect(patient,priest),"dead still needs transport");
            patient.carrier=carrier.id;carrier.rescuing=patient.id;
            Check(world.BringToChurch(patient,carrier),"physical transport "+reason);
            var funds=world.Wallet(patient);
            funds.gold=49;
            Check(!world.Resurrect(patient,priest) && funds.gold==49,"insufficient funds "+reason);
            world.Data.tick=patient.diedAt+3*World.DayTicks;
            Check(world.CanReturn(patient),"day three inclusive");
            world.Data.tick++;
            Check(!world.CanReturn(patient),"expires after day three");
            world.Data.tick--;funds.gold=50;
            Check(world.Resurrect(patient,priest) && patient.Alive && funds.gold==0 && patient.cause==Cause.None,
                "50G paid to the priest "+reason);
        }
        g.EndTrial();
    }

    static void InvaderChecks()
    {
        var g=new Game(Scenario.Kingdom);
        for(int side=1;side<=2;side++)
        {
            bool dark=side==2;
            Check(g.TryEvent(EventKind.Incursion,side),"border action");
            var w=g.World;var c=w.ForeignColumn;
            var lead=w.PersonAt(c.leader);
            var from=lead.Ground;
            Check(c.targetFort==dark && c.roster.Count==3 && c.roster.All(id=>w.PersonAt(id).foreigner &&
                !w.CanEnlist(w.PersonAt(id))) && w.Living.Any(p=>p.defending==c.id && p.army==dark),"independent army and automatic defence");
            Check(!w.AutoAttack(false) && !w.AutoAttack(true) && !w.TrucePending,"both courts neutral");
            Tick(w,3);
            Check(lead.Ground.Distance(from)>1 && !c.intercepted,"marched on the map");
            for(int i=0;i<World.Hz*33 && lead.battle<0;i++)w.Step();
            Check(lead.battle>=0 && c.intercepted && c.stage==Journey.Engage,"real interception");
            var fight=w.Data.encounters[lead.battle];
            Check(fight.right.All(id=>w.PersonAt(id).army==dark && !w.PersonAt(id).foreigner) &&
                fight.right.Any(id=>w.PersonAt(id).Ground.Distance(lead.Ground)<3.6f),"the threatened side meets the raiders");
            var loaded=Clone(w);var copy=loaded.ForeignColumn;
            int food=0,gold=0;
            bool retreat=false;
            for(int i=0;i<World.Hz*170 && w.Events.active!=EventKind.None;i++)
            {
                if(c.stage==Journey.Going && c.waypoint==1)
                {
                    food=w.Stores(dark);gold=w.Wallet(dark?w.Ruler:w.King).gold;
                }
                w.Step();loaded.Step();
                if(c.stage==Journey.Returning && !retreat && c.seizedFood>0)
                {
                    retreat=true;
                    Check(w.Stores(dark)+c.seizedFood==food && w.Wallet(dark?w.Ruler:w.King).gold+c.seizedGold==gold,
                        "loot debited once from the target");
                    Check(c.seizedGold==w.Wallet(lead).gold && lead.Ground.Distance(from)>5,"physical retreat with the loot");
                }
            }
            Check(c.stage==copy.stage && c.seizedFood==copy.seizedFood && c.seizedGold==copy.seizedGold &&
                w.Events.active==EventKind.None && loaded.Events.active==EventKind.None,
                "battle resolves identically after loading");
            Check(!w.AutoAttack(false) && !w.AutoAttack(true) && w.ForeignColumn==null &&
                !w.Data.people.Exists(p=>p.defending==c.id) && !w.Living.Any(p=>p.foreigner),"stand down, no court policy change");
            if(dark)
                Check(retreat && c.seizedFood>0 && c.seizedGold>0 && c.stage==Journey.Complete &&
                    c.roster.All(id=>w.PersonAt(id).act==Intent.Abroad && w.PersonAt(id).cause==Cause.None) &&
                    w.Data.journal.Exists(e=>e.fact==Fact.Outcome && e.line.Contains("引き揚げ")),"raid returns over the border");
            else Check(c.stage==Journey.Lost && c.seizedGold==0 && c.seizedFood==0 &&
                w.Data.journal.Exists(e=>e.fact==Fact.Outcome && e.line.Contains("退けた")),"defenders can repel the raid");
            Check(Clone(w).ForeignColumn==null,"save after incursion");
            var target=new World(Scenario.Kingdom);
            target.Court.stores=dark?0:96;target.Data.army.supplies=dark?96:0;
            foreach(var p in target.Living)if(p.army==dark)p.manual=true;
            Check(target.StartEvent(EventKind.Incursion) && target.ForeignColumn.targetFort==dark,
                "independent targeting of exposed reserves");
        }
        g.EndTrial();
    }

    static void CheckWelcome(World original,Person newborn)
    {
        var w=Clone(original);
        var baby=w.PersonAt(newborn.id);
        var parent=w.PersonAt(baby.mother);
        var adult=new Lune.Art.Walker(parent);
        var child=new Lune.Art.Walker(baby);
        var palms=adult.pieces.Where(piece=>piece.mesh.label=="Fingers").ToArray();
        float error=0,step=0;
        for(int t=0;t<World.WelcomeSeconds*World.Hz;t++)
        {
            var previous=child.Hip;
            adult.Pose(w,1f/World.Hz,.25f);child.Pose(w,1f/World.Hz,.25f);
            if(t>0)step=Math.Max(step,(child.Hip-previous).Length());
            var pose=new Lune.Art.CradlePose(w,parent,baby,.25f);
            if(pose.release<=0)
            {
                for(int i=0;i<2;i++)error=Math.Max(error,
                    (palms[i].World(Lune.Art.Draw.Y(-.064f))-pose.Support(2*i-1)).Length());
                error=Math.Max(error,(pose.feet-child.Hip).Length());
            }
            if(t==World.Hz*5)
            {
                var next=Clone(w);
                var copy=new Lune.Art.Walker(next.PersonAt(baby.id));
                copy.Pose(next,0,.25f);
                Check(Lune.Art.Indoors.InArms(parent,baby) && (adult.Eye-child.Eye).Length()>.20f &&
                    (child.Eye-copy.Eye).Length()<.001f,"marked child resumes at the same point in the parent's arms");
            }
            w.Step();
        }
        Check(error<.0001f && step<.085f,"both hands support the swaddle through the rocking gesture");
        Check(!Lune.Art.Indoors.InArms(parent,baby) && baby.Alive && baby.guardian==parent.id,
            "ordinary childcare resumes after the blessing");
    }

    static void LegendChecks()
    {
        var g=new Game(Scenario.Morning);
        Check(!g.World.ChangeJob(g.World.Hero,Profession.Hero),"no ordinary path to hero");
        foreach(var origin in new[]{LegendOrigin.Calling,LegendOrigin.Deed,LegendOrigin.Birth})
        {
            Check(g.TryEvent(EventKind.Legend,(int)origin),"legend "+origin);
            var w=g.World;var p=w.PersonAt(w.Events.anchor);
            if(origin==LegendOrigin.Birth)
            {
                Check(p.Infant && p.age==0 && !p.Champion && p.mother>=0 && p.father>=0 &&
                    w.Data.journal.Exists(e=>e.fact==Fact.Birth && e.who==p.id),"actual newborn in a household");
                CheckWelcome(w,p);
                Tick(w,65);
                Check(!w.StartEvent(EventKind.Legend),"cannot replace the living bearer");
                w=Clone(w);p=w.PersonAt(p.id);
                p.age=17;p.nextBirthday=w.Now+1;
                Tick(w,.1);
                Check(p.age==18 && p.awakenedAt>0,"awaken at adulthood");
            }
            else
            {
                if(origin==LegendOrigin.Calling)Check(p.age>=18 && p.age<=30,"young adult");
                else Check(p.lastDeed>0 && w.Data.journal.Exists(e=>e.fact==Fact.Revive),"recognise the rescue");
            }
            Check(p.Champion && !p.army && p.dream==Dream.DefeatKing && p.equipped &&
                w.CanUse(p,Skill.Sunblade) && w.CanUse(p,Skill.Aegis) && !w.CanUse(p,Skill.Parry) &&
                !w.CanEnlist(p),"hero profession, skill separation and mission");
            var frozen=Clone(w);var marked=frozen.PersonAt(p.id);
            Check(marked.legend==origin && marked.Champion && marked.awakenedAt==p.awakenedAt,"restore awakened hero");
            if(origin!=LegendOrigin.Birth)
            {
                Company party=null;
                for(int i=0;i<120*World.Hz && party==null;i++)
                {
                    w.Step();
                    if(w.Party(p) is Company team && team.mission==Mission.Castle && team.leader==p.id &&
                        team.stage==Journey.Going)party=team;
                }
                Check(party!=null && party.roster.Count>=2 && party.roster.Count<=4 && !w.AutoAttack(false) &&
                    party.roster.All(id=>w.PersonAt(id).dream==Dream.DefeatKing),"volunteers for a castle expedition "+origin);
                Check(w.Living.All(other=>other.priorDream==0 || party.roster.Contains(other.id)),
                    "only confirmed volunteers receive the shared goal");
                var friend=party.roster.Select(w.PersonAt).First(q=>q.priorDream>0);
                var mission=Clone(w);var member=mission.PersonAt(friend.id);
                Check(member.priorDream==friend.priorDream && member.dream==Dream.DefeatKing,"preserve a volunteer's goal");
                for(int i=0;i<520*World.Hz && member.party>=0;i++)mission.Step();
                Check(member.party<0 && member.priorDream==0 && member.dream!=Dream.DefeatKing,
                    "a volunteer resumes their own life after returning "+origin);
            }
        }
        g.EndTrial();
    }

    static void MoonChecks()
    {
        var g=new Game(Scenario.Kingdom);
        Check(g.TryEvent(EventKind.RedMoon,0),"red moon");
        var w=g.World;var s=w.Events;
        var mage=w.Mage;
        Check(w.Hour==18 && s.until-s.started==World.DayTicks/2 && w.SkyName=="赤い月","one night");
        Check(w.MagicPower(mage,31)==31,"ordinary spells unmodified");
        mage.species=Species.Demon;
        int capacity=mage.maxMP;
        int fullPower=w.Power(mage);
        s.active=EventKind.None;int normalPower=w.Power(mage);s.active=EventKind.RedMoon;
        Check(fullPower==normalPower+mage.intellect*3+9,"magic affects effective battle strength");
        Check(w.MagicPower(mage,31)==62 && !mage.army && mage.maxMP==capacity,"species, not affiliation");
        var saved=Clone(w);
        Check(saved.Crimson && saved.MagicPower(saved.Mage,31)==62 && saved.Events.until==s.until,"red moon survives save");
        Tick(w,449.95);
        Check(w.Crimson && w.Now==s.until-1,"through the night");
        w.Step();
        Check(w.Hour==6 && !w.Crimson && w.MagicPower(mage,31)==31 && mage.maxMP==capacity &&
            s.active==EventKind.None && w.Data.journal.Exists(e=>e.fact==Fact.Outcome && e.line.Contains("夜が明け")),
            "dawn restores effective power");
        var t=new World(Scenario.Continent);
        Check(t.StartEvent(EventKind.RedMoon) && t.Towns.All(local=>local.Crimson),"same moon over every region");
        g.EndTrial();
    }
}
