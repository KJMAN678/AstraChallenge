using System;
using System.Linq;
using Lune;
using Lune.Art;
using Lune.Play;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

static partial class Program
{
    static void CeremonyChecks()
    {
        var w=new World(Scenario.Kingdom);
        Check(w.Court.ceremony==null,"no ceremony for founder");
        var previous=w.King;
        var heir=w.Successors()[0];heir.age=22;
        w.Die(previous,Cause.Age);
        Check(heir==w.King && w.Court.ceremony?.monarch==heir.id,"accession queues celebration");
        w=Clone(w);heir=w.King;
        for(int t=0;t<80*World.Hz && w.Court.ceremony?.started<0;t++)w.Step();
        var c=w.Court.ceremony;
        Check(c!=null && c.started==w.Now && c.guests.Count>=2 && heir.Reached &&
            heir.Ground.Distance(Coronation.Dais)<.08f,"guests arrive by foot");
        var actor=new Walker(heir,true);
        var crown=Limb(actor,"Sovereign crown");
        var guest=w.PersonAt(c.guests.First(i=>w.Soldier(w.PersonAt(i))));
        var kin=w.PersonAt(c.guests.First(i=>!w.Soldier(w.PersonAt(i))));
        var guard=new Walker(guest,false,true);
        var viewer=new Walker(kin);
        float minimum=2,maximum=0,clap=0,reach=0;
        for(int i=0;i<Coronation.Duration*60;i++)
        {
            if(i>0 && i%3==0)w.Step();
            float f=i%3/3f;
            actor.Pose(w,1/60f,f);guard.Pose(w,1/60f,f);viewer.Pose(w,1/60f,f);
            CheckRig(actor,"crown");CheckRig(guard,"salute");CheckRig(viewer,"applause");
            minimum=Math.Min(minimum,actor.Hip.Y);maximum=Math.Max(maximum,actor.Hip.Y);
            if(i==180 || i==422)
            {
                var copy=Clone(w);
                var replay=new Walker(copy.King,true);
                replay.Pose(copy,1,f);
                Check(copy.Court.ceremony.started==c.started &&
                    V.Distance(Limb(replay,"Sovereign crown").position,crown.position)<.001f,"restore mid ceremony");
                Tick(copy,15);
                Check(copy.Court.ceremony==null && copy.Data.journal.Count(e=>e.fact==Fact.Coronation)==1,"no duplicate event");
            }
            if(i==300)
                foreach(int id in c.guests)
                {
                    var guestAt=w.PersonAt(id);
                    var forward=Rad(guestAt.heading*Deg);
                    Check(V.Dot(forward,P((Coronation.Dais-guestAt.Ground).Unit))>.99f,"all guests face the new king");
                }
            if(i==300)Check(Limb(guard,"Fingers",1).position.Y>1.09f*guest.Stature,"soldier salutes");
            if(i>360)
            {
                Check(V.Distance(crown.position,Limb(actor,"Head").World(P(0,.083f,-.016f)))<.001f,"one crown follows head");
                float gap=V.Distance(Limb(viewer,"Fingers",0).position,Limb(viewer,"Fingers",1).position);
                if(gap<.143f)clap++;
                reach=Math.Max(reach,Limb(actor,"Fingers",1).position.Y);
            }
        }
        Check(maximum-minimum>.3f && clap>8 && reach>1.6f*heir.Stature,"kneel, rise, wave and applause");
        w.Step();
        Check(w.Court.ceremony==null && w.King==heir && heir.act!=Intent.Coronation &&
            !w.Living.Any(x=>x.act==Intent.Coronation),"whole party dismissed");
        w=new World(Scenario.Kingdom);
        w.Successors()[0].age=23;
        w.Die(w.King,Cause.Age);Tick(w,2);
        Check(w.Court.ceremony!=null,"gathering");
        w.Die(w.King,Cause.Combat);Tick(w,2);
        Check(w.Court.ceremony==null && w.Regency && !w.Living.Any(x=>x.act==Intent.Coronation),"interrupted celebration");
        var legacy=new Game(Scenario.Legacy);
        legacy.Frame(12,1024,680);legacy.Frame(49,1024,680);
        w=legacy.World;
        Check(w.King.name=="ノエル" && w.Possessing(w.King) && !w.King.manual,"story 17 follows without holding up the heir");
        for(int i=0;i<100 && w.Court.ceremony?.started<0;i++)legacy.Frame(1,1024,680);
        var celebration=w.Data.journal.Single(e=>e.fact==Fact.Coronation);
        Check(celebration.who==w.King.id && celebration.participants.Length>0 &&
            legacy.Hud.Any(e=>e.text==celebration.line),"a real invitation and clickable notice");
        Console.WriteLine($"Story 17 • public ceremony at {celebration.time/(float)World.Hz}s with {celebration.participants.Length} guests");
        TapLabel(legacy,celebration.line);
        Check(w.Possessing(w.King) && legacy.Following<0 && Math.Abs(legacy.Camera.focus.Z-Coronation.Dais.z)<.05f,"look into the hall without issuing an order");
        legacy.Frame(14,1024,680);
        Check(w.Court.ceremony==null && w.Data.journal.Count(e=>e.fact==Fact.Coronation)==1,"end of celebration");
        Console.WriteLine("Coronation • walk, guests, crown, applause, save, interruption passed");
    }

    static void CastleDrillChecks()
    {
        var w=new World(Scenario.Morning);
        var p=w.Living.First(q=>!q.army && q.job==Profession.Guard);
        var court=CastlePlan.Royal;
        var yard=new Village();
        var lens=new Lens{focus=P(court.training),height=5};
        var target=yard.pieces.Single(q=>q.mesh.label=="Royal practice target");
        bool Chips()=>yard.pieces.Any(q=>q.mesh.label=="Practice splinter" && q.visible);
        p.ClearApproach();p.gathering=-1;p.hasSword=p.equipped=true;
        foreach(int side in new[]{-1,1})
        foreach(var race in new[]{Species.Dwarf,Species.Human,Species.Elf})
        foreach(bool woman in new[]{false,true})
        {
            p.species=race;p.female=woman;
            p.pos=court.training+new Spot(.92f*side,-.52f);
            w.Data.tick=45000000;w.SetAct(p,Intent.Train,31);
            var actor=new Walker(p);
            Check(TargetDrill.At(p,court),"station accessible");
            float min=9,max=0,lift=0;
            for(int i=0;i<399;i++)
            {
                w.Data.tick=p.begun+i/3;
                actor.Pose(w,1/60f,i%3/3f);
                CheckRig(actor,"court drill");
                min=Math.Min(min,actor.Hip.Y);
                max=Math.Max(max,actor.Hip.Y);
                lift=Math.Max(lift,actor.Ankle(1).Y);
            }
            Check(max-min>.13f*p.Stature && lift>.173f*p.Stature,"steps and shifts weight");
            foreach(int tick in new[]{52,97})
            {
                w.Data.tick=p.begun+tick;
                var d=new TargetDrill(w,p,court,.6f);
                actor.Pose(w,1,.6f);
                var tip=Limb(actor,"Sword").World(Y(-.973f));
                var distance=V.Distance(tip,d.mark);
                Check(actor.Drawn && Limb(actor,"Scabbard").visible && !Limb(actor,"Sheathed hilt").visible,"empty scabbard remains at the belt");
                Check(Math.Abs(d.hit)<.002f && distance<.027f,$"tip reaches board {race} {woman} {side} {tick} {distance}");
                yard.Update(w,0,lens,null,0,false);
                Check(!Chips(),"no early impact");
                w.Data.tick+=2;
                yard.Update(w,0,lens,null,0,false);
                Check(Chips() && Math.Abs(target.rotation.X)>.01f,"board bends on hit");
            }
            w.Data.tick=p.next-1;actor.Pose(w,1);
            Check(!actor.Drawn && Limb(actor,"Scabbard").visible && Limb(actor,"Sheathed hilt").visible,"sheathe before leaving");
            p.gathering=w.Hero.id;
            Check(!TargetDrill.At(p,court),"partner practice never hits board");
            p.gathering=-1;
        }
        yard.Update(w,0,lens,null,0,true);
        Check(!target.visible && !Chips(),"closed roof hides target and chips");
    }
}
