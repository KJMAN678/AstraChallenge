using System;

namespace Lune
{
    public sealed partial class World
    {
        static void Learn(Person p)
        {
            if(!p.CanWork)return;
            int mask=1<<(2*(int)p.job);
            if(p.Level>0)p.learned|=mask;
            if(p.Level>=4)p.learned|=mask<<1;
        }
        public bool CanUse(Person p,Skill skill)=>p!=null && p.CanWork && (int)skill/2==(int)p.job &&
            (p.learned & 1<<(int)skill)!=0;
        public static int ExperienceCost(int level)=>50+20*level+Math.Max(0,level-15)*Math.Max(0,level-15)*2;
        public void EarnXP(Person p,int points)
        {
            if(!p.CanWork||p.Level>=99||points<=0)return;
            int which=(int)p.job;
            p.experience[which]+=points;
            while(p.Level<99 && p.experience[which]>=ExperienceCost(p.Level))
            {
                p.experience[which]-=ExperienceCost(p.Level);
                p.levels[which]++;
                Learn(p);
                if(p.Level<=5 || p.Level%5==0)
                    Note(Fact.Skill,p,$"{p.name}の{p.JobName}の腕がLv.{p.Level}になった。");
            }
        }
        public static int School(Profession job)=>job switch
        {
            Profession.Mage=>(int)Place.Guild,Profession.Priest=>(int)Place.Church,
            Profession.Guard=>(int)Place.Barracks,Profession.Merchant=>(int)Place.Goods,
            Profession.Tamer=>(int)Place.Watch,Profession.Bard=>(int)Place.Inn,
            Profession.Smith=>(int)Place.Forge,_=>(int)Place.Guild
        };
        public static string Requirement(Profession job)=>job switch
        {
            Profession.Hero=>"星の印を持つ者だけが就ける特別職",
            Profession.Warrior=>"稽古場で基礎訓練を終える",Profession.Mage=>"基礎魔法の試験に合格する",
            Profession.Priest=>"教会で修行する",Profession.Merchant=>"空き店舗と開業資金85Gを用意する",
            Profession.Guard=>"近衛兵の採用試験に合格する",Profession.Tamer=>"魔王軍に入り、育成訓練を受ける",
            Profession.Bard=>"白鹿亭で芸を披露する",_=>"工房で見習い課程を修了する"
        };
        public void RequestTraining(Person p,Profession job)
        {
            if(job==Profession.Hero && p.legend==LegendOrigin.None)return;
            if(!p.Adult||p.IsCreature||!p.Alive || (p.job==job&&!p.apprentice))return;
            p.revision++;p.wantsJob=true;p.aspiring=job;p.nextTraining=Now;
        }
        public bool CompleteTraining(Person p,Profession job)
        {
            if(!p.Alive||!p.Adult||p.IsCreature || job==Profession.Hero && p.legend==LegendOrigin.None)return false;
            if(job==Profession.Guard && p.strength+p.vitality+p.agility<21){p.traits[3]++;return false;}
            if(job==Profession.Mage&&p.intellect<7){p.traits[5]++;return false;}
            if(job==Profession.Tamer && !p.army)return false;
            p.completedTraining|=1<<(int)job;
            return true;
        }
        public int VacantShop()
        {
            foreach(int id in new[]{3,2,15,16,4,8,9})
            {
                Stock s=Shop(id);
                if(!Available(id) || s!=null && s.owner>=0)continue;
                // Do not sell a shop out from under a merchant awaiting revival.
                if(!Data.people.Exists(p=>p.shop==id && p.job==Profession.Merchant && RescuePending(p)))return id;
            }
            return -1;
        }
        public bool ChangeJob(Person p,Profession job)
        {
            if(p==null||!p.Alive||!p.Adult||p.IsCreature || p.foreigner || (!p.apprentice && p.job==job)||
               p.act==Intent.Battle || p.act==Intent.Fallen ||p.act==Intent.Duel)return false;
            if(job==Profession.Hero && (p.legend==LegendOrigin.None || p.army))return false;
            int site=-1;
            if(job==Profession.Merchant)
            {
                site=VacantShop();
                if(site<0 || !Wallet(p).Debit(Settings.BusinessCapital))return false;
                p.completedTraining|=1<<(int)job;
            }
            else if((p.completedTraining & 1<<(int)job)==0 || (job==Profession.Tamer && !p.army))return false;
            if(p.job==Profession.Merchant && p.shop>=0)
            {
                Stock s=Shop(p.shop);
                if(s!=null && s.owner==p.id){s.owner=-1;s.closed=true;}
                p.shop=-1;
            }
            p.wantsJob=p.training=false;
            p.onDuty=false;
            p.revision++;p.job=p.aspiring=job;
            p.apprentice=false;
            p.levels[(int)job]=Math.Max(1,p.levels[(int)job]);
            if(job==Profession.Merchant){p.shopAmbition=false;OpenShop(p,site);}
            p.equipped=p.hasSword && (job==Profession.Warrior || job==Profession.Guard || job==Profession.Hero);
            p.nextWork=Now;
            SetAct(p,p.manual?Intent.Manual:Intent.Rest,2,"新しい日々が始まる。");
            Learn(p);
            Note(Fact.Change,p,$"{p.name}は{p.JobName}になった。");
            TryIndependence(p);
            return true;
        }
        void JobTarget(Person p,out Spot place,out int house,out Intent work)
        {
            house=-1;place=Town.Concert;work=Intent.Work;
            switch(p.job)
            {
                case Profession.Hero:place=Town.At(Place.Guild);work=Intent.Train;break;
                case Profession.Warrior:TryTrainingPlace(p,out place);work=Intent.Train;break;
                case Profession.Guard:
                    place=Choose(4) switch {0=>Town.Exit,1=>Town.At(Place.Castle),2=>Town.At(Place.Barracks),_=>new Spot(4.7f,.76f)};
                    work=Intent.Patrol;break;
                case Profession.Merchant:
                    house=p.shop;place=house<0?Town.Inn:AtShop(house);work=Intent.Tend;break;
                case Profession.Priest:house=(int)Place.Church;place=Town.Door(house);work=Intent.Pray;break;
                case Profession.Smith:house=(int)Place.Forge;place=Town.Door(house);work=Intent.Forge;break;
                case Profession.Bard:place=Choose(2)==0?Town.Concert:Town.Inn;work=Intent.Perform;break;
                case Profession.Mage:house=(int)Place.Guild;place=Town.Door(house);work=Intent.Study;break;
                case Profession.Tamer:place=Town.Trail;work=Intent.Work;break;
            }
        }
        void PayForWork(Person p)
        {
            p.tasks++;p.lastWorkDay=Day;
            if(p.royal && p.tasks%3==0)Recognise(p,p.job==Profession.Guard?2:0,p.job==Profession.Guard?0:1);
            int income=0;
            switch(p.job)
            {
                case Profession.Hero:case Profession.Warrior:income=10+Choose(5);break;
                case Profession.Priest:income=12;break;
                case Profession.Mage:income=11+Math.Min(5,p.Level/4);break;
                case Profession.Guard:income=15;break;
                case Profession.Tamer:income=11+p.handling/3;break;
                case Profession.Bard:
                    income=5+Choose(6)+p.charm/2;
                    foreach(var other in active)
                    {
                        if(!other.Alive || other.IsCreature || other.family==p.family || !other.Adult || other.pos.Distance(p.pos)>3 ||Wallet(other).gold<20)continue;
                        if(Wallet(other).Debit(1)){Wallet(other).leisureToday++;income++;}
                    }
                    break;
                case Profession.Smith:
                    if(Develop(p))break;
                    if(p.goodsCrafted>=2)
                    {
                        p.goodsCrafted--;income=28; // A trader buys surplus at the gates.
                    }
                    else if(Wallet(p).Debit(10))p.goodsCrafted++;
                    else income=12; // Repairs require no new ingot.
                    break;
                case Profession.Merchant:
                    if(p.army && IsRealm){income=12;Restock(true,2);break;}
                    var shop=Shop(p.shop);
                    if(shop!=null)
                    {
                        OrderGoods(shop);
                        // Visitors buy a small quantity of local stock, using the same price as residents.
                        TradeGood g=shop.Carries(TradeGood.Ration)?TradeGood.Ration:
                                    shop.building==(int)Place.Armour?TradeGood.Armour:TradeGood.Sword;
                        int demand=shop.Price(g)>Settings.Prices[(int)g]*3/2?15:
                                   shop.Price(g)>Settings.Prices[(int)g]?7:3;
                        if(shop.Count(g)>1 && Choose(demand)==0)
                        {
                            shop.Change(g,-1);shop.sales++;shop.sold[(int)g]++;
                            shop.revenue+=income=shop.Price(g);
                        }
                    }
                    break;
            }
            if(income>0)Wallet(p).Credit(income);
            EarnXP(p,6+Choose(5));
            if(p.tasks==1 && income>0 && p.job!=Profession.Merchant)
                Note(Fact.Duty,p,$"{p.name}は{p.JobName}の仕事で{income}Gを受け取った。");
            p.nextWork=Now+(int)((p.job==Profession.Merchant?Random(17,43):Wallet(p).gold<55?Random(40,80):Random(122,215))*Hz);
            p.onDuty=false;
        }
    }
}
