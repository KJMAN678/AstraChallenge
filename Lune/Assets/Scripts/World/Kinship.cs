using System;
using System.Collections.Generic;

namespace Lune
{
    public enum MemoryKind { Talk, Joined, Helped, Rescued, Refused, Confessed, Married, Parent, Childhood, Farewell, Companion, Invaded, Duel }
    [Serializable] public sealed class Recollection
    {
        public int who,entry;
        public long when;
        public MemoryKind kind;
    }
    [Serializable] public sealed partial class Relation
    {
        public int with,affinity=25;
        public long contacted;
        public string Level=>affinity>=81?"親友":affinity>=53?"友人":affinity>=25?"知人":affinity>=12?"疎遠":"不仲";
    }
    public sealed partial class Person
    {
        public List<Relation> ties=new List<Relation>();
        public List<Recollection> memories=new List<Recollection>();
        public int mother=-1,father=-1,spouse=-1,partnerInLove=-1,guardian=-1;
        public bool nursery;
        public int hair,skinTone,recessiveHair,longevity=80,birthRolls;
        public bool inheritedPast;
        public long reconsiderAt,marriedAt,childSince;
        public int recentLoveDay=-1;
        public bool Child=>age<18 && !IsCreature;
        public bool Infant=>age<6 && !IsCreature;
        public Relation Relationship(int id,bool create=false)
        {
            if(id<0||id==this.id)return null;
            foreach(var item in ties)if(item.with==id)return item;
            if(!create)return null;
            var relation=new Relation{with=id};ties.Add(relation);return relation;
        }
        public int Regard(int id)=>Relationship(id)?.affinity??0;
        public bool Recalls(int id,MemoryKind kind)
        {
            for(int i=memories.Count-1;i>=0;i--)if(memories[i].who==id && memories[i].kind==kind)return true;
            return false;
        }
        public void Remember(int subject,MemoryKind kind,int eventId,long when)
        {
            for(int j=memories.Count-1;j>=0;j--)
            {
                if(memories[j].who==subject && memories[j].kind==kind)
                {
                    if(when-memories[j].when<World.Hz*10)return;
                    if(kind==MemoryKind.Talk ||kind==MemoryKind.Joined)memories.RemoveAt(j);
                    break;
                }
            }
            if(memories.Count>=54)
            {
                int find=memories.FindIndex(m=>m.kind==MemoryKind.Talk||m.kind==MemoryKind.Joined);
                memories.RemoveAt(find<0?0:find);
            }
            memories.Add(new Recollection{who=subject,kind=kind,entry=eventId,when=when});
        }
        public void Regard(Person other,int change,long now)
        {
            var r=Relationship(other.id,true);
            if(r!=null){r.affinity=Math.Clamp(r.affinity+change,0,100);r.contacted=now;}
        }
    }

    public sealed partial class World
    {
        void Link(Person a,Person b,int affinity)
        {
            if(a==null||b==null||a==b)return;
            a.Relationship(b.id,true).affinity=affinity;
            b.Relationship(a.id,true).affinity=affinity;
        }
        partial void SetupFamilies(Person a,Person b,Person child)
        {
            a.spouse=b.id;b.spouse=a.id;a.partnerInLove=b.id;b.partnerInLove=a.id;
            child.mother=b.id;child.father=a.id;b.father=4;PersonAt(4).age=65;
            Link(Hero,Mage,77);Link(Seller,Hero,48);Link(a,b,91);Link(child,a,82);Link(child,b,94);
            Link(PersonAt(4),b,82);Link(PersonAt(4),child,80);Link(PersonAt(5),PersonAt(14),75);
            Link(PersonAt(6),PersonAt(10),52);
            foreach(var p in Data.people)Appearance(p);
        }
        public bool Relative(Person a,Person b)
        {
            if(a==null || b==null)return false;
            if(a==b || a.ChildOf(b.id) || b.ChildOf(a.id))return true;
            if(a.father>=0 && a.father==b.father ||a.mother>=0 && a.mother==b.mother)return true;
            bool IsParent(Person parent,int id)=>parent!=null && parent.ChildOf(id);
            foreach(int id in a.adoptiveParents)if(b.ChildOf(id) || IsParent(PersonAt(id),b.id))return true;
            foreach(int id in b.adoptiveParents)if(a.ChildOf(id) || IsParent(PersonAt(id),a.id))return true;
            return IsParent(PersonAt(a.father),b.id)||IsParent(PersonAt(a.mother),b.id)||
                IsParent(PersonAt(b.father),a.id)||IsParent(PersonAt(b.mother),a.id);
        }
        partial void FriendshipScore(Person p,Person other,bool affection,ref float score)
        {
            score+=p.Regard(other.id)*(affection?.14f:.048f);
            if(p.Recalls(other.id,MemoryKind.Rescued))score+=8;
            if(affection&&(p.spouse==other.id ||p.partnerInLove==other.id))score+=27;
            if(affection&&Relative(p,other))score+=13;
            var bond=p.Relationship(other.id);
            if(bond!=null && Now-bond.contacted<Hz*76)score-=12;
        }
        partial void BondRank(Person a,Person b,ref float rank)
        {
            rank=Math.Max(rank,a.Regard(b.id));
            if(a.Recalls(b.id,MemoryKind.Joined))rank+=22;
            if(a.Recalls(b.id,MemoryKind.Rescued))rank+=54;
        }
        partial void RecordAid(Person healer,Person hurt)
        {
            if(healer==hurt)return;
            int id=Note(Fact.Aid,healer,$"{healer.name}が{hurt.name}の命を救った。",hurt).id;
            RememberAid(healer,hurt,id);
        }
        void RememberAid(Person healer,Person hurt,int id)
        {
            hurt.Remember(healer.id,MemoryKind.Rescued,id,Now);
            healer.Remember(hurt.id,MemoryKind.Helped,id,Now);
            hurt.Regard(healer,18,Now);healer.Regard(hurt,9,Now);
            hurt.feeling=Feeling.Grateful;hurt.moodUntil=Now+112*Hz;
        }
        partial void PartyBack(Company c)
        {
            foreach(int first in c.roster)foreach(int other in c.roster)if(first!=other)
            {
                var member=PersonAt(first);
                member.Remember(other,MemoryKind.Joined,Data.eventCount,Now);
                member.Regard(PersonAt(other),6,Now);
            }
            if(!c.retreat && c.mission!=Mission.Raid)
            {
                foreach(int id in c.roster)
                {
                    var member=PersonAt(id);
                    if(++member.journeysHome==1 || c.mission==Mission.Castle)
                        Reconsider(member,Fact.Return,c.roster.Count<2?null:PersonAt(c.roster[id==c.leader?1:0]));
                }
            }
        }
    }
}
