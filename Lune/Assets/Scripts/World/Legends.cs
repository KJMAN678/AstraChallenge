using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class Person
    {
        public LegendOrigin legend;
        public long lastDeed,awakenedAt;
        public int priorDream; // Previous goal + 1 while volunteering for one journey.
        public bool Champion=>job==Profession.Hero && legend!=LegendOrigin.None && Adult;
    }
    public sealed partial class World
    {
        internal const int WelcomeSeconds=24;
        public static readonly string[] Origins={"","星の印を持つ子","若者の覚醒","危機を救った者"};
        bool StartLegend(LegendOrigin request)
        {
            var s=Events;
            // Only one living bearer of the mark, including the years before
            // adulthood and the grace period at the chapel.
            if(Data.people.Exists(p=>p.legend!=LegendOrigin.None && (p.Alive || CanReturn(p))))return false;
            int first=request==LegendOrigin.None?s.Draw(3):(int)request-1;
            for(int trial=0;trial<(request==LegendOrigin.None?3:1);trial++)
            {
                var origin=(LegendOrigin)(1+(first+trial)%3);
                var people=new List<Person>();
                foreach(var p in active)
                {
                    if(p.army || !p.Adult || p.IsCreature || !p.Alive || p.foreigner || p.Sick ||
                       p.royal || p==King || p==Captain || p.manual)continue;
                    if(origin==LegendOrigin.Birth)
                    {
                        var parent=PersonAt(p.spouse);
                        if(p.female && p.age<46 && ChildCount(p)<Data.rules.maxResidentChildren &&
                           parent!=null && parent.Adult && parent.CanFight && !parent.IsCreature && !parent.army &&
                           !parent.royal && !parent.Sick && parent.spouse==p.id)people.Add(p);
                    }
                    else if(FreeForEvent(p) && p.act!=Intent.Care && !p.training &&
                        (origin==LegendOrigin.Calling?p.age<=30:p.lastDeed>0 && Now-p.lastDeed<2*YearTicks))
                        people.Add(p);
                }
                if(people.Count==0)continue;
                var chosen=people[s.Draw(people.Count)];
                if(origin==LegendOrigin.Birth)
                {
                    var child=Birth(chosen,PersonAt(chosen.spouse));
                    if(child==null)continue;
                    child.legend=origin;
                    if(chosen.party<0 && chosen.battle<0)
                    {
                        if(chosen.inside<0 && !chosen.onDuty && !chosen.training && FreeForEvent(chosen))
                        {
                            NoLongerBusy(chosen);
                            SetAct(chosen,Intent.Care,WelcomeSeconds);
                            chosen.Face(chosen.pos+new Spot(-.08f,-1));
                        }
                        child.pos=chosen.pos;
                        SetAct(child,Intent.Care,0);
                        child.inside=chosen.inside;
                    }
                    s.anchor=child.id;s.centre=child.Ground;
                    Announce(EventKind.Legend,child,$"{chosen.name}の子、{child.name}の手に勇者の星が宿った。",s.centre,chosen).third=child.father;
                    return true;
                }
                chosen.legend=origin;
                if(Awaken(chosen))return true;
                chosen.legend=LegendOrigin.None;
            }
            return false;
        }
        bool Awaken(Person p)
        {
            if(!IsRealm || p.legend==LegendOrigin.None || !p.Adult || p.army || !p.Alive ||
               p.IsCreature || p.party>=0 || p.battle>=0 || p.Sick)return false;
            int oldLevel=p.Level;
            p.completedTraining|=1<<(int)Profession.Hero;
            p.levels[(int)Profession.Hero]=Math.Clamp(oldLevel,4,12);
            if(!ChangeJob(p,Profession.Hero))return false;
            p.shopAmbition=false;p.awakenedAt=Now;
            p.hasSword=p.equipped=p.campingKit=true;
            p.food=Math.Max(p.food,2);p.courage=Math.Max(.9f,p.courage);
            p.nextTrip=Now+12*Hz;p.nextWork=Now+95*Hz;
            GiveDream(p.id,Dream.DefeatKing);
            if(Here==EventKind.Legend){Events.centre=p.Ground;Events.anchor=p.id;}
            string title=p.legend==LegendOrigin.Birth?"星の印が輝いた。":
                p.legend==LegendOrigin.Deed?"仲間を救った功で、":"星の導きで、";
            Announce(EventKind.Legend,p,title+p.name+"が勇者に目覚めた。",p.Ground);
            p.feeling=Feeling.Inspired;p.moodUntil=Now+DayTicks;
            if(!p.manual)SetAct(p,Intent.Rest,12,"仲間と黒曜城へ向かおう。");
            return true;
        }
        // When the king has suspended attacks, only volunteers who actually
        // share the dream may join. Neither court's orders are changed.
        void SeekCompanions(Person leader,Company group)
        {
            if(group.roster.Count>=3 || AutoAttack(false) && !TrucePending)return;
            var allies=new List<Person>();
            foreach(var p in active)
            {
                if(p==leader || !Adventurer(p) || !FreeForEvent(p) || p.inside>=0 ||
                   p==King || p.act==Intent.Care || p.hunger>.72f || p.tired>.73f ||
                   p.pos.Distance(leader.pos)>33 || p.dream!=Dream.Adventure && p.dream!=Dream.DefeatKing &&
                   p.courage<.46f && p.Regard(leader.id)<53)continue;
                allies.Add(p);
            }
            float Priority(Person p)=>(p.dream==Dream.DefeatKing?120:0)+(p.dream==Dream.Adventure?42:0)+
                p.Regard(leader.id)+p.courage*21+(p.job==Profession.Priest?26:0);
            allies.Sort((a,b)=>{
                int order=Priority(b).CompareTo(Priority(a));
                return order!=0?order:a.id.CompareTo(b.id);
            });
            foreach(var p in allies)
            {
                if(group.roster.Count>=3)break;
                var old=p.dream;
                if(old!=Dream.DefeatKing && !GiveDream(p.id,Dream.DefeatKing))continue;
                if(!Invite(group,p)){p.dream=old;continue;}
                if(old!=Dream.DefeatKing)p.priorDream=1+(int)old;
                Note(Fact.Friend,p,p.name+"は勇者"+leader.name+"と魔王に挑む決意をした。",leader);
            }
        }
        static void EndPledge(Person p)
        {
            if(p.priorDream==0)return;
            if(p.dream==Dream.DefeatKing)
            {
                p.dream=(Dream)(p.priorDream-1);
                p.revision++;
            }
            p.priorDream=0;
        }
        bool GuardedByHero(Person p)
        {
            var fight=Fight(p);
            if(fight==null)return false;
            var friends=Array.IndexOf(fight.left,p.id)>=0?fight.left:fight.right;
            foreach(int id in friends)
            {
                var friend=PersonAt(id);
                if(friend!=p && friend.CanFight && !friend.escaped && CanUse(friend,Skill.Aegis))return true;
            }
            return false;
        }

        // The moon applies to the species, irrespective of allegiance. It
        // changes effective spell strength, never the stored traits or job.
        public int MagicPower(Person p,int value)=>Crimson && p.species==Species.Demon?value*2:value;
    }
}
