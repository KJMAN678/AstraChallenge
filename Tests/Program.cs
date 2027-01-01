using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Diagnostics;
using Lune;

static partial class Program
{
    static int assertions;
    static readonly JsonSerializerOptions Json=new JsonSerializerOptions { IncludeFields=true,IgnoreReadOnlyProperties=true };
    static int Main(string[] args)
    {
        try
        {
            if(args.Length>0 && args[0]=="--court-years")return CourtYears(args);
            if(args.Length>0 && args[0]=="--story-raids")return StoryRaids();
            if(args.Length>0 && args[0]=="--truce"){TruceChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--motion"){MotionChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--commands"){Controls();TargetChecks();Archiving();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--craft"){Trading();EnterpriseChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--coronation"){CeremonyChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--courts"){CourtChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--roofs"){RoofChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--events"){EventChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--exploration"){ExplorationChecks();Console.WriteLine($"PASS  {assertions} checks");return 0;}
            if(args.Length>0 && args[0]=="--spacing")return CheckStopSpacing(args);
            if(args.Length>0 && args[0]=="--ollama")return Ollama(args);
            if(args.Length>1 && args[0]=="--trace")return Trace(args);
            if(args.Length>1 && args[0]=="--economy")return Economy(args);
            if(args.Length>1 && args[0]=="--years")return Regions(args);
            var timer=Stopwatch.StartNew();
            Paths();
            Market();
            Timing();
            Controls();
            TargetChecks();
            Archiving();
            AutoSaveChecks();
            Trading();
            EnterpriseChecks();
            Living();
            Openings();
            Quests();
            ExplorationChecks();
            RoofChecks();
            EventChecks();
            Kin();
            Continuity();
            Stories();
            Performances();
            Sparring();
            MotionChecks();
            StandingChecks();
            MusicChecks();
            Army();
            Siege();
            CourtChecks();
            ChapelChecks();
            Minds();
            RegionalChecks();
            YearbookChecks();
            DevelopmentChecks();
            ProvisionChecks();
            RecoveryChecks();
            Additional(args);
            Console.WriteLine($"PASS  {assertions} checks   {timer.Elapsed.TotalSeconds:0.000}s");
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e.ToString());return 1;}
    }
    static partial void Additional(string[] args);
    static void Check(bool ok,string explain)
    {
        assertions++;
        if(!ok)throw new Exception("FAIL: "+explain);
    }
    static void Tick(World world,double seconds)
    {
        for(int i=0;i<(long)Math.Round(seconds*World.Hz);i++)world.Step();
    }
    static World Clone(World w)
    {
        var raw=JsonSerializer.Serialize(w.Data,Json);
        return new World(JsonSerializer.Deserialize<State>(raw,Json));
    }
    static void Paths()
    {
        var pts=new List<Spot> {Town.Start,Town.Customer,Town.Fountain+new Spot(0,-2),
            Town.Vendor,Town.Seat,Town.Greeting,Town.Exit,Town.Trail,Town.Wait,Town.Inn};
        pts.AddRange(Town.Houses.Select(h=>h.Door));
        var rng=new Random(1549);
        while(pts.Count<48)
        {
            var s=new Spot((float)rng.NextDouble()*50-20,(float)rng.NextDouble()*48-20);
            if(Town.Walkable(s))pts.Add(s);
        }
        var path=new List<Spot>();
        foreach(var a in pts)
        foreach(var b in pts)
        {
            Check(Town.Route(a,b,path),$"route {a} -> {b}");
            var prev=a;
            foreach(var p in path)
            {
                Check(Town.Clear(prev,p),$"intersects {prev} -> {p}");
                prev=p;
            }
            Check(prev.Distance(b)<.0001f,"ends at destination");
        }
        Check(!Town.Route(Town.Start,Town.Fountain,path),"no walking inside fountain");
        Check(!Town.Route(Town.Exit,new Spot(7,-1),path),"no walking on water");
        Console.WriteLine($"routes: {pts.Count*pts.Count} point pairs");
    }

    static void Market()
    {
        foreach(var scenario in new[]{Scenario.Morning,Scenario.Errand,Scenario.LowFunds,Scenario.SoldOut})
        {
            var w=new World(scenario);
            int MarketGold()=>w.Wallet(w.Hero).gold+w.Wallet(w.Seller).gold+w.Wallet(w.Mage).gold;
            int initial=MarketGold();
            Tick(w,7);
            if(scenario==Scenario.Errand)Check(w.Data.shop.sales==0 && !w.Open,"store closed");
            var copy=Clone(w);
            Tick(w,42);Tick(copy,42);
            Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),"save/restore determinism");
            bool sale=scenario==Scenario.Morning || scenario==Scenario.Errand;
            Check(w.Data.shop.swords==(scenario==Scenario.LowFunds?1:0),"stock count");
            Check(w.Data.shop.sales==(sale?1:0),"sale count");
            Check(w.Data.shop.revenue==(sale?80:0),"sales revenue");
            Check(w.Wallet(w.Hero).gold==(sale?20:scenario==Scenario.LowFunds?35:100),"wallet");
            Check(MarketGold()==initial && w.Wallet(w.Seller).gold==160+w.Data.shop.revenue,"market money conserved independently of castle wages");
            Check(w.Hero.equipped==sale && w.Data.groupLeft==sale && w.Data.crossed==sale && w.Data.atTrail==sale,"adventure depends on equipment");
            if(sale)
            {
                var actual=w.Data.journal.Where(x=>x.who<3 && x.fact!=Fact.Closed && x.fact!=Fact.Return).Select(x=>x.fact).ToArray();
                Check(actual.Take(7).SequenceEqual(new[]{Fact.Arrival,Fact.Sale,Fact.Gear,Fact.Friend,Fact.Departure,Fact.Crossing,Fact.Journey}),"coherent journey");
            }
            else Check(w.Data.journal.Count(x=>x.fact==Fact.Expensive||x.fact==Fact.Empty)==1,"no repeated refusal");
            Console.WriteLine($"{scenario}: {w.Wallet(w.Hero).gold}G  stock={w.Data.shop.swords}  sales={w.Data.shop.revenue}G  left={w.Data.groupLeft}");
            foreach(var e in w.Data.journal)Console.WriteLine($"  {e.time/(float)World.Hz,6:0.00}s  {e.line}");
        }
        var race=new World();
        Tick(race,6);
        Check(race.Hero.act==Intent.Pay,"exchange has started");
        race.Wallet(race.Hero).Debit(32);
        Tick(race,3);
        Check(!race.Hero.hasSword && race.Data.shop.sales==0 && race.Data.shop.swords==1,"check balance again at settlement");
        race.Wallet(race.Hero).Credit(25);
        Tick(race,30);
        Check(race.Data.atTrail,"retry after funds arrive");
        var closed=new World();
        Tick(closed,6);
        closed.SetAct(closed.Seller,Intent.Break,10);
        Tick(closed,3);
        Check(!closed.Hero.hasSword && closed.Hero.act==Intent.Wait,"closed while paying");
        Tick(closed,40);
        Check(closed.Data.shop.sales==1 && closed.Data.atTrail,"reopen produces one transaction");
    }
    static void Timing()
    {
        var clock=new Playback();
        var w=new World();
        clock.Rate=0; clock.Advance(w,900);Check(w.Now==0,"paused");
        foreach(int speed in Playback.Speeds.Skip(1))
        {
            long begin=w.Now;clock.Rate=speed;
            for(int i=0;i<900*60/speed;i++)clock.Advance(w,1/60d);
            Check(w.Now-begin==World.DayTicks,"speed "+speed);
        }
        clock.Advance(w,720);
        Check(w.Now==World.YearTicks,"calendar");
        Console.WriteLine("clock: pause, 1x, 2x, 5x, 10x; 12 days = 1 year");
    }
}
