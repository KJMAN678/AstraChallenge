using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        public bool IsContestant(Person p)=>p!=null && (Data.army.contenders.Contains(p.id)||Data.army.winners.Contains(p.id));
        // A dependent cannot leave a guardian to take a place in the arena.
        static bool ReadyBeast(Person p)=>p.age>=(p.form==BeastKind.Dragon?3:1);
        static bool CanContest(Person p)=>p!=null && p.army && p.Alive && (p.IsCreature?ReadyBeast(p):p.Adult);
        public List<int> Candidates(int limit=4)
        {
            var candidates=new List<int>();
            foreach(var p in Data.people)
            {
                if(CanContest(p))candidates.Add(p.id);
            }
            candidates.Sort((left,right)=>{
                int order=Power(PersonAt(right)).CompareTo(Power(PersonAt(left)));
                return order==0?left.CompareTo(right):order;
            });
            if(limit>=0 && candidates.Count>limit)candidates.RemoveRange(limit,candidates.Count-limit);
            return candidates;
        }
        partial void ArmyDeath(Person deceased)
        {
            if(!IsRealm || !deceased.army)return;
            var host=Data.army;
            foreach(var beast in active)
            {
                if(beast.raisedBy!=deceased.id || !beast.Alive || beast==Ruler)continue;
                beast.deployed=true;beast.home=Town.Pens;
                beast.Remember(deceased.id,MemoryKind.Farewell,Data.eventCount,Now);
                beast.feeling=Feeling.Grief;beast.moodUntil=Now+World.DayTicks;
            }
            if(host.ruler==deceased.id)
            {
                host.ruler=-1;host.predecessor=deceased.id;
                host.nextDuel=Now+Hz*3;host.duel=-1;
                host.contenders.Clear();host.winners.Clear();
                Note(Fact.Duty,deceased,$"魔王{deceased.name}が倒れ、黒曜城の玉座が空いた。");
            }
        }
        public bool StartSuccession()
        {
            var host=Data.army;
            if(!IsRealm || Ruler!=null ||host.duel>=0||host.contenders.Count>0||host.winners.Count>0)return false;
            var list=Candidates();
            host.nextDuel=Now+Hz*4;
            if(list.Count==0){host.nextDuel=Now+Hz*60;return false;}
            if(list.Count==1){Enthrone(PersonAt(list[0]));return true;}
            host.contenders.AddRange(list);
            var names=new List<string>();
            foreach(int id in list)
            {
                var p=PersonAt(id);names.Add(p.name);
                if(!p.manual && p.party<0 && p.battle<0)
                {
                    NoLongerBusy(p);p.taming=-1;
                    Go(p,Intent.March,Town.Nearest(Town.Arena+new Spot(-4.3f+(names.Count-1)*2.46f,2.84f)),"次の魔王は誰だろう。");
                }
            }
            var entry=Note(Fact.Duty,PersonAt(list[0]),"王位を争うのは"+string.Join("、",names)+"。");
            entry.With(list.ToArray());entry.place=Town.Arena;
            return true;
        }
        void Enthrone(Person winner)
        {
            var host=Data.army;
            host.ruler=winner.id;host.crowns++;
            host.nextCouncil=Now+Hz*122;host.duel=-1;
            host.contenders.Clear();host.winners.Clear();
            if(winner.IsCreature){winner.home=Town.Citadel;winner.deployed=false;}
            winner.feeling=Feeling.Inspired;winner.moodUntil=Now+Hz*190;
            if(!winner.manual && winner.party<0 && winner.battle<0)
            {
                Go(winner,Intent.March,Town.Citadel,"仲間を守るために。");
                winner.nextRoam=Now+Hz*24;
            }
            Note(Fact.Crown,winner,$"{winner.name}が新しい魔王に即位した。",PersonAt(host.predecessor));
        }
        void StepCrown()
        {
            var host=Data.army;
            if(Ruler!=null || host.duel>=0 || Now<host.nextDuel)return;
            bool Out(int id)=>!CanContest(PersonAt(id));
            host.contenders.RemoveAll(Out);host.winners.RemoveAll(Out);
            if(host.contenders.Count==1 && host.winners.Count>0)
            {
                host.winners.Add(host.contenders[0]);host.contenders.Clear();
            }
            if(host.contenders.Count==0)
            {
                if(host.winners.Count==0){StartSuccession();return;}
                host.contenders.AddRange(host.winners);host.winners.Clear();
            }
            if(host.contenders.Count==1)
            {
                Enthrone(PersonAt(host.contenders[0]));return;
            }
            var a=PersonAt(host.contenders[0]);var b=PersonAt(host.contenders[host.contenders.Count-1]);
            bool Present(Person p,float offset)
            {
                if(!p.CanFight || p.battle>=0 || p.party>=0 || p.rescuing>=0)return false;
                Spot s=Town.Arena+new Spot(offset,.14f);
                if(p.pos.Distance(s)<=.34f || (p.manual && p.pos.Distance(Town.Arena)<3f))return true;
                if(!p.manual && (p.Reached || p.target.Distance(s)>.01f))
                    Go(p,Intent.March,s,"勝負をしよう。");
                return false;
            }
            bool hereA=Present(a,-1.28f),hereB=Present(b,1.28f);
            if(!hereA||!hereB)return;
            foreach(var fighter in new[]{a,b})
            {
                fighter.hp=fighter.maxHP;fighter.mp=fighter.maxMP;fighter.tired*=.67f;
            }
            var duel=BeginEncounter(new[]{a.id},new[]{b.id},true);
            if(duel!=null)host.duel=duel.id;
        }
        partial void FinishDuel(Encounter fight)
        {
            var host=Data.army;
            if(host.duel!=fight.id)return;
            var a=PersonAt(fight.left[0]);var b=PersonAt(fight.right[0]);
            Person won=fight.victor==1?b:a,lost=won==a?b:a;
            host.duels++;host.duel=-1;host.nextDuel=Now+3*Hz;
            host.contenders.Remove(a.id);host.contenders.Remove(b.id);
            host.winners.Add(won.id);
            var entry=Note(Fact.Duty,won,$"王位の決闘で{won.name}が{lost.name}を破った。",lost);
            foreach(var fighter in new[]{a,b})
            {
                fighter.hp=fighter.maxHP;fighter.mp=fighter.maxMP;
                fighter.nextRoam=Now+Hz*6;
            }
            if(!lost.manual)Go(lost,Intent.Rest,RestStop(),"次は負けない。");
            lost.Regard(won,7,Now);won.Regard(lost,5,Now);
            lost.Remember(won.id,MemoryKind.Duel,entry.id,Now);
            won.Remember(lost.id,MemoryKind.Duel,entry.id,Now);
            if(host.contenders.Count==0 && host.winners.Count==1)Enthrone(won);
            else if(!won.manual)Go(won,Intent.Rest,Town.Arena+new Spot(.25f,-1.43f),"次の相手は……。");
        }
    }
}
