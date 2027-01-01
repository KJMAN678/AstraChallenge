using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        // A scripted dungeon expedition is independent of the two inhabited castles.
        public bool HasFrontier=>Data.scene==Scenario.Expedition || LargeTown;
        public Company Party(Person p)=>p==null||p.party<0||p.party>=Data.companies.Count?null:Data.companies[p.party];
        public Encounter Fight(Person p)=>p==null||p.battle<0||p.battle>=Data.encounters.Count?null:Data.encounters[p.battle];
        public static bool Adventurer(Person p)=>p!=null && !p.army && p.nursing==0 && p.CanWork && p.CanFight &&
            (p.job==Profession.Warrior || p.job==Profession.Mage || p.job==Profession.Priest || p.job==Profession.Hero);
        public Person SpawnBeast(string name,Spot location,int level,bool hostile,Species kind=Species.Monster)
        {
            var b=Create(name,Profession.Tamer,Town.Nearest(location),0,Dream.Roam);
            b.species=kind;b.age=2+Choose(4);b.home=b.pos;b.nextBirthday=Now+YearTicks;
            Appearance(b);b.wild=true;b.beast=hostile;b.army=false;b.nextRoam=Now+Hz*RandomInt(4,16);
            b.speciesName=kind==Species.Wildlife?"山鹿":"灰狼";b.speed=1.43f;
            b.traits[0]=b.hp=26+level*6;b.traits[2]=4+level;b.traits[3]=4+level/2;
            b.traits[4]=11;b.levels[(int)b.job]=level;
            b.courage=Random(.44f,.94f);b.Face(b.pos+new Spot(-1,-.7f));
            SetAct(b,Intent.Rest,2);
            return b;
        }
        int RandomInt(int lo,int hi)=>lo+Choose(hi-lo+1);
        partial void SeedRegion()
        {
            if(!HasFrontier)return;
            Hero.food=2;Mage.food=2;
            SpawnBeast("燠火",Town.Meadow+new Spot(1.77f,.12f),2,true);
            SpawnBeast("月影",Town.Vault+new Spot(1.79f,.29f),4,true);
            SpawnBeast("霧尾",MoonHalls.Wolf,2,true);
            SpawnBeast("白露",new Spot(19.71f,7.84f),1,false,Species.Wildlife);
            if(Region>0)SeedTownship();
        }
        bool CanChallenge(Person p)=>IsRealm && (AutoAttack(false) && !TrucePending || p.dream==Dream.DefeatKing);
        public Company Gather(Person leader,Mission job)
        {
            if(leader==null||leader.party>=0||leader.battle>=0||!leader.CanFight || job==Mission.Incursion)return null;
            if(job!=Mission.Raid && !Adventurer(leader))return null;
            if(job==Mission.Castle && !CanChallenge(leader))return null;
            if(job==Mission.Raid && !leader.army)return null;
            return FormCompany(leader,job);
        }
        Company FormCompany(Person leader,Mission job)
        {
            int slot=Data.companies.FindIndex(x=>x.stage==Journey.Complete||x.stage==Journey.Lost);
            var party=new Company {id=slot>=0?slot:Data.companies.Count,leader=leader.id,mission=job,
                 started=Now,due=Now+310*Hz,stage=Journey.Assemble};
            if(slot>=0)Data.companies[slot]=party;else Data.companies.Add(party);
            party.roster.Add(leader.id);leader.party=party.id;
            return party;
        }
        public bool Invite(Company party,Person other)
        {
            if(party==null || party.stage!=Journey.Assemble || party.roster.Count>=4 || other==null ||
               !other.CanFight ||other.manual||other.battle>=0||other.party>=0||other.rescuing>=0 ||other.inside>=0)return false;
            if(party.mission==Mission.Raid?!other.army:!Adventurer(other))return false;
            if(party.mission==Mission.Castle && !CanChallenge(other))return false;
            party.roster.Add(other.id);other.party=party.id;
            return true;
        }
        public int Recruit(Company party,int max=4)
        {
            if(party==null || party.stage!=Journey.Assemble)return 0;
            var leader=PersonAt(party.leader);
            int invited=0;
            for(int phase=0;phase<2;phase++)
            while(party.roster.Count<Math.Min(4,max))
            {
                Person best=null;float high=-1;
                foreach(var p in Data.people)
                {
                    if(!Adventurer(p)||p.party>=0||p.rescuing>=0||p.battle>=0||p.manual||p.inside>=0||
                       p.hunger>.72f||p.tired>.73f || p.pos.Distance(leader.pos)>33 || p.act==Intent.Care)continue;
                    if(party.mission==Mission.Castle && !CanChallenge(p))continue;
                    float ties=leader.partner==p.id?73:0;
                    BondRank(leader,p,ref ties);
                    if(phase==0 && ties<39)continue;
                    bool unique=true;
                    foreach(var id in party.roster)if(PersonAt(id).job==p.job)unique=false;
                    if(phase==1 && !unique)continue;
                    float rank=ties+(unique?30:0)+p.Level-.1f*p.pos.Distance(leader.pos);
                    if(rank>high){high=rank;best=p;}
                }
                if(best==null||!Invite(party,best))break;
                invited++;
                Note(Fact.Friend,leader,phase==0?$"{leader.name}は旧知の{best.name}を誘った。":$"ギルドの募集で{best.name}が合流した。",best);
            }
            return invited;
        }
        partial void BondRank(Person a,Person b,ref float rank);
        public bool Dispatch(Company group,int start=0)
        {
            if(group==null||group.stage!=Journey.Assemble||group.roster.Count==0)return false;
            foreach(int id in group.roster)
            {
                var p=PersonAt(id);
                if(p==null ||!p.CanFight||p.battle>=0 || p.manual)return false;
                if(group.mission==Mission.Castle && !group.royalOrder && !CanChallenge(p))return false;
            }
            group.stage=Journey.Going;
            if(group.mission==Mission.Castle)
                Data.army.nextChallenge=Now+4*DayTicks+Hz*265;
            group.waypoint=start;
            group.started=Now;
            var leader=PersonAt(group.leader);
            if(group.mission!=Mission.Raid)
                Note(Fact.Quest,leader,$"{leader.name}が{group.roster.Count}人で{Town.Region(Town.Waystones[EndPoint(group)])}へ向かった。").With(group.roster.ToArray());
            MoveParty(group);
            return true;
        }
        static int EndPoint(Company c)=>c.mission==Mission.Castle?5:c.mission==Mission.Dungeon?3:c.mission==Mission.Raid?0:1;
        static readonly Spot[] Formation={new Spot(-.47f,0),new Spot(-1.14f,-.68f),new Spot(-1.16f,.77f),new Spot(-1.94f,.05f)};
        void MoveParty(Company group)
        {
            if(group.mission==Mission.Incursion){RouteIncursion(group);return;}
            if(group.Pursuing)return; // The target moves, so FollowColumn sets the next leg.
            bool back=group.stage==Journey.Returning;
            bool invading=group.FromFort;
            int at=group.waypoint;
            Spot goal=at<0?(invading?(group.site>=0?Town.Door(group.site):Town.Concert):Town.At(Place.Guild)):Town.Waystones[Math.Min(at,Town.Waystones.Length-1)];
            int dir=invading==back?1:-1;
            for(int i=0;i<group.roster.Count;i++)
            {
                var p=PersonAt(group.roster[i]);
                if(!p.CanFight ||p.manual || p.battle>=0)continue;
                NoLongerBusy(p);
                Spot slot=Formation[i];
                var to=group.depth!=Descent.Road?MoonHalls.Slot(group.depth,i):
                    Town.Nearest(goal+new Spot(slot.x*dir,slot.z),3);
                if(!Town.Walkable(to))to=goal;
                Go(p,back?Intent.Return:invading?Intent.March:Intent.Explore,to);
                p.startWalking=Now+4*i;
                p.next=Now+Hz;
            }
        }
        partial void AfterPrologue()
        {
            if(!HasFrontier)return;
            var group=Gather(Hero,Mission.Dungeon);
            if(group==null)return;
            Invite(group,Mage);Dispatch(group,1);
        }
        public FieldNeed TravelNeed(Person p)
        {
            if(p.hunger>=.86f)return Rations(p)!=null?FieldNeed.Eat:FieldNeed.Return;
            if(p.tired>=.85f)
            {
                if(p.campingKit)return FieldNeed.Camp;
                var group=Party(p);
                if(group!=null)foreach(int i in group.roster)if(PersonAt(i).campingKit)return FieldNeed.Camp;
                return FieldNeed.Return;
            }
            return FieldNeed.PressOn;
        }
        partial void ConsiderQuest(Person p,ref bool handled)
        {
            if(!HasFrontier && p.dream!=Dream.DefeatKing)return;
            if(PrepareSupplies(p)){handled=true;return;}
            if(!Adventurer(p) || p.party>=0 || p.act==Intent.Care)return;
            if((!Data.living || Now<130*Hz) && p!=Hero)
            {
                p.nextTrip=140*Hz;SetAct(p,Intent.Rest,3);handled=true;return;
            }
            Mission kind=(ExpeditionRisk(p,Mission.Dungeon).score<.533f || p.Level<3)?Mission.Woods:Mission.Dungeon;
            if(CanChallenge(p) && Ruler!=null && (p.Champion || Now>=Data.army.nextChallenge ||
               p.dream==Dream.DefeatKing && Now>=Data.army.nextChallenge-DayTicks*3) &&
               (p.Level>=6 || p.dream==Dream.DefeatKing || p.courage>.76f && Choose(3)==0) &&
               (Day==0 || ExpeditionRisk(p,Mission.Castle).score>=.48f))
                kind=Mission.Castle;
            var group=Gather(p,kind);
            if(group==null)return;
            Recruit(group,kind==Mission.Castle?4:3);
            if(p.Champion && kind==Mission.Castle)SeekCompanions(p,group);
            handled=Dispatch(group);
        }
        void JourneyHome(Company c,bool retreat)
        {
            if(c.mission==Mission.Raid && c.alarm)StandDown(c);
            c.retreat|=retreat;c.stage=Journey.Returning;c.depth=Descent.Road;
            if(c.mission==Mission.Raid)c.waypoint=Math.Min(5,c.waypoint+1);
            else c.waypoint=Math.Max(-1,c.waypoint-1);
            MoveParty(c);
        }
        partial void PartyBack(Company c);
        void Disband(Company c,bool lost=false)
        {
            var leader=PersonAt(c.leader);
            c.pursuit=0;
            c.depth=Descent.Road;
            c.stage=lost?Journey.Lost:Journey.Complete;
            foreach(int id in c.roster)
            {
                var p=PersonAt(id);p.party=-1;EndPledge(p);
                p.nextTrip=Now+RandomInt(376,710)*Hz;
                if(lost || !p.Alive)continue;
                if(c.mission!=Mission.Raid && !c.retreat)
                {
                    Wallet(p).Credit(15+c.spoils);EarnXP(p,19+c.spoils/2);
                }
                if(!p.manual)SetAct(p,Intent.Rest,2.6f,c.retreat?"ひとまず、ここまでだ。":"無事に帰ってこられた。");
            }
            if(!lost)
            {
                Data.returns++;
                Note(Fact.Return,leader,c.retreat?$"{leader.name}の一行は引き返した。":
                    c.mission==Mission.Raid?$"{leader.name}の部隊が魔王領に戻った。":
                    $"{leader.name}の一行が帰還。仲間は各自{15+c.spoils}Gを得た。").With(c.roster.ToArray());
                PartyBack(c);
            }
        }
        partial void RaidStep(Company c,ref bool handled);
        partial void AtFortress(Company c,ref bool handled);
        void WalkCompany(Company c)
        {
            if(c.stage==Journey.Complete||c.stage==Journey.Lost||c.stage==Journey.Assemble||c.stage==Journey.Engage)return;
            if(c.mission==Mission.Incursion){WalkIncursion(c);return;}
            if(c.Pursuing){FollowColumn(c);return;}
            bool raiding=c.FromFort;
            if(c.stage==Journey.Rest)
            {
                if(Now<c.wake)return;
                c.stage=Journey.Going;MoveParty(c);return;
            }
            bool arrived=true,live=false,stop=false,turnBack=false;
            foreach(int id in c.roster)
            {
                Person m=PersonAt(id);
                if(!m.Alive)continue;
                live=true;
                if(m.battle>=0)return;
                if(m.manual)return;
                if(!m.Reached)arrived=false;
                if(!raiding && c.stage!=Journey.Returning)
                {
                    switch(TravelNeed(m))
                    {
                        case FieldNeed.Return:turnBack=true;break;
                        case FieldNeed.Eat:if(!EatOnRoad(m))turnBack=true;break;
                        case FieldNeed.Camp:stop=true;break;
                    }
                }
            }
            if(!live){if(raiding)StandDown(c);Disband(c,true);return;}
            if(turnBack || (Now>c.due && c.stage==Journey.Going)){JourneyHome(c,true);return;}
            if(stop)
            {
                c.stage=Journey.Rest;c.wake=Now+Hz*23;
                foreach(int id in c.roster)
                {
                    var m=PersonAt(id);
                    if(m.Alive){SetAct(m,Intent.Camp,23,"ここで野営しよう。");m.tired=.10f;}
                }
                return;
            }
            if(!arrived)return;
            if(c.stage==Journey.Returning)
            {
                if(raiding?c.waypoint>=5:c.waypoint<0){Disband(c);return;}
                c.waypoint+=raiding?1:-1;MoveParty(c);return;
            }
            if(c.depth==Descent.Road && IsRealm && MeetPatrol(c,raiding))return;
            bool handled=false;
            if(raiding)
            {
                RaidStep(c,ref handled);
                if(handled)return;
                if(c.waypoint<=0){JourneyHome(c,false);return;}
                c.waypoint--;MoveParty(c);return;
            }
            if(c.waypoint==5)
            {
                AtFortress(c,ref handled);
                if(handled)return;
            }
            var lead=PersonAt(c.leader);
            var opponents=new List<int>();
            foreach(var b in Data.people)
            {
                if(!b.CanFight || b.manual || b.battle>=0 || !b.beast || !b.wild || b.pos.Distance(lead.pos)>3.85f)continue;
                if(c.depth!=Descent.Road && !Town.Clear(lead.pos,b.pos,PassableSites))continue;
                opponents.Add(b.id);if(opponents.Count==3)break;
            }
            if(opponents.Count>0)
            {
                if(BeginEncounter(c.roster.ToArray(),opponents.ToArray())!=null){c.stage=Journey.Engage;return;}
            }
            AdvanceDestination(c);
        }
        void ContinueTrip(Company group,bool won,bool fled)
        {
            if(group==null || group.stage!=Journey.Engage)return;
            if(group.mission==Mission.Incursion){IncursionFight(group,won,fled);return;}
            // Resolve the entire battle before honouring a recall. A chase
            // ends here as well, so it cannot turn into a siege or grant loot.
            if(group.recalled || group.Pursuing)
            {
                if(group.alarm){StandDown(group);group.alarm=false;}
                if(!won && !fled)Disband(group,true);
                else ReturnFromField(group);
                return;
            }
            if(group.mission==Mission.Raid)
            {
                if(group.waypoint>=0 && won && !fled)
                {
                    group.stage=Journey.Going;group.waypoint--;MoveParty(group);return;
                }
                RaidEnd(group,won && !fled);
            }
            else if(group.royalOrder)
            {
                if(won && !fled)Court.royal.victories++;else Court.royal.setbacks++;
            }
            if(!won&&!fled){Disband(group,true);return;}
            if(won && !fled)group.spoils+=9;
            if(fled || group.mission==Mission.Raid)
            {
                JourneyHome(group,fled);return;
            }
            AdvanceDestination(group);
        }
    }
}
