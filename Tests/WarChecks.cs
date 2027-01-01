using Lune;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;

static partial class Program
{
    // Test both a successful defence and a successful raid under the same rule set.
    const int DefeatSeed=91652;
    static void Siege()
    {
        var w=new World(Scenario.Kingdom);var ruler=w.Ruler;var army=w.Data.army;
        var initial=w.AssessRaid();
        army.supplies=80;ruler.courage=.98f;ruler.empathy=.17f;
        var plenty=w.AssessRaid();
        army.supplies=12;var low=w.AssessRaid();
        Check(plenty.attacks && !low.attacks,"stores gate raid plan");
        Check(w.LaunchRaid(3)==null && army.supplies==12,"no unaffordable attack");
        ruler.courage=.04f;ruler.empathy=.94f;
        Check(w.AssessRaid().disposition<low.disposition,"ruler character");
        foreach(var p in w.Data.people)if(p.job==Profession.Guard && !p.army)p.onDuty=true;
        Check(w.AssessRaid().defence>low.defence,"active guards");
        foreach(var p in w.Data.people)if(p.army && !p.IsCreature)p.tired=1;
        Check(w.AssessRaid().available<low.available && !w.AssessRaid().attacks,"depleted troops");
        Console.WriteLine($"Realm • {initial}, low {low.margin}, high {plenty.margin}");
        w=new World(Scenario.Kingdom);
        Tick(w,182);
        Check(w.Data.army.attacks==1 && !w.Destroyed(3) && w.Data.army.victories==0 &&
              w.Data.journal.Any(e=>e.fact==Fact.Loss && w.PersonAt(e.who).army),
              "an autonomous defence can also succeed");
        w=new World(Scenario.Kingdom,DefeatSeed);army=w.Data.army;
        Tick(w,182);
        Check(army.attacks==1 && w.Destroyed(3)&&w.Data.shop.closed && !w.Open,"raid reaches town and disrupts commerce");
        Check(w.Wallet(w.Seller).house==0&&w.Wallet(w.Seller).evacuatedFrom==3,"evacuated to inn");
        var copy=Clone(w);
        Tick(w,220);Tick(copy,220);
        Check(!w.Destroyed(3) && w.Wallet(w.Seller).house==3 && !w.Data.shop.closed,"automatic rebuild");
        // The coronation depends on when the expedition and the raid meet.
        while(w.Now<600*World.Hz && (w.Data.army.crowns<1 || w.Ruler==null)){w.Step();copy.Step();}
        Check(w.Data.army.crowns>=1 && w.Ruler!=null && w.Now>400*World.Hz,"continued history after battle");
        Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),"same reconstruction and crowning after save");
        w=new World(Scenario.Kingdom);copy=Clone(w);
        var h=Town.Houses[3];
        var centre=new Spot(h.x,h.z);
        var steps=new List<Spot>();
        Check(!w.OpenRoute(Town.Start,centre,steps),"intact wall");
        Check(w.Destroy(3,w.Ruler) && !w.Destroy(3,w.Ruler),"ruin occurs once");
        Check(w.OpenRoute(Town.Start,centre,steps)&&!copy.OpenRoute(Town.Start,centre,steps),"world-local routing");
        Check(!w.MoveHouse(w.Hero,3,Housing.Rent) && !w.Open,"no rent or trade in rubble");
        Check(w.Possess(0)&&w.Direct(centre),"direct through ruins");
        w.Hero.pos=centre;w.Hero.Stay();
        w.Seller.pos=Town.Counter;w.Seller.Stay();
        w=Clone(w);
        Check(w.RestoreBuilding(3,w.PersonAt(3)) && w.Hero.pos.Distance(h.Door)<.1f && Town.Walkable(w.Seller.pos),"repair relocates occupants and market stand");
        Check(!w.OpenRoute(Town.Start,centre,steps) &&!w.RestoreBuilding(3,w.PersonAt(3)),"walls restored once");
        w=new World(Scenario.Kingdom);
        foreach(int site in new[]{3,0,(int)Place.Castle})Check(w.Destroy(site,w.Ruler),"loss site "+site);
        Check(w.Data.abandoned&&!w.Open,"town falls");
        w=Clone(w);w.Data.army.nextCouncil=World.YearTicks*2;
        Tick(w,539);
        Check(!w.Data.abandoned &&w.Data.ruins==0 && w.Data.rebuilt==3 && w.Data.resettlements==1,"town restored in simulation");
        Check(w.Wallet(w.Seller).house==3,"displaced people return to original homes");
        w=new World(Scenario.Kingdom);w.Data.living=true;
        Check(w.Possess(25),"possess companion");
        foreach(var goal in new[]{Town.Vault,Town.Arch,Town.Start,Town.Vault,Town.Citadel})
        {
            Check(w.Direct(goal),"manual movement across boundary");
            for(int i=0;i<90*World.Hz && !w.PersonAt(25).Reached;i++)w.Step();
            Check(w.Data.controlled==25 && w.PersonAt(25).pos.Distance(goal)<.03f && w.Data.people.Count(p=>p.id==25)==1,"unique persistent creature");
        }
        Console.WriteLine("Siege • autonomous attack, repair, movement, collapse, recovery, concurrent maps and creature travel passed");
    }
}
