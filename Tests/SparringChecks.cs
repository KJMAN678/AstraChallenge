using System;
using System.Collections.Generic;
using System.Linq;
using Lune;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

static partial class Program
{
    static void Sparring()
    {
        var game=OpenStory("大剣の稽古",Scenario.Sparring);
        var w=game.World;
        var p=w.Hero;
        Check(p.onDuty && Town.Practising(p)==0 && p.next==256,"one pair of swings at the first post");
        var blade=game.Drawables.Single(x=>x.mesh.label=="Practice greatsword" && x.visible);
        var spares=game.Drawables.Where(x=>x.mesh.label=="Stored greatsword").ToArray();
        var posts=game.Drawables.Where(x=>x.mesh.label=="Willow and straw").ToArray();
        var upright=posts.Select(x=>x.rotation).ToArray();
        var straw=game.Drawables.Where(x=>x.mesh.label=="Flying straw").ToArray();
        Check(spares.Length==3 && posts.Length==3 && spares.Count(x=>x.visible)==2,"one loan");
        var hits=new List<float>();
        bool airborne=false;
        float tipLow=10,margin=10,speed=0;
        V previous=default;
        for(int f=0;f<768;f++)
        {
            if(f>0)game.Frame(1/60d,1280,800);
            Check(!spares[0].visible && blade.visible && !p.hasSword && !p.equipped,"loan separate from personal items");
            var tip=blade.World(Y(-TrainingBlade.Length));
            tipLow=Math.Min(tipLow,tip.Y);
            var pos=game.Camera.Project(tip);
            margin=Math.Min(margin,Math.Min(Math.Min(pos.X,1-pos.X),Math.Min(pos.Y,1-pos.Y)));
            if(f>0)speed=Math.Max(speed,V.Distance(previous,tip)*60);
            previous=tip;
            bool now=straw.Take(straw.Length/3).Any(x=>x.visible);
            if(now && !airborne)
            {
                hits.Add(f/60f);
                Check(posts[0].rotation!=upright[0] && posts[1].rotation==upright[1] &&
                    posts[2].rotation==upright[2],"only the struck post bends");
            }
            airborne=now;
            if(f==189)
            {
                var copy=Clone(w);
                var replay=new Walker(copy.Hero);
                replay.Pose(copy,0);
                var same=replay.pieces.Single(x=>x.mesh.label=="Practice greatsword");
                Check(same.visible && V.Distance(tip,same.World(Y(-TrainingBlade.Length)))<.0001f,"blade restored at impact");
            }
        }
        Check(hits.Count==2 && Math.Abs(hits[0]-3.06f)<.017f && Math.Abs(hits[1]-9.07f)<.017f,"exactly two impacts");
        Check(speed>14 && speed<21 && tipLow>.12f && margin>.01f,$"tip speed {speed} low {tipLow} margin {margin}");
        game.Frame(1/60d,1280,800);
        Check(p.tasks==1 && !p.onDuty && !blade.visible && spares[0].visible && !p.equipped &&
            !p.hasSword && posts[0].rotation==upright[0] && !airborne,"post settles and loan ends after the pair");
        Console.WriteLine($"Sparring • hit frames at {hits[0]:F3}s and {hits[1]:F3}s, peak tip speed {speed:F2}m/s, minimum frame margin {margin:P1}");
        game.Input(5,0,0,0,'m');
        game.Frame(0,1280,800);
        var entry=game.Hud.First(c=>c.text=="稽古場");
        float x=entry.x+entry.w/2,y=entry.y+entry.h/2;
        game.Input(1,x,y,0,0);game.Input(2,x,y,0,0);game.Frame(0,1280,800);
        Check(game.RoofsVisible && game.Drawables.Single(q=>q.mesh.label==Town.Houses[16].name).visible,
            "yard visit keeps roofs up");
        game.Input(5,0,0,0,'o');game.Frame(0,1280,800);
        foreach(int house in new[]{16,21,27})
            Check(!game.Drawables.Single(q=>q.mesh.label==Town.Houses[house].name).visible,"clear sight of practice yard "+house);
        foreach(var part in spares.Concat(posts))
        {
            var point=game.Camera.Project(part.position);
            Check(point.X>.04f && point.X<.96f && point.Y>.04f && point.Y<.96f,"map includes whole training yard");
        }
        GripChecks();
        DrillCycles();
        RackChecks();
        PreviousYardPaths();
        YearOfPractice(Scenario.Sparring);
        YearOfPractice(Scenario.Juggling);
    }

    // Watch the ordinary AI book stations and return swords over a year.
    // Check every tick, and verify the rack at each change of borrower.
    static void YearOfPractice(Scenario story)
    {
        var w=new World(story);
        var yard=new Village();
        var rack=yard.pieces.Where(x=>x.mesh.label=="Stored greatsword").ToArray();
        var lens=new Lens();
        var borrowers=Enumerable.Repeat(-1,Town.Posts).ToArray();
        var current=new int[Town.Posts];
        int shows=0,loans=0,returned=0,peak=0;
        for(int tick=0;tick<World.YearTicks;tick++)
        {
            Array.Fill(current,-1);
            int held=0;
            foreach(var p in w.Living)
            {
                if(p.act==Intent.Perform && p.begun==w.Now)shows++;
                int slot=Town.Practising(p);
                if(slot<0)continue;
                Check(current[slot]<0,"exclusive station");
                current[slot]=p.id;
                held++;
            }
            if(!current.AsSpan().SequenceEqual(borrowers))
            {
                peak=Math.Max(peak,held);
                yard.Update(w,tick/(float)World.Hz,lens,null,0);
                for(int j=0;j<Town.Posts;j++)
                {
                    Check(rack[j].visible==(current[j]<0),"rack matches borrower");
                    if(current[j]==borrowers[j])continue;
                    if(borrowers[j]>=0)returned++;
                    if(current[j]>=0)loans++;
                    borrowers[j]=current[j];
                }
                Check(held==loans-returned,"loan balance");
            }
            w.Step();
        }
        Check(loans>1 && shows>1,"both jobs recur");
        Console.WriteLine($"LUNE_YEAR PASS scene={story} ticks={World.YearTicks} shows={shows} loans={loans} returned={returned} in_use={loans-returned} peak={peak} conflicts=0");
    }

    static void PreviousYardPaths()
    {
        var w=new World(Scenario.Village);
        w.Data.living=true;
        // Before the three posts and the rack, all four positions were walkable.
        var p=w.Hero;
        var at=Town.StrawPost(0);
        p.pos=at+new Spot(-1,0);
        w.SetAct(p,Intent.Travel,0);p.plan=Intent.Rest;
        p.target=at+new Spot(1,0);p.path.Add(p.target);
        w.Mage.pos=Town.BladeRack;
        w.SetAct(w.Mage,Intent.Rest,7);
        var resumed=Clone(w);
        var mover=resumed.Hero;
        var previous=mover.pos;
        foreach(var step in mover.path)
        {
            Check(Town.Clear(previous,step),"legacy path avoids the post");
            previous=step;
        }
        Check(previous.Distance(p.target)<.001f && mover.plan==Intent.Rest,"same legacy destination");
        Check(Town.Walkable(resumed.Mage.pos) && resumed.Mage.pos.Distance(Town.BladeRack)<.7f &&
            resumed.Mage.next==w.Mage.next,"legacy visitor unstuck without ending rest");
    }

    static void GripChecks()
    {
        var w=new World(Scenario.Sparring);
        var p=w.Hero;
        float slip=0;
        int runs=0;
        foreach(var race in new[]{Species.Human,Species.Elf,Species.Dwarf})
        foreach(bool female in new[]{false,true})
        for(int j=0;j<Town.Posts;j++)
        {
            p.species=race;p.female=female;
            var actor=new Walker(p);
            var blade=actor.pieces.Single(x=>x.mesh.label=="Practice greatsword");
            var hands=actor.pieces.Where(x=>x.mesh.label=="Fingers").ToArray();
            p.pos=Town.Mark(j,p.Stature);
            w.SetAct(p,Intent.Train,Drill.Period);
            p.Face(p.pos+new Spot(.42f,.964f));
            Check(Town.Walkable(p.pos) && !Town.Walkable(Town.StrawPost(j)) && Town.Practising(p)==j,"valid stance");
            int begun=(int)p.begun;
            for(int f=0;f<768;f++)
            {
                w.Data.tick=begun+f/3;
                actor.Pose(w,1/60f,f%3/3f);
                slip=Math.Max(slip,V.Distance(hands[1].World(Y(-.064f)),blade.position));
                slip=Math.Max(slip,V.Distance(hands[0].World(Y(-.064f)),blade.World(Y(TrainingBlade.Grip))));
                if(f==184 || f==544)
                {
                    // The middle of the cutting edge reaches the torso, then the crown.
                    // A thrust with only the point reaching the post must fail this test.
                    var at=P(Town.StrawPost(j),f==184?.975f*p.Stature-.024f:1.592f);
                    var direction=V.Normalize(blade.World(Y(-1))-blade.position);
                    float strike=V.Dot(at-blade.position,direction)/p.Stature;
                    float offset=V.Distance(at,blade.position+direction*strike*p.Stature);
                    Check(strike>.82f && strike<1.21f && offset>.18f && offset<.315f,
                        $"blade contact {race}, {female}, {j}, {f}: {strike}, {offset}");
                }
            }
            runs++;
        }
        Check(slip<.001f,"both palms locked to the hilt");
        Console.WriteLine($"Sparring • {runs} combinations of body and station, maximum palm error {1000*slip:F3}mm");
    }

    static void DrillCycles()
    {
        var w=new World(Scenario.Sparring);
        var p=w.Hero;
        var actor=new Walker(p);
        var weapon=actor.pieces.Single(x=>x.mesh.label=="Practice greatsword");
        float jump=0;
        foreach(int ticks in new[]{500,639,640,641,800,895,896,897,1020})
        {
            w.SetAct(p,Intent.Train,50);
            p.next=p.begun+ticks;
            var start=new Drill(w,p,0);
            int expected=2*(int)Math.Round(start.duration/Drill.Period);
            int strokes=0;
            float prior=-10;
            V old=default;
            for(int f=0;f<3*ticks;f++)
            {
                w.Data.tick=p.begun+f/3;
                float sub=f%3/3f;
                var moment=new Drill(w,p,sub);
                if(prior<0 && moment.fromHit>=0)
                {
                    Check(moment.crown==(strokes%2==1),"alternate cross and overhead cuts");
                    strokes++;
                }
                prior=moment.fromHit;
                actor.Pose(w,1/60f,sub);
                var tip=weapon.World(Y(-TrainingBlade.Length));
                if(f>0)jump=Math.Max(jump,V.Distance(old,tip));
                old=tip;
            }
            Check(strokes==expected && strokes>=4 && strokes<=8,"complete pairs on an ordinary shift");
        }
        Check(jump<.41f,"no teleport between pairs");
        Console.WriteLine($"Sparring • 9 job lengths from 25 to 51s, complete pairs, max tip travel per 60Hz frame {jump:F3}m");
    }

    static void RackChecks()
    {
        var w=new World(Scenario.Village);
        var yard=new Village();
        var rack=yard.pieces.Where(x=>x.mesh.label=="Stored greatsword").ToArray();
        var view=new Lens();
        int CountLoans()
        {
            yard.Update(w,0,view,null);
            return rack.Count(x=>!x.visible);
        }
        w.Data.living=true;
        foreach(var p in w.Living)w.SetAct(p,Intent.Rest,110);
        Check(CountLoans()==0 && !Town.Walkable(Town.BladeRack),"rack initially full");
        var students=new Person[4];
        for(int j=0;j<4;j++)
        {
            var p=students[j]=w.AddResident("稽古仲間"+j,25,Profession.Warrior,
                j==1?Species.Dwarf:Species.Human,j%2==1,Town.Training+new Spot(-3+j,-1.72f),0,100,Dream.Mastery);
            p.hasSword=p.equipped=true;
            p.hunger=p.tired=p.bladder=p.dirty=p.bored=p.lonely=p.homesick=0;
            w.SetAct(p,Intent.Rest,0);
        }
        w.Step();
        var reserved=students.Select(p=>Town.PracticePost(p.target,p.Stature)).OrderBy(i=>i);
        Check(reserved.SequenceEqual(new[]{-1,0,1,2}) && CountLoans()==0,"separate reservations while walking");
        Tick(w,7);
        var waiting=students.Single(x=>x.act==Intent.Travel);
        var first=students.First(x=>x.act==Intent.Train);
        var station=Town.Practising(first);
        Check(waiting.plan==Intent.Train && !waiting.onDuty && CountLoans()==3 && waiting.tasks==0,"fourth student waits");
        var model=new Walker(first);
        Piece Part(string name)=>model.pieces.Single(x=>x.mesh.label==name);
        model.Pose(w,1);
        Check(Part("Practice greatsword").visible && !Part("Sword").visible && !Part("Scabbard").visible,"personal gear stowed");
        Check(w.Possess(first.id) && CountLoans()==2 && rack[station].visible,"taking control returns blade");
        model.Pose(w,.016f);
        Check(!Part("Practice greatsword").visible && Part("Scabbard").visible && first.tasks==0,"personal gear after cancellation");
        Check(w.Direct(Town.Start),"leave the yard");
        Tick(w,9);
        Check(Town.Practising(waiting)==station && CountLoans()==3 && students.All(p=>p.hasSword && p.equipped),"waiting student takes freed station");
        w.SetAct(first,Intent.Train,25);
        model.Pose(w,.016f);
        Check(Town.Practising(first)<0 && !Part("Practice greatsword").visible && Part("Sword").visible,"ordinary sword outside yard");
        var other=new World(Scenario.Village);
        Check(other.Possess(0) && other.DirectAction(Intent.Work),"request practice");
        for(int n=0;n<40*World.Hz && other.Hero.act!=Intent.Train;n++)other.Step();
        var trainee=other.Hero;
        Check(Town.Practising(trainee)>=0 && trainee.onDuty && !trainee.hasSword,"normal job with borrowed sword");
        var drill=new Drill(other,trainee,0);
        Check(drill.duration>=2*Drill.Period && drill.duration<=4*Drill.Period,"complete pairs in regular job");
        while(other.Now<trainee.next && trainee.act==Intent.Train)other.Step();
        Check(trainee.tasks==1 && Town.Practising(trainee)<0 && !trainee.hasSword,"one payout per job");
        Console.WriteLine("Sparring • three simultaneous loans, queue, cancellation, gear restoration and ordinary work passed");
    }
}
