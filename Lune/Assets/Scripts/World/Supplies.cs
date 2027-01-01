using System;

namespace Lune
{
    public readonly struct Risk
    {
        public readonly float score;
        public readonly string reason;
        public Risk(float value,string why){score=value;reason=why;}
    }
    public sealed partial class World
    {
        public Risk ExpeditionRisk(Person p,Mission mission)
        {
            float risk=mission==Mission.Castle?.36f:mission==Mission.Dungeon?.15f:0;
            float score=.29f+.56f*p.courage+Math.Min(.21f,p.Level*.016f)-risk;
            string motive=p.courage>=.69f?"勇敢":p.courage<.36f?"慎重":"経験";
            if(p.food<=0){score-=.09f;motive+="・食料不足";}
            if(p.hasArmour || p.remedies>0){score+=.06f;motive+="・準備済み";}
            if(p.hp<p.maxHP*.56f){score-=.3f;motive+="・負傷";}
            if(p.dream==Dream.DefeatKing && mission==Mission.Castle){score+=.35f;motive+="・討伐の夢";}
            return new Risk(score,motive);
        }

        public Person Rations(Person p)
        {
            if(p.food>0)return p;
            var c=Party(p);
            if(c==null || c.stage==Journey.Assemble)return null;
            Person companion=null;
            foreach(int id in c.roster)
            {
                var other=PersonAt(id);
                if(other==p || !other.CanFight || other.food<=0 || other.pos.Distance(p.pos)>5 ||
                    other.food==1 && other.hunger>=.78f)continue;
                if(companion==null || companion.food<other.food)companion=other;
            }
            return companion;
        }
        public bool EatOnRoad(Person p)
        {
            if(p==null || !p.CanFight)return false;
            var vendor=Rations(p);
            if(vendor==null)return false;
            vendor.food--;p.meals++;p.hunger=.025f;
            if(vendor==p)p.Think("携帯食があってよかった。",Now);
            else
            {
                p.Regard(vendor,4,Now);
                p.Think("分けてくれてありがとう。",Now);vendor.Think("まだ食べられる？",Now);
                Note(Fact.Meal,vendor,$"{vendor.name}が道中で{p.name}に携帯食を分けた。",p);
            }
            return true;
        }

        public bool DirectBuy(TradeGood item,int building=-1)
        {
            var p=PersonAt(Data.controlled);
            if(p==null || p.rescuing>=0 || !p.CanFight || p.IsCreature || p.Infant || p.party>=0 || p.battle>=0 ||
                (uint)item>=Settings.Goods.Length || Equipment.IsGear(item) && !p.Improves(item))return false;
            var store=building<0?FindShop(p,item):Shop(building);
            if(store==null || store.closed || store.owner<0 || store.owner==p.id || Destroyed(store.building) ||
               !store.Carries(item) || store.Count(item)<=0 || Wallet(p).gold<store.Price(item))return false;
            TakeControl(p);
            if(p.id<3)Data.living=true;
            NoLongerBusy(p);
            ShopPlan(p,store,item,Settings.Goods[(int)item]+"を探そう。");
            p.namedShop=building>=0 && p.act==Intent.Travel;
            return p.act==Intent.Travel;
        }
        bool PrepareSupplies(Person p)
        {
            if(p.nextSupply>Now || !Adventurer(p))return false;
            bool Browse(TradeGood g,string thought,int keep)
            {
                var shop=FindShop(p,g,-1,true);
                if(shop==null || Wallet(p).gold-shop.Price(g)<keep)return false;
                ShopPlan(p,shop,g,thought);
                return true;
            }
            if(p.food<1 && Browse(TradeGood.Ration,"旅の食べ物もそろえよう。",0))return true;
            if(Day==0 && p.dream!=Dream.DefeatKing)return false;
            int reserve=Reserve(Wallet(p));
            if(SeekUpgrade(p,reserve))return true;
            if(!p.hasArmour && p.job==Profession.Warrior &&
               Browse(TradeGood.Armour,"胸当てを着けていこう。",reserve))return true;
            return p.remedies==0 && Browse(TradeGood.Remedy,"念のため、薬草も。",reserve);
        }

        public bool UseRemedy(Person p)
        {
            if(p==null || !p.CanFight || p.remedies<=0 || p.hp>=p.maxHP*.32f || p.battle<0 ||
               p.castingAt>=0 || p.order==Order.Retreat || Fight(p).duel || Now<p.readyAt)return false;
            p.remedies--;p.hp=Math.Min(p.maxHP,p.hp+28);p.readyAt=Now+Hz*2;p.Stay();
            p.Think("薬草が効いてきた。",Now);return true;
        }
    }
}
