using System;
using System.Linq;
using System.Text.Json;
using Lune;

static partial class Program
{
    static void Quests()
    {
        var w=new World(Scenario.Expedition);
        Check(Town.Waystones[0].Distance(Town.Exit)==0 &&Town.Seats[0].Distance(Town.Seat)==0,"roads connected after static init");
        var ids=new[]{0,2,4,10};
        var hero=w.Hero;
        var g=w.Gather(hero,Mission.Woods);
        Check(g!=null && g.roster.Count==1 && w.Dispatch(g),"solo trip");
        w=new World(Scenario.Expedition);hero=w.Hero;
        hero.partner=w.Mage.id;
        g=w.Gather(hero,Mission.Dungeon);
        Check(w.Recruit(g)>=1 && g.roster[1]==2,"former companion invited first");
        foreach(int i in new[]{4,10,12})if(g.roster.Count<4)w.Invite(g,w.PersonAt(i));
        Check(g.roster.Count==4 &&!w.Invite(g,w.PersonAt(12)),"party capacity");
        hero.hunger=.9f;hero.food=1;
        Check(w.TravelNeed(hero)==FieldNeed.Eat,"ration on road");
        hero.food=0;Check(w.TravelNeed(hero)==FieldNeed.Return,"no ration");
        hero.hunger=.1f;hero.tired=.91f;
        Check(w.TravelNeed(hero)==FieldNeed.Camp,"pitch camp");
        foreach(int i in g.roster)w.PersonAt(i).campingKit=false;
        Check(w.TravelNeed(hero)==FieldNeed.Return,"without camping equipment");

        w=new World(Scenario.Expedition);hero=w.Hero;Tick(w,35);
        var fight=w.Fight(hero);
        Check(fight!=null && !fight.ended,"real time encounter in field");
        var pos=hero.pos;var hp=hero.hp;
        Check(w.Possess(0) && w.Command(Order.Defend) && w.Fight(hero)==fight,"possession during combat");
        Check(!w.Direct(Town.Start) && hero.order==Order.Defend,"combat chooses policies only");
        w.Release();Check(hero.pos.Distance(pos)==0 && hero.hp==hp && w.Fight(hero)==fight,"release without resetting combat");
        var copy=Clone(w);
        Tick(w,115);Tick(copy,115);
        Check(w.Data.returns>0 && w.Data.victories>=3 && hero.equipped && w.ChestOpen &&
              w.Wallet(hero).gold>=74 && hero.pos.x<5,"market, field, vault, treasure guardian, return and rewards");
        Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),"mid-combat serialization");
        Check(copy.Data.journal.Single(t=>t.fact==Fact.Return).Includes(2),"companion can visit the same adventure record");
        w=new World(Scenario.Expedition);
        fight=w.BeginEncounter(ids,new[]{15});
        foreach(int i in new[]{0,2,10})w.Down(w.PersonAt(i));
        w.ResolveEncounter(fight);
        Check(!fight.ended && w.Hero.Alive && w.Hero.act==Intent.Fallen,"no death during active combat");
        w.Down(w.PersonAt(15));w.ResolveEncounter(fight);
        Check(fight.ended && ids.All(id=>w.PersonAt(id).Alive) && w.Hero.hp==1 && !w.PersonAt(15).Alive,"one survivor, fallen companions revived");
        fight=w.BeginEncounter(ids,new[]{16});
        foreach(int i in ids)w.Down(w.PersonAt(i));
        w.ResolveEncounter(fight);
        Check(ids.All(i=>!w.PersonAt(i).Alive),"all four fall");
        w=new World(Scenario.Expedition);
        var priest=w.PersonAt(4);hero=w.Hero;
        w.Data.living=true;w.Hero.pos=Town.Vault;
        fight=w.BeginEncounter(new[]{0},new[]{15});
        w.Down(hero);w.ResolveEncounter(fight);
        Check(!hero.Alive &&hero.cause==Cause.Combat && w.CanReturn(hero),"solo defeat");
        w.Wallet(hero).gold=100;
        Check(!w.Resurrect(hero,priest),"no body transported");
        Check(w.Search(w.Mage,hero),"rescue assigned to second party");
        w.Possess(priest.id);
        Tick(w,105);
        Check(hero.inChapel && w.Data.rescued==1 && hero.pos.Distance(Town.At(Place.Church))<.01f,"rescue reached actual church");
        priest.pos=Town.At(Place.Church);priest.Stay();
        w.Wallet(hero).gold=49;
        Check(!w.Resurrect(hero,priest)&& w.Wallet(hero).gold==49,"cannot pay");
        w.Wallet(hero).gold=80;
        var future=Clone(w);
        future.Data.tick=hero.diedAt+World.RevivalLimit+1;
        Check(!future.Resurrect(future.Hero,future.PersonAt(4)),"expired");
        Check(w.Resurrect(hero,priest) && w.Hero.id==0 && w.Hero.Alive && w.Wallet(hero).gold==30,"same identity after paid rescue");
        Check(!w.Resurrect(hero,priest) && w.Wallet(hero).gold==30,"no second charge");
        w.Die(hero,Cause.Age);Check(!w.CanReturn(hero),"natural death is final");
        Console.WriteLine("Adventure • real-time party, three skirmishes, possession, return, team loss, physical rescue, deadline and fees passed");
    }
}
