using System;

namespace Lune
{
    public sealed partial class World
    {
        public bool DirectAction(Intent intent)
        {
            Person p=PersonAt(Data.controlled);
            if(p==null || p.party>=0 || p.battle>=0 ||!p.CanFight)return false;
            if(p.IsCreature && intent!=Intent.Play && intent!=Intent.Sleep && intent!=Intent.Eat && intent!=Intent.Social)return false;
            if(intent==Intent.Work && !p.CanWork || intent==Intent.Change && !p.wantsJob ||
               intent==Intent.Shop && FindShop(p,TradeGood.Ration)==null || p.rescuing>=0)return false;
            if(intent!=Intent.Work && intent!=Intent.Sleep && intent!=Intent.Eat && intent!=Intent.Social &&
               intent!=Intent.Play && intent!=Intent.Bath && intent!=Intent.Toilet && intent!=Intent.Shop && intent!=Intent.Change)return false;
            TakeControl(p);
            NoLongerBusy(p);
            if(p.IsCreature)
            {
                if(intent==Intent.Play)return Direct(p.home);
                if(intent==Intent.Sleep){SetAct(p,Intent.Camp,15);p.tired=.12f;return true;}
                if(intent==Intent.Eat){EatNow(p,false);return true;}
            }
            // A deliberate change to an actor's routine ends the introductory trip.
            if(p.id<3&&!Data.living)Data.living=true;
            if(IsRealm && !p.IsCreature && CastleRoutine(p,intent))return true;
            if(IsRealm && p.army && !p.IsCreature && (intent!=Intent.Work||p.CanWork) && (intent!=Intent.Change || p.wantsJob) &&
                GarrisonPlan(p,new Choice(intent,1,"憑依")))return true;
            switch(intent)
            {
                case Intent.Work:
                    if(!p.CanWork)return false;
                    JobTarget(p,out var place,out var building,out var work);
                    TravelTo(p,work,place,null,building);break;
                case Intent.Sleep:TravelTo(p,Intent.Sleep,p.home,"少し休みたい。",Wallet(p).house);break;
                case Intent.Eat:MealPlan(p);break;
                case Intent.Social:VisitFriend(p,false);break;
                case Intent.Play:TravelTo(p,Intent.Play,Town.Concert,"広場を歩こう。");break;
                case Intent.Bath:case Intent.Toilet:
                    var door=WashPlace(p,intent==Intent.Bath);
                    TravelTo(p,intent,door,null,Town.NearestHouse(door));break;
                case Intent.Shop:
                    var store=FindShop(p,TradeGood.Ration);
                    if(store==null)return false;
                    ShopPlan(p,store,TradeGood.Ration,"旅の食べ物がほしい。");break;
                case Intent.Change:
                    if(!p.wantsJob)return false;
                    int site=School(p.aspiring);
                    TravelTo(p,Intent.Change,p.aspiring==Profession.Warrior?Town.Training:Town.Door(site),"勉強してみよう。",site);break;
                default:return false;
            }
            return true;
        }
    }
}
