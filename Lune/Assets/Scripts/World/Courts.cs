using System;
using System.Collections.Generic;

namespace Lune
{
    public enum BeastKind { Wolf, Dragon, Wing, Hearth }
    public enum Posting { Free, Defend }
    // A missing field in an older save deserializes to zero.
    public enum AttackPolicy { StoryDefault, Off, On }
    public sealed partial class Person
    {
        // A title is independent of one's occupation. Lineage is inherited through either parent.
        public bool royal;
        public BeastKind form;
        public int commandMerit, civilMerit, dutyStation=-1;
        public Posting posting;
        public long relievedAt, invitedAfter;
    }
    [Serializable] public sealed class Briefing
    {
        public AttackPolicy attacks;
        public int chair=-1, speaker=-1, pupil=-1;
        public long called=-1, seated=-1, next, instructedUntil, marchAfter;
        public int beat, meetings, victories, setbacks, military=50, militiaMeals, reliefMeals;
        public int protectedStores;
        public string report="", decision="", reason="";
        public bool Active=>called>=0;
        internal Briefing Copy()=>(Briefing)MemberwiseClone();
    }
    [Serializable] public sealed class Court
    {
        public bool founded;
        public int king=-1, captain=-1, founder=-1, sovereigns, dragon=-1, keeper=-1, hatchling=-1;
        public long crack=-1, nextEgg, royalInvitation, blackInvitation;
        public long nextTruce;
        public int refusals;
        public int stores=48;
        public Coronation ceremony;
        public Briefing royal=new Briefing(), black=new Briefing();
        internal Court CopyForSave()
        {
            var copy=(Court)MemberwiseClone();
            copy.ceremony=ceremony?.Copy();
            copy.royal=royal.Copy();copy.black=black.Copy();
            return copy;
        }
    }
    public sealed partial class State
    {
        public Court court=new Court();
    }
    public sealed partial class World
    {
        public Court Court=>Data.court;
        public Person King=>IsRealm && PersonAt(Court.king)?.Alive==true?PersonAt(Court.king):null;
        public Person Captain=>IsRealm?PersonAt(Court.captain):null;
        public bool Interregnum=>IsRealm && King==null;
        public bool Regency=>Interregnum && CanReturn(PersonAt(Court.king));
        public bool AtPalace(Person p)=>IsRealm && p!=null && !p.army && !p.IsCreature &&
            Available((int)Place.Castle) && (p==King || Wallet(p).house==(int)Place.Castle);
        public bool Soldier(Person p)=>p!=null && p.Alive && p.CanWork && p.job==Profession.Guard &&
            !p.army && p!=King;
        public bool RoyalFamily(Person p)
        {
            if(p==null)return false;
            if(p.royal || PersonAt(p.spouse)?.royal==true)return true;
            if(!IsRealm)return false;
            // Remarriage and the end of mourning do not terminate parenthood.
            foreach(var heir in active)
                if(heir.royal && heir.Alive && heir.ChildOf(p.id))return true;
            return false;
        }
        public string Title(Person p)
        {
            if(!IsRealm || p==null)return "";
            if(p==King)return "国王";
            if(p==Ruler)return "魔王";
            if(p==Captain)return "近衛隊長";
            if(King?.spouse==p.id)return "王配";
            if(p.royal)return "王族";
            if(Interregnum && p.Alive && !p.army && p.Adult && RoyalFamily(p) && Regent()==p)return "王家の代表";
            return "";
        }
        void RestoreCourts()
        {
            // Unity may deserialize missing fields as zero rather than their C# initializers.
            if(Data.court?.founded!=true)
            {
                Data.court=new Court();
                foreach(var p in Data.people){p.gathering=-1;p.dutyStation=-1;}
            }
            if(!IsRealm)return;
            if(!Court.founded)
            {
                // The old hilltops were scenery. Keep every resident and ID.
                RepairBlockedRoutes();
                // The larger worlds already had an army before castle interiors
                // existed. Respect an empty throne and any succession in progress.
                if(LargeTown)FoundCourts(active.Find(Soldier),null,null,true);
                else SeedKingdom(true);
                Data.stopsAssigned=false;
            }
            bool Id(int id)=>id==-1 || (uint)id<(uint)Count;
            bool Valid(Briefing b)=>b!=null && (uint)b.attacks<=(uint)AttackPolicy.On && Id(b.chair) && Id(b.speaker) && Id(b.pupil) &&
                b.military>=0 && b.military<=100 && b.protectedStores>=0 && b.seated<=Now &&
                b.called<=Now && (b.called<0 || b.chair>=0 && b.speaker>=0);
            if(!ValidCeremony() || !Id(Court.king)|| !Id(Court.captain)|| !Id(Court.founder)||!Id(Court.dragon)||!Id(Court.keeper)||
               !Id(Court.hatchling) || Court.stores<0 || !Valid(Court.royal) || !Valid(Court.black) ||
               Court.nextTruce<0 || (uint)Court.refusals>12 || TrucePending!=(Court.refusals>0) ||
               TrucePending && (Court.nextTruce<=Now || Court.nextTruce-Now>TruceInterval || AutoAttack(true)==AutoAttack(false)))
                throw new ArgumentException("城の記録が不正です");
            foreach(var p in Data.people)
                if(!Id(p.gathering) || (uint)p.form>(uint)BeastKind.Hearth || (uint)p.posting>(uint)Posting.Defend ||
                   p.commandMerit<0 || p.civilMerit<0)throw new ArgumentException("城の役目が不正です");
        }
        void FoundCourts(Person guard,Person keeper,Person wolf,bool restoring)
        {
            var area=CastlePlan.Royal;
            var s=Court;
            s.founded=true;
            var king=AddResident("エドガル",43,Profession.Warrior,Species.Human,false,area.Chair,0,486,Dream.Protect);
            s.founder=s.king=king.id;s.sovereigns=1;
            king.royal=true;king.empathy=.80f;king.courage=.62f;
            // Leave the one sword in the four shop openings to Leon and Lila.
            if(MarketStory)king.hasSword=king.equipped=true;
            king.levels[(int)king.job]=7;king.nextTrip=Now+YearTicks;
            var spouse=AddResident("リゼット",38,Profession.Mage,Species.Human,true,area.quarters+new Spot(-.66f,-.5f),0,0,Dream.Family,king.id);
            king.spouse=king.partnerInLove=spouse.id;spouse.spouse=spouse.partnerInLove=king.id;
            Link(king,spouse,93);
            Person elder=null;
            if(!restoring && Data.scene==Scenario.Legacy)LegacyOpening(king,spouse);
            else
            {
                elder=AddResident("アリシア",15,Profession.Guard,Species.Human,true,area.Guest,0,0,Dream.Protect,king.id);
                var little=AddResident("ルイ",3,Profession.Mage,Species.Human,false,area.quarters+new Spot(.47f,-.68f),0,0,Dream.Family,king.id);
                foreach(var child in new[]{elder,little})
                {
                    child.father=king.id;child.mother=spouse.id;child.royal=true;child.apprentice=true;
                    GeneticTraits(child,spouse,king);Link(child,spouse,92);Link(child,king,88);
                }
                Link(elder,little,78);little.guardian=spouse.id;spouse.Face(little.pos);little.Face(spouse.pos);
            }
            if(Available((int)Place.Castle))MoveToCourt(king);
            var captain=AddResident("ヴァルター",46,Profession.Guard,Species.Human,false,area.Speaker,0,124,Dream.Protect);
            s.captain=captain.id;captain.levels[(int)captain.job]=8;captain.diligence=.9f;
            captain.equipped=captain.hasSword=true;
            Link(captain,king,82);if(elder!=null)Link(captain,elder,45);
            if(guard!=null)Link(king,guard,62);
            Person ResidentBeast(string name,string kind,BeastKind form,Spot pos,int level)
            {
                var b=SpawnBeast(name,pos,level,true);
                b.form=form;b.speciesName=kind;b.wild=false;b.army=b.deployed=true;
                return b;
            }
            var dragon=ResidentBeast("琥珀","琥珀竜",BeastKind.Dragon,CastlePlan.Lair,4);
            s.dragon=dragon.id;dragon.female=true;dragon.age=12;dragon.Face(CastlePlan.Nest);
            ResidentBeast("夜凪","月羽鳥",BeastKind.Wing,CastlePlan.Perch,2);
            var cook=ResidentBeast("クルミ","かまど鬼",BeastKind.Hearth,CastlePlan.Black.Seat(1),2);
            cook.Face(CastlePlan.Black.dining);
            DivideFood(false,50);DivideFood(true,80);
            s.royal.next=Now+Hz*36;s.royalInvitation=Now+Hz*25;s.blackInvitation=Now+Hz*15;
            s.nextEgg=Now+Hz*48;
            if(keeper!=null)
            {
                var lord=Ruler;
                lord.pos=CastlePlan.Black.throne;lord.Stay();lord.Face(CastlePlan.Black.gate);
                Link(keeper,dragon,86);Link(lord,dragon,67);
                wolf.pos=CastlePlan.Kennel;wolf.Stay();
                keeper.pos=KeeperMark;keeper.Stay();keeper.Face(CastlePlan.Nest);
            }
            if(!restoring)
            {
                if(guard!=null){guard.pos=area.training;guard.Stay();}
                if(Data.scene==Scenario.Council)CallCouncil(false);
                if(Data.scene==Scenario.Hatchling)PrepareNest(true);
            }
            if(elder!=null)Note(Fact.Duty,king,$"{king.name}と{spouse.name}は、二人の子とリュネ城で暮らしている。",spouse).third=elder.id;
        }
        void MoveToCourt(Person king)
        {
            var funds=Wallet(king);
            funds.house=(int)Place.Castle;funds.housing=Housing.Own;funds.upstairs=false;funds.evacuatedFrom=-1;
            int bed=0;
            void SetBed(Person member)
            {
                if(member==null || member.family!=king.family || !member.Alive || member.army)return;
                member.home=CastlePlan.Royal.FamilyBed(bed++);
            }
            SetBed(king);SetBed(PersonAt(king.spouse));
            foreach(var member in Data.people)
                if(member!=king && member.id!=king.spouse && member.Child)SetBed(member);
            foreach(var member in Data.people)
                if(member!=king && member.id!=king.spouse && !member.Child)SetBed(member);
        }
    }
}
