using System;
using System.Collections.Generic;

namespace Lune
{
    public enum RevivalStage { None, Age, Outside, Expired, Awaiting, Search, Transport, Church }

    public sealed partial class World
    {
        public const int RevivalLimit=3*DayTicks;
        public bool CanReturn(Person p)=>p!=null && !p.Alive && !p.foreigner && (p.cause==Cause.Combat || p.cause==Cause.Quake || p.cause==Cause.Storm || p.cause==Cause.Plague) &&
            p.diedAt<=Now && Now-p.diedAt<=RevivalLimit;
        public RevivalStage RecoveryOf(Person p)
        {
            if(p==null || p.Alive)return RevivalStage.None;
            if(p.cause==Cause.Age)return RevivalStage.Age;
            if(p.foreigner || p.wild || p.army || p.IsCreature)return RevivalStage.Outside;
            if(!CanReturn(p))return RevivalStage.Expired;
            if(p.inChapel)return RevivalStage.Church;
            var carrier=PersonAt(p.carrier);
            if(carrier==null || carrier.rescuing!=p.id)return RevivalStage.Awaiting;
            return carrier.act==Intent.Fetch?RevivalStage.Transport:RevivalStage.Search;
        }
        public bool RescuePending(Person p)=>RecoveryOf(p)>=RevivalStage.Awaiting;
        public int MissingFee(Person p)=>Math.Max(0,Settings.Resuscitation-Wallet(p).gold);
        bool ReadyPriest(Person priest)=>CanUse(priest,Skill.Return) && priest.battle<0 &&
            !Destroyed((int)Place.Church) && priest.pos.Distance(Town.At(Place.Church))<=1.83f;
        public Person OnCall()
        {
            foreach(var p in active)if(ReadyPriest(p))return p;
            return null;
        }
        public bool MaySupport(Person patient,Person donor)=>donor!=null &&
            PersonAt(Data.controlled)==donor && donor.Adult && !donor.IsCreature && donor.CanFight &&
            donor.battle<0 && donor.party<0 && RecoveryOf(patient)==RevivalStage.Church &&
            PersonAt(patient.id)==patient && donor.family!=patient.family && MissingFee(patient)>0;
        // A gift is only collected if the priest can revive the patient immediately.
        // The amount shown at the last click must still match the family's actual shortfall.
        public bool Sponsor(Person patient,int offer)
        {
            var donor=PersonAt(Data.controlled);
            if(!MaySupport(patient,donor) || offer!=MissingFee(patient) ||
                donor.pos.Distance(Town.At(Place.Church))>1.83f || Wallet(donor).gold<offer)return false;
            return ReviveAtChurch(patient,OnCall(),donor,offer);
        }
        public void Die(Person p,Cause cause)
        {
            if(p==null || !p.Alive || cause==Cause.None)return;
            populationChanged=true;
            if(p.Sick)EndFever(p);
            p.nursing=0;
            ClearPost(p);p.cause=cause;p.hp=0;p.revision++;p.diedAt=Now;p.inChapel=false;
            p.carrier=-1;p.rescueAfter=Now+55*Hz;p.onDuty=false;p.guarding=false;
            if(p.party>=0)p.rescueAfter=Math.Max(Party(p).due,p.rescueAfter);
            if(p.rescuing>=0)
            {
                Person other=PersonAt(p.rescuing);
                if(other!=null)other.carrier=-1;
                p.rescuing=-1;
            }
            if(p.id==Data.controlled){Data.controlled=-1;Data.guided=false;p.manual=false;}
            SetAct(p,Intent.Dead,0);
            string why=cause switch{Cause.Quake=>"地震",Cause.Storm=>"嵐",Cause.Plague=>"灰の熱",_=>"戦い"};
            Note(Fact.Loss,p,cause==Cause.Age?$"{p.name}は{p.age}歳で天寿を全うした。":$"{p.name}が{why}で命を落とした。");
            DeathInFamily(p);ArmyDeath(p);RoyalDeath(p);
        }
        partial void DeathInFamily(Person p);
        partial void ArmyDeath(Person deceased);
        public bool BringToChurch(Person p,Person carrier)
        {
            if(!CanReturn(p)||carrier==null||!carrier.CanFight ||p.inChapel || p.carrier!=carrier.id ||
               carrier.pos.Distance(Town.At(Place.Church))>1.5f)return false;
            p.pos=Town.At(Place.Church);p.Stay();p.inChapel=true;p.carrier=-1;carrier.rescuing=-1;
            Data.rescued++;carrier.lastDeed=Now;Recognise(carrier,0,6);
            Note(Fact.Rescue,carrier,$"{carrier.name}は{p.name}の遺体を教会に運んだ。",p);
            return true;
        }
        public bool Resurrect(Person p,Person priest)=>ReviveAtChurch(p,priest,null,0);
        bool ReviveAtChurch(Person p,Person priest,Person donor,int gift)
        {
            if(!CanReturn(p)||!p.inChapel || p.pos.Distance(Town.At(Place.Church))>1.57f ||
                !ReadyPriest(priest) || PersonAt(priest.id)!=priest || PersonAt(p.id)!=p)return false;
            if(!Wallet(p).Debit(Settings.Resuscitation-gift))return false;
            if(donor!=null)Wallet(donor).Debit(gift);
            Wallet(priest).Credit(Settings.Resuscitation);
            populationChanged=true;
            p.cause=Cause.None;p.hp=Math.Max(1,p.maxHP/4);p.mp=0;
            p.inChapel=false;p.rescuing=p.carrier=p.party=p.battle=-1;
            p.hunger=.42f;p.tired=.66f;p.nextTrip=Now+DayTicks/2;
            p.nextBirthday+=Now-p.diedAt;
            SetAct(p,Intent.Rest,4,"……帰ってこられた。");
            Note(Fact.Revive,p,$"{priest.name}が{p.name}を蘇生した。費用は{Settings.Resuscitation}G。",priest);
            RecordAid(priest,p);Recognise(priest,0,5);Recognise(donor,0,3);
            if(donor!=null)
            {
                donor.lastDeed=Now;
                var help=Note(Fact.Aid,donor,$"{donor.name}が{p.name}の蘇生に{gift}Gを出した。",p);
                help.third=priest.id;
                if(donor!=priest)RememberAid(donor,p,help.id);
            }
            if(p.job==Profession.Merchant && p.shop>=0)
            {
                var s=Shop(p.shop);
                if(s!=null && s.owner<0){s.owner=p.id;s.closed=Destroyed(p.shop);}
                else if(s==null || s.owner!=p.id)p.shop=-1;
            }
            Data.revivals++;priest.lastDeed=Now;RoyalReturn(p);Reconsider(p,Fact.Revive,priest);
            return true;
        }
        public bool Search(Person carrier,Person body)
        {
            if(!Adventurer(carrier)||carrier.nursing!=0||carrier.manual||carrier.battle>=0||carrier.party>=0||carrier.rescuing>=0 ||
               !CanReturn(body) ||body.inChapel ||body.carrier>=0 ||body.wild ||body.army)return false;
            if(!Go(carrier,Intent.Rescue,body.pos,"仲間を連れて帰ろう。"))return false;
            carrier.rescuing=body.id;body.carrier=carrier.id;
            Note(Fact.Rescue,carrier,$"ギルドの依頼で{carrier.name}が{body.name}の捜索に出た。",body);
            return true;
        }
        void Carry(Person carrier)
        {
            var body=PersonAt(carrier.rescuing);
            if(!CanReturn(body)||carrier.battle>=0||carrier.manual || body.carrier!=carrier.id)
            {
                if(body!=null && body.carrier==carrier.id)body.carrier=-1;
                carrier.rescuing=-1;return;
            }
            if(!carrier.Reached)
            {
                if(carrier.act==Intent.Fetch)body.pos=carrier.pos;
                return;
            }
            if(carrier.act==Intent.Rescue)
            {
                if(carrier.pos.Distance(body.pos)>1.33f){body.carrier=-1;carrier.rescuing=-1;return;}
                Go(carrier,Intent.Fetch,Town.At(Place.Church),"もう少しだけ、待っていて。");
            }
            else
            {
                if(BringToChurch(body,carrier)){Wallet(carrier).Credit(14);EarnXP(carrier,18);}
                else{body.carrier=-1;carrier.rescuing=-1;}
                SetAct(carrier,Intent.Rest,2);
            }
        }
        void GuildResponses()
        {
            foreach(Person body in Data.people)
            {
                if(body.Alive ||body.wild ||body.army||body.carrier>=0 || !CanReturn(body) ||Now<body.rescueAfter)continue;
                if(body.inChapel)
                {
                    foreach(var priest in Data.people)if(priest.job==Profession.Priest&&Resurrect(body,priest))break;
                    continue;
                }
                foreach(var p in Data.people)if(Search(p,body))break;
            }
        }
        void CreatureDay(Person b)
        {
            if(Now<b.nextRoam||!b.Reached)return;
            b.nextRoam=Now+Hz*RandomInt(6,24);
            var home=b.deployed?Town.Arena:b.home;
            if(b.raisedBy>=0 && !b.deployed && b!=Ruler)
            {
                var t=PersonAt(b.raisedBy);
                if(t!=null && t.Alive && !b.deployed)home=t.pos;
            }
            float radius=b.wild && b.beast?1.45f:b.raisedBy>=0&&!b.deployed?1.3f:3.7f;
            if(b.hunger>.64f)
            {
                SetAct(b,Intent.Eat,6,"おなかがすいた。");b.hunger=.03f;b.meals++;
            }
            else if(b.tired>.76f)
            {
                SetAct(b,Intent.Camp,82,"ねむい。");b.tired=.02f;b.sleeps++;b.nextRoam=b.next;
            }
            else Go(b,Intent.Play,Town.Nearest(home+new Spot(Random(-radius,radius),Random(-radius,radius))));
        }
        partial void FrontierDay();
        partial void ArmyUpdate();
        partial void FamilyUpdate();
        partial void SpecialDuty(Person p,ref bool handled);
        partial void OnNewDay()
        {
            if(HasFrontier)
            {
                bool restock=true,guardian=false;
                foreach(var p in Data.people)if(p.wild && p.beast && p.Alive && p.home.x<40)
                {
                    if(MoonHalls.Inside(p.home))guardian=true;else restock=false;
                }
                if(restock)
                {
                    SpawnBeast(YoungBeast(Day,1),Town.Meadow+new Spot(1.62f,.12f),3,true);
                    SpawnBeast(YoungBeast(Day,2),Town.Vault+new Spot(1.03f,-.37f),4,true);
                }
                if(!guardian)SpawnBeast(YoungBeast(Day,3),MoonHalls.Wolf,2,true);
            }
            FrontierDay();
        }
        partial void RunSpecial(Person p,ref bool handled)
        {
            if(p.battle>=0 ||p.party>=0){handled=true;return;}
            if(p.rescuing>=0){Carry(p);handled=true;return;}
            if(!p.manual && (p.Sick || p.nursing!=0)){handled=true;return;}
            if(p.manual)return;
            if(IsRealm && ((p.act==Intent.Council || p.act==Intent.Coronation) && p.next>Now || WatchingEgg(p) || StandWatch(p) || Gathering(p))){handled=true;return;}
            if((p.repairing>=0 && p.act==Intent.Rebuild) || (p.defending>=0 && p.act==Intent.Guard))
            {handled=true;return;}
            SpecialDuty(p,ref handled);
            if(handled)return;
            if(p.IsCreature)
            {
                if(IsRealm && p.army)BeastDay(p);else CreatureDay(p);
                handled=true;
            }
        }
        partial void AdvanceRegion()
        {
            if(Now%(Hz*5)==0)GuildResponses();
            ArmyUpdate();FamilyUpdate();
        }
        void StepAdventures()
        {
            // The first response is immediate. Subsequent deadlines retain
            // their exact tick even if the player switched mid-second.
            if(TrucePending)
            {
                if(Now>=Court.nextTruce)AnswerTruce(AutoAttack(true));
                else if(Now%Hz==0)OrderPursuit(AutoAttack(true));
            }
            if(Now%4==0)for(int i=Data.companies.Count-1;i>=0;i--)WalkCompany(Data.companies[i]);
            if(Data.encounters.Count>0 && Now%2==0)TickCombat();
        }
    }
}
