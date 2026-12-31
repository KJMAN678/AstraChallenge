using System;

namespace Lune
{
    public sealed partial class Person
    {
        public bool shopAmbition,leavingHome;
    }
    public sealed partial class World
    {
        Profession AvailableJob(Person p,Profession first)
        {
            if(EligiblePath(p,first))return first;
            // Keep the wish to open a shop. In the meantime take a single attainable job.
            if(first==Profession.Merchant)p.shopAmbition=true;
            var parent=PersonAt(p.Adopted?p.adoptiveParents[0]:p.father);
            if(parent!=null && EligiblePath(p,parent.job))return parent.job;
            if(p.RecallsRescue())return Profession.Priest;
            if(p.intellect>=9)return Profession.Mage;
            return p.courage>.67f?Profession.Guard:Profession.Smith;
        }
        partial void FamilyChoice(Person p,ref bool handled)
        {
            if(!p.Adult || p.IsCreature || !p.apprentice ||
               Data.deliberating.Exists(t=>t.career && t.who==p.id))return;
            if(p.wantsJob && EligiblePath(p,p.aspiring))return;
            Profession preferred=p.wantsJob?p.aspiring:FirstJob(p);
            RequestTraining(p,AvailableJob(p,preferred));
            if(p.aspiring!=preferred)
                p.Think("今できる仕事を、まず覚えよう。",Now);
        }
        void TryIndependence(Person p)
        {
            if(!p.leavingHome || p.army || !p.CanWork || p.manual || p.party>=0 || p.battle>=0)return;
            var family=Wallet(p);
            if(p.spouse>=0 || p.age>=26 || p.family!=PersonAt(p.mother)?.family && p.family!=PersonAt(p.father)?.family &&
               (!p.Adopted || !Array.Exists(p.adoptiveParents,id=>PersonAt(id)?.family==p.family)))
            {
                p.leavingHome=false;return;
            }
            int reserve=Reserve(family,p.id),vacant=EmptyHouse();
            int setup=vacant<0?Settings.Lodging*3:3*Settings.DailyRent;
            // Do not push a new employee into debt before their first sale.
            if(family.gold<reserve+setup+75+(p.job==Profession.Merchant?Settings.BusinessCapital:0))return;
            SplitHousehold(p,reserve,Settings.BuyHouse+137);
            p.leavingHome=false;
            if(vacant>=0)MoveHouse(p,vacant,Wallet(p).gold>Settings.BuyHouse+71?Housing.Own:Housing.Rent);
            else Note(Fact.Move,p,$"{p.name}は実家を離れ、宿屋に移った。");
        }
        void CareerDay()
        {
            int open=VacantShop();
            foreach(var p in active)
            {
                if(!p.CanWork || p.IsCreature || p.army || p.manual || p.party>=0 || p.battle>=0)continue;
                TryIndependence(p);
                if(open<0 || !p.shopAmbition || p.job==Profession.Merchant || p.wantsJob ||
                   Wallet(p).gold<Settings.BusinessCapital+Reserve(Wallet(p)))continue;
                RequestTraining(p,Profession.Merchant);open=-1;
                p.Think("ようやく店を開けそうだ。",Now);
            }
        }
    }
}
