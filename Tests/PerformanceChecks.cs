using System;
using System.Linq;
using Lune;
using Lune.Art;
using Lune.Play;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

static partial class Program
{
    static Game OpenStory(string title,Scenario scene)
    {
        var game=new Game(Scenario.Morning);
        game.Frame(0,1280,800);
        game.Input(5,0,0,0,'n');
        game.Frame(0,1280,800);
        var hit=game.Hud.First(c=>c.text==title);
        Check(hit.y>0 && hit.y+hit.h<800,"story in viewport");
        float x=hit.x+hit.w*.5f,y=hit.y+hit.h*.5f;
        game.Input(1,x,y,0,0);game.Input(2,x,y,0,0);
        game.Frame(0,1280,800);
        var w=game.World;
        Check(w.Data.scene==scene && w.Data.living && !w.IsRealm && !w.HasFrontier && w.Count==15,"town opening "+title);
        Check(w.Living.All(p=>Town.Walkable(p.pos)),"all initial positions walkable "+title);
        return game;
    }

    static Piece[] Props(Walker actor)=>actor.pieces.Where(p=>p.mesh.label.EndsWith(" hoop",StringComparison.Ordinal)).ToArray();

    static void Performances()
    {
        var game=OpenStory("噴水前の三つの輪",Scenario.Juggling);
        var w=game.World;
        var bard=w.PersonAt(6);var boy=w.PersonAt(9);
        var crowd=w.Living.Where(p=>p.companion==bard.id).ToList();
        Check(bard.onDuty && bard.act==Intent.Perform && bard.next==647,"show starts in real working state");
        Check(crowd.Count==4 && crowd.Contains(boy),"four stationary spectators including the child");
        var facing=new Spot(Sin(Deg*bard.heading),Cos(Deg*bard.heading));
        Check(((boy.pos-bard.pos).Unit-facing).Length<.001f,"faces nearest attentive viewer, not the camera");
        var initial=bard.heading;
        var watcher=new Walker(boy);
        var hands=watcher.pieces.Where(p=>p.mesh.label=="Fingers").ToArray();
        var model=new Walker(bard);
        var rings=Props(model);
        Check(rings.Length==3,"three separate hoops");
        float maxSpeed=0,high=0,top=1,gap=50,clapGap=10,lowEye=3;
        int tosses=0,grand=0;
        var last=new V[3];
        for(int f=0;f<1941;f++)
        {
            float t=f/60f;
            if(f%3==0 && f>0)w.Step();
            float fraction=f%3/3f;
            model.Pose(w,1/60f,fraction);
            watcher.Pose(w,1/60f,fraction);
            if(t>29.3f && t<31.5f)
            {
                lowEye=Math.Min(lowEye,model.Eye.Y);
                clapGap=Math.Min(clapGap,V.Distance(hands[0].World(Y(-.064f)),hands[1].World(Y(-.064f))));
            }
            Check(bard.heading==initial && bard.act==Intent.Perform && boy.act==Intent.Rest,"routine uninterrupted");
            for(int i=0;i<rings.Length;i++)
            {
                var r=rings[i];
                var pos=r.position;
                Check(r.visible && float.IsFinite(pos.Y) && float.IsFinite(r.rotation.W),"visible hoop during show");
                if(f>0)maxSpeed=Math.Max(maxSpeed,60*V.Distance(last[i],pos));
                if(last[i].Y<2 && pos.Y>=2)
                {
                    Check(i==tosses%3,"red, blue, green in order");
                    tosses++;
                }
                if(last[i].Y<3.25f && pos.Y>=3.25f)grand++;
                if(t>3 && t<27.5f)for(int j=0;j<i;j++)gap=Math.Min(gap,V.Distance(pos,rings[j].position));
                top=Math.Min(top,game.Camera.Project(pos).Y);
                high=Math.Max(high,pos.Y);
                last[i]=pos;
            }
            if(f==903)
            {
                var copy=Clone(w);
                var replay=new Walker(copy.PersonAt(6));
                replay.Pose(copy,0,fraction);
                var same=Props(replay);
                for(int i=0;i<3;i++)Check(V.Distance(same[i].position,rings[i].position)<.0001f,"high throw after loading");
                Check(copy.PersonAt(9).companion==6,"saved audience");
            }
        }
        Check(tosses==58 && grand==1 && high>3.6f && top>.065f,"single high toss in view");
        Check(maxSpeed<7.2f && gap>.36f,"continuous passes without overlap");
        Check(lowEye<1.18f && clapGap<.10f,"bow and applause");
        w.Step();model.Pose(w,1/60f);
        Check(rings.All(r=>!r.visible) && bard.tasks==1 && !bard.onDuty,"paid once, props put away");
        Tick(w,4);
        Check(crowd.All(p=>p.companion!=6 || p.act!=Intent.Rest),"audience resumes daily life");
        Console.WriteLine($"Juggling • {tosses} throws, peak {high:F2}m, closest mid-show spacing {gap:F3}m, top margin {top:P1}, peak speed {maxSpeed:F2}m/s, bow and applause");
        CheckHoopTiming();
    }
    static void CheckHoopTiming()
    {
        // Re-use the normal village outside the special opening. Sample the
        // shortest/longest shifts and different cast sizes, not a looped clip.
        var w=new World(Scenario.Village);
        var performer=w.PersonAt(6);
        Check(w.Possess(6) && w.DirectAction(Intent.Work),"request ordinary performance");
        for(int tick=0;tick<20*World.Hz && performer.act!=Intent.Perform;tick++)w.Step();
        Check(performer.act==Intent.Perform && performer.onDuty && performer.next-performer.begun>=25*World.Hz,"normal job starts");
        var actor=new Walker(performer);
        var props=Props(actor);
        actor.Pose(w,1);
        Check(props.Length==3 && props.All(p=>p.visible),"three rings in normal play");
        Check(w.Direct(Town.Start),"cancel performance by moving");
        actor.Pose(w,.016f);
        Check(props.All(p=>!p.visible),"no rings left after cancellation");
        int runs=0;
        foreach(float length in new[]{25f,26.1f,29.25f,32.35f,36.85f,41.4f,47.9f,50.95f,51f})
        {
            performer.female=runs%2==0;
            performer.species=(runs%3) switch{0=>Species.Dwarf,1=>Species.Human,_=>Species.Elf};
            w.SetAct(performer,Intent.Perform,length);
            actor=new Walker(performer);props=Props(actor);
            var prev=new V[3];
            float speed=0,scale=Walker.Stature(performer);
            int lofty=0;
            for(int i=0;i<(performer.next-performer.begun)*3;i++)
            {
                w.Data.tick=performer.begun+i/3;
                actor.Pose(w,1/60f,(i%3)/3f);
                for(int j=0;j<3;j++)
                {
                    var at=props[j].position;
                    if(i>0)speed=Math.Max(speed,60*V.Distance(at,prev[j])/scale);
                    if(prev[j].Y<scale*3.25f && at.Y>=scale*3.25f)lofty++;
                    prev[j]=at;
                }
            }
            Check(speed<7.6f && lofty==1,$"variable shift {length}: {speed}, high {lofty}");
            Check(actor.Eye.Y>1.37f*scale,"finished bow before shift ends");
            runs++;
        }
        Console.WriteLine($"Juggling • ordinary work, manual interruption and {runs} variable-length shows passed");
    }
}
