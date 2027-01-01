using System;

namespace Lune
{
    public enum EventKind { None, Quake, Storm, Incursion, Plague, Legend, RedMoon }
    public enum LegendOrigin { None, Birth, Calling, Deed }

    // Only the capital owns a running calendar. It is advanced after every
    // region has finished the same tick, even when watching another town.
    [Serializable] public sealed class EventCalendar
    {
        public uint random;
        public EventKind next,active;
        public long due,started,until;
        public int count,region,grade,damage,casualties,patients,cured,cared,anchor;
        public Spot centre;
        public bool struck;

        internal EventCalendar Copy()=>(EventCalendar)MemberwiseClone();
        internal int Draw(int bound)
        {
            uint x=random;
            x^=x<<13;x^=x>>17;x^=x<<5;random=x;
            return (int)(((ulong)x*(uint)bound)>>32);
        }
        internal void Schedule(int today)
        {
            // Draw the day before choosing a time of day. Moving an occurrence
            // to dusk does not lengthen the average interval of twelve days.
            long day=today+6L+Draw(13);
            int roll=Draw(100);
            next=roll<21?EventKind.Quake:roll<45?EventKind.Storm:roll<60?EventKind.Incursion:
                roll<78?EventKind.Plague:roll<84?EventKind.Legend:EventKind.RedMoon;
            int second=next==EventKind.RedMoon?675:Draw(900);
            due=day*World.DayTicks+(second-World.Morning)*World.Hz;
        }
    }

    public sealed partial class State
    {
        public EventCalendar events=new EventCalendar();
    }
    public sealed partial class World
    {
        public EventCalendar Events=>districts[0].Data.events;
        public EventKind Here=>Events.active==EventKind.RedMoon || Events.region==Region?Events.active:EventKind.None;
        public bool Storming=>Here==EventKind.Storm;
        public bool Crimson=>Here==EventKind.RedMoon;
        public string SkyName=>Crimson?"赤い月":Storming?"嵐":Terms.Weather[WeatherIndex];
        public static readonly string[] EventNames={"","地震","嵐","第三国の侵攻","疫病","伝説の勇者","赤い月"};
        public static readonly string[] Magnitudes={"","小規模","中規模","大災害"};

        // Test worlds can replay a specified seed. A new interactive story
        // varies only this stream. Loading always retains the stored choice.
        internal void SeedEvents(uint seed)
        {
            var s=Data.events=new EventCalendar{random=seed^0x9e3779b9u};
            if(s.random==0)s.random=1;
            s.Schedule(Day);
        }
        internal static World NewStory(Scenario story)
        {
            var w=new World(story);
            w.SeedEvents(unchecked((uint)Guid.NewGuid().GetHashCode()));
            return w;
        }
        void RestoreEvents()
        {
            var s=Data.events??=new EventCalendar();
            if(IsRealm)
            {
                if(s.random==0 && s.due==0 && s.count==0 && s.active==EventKind.None)
                    SeedEvents(Data.rng^(uint)Now);
                else if(s.random==0 || s.due<=0 || s.count<0 || s.grade<0 || s.grade>3 ||
                    (uint)s.region>=DistrictCount(Data.scene) || (uint)s.active>(uint)EventKind.RedMoon ||
                    s.next==EventKind.None || (uint)s.next>(uint)EventKind.RedMoon ||
                    s.started<0 || s.started>Now || s.active!=EventKind.None && s.until<=s.started ||
                    !(Math.Abs(s.centre.x)<1000 && Math.Abs(s.centre.z)<1000))
                    throw new ArgumentException("異変の記録が不正です");
            }
            foreach(var p in Data.people)
                if((uint)p.legend>(uint)LegendOrigin.Deed || p.job==Profession.Hero && p.legend==LegendOrigin.None ||
                   (uint)p.cause>(uint)Cause.Plague || p.nursing<0 || p.nursing>Count || p.feverUntil<0 ||
                   (uint)p.priorDream>Terms.Goals.Length ||
                   p.act==Intent.Abroad && !p.foreigner)
                    throw new ArgumentException("住人の異変の記録が不正です");
        }
        Entry Announce(EventKind kind,Person subject,string message,Spot where,Person other=null)
        {
            var e=Note(Fact.WorldEvent,subject??Hero,message,other);
            e.happening=kind;e.place=where;
            return e;
        }
        void StepEvents()
        {
            var s=Events;
            if(s.active!=EventKind.None)
            {
                World local=districts[s.region];
                switch(s.active)
                {
                    case EventKind.Quake:case EventKind.Storm:local.TickDisaster();break;
                    case EventKind.Plague:local.TickPlague();break;
                }
                if(Now>=s.until)
                {
                    if(s.active==EventKind.Incursion && ForeignColumn!=null)return;
                    local.CloseEvent();
                }
            }
            if(s.active!=EventKind.None || Now<s.due || OpeningUnderway)return;
            EventKind kind=s.next;
            bool localised=kind==EventKind.Storm || kind==EventKind.Quake || kind==EventKind.Plague;
            int target=localised && districts.Length>1?s.Draw(districts.Length):0;
            // A legend needs a candidate, and epidemics need residents.
            // When none exist use a regional weather event for this draw.
            if(!StartEvent(kind,target))StartEvent(EventKind.Storm,target);
        }
        internal bool StartEvent(EventKind kind,int region=0,int variant=0)
        {
            if(!IsRealm || Events.active!=EventKind.None || (uint)region>=districts.Length ||
               kind==EventKind.None || (uint)kind>(uint)EventKind.RedMoon || (uint)variant>3)return false;
            if(kind==EventKind.Incursion || kind==EventKind.Legend || kind==EventKind.RedMoon)region=0;
            var s=Events;
            var local=districts[region];
            s.region=region;s.active=kind;s.started=Now;s.until=Now+60*Hz;
            s.casualties=s.damage=s.patients=s.cured=s.cared=s.grade=s.anchor=0;
            s.struck=false;s.centre=Town.Fountain;
            bool ok=true;
            switch(kind)
            {
                case EventKind.Quake:case EventKind.Storm:local.StartDisaster(variant);break;
                case EventKind.Incursion:ok=StartIncursion(variant);break;
                case EventKind.Plague:ok=local.StartPlague();break;
                case EventKind.Legend:ok=StartLegend((LegendOrigin)variant);break;
                case EventKind.RedMoon:
                    s.until=Now+DayTicks/2;
                    s.centre=CastlePlan.Black.throne;
                    s.anchor=Spokesperson(true).id;
                    Announce(kind,PersonAt(s.anchor),"赤い月が昇った。夜明けまで魔族の魔力が高まる。",s.centre);
                    break;
            }
            if(!ok){s.active=EventKind.None;return false;}
            s.count++;s.Schedule(Day);
            return true;
        }
        void CloseEvent()
        {
            var s=Events;
            string line=s.active switch{
                EventKind.RedMoon=>"夜が明け、赤い月の魔力が消えた。",
                EventKind.Quake or EventKind.Storm=>$"{EventNames[(int)s.active]}が収まった。被災 {s.damage}棟、死者 {s.casualties}人。",
                EventKind.Plague=>$"灰の熱が収まった。回復 {s.cured}人、死者 {s.casualties}人。",
                _=>null
            };
            if(line!=null)Note(Fact.Outcome,PersonAt(s.anchor)??Hero,line).place=s.centre;
            s.active=EventKind.None;
        }
        // Event actions may interrupt free time but never seize a manually
        // controlled resident, steal a soldier from a battle or cancel a rescue.
        bool FreeForEvent(Person p)=>p!=null && p.Alive && !p.IsCreature && !p.foreigner && !p.manual &&
            !p.Sick && p.nursing==0 && p.battle<0 && p.party<0 && p.defending<0 && p.rescuing<0 &&
            p.repairing<0 && p.taming<0 && p.posting==Posting.Free && p.act!=Intent.Fallen &&
            p.act!=Intent.Council && p.act!=Intent.Nest && p.act!=Intent.Shelter &&
            p.gathering<0 && (!p.army || !IsContestant(p));
    }
}
