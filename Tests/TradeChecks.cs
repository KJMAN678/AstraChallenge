using System;
using System.Linq;
using Lune;
static partial class Program
{
    static void Trading()
    {
        var w=new World(Scenario.Village);
        var h=w.Hero;var smith=w.PersonAt(3);var guard=w.PersonAt(5);var s=w.Data.shop;
        Check(w.Count==35 && w.PersonAt(14).name=="アラン" && w.King.id>=15,"15 village residents plus castle households");
        foreach(var p in w.Data.people)
            Check(Town.Walkable(p.pos)&&Town.Walkable(p.home),"placed on walkable paths "+p.name+" at "+p.pos+" / "+p.home);
        guard.family=h.family;
        var wallet=w.Wallet(h);wallet.gold=0;
        w.Wallet(guard).Credit(54);wallet.Credit(46);h.pos=Town.Customer;h.Stay();
        Check(w.Purchase(h)&&w.Wallet(guard).gold==20 && w.Wallet(w.Seller).gold==240,"combined family income");
        Stock food=w.Shop(2);guard.pos=World.CounterAt(food);int left=food.Count(TradeGood.Groceries);
        Check(!w.Buy(guard,food,TradeGood.Groceries,6) && wallet.gold==20 && left==food.Count(TradeGood.Groceries),"shared wallet cannot be spent twice");
        Check(w.Buy(guard,food,TradeGood.Groceries,4) && wallet.pantry==4 && wallet.gold==0,"groceries available to whole family");
        var balance=w.Wallet(w.Seller).gold;
        Check(w.FromSmith(s,smith,TradeGood.Sword)&&s.swords==1&&smith.goodsCrafted==1,"local smith");
        Check(w.Wallet(w.Seller).gold==balance-48,"one wholesale payment");
        int pre=w.Wallet(w.PersonAt(7)).gold;
        Check(w.Import(food,TradeGood.Groceries,5)&&!w.Import(food,TradeGood.Groceries,5),"one pending delivery");
        Check(w.Wallet(w.PersonAt(7)).gold==pre-15,"paid on dispatch");
        long time=w.Data.tick;
        w.Data.tick+=World.DayTicks-1;w.Unload(food);Check(food.Count(TradeGood.Groceries)==left-4,"overnight order still in transit");
        w.Data.tick++;w.Unload(food);w.Unload(food);
        Check(food.Count(TradeGood.Groceries)==left+1 && w.Wallet(w.PersonAt(7)).gold==pre-15,"once on next day, no second debit");
        w.Data.tick=time;
        for(int i=0;i<100;i++)s.Reprice(TradeGood.Sword);
        Check(s.price==160,"price ceiling");
        s.swords=8;
        for(int i=0;i<100;i++)s.Reprice(TradeGood.Sword);
        Check(s.price==40,"price floor");
        guard.curiosity=.85f;guard.diligence=.45f;
        Check(w.ClosedChoice(guard,true,true)==WhenClosed.TryAnother && w.ClosedChoice(guard,false,true)==WhenClosed.Wait &&
              w.ClosedChoice(guard,false,false)==WhenClosed.ComeBack,"three responses to closed shop");
        var mage=w.Mage;mage.levels[(int)Profession.Mage]=12;
        Check(!w.ChangeJob(mage,Profession.Smith)&& w.CompleteTraining(mage,Profession.Smith) &&w.ChangeJob(mage,Profession.Smith),"vocational exam");
        Check(!w.CanUse(mage,Skill.Fire) &&!w.CanUse(mage,Skill.Frost),"old spells unavailable");
        w.EarnXP(mage,120);
        Check(mage.Level>1 && w.ChangeJob(mage,Profession.Mage) && mage.Level==12 &&w.CanUse(mage,Skill.Frost),"retained job XP and abilities");
        Console.WriteLine("Commerce • shared purse, order settlement, smith, scarcity, shop choices, retraining passed");
    }
}
