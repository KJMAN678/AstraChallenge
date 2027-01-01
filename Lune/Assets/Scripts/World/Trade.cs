using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class Stock
    {
        public int owner=-1,building=-1;
        public int[] amounts={0,0,0,0,0};
        public int[] prices=(int[])Settings.Prices.Clone();
        public int[] sold=new int[5];
        public int[] inbound=new int[5];
        public long[] due=new long[5];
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
            switch((Place)building)
            {
                case Place.Weapon:return item==TradeGood.Sword||item==TradeGood.Armour;
                case Place.Armour:return item==TradeGood.Armour||item==TradeGood.Sword;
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
                for(int j=1;j<5;j++)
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
            if(g==TradeGood.Sword && (p.hasSword||quantity!=1))return false;
            if(g==TradeGood.Armour && (p.hasArmour||quantity!=1))return false;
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
                case TradeGood.Sword:p.hasSword=true;break;
                case TradeGood.Armour:p.hasArmour=true;break;
                case TradeGood.Groceries:from.pantry+=quantity;Data.foodBought+=quantity;break;
                case TradeGood.Ration:p.food+=quantity;break;
                case TradeGood.Remedy:p.remedies+=quantity;break;
            }
            if(g==TradeGood.Sword||g==TradeGood.Armour)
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
        public bool FromSmith(Stock s,Person smith,TradeGood item)
        {
            if(s==null|| s.closed || !s.Carries(item) || smith==null || smith.job!=Profession.Smith ||
               !smith.CanWork||smith.goodsCrafted<1 || (item!=TradeGood.Sword && item!=TradeGood.Armour))return false;
            var owner=PersonAt(s.owner);
            if(owner==null || owner.job!=Profession.Merchant || !owner.Alive)return false;
            int cost=Settings.Prices[(int)item]*3/5;
            if(Wallet(owner)!=Wallet(smith))
            {
                if(!Wallet(owner).Debit(cost))return false;
                Wallet(smith).Credit(cost);s.outlay+=cost;
            }
            s.Change(item,1);smith.goodsCrafted--;Data.craftSales++;
            Note(Fact.Supply,owner,$"{owner.name}が{smith.name}の工房から{Settings.Goods[(int)item]}を仕入れた。",smith);
            return true;
        }
        public bool Import(Stock s,TradeGood g,int n)
        {
            if(s==null || s.closed || !s.Carries(g) || n<=0||n>5000)return false;
            var p=PersonAt(s.owner);int i=(int)g;
            if(p==null||!p.Alive||p.job!=Profession.Merchant||s.inbound[i]>0)return false;
            int amount=Math.Max(1,Settings.Prices[i]*3/5)*n;
            if(!Wallet(p).Debit(amount))return false;
            s.inbound[i]=n;s.due[i]=Now+DayTicks;s.outlay+=amount;
            int local=BuyFromNeighbour(s,g,n,amount/n);
            Data.importsMoney+=amount-local;
            return true;
        }
        public void Unload(Stock s)
        {
            if(Storming)return;
            for(int i=0;i<5;i++)if(s.inbound[i]>0 && s.due[i]<=Now)
            {
                s.Change((TradeGood)i,s.inbound[i]);Data.imports+=s.inbound[i];s.inbound[i]=0;s.due[i]=0;
            }
        }

        void OrderGoods(Stock s)
        {
            if(s==null||s.owner<0||s.closed)return;
            for(int i=0;i<5;i++)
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
                    int canAfford=Math.Max(0,Wallet(PersonAt(s.owner)).gold-14)/Math.Max(1,Settings.Prices[i]*3/5);
                    Import(s,g,Math.Min(demand,canAfford));
                }
            }
        }
    }
}
