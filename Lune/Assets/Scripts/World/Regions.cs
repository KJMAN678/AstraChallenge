using System;
using System.Collections.Generic;

namespace Lune
{
    [Serializable] public sealed class Shipment
    {
        public int source, vendor, building, customer, units, value;
        public TradeGood product;
        public long ordered, due;
    }
    public sealed partial class State
    {
        public int region, intercityOrders, goodsExported;
        public long tradeRevenue;
        public List<Shipment> freight=new List<Shipment>();
    }

    // IDs are local to a settlement. Saves, notifications and trade use (region, id) pairs.
    // Only the observed area needs renderable meshes. Every area shares the same calendar.
    public sealed partial class World
    {
        static readonly string[] RegionNames={
            "王都リュネ","麦の谷ロアン","白樺の森イリス","港町ベルナ","泉の町ロゼ","鉱山町エール",
            "麦の里ファル","青の湖リディ","市壁の町ベイル","高原のノルン","クローネ農園","霧の峠モーラ",
            "海辺のアレン","水都アリシア","紅葉の丘シエラ","修道領セト"};
        static readonly string[] KinNames={"ルネ","ロア","ユル","ベル","リス","エル","ファル","リド",
            "ベイ","ノル","クロ","モル","アル","シア","シエ","セト"};
        World[] districts;
        public int Region=>Data.region;
        public string RegionName=>RegionNames[Region];
        public IReadOnlyList<World> Towns=>districts;
        public int Population
        {
            get
            {
                int n=0;
                for(int i=0;i<districts.Length;i++)n+=districts[i].active.Count;
                return n;
            }
        }
        public static int DistrictCount(Scenario scene)=>scene==Scenario.Provinces?6:scene==Scenario.Continent?16:1;
        void Attach(World[] places)
        {
            for(int i=0;i<places.Length;i++)places[i].districts=places;
        }
        public List<State> OtherTowns()
        {
            var states=new List<State>(districts.Length-1);
            foreach(var w in districts)if(w!=this)states.Add(w.Data);
            return states;
        }
        public static World Restore(State current,List<State> others)
        {
            if(current==null)throw new ArgumentException("町の記録がありません");
            int n=DistrictCount(current.scene);
            if((others?.Count??0)!=n-1)throw new ArgumentException("地域数が一致しません");
            if(n==1)return new World(current);
            var places=new World[n];
            void Read(State state)
            {
                if(state==null || (uint)state.region>=n || places[state.region]!=null ||
                    state.tick!=current.tick || state.scene!=current.scene || state.freight==null ||
                    state.region!=current.region && state.controlled!=-1)
                    throw new ArgumentException("地域または日時の記録が不正です");
                places[state.region]=new World(state,true);
            }
            Read(current);
            foreach(var state in others)Read(state);
            foreach(var to in places)foreach(var f in to.Data.freight)
            {
                if(f==null || f.source==to.Region || (uint)f.source>=n || places[f.source].PersonAt(f.vendor)==null ||
                    to.PersonAt(f.customer)==null || to.Shop(f.building)==null || f.units<=0 ||
                    f.value<=0 || (uint)f.product>4 || f.ordered<0 || f.ordered>to.Now || f.due<=f.ordered)
                    throw new ArgumentException("荷送りの記録が不正です");
            }
            places[0].Attach(places);
            return places[current.region];
        }
        void SeedTownship()
        {
            SeedHouses();
            if(Data.scene==Scenario.Continent)
            {
                // Travellers lodge at the inn until they can find a home of their own.
                for(int i=0;i<10;i++)
                {
                    Profession job=Trades[(i+Region)%Trades.Length];
                    var p=AddResident(NameFor(Count),19+Choose(26),job,(Species)Choose(5),i%2!=0,
                        Town.Inn+new Spot(-1.47f+i%5*.73f,-.22f-i/5*.69f),0,81+Choose(201),
                        job==Profession.Warrior?Dream.Adventure:Dream.Mastery);
                    if(job==Profession.Guard)p.hasSword=p.equipped=true;
                }
            }
            Hero.nextTrip=Hz*RandomInt(27,145);Hero.nextWork=Hz*RandomInt(2,17);
            Hero.equipped=Hero.hasSword=Region%2==0;
            Mage.nextWork=Hz*RandomInt(3,19);
            foreach(var p in active)
                if(p.IsCreature)p.name=KinNames[Region]+"の"+p.name;
            Shop(2).Change(TradeGood.Groceries,Region%5==1?190:38);
            Shop(16).Change(TradeGood.Ration,Region%5==2?58:7);
            Shop(15).Change(TradeGood.Armour,Region%5==0?8:1);
            Shop(16).Change(TradeGood.Remedy,Region%5==4?35:5);
        }
        void OpenRoutes()
        {
            // The bakery starts with an order in transit. Both ends pay the same wholesale price.
            Import(Shop(2),TradeGood.Groceries,18);
        }
        int BuyFromNeighbour(Stock shop,TradeGood goods,int wanted,int unitPrice)
        {
            if(districts.Length==1 || Storming)return 0;
            World origin=null;Stock stock=null;
            int spare=0;
            for(int i=1;i<districts.Length;i++)
            {
                var peer=districts[(Region+i)%districts.Length];
                if(peer.Data.abandoned || peer.Storming)continue;
                int reserve=goods==TradeGood.Groceries?peer.active.Count:goods==TradeGood.Ration?8:3;
                void Assess(Stock s)
                {
                    if(!s.Carries(goods) || !peer.Trading(s))return;
                    int available=s.Count(goods)-reserve;
                    if(available>spare){spare=available;stock=s;origin=peer;}
                }
                Assess(peer.Data.shop);
                foreach(var s in peer.Data.stalls)Assess(s);
            }
            if(spare==0)return 0;
            int amount=Math.Min(spare,wanted),value=amount*unitPrice;
            var buyer=PersonAt(shop.owner);var trader=origin.PersonAt(stock.owner);
            stock.Change(goods,-amount);stock.sold[(int)goods]+=amount;stock.sales++;stock.revenue+=value;
            origin.Wallet(trader).Credit(value);
            origin.Data.tradeRevenue+=value;origin.Data.goodsExported+=amount;
            Data.intercityOrders++;
            var order=new Shipment{source=origin.Region,vendor=trader.id,customer=buyer.id,building=shop.building,product=goods,
                units=amount,value=value,ordered=Now,due=shop.due[(int)goods]};
            Data.freight.Add(order);
            if(Data.freight.Count>24)Data.freight.RemoveAt(0);
            string what=Settings.Goods[(int)goods]+amount+"点";
            if(Data.intercityOrders<=2 || goods==TradeGood.Armour || goods==TradeGood.Sword)
            {
                Note(Fact.Supply,buyer,$"{buyer.name}が{origin.RegionName}に{what}を注文。代金は{value}G。");
                origin.Note(Fact.Supply,trader,$"{trader.name}が{RegionName}に{what}を発送。売上は{value}G。");
            }
            return value;
        }
    }
}
