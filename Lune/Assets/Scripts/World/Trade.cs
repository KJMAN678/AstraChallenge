using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class Stock
    {
        public int owner=-1,building=-1;
        public int[] amounts=new int[Settings.Goods.Length];
        public int[] prices=(int[])Settings.Prices.Clone();
        public int[] sold=new int[Settings.Goods.Length];
        public int[] inbound=new int[Settings.Goods.Length];
        public long[] due=new long[Settings.Goods.Length];
        public int outlay;
        public bool closed;
        public int Count(TradeGood item)=>item==TradeGood.Sword?swords:amounts[(int)item];
        public int Price(TradeGood item)=>item==TradeGood.Sword?price:prices[(int)item];
        public void Change(TradeGood item,int amount)
        {
            if(item==TradeGood.Sword)swords+=amount;
            else amounts[(int)item]+=amount;
        }
        public bool Carries(TradeGood item)
        {
            if((uint)item>=Settings.Goods.Length)return false;
            switch((Place)building)
            {
                case Place.Weapon:return Equipment.IsGear(item);
                case Place.Armour:return Equipment.IsGear(item);
                case Place.Bakery:return item==TradeGood.Groceries||item==TradeGood.Ration;
                default:return item==TradeGood.Remedy||item==TradeGood.Ration||item==TradeGood.Groceries;
            }
        }
        public int Reprice(TradeGood item)
        {
            int i=(int)item,basis=Settings.Prices[i],previous=Price(item),count=Count(item);
            int current=previous;
            if(count<=1)current+=Math.Max(1,basis/8);
            else if(sold[i]==0 && count>=4)current-=Math.Max(1,basis/10);
            else if(count>=3 || count==2 && sold[i]==0 && previous>basis)current+=Math.Sign(basis-current);
            current=Math.Clamp(current,(basis+1)/2,basis*2);
            if(item==TradeGood.Sword)price=current;
            else prices[i]=current;
            sold[i]=0;
            return current;
        }
    }
    public sealed partial class State
    {
        public List<Stock> stalls=new List<Stock>();
    }
    public sealed partial class World
    {
        public static Spot AtShop(int building)=>building==3?Town.Vendor:Town.Door(building)+new Spot(.58f,-.03f);
        public static Spot CounterAt(Stock s)=>s.building==3?Town.Customer:Town.Door(s.building)+new Spot(.38f,-1.04f);
        public Stock Shop(int id)
        {
            if(id==Data.shop.building)return Data.shop;
            foreach(var s in Data.stalls)if(s.building==id)return s;
            return null;
        }
        public bool Trading(Stock s)
        {
            if(s==null||s.closed||Data.abandoned||Destroyed(s.building))return false;
            var person=PersonAt(s.owner);
            return person!=null && person.job==Profession.Merchant && person.act==Intent.Tend &&
                   person.pos.Distance(AtShop(s.building))<=.54f;
        }
        public Stock OpenShop(Person p,int building)
        {
            if(p==null || !Available(building)||p.job!=Profession.Merchant || building<0 || building>=Town.Houses.Length)return null;
            Stock s=Shop(building);
            if(s!=null && s.owner!=p.id && s.owner>=0)return null;
            if(s==null)
            {
                s=new Stock{building=building,swords=building==15?2:0};
                for(int j=1;j<Equipment.BasicGoods;j++)
                {
                    TradeGood g=(TradeGood)j;
                    if(s.Carries(g))s.Change(g,j==1?36:j==3?3:12);
                }
                Data.stalls.Add(s);
            }
            p.shop=building;s.owner=p.id;s.closed=false;
            return s;
        }
        public bool Buy(Person p,Stock s,TradeGood g,int quantity=1)
        {
            if(!Trading(s)||p==null||!p.Alive || p.id==s.owner || !s.Carries(g) ||quantity<1 ||
               s.Count(g)<quantity || p.pos.Distance(CounterAt(s))>.8f)return false;
            if(Equipment.IsGear(g) && (quantity!=1 || !p.Improves(g)))return false;
            int price=s.Price(g);
            if(price<=0 || quantity>int.MaxValue/price)return false;
            int total=price*quantity;
            var vendor=PersonAt(s.owner);
            var from=Wallet(p);var to=Wallet(vendor);
            if(from!=to)
            {
                if(!from.Debit(total))return false;
                from.goodsToday+=total;to.Credit(total);s.revenue+=total;
            }
            s.Change(g,-quantity);
            s.sold[(int)g]+=quantity;s.sales++;
            switch(g)
            {
                case TradeGood.Sword:case TradeGood.SteelBlade:case TradeGood.MoonBlade:
                    p.hasSword=true;p.swordTier=Equipment.Tier(g);break;
                case TradeGood.Armour:case TradeGood.SteelPlate:case TradeGood.MoonPlate:
                    p.hasArmour=true;p.armourTier=Equipment.Tier(g);break;
                case TradeGood.Groceries:from.pantry+=quantity;Data.foodBought+=quantity;break;
                case TradeGood.Ration:p.food+=quantity;break;
                case TradeGood.Remedy:p.remedies+=quantity;break;
            }
            if(Equipment.IsGear(g))
            {
                string fee=from!=to?$"{total}Gを支払った。":"家族の店から受け取った。";
                Note(Fact.Sale,p,$"{p.name}が{vendor.name}の店で{Settings.Goods[(int)g]}を購入。{fee}",vendor);
            }
            return true;
        }
        public WhenClosed ClosedChoice(Person p,bool another,bool hasTime)
        {
            if(another && (p.curiosity>.5f || !hasTime))return WhenClosed.TryAnother;
            if(!hasTime || p.diligence>.77f || p.waits%3==2)return WhenClosed.ComeBack;
            return WhenClosed.Wait;
        }
        public Stock FindShop(Person p,TradeGood item,int ignore=-1,bool onlyOpen=false,bool browse=false)
        {
            Stock best=null;float score=float.MaxValue;
            void Consider(Stock s)
            {
                if(s.closed || s.owner<0 || s.owner==p.id||s.building==ignore||!s.Carries(item)||
                    s.Count(item)<=0 || !browse && Wallet(p).gold<s.Price(item))return;
                bool open=Trading(s);
                if(!open&&onlyOpen)return;
                float cost=(open?0:29)+p.pos.Distance(CounterAt(s))+p.thrift*s.Price(item)*.6f;
                if(cost<score){best=s;score=cost;}
            }
            Consider(Data.shop);foreach(var s in Data.stalls)Consider(s);
            return best;
        }
        public static int Wholesale(TradeGood item)=>Math.Max(1,Settings.Prices[(int)item]*3/5);
        public Stock OwnStore(Person p)
        {
            if(p==null || p.job!=Profession.Merchant || !p.CanWork || p.shop<0 || p.party>=0 || p.battle>=0 ||
               p.army || Data.abandoned || !Available(p.shop))return null;
            var shop=Shop(p.shop);
            return shop!=null && shop.owner==p.id && !shop.closed?shop:null;
        }

        public Person Supplier(TradeGood item)
        {
            if(!Equipment.IsGear(item) || !Available((int)Place.Forge))return null;
            Person best=null;
            foreach(var smith in active)
            {
                if(smith.job!=Profession.Smith || smith.army || !smith.CanWork || smith.battle>=0 ||
                   smith.Finished(item)<1 || best!=null && best.Finished(item)>=smith.Finished(item))continue;
                best=smith;
            }
            return best;
        }

        public bool OrderForShop(TradeGood item,int count,int supplier=-1)
        {
            var owner=PersonAt(Data.controlled);
            var shop=OwnStore(owner);
            if(shop==null || !Possessing(owner) || (uint)item>=(uint)Settings.Goods.Length || !shop.Carries(item) ||
               count<1 || count>99 || shop.Count(item)>int.MaxValue-count-shop.inbound[(int)item])return false;
            if(supplier>=0)
            {
                var smith=PersonAt(supplier);
                return smith!=null && smith==Supplier(item) && FromSmith(shop,smith,item,count);
            }
            if(!Import(shop,item,count))return false;
            Note(Fact.Supply,owner,$"{owner.name}が町外から{Settings.Goods[(int)item]}を{count}点発注。仕入れに{Wholesale(item)*count}G。");
            return true;
        }

        public bool FromSmith(Stock s,Person smith,TradeGood item,int count=1)
        {
            if(s==null || s.closed || count<1 || count>99 || !Equipment.IsGear(item) ||
               !s.Carries(item) || smith==null || smith.job!=Profession.Smith || !smith.CanWork ||
               smith.Finished(item)<count || s.Count(item)>int.MaxValue-count)return false;
            var owner=PersonAt(s.owner);
            if(owner==null || owner.job!=Profession.Merchant || !owner.Alive)return false;
            int cost=Wholesale(item)*count;
            if(Wallet(owner)!=Wallet(smith))
            {
                if(!Wallet(owner).Debit(cost))return false;
                Wallet(smith).Credit(cost);s.outlay+=cost;
            }
            s.Change(item,count);smith.TakeFinished(item,count);Data.craftSales+=count;
            Note(Fact.Supply,owner,$"{owner.name}が{smith.name}の工房から{Settings.Goods[(int)item]}を{count}点仕入れた。",smith);
            return true;
        }
        public bool Import(Stock s,TradeGood g,int n)
        {
            if(s==null || s.closed || !s.Carries(g) || Equipment.Special(g) || n<=0||n>5000)return false;
            var p=PersonAt(s.owner);int i=(int)g;
            if(p==null||!p.Alive||p.job!=Profession.Merchant||s.inbound[i]>0)return false;
            int amount=Wholesale(g)*n;
            if(!Wallet(p).Debit(amount))return false;
            s.inbound[i]=n;s.due[i]=Now+DayTicks;s.outlay+=amount;
            int local=BuyFromNeighbour(s,g,n,amount/n);
            Data.importsMoney+=amount-local;
            return true;
        }
        public void Unload(Stock s)
        {
            if(Storming)return;
            for(int i=0;i<Equipment.BasicGoods;i++)if(s.inbound[i]>0 && s.due[i]<=Now)
            {
                s.Change((TradeGood)i,s.inbound[i]);Data.imports+=s.inbound[i];s.inbound[i]=0;s.due[i]=0;
            }
        }

        void OrderGoods(Stock s)
        {
            if(s==null||s.owner<0||s.closed)return;
            OrderSpecials(s);
            for(int i=0;i<Equipment.BasicGoods;i++)
            {
                TradeGood g=(TradeGood)i;
                if(!s.Carries(g)||s.inbound[i]!=0)continue;
                int count=s.Count(g);
                if(g==TradeGood.Sword||g==TradeGood.Armour)
                {
                    if(count>=2)continue;
                    bool found=false;
                    foreach(var smith in Data.people)
                    {
                        if(smith.job!=Profession.Smith)continue;
                        if(FromSmith(s,smith,g)){found=true;break;}
                    }
                    if(!found && count==0)Import(s,g,1);
                }
                else
                {
                    int demand=i==1?Math.Max(14,active.Count*2):i==2?9:5;
                    if(count>demand)continue;
                    int canAfford=Math.Max(0,Wallet(PersonAt(s.owner)).gold-14)/Wholesale(g);
                    Import(s,g,Math.Min(demand,canAfford));
                }
            }
        }
    }
}
