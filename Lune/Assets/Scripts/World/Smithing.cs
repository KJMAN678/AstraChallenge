using System;

namespace Lune
{
    public static class Equipment
    {
        // Keep the original five indexes stable in shops, save files and freight.
        public const int BasicGoods=(int)TradeGood.SteelBlade;
        public static bool Special(TradeGood item)=>(int)item>=BasicGoods && (int)item<Settings.Goods.Length;
        public static bool IsBlade(TradeGood item)=>item==TradeGood.Sword || item==TradeGood.SteelBlade || item==TradeGood.MoonBlade;
        public static bool IsGear(TradeGood item)=>Special(item) || item==TradeGood.Sword || item==TradeGood.Armour;
        public static int Tier(TradeGood item)=>!Special(item)?0:((int)item-BasicGoods)/2+1;
        public static int Level(TradeGood item)=>item switch{
            TradeGood.SteelBlade=>1,TradeGood.SteelPlate=>2,TradeGood.MoonBlade=>4,TradeGood.MoonPlate=>5,_=>0};
        public static int Material(TradeGood item)=>Tier(item)==2?18:12;
        public static string Effect(TradeGood item)=>IsBlade(item)?"攻撃 ＋"+Tier(item)*2:"防御 ＋"+Tier(item);
    }

    [Serializable] public sealed class Smithy
    {
        public int[] ready=new int[4];
        public int plans,progress;
        public TradeGood project; // zero when the bench is free
        public bool Learned(TradeGood g)=>Equipment.Special(g) && (plans & 1<<((int)g-Equipment.BasicGoods))!=0;
        public int Steps(TradeGood g)=>Learned(g)?1:1+Equipment.Tier(g);
        internal Smithy Copy()
        {
            var copy=(Smithy)MemberwiseClone();copy.ready=(int[])ready.Clone();return copy;
        }
    }

    public sealed partial class Person
    {
        public Smithy smithy;
        public int swordTier,armourTier;
        public int BladeBonus=>equipped?2*swordTier:0;
        public int ArmourBonus=>hasArmour?armourTier:0;
        public string BladeName=>Settings.Goods[swordTier==0?0:swordTier==1?5:7];
        public string PlateName=>Settings.Goods[armourTier==0?3:armourTier==1?6:8];
        public bool Improves(TradeGood g)=>Equipment.IsBlade(g)?!hasSword || Equipment.Tier(g)>swordTier:
            Equipment.IsGear(g) && (!hasArmour || Equipment.Tier(g)>armourTier);
        public int Finished(TradeGood g)=>Equipment.Special(g)?smithy?.ready[(int)g-Equipment.BasicGoods]??0:goodsCrafted;
        internal void TakeFinished(TradeGood g,int amount)
        {
            if(Equipment.Special(g))smithy.ready[(int)g-Equipment.BasicGoods]-=amount;
            else goodsCrafted-=amount;
        }
        internal bool ValidGear()
        {
            if((uint)swordTier>2 || (uint)armourTier>2 || swordTier>0 && !hasSword || armourTier>0 && !hasArmour)return false;
            if(smithy==null)return true;
            if(smithy.ready?.Length!=4 || (uint)smithy.plans>15 || Array.Exists(smithy.ready,n=>n<0))return false;
            if(smithy.project==0)return smithy.progress==0;
            return Equipment.Special(smithy.project) && (uint)smithy.progress<smithy.Steps(smithy.project);
        }
    }

    public sealed partial class Stock
    {
        internal void UpgradeShelves()
        {
            if(amounts?.Length!=Equipment.BasicGoods || prices?.Length!=Equipment.BasicGoods ||
               sold?.Length!=Equipment.BasicGoods || inbound?.Length!=Equipment.BasicGoods || due?.Length!=Equipment.BasicGoods)return;
            int n=Settings.Goods.Length;
            Array.Resize(ref amounts,n);Array.Resize(ref prices,n);Array.Resize(ref sold,n);
            Array.Resize(ref inbound,n);Array.Resize(ref due,n);
            for(int i=Equipment.BasicGoods;i<n;i++)prices[i]=Settings.Prices[i];
        }
    }

    public sealed partial class World
    {
        public bool CanDevelop(Person p)=>p!=null && p.job==Profession.Smith && p.CanWork &&
            !p.army && p.battle<0 && p.party<0 && Available((int)Place.Forge);

        public bool DirectDesign(TradeGood item)
        {
            var p=PersonAt(Data.controlled);
            if(!CanDevelop(p) || !Possessing(p) || !Equipment.Special(item) || p.Level<Equipment.Level(item) || p.Finished(item)>=99 || p.rescuing>=0 ||
               Wallet(p).gold<Equipment.Material(item) || p.smithy!=null && p.smithy.project!=0 && p.smithy.project!=item)return false;
            if(p.targetPlace==(int)Place.Forge &&
               (p.act==Intent.Forge && p.onDuty || p.act==Intent.Travel && p.plan==Intent.Forge))TakeControl(p);
            else if(!DirectTravel(p,Intent.Forge,Town.At(Place.Forge),(int)Place.Forge))return false;
            p.smithy??=new Smithy();
            p.smithy.project=item;
            return true;
        }

        bool Develop(Person p)
        {
            if(!CanDevelop(p) || p.act!=Intent.Forge || p.targetPlace!=(int)Place.Forge)return false;
            var book=p.smithy??=new Smithy();
            var purse=Wallet(p);
            // Ordinary repairs and iron work still pay the bills between projects.
            if(book.project==0 && !p.manual && p.tasks%3==0)
            {
                for(int i=Equipment.BasicGoods;i<Settings.Goods.Length;i++)
                {
                    var item=(TradeGood)i;
                    if(p.Level<Equipment.Level(item) || book.Learned(item) || purse.gold<Reserve(purse)+Equipment.Material(item))continue;
                    book.project=item;break;
                }
                if(book.project==0)
                    for(int i=Settings.Goods.Length-1;i>=Equipment.BasicGoods;i--)
                    {
                        var item=(TradeGood)i;
                        if(!book.Learned(item) || p.Finished(item)>0 || purse.gold<Reserve(purse)+Equipment.Material(item) ||
                           FindShop(p,item,-1,false,true)!=null)continue;
                        book.project=item;break;
                    }
            }
            var g=book.project;
            if(g==0 || p.Level<Equipment.Level(g) || p.Finished(g)>=99 || !purse.Debit(Equipment.Material(g)))return false;
            string name=Settings.Goods[(int)g];
            book.progress++;
            if(book.progress<book.Steps(g))
            {
                p.Think(purse.gold<Equipment.Material(g)?name+"の試作は材料費が貯まるまでお預けだ。":
                    name+"を試作中だ。もう一度、火にかけよう。",Now);
                return true;
            }
            bool learned=book.Learned(g);
            int slot=(int)g-Equipment.BasicGoods;
            book.ready[slot]++;book.plans|=1<<slot;
            book.project=0;book.progress=0;
            if(!learned)Note(Fact.Skill,p,$"{p.name}が「{name}」を開発。最初の一品が完成した。");
            p.Think(name+"が完成した！",Now);
            return true;
        }

        void OrderSpecials(Stock shop)
        {
            if(!shop.Carries(TradeGood.Sword) || !Available(shop.building))return;
            var owner=PersonAt(shop.owner);
            if(owner==null || owner.manual || !owner.CanWork)return;
            var money=Wallet(owner);
            for(int i=Equipment.BasicGoods;i<Settings.Goods.Length;i++)
            {
                var item=(TradeGood)i;
                if(shop.Count(item)>0 || money.gold<Reserve(money)+Wholesale(item))continue;
                var smith=Supplier(item);
                if(smith!=null && FromSmith(shop,smith,item))break;
            }
        }

        bool SeekUpgrade(Person p,int reserve)
        {
            for(int i=Settings.Goods.Length-1;i>=Equipment.BasicGoods;i--)
            {
                var item=(TradeGood)i;
                if(!p.Improves(item) || Equipment.IsBlade(item) && p.job!=Profession.Warrior && !p.Champion)continue;
                var shop=FindShop(p,item,-1,true);
                if(shop==null || Wallet(p).gold-shop.Price(item)<reserve)continue;
                ShopPlan(p,shop,item,"新しい"+Settings.Goods[i]+"を試したい。");return true;
            }
            return false;
        }
    }
}
