using System;

namespace Lune
{
    public sealed partial class State
    {
        public int newHomes;
        public ulong lofts;
    }
    public sealed partial class Purse
    {
        public bool upstairs;
    }
    public sealed partial class World
    {
        public int BuildingCount=>Town.OriginalBuildings+Data.newHomes;
        public ulong PassableSites=>Town.GateMask(IsRealm)|Data.ruins|((1UL<<Town.Houses.Length)-(1UL<<BuildingCount));
        public bool Available(int building)=>building>=0 && building<BuildingCount && !Destroyed(building);

        public const int LoftCost=184;
        public bool HasLoft(int site)=>site>=0 && site<BuildingCount && (Data.lofts&(1UL<<site))!=0;
        public string Address(Purse household)=>household.house<0?"野外":BuildingName(household.house)+
            (HasLoft(household.house)?household.upstairs?"・二階":"・一階":"");
        public bool MayConvert(int site)=>Available(site) && Town.IsHome(site) && site!=(int)Place.Weapon &&
            site!=(int)Place.Mill && !HasLoft(site);
        // A family has one address and one purse. A second flat is a separate
        // residence even when the two households enter by the same door.
        public int FreeFloor(int site,int excludeFamily=-1)
        {
            if(!Available(site) || !Town.IsHome(site))return -1;
            bool ground=true,upper=HasLoft(site);
            foreach(var other in Data.people)
            {
                if(other.family==excludeFamily || !other.Alive && !CanReturn(other))continue;
                var purse=Wallet(other);
                if(purse.house!=site)continue;
                if(purse.upstairs)upper=false;else ground=false;
                if(!ground && !upper)return -1;
            }
            return ground?0:upper?1:-1;
        }
        int NextLoft()
        {
            for(int i=Town.OriginalBuildings;i<BuildingCount;i++)if(MayConvert(i))return i;
            foreach(int i in Town.Homes)if(MayConvert(i))return i;
            return -1;
        }
        Person Applicant()
        {
            Person best=null;int highest=-1;
            foreach(var p in active)
            {
                if(!p.CanWork || p.army || p.manual || p.party>=0 || p.battle>=0)continue;
                var family=Wallet(p);
                if(family.housing!=Housing.Lodging || family.evacuatedFrom>=0 || family.gold<Settings.DailyRent*3+35)continue;
                int priority=(p.spouse>=0?70:0)+(p.age>=18?p.age-18:0)+Math.Min(40,family.gold/8);
                if(priority>highest){best=p;highest=priority;}
            }
            return best;
        }
        bool HouseLodger(int id)
        {
            var resident=Applicant();
            if(resident==null)return false;
            var wallet=Wallet(resident);
            bool buy=wallet.gold>=Reserve(wallet)+Settings.BuyHouse+65;
            return MoveHouse(resident,id,buy?Housing.Own:Housing.Rent);
        }
        public bool HousingDay()
        {
            if(Data.abandoned || Data.works.Count>0 || !IsTown || Applicant()==null)return false;
            int free=EmptyHouse();
            if(free>=0)return HouseLodger(free);
            bool loft=BuildingCount>=Town.Houses.Length;
            int price=loft?LoftCost:Settings.BuyHouse;
            if(Data.improvementFund<price)return false;
            int id=loft?NextLoft():BuildingCount;
            if(id<0)return false;
            Data.improvementFund-=price;
            Data.works.Add(new Restoration{site=id,started=Now,earliest=Now+Hz*20,expansion=!loft,loft=loft});
            var person=Applicant();
            var home=Town.Houses[id];
            var fact=Note(Fact.Building,person,loft?$"{home.name}の屋根裏を二階の住まいに改装する。":$"{RegionName}で新たに{home.name}を建てることになった。");
            fact.place=home.Door;
            return true;
        }
    }
}
