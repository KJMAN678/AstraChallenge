using System;
using System.Linq;
using System.Text.Json;
using Lune;

static partial class Program
{
    static void Kin()
    {
        foreach(int balance in new[]{23,80,100,150})
        {
            var w=new World(Scenario.Village);
            Person member=w.PersonAt(7);
            var old=w.Wallet(member);old.gold=balance;
            int sum=w.Data.purses.Sum(a=>a.gold);
            var own=w.SplitHousehold(member,80);
            Check(own.gold==Math.Max(0,balance-80)&&w.Wallet(member)==own,"independence reserve");
            Check(old.gold==Math.Min(80,balance)&&sum==w.Data.purses.Sum(a=>a.gold),"gift conservation");
        }
        foreach(bool rich in new[]{false,true})
        {
            var w=new World(Scenario.Village);var a=w.Hero;var b=w.Mage;
            a.Relationship(b.id,true).affinity=b.Relationship(a.id,true).affinity=94;
            Check(!w.Confess(a,b,true,false)&&a.partnerInLove<0 && b.partnerInLove<0,"decline confession");
            Check(w.Confess(a,b,true,true),"consent to relationship");
            Check(!w.Propose(a,b,false,true)&&!w.Propose(a,b,true,false)&&a.spouse<0 && b.spouse<0,"consent required from both");
            var home=w.Wallet(a);int former=home.house;
            home.gold=w.Wallet(b).gold=rich?240:17;
            Check(w.Propose(a,b,true,true)&&a.family==b.family&&a.spouse==b.id && b.spouse==a.id,"couple and shared budget");
            Check(rich ? w.Wallet(a).house!=former &&w.Wallet(a).housing==Housing.Own && w.Wallet(b).gold==480-Settings.BuyHouse :
                w.Wallet(b)==home && home.house==former && home.gold==34,"choose independent home or stay with family");
            Check(!w.Confess(a,w.Seller,true,true),"marriage respected");
        }
        {
            var w=new World(Scenario.Village);w.Data.rules.ancestorColour=1;w.Data.rules.rareTalent=1;
            var a=w.PersonAt(7);var b=w.PersonAt(3);var grandparent=w.PersonAt(4);
            grandparent.hair=0x817152;
            w.Data.rules.birthProbability=0;Tick(w,437.15);
            var baby=w.Birth(a,b);
            Check(baby.age==0&&baby.nursery==false&&baby.guardian==a.id&&baby.family==a.family,"child same household");
            Check(baby.hair==grandparent.hair&&baby.hair!=b.hair&&baby.hair!=a.hair&&baby.inheritedPast && baby.talent!=Talent.None,"inherited grandparent colour and special talent");
            Check(w.Relative(baby,grandparent)&&w.Relative(baby,w.PersonAt(9)),"child sibling and grandparent");
            Check(w.DropOff(b,baby) && baby.nursery && baby.pos.Distance(Town.At(Place.Nursery))<.01f && baby.inside==(int)Place.Nursery,"one place at a time");
            Check(!w.DropOff(b,baby)&&w.PickUp(a,baby)&&!baby.nursery&&baby.guardian==a.id,"pick up only once");
            Tick(w,10800-437.15);
            Check(baby.age==0 && a.birthRolls==12,"one roll on each day, midyear birthday");
            Tick(w,437.10);Check(baby.age==0,"one tick to birthday");
            var copy=Clone(w);Tick(w,.05);Tick(copy,.05);
            Check(baby.age==1 && copy.PersonAt(baby.id).age==1,"age after twelve days");
            var talent=baby.talent;baby.talent=Talent.None;baby.dream=Dream.Family;
            Check(w.FirstJob(baby)==a.job,"inherit family trade");
            baby.dream=Dream.Adventure;Check(w.FirstJob(baby)==Profession.Warrior,"choose personal profession");
            Console.WriteLine($"Family • {a.birthRolls} daily birth checks, {grandparent.name} → {a.name} → {baby.name}, talent {talent}, birthday {w.Date}");
        }
        {
            var w=new World(Scenario.Expedition);var a=w.Hero;var b=w.Mage;
            w.Confess(a,b,true,true);w.Propose(a,b,true,true);w.Data.living=true;
            a.empathy=.93f;a.courage=.62f;
            var baby=w.Birth(b,a);
            Check(a.dream==Dream.Protect && a.Recalls(baby.id,MemoryKind.Parent),"prioritize family after birth");
            w.GiveDream(0,Dream.Adventure);a.courage=.99f;a.empathy=.29f;
            w.Reconsider(a,Fact.Birth,baby);
            Check(a.dream==Dream.Adventure,"can retain own goal");
            a.hunger=b.hunger=a.tired=b.tired=.15f;
            var team=w.Gather(a,Mission.Woods);
            Check(w.Invite(team,b)&&w.Dispatch(team),"parents leave");
            Tick(w,2);Check(baby.nursery && baby.guardian<0,"adventurers arranged childcare");
            Tick(w,128);Check(!baby.nursery && (baby.guardian==a.id||baby.guardian==b.id),"family reunited");
        }
        {
            var w=new World(Scenario.Expedition);
            var priest=w.PersonAt(4);var hero=w.Hero;
            var other=w.AddResident(priest.name,30,Profession.Priest,Species.Human,false,Town.At(Place.Church),0,80,Dream.Read);
            priest.pos=Town.At(Place.Church);
            w.Die(hero,Cause.Combat);hero.inChapel=true;hero.pos=priest.pos;
            Check(w.Resurrect(hero,priest),"remember revival");
            w=Clone(w);hero=w.Hero;
            Check(hero.Recalls(priest.id,MemoryKind.Rescued)&&!hero.Recalls(other.id,MemoryKind.Rescued),"same name distinguished by id");
            var team=w.Gather(hero,Mission.Woods);
            Check(w.Recruit(team,2)==1 && team.roster[1]==priest.id,"invite remembered priest");
            var merchant=w.Seller;w.Die(merchant,Cause.Age);
            Check(Clone(w).Data.shop.owner<0,"vacant shop stays vacant");
        }
        Console.WriteLine("Family • consent, housing, allowances, inheritance, childcare, affinity, dreams and ID-based rescue memories passed");
    }
}
