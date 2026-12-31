using System;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using Lune;
using Lune.Play;

static partial class Program
{
    static void Rooms()
    {
        var w=new World(Scenario.Kingdom);
        w.Data.newHomes=Town.Houses.Length-Town.OriginalBuildings;
        int site=Town.OriginalBuildings;
        foreach(int id in Town.Homes)if(w.FreeFloor(id)>=0)
            w.AddResident("一階の住人"+id,32,Profession.Smith,Species.Human,false,Town.Door(id),id,360,Dream.Mastery);
        var first=w.Living.First(p=>w.Wallet(p).house==site);
        var other=w.AddResident("メル",79,Profession.Mage,Species.Elf,true,Town.Inn,0,811,Dream.Read);
        w.Data.improvementFund=World.LoftCost;
        Check(w.FreeFloor(site)<0 && w.HousingDay() && w.Data.works.Single().loft && w.Available(site),"convert a full house while occupied");
        var fork=Clone(w);
        Check(fork.Destroy(site,fork.Ruler) && !fork.HasLoft(site) && fork.Data.improvementFund==World.LoftCost &&
            fork.Data.works.Count==1 && !fork.Data.works[0].loft,"interrupted loft returns its materials");
        Check(fork.RestoreBuilding(site,fork.PersonAt(3)) && !fork.HasLoft(site),"rebuild does not award skipped apartment");
        Check(w.RestoreBuilding(site,w.PersonAt(3)) && w.HasLoft(site) && w.Wallet(first).house==site &&
            !w.Wallet(first).upstairs && w.Wallet(other).house==site && w.Wallet(other).upstairs,"two units, stable addresses");
        Check(first.family!=other.family && w.FreeFloor(site)<0 && !w.MoveHouse(w.Mage,site,Housing.Rent),"no third lease");
        int cash=w.Wallet(first).gold;
        w.Wallet(other).Debit(2);
        Check(w.Wallet(first).gold==cash && w.Address(w.Wallet(first))!=w.Address(w.Wallet(other)),"distinct apartments and finances");
        Check(w.Destroy(site,w.Ruler) && w.Wallet(other).house==0 && w.Wallet(first).house==0,"evacuate both floors");
        var saved=Clone(w);
        Check(saved.RestoreBuilding(site,saved.PersonAt(3)) && saved.Wallet(saved.PersonAt(other.id)).upstairs &&
              saved.FreeFloor(site)<0 && saved.Wallet(saved.PersonAt(first.id)).house==site,"restore all apartments");
        Check(saved.MoveHouse(saved.PersonAt(first.id),0,Housing.Lodging) && saved.FreeFloor(site)==0 &&
              saved.MoveHouse(saved.Mage,site,Housing.Rent) && !saved.Wallet(saved.Mage).upstairs,"reuse only a vacant room");
        Console.WriteLine("Apartments • renovation, separate leases, spending, cancellation, evacuation, restoration and vacancy passed");
    }
    static void DevelopmentChecks()
    {
        Rooms();
        var w=new World(Scenario.Kingdom);
        int lot=Town.OriginalBuildings;
        var path=new List<Spot>();
        var h=Town.Houses[lot];
        var centre=new Spot(h.x,h.z);
        var king=w.Ruler;
        Check(w.OpenRoute(Town.Start,centre,path) && !w.Available(lot),"unbuilt lot may be crossed");
        Check(!w.MoveHouse(w.Hero,lot,Housing.Rent) && !w.Destroy(lot,king),"unbuilt lots are not homes");
        int index=0;
        foreach(int site in Town.Homes)
        {
            if(site>=lot)break;
            if(w.Living.Any(p=>w.Wallet(p).house==site))continue;
            w.AddResident("家主"+index++,25,Profession.Priest,Species.Human,true,Town.Door(site),site,232,Dream.Protect);
        }
        var buyer=w.AddResident("シモン",78,Profession.Smith,Species.Human,false,Town.Inn,0,800,Dream.Mastery);
        buyer.nextBirthday=World.YearTicks*2;
        w.Data.army.nextCouncil=World.DayTicks;
        Check(!w.HousingDay(),"construction needs funding");
        w.Data.improvementFund=Settings.BuyHouse;
        Check(w.HousingDay() && w.Data.improvementFund==0 && !w.HousingDay(),"construction contract issued once");
        w.Hero.pos=centre;w.Hero.Stay();w.Possess(0);
        Tick(w,47);
        Check(w.Data.works.Count==1 && w.Data.works[0].worker>=0,"contract has a builder");
        var replay=Clone(w);
        Tick(w,159);Tick(replay,159);
        Check(w.Data.newHomes==1 && w.Available(lot) && !w.OpenRoute(Town.Start,centre,path),"new physical house");
        Check(w.Hero.pos.Distance(h.Door)<.001f && w.Hero.manual,"new wall diverts occupant");
        Check(w.Data.rebuilt==0 && w.Data.destroyed==0 && w.Wallet(buyer).house==lot &&
              w.Wallet(buyer).housing==Housing.Own,"lodger buys new construction");
        Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(replay.Data,Json),"construction replay");
        Check(w.Destroy(lot,w.Ruler)&&!w.Available(lot)&&w.Wallet(buyer).house==0,"new lot evacuation");
        Check(w.RestoreBuilding(lot,w.PersonAt(3)) && w.Available(lot) && w.Wallet(buyer).house==lot && w.Data.newHomes==1,"rebuilt and reoccupied");

        w=new World(Scenario.Kingdom);
        var student=w.PersonAt(9);
        student.age=17;student.nextBirthday=1;student.dream=Dream.Trade;
        var mother=w.PersonAt(student.mother);
        w.Wallet(student).gold=640;
        w.Step();
        Check(student.leavingHome && student.apprentice && student.family==mother.family &&
            student.aspiring!=Profession.Merchant && student.shopAmbition,"unavailable family shop does not trap a young resident");
        Tick(w,170);
        Check(student.CanWork && student.job==Profession.Smith && student.family!=mother.family,"trained in father's job before leaving home");
        w.Wallet(student).gold=450;
        var shop=w.Shop(2);shop.owner=-1;shop.closed=true;mother.shop=-1;
        // Wait through the end of the first training session, including any intervening meal.
        for(int i=0;i<World.Hz*820 && student.job!=Profession.Merchant;i++)w.Step();
        Check(student.job==Profession.Merchant && !student.shopAmbition && shop.owner==student.id,"delayed shop ambition");
        var pot=w.Wallet(student);
        Check(pot.ledger.Count==1 && pot.ledger[0].revenue>0 && pot.ledger[0].balance>=0,"first statement");
        Tick(w,World.DayTicks/(double)World.Hz*13);
        foreach(var purse in w.Data.purses)
        {
            Check(purse.ledger.Count<=12 && purse.gold>=0,"bounded household book");
            if(purse.ledger.Count==0)continue;
            for(int i=1;i<purse.ledger.Count;i++)
            {
                var a=purse.ledger[i-1];var b=purse.ledger[i];
                Check(b.day>a.day && b.balance==a.balance+b.revenue-b.outlay && b.goods+b.lodging+b.upkeep+b.leisure<=b.outlay,"cashflow reconciles");
            }
        }
        var g=new Game(Scenario.Kingdom);
        g.SetWorld(w);
        g.Focus(student.id,true);g.Input(5,0,0,0,'g');g.Frame(0,800,530);
        Check(g.Hud.Any(c=>c.text==student.name+" の家計") && g.Hud.Any(c=>c.text=="買い物"),"inspecting daily costs");
        Console.WriteLine("Development • funds, construction, ownership, rerouting, evacuation, career fallback, shop succession and daily ledgers passed");
    }
}
