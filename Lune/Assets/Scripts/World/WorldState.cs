using System;
using System.Collections.Generic;

namespace Lune
{
    public enum Scenario { Morning, Errand, LowFunds, SoldOut, Village, Expedition, Kingdom, Succession, Provinces, Continent, Hearth, Chapel, Juggling, Sparring, Council, Hatchling, Legacy }
    public enum Profession { Warrior, Merchant, Mage, Priest, Guard, Tamer, Bard, Smith, Hero }
    public enum Species { Human, Elf, Dwarf, Beastfolk, Demon, Monster, Wildlife }
    public enum Intent { Rest, Tend, SeekSword, Pay, Fit, Meet, Invite, Join, Depart, Travel, Wait, Budget, NoStock, Read, Break, Return, Explore, Manual, Work, Eat, Sleep, Social, Bath, Toilet, Play, Affection, Home, Camp, Battle, Fallen, Dead, Rescue, Guard, Visit, Shop, Forge, Study, Perform, Patrol, Pray, Train, Care, Fetch, Cook, Change, Harvest, Hunt, Revive, Follow, March, Rebuild, Mourn, Duel, Council, Nest, Audience, Mess, Watch, Shelter, Infirm, Nurse, Abroad, Coronation }
    public enum Dream { Adventure, Read, Trade, Protect, Friends, Family, Mastery, Ruler, Roam, DefeatKing }
    public enum Fact { Arrival, Closed, Expensive, Empty, Sale, Gear, Friend, Departure, Crossing, Journey, Return, Meal, Change, Goal, Rest, Work, Word, Clash, Rescue, Loss, Revive, Marriage, Birth, Crown, Raid, Tame, Building, Duty, Aid, Move, Supply, Quest, Skill, Parent, Love, Save, Storm, Adoption, Truce, WorldEvent, Outcome, Coronation }
    public enum Order { Auto, Attack, Defend, Retreat }

    public static class Terms
    {
        public static readonly string[] Jobs={"戦士","店主","魔法使い","神父","城の兵士","テイマー","遊び人","鍛冶屋","勇者"};
        public static readonly string[] Peoples={"人間","エルフ","ドワーフ","獣人","魔族","魔物","動物"};
        public static readonly string[] Goals={"遠くへ冒険に出る","魔導書を読み解く","店を繁盛させる","町を守る","仲間を増やす","家族を支える","腕を磨く","魔王を目指す","遠くの森を巡る","魔王を倒す"};
        public static readonly string[] Seasons={"春","夏","秋","冬"};
        public static readonly string[] Weather={"晴れ","薄曇り","雨","雪"};
        public static string Stamp(long tick)
        {
            long seconds=tick/World.Hz + World.Morning;
            int day=(int)(seconds/900);
            int minute=(int)(seconds%900*1440/900);
            return $"{day/12+1}年 {Seasons[day/3%4]}{day%3+1}日  {minute/60:00}:{minute%60:00}";
        }
    }

    [Serializable] public sealed class Entry
    {
        public int id, who, other,third=-1;
        public long time;
        public Fact fact;
        public EventKind happening;
        public Spot place;
        public string line;
        public int[] participants;
        public bool Includes(int id)=>id>=0 && (who==id || other==id || third==id ||
            participants!=null && Array.IndexOf(participants,id)>=0);
        public Entry With(params int[][] sides)
        {
            var ids=new List<int>(8);
            foreach(var team in sides)
                foreach(int id in team)if(id!=who && id!=other && id!=third && !ids.Contains(id))ids.Add(id);
            if(ids.Count>0)participants=ids.ToArray();
            return this;
        }
    }
    [Serializable] public sealed partial class Purse
    {
        public int id, gold, earned, spent;
        public bool Debit(int amount)
        {
            if(amount<0 || gold<amount)return false;
            gold-=amount; spent+=amount; return true;
        }
        public void Credit(int amount)
        {
            if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            gold+=amount;earned+=amount;
        }
    }
    [Serializable] public sealed partial class Stock
    {
        public int price=80, swords=1, revenue, sales;
    }
    [Serializable] public sealed partial class Person
    {
        public int id, family;
        public string name;
        public Profession job;
        public Species species;
        public Dream dream;
        public Intent act;
        public Spot pos, target;
        public float heading, distance, speed=1.21f;
        public long begun, next, thoughtAt=-10000, startWalking;
        public int partner=-1, visit=-1;
        public bool manual, hasSword, equipped, favorite, moving;
        public string thought="";
        public List<Spot> path=new List<Spot>();
        public int waypoint;
        public bool Reached => waypoint>=path.Count;
        public string JobName => foreigner?(act==Intent.Abroad?"帰国した遠征兵":"ノルド遠征兵"):IsCreature?speciesName:!Adult?"子ども":apprentice?"見習い":Terms.Jobs[(int)job];
        public int[] levels=new int[Terms.Jobs.Length];
        public int Level => levels[(int)job];
        public int age=25;
        public float Stature
        {
            get
            {
                float race=species==Species.Dwarf?.856f:species==Species.Elf?1.035f:1f;
                if(Child)return (.47f+Math.Min(age,18)*.029f)*race;
                return (female?.936f:1f)*race;
            }
        }
        public long born;
        public float hunger, tired, bored, lonely, dirty, bladder, homesick;
        public int food, hp=100, mp=60;
        public bool female;
        public float courage=.55f, thrift=.5f, empathy=.5f;
        public Spot home;
        public Order order;

        public void Face(Spot at)=>FaceDirection(at-pos);
        internal void FaceFromStop(Spot at)=>FaceDirection(at-Stop);
        void FaceDirection(Spot delta)
        {
            if(delta.Length>.001f)heading=(float)(Math.Atan2(delta.x,delta.z)*180/Math.PI);
        }
        public void Think(string line,long now)
        {
            thought=line; thoughtAt=now;
        }
        public bool MoveTo(Spot to,ulong ruins=0)
        {
            target=to;waypoint=0;moving=false;needsStop=true;
            if(!Town.Route(pos,to,path,ruins))return false;
            if(pos.Distance(to)<.005f)waypoint=path.Count;
            return true;
        }
        public void Stay()
        {
            if(!Reached && HasApproach)
            {
                // Interrupt in place and release the old destination immediately.
                approach.Clear();approach.Add(foot);leg=1;anchor=pos;
            }
            target=pos;waypoint=0;path.Clear();moving=false;needsStop=true;
        }
        public void Advance(float dt)
        {
            float left=speed*dt;
            moving=false;
            while(!Reached && left>1e-5f)
            {
                Spot leg=path[waypoint]-pos;
                float len=leg.Length, step=Math.Min(left,len);
                if(len>.0001f)Face(path[waypoint]);
                if(step>=len)pos=path[waypoint++]; else pos+=leg*(step/len);
                moving |= step>.0001f;
                left-=step;distance+=step;
            }
        }
    }
    [Serializable] public sealed partial class State
    {
        public int version=1;
        public Scenario scene;
        public long tick;
        public int eventCount;
        public uint rng=820717;
        public Stock shop=new Stock();
        public List<Person> people=new List<Person>();
        public List<Purse> purses=new List<Purse>();
        public List<Entry> journal=new List<Entry>();
        public int controlled=-1;
        public bool guided; // The player is linked, but only an explicit instruction suspends daily life.
        public bool groupLeft, crossed, atTrail;
        public int journeys;
        public uint Roll()
        {
            uint x=rng;x^=x<<13;x^=x>>17;x^=x<<5;return rng=x;
        }
        public float Random01() => (Roll()>>8)/16777216f;
    }

    public sealed class Playback
    {
        public static readonly int[] Speeds={0,1,2,5,10};
        public double Remainder {get;private set;}
        public int Rate=1;
        public void Reset(double fraction=0){Remainder=fraction;Rate=1;}
        public void Advance(World world,double seconds)
        {
            if(Rate<=0 || seconds<=0)return;
            Remainder+=seconds*Rate*World.Hz;
            long ticks=(long)Math.Floor(Remainder+1e-8);
            Remainder-=ticks;
            for(long n=0;n<ticks;n++)world.Step();
        }
    }
}
