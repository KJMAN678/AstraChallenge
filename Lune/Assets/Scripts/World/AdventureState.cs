using System;
using System.Collections.Generic;

namespace Lune
{
    public enum Mission { Woods, Dungeon, Castle, Raid, Rescue, Patrol, Incursion }
    public enum Journey { Assemble, Going, Rest, Engage, Returning, Complete, Lost }
    public enum FieldNeed { PressOn, Eat, Camp, Return }
    public enum Cause { None, Combat, Age, Quake, Storm, Plague }
    public enum AttackKind { Cut, Ember, Frost, Heal, Claw, Crush, Guard }
    [Serializable] public sealed partial class Company
    {
        public int id,leader,waypoint,returned,spoils;
        public List<int> roster=new List<int>();
        public Mission mission;
        public Descent depth;
        public Journey stage;
        public long started,due,wake;
        public bool retreat,alarm;
        public int site=-1;
    }
    [Serializable] public sealed partial class Encounter
    {
        public int id,victor=-1;
        public int[] left,right;
        public bool ended,duel;
        public Spot at;
        public long started,endedAt;
        public int rounds;
    }
    public sealed partial class Person
    {
        public int party=-1,battle=-1,enemy=-1,castingAt=-1,lastHurtBy=-1;
        public AttackKind technique;
        public long readyAt,windup,resolveAt,hitAt=-100000,fallenAt,diedAt,rescueAfter,nextRoam;
        public bool escaped,inChapel,wild,beast,guarding;
        public int carrier=-1,rescuing=-1,raisedBy=-1;
        public Cause cause;
        public string speciesName="";
        public bool CanFight=>hp>0&&Alive&&act!=Intent.Fallen;
    }
    public sealed partial class State
    {
        public List<Company> companies=new List<Company>();
        public List<Encounter> encounters=new List<Encounter>();
        public int victories,defeats,revivals,rescued,returns;
        public int chestDay;
        public long chestAt;
    }
}
