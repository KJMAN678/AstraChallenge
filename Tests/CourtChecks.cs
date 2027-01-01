using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Art;
using Lune.Play;
using static Lune.Art.Draw;
using V=System.Numerics.Vector3;

static partial class Program
{
    // Exercise the same simulation clock as the game. Do not force wars,
    // marriages or deaths to reach a target count. Report what actually occurred.
    static int CourtYears(string[] args)
    {
        int years=args.Length>1?int.Parse(args[1]):85;
        int seed=args.Length>2?int.Parse(args[2]):91623;
        if(years<=0)throw new ArgumentOutOfRangeException(nameof(years));
        var w=new World(Scenario.Kingdom,seed);
        var c=w.Court;
        var ceremonies=new HashSet<int>();
        int sovereign=-1,previous=0,births=0,adoptions=0,adoptedMonarchs=0,dragons=0,nests=0,sorties=0,visits=0,declines=0,heirs=0;
        long vacant=0,interim=0,absent=0,maxAbsent=0,leave=0,bunks=0,away=0;
        long finish=(long)years*World.YearTicks;
        while(w.Now<finish)
        {
            w.Step();
            if(w.Now%World.Hz!=0)continue;
            if(c.king<0)vacant++;
            if(w.Regency)interim++;
            if(w.Ruler==null)absent++;else absent=0;
            maxAbsent=Math.Max(absent,maxAbsent);
            if(sovereign!=c.king || w.Now%(10*World.YearTicks)==0)
            {
                sovereign=c.king;
                Console.WriteLine($"COURT year={w.Now/(double)World.YearTicks:F2} alive={w.Living.Count} monarch={c.sovereigns} {w.King?.name} heirs={w.Successors().Count} demon_crowns={w.Data.army.crowns} raids={w.Data.army.attacks} meetings={c.royal.meetings}/{c.black.meetings} nests={nests}");
            }
            if((c.royal.Active && c.royal.called<w.Now-World.Hz*100) ||
               (c.black.Active && c.black.called<w.Now-World.Hz*100))
                throw new InvalidOperationException("Council never adjourned at "+w.Now);
            if(w.Stores(false)<0 || w.Stores(true)<0 || c.royal.protectedStores<0 || c.black.protectedStores<0 ||
               c.royal.protectedStores>w.Stores(false) || c.black.protectedStores>w.Stores(true))
                throw new InvalidOperationException("Ration ledger at "+w.Now);
            for(;previous<w.Data.journal.Count;previous++)
            {
                var e=w.Data.journal[previous];
                if(e.fact==Fact.Birth)
                {
                    var newborn=w.PersonAt(e.who);
                    if(newborn.royal)births++;
                    if(newborn.form==BeastKind.Dragon){dragons++;if(newborn.mother>=0)nests++;}
                }
                if(e.fact==Fact.Duty && !w.PersonAt(e.who).army && e.line.Contains("へ進軍"))sorties++;
                if(e.fact==Fact.Adoption)
                {
                    adoptions++;
                    var ward=w.PersonAt(e.other);
                    Check(ward.royal && ward.AdoptedBy(e.who) && e.time<=w.Now,"recorded adoption");
                    Console.WriteLine($"ADOPTION year={e.time/(double)World.YearTicks:F2} parent={w.PersonAt(e.who).name} child={ward.name} age={ward.age} fromTown={ward.mother>=0 || ward.father>=0}");
                }
                if(e.fact==Fact.Crown && w.PersonAt(e.who).royal && e.line.Contains("代国王"))
                {
                    heirs++;
                    if(w.PersonAt(e.who).Adopted)adoptedMonarchs++;
                }
                if(e.fact==Fact.Coronation)
                {
                    Check(ceremonies.Add(e.who) && w.PersonAt(e.who).royal && e.participants.Length<=4 &&
                        e.place.Distance(Coronation.Dais)<.01f,"one ceremony for a real ruler");
                }
                if(e.fact==Fact.Word && e.line.Contains("が城で"))visits++;
                if(e.fact==Fact.Word && e.line.Contains("の誘いを断った"))declines++;
            }
            if(w.Now%(8*World.Hz)!=0)continue;
            foreach(var p in w.Living)
            {
                if(!w.Soldier(p))continue;
                if(w.OnLeave(p) && p.act==Intent.Play && p.pos.z<8)leave++;
                if(p.act!=Intent.Sleep || !w.Available((int)Place.Castle))continue;
                if(Town.CourtAt(p.pos,w.PassableSites)==CastlePlan.Royal)bunks++;
                else if(away++==0)
                    Console.WriteLine($"FIRST_AWAY year={w.Now/(double)World.YearTicks:F4} name={p.name} pos={p.pos} inside={p.inside} start={p.begun} rebuilt={w.Data.rebuilt}");
            }
        }
        Check(heirs==c.sovereigns-1 && ceremonies.Count<=heirs,"one recorded accession and at most one public ceremony per ruler");
        Console.WriteLine($"COURT_YEAR PASS years={years} seed={seed} living={w.Living.Count} monarchs={c.sovereigns} ceremonies={ceremonies.Count} royal_births={births} adoptions={adoptions} adopted_monarchs={adoptedMonarchs} vacant_s={vacant} regency_s={interim} longest_demon_vacancy_s={maxAbsent}");
        Console.WriteLine($"KINGDOM councils={c.royal.meetings} sorties={sorties} relief={c.royal.reliefMeals} barracks_samples={bunks} away_samples={away} town_leave_samples={leave}");
        Console.WriteLine($"OBSIDIAN councils={c.black.meetings} raids={w.Data.army.attacks} relief={c.black.reliefMeals} eggs={w.Data.army.eggs} dragons={dragons} with_parent={nests} gatherings={visits} refused={declines}");
        return 0;
    }

    static void CourtChecks()
    {
        CastleStories();
        OverviewChecks();
        TruceChecks();
        PalaceRoutes();
        PalaceSiege();
        PalaceSuccession();
        CeremonyChecks();
        Adoption();
        RoyalCounsel();
        CouncilOrders();
        FrontierPatrol();
        CourtLife();
        ThroneMotion();
        CourtMotion();
        PalaceControls();
    }
    static void PalaceRoutes()
    {
        var w=new World(Scenario.Council);
        var steps=new List<Spot>();
        var destinations=new List<Spot>{Town.Door(3),Town.Start,Town.Citadel,CastlePlan.Kennel,CastlePlan.Lair,
            CastlePlan.Perch,World.ShellMark,World.HatchMark,World.KeeperMark};
        foreach(var a in new[]{CastlePlan.Royal,CastlePlan.Black})
        {
            destinations.AddRange(new[]{a.Chair,a.Speaker,a.Guest,a.throne,a.training,a.gate});
            for(int i=0;i<8;i++)
            {
                if(i<6)destinations.Add(a.Seat(i));
                if(i<4)destinations.Add(a.FamilyBed(i));
                destinations.Add(a.Bed(i));
            }
            Check(!w.OpenRoute(a.gate,a.table,steps),"furniture blocks travel");
            Check(!Town.Clear(a.Speaker,a.Guest,w.PassableSites),"no shortcut across the table");
        }
        foreach(var start in destinations)foreach(var end in destinations)
        {
            Check(w.OpenRoute(start,end,steps),"interior route "+start+" → "+end);
            var previous=start;
            foreach(var v in steps)
            {
                Check(Town.Walkable(v,w.PassableSites)&&Town.Clear(previous,v,w.PassableSites),"leg "+previous+" → "+v);
                previous=v;
            }
            Check(previous.Distance(end)<.01f,"interior destination");
            foreach(var a in new[]{CastlePlan.Royal,CastlePlan.Black})
                if(Town.CourtAt(start)==a && Town.CourtAt(end)!=a)Check(steps.Contains(a.gate),"exit through gate");
        }
        Check(!CastlePlan.Black.Free(CastlePlan.Nest) && !CastlePlan.Black.Free(CastlePlan.Feeding) &&
            !CastlePlan.Black.Free(CastlePlan.Perch+new Spot(0,.88f)),"volcanic nest, trough and roost are obstacles");
        Check(w.Count==75 && w.King!=w.Ruler && w.King.royal && w.Ruler.army,"separate kingdoms");
        var old=new World(Scenario.Kingdom);
        old.Data.court=null;
        var existing=old.Data.people.Select(p=>(p.name,p.species,p.father,p.family,p.spouse)).ToArray();
        var restored=Clone(old);var loaded=Clone(restored);
        Check(existing.SequenceEqual(restored.Data.people.Take(existing.Length).Select(p=>(p.name,p.species,p.father,p.family,p.spouse))) &&
            restored.Count==loaded.Count && restored.Count==existing.Length+8 && loaded.Court.king==restored.Court.king,
            "legacy save upgraded only once without changing resident ids");
        var invalid=loaded.Data.CopyForSave();
        invalid.court.royal.speaker=invalid.people.Count;
        bool rejected=false;
        try{new World(invalid);}catch(ArgumentException){rejected=true;}
        Check(rejected && loaded.Court.royal.speaker<loaded.Count,"reject a dangling speaker without damaging live state");
        var village=new World(Scenario.Village);
        Check(village.IsRealm && village.King!=null && village.CallCouncil(true) && village.CallCouncil(false),"both councils in village");
        Console.WriteLine($"Courts • {destinations.Count*destinations.Count} routes, furniture, gate transitions, save migration and validation passed");
    }
    static void PalaceSiege()
    {
        var w=new World(Scenario.Council);
        int palace=(int)Place.Castle;
        var king=w.King;
        Tick(w,3);
        var guard=w.PersonAt(5);var visitor=w.PersonAt(4);
        guard.pos=CastlePlan.Royal.Bed(1);w.SetAct(guard,Intent.Sleep,120);
        var spouse=w.PersonAt(king.spouse);spouse.pos=CastlePlan.Royal.Seat(2);w.SetAct(spouse,Intent.Mess,30);
        Check(w.Go(visitor,Intent.Travel,CastlePlan.Royal.Seat(0)),"incoming visitor");
        Check(w.Court.royal.Active && w.Destroy(palace,w.Ruler),"raid interrupts council");
        Check(!w.Court.royal.Active && visitor.Reached && visitor.act==Intent.Rest,"incoming trip cancelled immediately");
        foreach(var evacuee in new[]{guard,spouse,king,w.Captain})
            Check(!evacuee.Reached && evacuee.target.z<=CastlePlan.Royal.gate.z && evacuee.act==Intent.Rest,
                "evacuate council, supper and bunks "+evacuee.name);
        Tick(w,3);
        Check(!w.Court.royal.Active && w.Court.royal.meetings==0 && !w.CallCouncil(false) &&
            w.Wallet(king).evacuatedFrom==palace && !w.AtPalace(king),"court evacuates and cancels debate");
        w=Clone(w);
        king=w.King;
        Check(w.Possess(king.id) && !w.MayCommand(king),"ruined table cannot issue orders");
        guard=w.PersonAt(guard.id);guard.pos=Town.At(Place.Inn);w.SetAct(guard,Intent.Sleep,200);guard.inside=0;
        Check(w.RestoreBuilding(palace,w.PersonAt(3)) && w.MayCommand(king) &&
            w.AtPalace(king) && king.home.Distance(CastlePlan.Royal.FamilyBed(0))<.01f,"return to the rebuilt palace");
        Check(guard.act==Intent.Travel && guard.plan==Intent.Sleep && guard.inside<0 &&
              Town.CourtAt(guard.target,w.PassableSites)==CastlePlan.Royal,"guards return from emergency shelter");
        Tick(w,5);
        foreach(var resident in w.Living)
            Check(Town.Walkable(resident.Ground,w.PassableSites),"clear of rebuilt walls "+resident.name);
    }
    static void RoyalCounsel()
    {
        // Same people, stocks and report. Isolate each factor behind a different response.
        Briefing Session(int trust,int defeats,float empathy)
        {
            var w=new World(Scenario.Council);
            w.King.courage=.61f;w.King.empathy=empathy;w.Captain.courage=.96f;
            w.King.Relationship(w.Captain.id,true).affinity=trust;
            w.Court.royal.setbacks=defeats;
            Tick(w,World.CouncilSeconds);
            return w.Court.royal;
        }
        var trusted=Session(100,0,0);
        var doubted=Session(0,0,0);
        var beaten=Session(100,10,0);
        var compassionate=Session(100,0,1);
        Check(trusted.decision.Contains("進軍") && trusted.military>doubted.military && doubted.decision.Contains("守備"),
            "trust in a bold captain can change a march to a defence");
        Check(trusted.military>beaten.military && beaten.decision.Contains("守備"),"recent setbacks favour defence");
        Check(compassionate.military<doubted.military && compassionate.protectedStores>trusted.protectedStores,
            "empathy protects rations for children and injured residents");
    }
    static void PalaceSuccession()
    {
        var w=new World(Scenario.Kingdom);
        var king=w.King;var queen=w.PersonAt(king.spouse);
        var family=w.Successors().OrderByDescending(x=>x.age).ToArray();
        var elder=family[0];var little=family[1];
        Check(queen.spouse==king.id && family.Length==2 && elder.age==15 && little.age==3 &&
            family.All(p=>p.family==king.family && p.father==king.id && p.mother==queen.id),"four royal residents");
        var baby=w.Birth(queen,king);
        Check(baby.royal && w.Successors().Contains(baby) && !w.Successors(false).Contains(baby),"bloodline at birth");
        w.Die(king,Cause.Age);
        Check(w.Interregnum && !w.Regency && w.Regent()==queen && w.Captain!=null,"vacant throne for children");
        var caretaker=Clone(w);
        var partner=caretaker.PersonAt(queen.id);
        caretaker.PersonAt(king.id).diedAt=caretaker.Now-World.DayTicks*4;
        caretaker.RememberLostPartners();
        Check(partner.spouse<0 && caretaker.Regent()==partner && !partner.royal && caretaker.CallCouncil(false) &&
            caretaker.Court.royal.speaker==caretaker.Captain.id,"parent and captain stay in office after mourning");
        Tick(caretaker,51);
        Check(caretaker.King==null && caretaker.Court.royal.meetings==1 && caretaker.Court.royal.reason.Contains("合議"),"rule jointly");
        elder.age=17;elder.nextBirthday=1;w.Step();Tick(w,1);
        Check(elder.Adult && w.King==elder && w.Court.sovereigns==2,"crown when eligible");
        var consort=w.AddResident("リオ",22,Profession.Mage,Species.Human,false,Town.Start,0,130,Dream.Family);
        elder.partnerInLove=consort.id;consort.partnerInLove=elder.id;
        Check(w.Propose(elder,consort,true,true),"marriage after accession");
        var grandchild=w.Birth(elder,consort);
        Check(grandchild.royal && w.AtPalace(grandchild) && !consort.royal,"title follows descendants, not marriage");
        grandchild.age=18;little.age=21;
        foreach(var p in w.Living)
        {
            if(!p.Adult || p.army || p.IsCreature || p==w.King)continue;
            if(p!=grandchild)p.Relationship(grandchild.id,true).affinity=w.Soldier(p)?100:0;
            if(p!=little)p.Relationship(little.id,true).affinity=w.Soldier(p)?0:100;
        }
        var left=w.Confidence(grandchild);var right=w.Confidence(little);
        Check(left.Total==right.Total && left.guard==right.town && right.guard==left.town && left.Total==25,
            "constituencies count equally despite unequal population");
        grandchild.commandMerit=4;little.civilMerit=3;
        Check(w.Successors(false).First()==grandchild,"command and civil contributions count");
        w.Die(elder,Cause.Age);
        Check(w.King==grandchild && w.Court.sovereigns==3,"a trusted grandchild can beat an older royal");
        w=new World(Scenario.Kingdom);king=w.King;
        elder=w.Successors().First();elder.age=19;
        w.Die(king,Cause.Combat);
        Check(w.Regency && w.King==null && w.Court.king==king.id,"no instant succession after combat");
        var acting=Clone(w);
        Check(acting.CallCouncil(false) && acting.Court.royal.chair==acting.Regent().id,"regent presides");
        Tick(acting,48);
        Check(acting.Court.royal.meetings>0 && acting.King==null && acting.Regency,"cabinet operates during revival");
        w=Clone(w);king=w.PersonAt(w.Court.king);var priest=w.PersonAt(4);
        king.inChapel=true;king.pos=priest.pos=Town.At(Place.Church);priest.Stay();king.Stay();
        Check(w.Resurrect(king,priest) && w.King==king && w.Court.sovereigns==1 && !w.Regency,
            "restoration without double coronation");
        w.Die(king,Cause.Combat);king.rescueAfter=World.RevivalLimit+100;
        w.Data.army.nextCouncil=3*World.YearTicks;
        Tick(w,World.RevivalLimit/(double)World.Hz);
        Check(w.Regency && w.King==null && w.CanReturn(king),"the full three days are reserved");
        w.Step();
        Check(w.Data.journal.Any(e=>e.fact==Fact.Crown && e.who==elder.id && e.other==king.id) && w.King?.id==elder.id && !w.CanReturn(king) && !w.Regency,"expiry permits succession");
        w=new World(Scenario.Kingdom);
        foreach(var p in w.Successors())w.Die(p,Cause.Age);
        w.Die(w.PersonAt(w.King.spouse),Cause.Age);
        w.Die(w.King,Cause.Age);
        Check(w.King==null && w.Regent()==w.Captain && w.Successors().Count==0 && w.CallCouncil(false),
            "an empty family tree does not create a fictitious bloodline or stop the council");
        var deputy=w.PersonAt(w.Court.royal.speaker);
        Check(!w.Soldier(deputy) && !deputy.royal && deputy.Adult && !deputy.army,"town representative assists captain");
        Tick(w,80);
        Check(w.Interregnum && w.Court.royal.meetings==1 && w.Court.sovereigns==1,"stewardship is not accession");
        Console.WriteLine("Throne • family, marriage, third generation, 50/50 trust, minority, death, regency, revival and expiry passed");
    }
    static void Adoption()
    {
        var intro=new Game(Scenario.Legacy);
        intro.Frame(12,1280,800);
        Check(intro.Following==intro.World.Successors().Single().id,"the heir stays in frame after the audience");
        intro.Frame(50,1280,800);
        Check(intro.Following==intro.World.King.id,"still following the new monarch");
        intro.SetWorld(new World(Scenario.Legacy));intro.Frame(1,1280,800);
        intro.Input(1,650,450,0,0);intro.Input(0,690,430,0,0);intro.Input(2,690,430,0,0);
        intro.Frame(12,1280,800);
        Check(intro.Following<0,"a camera drag cancels the automatic follow");
        var w=new World(Scenario.Legacy);
        var king=w.King;var consort=w.PersonAt(king.spouse);
        Check(w.Successors().Count==0 && !w.Interregnum,"last monarch still on throne");
        Tick(w,5);
        var ward=w.Successors().Single();
        Check(ward.name=="ノエル" && ward.age==17 && ward.AdoptedBy(king.id) && ward.AdoptedBy(consort.id) &&
              ward.mother<0 && ward.father<0 && w.AtPalace(ward) && ward.togetherUntil>0 &&
              ward.Recalls(king.id,MemoryKind.Childhood) && king.Recalls(ward.id,MemoryKind.Parent),"adoption at audience");
        Check(w.Data.journal.Count(e=>e.fact==Fact.Adoption)==1 && !w.Successors(false).Contains(ward),"no early succession");
        var saved=w.Data.CopyForSave();saved.people[ward.id].adoptiveParents[0]=ward.id;
        bool invalid=false;
        try{new World(saved);}catch(ArgumentException){invalid=true;}
        Check(invalid && ward.AdoptedBy(king.id),"independent snapshot and invalid adoption rejected");
        w=Clone(w);ward=w.PersonAt(ward.id);king=w.King;
        Tick(w,30);
        Check(!king.Alive && w.Interregnum && !w.Regency && w.Regent()?.id==consort.id && ward.Child,
            "stewards wait for the adopted heir");
        w=Clone(w);ward=w.PersonAt(ward.id);
        Tick(w,26);
        Check(w.King==ward && ward.age==18 && w.Court.sovereigns==2 &&
              w.Data.journal.Count(e=>e.fact==Fact.Adoption)==1,"one accession and time to start a family");
        var partner=w.AddResident("ナオ",23,Profession.Mage,Species.Human,!ward.female,Town.Start,0,30,Dream.Family);
        ward.partnerInLove=partner.id;partner.partnerInLove=ward.id;
        Check(w.Propose(ward,partner,true,true),"adopted monarch can marry");
        var grandchild=ward.female?w.Birth(ward,partner):w.Birth(partner,ward);
        Check(grandchild.royal && w.Successors().Contains(grandchild) && w.Relative(grandchild,king) &&
              w.CloseKin(grandchild,w.PersonAt(consort.id)),"royal title and family links continue through adoption");

        w=new World(Scenario.Kingdom);king=w.King;king.age=63;
        var oldHeirs=w.Successors();var original=oldHeirs[0];
        w.Die(oldHeirs[1],Cause.Age);
        Tick(w,1);
        Check(w.Successors().Single()==original && original.Child,"minor prevents adoption");
        w.Die(original,Cause.Combat);
        Tick(w,3);
        Check(w.CanReturn(original) && w.Data.people.All(p=>!p.Adopted),"a recoverable heir prevents adoption");
        original.inChapel=true;original.pos=Town.At(Place.Church);original.Stay();original.rescueAfter=w.Now;
        var priest=w.PersonAt(4);priest.pos=original.pos;w.SetAct(priest,Intent.Rest,3);
        Tick(w,1);
        Check(original.Alive && w.Successors().Single()==original && !w.Data.journal.Any(e=>e.fact==Fact.Adoption),
            "same tick revival is visible to the royal succession check");

        var mother=w.AddResident("エマ",37,Profession.Mage,Species.Elf,true,Town.Start,0,15,Dream.Family);
        var father=w.AddResident("ヨル",39,Profession.Smith,Species.Human,false,Town.Start,0,20,Dream.Family,mother.id);
        mother.spouse=father.id;father.spouse=mother.id;
        var local=w.Birth(mother,father);local.age=9;local.guardian=-1;var features=(int[])local.traits.Clone();
        w.Die(mother,Cause.Age);w.Die(father,Cause.Age);w.Die(original,Cause.Age);
        int before=w.Count;Tick(w,3);
        Check(w.Count==before && w.Successors().Single()==local && local.mother==mother.id && local.father==father.id &&
              local.AdoptedBy(king.id) && w.Relative(local,original) && w.Relative(local,father) && features.SequenceEqual(local.traits),
              "preserve a town child's birth parents and traits alongside the adoptive family");
        var game=new Game(Scenario.Kingdom);
        game.SetWorld(Clone(w));
        game.StartPreview(0,"palace","adoption",1280,800);game.Frame(0,1280,800);
        foreach(var role in new[]{"実母","実父","養母","養父"})
            Check(game.Hud.Exists(t=>t.text!=null && t.text.StartsWith(role,StringComparison.Ordinal)),"family tree label "+role);
        Console.WriteLine("Adoption • family links, minority, accession, descendant, same-tick revival, household, tree and save validation passed");
    }
    static void CouncilOrders()
    {
        var w=new World(Scenario.Council);
        var b=w.Court.royal;var child=w.PersonAt(b.pupil);
        Check(b.Active && b.seated==0 && w.PersonAt(b.speaker)==w.Captain && child.age==15,"family council opening");
        Tick(w,5.25);
        var restored=Clone(w);
        Tick(w,11);Tick(restored,11);
        Check(b.meetings==1 && !b.Active && child.commandMerit==2 && b.report.Contains("東") &&
            b.decision!="" && b.reason.Contains("信頼"),"report, apprenticeship and decision");
        Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(restored.Data,Json),"same council after save");
        var king=w.King;
        Check(!w.IssueOrders(king,Directive.Supply,-1,null,100),"no orders from observation");
        w=new World(Scenario.Kingdom);
        king=w.King;
        var guards=w.Living.Where(w.Soldier).Take(2).ToArray();
        var ids=guards.Select(p=>p.id).ToArray();
        Check(w.Possess(king.id) && !w.IssueOrders(king,Directive.Advance,World.Keep,new[]{ids[0],ids[0]},50) &&
            !w.IssueOrders(king,Directive.Defend,World.Hatchery,ids,65) && !w.IssueOrders(king,Directive.Supply,-1,null,101),
            "invalid plans rejected before changing anything");
        int start=w.Stores(false);
        Check(w.IssueOrders(king,Directive.Defend,(int)Place.Forge,ids,30),"royal order");
        Check(guards.All(p=>p.act==Intent.Watch && p.dutyStation==(int)Place.Forge && !p.Reached) &&
            w.Stores(false)==start && w.ArmyStores(false)==World.Portions(start,30),"watch order and conserved stores");
        w=Clone(w);king=w.King;Tick(w,42);
        Check(ids.All(id=>w.PersonAt(id).pos.Distance(Town.At(Place.Forge))<1.25f && w.PersonAt(id).onDuty),"physical garrison after save");
        Check(w.IssueOrders(king,Directive.StandDown,-1,ids,30) && ids.All(id=>w.PersonAt(id).posting==Posting.Free),"relieve both");
        start=w.Stores(false);
        Check(!w.IssueOrders(king,Directive.Advance,World.Field,ids,0),"relief cannot fund a march");
        Check(w.IssueOrders(king,Directive.Advance,World.Field,ids,80) && w.Stores(false)==start-4,"royal sortie cost");
        var team=w.Party(w.PersonAt(ids[0]));
        Check(team.mission==Mission.Woods && team.roster.SequenceEqual(ids) && team.stage==Journey.Going,"specific guards dispatched");
        w=new World(Scenario.Kingdom);
        var lord=w.Ruler;
        var party=new[]{20,21,24};
        Check(w.Possess(lord.id) && w.IssueOrders(lord,Directive.Defend,World.Hatchery,new[]{22},60),"defend nursery");
        Check(w.PersonAt(22).posting==Posting.Defend && w.PersonAt(22).dutyStation==World.Hatchery,"named defender");
        start=w.Stores(true);
        Check(!w.IssueOrders(lord,Directive.Advance,(int)Place.Forge,party,20) && w.Stores(true)==start,"no raid when food protected");
        Check(w.IssueOrders(lord,Directive.Advance,(int)Place.Forge,party,80) && w.Stores(true)==start-18,"funded raid");
        var raid=w.Party(w.PersonAt(20));
        Check(raid!=null && raid.roster.SequenceEqual(party) && raid.site==(int)Place.Forge,"orders choose exact party and site");
        Check(!w.IssueOrders(lord,Directive.Advance,3,party,100),"no duplicates");
        w=Clone(w);Tick(w,90);
        Check(w.Data.journal.Any(e=>e.fact==Fact.Raid && e.line.Contains("蹄鉄") && e.line.Contains("迫って")),"real approach to named town target");
        w=new World(Scenario.Kingdom);king=w.King;
        w.Court.stores=1;
        var wounded=w.PersonAt(5);wounded.hp=1;
        Check(w.Possess(king.id)&&w.IssueOrders(king,Directive.Supply,-1,null,0),"protect one relief portion");
        Tick(w,20);
        Check(w.Court.stores==0 && w.Court.royal.reliefMeals==1 && wounded.hp>1,"limited food helps a real patient");
        w=new World(Scenario.Council);king=w.King;
        w.Possess(king.id);w.IssueOrders(king,Directive.Supply,-1,null,80);Tick(w,18);
        Check(w.Court.royal.meetings==0 && !w.Court.royal.Active && king.manual && w.Court.royal.military==80,"possession cancels automated decisions");
        Console.WriteLine("Councils • report, trust, override, selected troops, march, defence, supply split and physical relief passed");
    }

    static void FrontierPatrol()
    {
        foreach(bool repel in new[]{false,true})
        {
            var w=new World(Scenario.Kingdom);
            var guard=w.PersonAt(5);
            guard.pos=World.Station(World.Field);guard.Stay();
            int target=(int)Place.Forge;
            Check(w.Possess(w.King.id) && w.IssueOrders(w.King,Directive.Defend,World.Field,new[]{guard.id},50),"watch meadow");
            var raid=w.LaunchRaid(target);
            Check(raid!=null,"raid launched");
            for(int i=0;i<World.Hz*82 && guard.battle<0;i++)w.Step();
            var e=w.Fight(guard);
            Check(e!=null && e.right.Contains(guard.id) && raid.waypoint==1 && e.left.SequenceEqual(raid.roster),
                "patrol intercepts an actual column");
            foreach(int id in repel?e.left:e.right)w.PersonAt(id).hp=0;
            w.ResolveEncounter(e);
            Check(!w.Destroyed(target) && (repel?raid.stage==Journey.Lost:raid.stage==Journey.Going && raid.waypoint==0),
                "no remote damage at interception");
            if(repel)continue;
            for(int i=0;i<World.Hz*80 && raid.waypoint>=0;i++)w.Step();
            Check(raid.waypoint==-1 && raid.site==target && !w.Destroyed(target),"victors still need to reach the forge");
        }
        var s=new World(Scenario.Kingdom);
        var infant=s.AddResident("フー",1,Profession.Guard,Species.Demon,false,Town.Den,0,10,Dream.Family);
        infant.army=true;infant.traits[2]=50;
        Check(!s.Candidates(4).Contains(infant.id) && !s.RaidReady(infant),"dependents cannot hold up a duel");
        infant.age=18;
        Check(s.Candidates(4).Contains(infant.id),"growing up restores eligibility");
        Console.WriteLine("Patrol • intercept, repel, break through, continue to the ordered facility and succession eligibility passed");
    }

    static void CourtLife()
    {
        var w=new World(Scenario.Kingdom);
        var guard=w.PersonAt(5);
        Check(w.Possess(guard.id) && w.DirectAction(Intent.Sleep),"guard heads to bed");
        Check(Enumerable.Range(0,8).Any(i=>guard.target.Distance(CastlePlan.Royal.Bed(i))<.02f),"bunk in the castle");
        var king=w.King;
        w=new World(Scenario.Kingdom);
        guard=w.Captain;king=w.King;
        guard.tired=.9f;
        Check(!w.InviteAtCourt(king,guard,Intent.Audience) && guard.gathering<0 && w.Data.journal.Last().line.Contains("断った"),"invitation declined");
        guard.tired=.2f;guard.hunger=.58f;
        guard.Relationship(king.id,true).affinity=100;
        Check(w.InviteAtCourt(king,guard,Intent.Mess) && guard.gathering==king.id,"shared supper accepted");
        for(int i=0;i<420 && king.togetherUntil==0;i++)w.Step();
        Check(king.togetherUntil>0 && guard.togetherUntil==king.togetherUntil && guard.meals>0 &&
            king.meals>0 && guard.pos.Distance(king.pos)>.75f && guard.hunger<.1f,"conversation over real food at distinct seats");
        w=Clone(w);Tick(w,15);
        Check(w.Captain.gathering<0 && w.King.gathering<0,"resume independent activities");
        w=new World(Scenario.Hatchling);
        int oldCount=w.Count;
        var keeper=w.PersonAt(w.Court.keeper);
        var parent=w.PersonAt(w.Court.dragon);
        Check(parent.form==BeastKind.Dragon && keeper.job==Profession.Tamer && w.NestActive &&
            parent.act==Intent.Nest && keeper.act==Intent.Nest && w.Court.hatchling==-1,"both watch over an unhatched egg");
        Tick(w,4.95);var copy=Clone(w);
        Check(copy.Count==oldCount && copy.Court.hatchling<0,"no early hatch");
        Tick(w,6);Tick(copy,6);
        var baby=w.PersonAt(w.Court.hatchling);
        Check(baby!=null && baby.mother==parent.id && baby.raisedBy==keeper.id && baby.form==BeastKind.Dragon &&
            baby.age==0 && baby.pos.Distance(World.HatchMark)<.04f && baby.army && w.Count==oldCount+1,
            "one actual companion at the nest");
        Check(JsonSerializer.Serialize(copy.Data,Json)==JsonSerializer.Serialize(w.Data,Json),"identical hatch after saving mid-crack");
        w=Clone(w);Tick(w,7);
        Check(w.Count==oldCount+1 && !w.NestActive && w.PersonAt(baby.id).act!=Intent.Nest,"no duplication after saving at first contact");
        w=new World(Scenario.Kingdom);
        w.Data.army.nextCouncil=World.YearTicks;
        w.Court.blackInvitation=w.Court.nextEgg=World.YearTicks;
        var beasts=w.Living.Where(p=>p.IsCreature && p.army && p.deployed).ToArray();
        var beds=new Dictionary<BeastKind,Spot>();
        var meals=new Dictionary<BeastKind,Spot>();
        foreach(var b in beasts){b.tired=.92f;b.hunger=.75f;}
        for(int i=0;i<World.Hz*225;i++)
        {
            w.Step();
            foreach(var b in beasts)
            {
                if(b.act==Intent.Camp)beds[b.form]=b.pos;
                if(b.act==Intent.Eat)meals[b.form]=b.pos;
            }
        }
        Check(beds.Count>=3 && beds.Values.Distinct().Count()>=3 && meals.Count>=3 && meals.Values.Distinct().Count()>=3,
            "specialised beds and food stops");
        Console.WriteLine("Daily life • quarters, invitations, real meals, creature habitats, incubation, parent and tamer bonds passed");
    }
    static void ThroneMotion()
    {
        foreach(bool dark in new[]{false,true})
        {
            var w=new World(dark?Scenario.Morning:Scenario.Legacy);
            var ruler=dark?w.Ruler:w.King;
            var room=dark?CastlePlan.Black:CastlePlan.Royal;
            var seat=P(room.throne);
            var model=new Walker(ruler,true);
            void Seated(Walker actor,float scale)
            {
                var knees=actor.pieces.Where(m=>m.mesh.label=="Shin").ToArray();
                var boots=actor.pieces.Where(m=>m.mesh.label=="Foot").ToArray();
                var hands=actor.pieces.Where(m=>m.mesh.label=="Fingers").ToArray();
                Check(actor.Hip.Y>.67f && actor.Hip.Y<.72f && Math.Abs(actor.Hip.X-seat.X)<.01f,"centred on cushion");
                for(int i=0;i<2;i++)
                {
                    int side=1-2*i;
                    var ankle=actor.Ankle(i);
                    var knee=knees[i].position;
                    var socket=actor.Hip+X(.099f*scale*side);
                    var sole=boots[i].World(Y(-.104f));
                    var palm=hands[i].World(Y(-.064f))-seat;
                    Check((knee.X-seat.X)*side>(scale>=.99f?.29f:.15f) && (ankle.X-seat.X)*side>.29f*scale,
                        "knees and ankles splayed on "+room.dark+" throne");
                    Check(Math.Abs(V.Distance(knee,socket)-.42f*scale)<.001f &&
                          Math.Abs(V.Distance(knee,ankle)-.42f*scale)<.001f,"legs stay connected at natural lengths");
                    Check(Math.Abs(sole.Y-.014f)<.001f && sole.Z<seat.Z-.09f &&
                        (boots[i].World(Z(1)).X-ankle.X)*side>.45f,"boots planted on carpet with toes out");
                    Check(side*palm.X>.43f && side*palm.X<.57f && palm.Y>1.04f && palm.Y<1.13f &&
                        palm.Z>.09f && palm.Z<.23f,"hand supported by the armrest");
                }
            }
            model.Pose(w,2);
            Seated(model,1);
            var foot=model.Ankle(0);
            // Cover the zero-distance trip to the same seat and a full greeting.
            var hands=model.pieces.Where(m=>m.mesh.label=="Fingers").ToArray();
            var forearm=model.pieces.First(m=>m.mesh.label=="Forearm");
            var support=forearm.position;
            float height=hands[0].World(Y(-.064f)).Y;
            bool greeted=false;
            for(int i=0;i<World.Hz*(dark?27:6);i++)
            {
                w.Step();model.Pose(w,1f/World.Hz);
                Check(V.Distance(foot,model.Ankle(0))<.001f,"no standing up between duties on the throne");
                if(hands[0].World(Y(-.064f)).Y>height+.17f)
                {
                    Check(ruler.togetherUntil>w.Now && hands[1].World(Y(-.064f)).Y<height+.01f,
                        "welcome the guest on arrival with one hand");
                    Check(V.Distance(forearm.position,support)<.02f,"elbow remains on the rail during the greeting");
                    greeted=true;
                }
            }
            Check(greeted,"an audience retains the ruler's greeting");
            Seated(model,1);
            var saved=Clone(w);
            var heir=dark?saved.Ruler:saved.King;
            foreach(var race in new[]{Species.Demon,Species.Elf,Species.Dwarf})
            {
                heir.species=race;heir.female=race==Species.Dwarf;
                var reopened=new Walker(heir,true);
                reopened.Pose(saved,2);Seated(reopened,heir.Stature);
            }
            Check(w.Possess(ruler.id),"take control of seated sovereign");
            model.Pose(w,2);Seated(model,1);
            Check(w.Direct(room.throne+new Spot(0,-2.6f)),"walk away from throne");
            for(int i=0;i<World.Hz;i++){w.Step();model.Pose(w,1f/World.Hz);}
            Check(model.Hip.Y>.85f && V.Distance(model.Hip,seat)>1,"walking clears throne pose");
            ruler.pos=room.Seat(1);ruler.ClearApproach();w.SetAct(ruler,Intent.Mess,12);
            model.Pose(w,2);
            Check(V.Distance(model.Ankle(0),model.Ankle(1))<.25f,"normal seating in the dining hall");
        }
        Console.WriteLine("Thrones • both rulers, stillness, audiences, greetings, boots, armrests, stature, manual control and dining passed");
    }
    static void CourtMotion()
    {
        const int width=1280,height=800;
        var g=new Game(Scenario.Council);
        g.Input(5,0,0,0,'o');
        g.Frame(0,width,height);
        float min=float.PositiveInfinity,max=float.NegativeInfinity;
        for(int i=0;i<145;i++)
        {
            if(i>=23 && i<=86)
            {
                var pen=g.Drawables.Single(m=>m.visible && m.mesh.label=="Council · map pointer");
                var tip=pen.World(new V(0,-.702f,0))-P(CastlePlan.Royal.table);
                Check(tip.Y>.91f && tip.Y<1.67f && Math.Abs(tip.X)<1.6f && Math.Abs(tip.Z)<1.14f,"pointer over map "+tip);
                min=Math.Min(min,tip.X);max=Math.Max(max,tip.X);
            }
            g.Frame(.1,width,height);
        }
        Check(max-min>.12f,"officer indicates a route");
        g=new Game(Scenario.Hatchling);
        g.Input(5,0,0,0,'o');
        int touched=0;
        for(int i=0;i<166;i++)
        {
            g.Frame(.1,width,height);
            if(i<99 || i>129)continue;
            var noses=g.Drawables.Where(m=>m.visible && m.mesh.label=="Amber dragon")
                .Select(m=>m.World(new V(0,-.075f,.455f))).ToList();
            Check(noses.Count==2,"both dragons in view");
            if(V.Distance(noses[0],noses[1])<.025f)touched++;
        }
        Check(touched>=24,"young dragon reaches the mother");
        g=new Game(Scenario.Hatchling);
        g.Input(5,0,0,0,'o');
        g.StartPreview(11,"hatch","none",width,height);
        g.Frame(0,width,height);
        Check(g.Hud.Exists(t=>t.text=="よく頑張ったね。") && !g.Hud.Exists(t=>t.text=="早く顔が見たいな。"),
            "skipping past the hatch shows the keeper's current words");
        Console.WriteLine("Motion • captain points across the map and both snouts meet for a nuzzle");
    }

    static void PalaceControls()
    {
        const int width=1280,height=800;
        foreach(bool dark in new[]{false,true})
        {
            var game=new Game(dark?Scenario.Kingdom:Scenario.Council);
            game.Input(5,0,0,0,'o');
            var world=game.World;
            var leader=dark?world.Ruler:world.King;
            void DrawUI()=>game.Frame(0,width,height);
            void Left(float x,float y)
            {
                game.Input(1,x,y,0,0);game.Input(2,x,y,0,0);DrawUI();
            }
            void Choose(string label)
            {
                var item=game.Hud.Find(u=>u.kind==1 && u.text==label);
                Check(item.text==label,"UI missing "+label);
                Left(item.x+item.w*.5f,item.y+item.h*.5f);
            }
            if(dark)game.StartPreview(0,"fort","none",width,height);
            DrawUI();
            var who=game.Position(leader);
            game.Input(3,who.X,who.Y,0,0);DrawUI();
            Choose("憑依");
            Check(!leader.manual && world.Data.controlled==leader.id && game.Following==leader.id,"right click sovereign without interrupting duties");
            game.StartPreview(0,dark?"warchamber":"council","none",width,height);DrawUI();
            var table=game.Camera.Project(P((dark?CastlePlan.Black:CastlePlan.Royal).table,.93f));
            Left(table.X*width,table.Y*height);
            long stamp=world.Now;
            game.Frame(.5,width,height);
            Check(game.MenuVisible && stamp==world.Now && game.Hud.Exists(t=>t.text=="配給のみ"),"click table, pause time");
            Choose("自動攻撃  ON");
            Check(!world.AutoAttack(dark) && world.Now==stamp && game.MenuVisible,"policy changes directly at the table");
            var member=world.Living.First(p=>world.AvailableForOrders(p,dark));
            Choose(member.name);Choose("守備");Choose(dark?"竜の巣":"教会");Choose("30％");Choose("命令を下す");
            Check(!game.MenuVisible && member.dutyStation==(dark?World.Hatchery:(int)Place.Church) &&
                world.Council(dark).military==30,"committed map command");
            game.Frame(.1,width,height);
            Check(world.Now>stamp,"resume after planning");
        }
        Console.WriteLine("Controls • possess each monarch, click the table, select a unit, post it, divide stores and resume passed");
    }
}
