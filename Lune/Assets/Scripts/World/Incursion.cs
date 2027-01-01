using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class Person
    {
        public bool foreigner;
    }
    public sealed partial class Company
    {
        public bool targetFort,intercepted;
        public int seizedFood,seizedGold;
    }
    public sealed partial class World
    {
        internal Company ForeignColumn=>Data.companies.Find(c=>c.mission==Mission.Incursion &&
            c.stage!=Journey.Complete && c.stage!=Journey.Lost);
        static readonly string[] Raiders={"ローデン","ヴェラ","ルドルフ"};
        static Spot ApproachRoad(bool dark)=>dark?new Spot(39.4f,14.37f):new Spot(17.3f,11.9f);
        static Spot InterceptPoint(bool dark)=>dark?new Spot(42.86f,1.48f):new Spot(4.51f,1.48f);
        static Spot Prize(bool dark)=>dark?CastlePlan.Black.gate:CastlePlan.Royal.gate;
        bool AvailableGuard(Person p,bool dark)
        {
            if(!p.Alive || p.foreigner || p.Sick || p.nursing!=0 || p.army!=dark || p==King || p==Ruler ||
               p.manual || p.battle>=0 || p.party>=0 || p.defending>=0 || p.rescuing>=0 || p.repairing>=0 ||
               p.taming>=0 || p.act==Intent.Nest || p.act==Intent.Council || p.gathering>=0 || IsContestant(p))return false;
            if(!dark)return Soldier(p);
            return p.CanFight && (p.IsCreature?ReadyBeast(p):p.CanWork);
        }
        int LootValue(bool dark)
        {
            int defence=0;
            foreach(var p in active)
                if(AvailableGuard(p,dark))defence+=Math.Min(24,Power(p)/12);
            var monarch=dark?Ruler:King;
            return Stores(dark)*2+(monarch==null?0:Math.Min(70,Wallet(monarch).gold/4))-defence;
        }
        bool StartIncursion(int choice)
        {
            if(ForeignColumn!=null)return false;
            int a=LootValue(false),b=LootValue(true);
            bool dark=choice>0?choice==2:b>a || a==b && Events.Draw(2)==1;
            var from=ApproachRoad(dark);
            Company team=null;
            for(int i=0;i<Raiders.Length;i++)
            {
                var pos=Town.Nearest(from+new Spot(i%2*1.13f,i/2*1.19f),5,PassableSites);
                var p=Create(Raiders[i]+"・ノルド",Profession.Warrior,pos,0,Dream.Roam);
                p.foreigner=true;p.female=i==1;p.age=23+Events.Draw(15);
                p.nextBirthday=Now+YearTicks;Appearance(p);
                p.hasArmour=i==0;p.hasSword=p.equipped=true;
                p.levels[0]=i==0?5:3;p.traits[0]=p.hp=i==0?112:82;
                p.traits[2]=i==0?13:10;p.traits[3]=10;p.speed=1.37f;
                if(i==0)
                {
                    team=FormCompany(p,Mission.Incursion);
                    team.targetFort=dark;team.stage=Journey.Going;
                }
                else{p.party=team.id;team.roster.Add(p.id);}
            }
            var s=Events;
            s.anchor=team.leader;s.centre=from;s.until=team.due;
            var lead=PersonAt(team.leader);
            var entry=Announce(EventKind.Incursion,lead,"ノルド公国軍が"+(dark?"黒曜城":"リュネ城")+"の備蓄を狙って進軍。",from);
            entry.With(team.roster.ToArray());
            DefendAgainstForeigners(team);
            RouteIncursion(team);
            return true;
        }
        void DefendAgainstForeigners(Company team)
        {
            bool dark=team.targetFort;
            var gate=InterceptPoint(dark);
            var ready=active.FindAll(p=>AvailableGuard(p,dark));
            ready.Sort((a,b)=>{
                float Cost(Person p)=>p.Ground.Distance(gate)-Power(p)*.025f;
                int cmp=Cost(a).CompareTo(Cost(b));return cmp!=0?cmp:a.id.CompareTo(b.id);
            });
            var called=new List<int>();
            foreach(var p in ready)
            {
                int n=called.Count;if(n>=4)break;
                var goal=Town.Nearest(gate+new Spot((dark?1:-1)*(n/2+.77f),(n%2-.5f)*1.14f),3,PassableSites);
                NoLongerBusy(p);ClearPost(p);
                if(!Go(p,Intent.Guard,goal,"国境から来るぞ！"))continue;
                p.defending=team.id;called.Add(p.id);
            }
            team.alarm=true;
            string line=called.Count==0?"迎撃に回せる兵がいない。":SideName(dark)+"の"+called.Count+"人がノルド軍の迎撃に向かった。";
            Note(Fact.Duty,Spokesperson(dark),line).With(called.ToArray()).place=gate;
        }
        void RouteIncursion(Company c)
        {
            bool home=c.stage==Journey.Returning;
            Spot goal=home?ApproachRoad(c.targetFort):c.waypoint==0?InterceptPoint(c.targetFort):Prize(c.targetFort);
            for(int i=0;i<c.roster.Count;i++)
            {
                var p=PersonAt(c.roster[i]);
                if(!p.Alive || p.manual || p.battle>=0)continue;
                float rear=c.targetFort?-1:1;
                var slot=home?new Spot(i%2*1.13f,i/2*1.19f):
                    new Spot((i/2)*rear*1.18f,(i%2-.5f)*1.09f);
                var to=Town.Nearest(goal+slot,4,PassableSites);
                if(!Go(p,home?Intent.Return:Intent.March,to))Go(p,home?Intent.Return:Intent.March,Town.Nearest(goal,5,PassableSites));
                p.startWalking=Now+i*3;
            }
        }
        // Guards converge from different posts. Those who were still on the
        // road at first contact may join once they reach the actual skirmish.
        void ReinforceBorder(Encounter fight)
        {
            if((Now-fight.started)%5!=0)return;
            var leader=PersonAt(fight.left[0]);var company=Party(leader);
            if(company?.mission!=Mission.Incursion || !Standing(fight.right))return;
            foreach(var p in active)
            {
                if(p.defending!=company.id || !p.CanFight || p.battle>=0 || p.manual || p.party>=0)continue;
                foreach(int id in fight.left)
                {
                    var raider=PersonAt(id);
                    if(!raider.CanFight || raider.Ground.Distance(p.Ground)>4.2f ||
                       !Town.Clear(p.Ground,raider.Ground,PassableSites))continue;
                    Array.Resize(ref fight.right,fight.right.Length+1);
                    fight.right[fight.right.Length-1]=p.id;
                    EnterBattle(fight,p);
                    Note(Fact.Duty,p,p.name+"がノルド軍との戦いに駆けつけた。",raider);
                    break;
                }
                if(fight.right.Length==4)return;
            }
        }
        void WalkIncursion(Company c)
        {
            bool home=c.stage==Journey.Returning;
            var lead=PersonAt(c.leader);
            bool ready=true;
            foreach(int id in c.roster)
            {
                var p=PersonAt(id);
                if(p.manual || p.battle>=0)return;
                if(p.Alive && !p.Reached)ready=false;
            }
            if(home)
            {
                if(ready)FinishIncursion(c,false);
                return;
            }
            if(Now>=c.due){ReturnForeigners(c);return;}
            if(!c.intercepted)
            {
                var guards=new List<int>();
                bool contact=false;
                foreach(var p in active)
                {
                    if(p.defending!=c.id || !p.CanFight || p.manual || p.battle>=0 || p.party>=0)continue;
                    float d=p.Ground.Distance(lead.Ground);
                    if(d>5.6f || !Town.Clear(lead.Ground,p.Ground,PassableSites))continue;
                    if(d<2.65f)contact=true;
                    guards.Add(p.id);
                }
                if(contact && BeginEncounter(c.roster.ToArray(),guards.ToArray())!=null)
                {
                    c.intercepted=true;return;
                }
            }
            if(!ready)return;
            if(c.waypoint==0)
            {
                if(!c.intercepted && Now-c.started<19*Hz)return;
                c.waypoint=1;RouteIncursion(c);return;
            }
            if(lead.Ground.Distance(Prize(c.targetFort))<3.1f)
            {
                var ruler=c.targetFort?Ruler:King;
                c.seizedFood=Math.Min(18,Stores(c.targetFort));
                UseStores(c.targetFort,c.seizedFood,false);
                c.seizedGold=ruler==null?0:Math.Min(50,Wallet(ruler).gold);
                if(c.seizedGold>0)Wallet(ruler).Debit(c.seizedGold);
                Wallet(lead).Credit(c.seizedGold);
                lead.food+=c.seizedFood;
                Note(Fact.Outcome,lead,$"ノルド軍が兵糧{c.seizedFood}食と{c.seizedGold}Gを奪い、撤退を始めた。",ruler).With(c.roster.ToArray());
            }
            ReturnForeigners(c);
        }
        void IncursionFight(Company team,bool won,bool fled)
        {
            if(!won && !fled){FinishIncursion(team,true);return;}
            if(fled){ReturnForeigners(team);return;}
            team.stage=Journey.Going;team.waypoint=1;RouteIncursion(team);
        }
        void ReturnForeigners(Company c)
        {
            StandDown(c);c.alarm=false;
            c.stage=Journey.Returning;RouteIncursion(c);
        }
        void FinishIncursion(Company c,bool lost)
        {
            StandDown(c);c.alarm=false;
            c.stage=lost?Journey.Lost:Journey.Complete;
            var lead=PersonAt(c.leader);
            foreach(int id in c.roster)
            {
                var p=PersonAt(id);p.party=-1;
                if(!p.Alive)continue;
                // Keep the historical identity without registering a death.
                if(Data.controlled==p.id)Release();
                p.favorite=false;SetAct(p,Intent.Abroad,0);
            }
            populationChanged=true;
            string text=lost?SideName(c.targetFort)+"がノルド軍を退けた。":"ノルド軍が国境を越え、自国に引き揚げた。";
            Note(Fact.Outcome,lead,text).With(c.roster.ToArray());
            Events.until=Now;
        }
    }
}
