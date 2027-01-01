using System;
using System.Linq;
using System.Text.Json;
using Lune;
static partial class Program
{
    static void Army()
    {
        var w=new World(Scenario.Kingdom);
        int wolf=World.FirstWolf;
        var pack=w.Data.army;
        Check(w.Count==75 && w.Data.people.Select(p=>p.species).Distinct().Count()==7,"75 including six species plus wildlife");
        foreach(var resident in w.Data.people)
            Check(Town.Walkable(resident.pos) && Town.Walkable(resident.home),"initial position and house "+resident.name+resident.pos+resident.home);
        Check(w.Ruler!=null && w.Ruler.army && w.Ruler.id==World.FirstKing,"one ruler");
        var human=w.PersonAt(14);human.species=Species.Human;
        Check(w.Enlist(human) && human.army && w.Candidates(100).Contains(human.id),"human volunteer");
        Check(!w.Enlist(w.PersonAt(18)) && !w.Enlist(w.PersonAt(9)),"wildlife not recruitable, no enlistment as child");
        var wild=w.PersonAt(27);wild.traits[2]=177;
        var pal=w.PersonAt(wolf);var keeper=w.PersonAt(11);
        Check(!w.Candidates().Contains(wild.id) && w.Candidates(100).Contains(wolf) && pal.raisedBy==11 && !pal.deployed,"only sworn fighters including companion");
        w=new World(Scenario.Kingdom);keeper=w.PersonAt(11);pack=w.Data.army;
        void Send(Person b)
        {
            int before=b.memories.Count;
            Check(b.army && b.raisedBy==keeper.id && b.Recalls(keeper.id,MemoryKind.Companion),"bonded");
            Check(w.AssignBeast(keeper,b,true) && b.deployed && b.memories.Count==before && b.raisedBy==keeper.id,"posted with memories");
            Check(w.AssignBeast(keeper,b,false) && !b.deployed && !w.AssignBeast(keeper,b,false),"rejoin keeper");
        }
        wild=w.PersonAt(27);keeper.pos=wild.pos;
        Check(w.Tame(keeper,wild,Approach.Befriend)||w.Tame(keeper,wild,Approach.Befriend)||w.Tame(keeper,wild,Approach.Befriend),"earn trust");
        Send(wild);
        wild=w.PersonAt(28);keeper.pos=wild.pos;
        Check(w.Tame(keeper,wild,Approach.Capture),"captured beast");
        Send(wild);
        Check(w.Incubate(keeper) && !w.Incubate(keeper),"incubate only once");
        Tick(w,89);Check(pack.eggs==0,"not before incubation time");
        Tick(w,1);Check(pack.eggs==1,"hatch");
        var baby=w.Data.people.Last(p=>p.origin==Approach.Hatch);
        Send(baby);
        // The road and throne share a world clock and random stream. In the
        // opening with the longer dungeon, either finalist can now prevail.
        w=new World(Scenario.Succession);var candidates=w.Candidates();
        Tick(w,117);
        Check(w.Ruler!=null && candidates.Contains(w.Ruler.id) && w.Data.army.crowns==1 && w.Data.army.duels==3 &&
              candidates.All(i=>w.PersonAt(i).Alive),"default succession settles in three nonlethal duels");
        w=new World(Scenario.Succession,2514);var current=w.Candidates();
        Check(current.Count==4&&current[0]==20&&current[1]==wolf && w.Ruler==null,"ranked upper four, favourite and underdog");
        int value1=w.Power(w.PersonAt(20)),value2=w.Power(w.PersonAt(wolf));
        Check(value1>value2,"initially second");
        Tick(w,13);Check(w.Data.army.duel>=0,"real first duel");
        var copy=Clone(w);
        Tick(w,104);Tick(copy,104);
        Check(w.Ruler?.id==wolf && w.Data.army.crowns==1 && w.Data.army.duels==3,"companion beats highest candidate to reign");
        Check(current.All(i=>w.PersonAt(i).Alive)&&w.Ruler.Recalls(11,MemoryKind.Companion),"no death in duel, remembers tamer");
        Check(w.Now> w.Data.journal.Last(e=>e.fact==Fact.Crown).time && JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),"replay across reign");
        Console.WriteLine($"Succession • {value1} vs {value2}, {w.Ruler.name} wins at {w.Data.journal.Last(e=>e.fact==Fact.Crown).time/(double)World.Hz:F2}s. Time, identity and memories preserved");
        var old=w.PersonAt(World.FirstKing);old.pos=Town.At(Place.Church);old.inChapel=true;
        var priest=w.PersonAt(4);priest.pos=old.pos;
        Check(w.Resurrect(old,priest) && w.Ruler.id==wolf,"former sovereign does not undo coronation");
        w=new World(Scenario.Kingdom);
        foreach(var p in w.Data.people)if(p.army && p!=w.Ruler)p.army=false;
        w.Die(w.Ruler,Cause.Combat);
        Check(!w.StartSuccession() && w.Ruler==null,"vacant throne");
        Check(w.Enlist(w.PersonAt(5)) && w.Ruler==w.PersonAt(5),"one candidate by acclamation");
        Console.WriteLine("Kingdom • enrolment, three origins, assignment, top four, vacancy, return of prior ruler passed");
    }
}
