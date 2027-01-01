using System;
using System.Collections.Generic;

namespace Lune
{
    public readonly struct Support
    {
        public readonly float guard, town;
        public float Total=>(guard+town)*.5f;
        internal Support(float soldiers,float citizens){guard=soldiers;town=citizens;}
    }
    public sealed partial class World
    {
        public Support Confidence(Person heir)
        {
            if(!IsRealm || heir==null || !heir.royal)return default;
            int guards=0,citizens=0,g=0,c=0;
            foreach(var voter in Data.people)
            {
                if(voter==heir || !voter.Alive || voter.army || voter.IsCreature || !voter.Adult ||
                   voter==King)continue;
                if(Soldier(voter)){guards++;g+=voter.Regard(heir.id);}
                else{citizens++;c+=voter.Regard(heir.id);}
            }
            // Average each constituency before combining it. No matter how large the town
            // grows, one half of the result belongs to the garrison.
            return new Support(Math.Min(50,heir.commandMerit)+g*.5f/Math.Max(1,guards),
                Math.Min(50,heir.civilMerit)+c*.5f/Math.Max(1,citizens));
        }
        public List<Person> Successors(bool includeMinors=true)
        {
            var candidates=new List<Person>();
            if(!IsRealm)return candidates;
            foreach(var p in Data.people)
                if(p.royal && p.Alive && p.id!=Court.king && !p.army && (includeMinors || p.Adult))candidates.Add(p);
            var scores=new Dictionary<int,float>();
            foreach(var p in candidates)scores[p.id]=Confidence(p).Total;
            candidates.Sort((a,b)=>{
                int cmp=scores[b.id].CompareTo(scores[a.id]);
                if(cmp==0)cmp=b.age.CompareTo(a.age);
                return cmp!=0?cmp:a.id.CompareTo(b.id);
            });
            return candidates;
        }
        public Person Regent()
        {
            if(!IsRealm)return null;
            Person choice=null;
            foreach(var p in Data.people)
            {
                if(!p.Alive || p.army || !p.Adult || p.IsCreature || !RoyalFamily(p))continue;
                if(p.spouse==Court.king && Court.king>=0)return p;
                if(choice==null || p.age>choice.age)choice=p;
            }
            return choice??Captain??TownDeputy(null);
        }
        // A missing family or an empty barracks must not stop the relief ledger.
        // A substitute may sit at the table, but gains no hereditary rights.
        Person TownDeputy(Person chair)
        {
            Person deputy=null;
            foreach(var p in active)
            {
                if(p==chair || p.army || p.IsCreature || !p.Alive || !p.Adult || Soldier(p) ||
                   chair!=null && !FreeToMeet(p))continue;
                if(deputy==null || p.leadership>deputy.leadership ||
                   p.leadership==deputy.leadership && p.tasks>deputy.tasks)deputy=p;
            }
            return deputy;
        }
        public string JointRule
        {
            get
            {
                var caretaker=Regent();
                if(caretaker==null)return "代行者なし";
                bool kin=RoyalFamily(caretaker);
                if(Captain==null)return kin?"王族と町の合議":"町の代表による合議";
                return kin && caretaker!=Captain?"王族と近衛隊長の合議":"近衛隊長と町の合議";
            }
        }
        void Recognise(Person p,int military,int civic)
        {
            if(p==null || !p.royal || p.army || !p.Alive)return;
            p.commandMerit=Math.Min(50,p.commandMerit+military);
            p.civilMerit=Math.Min(50,p.civilMerit+civic);
        }
        void RoyalDeath(Person p)
        {
            if(!IsRealm)return;
            if(p==Captain)AppointCaptain();
            if(p.id!=Court.king)return;
            CloseCeremony();
            if(CanReturn(p))
            {
                Note(Fact.Duty,p,$"{p.name}の帰還を待つ三日間、王族と近衛隊長が政務を代行する。",Regent());
                return;
            }
            PassCrown(p);
        }
        void RoyalReturn(Person p)
        {
            if(IsRealm && Court.king==p.id)
                Note(Fact.Duty,p,$"蘇生した{p.name}が王位に復帰した。",Captain);
        }
        void AppointCaptain()
        {
            Person candidate=null;
            foreach(var p in Data.people)
                if(Soldier(p) && (candidate==null || p.Level>candidate.Level))candidate=p;
            Court.captain=candidate?.id??-1;
            if(candidate!=null)Note(Fact.Duty,candidate,$"{candidate.name}が近衛隊長に就いた。",King);
        }
        void PassCrown(Person previous)
        {
            CloseCeremony();
            var heirs=Successors(false);
            if(heirs.Count==0)
            {
                Court.king=-1;
                if(previous!=null)
                    Note(Fact.Duty,previous,"王位は空席。成人の後継者が現れるまで"+JointRule+"。",Captain);
                return;
            }
            var next=heirs[0];
            var rating=Confidence(next);
            Court.king=next.id;Court.sovereigns++;
            Court.ceremony=new Coronation{monarch=next.id};
            next.leavingHome=false;
            if(Available((int)Place.Castle))MoveToCourt(next);
            if(next==Captain)AppointCaptain();
            var entry=Note(Fact.Crown,next,$"兵士の支持 {rating.guard:0}・町の支持 {rating.town:0}。{next.name}が第{Court.sovereigns}代国王に即位した。",previous);
            entry.place=CastlePlan.Royal.throne;
            next.Think("みんなの声に応えたい。",Now);
        }
        void RoyalUpdate()
        {
            if(!Soldier(Captain))AppointCaptain();
            if(King!=null && King.battle<0 && King.party<0 && !King.manual)
                WelcomeHeir(King);
            if(Court.king<0)
            {
                foreach(var p in active)
                    if(p.royal && p.Alive && p.Adult && !p.army){PassCrown(null);break;}
            }
        }
    }
}
