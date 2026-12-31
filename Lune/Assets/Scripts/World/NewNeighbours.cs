using System;

namespace Lune
{
    public sealed partial class State
    {
        public int arrivingHomes,arrivalsDay;
    }

    public sealed partial class World
    {
        // A person who can still be carried to the chapel remains a partner.
        // After the mourning period only the surviving partner's current status changes.
        // The deceased's family, marriage event, children and memories remain in history.
        internal void RememberLostPartners()
        {
            foreach(var p in active)
            {
                if(!p.Alive || p.IsCreature || p.spouse<0 && p.partnerInLove<0)continue;
                var former=PersonAt(p.spouse>=0?p.spouse:p.partnerInLove);
                if(former==null || former.Alive || CanReturn(former) || Now-former.diedAt<DayTicks*3L)continue;
                p.spouse=p.partnerInLove=-1;
                p.recentLoveDay=Day;
            }
        }
        // Extend the household test to uncles, aunts, first cousins and direct ancestors.
        // This is only needed for courtship, not for scoring each potential neighbour.
        internal bool CloseKin(Person a,Person b)
        {
            if(Relative(a,b))return true;
            var m=PersonAt(a.mother);var f=PersonAt(a.father);
            var n=PersonAt(b.mother);var g=PersonAt(b.father);
            if(Relative(m,b)||Relative(f,b)||Relative(a,n)||Relative(a,g)||
               Relative(m,n)||Relative(m,g)||Relative(f,n)||Relative(f,g))return true;
            foreach(int id in a.adoptiveParents)
            {
                var parent=PersonAt(id);
                if(Relative(parent,b) || Relative(parent,n) || Relative(parent,g))return true;
                foreach(int other in b.adoptiveParents)if(Relative(parent,PersonAt(other)))return true;
            }
            foreach(int id in b.adoptiveParents)
            {
                var parent=PersonAt(id);
                if(Relative(a,parent) || Relative(m,parent) || Relative(f,parent))return true;
            }
            return DescendsFrom(a,b) || DescendsFrom(b,a);
        }
        readonly System.Collections.Generic.Stack<int> lineage=new System.Collections.Generic.Stack<int>();
        readonly System.Collections.Generic.HashSet<int> visitedKin=new System.Collections.Generic.HashSet<int>();
        bool DescendsFrom(Person child,Person ancestor)
        {
            if(child.mother<0 && child.father<0 && !child.Adopted)return false;
            lineage.Clear();visitedKin.Clear();lineage.Push(child.id);
            while(lineage.Count>0)
            {
                int id=lineage.Pop();
                if(id==ancestor.id)return true;
                if(!visitedKin.Add(id))continue;
                var member=PersonAt(id);
                if(member==null)continue;
                if(member.mother>=0)lineage.Push(member.mother);
                if(member.father>=0)lineage.Push(member.father);
                if(member.Adopted)foreach(int parent in member.adoptiveParents)lineage.Push(parent);
            }
            return false;
        }

        // At most one travelling household each spring. Residents awaiting shelter,
        // a war-damaged town or a healthy population all take precedence.
        internal bool WelcomeFamily()
        {
            if(!IsTown || Day<12 || Day%12!=0 || Data.arrivalsDay==Day || Data.abandoned ||
               Data.works.Count!=0 || !Available((int)Place.Inn))return false;
            int residents=0,children=0;
            foreach(var p in active)
            {
                if(p.army || p.IsCreature || !p.Alive)continue;
                residents++;
                if(p.Child)children++;
                var home=Wallet(p);
                if(home.evacuatedFrom>=0 || home.housing==Housing.Lodging)return false;
            }
            bool small=!KingdomStory;
            if(residents>=(small?9:41) && (children>=(small?1:6) || residents>=(small?15:67)))return false;
            int available=EmptyHouse();
            if(available<0)return false;
            Data.arrivalsDay=Day;
            int jobs=OpenPosts();
            Profession profession=Trades[Choose(Trades.Length)];
            foreach(var role in Essential)
                if(role!=Profession.Merchant && (jobs & 1<<(int)role)!=0 && Available(School(role)))
                {profession=role;break;}
            var race=(Species)Choose(5);
            int age=RandomInt(5,10);
            var arrival=Town.Exit;
            var first=AddResident(HouseholdName(Count),age+RandomInt(20,28),profession,race,false,arrival,0,
                                  RandomInt(247,347),profession==Profession.Guard?Dream.Protect:Dream.Family);
            var second=AddResident(HouseholdName(Count,first),age+RandomInt(19,25),Trades[(Region+Data.arrivingHomes+5)%Trades.Length],(Species)Choose(5),true,
                                   arrival+new Spot(.89f,-.02f),0,0,Dream.Friends,first.id);
            var child=AddResident(HouseholdName(Count,first),age,profession,race,Choose(2)==0,
                                  arrival+new Spot(.33f,.56f),0,0,Dream.Family,first.id);
            first.spouse=first.partnerInLove=second.id;second.spouse=second.partnerInLove=first.id;
            child.father=first.id;child.mother=second.id;child.guardian=child.Infant?second.id:-1;
            Link(first,second,90);Link(child,first,82);Link(child,second,88);
            GeneticTraits(child,first,second);
            if(occupations[(int)Profession.Merchant]<3 && VacantShop()>=0)
            {
                second.shopAmbition=true;second.dream=Dream.Trade;
            }
            if(first.job==Profession.Guard)first.equipped=first.hasSword=true;
            var record=Note(Fact.Move,first,$"{first.name}と{second.name}は、子の{child.name}を連れて東の街道から移り住んだ。",second);
            record.third=child.id;
            child.Remember(first.id,MemoryKind.Childhood,record.id,Now);
            child.Remember(second.id,MemoryKind.Childhood,record.id,Now);
            MoveHouse(first,available,Housing.Rent);
            Go(first,Intent.Rest,first.home,"新しい家を見に行こう。");
            Go(second,Intent.Rest,second.home);
            if(!child.Infant)Go(child,Intent.Rest,child.home,"どんな友だちができるかな。");
            Data.arrivingHomes++;return true;
        }
    }
}
