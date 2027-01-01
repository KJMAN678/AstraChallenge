using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Art;
using Lune.Play;
using static Lune.Art.Draw;

static partial class Program
{
    // Exercise every region, independent of frame rate and the selected camera.
    // Count a pair once on entering the threshold, not once per tick.
    static int CheckStopSpacing(string[] args)
    {
        int seconds=args.Length>1?int.Parse(args[1]):10800;
        if(seconds<=0)throw new ArgumentOutOfRangeException(nameof(seconds));
        IEnumerable<Scenario> modes=args.Length>2?args.Skip(2).Select(s=>Enum.Parse<Scenario>(s)):
            new[]{Scenario.Village,Scenario.Kingdom,Scenario.Continent};
        int failures=0;
        foreach(var scene in modes)
        {
            var world=new World(scene);
            var people=new List<Person>();
            var prev=new HashSet<(int,int,int)>();
            var now=new HashSet<(int,int,int)>();
            long count=0;
            int close=0,plaza=0;
            float minimum=10000;
            for(long i=0;i<(long)seconds*World.Hz;i++)
            {
                world.Step();now.Clear();
                foreach(var town in world.Towns)
                {
                    people.Clear();
                    foreach(var p in town.Living)
                    {
                        if(!p.Alive || (p.IsCreature?!p.army:p.age<3) || p.inside>=0 || p.battle>=0 || p.act==Intent.Fallen ||
                            p.Walking || !p.Reached && (!p.HasApproach || p.leg<p.approach.Count))continue;
                        Spot at=p.Ground;
                        count++;
                        foreach(var other in people)
                        {
                            var d=other.Ground-at;
                            float d2=d.x*d.x+d.z*d.z;
                            if(d2<minimum)minimum=d2;
                            if(d2>=.7f*.7f)continue;
                            var key=(town.Region,p.id,other.id);
                            now.Add(key);
                            if(prev.Contains(key))continue;
                            if(++close<=3)Console.Error.WriteLine($"{town.RegionName} tick={town.Now}, {p.name} {at} / {other.name} {other.Ground}");
                            if(at.Distance(Town.Fountain)<4.93f && other.Ground.Distance(Town.Fountain)<4.93f)plaza++;
                        }
                        people.Add(p);
                    }
                }
                var tmp=prev;prev=now;now=tmp;
            }
            Console.WriteLine($"LUNE_STOPS scene={scene} towns={world.Towns.Count} ticks={world.Now} samples={count} min_m={Math.Sqrt(minimum):F4} under_70cm={close} plaza={plaza}");
            failures+=close;
        }
        return failures==0?0:1;
    }

    static void CrowdedStops()
    {
        foreach(var place in new[]{Town.Seats[2],Town.Seats[1],Town.Seat,Town.Inn,Town.Customer,
                                     Town.Training,Town.Start,Town.At(Place.Church),new Spot(7.5f,1.45f)})
        {
            var w=new World(Scenario.Kingdom);
            w.Data.living=true;
            foreach(var p in w.Living)
            {
                p.ClearApproach();p.pos=place;p.onDuty=false;w.SetAct(p,Intent.Rest,40);
                p.approach=null; // collection absent in old archives
            }
            w.Data.stopsAssigned=false;
            var restored=Clone(w);
            var people=restored.Living.Where(p=>p.age>=3 && !p.IsCreature).ToArray();
            Check(people.Length>=60 && people.All(p=>Town.Walkable(p.Ground) &&
                people.All(q=>p==q || p.Ground.Distance(q.Ground)>=.75f)),"overflow at "+place);
        }
    }

    static void SpecialStops()
    {
        // The patrol now starts in the castle yard. Give it the same destination
        // explicitly so the bridge conflict doesn't depend on the castle's daily routine.
        var w=new World(Scenario.Continent,420051);
        var guard=w.PersonAt(5);
        guard.ClearApproach();guard.pos=new Spot(4.21f,.63f);guard.Stay();
        Check(w.Go(guard,Intent.Patrol,Town.Exit),"a patrol approaches the bridge");
        guard.next=35*World.Hz;
        Tick(w,27.45);
        Check(guard.act==Intent.Patrol && guard.pos.Distance(Town.Exit)<.01f &&
            w.Hero.pos.Distance(Town.Exit)<.01f && w.Hero.Ground.Distance(guard.Ground)>.75f,
            "two simultaneous stops at the bridge exit");
        // Stage the two conflicts directly. The timing of later jobs changes
        // with the length of an expedition and the order of encounters.
        var town=w.Towns[5];
        var fighter=town.PersonAt(68);
        var mark=Town.Mark(1,fighter.Stature);
        Check(fighter.Stature<.85f && fighter.job==Profession.Warrior,"short warrior at this seed");
        town.Hero.ClearApproach();town.Hero.pos=mark;town.SetAct(town.Hero,Intent.Rest,20);
        fighter.ClearApproach();fighter.pos=Town.Nearest(mark+new Spot(.82f,-1.13f));
        fighter.plan=Intent.Train;fighter.targetPlace=-1;
        Check(town.Go(fighter,Intent.Travel,mark),"approach the occupied station");
        Tick(w,4);
        Check(Town.Practising(fighter)==1 && fighter.Ground.Distance(mark)<.01f &&
              fighter.Ground.Distance(town.Hero.Ground)>.75f,
            "a short warrior can reach the dummy without sharing another person's stop");
        w=new World(Scenario.Continent,2514);
        town=w.Towns[8];
        var cook=town.PersonAt(3);
        town.Hero.ClearApproach();town.Hero.pos=cook.home;town.SetAct(town.Hero,Intent.Rest,30);
        town.Wallet(cook).pantry=1;
        cook.plan=Intent.Cook;cook.targetPlace=4;
        Check(town.Go(cook,Intent.Travel,cook.home),"cook goes home to an occupied doorway");
        for(int i=0;i<30*World.Hz && cook.Ground.Distance(cook.target)>cook.speed/World.Hz;i++)w.Step();
        Check(cook.Walking && cook.Ground.Distance(cook.target)>.01f && cook.Ground.Distance(cook.target)<.1f,
            "the last step must not stop early at a shared doorway");
        w.Step();
        Check(cook.inside==4 && cook.act==Intent.Cook,"the cook steps indoors on time");
    }

    static void StandingChecks()
    {
        // Same two landmarks as the square in the recording. All four people
        // still have their own actions, original deadlines and interaction points.
        var w=new World(Scenario.Village);
        w.Data.living=true;
        void PlaceActor(Person p,Spot at,Intent act)
        {
            p.ClearApproach();p.pos=at;p.onDuty=false;
            w.SetAct(p,act,120);
        }
        foreach(var p in w.Living)PlaceActor(p,p.home,Intent.Rest);
        var bard=w.PersonAt(6);var visitor=w.PersonAt(10);
        var reader=w.Mage;var guest=w.PersonAt(12);
        var behind=Town.Seats[2];
        PlaceActor(bard,behind,Intent.Play);
        PlaceActor(reader,Town.Seat,Intent.Read);
        PlaceActor(visitor,new Spot(4.82f,1.52f),Intent.Rest);
        PlaceActor(guest,new Spot(1.93f,-3.23f),Intent.Rest);
        w.Step();
        var before=bard.Ground;long until=bard.next;
        void Approach(Person p,Spot goal,Intent act)
        {
            p.plan=act;
            Check(w.Go(p,Intent.Travel,goal) && p.target.Distance(goal)<.001f,"keep original activity destination");
        }
        uint rng=w.Data.rng;
        Approach(visitor,behind,Intent.Play);
        Approach(guest,Town.Seat,Intent.Read);
        Check(w.Data.rng==rng && visitor.Stop.Distance(behind)>.8f && guest.Stop.Distance(Town.Seat)>.8f,
            "reserve a free place before arrival without a random roll");
        var a=visitor.Stop;var b=guest.Stop;
        var copy=Clone(w);
        var fast=new Playback{Rate=10};fast.Advance(copy,.7);
        var lastV=visitor.Ground;var lastG=guest.Ground;
        bool smooth=true;
        for(int i=0;i<7*World.Hz;i++)
        {
            w.Step();
            smooth&=visitor.Ground.Distance(lastV)<=1.36f*visitor.speed/World.Hz+.001f &&
                guest.Ground.Distance(lastG)<=1.36f*guest.speed/World.Hz+.001f &&
                Town.Walkable(visitor.Ground) && Town.Walkable(guest.Ground) &&
                bard.Ground.Distance(before)<.0001f && reader.Ground.Distance(Town.Seat)<.0001f;
            lastV=visitor.Ground;lastG=guest.Ground;
        }
        Check(smooth && bard.next==until && visitor.Ground.Distance(a)<.001f && guest.Ground.Distance(b)<.001f,
            "walk to the assigned place, keep the first two stationary");
        Check(visitor.act==Intent.Play && guest.act==Intent.Read && !visitor.Walking && !guest.Walking,
            "both activities start");
        Check(JsonSerializer.Serialize(w.Data,Json)==JsonSerializer.Serialize(copy.Data,Json),
            "same foot placement at tenfold speed and after reload");
        var seated=new Walker(reader);var standing=new Walker(guest);
        seated.Pose(w,2);standing.Pose(w,2);
        Check(standing.Hip.Y>seated.Hip.Y+.2f &&
            new[]{seated,standing}.All(actor=>actor.pieces.Any(part=>part.visible && part.mesh.label=="Book")),
            "one seated and one standing, two books");
        var game=new Game(Scenario.Village);game.SetWorld(w);
        game.Camera.focus=P(2.06f,.95f,1.41f);game.Camera.height=5.5f;
        void Frame(double time=0)=>game.Frame(time,1280,720);
        game.Input(5,0,0,0,32);Frame(2);
        Check(w.Now==copy.Now && guest.Ground.Distance(b)<.001f,"still while paused");
        foreach(var p in new[]{reader,guest,bard,visitor})
        {
            var pt=game.Position(p);
            game.Input(1,pt.X,pt.Y,0,0);game.Input(2,pt.X,pt.Y,0,0);Frame();
            Check(game.Selected==p.id,"select the displayed body "+p.name);
        }
        game.Focus(guest.id,true);Frame();
        Check(Math.Abs(game.Position(guest).X-640)<.1,"follow the book in the alternate place");
        // A passer-by may cross a busy point. Moving through it, or leaving it
        // free, must not move a neighbour that already settled.
        Check(w.Go(bard,Intent.Rest,Town.Inn),"first resident leaves");
        var crossing=w.Hero;PlaceActor(crossing,new Spot(1.05f,2.72f),Intent.Rest);
        Check(w.Go(crossing,Intent.Rest,new Spot(3.41f,2.72f)),"pass through");
        Tick(w,3);
        Check(visitor.Ground.Distance(a)<.001f && guest.Ground.Distance(b)<.001f,"no reshuffling or pursuit");
        Check(w.Possess(crossing.id) && w.Direct(visitor.Ground),"point to occupied ground");
        Tick(w,3);
        Check(!crossing.Walking && crossing.Ground.Distance(visitor.Ground)>.7f,"possession respects the stop");
        LegacyAndCrowd();CrowdedStops();SpecialStops();
        Console.WriteLine("Standing • bench, books, two arrivals, walking, possession, picking, pause, 10x and crowded saves passed");
    }
    static void LegacyAndCrowd()
    {
        var w=new World(Scenario.Village);
        w.Data.living=true;
        var place=Town.Seats[2];
        // Only the original fifteen are in this crowd. Wildlife and dragon
        // keepers have their own movements at the other end of the map.
        const int crowd=15;
        foreach(var p in w.Living.Take(crowd))
        {
            p.ClearApproach();p.pos=place;p.onDuty=false;
            w.SetAct(p,Intent.Play,40);
        }
        w.Data.stopsAssigned=false;
        uint rng=w.Data.rng;
        var copy=Clone(w);
        Check(copy.Now==0 && copy.Data.rng==rng && copy.Hero.Ground.Distance(place)<.001f,
            "restore a pre-spacing save before the first frame");
        var feet=copy.Living.Take(crowd).Select(p=>p.Ground).ToArray();
        for(int i=0;i<feet.Length;i++)
        {
            Check(Town.Walkable(feet[i]) && Town.RoomToStand(feet[i]) && copy.PersonAt(i).next==40*World.Hz,
                "valid stop and original timer");
            for(int j=0;j<i;j++)Check(feet[i].Distance(feet[j])>=.75f,"fifteen exclusive places");
        }
        var reopened=Clone(copy);
        Tick(reopened,2);
        Check(reopened.Living.Take(crowd).All(p=>p.Ground.Distance(feet[p.id])<.001f),"restoring never redistributes a settled crowd");
        // Simultaneous orders, cancellation en route, release of an empty seat.
        w=new World(Scenario.Village);w.Data.living=true;
        foreach(var p in w.Living){p.ClearApproach();w.SetAct(p,Intent.Rest,50);}
        w.Step();
        var readers=new[]{w.Mage,w.PersonAt(12),w.PersonAt(4)};
        Check(w.Go(readers[0],Intent.Rest,Town.Start),"free seat");
        for(int i=1;i<3;i++)
        {
            readers[i].plan=Intent.Read;
            Check(w.Go(readers[i],Intent.Travel,Town.Seat),"reserve reading place");
        }
        Check(readers[1].Stop.Distance(Town.Seat)<.001f && readers[2].Stop.Distance(readers[1].Stop)>.7f,
            "first incoming reader owns the seat");
        w.SetAct(readers[1],Intent.Rest,20);
        w.Hero.plan=Intent.Read;
        Check(w.Go(w.Hero,Intent.Travel,Town.Seat) && w.Hero.Stop.Distance(Town.Seat)<.001f,
            "cancelled places immediately available");
    }
}
