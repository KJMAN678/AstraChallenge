using Lune;
using Lune.Art;
using Lune.Play;
using System;
using System.Linq;
using static Lune.Art.Draw;

static partial class Program
{
    static void TargetChecks()
    {
        var g=new Game(Scenario.Morning);
        var w=g.World;
        void Frame()=>g.Frame(0,1024,680);
        void Key(int key)=>Press(g,key);
        void Tap(string s)=>TapLabel(g,s);
        bool Has(string s)=>g.Hud.Any(u=>u.text==s);
        void Reach(Func<bool> ok,string why,int seconds=75)
        {
            var q=w.PersonAt(w.Data.controlled);
            for(int i=0;i<seconds*World.Hz && !ok();i++)w.Step();
            Check(ok(),why+$" at {w.Now} {q?.act} {q?.plan} {q?.pos} man {q?.manual} linked {w.Data.guided} site {q?.targetPlace} learned {q?.smithy?.plans} project {q?.smithy?.project} progress {q?.smithy?.progress} next {q?.next}");
            Frame();
        }
        void Touch(Person p){var point=g.Position(p);Hit(g,point.X,point.Y);}
        void TouchSpot(Spot at,float y)
        {
            var uv=g.Camera.Project(P(at,y));
            Check(uv.X>0 && uv.X<1 && uv.Y>0 && uv.Y<1,"target in view "+at);
            Hit(g,uv.X*1024,uv.Y*680);
        }
        void Look(Spot at)
        {
            Key('c');g.Camera.focus=P(at,1);g.Camera.height=5.3f;Frame();
        }

        var a=w.Hero;var b=w.Seller;
        g.Focus(a.id,true);Key('c');
        var original=a.act;
        Touch(b);
        Check(Has("話しかける") && Has("この店で買い物") && !a.manual && a.act==original,"merchant menu is harmless");
        Key(27);
        Check(!g.MenuVisible && w.Possessing(a) && !a.manual,"dismiss before intervening");
        Touch(b);Tap("話しかける");
        var resume=Clone(w);
        Check(resume.Data.guided && resume.Hero.manual && resume.Hero.visit==b.id,"pending interaction saved");
        Reach(()=>w.InDialogue(a),"greeting");
        Check(w.Data.shop.sales==0 && !a.hasSword && w.Possessing(a) && !a.manual && w.Wallet(a).gold==100,"a greeting never buys a weapon");
        for(int i=0;i<10*World.Hz && !resume.InDialogue(resume.Hero);i++)resume.Step();
        Check(resume.InDialogue(resume.Hero) && !resume.Hero.manual && !resume.Hero.hasSword,"resume actual conversation");
        // Moving the vendor should only close the shop for the actual errand.
        g=new Game(Scenario.Morning);w=g.World;a=w.Hero;b=w.Seller;
        g.Focus(b.id,true);
        Check(w.Direct(Town.Wait),"ask the shopkeeper to leave the stall");
        Reach(()=>!b.manual,"shopkeeper reaches the square",6);
        Check(!w.Open && w.Possessing(b),"shop cannot trade from the square");
        Reach(()=>w.Open,"shopkeeper returns without releasing possession",10);
        Reach(()=>w.Data.groupLeft,"pair heads toward the bridge",27);
        foreach(var walker in new[]{w.Hero,w.Mage})
        {
            var trip=Clone(w);
            Check(trip.Possess(walker.id,true) && trip.Direct(Town.Start),"brief detour before crossing");
            Tick(trip,23);
            Check(trip.Data.atTrail && trip.Hero.pos.Distance(Town.Exit)<.1f &&
                trip.Mage.pos.Distance(Town.Exit)<1.2f && trip.Data.shop.sales==1,"both travellers return to the route "+walker.name);
        }

        // Context actions recheck their subject, including a moved or recovered patient.
        g=new Game(Scenario.Village);w=g.World;a=w.Hero;b=w.Mage;
        w.Data.living=true;
        w.SetAct(a,Intent.Rest,60);w.SetAct(b,Intent.Infirm,60);
        b.feverUntil=100*World.Hz;a.remedies=2;
        g.Focus(a.id,true);Look(b.pos);
        Touch(b);Tap("薬草を使って看病する");
        Check(a.visit==b.id && a.remedies==2,"the medicine stays with its owner while walking");
        var gone=Clone(w);
        gone.Mage.feverUntil=0;Tick(gone,6);
        Check(gone.Hero.remedies==2 && !gone.Mage.tended && !gone.Hero.manual,"cancel obsolete care");
        var changed=Clone(w);
        Check(changed.Direct(Town.Wait),"replace a pending visit");
        Tick(changed,6);
        Check(!changed.Mage.tended && changed.Hero.remedies==2 && changed.Hero.visit<0,"replaced visit never fires");
        Check(w.Go(b,Intent.Infirm,Town.Customer),"patient walks to another location");
        Reach(()=>b.tended,"follow the moving patient",18);
        Check(b.herb && a.remedies==1 && a.Ground.Distance(b.Ground)<2.4f && !a.manual &&
              !w.MayVisit(a,b,VisitPurpose.Care),"one treatment after arrival, no repeat");

        // The marker, control and map all use the same ground destination.
        g=new Game(Scenario.Village);w=g.World;a=w.Hero;b=w.Seller;
        g.Focus(a.id,true);Key('o');Look(Town.Start);
        var goal=Town.Nearest(new Spot(-1.47f,-4.51f));
        TouchSpot(goal,Town.Height(goal));
        Check(a.manual && a.target.Distance(goal)<.04f && g.Following<0,"direct ground without a roof in the way");
        Reach(()=>!a.manual,"resume ordinary life");
        Check(a.pos.Distance(goal)<.05f && w.Possessing(a),"possession survives arrival");
        Key('m');
        var atlas=g.Hud.Find(u=>u.kind==0 && u.rgb==0x2b5049);
        Check(atlas.w>0,"map visible");
        var road=new Spot(22,3);
        Hit(g,atlas.x+(road.x+32)/91*atlas.w,atlas.y+(33-road.z)/60*atlas.h);
        Check(!g.MenuVisible && a.target.Distance(road)<.04f && a.manual,"atlas to street coordinates");
        Key('m');Tap("鍛冶場");
        Check(Has("現地を見る") && Has("リュネ周辺図") && !Has("装備の開発"),"map stays behind a site, role restrictions");
        Key(27);Check(Has("リュネ周辺図") && !Has("現地を見る"),"cancel goes back to map");
        Tap("鍛冶場");Tap("現地を見る");
        Check(w.Possessing(a) && a.target.Distance(road)<.04f && g.Following<0 &&
            Math.Abs(g.Camera.focus.X-Town.At(Place.Forge).x)<.01f,"look without changing the order");
        Key('f');Check(g.Following==a.id,"recenter after scouting");
        Key('m');Tap("浴場");Tap("入浴する");
        Check(a.plan==Intent.Bath && a.targetPlace==(int)Place.Bath && a.manual,"exact public facility");
        Reach(()=>a.inside==(int)Place.Bath,"walk in through door");
        Reach(()=>a.baths==1 && !a.manual,"finish bath");
        Key('f');Key(27);
        Check(!a.manual && w.Data.controlled<0,"release after task");

        g=new Game(Scenario.Village);w=g.World;a=w.Hero;b=w.Seller;
        g.Focus(b.id,true);Look(Town.Counter);
        TouchSpot(Town.Counter+new Spot(.8f,0),.92f);Tap("商品の仕入れ");
        Check(Has("町外へ発注　48 G") && !b.manual,"own stall accepts stock");
        Key(27);g.Focus(a.id,true);Look(Town.Counter);
        TouchSpot(Town.Counter+new Spot(.8f,0),.92f);Tap("この店で買い物");
        Check(Has("鉄の剣") && !Has("食材") && !Has("携帯食"),"clicked store only");
        Check(!w.DirectBuy(TradeGood.Ration,3) && !a.manual,"cannot buy the wrong specialty");
        w.SetAct(b,Intent.Rest,100);b.onDuty=false;
        var alt=w.Shop((int)Place.Armour);var merchant=w.PersonAt(alt.owner);
        merchant.pos=World.AtShop(alt.building);w.SetAct(merchant,Intent.Tend,100);
        int otherSales=alt.sales,cash=w.Wallet(a).gold;
        Frame();Tap("待ちに行く");
        Reach(()=>a.act==Intent.Wait,"wait specifically at named shop");
        Check(a.namedShop && !a.hasSword && w.Trading(alt),"do not substitute open merchant");
        resume=Clone(w);
        Check(resume.Hero.namedShop && resume.Hero.targetPlace==3,"specific order saved");
        Reach(()=>!a.manual,"leave when the owner does not return");
        Check(!a.hasSword && w.Wallet(a).gold==cash && alt.sales==otherSales,"expired order cannot spend elsewhere");
        b.pos=Town.Vendor;w.SetAct(b,Intent.Tend,90);
        Check(w.DirectBuy(TradeGood.Sword,3),"request a named purchase");
        Reach(()=>!a.manual,"completion resumes daily life");
        Check(a.equipped && w.Data.shop.sales==1 && w.Wallet(a).gold==cash-w.Data.shop.price,"one exact charge");
        var smith=w.PersonAt(3);
        g.Focus(smith.id,true);Key('o');Look(Town.At(Place.Forge));
        TouchSpot(new Spot(Village.HotBar.X,Village.HotBar.Z),Village.HotBar.Y);Tap("装備の開発");Tap("開発する");
        Check(smith.smithy?.project==TradeGood.SteelBlade && smith.manual,"anvil click begins design");
        Reach(()=>smith.smithy.progress==1,"first part saved",80);
        if(!smith.manual)
        {
            Check(w.Wallet(smith).gold<12,"a household can run short between operations");
            w.Wallet(smith).Credit(180);
            Key('a');Tap("装備の開発");Tap("再開する");
        }
        Reach(()=>smith.smithy.Learned(TradeGood.SteelBlade) && !smith.manual,"all operations complete",100);
        Check(w.Possessing(smith),"work done, remain attached");

        g=new Game(Scenario.Kingdom);w=g.World;
        var guard=w.Captain;var court=CastlePlan.Royal;
        g.Focus(guard.id,true);Key('o');Look(court.training);
        TouchSpot(court.TargetFace,1.22f);Tap("的を斬る稽古をする");
        Reach(()=>TargetDrill.At(guard,court),"physical sword drill");
        Check(guard.manual && !w.CanDrill(guard,CastlePlan.Black),"own court");
        Reach(()=>!guard.manual,"end of guard shift");
        var king=w.King;
        g.Focus(king.id,true);Look(court.throne);
        TouchSpot(court.throne,1.58f);Tap("玉座に座る");
        Reach(()=>king.Reached && king.Ground.Distance(court.throne)<.24f,"take the throne");
        Key('m');Tap("王城の軍議卓");Tap("軍議卓を開く");
        Check(g.MenuVisible && g.Hud.Any(i=>i.text?.Contains("軍議")==true),"council from atlas");
        Key(27);
        g=new Game(Scenario.Expedition);w=g.World;a=w.Hero;
        g.Focus(a.id,true);
        Reach(()=>a.party>=0,"automatic departure while attached",45);
        var destination=a.target;
        Check(!w.Direct(Town.Start) && !w.DirectAction(Intent.Work) && !w.DirectSite((int)Place.Bath,Intent.Bath) &&
              !a.manual && a.target.Distance(destination)<.01f && w.Possessing(a),"a solo order cannot break an expedition");
        g=new Game(Scenario.Village);w=g.World;
        w.Data.living=true;a=w.Hero;var ally=w.Mage;var foe=w.PersonAt(4);var second=w.PersonAt(5);
        var party=new[]{a,ally,foe,second};
        for(int i=0;i<4;i++)
        {
            var p=party[i];p.ClearApproach();p.pos=Town.Trail+new Spot(i%2==0?-.9f:.9f,i<2?-.71f:.71f);
            w.SetAct(p,Intent.Rest,30);
        }
        var fight=w.BeginEncounter(new[]{a.id,ally.id},new[]{foe.id,second.id});
        Check(fight!=null,"test skirmish");
        g.Focus(a.id,true);Look(Town.Trail);Touch(second);Tap("優先して攻撃する");
        Check(a.order==Order.Attack && a.orderTarget==second.id && !w.CommandAt(w.Seller.id),"target restricted to encounter");
        Reach(()=>a.enemy==second.id,"pursue the selected threat",3);
        var saved=Clone(w);Check(saved.Hero.orderTarget==second.id,"combat target in save");
        Touch(ally);Tap("この仲間を守る");
        Check(a.order==Order.Defend && a.orderTarget==ally.id,"protect a selected ally");
        foe.enemy=ally.id;second.enemy=a.id;a.readyAt=w.Now;
        Reach(()=>a.enemy==foe.id,"intercept attacker",4);
        Tap("おまかせ");
        Check(a.orderTarget<0 && a.order==Order.Auto,"default tactics clear target");
        w.Down(second);Check(!w.CommandAt(second.id),"no orders against a fallen foe");
        Check(w.CommandAt(foe.id),"another enemy");
        w.Down(foe);w.ResolveEncounter(fight);
        Check(a.orderTarget<0 && w.Possessing(a) && !a.manual,"no stale combat target");
        Console.WriteLine("Click commands • passive control, speech, ground, atlas, doors, named store, stock, forge, training, throne, attack and guard passed");
    }
}
