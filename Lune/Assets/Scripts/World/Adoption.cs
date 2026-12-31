using System;

namespace Lune
{
    public sealed partial class Person
    {
        // Biological parents remain the source for inherited traits.
        public int[] adoptiveParents=Array.Empty<int>();
        public bool Adopted=>adoptiveParents?.Length>0;
        public bool AdoptedBy(int parent)=>Adopted && Array.IndexOf(adoptiveParents,parent)>=0;
        public bool ChildOf(int parent)=>parent>=0 && (mother==parent || father==parent || AdoptedBy(parent));
    }

    public sealed partial class World
    {
        // An alternate opening, with the two birthdays already close together.
        // After the opening, normal aging and the same rules as every town apply.
        void LegacyOpening(Person king,Person spouse)
        {
            var throne=CastlePlan.Royal.throne;
            king.age=79;king.longevity=80;king.nextBirthday=Hz*32;king.favorite=true;
            spouse.age=71;spouse.longevity=87;
            king.pos=throne;spouse.pos=throne+new Spot(-1.38f,-.4f);
            SetAct(king,Intent.Rest,22,"王家の行く末を託そう。");
            SetAct(spouse,Intent.Rest,22);
            king.Face(CastlePlan.Royal.gate);spouse.Face(throne+new Spot(0,-1.74f));
            Note(Fact.Duty,king,"王家の血を引く最後の一人、エドガルは謁見の間で客を待っている。",spouse);
        }
        bool NeedsHeir(Person king)
        {
            if(king==null || !king.Alive || !king.Adult || king.army)return false;
            // Give young rulers time to start a family. Only an aging monarch
            // or one in the last few years of life seeks a ward.
            if(king.age<45 && king.longevity-king.age>6)return false;
            // Even a newborn counts. Check the full register before committing.
            // A revival earlier in this tick may not have refreshed "active" yet.
            foreach(var p in active)
                if(p!=king && p.royal && !p.army && p.Alive)return false;
            foreach(var p in Data.people)
                if(p!=king && p.royal && !p.army && (p.Alive || CanReturn(p)))return false;
            return true;
        }
        Person Ward(Person king,int maxAge)
        {
            bool Lost(int id)
            {
                var parent=PersonAt(id);
                return parent==null || !parent.Alive && !CanReturn(parent);
            }
            Person choice=null;
            int best=int.MinValue;
            foreach(var p in active)
            {
                if(!p.Child || !p.Alive || p.age>maxAge || p.manual || p.royal || p.army || p.Adopted ||
                   p.party>=0 || p.battle>=0 || p.mother<0 && p.father<0 ||
                   !Lost(p.mother) || !Lost(p.father))continue;
                // Leave siblings together. A household with a surviving guardian
                // continues looking after its children.
                if(p.family!=king.family && active.Exists(q=>q!=p && q.Alive && q.family==p.family))continue;
                int score=king.Regard(p.id)+p.Regard(king.id);
                if(choice==null || score>best){choice=p;best=score;}
            }
            return choice;
        }
        void WelcomeHeir(Person king)
        {
            if(!NeedsHeir(king))return;
            var spouse=PersonAt(king.spouse);
            if(spouse==null || !spouse.Alive || !spouse.Adult || spouse.army || spouse.spouse!=king.id)spouse=null;
            bool opening=Data.scene==Scenario.Legacy && Now<=Hz && king.id==Court.founder;
            int oldest=Math.Min(17,Math.Max(0,Math.Min(king.age,spouse?.age??king.age)-18));
            var child=Ward(king,oldest);
            bool fromTown=child!=null;
            if(!fromTown)
            {
                // The orphan arriving through the gate has their own identity,
                // appearance and gifts. No fictitious biological connection is added.
                var arrival=opening?CastlePlan.Royal.throne+new Spot(.42f,-3.38f):
                    Available((int)Place.Castle)?CastlePlan.Royal.gate:Town.At(Place.Inn);
                child=AddResident(opening?"ノエル":HouseholdName(Count),opening?oldest:Math.Min(12,oldest),
                    king.job,Species.Human,Choose(2)==0,arrival,0,0,Dream.Family,king.id);
                child.apprentice=true;
                if(opening){child.nextBirthday=59*Hz;child.favorite=true;}
            }
            else JoinHome(child,king);
            child.adoptiveParents=spouse==null?new[]{king.id}:new[]{king.id,spouse.id};
            child.royal=true;child.guardian=child.Infant?king.id:-1;child.nursery=false;
            if(Available((int)Place.Castle))MoveToCourt(king);
            else child.home=king.home;
            string origin=fromTown?"町の":"街道から来た";
            var entry=Note(Fact.Adoption,king,$"国王{king.name}は{origin}{child.name}を養子に迎えた。",child);
            entry.third=spouse?.id??-1;
            entry.place=king.pos;
            foreach(int id in child.adoptiveParents)
            {
                var parent=PersonAt(id);
                Link(child,parent,Math.Max(82,Math.Max(parent.Regard(child.id),child.Regard(id))));
                parent.Remember(child.id,MemoryKind.Parent,entry.id,Now);
                child.Remember(parent.id,MemoryKind.Childhood,entry.id,Now);
            }
            king.Think("今日から、ここが君の家だ。",Now);
            NoLongerBusy(child);
            if(opening && InviteAtCourt(king,child,Intent.Audience))
            {
                king.Think("こちらへ、ノエル。",Now);
                child.Think("お招きに感謝します。",Now);
                return;
            }
            if(child.Infant)SetAct(child,Intent.Care,1);
            else
            {
                var goal=Available((int)Place.Castle)?CastlePlan.Royal.Guest:child.home;
                TravelTo(child,Intent.Rest,goal,"ここで暮らすんだね。");
            }
        }
    }
}
