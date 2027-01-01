using System;
using System.Collections.Generic;

namespace Lune
{
    public enum Directive { Supply, Defend, Advance, StandDown }
    public sealed partial class Company
    {
        public bool royalOrder,playerOrder;
    }
    public sealed partial class World
    {
        // Non-negative targets are buildings in the town. Negative targets are landmarks.
        public const int Field=-2, Ruins=-3, Keep=-4, Hatchery=-5, DarkGate=-6, Bridge=-7, ArenaPost=-8;
        public static readonly int[] CommandSites={(int)Place.Castle,(int)Place.Barracks,(int)Place.Weapon,
            (int)Place.Forge,(int)Place.Mill,(int)Place.Inn,(int)Place.Church,(int)Place.Goods,(int)Place.Bakery,
            (int)Place.Stone,Bridge,Field,Ruins,Keep,Hatchery,DarkGate,ArenaPost};
        public static Spot Station(int site)=>site switch
        {
            Field=>Town.Meadow,Ruins=>Town.Vault,Keep=>Town.Citadel,Hatchery=>KeeperMark,
            DarkGate=>CastlePlan.Black.gate,Bridge=>Town.Exit,ArenaPost=>Town.Arena,
            _=>(uint)site<Town.Houses.Length?Town.Door(site):Town.Fountain
        };
        public static string StationName(int site)=>site switch
        {
            Field=>"草原",Ruins=>"地下遺跡",Keep=>"黒曜城",Hatchery=>"竜の巣",DarkGate=>"砦門",
            ArenaPost=>"決闘場",Bridge=>"石橋",_=>(uint)site<Town.Houses.Length?Town.Houses[site].name:"未指定"
        };
        public bool ValidStation(bool dark,Directive order,int site)
        {
            if(order==Directive.Supply || order==Directive.StandDown)return true;
            if(Array.IndexOf(CommandSites,site)<0 || site>=0 && !Available(site))return false;
            if(order==Directive.Advance)
                return dark?site>=0 && !Data.abandoned:site==Field || site==Ruins || site==Keep;
            return order==Directive.Defend && (dark?site==Keep || site==Hatchery || site==DarkGate || site==ArenaPost ||
                site==Ruins:site>=0 || site==Bridge || site==Field);
        }
        public bool MayCommand(Person p)=>IsRealm && p!=null && p.manual && Data.controlled==p.id &&
            p.CanFight && p.party<0 && p.battle<0 && (p==Ruler || p==King && Available((int)Place.Castle));
        public Briefing Council(bool dark)=>dark?Court.black:Court.royal;
        public int Stores(bool dark)=>dark?Data.army.supplies:Court.stores;
        public int ReliefStores(bool dark)=>Math.Min(Stores(dark),Council(dark).protectedStores);
        public int ArmyStores(bool dark)=>Stores(dark)-ReliefStores(dark);
        public static int Portions(int stock,int percent)=>(stock*percent+50)/100;
        void DivideFood(bool dark,int military)
        {
            var b=Council(dark);
            b.military=military;
            b.protectedStores=Stores(dark)-Portions(Stores(dark),military);
        }
        void UseStores(bool dark,int portions,bool relief)
        {
            if(dark)Data.army.supplies-=portions;else Court.stores-=portions;
            var b=Council(dark);
            if(relief)b.protectedStores=Math.Max(0,b.protectedStores-portions);
            b.protectedStores=Math.Min(Stores(dark),b.protectedStores);
        }
        void Restock(bool dark,int portions)
        {
            int amount=Math.Min(96-Stores(dark),portions);
            if(amount<=0)return;
            if(dark)Data.army.supplies+=amount;else Court.stores+=amount;
            var b=Council(dark);
            b.protectedStores+=amount-Portions(amount,b.military);
        }
        bool ServeFood(Person p,bool relief)
        {
            bool dark=p.army;
            var b=Council(dark);
            bool priority=relief || p.Child || p.hp<p.maxHP || p.IsCreature && p.age<3;
            bool vulnerable=priority && ReliefStores(dark)>0;
            if(!vulnerable && (ArmyStores(dark)<=0 || relief))return false;
            UseStores(dark,1,vulnerable);
            if(vulnerable)b.reliefMeals++;else b.militiaMeals++;
            if(p.hp<p.maxHP)p.hp=Math.Min(p.maxHP,p.hp+8);
            return true;
        }
        void BringRelief(bool dark)
        {
            if(ReliefStores(dark)<=0)return;
            Person first=null;
            float need=.48f;
            foreach(var p in active)
            {
                if(!p.Alive || p.army!=dark || p.wild || p.party>=0 || p.battle>=0 || p.act==Intent.Mess ||
                   p.act==Intent.Eat || p.act==Intent.Cook || !p.Child && p.hp>=p.maxHP && !(p.IsCreature && p.age<3))continue;
                float urgency=p.hunger+(p.maxHP-p.hp)/(float)p.maxHP;
                if(urgency>need){first=p;need=urgency;}
            }
            if(first==null || !ServeFood(first,true))return;
            first.hunger=Math.Max(.04f,first.hunger-.53f);first.meals++;first.lastMealDay=Day;
            var giver=dark?Ruler:King??Regent();
            if(giver==null)return;
            first.Regard(giver,3,Now);Recognise(giver,0,1);
            if(Council(dark).reliefMeals%5==1)
                Note(Fact.Supply,giver,$"{giver.name}の配給が{first.name}に届いた。",first);
        }
        public bool AvailableForOrders(Person p,bool dark)
        {
            if(p==null || p.nursing!=0 || p.army!=dark || p==King || p==Ruler || !p.CanFight || p.manual || p.battle>=0 ||
               p.party>=0 || p.rescuing>=0 || p.taming>=0 || IsContestant(p) || p.defending>=0 ||
               p.repairing>=0 || p.act==Intent.Nest || p.training || p.inside>=0)return false;
            return dark?(p.CanWork || p.IsCreature && ReadyBeast(p) && (p.deployed || p.raisedBy<0)):Soldier(p);
        }
        public static int DispatchCost(bool dark,Directive order,int size)=>order!=Directive.Advance?0:dark?18:2*size;
        public string OrderError(bool dark,Directive order,int site,IReadOnlyList<int> ids,int military)
        {
            if(!IsRealm || military<0 || military>100 || (uint)order>(uint)Directive.StandDown)return "命令を確認してください";
            if(!ValidStation(dark,order,site))return order==Directive.Defend?"守る拠点を選択":"進軍先を選択";
            if(order==Directive.Supply)return "";
            if(ids==null || ids.Count==0 || ids.Count>4)return "部隊を選択（最大4名）";
            if(order==Directive.Advance && dark && ids.Count<2)return "襲撃には2名以上必要です";
            for(int i=0;i<ids.Count;i++)
            {
                var p=PersonAt(ids[i]);
                if(!AvailableForOrders(p,dark))return "部隊を選び直してください";
                for(int j=0;j<i;j++)if(ids[i]==ids[j])return "同じ隊員が重複しています";
                if(order==Directive.Advance && (p.tired>=.83f || p.hunger>=.82f || dark && !RaidReady(p)))
                    return p.name+"は出撃準備中";
            }
            if(Portions(Stores(dark),military)<DispatchCost(dark,order,ids.Count))return "出撃用の食料が不足しています";
            if(order==Directive.Advance && dark)
            {
                if(Data.army.occupiedUntil>Now)return "部隊を再編中です";
                foreach(var c in Data.companies)
                    if(c.mission==Mission.Raid && c.stage!=Journey.Complete && c.stage!=Journey.Lost)return "すでに襲撃中です";
            }
            return "";
        }
        public bool IssueOrders(Person ruler,Directive order,int site,IReadOnlyList<int> ids,int military)
        {
            if(!MayCommand(ruler) || OrderError(ruler.army,order,site,ids,military)!="")return false;
            bool dark=ruler.army;
            var b=Council(dark);
            if(!Command(ruler,dark,order,site,ids,military,true))return false;
            b.reason="憑依中の指示";b.instructedUntil=Now+Hz*180;
            return true;
        }
        bool Command(Person ruler,bool dark,Directive order,int site,IReadOnlyList<int> ids,int military,bool playerOrder=false)
        {
            var b=Council(dark);
            if(order==Directive.Advance)
            {
                if(dark)
                {
                    var raid=LaunchRaid(site,ids);
                    if(raid==null)return false;
                    raid.playerOrder=playerOrder;
                }
                else
                {
                    var mission=site==Keep?Mission.Castle:site==Ruins?Mission.Dungeon:Mission.Woods;
                    var team=FormCompany(PersonAt(ids[0]),mission);
                    team.royalOrder=true;team.playerOrder=playerOrder;
                    for(int i=1;i<ids.Count;i++){team.roster.Add(ids[i]);PersonAt(ids[i]).party=team.id;}
                    foreach(int id in ids){PersonAt(id).food+=2;ClearPost(PersonAt(id));}
                    UseStores(false,DispatchCost(false,order,ids.Count),false);
                    Dispatch(team);
                    b.marchAfter=Now+DayTicks;
                }
            }
            if(order==Directive.Defend || order==Directive.StandDown)
            {
                var posts=new Spot[ids.Count];
                if(order==Directive.Defend)
                {
                    var steps=new List<Spot>();
                    for(int i=0;i<ids.Count;i++)
                    {
                        var goal=Station(site)+new Spot((i%2==0?-.55f:.55f),-.45f-(i/2)*.96f);
                        posts[i]=Town.Nearest(goal,3,PassableSites);
                        if(!OpenRoute(PersonAt(ids[i]).pos,posts[i],steps))return false;
                    }
                }
                for(int i=0;i<ids.Count;i++)
                {
                    var p=PersonAt(ids[i]);
                    NoLongerBusy(p);ClearPost(p);
                    if(order==Directive.StandDown){SetAct(p,Intent.Rest,2,"持ち場を離れよう。");continue;}
                    Go(p,Intent.Watch,posts[i],StationName(site)+"を守る。");
                    p.dutyStation=site;p.posting=Posting.Defend;p.relievedAt=Now+Hz*160;
                }
            }
            // The split applies to the opening balance. Dispatch consumes only the military part.
            int cost=DispatchCost(dark,order,ids?.Count??0);
            int before=Stores(dark)+cost;
            b.military=military;b.protectedStores=before-Portions(before,military);
            string where=StationName(site);
            b.decision=order switch{
                Directive.Defend=>where+"を守備",Directive.Advance=>where+"へ進軍",
                Directive.StandDown=>"守備を解除",_=>"食料を配分"};
            var entry=Note(Fact.Duty,ruler,$"{ruler.name}の軍議　{b.decision}。兵糧 {military}％、救護 {100-military}％。");
            if(order!=Directive.Supply)
            {
                var members=new int[ids.Count];
                for(int i=0;i<members.Length;i++)members[i]=ids[i];
                entry.With(members);entry.place=order==Directive.StandDown?ruler.pos:Station(site);
                Recognise(ruler,2,0);
            }
            return true;
        }
        void ClearPost(Person p)
        {
            if(p.posting!=Posting.Free)p.onDuty=false;
            p.dutyStation=-1;p.posting=Posting.Free;p.relievedAt=0;
        }
        bool StandWatch(Person p)
        {
            if(p.posting==Posting.Free)return false;
            if(p.act!=Intent.Watch || Now>=p.relievedAt || p.tired>.93f || p.hunger>.94f ||
               p.dutyStation>=0 && Destroyed(p.dutyStation))
            {
                if(p.act==Intent.Watch)
                {
                    if(p.Reached && p.CanWork){PayForWork(p);Recognise(p,1,0);}
                    SetAct(p,Intent.Rest,1);
                }
                ClearPost(p);return false;
            }
            if(p.Reached){p.onDuty=true;p.FaceFromStop(p.pos+new Spot(p.army?-1:1,-.4f));}
            return true;
        }
    }
}
