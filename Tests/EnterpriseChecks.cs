using System;
using System.Linq;
using Lune;
using Lune.Play;

static partial class Program
{
    static void Press(Game game,int key)
    {
        game.Input(5,0,0,0,key);game.Frame(0,1024,680);
    }
    static void Hit(Game game,float x,float y)
    {
        game.Input(1,x,y,0,0);game.Input(2,x,y,0,0);game.Frame(0,1024,680);
    }
    static void TapLabel(Game game,string text)
    {
        var match=game.Hud.Find(e=>e.kind==1 && e.text==text);
        Check(match.text!=null,"button "+text+" in "+string.Join(" ",game.Hud.Where(e=>e.kind==1).Select(e=>e.text)));
        Hit(game,match.x+match.w*.5f,match.y+match.h*.5f);
    }

    static void SmithingChecks()
    {
        var game=new Game(Scenario.Village);
        var w=game.World;
        // Reserve the prototypes for the manual test, then exercise AI buyers separately.
        w.Data.shop.closed=w.Shop(15).closed=true;
        var p=w.PersonAt(3);w.Wallet(p).Credit(500);p.levels[(int)Profession.Smith]=1;
        Check(w.Possess(p.id) && !w.DirectDesign(TradeGood.MoonBlade) &&
            !w.DirectDesign(TradeGood.Armour),"skill and recipe limits");
        Press(game,'a');TapLabel(game,"装備の開発");TapLabel(game,"開発する");
        Check(p.act==Intent.Travel && p.smithy?.project==TradeGood.SteelBlade,"workshop instruction");
        for(int i=0;i<90*World.Hz && p.smithy.progress==0;i++)w.Step();
        Check(p.smithy.progress==1 && p.Finished(TradeGood.SteelBlade)==0 && p.act==Intent.Forge,"one operation is not a finished piece");
        var mid=w.Data.CopyForSave();
        var replay=Clone(w);
        Tick(replay,60);
        Check(replay.PersonAt(3).Finished(TradeGood.SteelBlade)==1 &&
            mid.people[3].smithy.progress==1 && mid.people[3].Finished(TradeGood.SteelBlade)==0,"smithing progress saved by value");
        Tick(w,60);
        Check(p.smithy.Learned(TradeGood.SteelBlade) && p.Finished(TradeGood.SteelBlade)==1 && p.smithy.project==0 &&
            w.Data.journal.Count(e=>e.fact==Fact.Skill && e.line.Contains("鋼の剣"))==1,"design created once");
        Check(w.DirectDesign(TradeGood.SteelBlade),"repeat production");
        Tick(w,60);
        Check(p.Finished(TradeGood.SteelBlade)==2 && p.smithy.Steps(TradeGood.SteelBlade)==1,"repeat takes just one operation");
        var s=w.Data.shop;s.closed=false;
        const TradeGood blade=TradeGood.SteelBlade;
        w.Wallet(w.Seller).gold=250;
        Check(w.Possess(w.Seller.id) && !w.Import(s,blade,1),"developed gear is local");
        Press(game,'a');TapLabel(game,"商品の仕入れ");TapLabel(game,"開発装備へ");
        TapLabel(game,p.name+"から即納  70 G");
        Check(s.Count(blade)==1 && p.Finished(blade)==1 && w.Wallet(w.Seller).gold==180,"design sold wholesale");
        Check(w.Possess(w.Hero.id),"customer takes control");
        w.SetAct(w.Seller,Intent.Tend,100);w.Seller.pos=World.AtShop(s.building);w.Seller.Stay();
        var buyer=w.Hero;
        buyer.pos=World.CounterAt(s);buyer.Stay();buyer.hasSword=buyer.equipped=true;
        w.Wallet(buyer).gold=300;
        int before=w.Power(buyer),price=s.Price(blade);
        Press(game,'a');TapLabel(game,"買い物に行く");TapLabel(game,"開発装備へ");TapLabel(game,"店へ行く");
        Tick(w,10);
        Check(s.Count(blade)==0 && buyer.BladeBonus==2 && buyer.swordTier==1 && buyer.BladeName=="鋼の剣" &&
            w.Wallet(buyer).gold==300-price && w.Power(buyer)==before+4,"upgrade replaces previous sword on site");
        Check(!w.DirectBuy(TradeGood.Sword) && !w.DirectBuy(blade),"no accidental downgrades or duplicates");
        var fresh=new World(Scenario.Village);
        var old=fresh.Data.shop;
        Array.Resize(ref old.amounts,5);Array.Resize(ref old.prices,5);
        Array.Resize(ref old.inbound,5);Array.Resize(ref old.due,5);Array.Resize(ref old.sold,5);
        old.inbound[0]=2;old.due[0]=World.DayTicks;
        var migrated=Clone(fresh);
        Check(migrated.Data.shop.inbound[0]==2 && migrated.Data.shop.due[0]==World.DayTicks &&
           migrated.Data.shop.Price(blade)==118 && migrated.Data.shop.Count(blade)==0,"old stocks migrate");
        var alone=new World(Scenario.Village);
        Tick(alone,World.DayTicks*3d/World.Hz);
        Check(alone.Living.Any(a=>a.smithy?.Learned(blade)==true),"autonomous invention");
        Check(alone.Data.journal.Any(e=>e.fact==Fact.Supply && e.line.Contains("鋼の剣")),"autonomous stock");
        var outfitter=new World(Scenario.Expedition);
        var customer=outfitter.Hero;var equipment=outfitter.Data.shop;
        var seller=outfitter.Seller;
        outfitter.Data.living=true;
        customer.food=2;customer.dream=Dream.DefeatKing;customer.nextWork=long.MaxValue;
        customer.nextSupply=customer.nextTrip=0;customer.hasSword=customer.equipped=true;
        customer.dirty=customer.bored=customer.lonely=customer.tired=customer.homesick=customer.hunger=customer.bladder=0;
        customer.pos=Town.Start;customer.ClearApproach();outfitter.SetAct(customer,Intent.Rest,.10f);
        seller.pos=Town.Vendor;seller.ClearApproach();outfitter.SetAct(seller,Intent.Tend,60);seller.onDuty=true;
        outfitter.Wallet(customer).gold=750;
        equipment.Change(TradeGood.MoonBlade,1);equipment.Change(TradeGood.MoonPlate,1);
        var gold=outfitter.Wallet(customer).gold;
        int expected=gold-equipment.Price(TradeGood.MoonPlate)-equipment.Price(TradeGood.MoonBlade);
        for(int frame=0;frame<60*World.Hz && (customer.swordTier!=2 || customer.armourTier!=2);frame++)outfitter.Step();
        Check(customer.swordTier==2 && customer.armourTier==2 && customer.equipped && equipment.sales==2 &&
            outfitter.Wallet(customer).gold==expected,"an adventurer outfits both slots before leaving "+customer.act+" "+customer.plan+" "+customer.swordTier+"/"+customer.armourTier);
        var loaded=Clone(outfitter).Hero;
        Check(loaded.PlateName=="月白の鎧" && loaded.BladeName=="月白の剣" && !loaded.Improves(TradeGood.SteelPlate),"top-tier equipment persists");
        var diary=new Game(Scenario.Village);
        diary.SetWorld(outfitter);
        Press(diary,'p');TapLabel(diary,customer.name);
        Check(diary.Hud.Any(u=>u.text=="装備　月白の剣・月白の鎧"),"life record names both upgrades");
        int Damage(int sword,int plate)
        {
            var match=new World(Scenario.Expedition);
            var a=match.Hero;var defender=match.Mage;
            match.Data.living=true;
            a.ClearApproach();a.pos=Town.Trail;a.hasSword=a.equipped=true;a.swordTier=sword;a.traits[9]=0;
            defender.ClearApproach();defender.pos=a.pos+new Spot(1,0);defender.hasArmour=true;defender.armourTier=plate;
            match.BeginEncounter(new[]{a.id},new[]{defender.id});
            a.castingAt=defender.id;a.technique=AttackKind.Cut;a.resolveAt=match.Now+1;
            int start=defender.hp;
            for(int f=0;f<7 && defender.hp==start;f++)match.Step();
            return start-defender.hp;
        }
        int basic=Damage(0,0);
        Check(basic>2 && Damage(1,0)==basic+2 && Damage(2,0)==basic+4 &&
            Damage(0,1)==basic-1 && Damage(0,2)==basic-2,"materials affect real damage at equal stats and seed");
        Console.WriteLine("Smithing • invention, repeat, merchant, gear, autonomy and legacy stock passed");
    }

    // The path described in the guide must work in a fresh story, with the
    // original balances, employees, inventories and decisions all in play.
    static void WorkshopWalkthrough()
    {
        var game=new Game(Scenario.Village);
        var w=game.World;
        var smith=w.PersonAt(3);var shop=w.Data.shop;
        const TradeGood blade=TradeGood.SteelBlade;
        void Tap(string label)=>TapLabel(game,label);
        void Occupy(Person p)
        {
            Press(game,'p');Tap(p.name);Tap("憑依");
            Check(w.Possessing(p) && !p.manual && game.Following==p.id,"link via census "+p.name);
            Press(game,'a');
        }
        Occupy(smith);Tap("装備の開発");Tap("開発する");
        int cost=Equipment.Material(blade)*2;
        for(int i=0;i<100*World.Hz && smith.manual;i++)w.Step();
        Check(smith.smithy?.Learned(blade)==true && smith.Finished(blade)==1,
            "actual story 05 smith can finish with initial resources: "+w.Now+" "+w.Wallet(smith).gold+" "+smith.smithy?.progress);
        var time=w.Now;
        Occupy(w.Seller);Tap("商品の仕入れ");Tap("開発装備へ");
        int stock=shop.Count(blade),gold=w.Wallet(w.Seller).gold;
        int unit=World.Wholesale(blade);
        Tap(smith.name+"から即納  "+unit+" G");
        Check(shop.Count(blade)==stock+1 && w.Wallet(w.Seller).gold==gold-unit &&
            smith.Finished(blade)==0,"completed item delivered and paid for in story 05");
        Press(game,27);
        Occupy(smith);
        Tap("買い物に行く");Tap("開発装備へ");
        Check(game.Hud.Any(u=>u.text==w.Seller.name) && game.Hud.Any(u=>u.text==shop.Price(blade)+" G"),
            "the product is visible on the customer side at retail price");
        Console.WriteLine($"Story 05 • {smith.name}, {cost} G, first delivery at {time/(float)World.Hz}s to {w.Seller.name} for {unit} G, shelf price {shop.Price(blade)} G");
    }

    static void EnterpriseChecks()
    {
        var game=new Game(Scenario.Village);
        var w=game.World;
        var shop=w.Data.shop;
        var owner=w.Seller;
        var smith=w.Supplier(TradeGood.Sword);
        var cash=w.Wallet(owner);int bank=w.Wallet(smith).gold;
        Check(!w.OrderForShop(TradeGood.Sword,1),"no control");
        Check(w.Possess(owner.id),"merchant available");
        Check(!w.OrderForShop(TradeGood.Sword,0) && !w.OrderForShop(TradeGood.Sword,-1) &&
            !w.OrderForShop(TradeGood.Armour,100) && !w.OrderForShop(TradeGood.Groceries,1) &&
            !w.OrderForShop(TradeGood.Sword,3,smith.id) && !w.OrderForShop(TradeGood.Sword,1,owner.id) &&
            !w.OrderForShop((TradeGood)99,2) && cash.gold==160,"invalid quantities and suppliers");
        Press(game,'a');TapLabel(game,"商品の仕入れ");TapLabel(game,"＋");
        TapLabel(game,smith.name+"から即納  96 G");
        Check(shop.swords==3 && smith.goodsCrafted==0 && w.Wallet(smith).gold==bank+96 &&
            cash.gold==64 && shop.outlay==96,"buy local stock");
        TapLabel(game,"町外へ発注　48 G");
        Check(cash.gold==16 && shop.inbound[0]==1 && shop.swords==3 && shop.outlay==144 &&
            !w.OrderForShop(TradeGood.Armour,1) && !w.OrderForShop(TradeGood.Sword,1),
            "prepaid delivery and no overdraw or duplicate");
        w=Clone(w);shop=w.Data.shop;
        w.Data.tick+=World.DayTicks;w.Unload(shop);w.Unload(shop);
        Check(shop.swords==4 && w.Wallet(w.Seller).gold==16 && shop.inbound[0]==0,"resume pending delivery once");
        Check(w.Possess(w.Shop(2).owner) && w.OrderForShop(TradeGood.Groceries,3) &&
            !w.OrderForShop(TradeGood.Sword,1),"food shop specialties");
        w.Shop(2).closed=true;
        Check(!w.OrderForShop(TradeGood.Ration,1),"closed shop cannot order");
        SmithingChecks();
        WorkshopWalkthrough();
        Console.WriteLine("Wholesale • local and outside stock, ownership, funds and delivery passed");
    }
}
