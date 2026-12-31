using System;
using System.Linq;
using Lune;
using Lune.Play;

static partial class Program
{
    static void Continuity()
    {
        var w=new World(Scenario.Village);
        var a=w.PersonAt(7);var b=w.PersonAt(3);var first=w.PersonAt(9);
        var baby=w.Birth(a,b);var sibling=w.Birth(a,b);
        Check(baby.name.Split('・').Last()==sibling.name.Split('・').Last() && baby.name!=sibling.name,
            "siblings share a surname while keeping distinct names");
        w.Die(b,Cause.Combat);
        w.Data.tick=b.diedAt+World.RevivalLimit;
        w.RememberLostPartners();
        Check(w.CanReturn(b) && a.spouse==b.id && !w.Confess(a,w.Hero,true,true),"last revival tick preserves partner");
        w.Data.tick++;
        w.RememberLostPartners();
        Check(a.spouse<0 && a.partnerInLove<0 && b.spouse==a.id && a.Recalls(b.id,MemoryKind.Farewell),
            "release active status, retain the life story");
        var family=a.family;
        int total=w.Data.purses.Sum(p=>p.gold);
        var next=w.Hero;
        Check(w.Confess(next,a,true,true) && w.Propose(next,a,true,true) && first.family==family &&
              next.family==family && baby.family==family && a.family==family && baby.father==b.id &&
              total==w.Data.purses.Sum(p=>p.gold),"new household preserves children, parentage and money");
        var cousin=w.AddResident("マオ",22,Profession.Bard,Species.Elf,true,Town.Exit,0,100,Dream.Friends);
        var adult=w.AddResident("リカ",23,Profession.Smith,Species.Human,false,Town.Exit,0,110,Dream.Mastery);
        cousin.father=first.id;adult.mother=sibling.id;first.age=41;sibling.age=45;
        Check(w.CloseKin(first,adult) && w.CloseKin(adult,cousin) && w.CloseKin(adult,w.PersonAt(4)) &&
            !w.Confess(adult,cousin,true,true),"aunt, cousin and preceding generations");
        w=Clone(w);Check(w.PersonAt(7).spouse==0 && w.PersonAt(3).spouse==7,"family record after reopening");

        w=new World(Scenario.Kingdom);
        var shop=w.Seller;var priest=w.PersonAt(4);
        w.Die(shop,Cause.Combat);
        Check(w.VacantShop()<0,"closed counter on hold during rescue");
        priest.pos=shop.pos=Town.At(Place.Church);shop.inChapel=true;
        Check(w.Resurrect(shop,priest) && w.Data.shop.owner==shop.id && !w.Data.shop.closed && !w.Open,
            "revived owner keeps their shop, but is still away");
        foreach(var p in w.Living.Where(p=>p.job==Profession.Merchant && p.CanWork && !p.army))w.Die(p,Cause.Age);
        var aspiring=w.PersonAt(12);aspiring.dream=Dream.Trade;
        w.Wallet(aspiring).gold=Settings.BusinessCapital+w.Reserve(w.Wallet(aspiring))-1;
        Check(w.InviteVolunteer()!=aspiring,"protect grocery reserve");
        w=new World(Scenario.Village);w.Data.living=true;
        w.Die(w.Seller,Cause.Age);w.Die(w.PersonAt(8),Cause.Age);
        aspiring=w.PersonAt(12);aspiring.dream=Dream.Trade;
        w.Wallet(aspiring).gold=350;
        Check(w.InviteVolunteer()==aspiring && w.InviteVolunteer()==null && w.Data.shop.owner==-1,"shop training before opening and one applicant");
        int gold=w.Wallet(aspiring).gold;
        Check(w.ChangeJob(aspiring,Profession.Merchant) && w.Data.shop.owner==aspiring.id &&
              w.Wallet(aspiring).gold==gold-Settings.BusinessCapital && w.VacantShop()!=3,"opening capital debited once");

        w=new World(Scenario.Village);
        Check(!w.WelcomeFamily(),"no immediate arrivals");
        w.Data.tick=World.YearTicks;
        var tenant=w.PersonAt(6);
        Check(!w.WelcomeFamily(),"lodgers have priority");
        Check(w.MoveHouse(tenant,19,Housing.Rent),"local accepted first");
        foreach(var p in w.Living.Where(p=>p.id>=8 && p.id!=11))w.Die(p,Cause.Age);
        var settled=w.Population;
        w.Data.abandoned=true;
        Check(!w.WelcomeFamily(),"no settlement in ruins");
        w.Data.abandoned=false;
        Check(w.WelcomeFamily() && w.Population==settled+3 && !w.WelcomeFamily(),"one family per spring");
        var last=w.Living.Last();
        var parents=new[]{w.PersonAt(last.father),w.PersonAt(last.mother)};
        Check(last.Child && parents.All(p=>p.Adult && p.family==last.family && p.home.Distance(last.home)<.001f &&
              p.age>=last.age+18) && w.Wallet(last).housing==Housing.Rent && w.Wallet(last).rentPaid==Settings.DailyRent,
              "new residents pay rent and arrive with family links");
        var evt=w.Data.journal.Last(e=>e.Includes(last.id));
        Check(evt.fact==Fact.Move && evt.Includes(last.father) && evt.Includes(last.mother) && w.Data.arrivingHomes==1,
              "shared arrival record");
        var copy=Clone(w);
        Check(!copy.WelcomeFamily() && copy.Data.arrivingHomes==1 && copy.PersonAt(last.id).mother==last.mother,
              "no duplicate newcomers on reload");
        Console.WriteLine("Continuity • revival deadline, remarriage, relatives, dependent children, shop succession, rent and seasonal arrivals passed");
    }
}
