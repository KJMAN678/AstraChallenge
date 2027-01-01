using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class Person
    {
        // A fictional status effect. The +1 references make zero the neutral
        // value for saves from before the introduction of world events.
        public long feverUntil,feverOnset,wellUntil;
        public int nursing,herbStop;
        public bool tended,herb;
        public bool Sick=>feverUntil!=0;
    }

    public sealed partial class World
    {
        bool Susceptible(Person p)=>FreeForEvent(p) && !p.Infant && !p.army && p.wellUntil<=Now &&
            p.pos.x<16 && p.act!=Intent.Revive && p.act!=Intent.Care;

        bool StartPlague()
        {
            var s=Events;
            var residents=active.FindAll(Susceptible);
            if(residents.Count==0)return false;
            // A crowded square or a common household gives the story someone
            // to care for as well as someone to care about.
            var households=residents.FindAll(p=>residents.Exists(q=>q!=p && q.family==p.family && q.Adult));
            var pool=households.Count==0?residents:households;
            var first=pool[s.Draw(pool.Count)];
            s.until=Now+285*Hz;s.anchor=first.id;s.centre=first.Ground;
            Announce(EventKind.Plague,first,$"{first.name}が灰の熱で倒れた。町で薬草を求める声。",s.centre);
            CatchFever(first,null);
            return true;
        }
        void CatchFever(Person p,Person relative)
        {
            var s=Events;
            s.patients++;
            p.feverOnset=Now;p.feverUntil=Now+Hz*(78+s.Draw(33));
            p.tended=false;p.herb=false;
            p.feeling=Feeling.Worried;p.moodUntil=p.feverUntil;
            p.hp=Math.Max(1,p.hp-p.maxHP/4);
            NoLongerBusy(p);
            SetAct(p,Intent.Infirm,0,"熱がある。しばらく休もう。");
            if(p.remedies>0){p.remedies--;p.herb=true;}
            if(relative!=null)
            {
                string text=relative.family==p.family?"家族の":"近くにいた";
                Note(Fact.Outcome,p,text+p.name+"も灰の熱を発症した。",relative);
            }
        }

        void EndFever(Person patient)
        {
            patient.feverUntil=0;patient.wellUntil=Events.until+1;
            foreach(var p in active)if(p.nursing==patient.id+1)EndVisit(p);
        }
        void EndVisit(Person p)
        {
            p.nursing=p.herbStop=0;
            if(p.act==Intent.Nurse && !p.manual && p.battle<0)SetAct(p,Intent.Rest,2);
        }
        void VisitPatient(Person nurse,Person patient)
        {
            nurse.herbStop=0;
            // Walk to the patient's actual stop. Re-evaluate after shopping,
            // since a possessed patient may have moved in the meantime.
            var near=Town.Nearest(patient.Ground+new Spot(nurse.id%2==0?.99f:-.99f,-.25f),2,PassableSites);
            if(!Go(nurse,Intent.Nurse,near,"そばにいるよ。"))EndVisit(nurse);
        }
        void SeekCare(Person patient)
        {
            if(patient.tended || active.Exists(p=>p.nursing==patient.id+1))return;
            Person best=null;float value=float.MinValue;
            foreach(var p in active)
            {
                if(!FreeForEvent(p) || !p.Adult || p.army || p==King || p==patient ||
                   p.act==Intent.Care || p.hunger>.9f || p.tired>.9f ||
                   p.family!=patient.family && p.job!=Profession.Priest)continue;
                float score=(p.family==patient.family?30:0)+(p.remedies>0?12:0)-p.Ground.Distance(patient.Ground);
                if(score>value){value=score;best=p;}
            }
            if(best==null)return;
            best.nursing=patient.id+1;NoLongerBusy(best);
            var shop=best.remedies>0 || patient.herb?null:FindShop(best,TradeGood.Remedy,-1,true);
            if(shop!=null && Go(best,Intent.Nurse,CounterAt(shop),"薬草を買ってこよう。"))
                best.herbStop=shop.building+1;
            else VisitPatient(best,patient);
        }
        void NurseStep(Person p)
        {
            var patient=PersonAt(p.nursing-1);
            if(patient==null || !patient.Sick || p.manual || p.act!=Intent.Nurse){EndVisit(p);return;}
            if(!p.Reached)return;
            if(p.herbStop>0)
            {
                Buy(p,Shop(p.herbStop-1),TradeGood.Remedy);
                VisitPatient(p,patient);return;
            }
            if(patient.tended)
            {
                if(Now>=p.next)EndVisit(p);
                return;
            }
            if(p.Ground.Distance(patient.Ground)>2.4f){VisitPatient(p,patient);return;}
            GiveCare(p,patient);
            p.next=Now+12*Hz;
        }
        void GiveCare(Person helper,Person patient)
        {
            if(!patient.herb && helper.remedies>0)
            {
                helper.remedies--;patient.herb=true;
            }
            if(!patient.tended)Events.cared++;
            patient.tended=true;
            patient.feverUntil=Math.Min(patient.feverUntil,Now+Hz*(patient.herb?16:36));
            helper.Face(patient.Ground);patient.Face(helper.Ground);
            patient.Regard(helper,6,Now);
            Discuss(helper,patient,patient.herb?Topic.Medicine:Topic.Heart,5*Hz,Topic.Heart);
            string service=patient.herb?"に薬草を届け、看病した。":"のそばで看病した。";
            Note(Fact.Aid,helper,helper.name+"が"+patient.name+service,patient);
            helper.lastDeed=Now;
        }
        void TickPlague()
        {
            var s=Events;long elapsed=Now-s.started;
            // A short, bounded chain of linked story beats per settlement.
            // The source must still be unwell and in the same household or nearby.
            bool spread=elapsed>0 && elapsed<=150*Hz && elapsed%(8*Hz)==0 && s.patients<12;
            var possible=spread?new List<(Person relative,Person next)>():null;
            bool any=false;
            foreach(var p in active)
            {
                if(!p.Alive)continue;
                if(p.nursing!=0)NurseStep(p);
                if(!p.Sick)continue;
                if(Now>=p.feverUntil || Now>=s.until)
                {
                    int risk=p.herb && p.tended?0:p.tended?8:p.herb?12:42;
                    bool lost=!p.manual && p.battle<0 && p.party<0 && s.Draw(100)<risk;
                    EndFever(p);
                    if(lost)
                    {
                        if(p==King)WelcomeHeir(p);
                        Die(p,Cause.Plague);s.casualties++;continue;
                    }
                    if(!p.manual && p.battle<0 && p.party<0)SetAct(p,Intent.Rest,2,"もう大丈夫。");
                    p.hp=Math.Min(p.maxHP,p.hp+p.maxHP/4);s.cured++;
                    Note(Fact.Outcome,p,p.name+"が灰の熱から回復した。");
                    continue;
                }
                any=true;
                if(!p.manual && p.battle<0 && p.party<0 && p.act!=Intent.Infirm)SetAct(p,Intent.Infirm,0);
                // Return to the household after the initial onset.
                if(!p.manual && p.act==Intent.Infirm && Now-p.feverOnset==5*Hz && p.Ground.Distance(p.home)>1.6f)
                    Go(p,Intent.Infirm,Town.Nearest(p.home,3,PassableSites),"家で休もう。");
                if(Now-p.feverOnset>=9*Hz && (Now-p.feverOnset)%(3*Hz)==0)SeekCare(p);
                if(!spread || p.tended)continue;
                foreach(var q in active)
                {
                    if(!Susceptible(q))continue;
                    if(q.family==p.family || (q.Ground.Distance(p.Ground)<2.6f && q.inside==p.inside &&
                       Town.Clear(p.Ground,q.Ground,PassableSites)))possible.Add((p,q));
                }
            }
            if(spread && possible.Count>0 && (s.patients==1 || s.Draw(100)<48))
            {
                var item=possible[s.Draw(possible.Count)];
                CatchFever(item.next,item.relative);
            }
            if(!any)s.until=Now;
        }
    }
}
