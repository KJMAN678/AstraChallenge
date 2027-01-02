using System;
using System.Collections.Generic;

namespace Lune
{
    // All time-dependent choices use this world's clock, including when the camera is elsewhere.
    public sealed partial class World
    {
        public const int Hz=20, DayTicks=900*Hz, YearTicks=12*DayTicks, Morning=313;
        public readonly State Data;
        readonly List<Person> active=new List<Person>();
        bool populationChanged;
        public IReadOnlyList<Person> Living=>active;
        void UpdatePopulation()
        {
            if(!populationChanged)return;
            active.Clear();
            foreach(var p in Data.people)if(p.Alive)active.Add(p);
            populationChanged=false;
        }
        public Person Hero=>Data.people[0];
        public Person Seller=>Data.people[1];
        public Person Mage=>Data.people[2];
        public long Now=>Data.tick;
        public int Day=>(int)((Now+Morning*Hz)/DayTicks);
        public int Season=>(Day/3)%4;
        public double Hour=>(Now+Morning*Hz)%DayTicks*24d/DayTicks;
        public string Date=>Terms.Stamp(Now);
        public int WeatherIndex => Storming?2:Crimson?0:Day%12==10?3:((Day+Region)%5==3?2:((Day+Region)%4==1?1:0));
        public bool Open=>Trading(Data.shop);
        public Purse Wallet(Person p)=>Data.purses[p.family];

        public World(Scenario scene=Scenario.Morning,int seed=91623)
            :this(scene,seed,0)
        {
            int n=DistrictCount(scene);
            if(n==1)return;
            var places=new World[n];
            places[0]=this;
            for(int i=1;i<n;i++)places[i]=new World(scene,unchecked(seed+104729*i),i);
            Attach(places);
            OpenRoutes();
        }
        World(Scenario scene,int seed,int region)
        {
            Data=new State { scene=scene, region=region, rng=seed==0 ? 1u : (uint)seed };
            districts=new[]{this};
            if(IsRealm)SeedEvents(Data.rng);
            var a=Create("レオン",Profession.Warrior,Town.Start,scene==Scenario.LowFunds?35:100,Dream.Adventure);
            var b=Create("リラ",Profession.Merchant,scene==Scenario.Errand?Town.Inn:Town.Vendor,160,Dream.Trade);
            var c=Create("ミラ",Profession.Mage,Town.Seat,62,Dream.Read);
            a.courage=.88f;a.levels[0]=3;a.home=Town.Houses[7].Door;
            b.age=46;b.female=true;b.home=Town.Houses[3].Door;b.levels[1]=8;b.thrift=.82f;
            c.female=true;c.age=24;c.home=Town.Houses[6].Door;c.levels[2]=5;c.empathy=.81f;
            if(scene==Scenario.SoldOut)Data.shop.swords=0;
            a.Face(Town.Customer); b.Face(Town.Customer); c.Face(c.pos+new Spot(-.46f,-1));
            SetAct(a,Intent.Rest,.95f);
            SetAct(b,scene==Scenario.Errand?Intent.Break:Intent.Tend,scene==Scenario.Errand?15:4);
            SetAct(c,Intent.Read,2);
            if(Region==0 && scene<=Scenario.Continent)Note(Fact.Arrival,a,"レオンは旅支度のため、鐘の広場にやって来た。");
            InitialiseWorld();
            // Succession and Chapel start with a death, even when paused at tick zero.
            UpdatePopulation();
            ArrangeStops();
        }

        public World(State state):this(state,false){}
        World(State state,bool regional)
        {
            districts=new[]{this};
            Data=state??throw new ArgumentNullException(nameof(state));
            if(state.version!=1 || state.people.Count<3 || state.tick<0 || !Enum.IsDefined(typeof(Scenario),state.scene) ||
               (!regional && (state.region!=0 || DistrictCount(state.scene)!=1)))throw new ArgumentException("この記録は読み込めません");
            for(int i=0;i<state.people.Count;i++)
            {
                var p=state.people[i];
                // Earlier saves have no separate footpath at shared venues.
                if(p.approach==null)p.approach=new List<Spot>();
                if(p.id!=i || p.family<0 || p.family>=state.purses.Count || p.waypoint<0 || p.waypoint>p.path.Count)
                    throw new ArgumentException("住人記録が不正です");
            }
            RestoreWorld();RestoreEvents();ValidateState();populationChanged=true;UpdatePopulation();
            RestoreCourts();
            foreach(var p in Data.people)Town.RestoreOutdoorPath(p,PassableSites);
            ArrangeStops();
            if(Pending>0)CancelRequests(true);
        }
        partial void InitialiseWorld();
        partial void RestoreWorld();
        partial void TickTown();
        partial void TickAfterDeparture();
        public Person Create(string name,Profession job,Spot pos,int gold,Dream goal)
        {
            var p=new Person {id=Data.people.Count,family=Data.purses.Count,job=job,pos=pos,
                target=pos,name=name,home=pos,dream=goal,born=Now};
            p.levels[(int)job]=1;
            Data.purses.Add(new Purse {id=p.family,gold=gold});
            Data.people.Add(p);active.Add(p);
            return p;
        }
        public Entry Note(Fact fact,Person p,string line,Person other=null)
        {
            var e=new Entry {id=++Data.eventCount,who=p.id,other=other?.id??-1,time=Now,
                                fact=fact,line=line,place=p.pos};
            if(fact==Fact.Outcome)e.happening=Here;
            Data.journal.Add(e);
            return e;
        }
        public void SetAct(Person p,Intent action,float seconds,string thought=null)
            =>SetActTicks(p,action,(long)Math.Ceiling(seconds*Hz),thought);
        void SetActTicks(Person p,Intent action,long ticks,string thought=null)
        {
            p.Stay();p.inside=-1;p.startWalking=p.begun=Now;p.next=Now+ticks;p.act=action;
            if(thought!=null)p.Think(thought,Now);
        }
        public bool Go(Person p,Intent action,Spot goal,string thought=null)
        {
            if(p.dialogue.end>Now)
            {
                if(p.dialogue.start==Now)p.dialogue=default;
                else p.dialogue.end=Now;
            }
            SetAct(p,action,0,thought);
            if(p.MoveTo(goal,PassableSites)){ReserveStop(p);return true;}
            SetAct(p,Intent.Rest,1);return false;
        }
        public bool Purchase(Person buyer)=>Buy(buyer,Data.shop,TradeGood.Sword);
        public void Step()
        {
            // Always update in geography order. Looking away cannot change an outcome.
            for(int i=0;i<districts.Length;i++)districts[i].StepTown();
            if(Now%Hz==0)
            {
                districts[0].StepEvents();
                districts[Events.region].UpdatePopulation();
            }
        }
        void StepTown()
        {
            Data.tick++;
            UpdatePopulation();
            for(int i=0;i<active.Count;i++)
            {
                Person p=active[i];
                if(!p.moving && p.Reached && !p.manual && p.leg>=p.approach.Count)continue;
                if(Now>=p.startWalking)
                {
                    float speed=p.act==Intent.March && p.party>=0 && Party(p).Pursuing?1.25f:1f;
                    p.Advance(speed/Hz);
                    if(p.leg<p.approach.Count)p.StepFeet(speed);
                }
                if(p.manual && p.Reached && p.act==Intent.Manual)
                {
                    p.moving=false;ArriveManual(p);
                    if(p.visit<0)FinishDirection(p);
                }
            }
            if(!Data.living)RunMarket();
            StepAdventures();
            TickTown();
            if(IsRealm && Court.king>=0 && Interregnum && !Regency)PassCrown(PersonAt(Court.king));
            UpdatePopulation();
            if(Pending>0 && Now%4==0)PumpDecisions();
            CheckNewStops();
        }
        void ToBridge(Person p)=>Go(p,Intent.Depart,p==Hero?Town.Exit:Town.Exit+new Spot(-.84f,-.53f),
            p==Hero?"橋を渡って、東へ！":null);
        void RunMarket()
        {
            var a=Hero;var b=Seller;var c=Mage;
            if(!b.manual && b.Reached && Now>=b.next)
            {
                if(b.act==Intent.Break || b.act==Intent.Rest)Go(b,Intent.Return,Town.Vendor,"そろそろ店に戻ろう。");
                else if(b.act==Intent.Return)
                {
                    SetAct(b,Intent.Tend,4,"お待たせしました。");b.Face(Town.Customer);
                    Note(Fact.Return,b,"リラが店に戻り、商いを再開した。");
                }
                else if(b.act==Intent.Tend)b.next=Now+2*Hz;
            }
            if(Data.atTrail){TickAfterDeparture();return;}
            if(Data.groupLeft)
            {
                // A completed detour leaves the actor resting. Resume the original
                // walk once, without repeating the departure or leaving a partner behind.
                if(a.act==Intent.Rest && !a.manual && Now>=a.next)ToBridge(a);
                if(c.act==Intent.Rest && !c.manual && Now>=c.next)ToBridge(c);
                if(!Data.crossed && a.pos.x>=Town.FarBank)
                {
                    Data.crossed=true;
                    Note(Fact.Crossing,a,"一行が石橋を渡った。",c);
                }
                if(a.Reached && c.Reached && !a.manual && !c.manual && a.act==Intent.Depart && c.act==Intent.Depart &&
                   a.pos.Distance(Town.Exit)<.1f && c.pos.Distance(Town.Exit)<1.2f)
                {
                    SetAct(a,Intent.Rest,2,"さあ、ここからだ。");
                    SetAct(c,Intent.Rest,2);
                    a.Face(c.pos); c.Face(a.pos);
                    Data.atTrail=true;Data.journeys++;
                    Note(Fact.Journey,a,"レオンとミラは町を出て、東の街道へ。",c);
                }
                return;
            }
            if(a.manual || !a.Reached || Now<a.next)return;

            if(a.dream!=Dream.Adventure && a.partner<0)return;
            // Select the next attainable need. Even during the hand-off, the vendor and purse may change.
            if(!a.hasSword)
            {
                if(a.pos.Distance(Town.Customer)>.45f && (Open || a.act!=Intent.Wait))
                {
                    Go(a,Intent.SeekSword,Town.Customer,"そろそろ自分の剣が欲しいな。");return;
                }
                if(!Open)
                {
                    if(a.act!=Intent.Wait)
                    {
                        Note(Fact.Closed,a,"武具店の主は留守。レオンは広場で待つことにした。");
                        Go(a,Intent.Wait,Town.Wait,"留守か。少し待とう。");
                    }
                    else {a.Face(Town.Vendor);a.next=Now+Hz/2;}
                    return;
                }
                a.Face(b.pos); b.Face(a.pos);
                if(Data.shop.swords<=0 || Wallet(a).gold<Data.shop.price)
                {
                    bool empty=Data.shop.swords<=0;
                    Intent stop=empty?Intent.NoStock:Intent.Budget;
                    if(a.act!=stop)
                    {
                        SetAct(a,stop,3,empty?"売り切れか……。":"これじゃ、手が届かないな。");
                        Discuss(a,b,empty?Topic.Sword:Topic.Coins,3*Hz);
                        Note(empty?Fact.Empty:Fact.Expensive,a,empty?"鉄の剣が売り切れ、レオンは買い物を見送った。":
                            $"レオンの手持ちは{Wallet(a).gold}G。鉄の剣の代金が足りなかった。");
                    }
                    else a.next=Now+Hz;
                    return;
                }
                if(a.act!=Intent.Pay)
                {
                    SetAct(a,Intent.Pay,2.15f,"よし、この剣にしよう。");
                    Discuss(a,b,Topic.Sword,a.next-Now,Topic.Coins);
                    b.Think("旅の無事を祈ってるよ。",Now);return;
                }
                if(!Purchase(a))return;
            }
            if(!a.equipped)
            {
                if(a.act!=Intent.Fit){SetAct(a,Intent.Fit,1.95f,"いい重さだ。");return;}
                a.equipped=true;
                Note(Fact.Gear,a,"レオンが鉄の剣を装備した。");
            }
            if(a.partner<0)
            {
                if(c.manual || c.partner>=0){a.next=Now+Hz;return;}
                if(a.pos.Distance(c.pos)>1.55f)
                {
                    Go(a,Intent.Meet,c.pos.Distance(Town.Seat)<.15f?Town.Greeting:
                        Town.Nearest(c.pos+(a.pos-c.pos).Unit*1.18f),"あの帽子、ミラだ！");return;
                }
                a.Face(c.pos);c.Face(a.pos);
                if(a.act!=Intent.Invite)
                {
                    SetAct(a,Intent.Invite,2.1f,"ミラ、一緒に出かけないか？");
                    SetAct(c,Intent.Join,2.1f);
                    Discuss(a,c,Topic.Adventure,a.next-Now);return;
                }
                a.partner=c.id;c.partner=a.id;
                Note(Fact.Friend,a,"レオンは旧友のミラを誘い、二人で旅をすることにした。",c);
                c.Think("ええ。今度は私が案内するわ。",Now);
                SetAct(a,Intent.Join,1.65f);SetAct(c,Intent.Join,1.65f);
                Discuss(c,a,Topic.Adventure,c.next-Now);return;
            }
            if(c.manual)return;
            Data.groupLeft=true;
            ToBridge(a);ToBridge(c);
            c.startWalking=Now+Hz;
            Note(Fact.Departure,a,"二人は東の石橋へ向けて出発した。",c);
        }
    }
}
