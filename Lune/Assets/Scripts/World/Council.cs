using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        public const int CouncilSeconds=15;
        public float CouncilTime(bool dark)
        {
            var b=Council(dark);
            return b.Active && b.seated>=0?(Now-b.seated)/(float)Hz:-1;
        }
        Person Adviser(bool dark,Person leader)
        {
            if(!dark && Captain!=leader && FreeToMeet(Captain))return Captain;
            if(!dark && Interregnum && (leader==Captain || Captain==null))
            {
                var deputy=TownDeputy(leader);
                if(deputy!=null)return deputy;
            }
            Person best=null;
            float high=float.MinValue;
            foreach(var p in active)
            {
                if(p==leader || p.army!=dark || !FreeToMeet(p) || p.IsCreature || !p.CanWork ||
                   !dark && !Soldier(p) && !RoyalFamily(p))continue;
                float score=leader.Regard(p.id)+p.Level+p.leadership;
                if(score>high){high=score;best=p;}
            }
            return best;
        }
        Person Pupil(Person leader,Person speaker)
        {
            Person eldest=null;
            foreach(var p in active)
            {
                if(!p.royal || p.army || p==speaker || p==leader || !FreeToMeet(p) || p.age<6 ||
                    !p.ChildOf(leader.id))continue;
                if(eldest==null || p.age>eldest.age)eldest=p;
            }
            return eldest;
        }
        public bool CallCouncil(bool dark)
        {
            if(!IsRealm || !dark && !Available((int)Place.Castle))return false;
            var b=Council(dark);
            var leader=dark?Ruler:King??Regent();
            if(b.Active || b.instructedUntil>Now || !FreeToMeet(leader))return false;
            var speaker=Adviser(dark,leader);
            if(speaker==null)return false;
            var guest=dark?null:Pupil(leader,speaker);
            var area=dark?CastlePlan.Black:CastlePlan.Royal;
            bool Summon(Person p,Spot mark)
            {
                NoLongerBusy(p);
                if(!Go(p,Intent.Council,mark))return false;
                p.next=Now+Hz*100;
                p.FaceFromStop(area.table);
                return true;
            }
            b.chair=leader.id;b.speaker=speaker.id;b.pupil=guest?.id??-1;
            b.called=Now;b.seated=-1;b.beat=0;
            if(!Summon(leader,area.Chair) || !Summon(speaker,area.Speaker))
            {EndCouncil(dark,false);return false;}
            if(guest!=null && !Summon(guest,area.Guest))b.pupil=-1;
            if(guest!=null)leader.Think(guest.name+"、一緒に聞こう。",Now);
            else leader.Think("国境の様子を聞こう。",Now);
            var e=Note(Fact.Duty,leader,$"{(dark?"黒曜城":"リュネ城")}で軍議。{speaker.name}が斥候の報告を携えてきた。",speaker);
            e.third=b.pupil;e.place=area.table;
            HearCouncil(dark);
            return true;
        }
        void EndCouncil(bool dark,bool decided)
        {
            var b=Council(dark);
            foreach(int id in new[]{b.chair,b.speaker,b.pupil})
            {
                var p=PersonAt(id);
                if(p?.act!=Intent.Council || !p.Alive || p.party>=0 || p.manual || p.battle>=0)continue;
                SetAct(p,Intent.Rest,2);
            }
            if(decided)b.meetings++;
            b.called=b.seated=-1;b.beat=0;
            b.next=Now+Hz*(decided?286+((b.meetings*37)%120):27);
            if(dark)Data.army.nextCouncil=b.next+Hz*44;
        }
        // The meeting begins when the participants actually reach their marks.
        // A death, possession or a siege can interrupt the meeting at any beat.
        void HearCouncil(bool dark)
        {
            var b=Council(dark);
            var leader=PersonAt(b.chair);var speaker=PersonAt(b.speaker);var guest=PersonAt(b.pupil);
            var area=dark?CastlePlan.Black:CastlePlan.Royal;
            bool Attending(Person p)=>p!=null && p.CanFight && p.act==Intent.Council && !p.manual &&
                p.party<0 && p.battle<0 && p.army==dark;
            bool Arrived(Person p)=>p.Reached && !p.Walking && area.InRoom(p.Ground);
            if(!Attending(leader) || !Attending(speaker) || leader!=(dark?Ruler:King??Regent()) ||
               !dark && !Available((int)Place.Castle) || Now-b.called>94*Hz)
            {EndCouncil(dark,b.beat>=5);return;}
            if(!Attending(guest)){guest=null;b.pupil=-1;}
            if(b.seated<0)
            {
                if(!Arrived(leader)||!Arrived(speaker)||guest!=null&&!Arrived(guest))return;
                b.seated=Now;
                leader.FaceFromStop(area.table);speaker.FaceFromStop(area.table);guest?.FaceFromStop(area.table);
                b.beat=1;
                int count=0;
                foreach(var p in active)if(dark?CanDefend(p):RaidReady(p))count++;
                b.report=dark?$"町の守りに兵士が{count}人。":$"東の峠に魔王軍。動ける兵は{count}人です。";
            }
            float t=CouncilTime(dark);
            if(t>=2 && b.beat<2)
            {
                b.beat=2;speaker.Think(b.report,Now);guest?.FaceFromStop(speaker.pos);
                Discuss(speaker,leader,Topic.Shield,4*Hz);
            }
            if(t>=6 && b.beat<3)
            {
                b.beat=3;speaker.Think(Stores(dark)<20?"倉の蓄えが心配です。":"ここが進軍の要です。",Now);
                Discuss(speaker,leader,Stores(dark)<20?Topic.Meal:Topic.Adventure,3*Hz);
                if(guest!=null){guest.Think("この道が、町へ……。",Now);guest.FaceFromStop(area.table);}
            }
            if(t>=9 && b.beat<4)
            {
                b.beat=4;leader.Think(Interregnum && !dark?"皆で守りを固めよう。":"兵と食料をどう動かすか……。",Now);
                Discuss(leader,speaker,Topic.Shield,3*Hz,Topic.Meal);
                if(guest!=null)guest.FaceFromStop(leader.pos);
            }
            if(t>=12 && b.beat<5)
            {
                b.beat=5;
                DecideCouncil(dark,leader,speaker);
                Discuss(leader,speaker,Topic.Crown,3*Hz);
                if(guest!=null)
                {
                    Recognise(guest,2,0);speaker.Regard(guest,4,Now);
                    guest.Remember(speaker.id,MemoryKind.Talk,Data.eventCount,Now);
                }
            }
            if(t>=CouncilSeconds)EndCouncil(dark,true);
        }
        void DecideCouncil(bool dark,Person leader,Person speaker)
        {
            var b=Council(dark);
            bool joint=!dark && Interregnum;
            float trust=joint?.5f:leader.Regard(speaker.id)/100f;
            int injuries=0;
            foreach(var p in active)
                if(p.army==dark && !p.wild && p.Alive && (p.Child || p.hp<p.maxHP))injuries++;
            // Commanders weigh their own aims against losses, the report and who delivered it.
            float experience=Math.Clamp((b.victories-b.setbacks)*.07f,-.32f,.25f);
            float advice=(speaker.courage-.43f)*.5f+(speaker.leadership-7)*.012f;
            float ambition=leader.courage-leader.empathy*.36f+experience+trust*advice;
            float empathy=joint?(leader.empathy+speaker.empathy)/2:leader.empathy;
            float urgency=Math.Min(.25f,injuries/(float)Math.Max(1,Stores(dark))*.7f);
            int military=Math.Clamp((int)Math.Round((.6f+.37f*ambition-.25f*empathy-urgency)*10)*10,10,90);
            var ids=new List<int>(4);
            foreach(var p in active)
            {
                if(p==leader || p==speaker || p.id==b.pupil || !AvailableForOrders(p,dark) ||
                   p.posting!=Posting.Free || (dark && !RaidReady(p)))continue;
                ids.Add(p.id);
            }
            ids.Sort((a,c)=>Power(PersonAt(c)).CompareTo(Power(PersonAt(a))));
            Directive order=Directive.Defend;
            int site=dark?Keep:(int)Place.Weapon;
            var assessment=AssessRaid();
            if(dark)
            {
                Data.army.verdict=assessment.ToString();
                if(AutoAttack(true) && !TrucePending && !OpeningUnderway && assessment.margin+Math.Round((experience+trust*advice)*32+trust*18)>=0 && ids.Count>=2 &&
                   Portions(Stores(true),military)>=18 && !Data.abandoned)
                {
                    order=Directive.Advance;
                    for(int i=0;i<hotSpots.Length;i++)
                    {
                        int mark=hotSpots[(Data.army.attacks+i)%hotSpots.Length];
                        if(Available(mark)){site=mark;break;}
                    }
                    if(ids.Count>4)ids.RemoveRange(4,ids.Count-4);
                }
            }
            else
            {
                var danger=Data.companies.Find(c=>c.mission==Mission.Raid && c.stage==Journey.Going);
                if(danger!=null)site=danger.site;
                // In story 15 this decision is the point of the opening itself.
                else if(AutoAttack(false) && !TrucePending && (!OpeningUnderway || Data.scene==Scenario.Council) && !joint && ambition>.64f &&
                        Stores(false)>15 && ids.Count>=3 && Now>=b.marchAfter)
                {
                    order=Directive.Advance;
                    site=ambition>.85f && Ruler!=null && Now>=Data.army.nextChallenge?Keep:ambition>.75f?Ruins:Field;
                    if(ids.Count>3)ids.RemoveRange(3,ids.Count-3);
                }
                else if(!Available(site) || assessment.margin< -18)site=Bridge;
            }
            if(order==Directive.Defend && ids.Count>1)ids.RemoveRange(1,ids.Count-1);
            if(OrderError(dark,order,site,ids,military)!="" || !Command(leader,dark,order,site,ids,military))
                Command(leader,dark,Directive.Supply,-1,null,military);
            b.reason=(joint?"合議":leader.name)+" · "+speaker.name+"への信頼 "+(int)(trust*100)+
                $" · 戦績 {b.victories}勝{b.setbacks}敗";
            leader.Think(b.decision+"としよう。",Now);
            leader.Regard(speaker,2,Now);
        }
        void CouncilUpdate()
        {
            void Meet(bool dark)
            {
                var b=Council(dark);
                if(b.Active){HearCouncil(dark);return;}
                if(b.instructedUntil>Now || Now<b.next)return;
                if(dark && (OpeningUnderway || Now<Data.army.nextCouncil-44*Hz || Now<Data.army.occupiedUntil))return;
                if(!CallCouncil(dark))b.next=Now+10*Hz;
            }
            Meet(false);Meet(true);
            if(Now%(20*Hz)==0){BringRelief(false);BringRelief(true);}
        }
    }
}
