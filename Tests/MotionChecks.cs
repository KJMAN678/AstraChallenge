using System;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Art;
using Lune.Play;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

static partial class Program
{
    static Piece Limb(Actor model,string name,int i=0)
        =>model.pieces.Where(m=>m.mesh.label==name).ElementAt(i);
    static void CheckRig(Actor model,string title)
    {
        bool Finite(V v)=>float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        Check(model.pieces.All(m=>!m.visible || Finite(m.position) && float.IsFinite(m.scale) &&
            Math.Abs(m.rotation.LengthSquared()-1)<.0001f),title+" finite transforms");
        if(!(model is Walker w))return;
        for(int i=0;i<2;i++)
        {
            var elbow=Limb(w,"Upper arm",i).World(Y(-.306f));
            var wrist=Limb(w,"Forearm",i).World(Y(-.266f));
            Check(V.Distance(elbow,Limb(w,"Forearm",i).position)<.0001f &&
                V.Distance(wrist,Limb(w,"Fingers",i).position)<.0001f,title+" arm chain");
            var knee=Limb(w,"Thigh",i).World(Y(-.42f));
            var ankle=Limb(w,"Shin",i).World(Y(-.42f));
            Check(V.Distance(knee,Limb(w,"Shin",i).position)<.0001f &&
                V.Distance(ankle,Limb(w,"Foot",i).position)<.0001f,title+" leg chain");
        }
        var palm=Limb(w,"Fingers",1).World(Y(-.064f));
        foreach(var item in w.pieces.Where(x=>x.visible && (x.mesh.label=="Sword"||x.mesh.label=="Trade")))
            Check(V.Distance(item.position,palm)<.0001f,title+" grip");
    }

    static void MotionChecks()
    {
        // Let the actual story choose the targets and skills. Run a second
        // copy with no renderer and compare every persistent field at the end.
        var game=new Game(Scenario.Expedition);
        var w=game.World;
        var reference=Clone(w);
        bool Saw(string name)=>game.Drawables.Any(x=>x.visible && x.mesh.label==name);
        bool cut=false,jump=false,claw=false,ember=false,frost=false,shards=false;
        bool shop=false,high=false,paused=false,landing=false,falling=false;
        game.Camera.height=5.4f;
        int meshes=-1;
        for(int n=0;n<80*World.Hz;n++)
        {
            reference.Step();
            if(n<4*World.Hz || n>=8*World.Hz && n<33*World.Hz ||
                n>=39*World.Hz && n<49*World.Hz || n>=55*World.Hz && n<72*World.Hz)
            {
                w.Step();continue;
            }
            game.Camera.focus=P(w.Hero.Ground,1.1f);
            game.Frame(.05,1280,800);
            if(meshes<0)meshes=game.Drawables.Count(x=>x.surface==Surface.Flare);
            shop|=Saw("Coin glint") && w.Hero.act==Intent.Pay;
            cut|=Saw("Silver edge");jump|=Saw("Sun arc");claw|=Saw("Claw marks");
            ember|=Saw("Fire bolt");frost|=Saw("Frost lance");shards|=Saw("Ice shards");
            if(w.Hero.battle<0 && w.Hero.interruptedAt==w.Now && w.Hero.technique==AttackKind.Cut)
            {
                var stop=new CombatMotion(w.Hero,w.Now,0);
                var landingPose=new CombatMotion(w.Hero,w.Now+3,0);
                Check(stop.interrupted && !Saw("Sun arc") && !Saw("Silver edge"),"cancelled strike has no trace");
                landing|=stop.air>.6f && landingPose.air>0 && landingPose.air<stop.air &&
                    !new CombatMotion(w.Hero,w.Now+5,0).active;
            }
            if(w.PersonAt(16).diedAt==w.Now && !w.PersonAt(16).Alive)
                falling=Saw(w.PersonAt(16).name+" body");
            if(w.Hero.castingAt>=0 && w.Hero.technique==AttackKind.Cut)
            {
                var actor=new Walker(w.Hero);
                actor.Pose(w,2);
                high|=Math.Min(actor.Ankle(0).Y,actor.Ankle(1).Y)-Town.Height(w.Hero.Ground)>.71f;
                CheckRig(actor,"field");
                if(!paused && Saw("Sun arc"))
                {
                    var edge=game.Drawables.First(x=>x.visible && x.mesh.label=="Sun arc");
                    V tip=edge.World(Z(LightShapes.Radius));
                    Check(V.Distance(tip,Limb(actor,"Sword").World(Y(-.973f)))<.008f,"trail anchored to moving blade");
                    game.clock.Rate=0;
                    game.Frame(2,1280,800);
                    Check(w.Now==n+1 && edge.visible && V.Distance(tip,edge.World(Z(LightShapes.Radius)))<.0001f,
                        "a paused jump has no drift");
                    game.clock.Rate=1;paused=true;
                    var copy=Clone(w);
                    var other=new Walker(copy.Hero);
                    other.Pose(copy,2);
                    Check(V.Distance(tip,Limb(other,"Sword").World(Y(-.973f)))<.008f,"resume mid swing");
                }
            }
        }
        Check(shop && cut && jump && high && paused && claw && ember && frost && shards,"story 06 motions in ordinary play");
        Check(landing && falling && !Saw(w.PersonAt(16).name+" body"),"land and fall after a companion finishes the fight");
        Check(!Saw("Sun arc") && !Saw("Silver edge") && !Saw("Claw marks") && !Saw("Ice shards"),"effects expire");
        Check(meshes>0 && game.Drawables.All(x=>x.surface!=Surface.Flare || !x.casts),"light never casts a shadow");
        Check(JsonSerializer.Serialize(reference.Data,Json)==JsonSerializer.Serialize(w.Data,Json),
            "observation changes no random draws, money, equipment, timing or battle outcomes");
        MotionContacts();
        WorkChecks();
        CastleDrillChecks();
        Console.WriteLine("Motion • field combat, spells, recoil, grips, work, pause and resume passed");
    }

    static void MotionContacts()
    {
        var w=new World(Scenario.Village);
        var hero=w.Hero;var target=w.Mage;
        hero.hasSword=hero.equipped=true;
        hero.ClearApproach();target.ClearApproach();
        hero.pos=Town.Meadow;target.pos=hero.pos+new Spot(1.47f,0);
        var encounter=w.BeginEncounter(new[]{0},new[]{2});
        target.readyAt=1000;
        var lens=new Lens{focus=P(hero.pos,1)};
        var model=new Walker(hero);
        var effects=new Sparks(id=>id==0?model:null);
        bool Has(string label)=>effects.pieces.Any(x=>x.visible && x.mesh.label==label);
        void Draw()
        {
            model.Pose(w,2);effects.Tick(w,lens,0);
        }
        void Prepare(AttackKind kind,Person to)
        {
            hero.technique=kind;hero.enemy=hero.castingAt=to.id;
            hero.windup=w.Now;hero.resolveAt=w.Now+(kind==AttackKind.Heal?16:10);
        }
        Prepare(AttackKind.Crush,target);
        Tick(w,.4);Draw();
        Check(Has("Sun arc") && !Has("Impact sparks"),"light follows the wind-up before damage");
        Check(w.Possess(0) && w.Command(Order.Retreat),"cancel while airborne");
        Draw();
        Check(!Has("Sun arc") && !Has("Landing wave"),"no lingering blade on retreat");
        w.Command(Order.Auto);
        target.order=Order.Defend;
        Prepare(AttackKind.Cut,target);Tick(w,.5);Draw();
        Check(target.hp<target.maxHP && Has("Guard barrier") && !Has("Impact sparks"),"defence on actual contact");
        Tick(w,.7);Draw();
        Check(!Has("Guard barrier"),"guard clears");
        Prepare(AttackKind.Crush,target);
        target.hp=1;target.order=Order.Auto;
        Tick(w,.5);Draw();
        Check(encounter.ended && hero.battle<0 && Has("Sun arc") && Has("Landing wave"),
            "the last strike survives immediate combat teardown");
        effects.Tick(w,lens,-1e-9f);
        Check(Has("Impact sparks"),"contact on the rounding boundary");
        float Height(Piece part)=>part.position.Y;
        var falling=new Walker(target);
        falling.Pose(w,2);var above=Height(Limb(falling,"Head"));
        Tick(w,.4);falling.Pose(w,2);
        CheckRig(falling,"buckling");
        Check(Height(Limb(falling,"Head"))<above-.37f,"knees buckle before the litter appears");
        Check(!JsonSerializer.Serialize(hero,Json).Contains("contactAt"),"effects not saved");
        Tick(w,1);Draw();
        Check(effects.pieces.All(p=>!p.visible),"no stuck lights after battle");

        w=new World(Scenario.Village);hero=w.Hero;target=w.Mage;
        hero.job=Profession.Priest;hero.learned|=1<<(int)Skill.Heal;hero.hp=12;
        hero.ClearApproach();hero.pos=Town.Meadow;lens.focus=P(hero.pos);
        w.BeginEncounter(new[]{0},new[]{2});target.readyAt=1000;
        model=new Walker(hero);Prepare(AttackKind.Heal,hero);
        Tick(w,.4);Draw();
        var glow=effects.pieces.First(x=>x.visible && x.mesh.label=="Heal glow");
        Check(Has("Heal seal") && V.Distance(glow.position,Limb(model,"Trade").World(Y(.831f)))<.001f,
            "charge starts at the moving staff gem");
        Tick(w,.4);Draw();
        Check(hero.hp>12 && Has("Healing motes") && !Has("Impact sparks"),"self heal on resolution");
        Tick(w,.7);
        hero.mp=0;Prepare(AttackKind.Heal,hero);
        Tick(w,.8);Draw();
        Check(!Has("Healing motes"),"failed spell does not report healing");
        foreach(var form in new[]{BeastKind.Wolf,BeastKind.Wing,BeastKind.Dragon})
        {
            hero.form=form;hero.species=Species.Monster;
            Actor beast=form==BeastKind.Wolf?(Actor)new Beast(hero):new SkyBeast(hero,false);
            Prepare(AttackKind.Claw,target);
            for(int i=0;i<30;i++)
            {
                w.Data.tick=hero.windup+i/3;
                beast.Pose(w,2,(i%3)/3f);CheckRig(beast,"pounce "+form);
            }
        }
    }

    static void WorkChecks()
    {
        var w=new World(Scenario.Village);
        var p=w.Hero;
        p.ClearApproach();
        foreach(var (job,duty) in new[]{
            (Profession.Smith,Intent.Forge),(Profession.Smith,Intent.Rebuild),
            (Profession.Merchant,Intent.Tend),(Profession.Mage,Intent.Study),
            (Profession.Priest,Intent.Pray),(Profession.Tamer,Intent.Work),
            (Profession.Guard,Intent.Patrol),(Profession.Guard,Intent.Train),
            (Profession.Hero,Intent.Train)})
        {
            p.job=job;p.hasSword=p.equipped=job==Profession.Guard || job==Profession.Hero;
            p.species=job==Profession.Smith?Species.Dwarf:Species.Human;
            p.pos=job==Profession.Smith?Town.At(Place.Forge):Town.Start;
            p.heading=job==Profession.Smith?188:165;
            w.Data.tick=30000000;w.SetAct(p,duty,40);
            var model=new Walker(p);
            float reach=0;V start=default;
            int strikes=0;bool striking=false,turned=false,sigil=false;
            for(int f=0;f<384;f++)
            {
                w.Data.tick=p.begun+f/3;
                model.Pose(w,1/60f,f%3/3f);
                CheckRig(model,"work");
                var hand=Limb(model,"Fingers",1).position;
                if(f==0)start=hand;
                reach=Math.Max(reach,V.Distance(hand,start));
                if(job==Profession.Mage)
                {
                    turned|=Limb(model,"Turning page").visible;
                    sigil|=Limb(model,"Practice sigil").visible;
                }
                if(duty!=Intent.Forge)continue;
                var sparks=Limb(model,"Hammer sparks");
                if(sparks.visible && !striking)
                {
                    var face=Limb(model,"Trade").World(P(0,.31f,.143f));
                    Check(Math.Abs(face.Y-(Village.HotBar.Y+.022f))<.01f &&
                          V.Distance(face,sparks.position)<.04f,"hammer meets iron under sparks");
                    strikes++;
                }
                striking=sparks.visible;
            }
            Check(reach>.23f,duty+" visible hand gesture "+reach);
            if(duty==Intent.Forge)Check(strikes==5,"three hammer contacts then a pause");
            if(duty==Intent.Study)Check(turned && sigil,"page turn and practice glyph");
            w.SetAct(p,Intent.Rest,3);model.Pose(w,2);
            Check(model.pieces.All(m=>!m.visible || m.surface!=Surface.Flare &&
                m.mesh.label!="Turning page" && m.mesh.label!="Smith tongs" && m.mesh.label!="Sword"),
                "work props clear at end of "+duty);
        }
    }
}
