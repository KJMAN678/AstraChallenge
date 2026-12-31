using System;
using System.Collections.Generic;

namespace Lune
{
    public readonly struct RaidAssessment
    {
        public readonly int disposition, force, supplies, defence, available, margin;
        public readonly bool attacks;
        public RaidAssessment(int attitude,int strength,int food,int guards,int size)
        {
            disposition=attitude;force=strength;supplies=food;defence=guards;available=size;
            margin=force+disposition+Math.Min(60,supplies)-defence-149;
            attacks=supplies>=18 && size>=2 && margin>=0;
        }
        public override string ToString()=>
            $"attitude={disposition} force={force} supply={supplies} defence={defence} members={available} margin={margin} attack={attacks}";
    }
    public sealed partial class World
    {
        public bool RaidReady(Person p)=>p!=null && p.army && p!=Ruler && p.CanFight && (p.IsCreature || p.CanWork) &&
            p.party<0 && p.battle<0 && !p.manual && p.rescuing<0 && p.taming<0 && !IsContestant(p) &&
            (p.raisedBy<0 || p.deployed) && p.pos.x>=40 && p.tired<.83f && p.hunger<.82f;
        bool CanDefend(Person p)=>p!=null && p.job==Profession.Guard && p.CanFight && p.CanWork && !p.army &&
            p.party<0 && p.battle<0 && !p.manual && p.repairing<0 && p.rescuing<0;
        public RaidAssessment AssessRaid()
        {
            var king=Ruler;
            int attitude=king==null?-200:(int)(king.courage*63-king.empathy*31+(king.dream==Dream.Ruler?12:0));
            int force=0,size=0,defence=Destroyed((int)Place.Castle)?0:17;
            foreach(var p in Data.people)
            {
                if(RaidReady(p)){force+=Power(p);size++;}
                else if(CanDefend(p))defence+=Power(p)/(p.onDuty?8:11);
            }
            if(size>0)force=force/size+Math.Min(10,size)*5;
            return new RaidAssessment(attitude,force,Data.army.supplies,defence,size);
        }
        static readonly int[] hotSpots={(int)Place.Weapon,(int)Place.Goods,(int)Place.Mill,(int)Place.Forge,
            (int)Place.Barracks,(int)Place.Inn,(int)Place.Castle,(int)Place.Stone,(int)Place.Bakery};
        partial void ConsiderRaid()
        {
            var host=Data.army;
            if(!IsRealm||Ruler==null||Ruler.battle>=0 || Ruler.party>=0 || Data.abandoned)return;
            var evaluation=AssessRaid();
            host.verdict=evaluation.ToString();
            if(!evaluation.attacks)return;
            int k=host.attacks%hotSpots.Length;
            for(int i=0;i<hotSpots.Length;i++)
            {
                int target=hotSpots[(k+i)%hotSpots.Length];
                if(!Destroyed(target)){LaunchRaid(target);return;}
            }
        }
        public Company LaunchRaid(int target)
        {
            var host=Data.army;
            if(!IsRealm || Ruler==null || Ruler.battle>=0 || target<0 ||target>=Town.Houses.Length||
               !Available(target)||host.supplies<18 || host.occupiedUntil>Now || Data.abandoned)return null;
            foreach(var c in Data.companies)
                if(c.mission==Mission.Raid && c.stage!=Journey.Lost && c.stage!=Journey.Complete)return null;
            var ready=new List<Person>();
            foreach(var p in Data.people)if(RaidReady(p))ready.Add(p);
            if(ready.Count<2)return null;
            ready.Sort((a,b)=>{
                int order=Power(b).CompareTo(Power(a));
                return order==0?a.id.CompareTo(b.id):order;
            });
            var team=Gather(ready[0],Mission.Raid);if(team==null)return null;
            for(int i=1;i<ready.Count && team.roster.Count<4;i++)Invite(team,ready[i]);
            team.site=target;
            if(!Dispatch(team,5)){Disband(team,true);return null;}
            host.supplies-=18;host.attacks++;host.occupiedUntil=Now+270*Hz;
            var order=Note(Fact.Raid,Ruler,$"魔王{Ruler.name}が{Town.Houses[target].name}への進軍を命じた。",ready[0]);
            order.place=Town.Citadel;order.With(team.roster.ToArray());
            return team;
        }
        void SoundAlarm(Company c)
        {
            if(c.alarm)return;
            c.alarm=true;
            var target=Town.Door(c.site);
            var guards=new List<Person>();
            foreach(var p in Data.people)if(CanDefend(p) && p.defending<0)guards.Add(p);
            guards.Sort((a,b)=>a.pos.Distance(target).CompareTo(b.pos.Distance(target)));
            int index=0;
            foreach(var p in guards)
            {
                if(index>=4)break;
                NoLongerBusy(p);
                var where=Town.Nearest(target+new Spot((index-1.5f)*.807f,-.67f-index%2*.806f));
                if(!Go(p,Intent.Guard,where,"町を守るぞ！"))continue;
                p.defending=c.id;index++;
            }
            var eventAt=Note(Fact.Raid,PersonAt(c.leader),$"{Town.Houses[c.site].name}に魔王軍が迫っている。",guards.Count>0?guards[0]:null);
            eventAt.place=target;
        }
        void StandDown(Company c)
        {
            foreach(var p in Data.people)
            {
                if(p.defending!=c.id)continue;
                p.defending=-1;
                if(p.act==Intent.Guard && p.Alive && !p.manual && p.battle<0)SetAct(p,Intent.Rest,2);
            }
        }
        void RaidEnd(Company c,bool damage)
        {
            if(c.mission!=Mission.Raid)return;
            StandDown(c);
            if(damage && c.site>=0)
            {
                var attacker=PersonAt(c.leader);
                if(Destroy(c.site,attacker))
                {
                    Data.army.victories++;
                    foreach(int id in c.roster)
                    {
                        var member=PersonAt(id);
                        if(member.Alive){Wallet(member).Credit(12);EarnXP(member,14);}
                    }
                }
            }
        }
        partial void RaidStep(Company c,ref bool handled)
        {
            if(c.site<0)return;
            if(c.waypoint==2)SoundAlarm(c);
            if(c.waypoint>0)return;
            handled=true;
            if(c.waypoint==0)
            {
                SoundAlarm(c);c.waypoint=-1;MoveParty(c);return;
            }
            if(Destroyed(c.site)){JourneyHome(c,true);return;}
            var lead=PersonAt(c.leader);
            var watch=new List<int>();
            foreach(var p in Data.people)
            {
                if(CanDefend(p) && p.pos.Distance(lead.pos)<6.84f && p.defending==c.id)
                {watch.Add(p.id);if(watch.Count==4)break;}
            }
            var target=Town.Door(c.site);
            var news=Note(Fact.Raid,lead,$"{Town.Houses[c.site].name}が魔王軍の襲撃を受けた。",watch.Count>0?PersonAt(watch[0]):null);
            news.place=target;news.With(c.roster.ToArray(),watch.ToArray());
            if(watch.Count>0 && BeginEncounter(c.roster.ToArray(),watch.ToArray())!=null)return;
            RaidEnd(c,true);
            JourneyHome(c,false);
        }
        partial void AtFortress(Company c,ref bool handled)
        {
            if(!IsRealm)return;
            var king=Ruler;
            if(king==null ||king.manual||!king.CanFight||king.battle>=0||king.party>=0 || king.pos.x<41)return;
            var defenders=new List<int>{king.id};
            int atMost=Day<2?Math.Min(3,Math.Max(1,c.roster.Count-1)):Math.Clamp(c.roster.Count,2,4);
            foreach(var p in Data.people)
            {
                if(defenders.Count>=atMost)break;
                if(!RaidReady(p)||p.pos.Distance(Town.Citadel)>(Day<2?5.4f:11)||p.job==Profession.Tamer && (!p.IsCreature||Day<2))continue;
                defenders.Add(p.id);
            }
            var challenge=BeginEncounter(c.roster.ToArray(),defenders.ToArray());
            if(challenge==null)return;
            handled=true;
            Note(Fact.Quest,PersonAt(c.leader),$"{PersonAt(c.leader).name}の一行が魔王{king.name}に挑んだ。",king).With(c.roster.ToArray(),challenge.right);
        }
    }
}
