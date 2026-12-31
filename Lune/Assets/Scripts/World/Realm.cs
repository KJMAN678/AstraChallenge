using System;
using System.Collections.Generic;

namespace Lune
{
    [Serializable] public sealed partial class Host
    {
        public int ruler=-1, predecessor=-1, crowns, duels, supplies=40, attacks, victories, eggs, training;
        public long nextChallenge, nextCouncil=World.Hz*87, occupiedUntil, nextDuel, nextTraining=World.Hz*37;
        public int duel=-1;
        public List<int> contenders=new List<int>();
        public List<int> winners=new List<int>();
        public string verdict="";
    }
    public sealed partial class State
    {
        public Host army=new Host();
    }
    public sealed partial class World
    {
        // Every story has one capital. Only the larger settings start with the
        // extra town households. Keep this distinction for pre-court saves too.
        bool LargeTown=>(Data.scene>=Scenario.Kingdom && Data.scene<=Scenario.Continent) || Data.scene==Scenario.Chapel ||
            Data.scene==Scenario.Council || Data.scene==Scenario.Hatchling || Data.scene==Scenario.Legacy;
        public bool IsRealm=>Region==0;
        public Person Ruler=>PersonAt(Data.army.ruler);
        public const int FirstKing=19, FirstWolf=25;
        internal const string SilverWolf="銀嵐";
        static readonly int[] InitialHomes={19,26,27,28,29,30,31,32,33,34,35};
        static readonly Profession[] Trades={Profession.Priest,Profession.Smith,Profession.Warrior,Profession.Guard,
            Profession.Mage,Profession.Bard,Profession.Smith,Profession.Mage,Profession.Warrior,Profession.Guard,Profession.Bard};
        void SetGarrison(Person p)
        {
            if(p.IsCreature){p.home=Town.Pens;return;}
            var fund=Wallet(p);
            foreach(var other in Data.people)
                if(other!=p && other.family==p.family && other.Alive && !other.army)return;
            fund.house=-1;fund.housing=Housing.Own;
            p.home=Town.Nearest(Town.Den+new Spot(-.98f+(p.id%5)*.57f,(p.id%3)*.42f));
        }
        Person Veteran(string name,Species species,Profession job,int age,bool female,Spot post,Dream goal,int level)
        {
            var p=AddResident(name,age,job,species,female,post,0,104,goal);
            p.levels[(int)job]=level;Learn(p);
            p.army=true;SetGarrison(p);
            p.hasSword=p.equipped=job==Profession.Warrior || job==Profession.Guard;
            p.food=2;
            return p;
        }
        void StaffSmallCourt()
        {
            var castle=CastlePlan.Royal;
            // Match the capital's depth of defence. With a four-person field
            // party there is still a fifth guard (including the captain) at home.
            void Post(string name,int age,Species race,bool female,Spot mark,int home,Dream goal)
            {
                if(FreeFloor(home)<0)home=Math.Max(0,EmptyHouse());
                var guard=AddResident(name,age,Profession.Guard,race,female,mark,home,91,goal);
                guard.hasSword=guard.equipped=true;
            }
            if(MarketStory)
            {
                // A fallen guard can still be carried to the church, even in
                // the shop stories which previously only had three residents.
                AddPriest(Town.At(Place.Church));
                Post("カトリナ",27,Species.Human,true,castle.training,8,Dream.Protect);
                Post("アラン",28,Species.Beastfolk,false,castle.gate+new Spot(.56f,1.27f),22,Dream.Family);
            }
            Post("ベルナール",32,Species.Dwarf,false,castle.Bed(2),31,Dream.Protect);
            Post("イングリット",30,Species.Elf,true,castle.Seat(3),26,Dream.Mastery);
        }
        void SeedKingdom(bool restoring=false)
        {
            if(!LargeTown)StaffSmallCourt();
            var guardOnDuty=active.Find(Soldier);
            var dario=active.Find(IsKeeper);
            var paddock=Town.Pens+new Spot(-.97f,-.23f);
            if(dario==null)
                dario=Veteran(MarketStory?"ダリオ":"オルガ",Species.Demon,Profession.Tamer,26,false,paddock,Dream.Mastery,5);
            else if(!restoring)
            {
                dario.pos=paddock;dario.Stay();SetGarrison(dario);
            }
            var king=Veteran("ザフィール",Species.Demon,Profession.Warrior,55,false,Town.Citadel,Dream.Protect,8);
            king.courage=.89f;king.empathy=.37f;king.traits[0]=king.hp=154;king.hasArmour=true;
            king.traits[2]=14;king.traits[3]=12;king.diligence=.78f;
            Data.army.ruler=king.id;
            var v=Veteran("セネカ",Species.Demon,Profession.Mage,39,true,Town.Arena+new Spot(1.4f,1.23f),Dream.Ruler,6);
            Veteran("ガスパル",Species.Dwarf,Profession.Warrior,29,false,Town.Pens+new Spot(1.2f,.16f),Dream.Mastery,5);
            var cleric=Veteran("ラミア",Species.Demon,Profession.Priest,41,true,Town.Den,Dream.Family,4);
            var keeper=Veteran("ネイ",Species.Demon,Profession.Tamer,20,true,Town.Pens+new Spot(.1f,.89f),Dream.Friends,5);
            var volunteer=Veteran("オルフ",Species.Human,Profession.Guard,24,false,Town.Arena+new Spot(-2,.11f),Dream.Ruler,5);
            Link(king,v,74);Link(dario,cleric,81);Link(volunteer,v,66);
            var wolf=SpawnBeast(SilverWolf,Town.Pens+new Spot(-2,.25f),9,true);
            wolf.traits[0]=wolf.hp=101;wolf.traits[2]=16;
            var shadow=SpawnBeast("宵闇",Town.Den+new Spot(-.67f,.42f),5,true);
            TameInitially(dario,wolf);TameInitially(keeper,shadow);
            SpawnBeast("緋色",new Spot(43.21f,-5.92f),3,true);
            SpawnBeast("白夜",new Spot(42.26f,-2.76f),2,true);
            if(LargeTown)SeedHouses();
            FoundCourts(guardOnDuty,keeper,shadow,restoring);
            Note(Fact.Duty,king,$"{king.name}が黒曜城から領地を治めている。",v);
            if(Data.scene==Scenario.Succession)
            {
                // The mage ranks higher. The wolf is tougher in a close duel. Neither result is scripted.
                wolf.traits[0]=wolf.hp=159;wolf.traits[2]=23;wolf.traits[3]=15;wolf.traits[4]=18;
                wolf.traits[6]=17;wolf.traits[9]=14;wolf.favorite=true;wolf.dream=Dream.Ruler;
                v.levels[(int)v.job]=13;v.traits[0]=v.hp=103;v.traits[2]=13;v.traits[3]=11;
                v.traits[4]=11;v.traits[5]=24;v.favorite=true;
                Die(king,Cause.Combat);
            }
        }
        void SeedHouses()
        {
            for(int i=0;i<InitialHomes.Length;i++)
            {
                // Two four-person households make room for the crown, captain and habitats.
                if(IsRealm && (i==7 || i==8))continue;
                int site=InitialHomes[i];
                int age=RandomInt(36,51);
                Species race=(Species)(i%4);
                var door=Town.Door(site);
                var dad=AddResident(NameFor(Count),age,Trades[i],race,false,door,site,155+Choose(182),Dream.Mastery);
                var mum=AddResident(NameFor(Count),age-3,Trades[(i+3)%Trades.Length],i%3==0?Species.Human:race,true,
                    door+new Spot(1.05f,-.39f),site,0,Dream.Family,dad.id);
                if(i==0||i==3||i==10)
                {
                    var trader=i==3?dad:mum;
                    trader.job=trader.aspiring=Profession.Merchant;trader.levels[(int)trader.job]=6;
                    trader.completedTraining|=1<<(int)trader.job;Learn(trader);trader.dream=Dream.Trade;
                    OpenShop(trader,i==0?4:i==3?8:9);
                }
                dad.spouse=dad.partnerInLove=mum.id;mum.spouse=mum.partnerInLove=dad.id;
                Link(dad,mum,84+Choose(12));
                var actives=new List<Person>{dad,mum};
                for(int k=0;k<(i<2?3:2);k++)
                {
                    bool grown=k==0 && age>=41;
                    int years=grown?RandomInt(18,age-22):k==0?RandomInt(13,16):k==1?RandomInt(7,11):4;
                    Profession work=(i+k)%2==0?dad.job:mum.job;
                    if(work==Profession.Merchant && grown)work=Profession.Mage;
                    Dream wish=grown && work==Profession.Warrior?Dream.Adventure:Dream.Friends;
                    var child=AddResident(NameFor(Count),years,work,race,(i+k)%2==0,door+new Spot(-.85f+k*.87f,-.91f),
                        site,0,wish,dad.id);
                    child.mother=mum.id;child.father=dad.id;
                    GeneticTraits(child,mum,dad);
                    Link(dad,child,75+Choose(16));Link(mum,child,74+Choose(18));
                    if(child.Infant)child.guardian=mum.id;
                    actives.Add(child);
                }
                foreach(var p in actives)
                {
                    if(p.job==Profession.Warrior && p.Adult)
                    {
                        p.dream=Dream.Adventure;p.nextTrip=Hz*RandomInt(138,496);p.food=2;
                    }
                    if(p.job==Profession.Guard && p.Adult)p.equipped=p.hasSword=true;
                    if(p.CanWork)p.nextWork=Hz*RandomInt(0,109);
                }
            }
        }
        partial void TameInitially(Person tamer,Person beast);
    }
}
