using System;
using System.Collections.Generic;

namespace Lune
{
    // Scores are compared only when an action ends, or an urgent change wakes the actor.
    public readonly struct Choice
    {
        public readonly Intent action;
        public readonly float score;
        public readonly string reason;
        public Choice(Intent action,float score,string reason)
        {this.action=action;this.score=score;this.reason=reason;}
    }
    public sealed partial class World
    {
        public Choice Decide(Person p)
        {
            Choice best=new Choice(Intent.Rest,.225f,"ひと息つける時間");
            void Try(Intent act,float score,string why)
            {if(score>best.score)best=new Choice(act,score,why);}
            float Urgency(float value)=>value*.65f+value*value*.69f+Math.Max(0,value-.90f)*5;
            if(p.hunger>.55f)Try(Intent.Eat,Urgency(p.hunger)+.022f,"空腹");
            if(p.tired>.77f)Try(Intent.Sleep,Urgency(p.tired)+.015f,"眠気");
            if(p.bladder>.68f)Try(Intent.Toilet,Urgency(p.bladder),"お手洗い");
            if(p.dirty>.55f)Try(Intent.Bath,Urgency(p.dirty)*.82f,"清潔");
            Try(Intent.Play,Urgency(p.bored)*(.69f+p.curiosity*.37f)+(p.dream==Dream.Read?.09f:0),"気晴らし");
            Try(Intent.Social,Urgency(p.lonely)*(.69f+p.extraversion*.41f)+(p.dream==Dream.Friends?.11f:0),"交流");
            Try(Intent.Affection,Urgency(p.homesick)*(.66f+p.empathy*.38f)+(p.dream==Dream.Family?.12f:0),"家族や親友");
            if(p.wantsJob && Now>=p.nextTraining)Try(Intent.Change,.93f,"入職の準備");
            if(p.CanWork)
            {
                if(Now>=p.nextWork)
                {
                    bool reserve=Wallet(p).gold<28;
                    float work=.31f+.265f*p.diligence+(reserve?.27f:0)+(p.job==Profession.Merchant?.22f:0);
                    if(p.dream==Dream.Mastery || p.dream==Dream.Trade && p.job==Profession.Merchant)work+=.11f;
                    if(p.dream==Dream.Protect&&p.job==Profession.Guard)work+=.08f;
                    Try(Intent.Work,work,reserve?"家計の余裕が少ない":"本職");
                }
                bool adventurer=p.job==Profession.Warrior || p.job==Profession.Guard || p.Champion;
                if(Now>=p.nextSupply && adventurer && !p.hasSword && Wallet(p).gold>=40 &&
                   FindShop(p,TradeGood.Sword)!=null)
                    Try(Intent.SeekSword,.57f+p.courage*.13f+(p.dream==Dream.Adventure?.17f:0),"武器をそろえる");
                if(p.hasSword && !p.equipped && adventurer)Try(Intent.Fit,.81f,"装備");
                if(!p.army && Now>=p.nextTrip && ((p.dream==Dream.Adventure && p.equipped && p.job==Profession.Warrior) ||
                    (p.dream==Dream.DefeatKing && IsRealm && (p.job!=Profession.Warrior || p.equipped))))
                    Try(Intent.Explore,(p.Champion?.66f:.42f)+p.courage*.36f+(p.food>0?.08f:0),"旅の夢");
            }
            if(p.dream==Dream.Roam)Try(Intent.Play,.35f,"森の散策");
            return best;
        }
        static bool IsWork(Intent a)=>a==Intent.Tend||a==Intent.Forge||a==Intent.Patrol||
            a==Intent.Perform||a==Intent.Study||a==Intent.Pray||a==Intent.Train||a==Intent.Work;
        static void Drift(Person p)
        {
            float hunger=(p.moving?.00321f:.00252f)*(p.act==Intent.Sleep?.36f:1);
            p.hunger=Math.Min(1.31f,p.hunger+hunger);
            if(p.act!=Intent.Sleep)p.tired=Math.Min(1.32f,p.tired+(p.moving?.00140f:.00116f));
            p.dirty=Math.Min(1.22f,p.dirty+(p.moving?.00233f:.00104f));
            p.bladder=Math.Min(1.28f,p.bladder+.00214f);
            p.bored=Math.Min(1.23f,p.bored+(p.onDuty?.00226f:.00118f));
            p.lonely=Math.Min(1.18f,p.lonely+.00116f+p.extraversion*.00079f);
            p.homesick=Math.Min(1.24f,p.homesick+.00085f+p.empathy*.00061f);
        }
        void NoLongerBusy(Person p)
        {
            p.onDuty=false;p.inside=-1;p.companion=-1;
            p.targetPlace=-1;p.plan=Intent.Rest;p.visit=-1;p.namedShop=false;
        }
        void TravelTo(Person p,Intent plan,Spot location,string words=null,int site=-1)
        {
            if(Destroyed(site))
            {
                int safe=Wallet(p).house;
                if(plan==Intent.Bath ||plan==Intent.Toilet ||plan==Intent.Sleep)
                {location=p.home;site=safe;}
                else if(plan==Intent.Eat)
                {location=p.home;site=-1;}
                else
                {
                    if(plan==Intent.Change)p.nextTraining=Now+Hz*64;
                    if(IsWork(plan))p.nextWork=Now+Hz*65;
                    SetAct(p,p.manual?Intent.Manual:Intent.Rest,9,"今は使えない。");return;
                }
            }
            p.targetPlace=site;p.plan=plan;
            Spot goal=Town.Nearest(location);
            if(!Go(p,Intent.Travel,goal,words)){p.plan=Intent.Rest;p.targetPlace=-1;}
        }
        public Spot WashPlace(Person p,bool bath)
        {
            int facility=bath?(int)Place.Bath:(int)Place.Toilet;
            var publicDoor=Town.Door(facility);
            return p.pos.Distance(p.home)<p.pos.Distance(publicDoor)+.45f?p.home:publicDoor;
        }
        void MealPlan(Person p)
        {
            var funds=Wallet(p);
            if(funds.pantry>0 && (p.thrift>.48f || p.hunger<.85f || p.pos.Distance(p.home)<5))
            {
                TravelTo(p,Intent.Cook,p.home,"家にあるもので作ろう。",funds.house);return;
            }
            if(p.food>0 && (p.pos.x>16 || p.hunger>.86f))
            {
                p.food--;EatNow(p,false);return;
            }
            if(funds.pantry==0 && Now>=p.nextSupply && (p.thrift>.45f || p.cooking>=8) && p.hunger<.98f)
            {
                var store=FindShop(p,TradeGood.Groceries);
                if(store!=null)
                {
                    ShopPlan(p,store,TradeGood.Groceries,"今夜は何を作ろう。");return;
                }
            }
            if(funds.gold<8 && funds.pantry==0)
                TravelTo(p,Intent.Eat,Town.At(Place.Church),"炊き出しに行ってみよう。",(int)Place.Church);
            else if(funds.gold<8)TravelTo(p,Intent.Cook,p.home,"家で食べよう。",funds.house);
            else TravelTo(p,Intent.Eat,Town.Inn,"白鹿亭の煮込みが食べたい。",0);
        }
        void ShopPlan(Person p,Stock s,TradeGood item,string words)
        {
            if(s==null){p.nextSupply=Now+Hz*40;SetAct(p,Intent.Rest,1);return;}
            p.shopping=item;
            TravelTo(p,Intent.Shop,CounterAt(s),words,s.building);
        }
        void HandleShop(Person p)
        {
            Stock s=Shop(p.targetPlace);
            var funds=Wallet(p);
            if(!Trading(s))
            {
                Data.closedVisits++;
                // A clicked counter is a specific order, never spend at a substitute shop.
                if(p.namedShop)
                {
                    if(s!=null && !s.closed && p.act!=Intent.Wait && !Destroyed(s.building))
                    {p.waits++;SetAct(p,Intent.Wait,9,"店主が戻るまで待とう。");return;}
                    p.backLater++;p.nextSupply=Now+Hz*38;
                    SetAct(p,Intent.Rest,2,"この店にはまた来よう。");return;
                }
                var alt=FindShop(p,p.shopping,p.targetPlace,true);
                var pick=ClosedChoice(p,alt!=null,Math.Max(p.hunger,p.tired)<.8f);
                if(pick==WhenClosed.TryAnother)
                {
                    p.elsewhere++;ShopPlan(p,alt,p.shopping,"もう一軒、のぞいてみよう。");return;
                }
                if(pick==WhenClosed.Wait&&p.waits%3!=2)
                {
                    p.waits++;SetAct(p,Intent.Wait,9,"少し待ってみよう。");return;
                }
                p.backLater++;p.nextSupply=Now+Hz*38;
                SetAct(p,Intent.Rest,2,"出直そう。");return;
            }
            int desired=p.shopping==TradeGood.Groceries?3:p.shopping==TradeGood.Ration?2:1;
            int n=Math.Min(desired,Math.Min(s.Count(p.shopping),funds.gold/Math.Max(1,s.Price(p.shopping))));
            if(n<=0 || !Buy(p,s,p.shopping,n))
            {
                Data.shortages++;
                if(s.Count(p.shopping)<=0)Data.shortStock++;
                p.nextSupply=Now+Hz*72;
                SetAct(p,Intent.Rest,3,"あいにく、買えなかった。");return;
            }
            if(Equipment.IsBlade(p.shopping))
                SetAct(p,Intent.Fit,1.9f,"手になじむかな。");
            else if(p.shopping==TradeGood.Groceries && !p.manual)
                TravelTo(p,Intent.Cook,p.home,"買い物も済んだし、帰ろう。",funds.house);
            else SetAct(p,Intent.Rest,1.3f,"これでよし。");
        }
        void EatNow(Person p,bool kitchen)
        {
            SetAct(p,kitchen?Intent.Cook:Intent.Eat,kitchen?15:11,kitchen?"いい匂いがしてきた。":"いただきます。");
        }
        void VisitFriend(Person p,bool affection)
        {
            Person to=BestNeighbour(p,affection);
            if(to!=null)
            {
                p.companion=to.id;
                var towards=(p.pos-to.pos).Unit;
                if(towards.Length<.1f)towards=new Spot(0,-1);
                Spot at=Town.Nearest(to.pos+towards*1.02f);
                TravelTo(p,affection?Intent.Affection:Intent.Social,at,affection?"顔を見ておきたい。":"少し話せるかな。");
                return;
            }
            TravelTo(p,affection?Intent.Affection:Intent.Social,affection?p.home:Town.Concert,affection?"家のことが気になる。":"広場に行ってみよう。");
        }
        Person BestNeighbour(Person p,bool affection)
        {
            float best=-1000;Person match=null;
            foreach(var other in active)
            {
                if(other==p|| !other.Alive ||other.act==Intent.Fallen ||other.act==Intent.Battle||other.act==Intent.Sleep)continue;
                if(other.IsCreature!=p.IsCreature || IsRealm && other.army!=p.army)continue;
                float d=p.pos.Distance(other.pos);
                float score=(p.family==other.family && affection?45:0)+(other.moving?-6:0)-d+Random(0,3);
                FriendshipScore(p,other,affection,ref score);
                if(score>best){match=other;best=score;}
            }
            return match;
        }
        partial void FriendshipScore(Person p,Person other,bool affection,ref float score);
        partial void Conversation(Person a,Person b,bool affection);
        partial void ConsiderQuest(Person p,ref bool handled);
        partial void FamilyChoice(Person p,ref bool handled);
        void Plan(Person p)
        {
            NoLongerBusy(p);p.lastDecision=Now;
            if(!p.Alive)return;
            if(p.manual)
            {
                if(Data.guided)FinishDirection(p);else SetAct(p,Intent.Manual,0);
                return;
            }
            bool handled=false;
            FamilyChoice(p,ref handled);if(handled)return;
            var choice=Decide(p);
            if(IsRealm && CastleRoutine(p,choice.action))return;
            if(IsRealm && p.army && !p.IsCreature && GarrisonPlan(p,choice))return;
            int house=Wallet(p).house;
            switch(choice.action)
            {
                case Intent.Sleep:TravelTo(p,Intent.Sleep,p.home,"今日はもう、まぶたが重い。",house);return;
                case Intent.Eat:MealPlan(p);return;
                case Intent.Bath:case Intent.Toilet:
                    bool bath=choice.action==Intent.Bath;
                    Spot where=WashPlace(p,bath);
                    TravelTo(p,choice.action,where,bath?"汗を流したいな。":"少し急ごう。",Town.NearestHouse(where));
                    return;
                case Intent.Social:case Intent.Affection:VisitFriend(p,choice.action==Intent.Affection);return;
                case Intent.Play:
                    if(p.dream==Dream.Read || p.job==Profession.Mage && Choose(3)==0)
                        TravelTo(p,Intent.Read,Town.Seat,"あと一章だけ。");
                    else
                        TravelTo(p,Intent.Play,Town.Seats[1+Choose(Town.Seats.Length-1)],"広場の風に当たろう。");
                    return;
                case Intent.Change:
                    int site=School(p.aspiring);
                    TravelTo(p,Intent.Change,p.aspiring==Profession.Warrior?Town.Training:Town.Door(site),"新しいことを学びたい。",site);return;
                case Intent.Fit:SetAct(p,Intent.Fit,1.8f);return;
                case Intent.SeekSword:ShopPlan(p,FindShop(p,TradeGood.Sword),TradeGood.Sword,"剣を見に行こう。");return;
                case Intent.Explore:
                    ConsiderQuest(p,ref handled);
                    if(handled)return;
                    TravelTo(p,Intent.Explore,Town.Trail,"森の様子を見てこよう。");return;
                case Intent.Work:
                    JobTarget(p,out var place,out var building,out var work);
                    TravelTo(p,work,place,work==Intent.Tend?"店を開けよう。":"そろそろ取りかかろう。",building);return;
                default:
                    Spot leisure=Town.Nearest(p.home+new Spot(Random(-1,1),Random(-1,-.4f)));
                    if(Choose(3)!=0)leisure=Town.Seats[1+Choose(Town.Seats.Length-1)];
                    TravelTo(p,Intent.Rest,leisure);return;
            }
        }
        void Begin(Person p)
        {
            var plan=p.plan;
            var purse=Wallet(p);
            var other=PersonAt(p.companion);
            if(IsWork(plan))
            {
                if(!p.CanWork){SetAct(p,Intent.Rest,1);return;}
                if(plan==Intent.Train && p.job==Profession.Warrior && p.pos.Distance(Town.Training)<5 &&
                   Town.PracticePost(p.pos,p.Stature)<0)
                {
                    if(TryTrainingPlace(p,out var mark))TravelTo(p,Intent.Train,mark);
                    else SetAct(p,Intent.Travel,3,"人形が空くまで少し待とう。");
                    return;
                }
                SetAct(p,plan,plan==Intent.Tend?Random(43,113):plan==Intent.Patrol?Random(12,27):Random(25,51));
                p.onDuty=true;
                if(plan==Intent.Tend)p.Face(p.pos+new Spot(0,-1));
                else if(plan==Intent.Perform)FaceAudience(p);
                else if(IsRealm && Town.CourtAt(p.pos,PassableSites) is CastlePlan c)
                    p.FaceFromStop(c.InRoom(p.pos)?c.table:p.pos.Distance(c.training)<2?c.training:c.gate);
                else if(Town.Practising(p)<0)p.FaceFromStop(Town.Fountain);
                return;
            }
            switch(plan)
            {
                case Intent.Mess:EatAtTable(p);return;
                case Intent.Shop:
                    if(!Trading(Shop(p.targetPlace))){HandleShop(p);return;}
                    SetAct(p,Intent.Shop,1.85f);p.FaceFromStop(AtShop(p.targetPlace));
                    Discuss(p,PersonAt(Shop(p.targetPlace).owner),Wares(p.shopping),p.next-Now,Topic.Coins);return;
                case Intent.Eat:
                    if(p.targetPlace==0)
                    {
                        if(!purse.Debit(8)){SetAct(p,Intent.Rest,1);return;}
                        purse.goodsToday+=8;Data.ateOut++;
                    }
                    else {Data.shortages++;Data.reliefMeals++;}
                    EatNow(p,false);break;
                case Intent.Cook:
                    if(purse.pantry<=0){SetAct(p,Intent.Rest,1);return;}
                    purse.pantry--;EatNow(p,true);break;
                case Intent.Toilet:SetAct(p,Intent.Toilet,6);break;
                case Intent.Bath:SetAct(p,Intent.Bath,18,"ふう、生き返る。");break;
                case Intent.Sleep:SetAct(p,Intent.Sleep,Random(177,242),"おやすみ。");break;
                case Intent.Social:case Intent.Affection:
                    if(other!=null && other.Alive && other.pos.Distance(p.pos)<2.1f)
                    {
                        p.FaceFromStop(other.Ground);
                        if(other.Reached && !other.manual && other.act!=Intent.Perform && other.act!=Intent.Train)other.FaceFromStop(p.Stop);
                        p.Think(plan==Intent.Affection?"やっぱり、落ち着くな。":"今日はどうしてた？",Now);
                        other.Think("ちょうど会いたかった。",Now);
                        Conversation(p,other,plan==Intent.Affection);
                        other.lonely*=.64f;
                    }
                    else p.companion=-1;
                    SetAct(p,plan,Random(8,18));
                    if(p.companion>=0)
                    {
                        bool romantic=p.dialogue.start==Now && p.dialogue.subject==Topic.Heart;
                        Discuss(p,other,romantic?Topic.Heart:SmallTalk(p,other,plan==Intent.Affection),p.next-Now);
                    }
                    return;
                case Intent.Read:p.Face(p.pos+new Spot(-.46f,-1));SetAct(p,Intent.Read,Random(22,40));return;
                case Intent.Play:case Intent.Rest:
                    p.FaceFromStop(Town.Fountain);
                    SetAct(p,plan,plan==Intent.Play?Random(14,39):Random(7,24));
                    LookForShow(p);return;
                case Intent.Explore:SetAct(p,Intent.Explore,25);return;
                case Intent.Change:SetAct(p,Intent.Change,35);p.training=true;return;
                default:SetAct(p,Intent.Rest,2);return;
            }
            p.inside=p.targetPlace;
        }
        void End(Person p)
        {
            if(p.onDuty && IsWork(p.act))
            {
                PayForWork(p);
                if(p.manual && p.act==Intent.Forge && p.smithy!=null && p.smithy.project!=0 &&
                    CanDevelop(p) && p.Finished(p.smithy.project)<99 && p.Level>=Equipment.Level(p.smithy.project) &&
                    Wallet(p).gold>=Equipment.Material(p.smithy.project))
                {
                    SetAct(p,Intent.Forge,Random(25,51));p.onDuty=true;return;
                }
            }
            switch(p.act)
            {
                case Intent.Eat:case Intent.Cook:
                    p.hunger=.025f;p.bladder=Math.Min(1.04f,p.bladder+.086f);p.meals++;p.lastMealDay=Day;
                    if(p.meals==1)Note(Fact.Meal,p,p.act==Intent.Cook?$"{p.name}は家で食事を作った。":$"{p.name}が食事をとった。");
                    break;
                case Intent.Sleep:
                    p.tired=.012f;p.sleeps++;p.hp=p.maxHP;p.mp=p.maxMP;break;
                case Intent.Bath:p.dirty=.005f;p.baths++;break;
                case Intent.Toilet:p.bladder=.005f;p.visits++;break;
                case Intent.Play:case Intent.Read:Recreation(p,p.act==Intent.Read?3:4);p.bored=.015f;p.playTimes++;break;
                case Intent.Affection:p.homesick=.02f;p.hugs++;p.lonely*=.75f;break;
                case Intent.Social:p.lonely=.02f;p.talks++;break;
                case Intent.Explore:
                    Wallet(p).Credit(18);p.nextTrip=Now+Hz*420;EarnXP(p,12);
                    TravelTo(p,Intent.Rest,Town.At(Place.Guild),"街道のことを報告しよう。");return;
                case Intent.Fit:
                    if(p.hasSword){p.equipped=true;Note(Fact.Gear,p,$"{p.name}は{p.BladeName}を装備した。");}
                    break;
                case Intent.Change:
                    p.training=false;p.nextTraining=Now+Hz*98;
                    if(CompleteTraining(p,p.aspiring) && ChangeJob(p,p.aspiring))return;
                    p.Think("もう少し準備がいる。",Now);break;
                case Intent.Shop:case Intent.Wait:HandleShop(p);return;
            }
            Plan(p);
        }

        partial void OnNewDay();
        partial void AdvanceRegion();
        partial void AgeUp(Person p);
        partial void RunSpecial(Person p,ref bool handled);
        partial void AfterPrologue();
        void TownDay()
        {
            Data.lastDay=Day;Data.nextDaily+=DayTicks;
            FinishDay();
            void UpdateDaily(Stock s)
            {
                Unload(s);
                for(int i=0;i<Settings.Goods.Length;i++)
                {
                    var g=(TradeGood)i;
                    if(s.Carries(g) && (!Equipment.Special(g) || s.Count(g)>0 || s.sold[i]>0))s.Reprice(g);
                }
                OrderGoods(s);
            }
            UpdateDaily(Data.shop);foreach(var shop in Data.stalls)UpdateDaily(shop);
            if(IsTown)
            {
                RememberLostPartners();
                CareerDay();InviteVolunteer();HousingDay();
                WelcomeFamily();
            }
            OnNewDay();
        }
        partial void TickTown()
        {
            if(!Data.living && (IsTown && Data.atTrail || Now>=Hz*(IsTown?45:54) ||
               Hero.dream!=Dream.Adventure && !Data.groupLeft))
            {
                Data.living=true;
                if(!Hero.manual && Hero.act!=Intent.Battle)SetAct(Hero,Intent.Rest,2);
                if(!Mage.manual && Mage.act!=Intent.Battle)SetAct(Mage,Intent.Rest,2);
                if(!Seller.manual && Seller.act==Intent.Tend){Seller.onDuty=true;Seller.next=Now+Hz*28;}
                if(Data.atTrail){AfterPrologue();}
            }
            if(Now>=Data.nextDaily)TownDay();
            // Run both households during the market prologue. Only the three
            // participants handled by RunMarket are skipped below.
            if(Now%Hz==0)
            {
                Unload(Data.shop);
                foreach(var s in Data.stalls)Unload(s);
                AdvanceRegion();
            }
            int size=active.Count;
            for(int i=0;i<size;i++)
            {
                var p=active[i];
                if(!p.Alive || (!Data.living&&p.id<3))continue;
                if(Now>=p.nextBirthday)
                {
                    p.age++;p.nextBirthday+=YearTicks;
                    AgeUp(p);if(!p.Alive)continue;
                }
                if((Now+p.id)%Hz==0)
                {
                    if(p.legend==LegendOrigin.Birth && p.Adult && p.awakenedAt==0 && !p.Champion &&
                       !p.Sick && p.nursing==0 && p.rescuing<0 && p.defending<0)Awaken(p);
                    Drift(p);
                    if(p.moodUntil>0 && Now>=p.moodUntil)p.feeling=Feeling.Calm;
                }
                bool handled=false;RunSpecial(p,ref handled);
                if(handled || p.manual && p.act==Intent.Manual || !p.Reached || Now<p.next || p.act==Intent.Fallen || p.act==Intent.Battle)continue;
                if(p.act==Intent.Travel)Begin(p);
                else End(p);
            }
        }
    }
}
