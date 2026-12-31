using System;
using System.Linq;
using System.Diagnostics;
using System.Text.Json;
using Lune;

static partial class Program
{
    static void Living()
    {
        var w=new World(Scenario.Village);var p=w.Hero;
        p.hunger=.99f;p.tired=.15f;Check(w.Decide(p).action==Intent.Eat,"urgent hunger over work");
        p.tired=.99f;p.hunger=.15f;Check(w.Decide(p).action==Intent.Sleep,"urgent sleep over work");
        var bard=w.PersonAt(6);
        Check(w.MoveHouse(bard,(int)Place.Lodge,Housing.Rent),"rent after living at inn");
        bard.pos=bard.home;Check(w.WashPlace(bard,true).Distance(bard.home)<.1f,"wash at new home");
        bard.pos=Town.At(Place.Bath);Check(w.WashPlace(bard,true).Distance(bard.pos)<.1f,"public bath");
        bard.pos=Town.At(Place.Toilet);Check(w.WashPlace(bard,false).Distance(bard.pos)<.1f,"public toilet");
        w=new World(Scenario.Village);var time=Stopwatch.StartNew();
        Check(!w.AutoAttack(false) && !w.AutoAttack(true),"both sides start at peace in Village");
        Tick(w,1867.35);
        var copy=Clone(w);
        Tick(w,10800-1867.35);Tick(copy,10800-1867.35);
        Console.WriteLine($"Village • {w.Date}, {w.Count} residents, {w.Data.journal.Count} facts, {w.Data.closedVisits} visits to closed shops, {w.Data.shortages} shortages, {w.Data.imports} imports, {w.Data.foodBought} food, {w.Data.ateOut} ate out, {time.Elapsed.TotalSeconds:0.000}s incl. replay");
        Console.WriteLine("      G   work  meal sleep bath  wc  play talk love  age   place");
        foreach(var a in w.Data.people)
            Console.WriteLine($"{a.id,2}{w.Wallet(a).gold,6}{a.tasks,5}{a.meals,6}{a.sleeps,5}{a.baths,5}{a.visits,5}{a.playTimes,5}{a.talks,5}{a.hugs,5}{a.age,5}   {a.name} {a.act} {a.pos}");
        Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),"same world after reopening across year");
        Check(w.Now==World.YearTicks && w.Day==12 && w.Season==0,"fifteen-person year");
        // Check every original villager and the adult newcomers. Creatures
        // follow their own feeding, nesting and training rules.
        foreach(var a in w.Data.people.Where(a=>a.id<15 || a.born==0 && !a.IsCreature && a.Adult))
        {
            Check(a.meals>=12 && a.sleeps>=5,"nourished and rested "+a.name);
            Check(a.baths>0 && a.visits>0 && a.playTimes>0 && a.hugs>0 && a.talks>0,"7 needs met "+a.name);
            Check(!a.CanWork || a.tasks>0,"worked "+a.name);
            Check(a.lastDecision>World.YearTicks-300*World.Hz,"recent decision "+a.name);
            Check(Town.Walkable(a.pos,w.PassableSites),"route stays outside walls "+a.name);
        }
        Check(w.Hero.age==26,"age from birth");
        Check(w.Data.purses.All(h=>h.gold>=0),"no negative household balance");
        Check(w.Data.imports>0 && w.Data.foodBought>0 && w.Data.ateOut>0 && w.Data.closedVisits>0,"autonomous economy");
    }
}
