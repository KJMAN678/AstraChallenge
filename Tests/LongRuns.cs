using System;
using System.Linq;
using System.Diagnostics;
using System.Text.Json;
using Lune;
using System.IO;
using Lune.Play;

static partial class Program
{
    static void DescribeHomes(World w)
    {
        var people=w.Towns.SelectMany(t=>t.Living).ToArray();
        var families=w.Towns.SelectMany(t=>t.Living.Where(p=>!p.IsCreature && !p.army).Select(t.Wallet).Distinct()).ToArray();
        int Kind(Housing h)=>families.Count(p=>p.housing==h);
        Console.WriteLine($"Resident households (no army / creatures) {families.Length}: owned={Kind(Housing.Own)}, renting={Kind(Housing.Rent)}, lodging={Kind(Housing.Lodging)}, emergency={families.Count(p=>p.evacuatedFrom>=0)}, with arrears={families.Count(p=>p.expensesDue!=0)}");
        int available=w.Towns.Sum(t=>Town.Homes.Count(t.Available)+Town.Homes.Count(i=>t.HasLoft(i)&&t.Available(i)));
        int occupied=families.Count(p=>p.house>0);
        int twins=0;
        foreach(var t in w.Towns)
        {
            var living=t.Living.Where(p=>!p.IsCreature && !p.army).Select(t.Wallet).Distinct().Where(p=>p.house>0).ToArray();
            twins+=living.GroupBy(p=>(p.house,p.upstairs)).Sum(group=>group.Count()-1);
        }
        Console.WriteLine($"Residential units={available}, upper flats={w.Towns.Sum(t=>Town.Homes.Count(t.HasLoft))}, occupied={occupied}, upstairs={families.Count(p=>p.house>0&&p.upstairs)}, shared unit conflicts={twins}");
        var yearly=families.Where(p=>p.ledger.Count==12 && p.ledger[0].day==w.Day-12).ToArray();
        Console.WriteLine($"Full 12-day accounts={yearly.Length}, no income={yearly.Count(p=>p.ledger.All(d=>d.revenue==0))}, incomplete={families.Length-yearly.Length}. Balances min/median/max={families.Min(p=>p.gold)}/{families.OrderBy(p=>p.gold).ElementAt(families.Length/2).gold}/{families.Max(p=>p.gold)}G");
        var jobs=Enum.GetValues<Profession>().Select(j=>$"{j}={people.Count(p=>p.CanWork && p.job==j)}");
        Console.WriteLine("All workers incl army: "+string.Join(", ",jobs)+$"; adult apprentices={people.Count(p=>p.Adult && !p.IsCreature && p.apprentice)}, children={people.Count(p=>p.Child && !p.IsCreature)}, seniors 64+={people.Count(p=>p.age>=64 && !p.IsCreature)}");
        int renters=w.Towns.Sum(t=>t.Data.arrivingHomes);
        int orphans=0;
        foreach(var place in w.Towns)
        foreach(var kid in place.Living)
            if(!kid.army && kid.Child && !place.Living.Any(p=>p.family==kid.family && p.Adult && !p.IsCreature))orphans++;
        Console.WriteLine($"Incoming households={renters}, living children without adult in household={orphans}");
        Console.WriteLine($"Rescue deliveries={w.Towns.Sum(t=>t.Data.rescued)}, revivals={w.Towns.Sum(t=>t.Data.revivals)}, now pending={w.Towns.Sum(t=>t.Data.people.Count(t.RescuePending))}, expired at church={w.Towns.Sum(t=>t.Data.people.Count(p=>p.inChapel && t.RecoveryOf(p)==RevivalStage.Expired))}");
        foreach(var t in w.Towns)
        {
            var homes=t.Living.Where(p=>!p.IsCreature && !p.army).Select(t.Wallet).Distinct().ToArray();
            var vacant=Town.Homes.Count(t.Available)+Town.Homes.Count(i=>t.HasLoft(i)&&t.Available(i))-homes.Count(p=>p.house>0);
            Console.WriteLine($"  {t.Region,2} {t.RegionName,-9} homes={homes.Length,3} lodging={homes.Count(a=>a.housing==Housing.Lodging),3} vacant={vacant,3} new={t.Data.newHomes,2} lofts={Town.Homes.Count(t.HasLoft),2} max arrears={homes.Select(p=>p.expensesDue).DefaultIfEmpty().Max(),5}G");
        }
    }
    static int Regions(string[] args)
    {
        int years=int.Parse(args[1]),seed=args.Length>2?int.Parse(args[2]):91623;
        int population=args.Length>3?int.Parse(args[3]):75;
        var w=new World(population switch{75=>Scenario.Kingdom,400=>Scenario.Provinces,1200=>Scenario.Continent,
            _=>throw new ArgumentException("Select population 75, 400, 1200")},seed);
        var towns=w.Towns;
        if(population!=w.Population)throw new Exception("invalid initial population");
        Console.WriteLine($"Headless C# • {years} years from {w.Population} in {towns.Count} settlements, seed={seed}, Hz={World.Hz} AI=rules, no drawing or LLM");
        Console.WriteLine($" yr  alive  folk  kids army jobs births ageDead adeaths revive raids crowns shops   money    facts    sim_s   heap_MiB  warnings");
        int lastDeaths=0;
        long highWater=0;
        int warnings=0;
        var elapsed=Stopwatch.StartNew();
        for(int year=0;year<=years;year++)
        {
            if(year>0)Tick(w,World.YearTicks/(double)World.Hz);
            var living=towns.SelectMany(t=>t.Living).ToList();
            var workers=living.Where(p=>p.CanWork && !p.army).ToList();
            int deaths=towns.Sum(t=>t.Data.journal.Count(e=>e.fact==Fact.Loss));
            var problems=towns.SelectMany(t=>t.Living.Where(p=>!Town.Walkable(p.pos,t.PassableSites) || p.hp<0 || t.Wallet(p).gold<0 ||
                (p.party<0 && p.battle<0 && !p.IsCreature && t.Now-p.lastDecision>World.DayTicks*2 && p.repairing<0))).ToList();
            var x=w.Data;
            highWater=Math.Max(highWater,Environment.WorkingSet);
            warnings+=problems.Count;
            int shops=towns.Sum(t=>t.Data.stalls.Count(s=>!s.closed && s.owner>=0)+(t.Data.shop.closed?0:1));
            Console.WriteLine($"{year,3}{living.Count,7}{living.Count(p=>!p.IsCreature),6}{living.Count(p=>p.Child),6}{living.Count(p=>p.army),5}"+
                $"{workers.Select(p=>p.job).Distinct().Count(),5}{towns.Sum(t=>t.Data.births),7}{towns.Sum(t=>t.Data.naturalDeaths),8}{deaths-lastDeaths,8}{towns.Sum(t=>t.Data.revivals),7}{x.army.attacks,6}"+
                $"{x.army.crowns,7}{shops,6}{towns.Sum(t=>t.Data.purses.Sum(p=>(long)p.gold)),10}{towns.Sum(t=>t.Data.eventCount),10}{elapsed.Elapsed.TotalSeconds,9:F2}"+
                $"{GC.GetTotalMemory(false)/1048576d,11:F1}{problems.Count,9}");
            foreach(var p in problems.Take(3))
                Console.WriteLine($"  {p.name} [{p.id}] {p.job} {p.act} {p.pos} last={p.lastDecision} at={w.Now} army={p.army} defend={p.defending}");
            lastDeaths=deaths;
            Check(w.Now==World.YearTicks*(long)year,"calendar");
            Check(towns.All(t=>t.Now==w.Now && t.Living.All(p=>p.Alive && t.Wallet(p).gold>=0 && t.PersonAt(p.id)==p)),"positive household balances and stable IDs");
            Check(towns.All(t=>t.Data.journal.Count==t.Data.eventCount),"ledger length");
        }
        var events=towns.SelectMany(t=>t.Data.journal).Where(e=>e.fact==Fact.WorldEvent).ToArray();
        var groups=events.GroupBy(e=>e.happening).Select(group=>$"{group.Key}={group.Count()}");
        Console.WriteLine($"World calendar: {w.Events.count} draws, notifications {string.Join(", ",groups)}");
        Check(events.Length>=w.Events.count && w.Events.due>w.Now-World.DayTicks,"world event clock and notices");
        long Total(Func<State,long> f)=>towns.Sum(t=>f(t.Data));
        Console.WriteLine($"Ending year • events {Total(t=>t.eventCount)}, people ever {Total(t=>t.people.Count)}, marriages {Total(t=>t.unions)}, resettled {Total(t=>t.resettlements)}, empty stock {Total(t=>t.shortStock)}, relief meals {Total(t=>t.reliefMeals)}, failed purchases {Total(t=>t.shortages-t.reliefMeals)}, visits when closed {Total(t=>t.closedVisits)}, imports {Total(t=>t.imports)}");
        Console.WriteLine($"Across borders: {Total(t=>t.intercityOrders)} orders, {Total(t=>t.goodsExported)} units for {Total(t=>t.tradeRevenue)}G. Built {Total(t=>t.newHomes)} new homes. Final populations: {string.Join(", ",towns.Select(t=>t.Living.Count))}");
        Console.WriteLine($"Elapsed {elapsed.Elapsed.TotalSeconds:F3}s / world {w.Now/(double)World.Hz}s, max year-end working set={highWater/1048576d:F1}MiB, warnings={warnings}");
        DescribeHomes(w);
        if(args.Contains("--checkpoint"))
        {
            int keep=Array.IndexOf(args,"--output");
            string folder=keep<0?Path.Combine(Path.GetTempPath(),"Lune.LongRun."+Guid.NewGuid().ToString("N")):args[keep+1];
            if(Directory.Exists(folder))throw new IOException("Choose a new empty output path.");
            var disk=new Archive(folder);
            try
            {
                var state=new Snapshot{town=w.Data,zoom=8,others=w.OtherTowns(),selected=1};
                var timer=Stopwatch.StartNew();
                var frozen=state.Freeze();
                double capture=timer.Elapsed.TotalMilliseconds;
                timer.Restart();
                var write=System.Threading.Tasks.Task.Run(()=>{disk.Write(Archive.Auto,frozen);return timer.Elapsed.TotalSeconds;});
                Tick(w,180);
                double flush=write.GetAwaiter().GetResult();
                Console.WriteLine($"Captured in {capture:F3}ms. Wrote {new FileInfo(disk.PathFor(Archive.Auto)).Length/1048576d:F1}MiB gzip in {flush:F3}s while advancing world");
                timer.Restart();
                var snapshot=disk.Read(Archive.Auto,out bool backup);
                var restored=snapshot.restored;
                Console.WriteLine($"Restored in {timer.Elapsed.TotalSeconds:F3}s, working set with both worlds={Environment.WorkingSet/1048576d:F1}MiB");
                Check(!backup && restored.Towns.Count==w.Towns.Count && restored.Now==World.YearTicks*(long)years,"restored full world");
                Tick(restored,180);
                Check(JsonSerializer.Serialize(w.Events,Json)==JsonSerializer.Serialize(restored.Events,Json),
                    "preserve the global event calendar across towns");
                foreach(var a in w.Towns)
                {
                    var b=restored.Towns[a.Region];
                    Check(a.Now==b.Now && a.Data.rng==b.Data.rng && a.Data.eventCount==b.Data.eventCount &&
                        a.Data.purses.Select(p=>p.gold).SequenceEqual(b.Data.purses.Select(p=>p.gold)) &&
                        a.Living.Select(p=>(p.id,p.pos,p.act,p.hp)).SequenceEqual(b.Living.Select(p=>(p.id,p.pos,p.act,p.hp))),
                        "same positions, health, tasks, identity, event count and money in region "+a.Region);
                }
                Console.WriteLine($"Verified {restored.Towns.Count} restored regions 180s after reopening.");
            }
            finally{if(keep<0 && Directory.Exists(folder))Directory.Delete(folder,true);}
        }
        return 0;
    }
}
