using System;
using System.Linq;
using System.Text.Json;
using System.IO;
using Lune;
using Lune.Play;

static partial class Program
{
    static void RegionalChecks()
    {
        string folder=Path.Combine(Path.GetTempPath(),"Lune.Provinces."+Guid.NewGuid().ToString("N"));
        var disk=new Archive(folder);
        var g=new Game(Scenario.Provinces);
        void Step(double seconds=0)=>g.Frame(seconds,800,530);
        void Key(int k){g.Input(5,0,0,0,k);Step();}
        void Tap(string key)
        {
            var u=g.Hud.FirstOrDefault(c=>c.kind==1 && c.text==key);
            Check(u.text!=null,"region button "+key);
            foreach(int kind in new[]{1,2})g.Input(kind,u.x+u.w*.5f,u.y+u.h*.5f,0,0);
            Step();
        }
        try
        {
            var capital=g.World;
            Check(capital.Population==400 && capital.Towns.Count==6 && capital.Towns.Count(t=>t.IsRealm)==1,"400 people, one crown");
            var town=capital.Towns[1];
            var order=capital.Data.freight.First();
            var bakery=capital.Shop((int)Place.Bakery);
            var neighbour=town.Shop(2);
            Check(order.units==18 && order.value==54 && order.source==1 &&
                order.vendor==neighbour.owner && order.customer==bakery.owner && order.due==World.DayTicks,"request names the source household");
            Check(neighbour.Count(TradeGood.Groceries)==36+190-18 && bakery.Count(TradeGood.Groceries)==36 &&
                bakery.inbound[1]==18 && town.Data.tradeRevenue==54 && capital.Data.importsMoney==0,"shipment held in transit");
            Check(capital.Wallet(capital.PersonAt(order.customer)).gold==67 && town.Wallet(town.PersonAt(order.vendor)).gold==175,"balanced wholesale payment");
            Check(!capital.Import(bakery,TradeGood.Groceries,18),"one inbound per product");
            Step(3.231);
            double fraction=g.clock.Remainder;long now=capital.Now;
            g.clock.Rate=5;Key(' ');
            g.World.Possess(1);Key('m');Tap("広域図   B");Tap(town.RegionName);
            Check(g.World==town && capital.Data.controlled==-1 && !capital.Seller.manual,"move and release");
            Check(g.clock.Rate==0 && g.clock.Remainder==fraction && town.Now==now,"no calendar skips on transfer");
            Key(' ');Step(1);
            Check(g.clock.Rate==5 && town.Now==now+5*World.Hz && town.Towns.All(t=>t.Now==town.Now),"resume speed and remote tick");
            Key(' ');Key('b');Tap("交易の記録");Tap(capital.RegionName);
            Check(g.World==capital && g.Following==order.customer,"jump to the correct consumer");
            town.PersonAt(3).favorite=true;
            town.Note(Fact.Goal,town.PersonAt(3),"旅への決意を固めた。");
            Step();Tap(town.RegionName+" のしらせ");
            Check(g.World==town && g.Following==3,"alert links between districts");
            capital.Note(Fact.Raid,capital.Hero,"森の方角から襲撃。").place=Town.At(Place.Forge);
            Step();Tap(capital.RegionName+" のしらせ");
            Check(g.World==capital && g.Following<0,"raid from outside capital");
            g.VisitRegion(3,false);g.Saves=disk;
            Step();g.clock.Rate=10;
            Check(g.Save(Archive.Auto),"write all districts");
            Step(90);
            string Hash(World w)=>JsonSerializer.Serialize(w.Towns.Select(t=>t.Data).ToArray(),Json);
            string end=Hash(g.World);
            Check(g.World.Towns.All(t=>t.Now==capital.Now) && capital.Data.imports>=18,"cargo received while away");
            Check(g.Load(Archive.Auto) && g.World.Region==3 && g.World.Towns[1].PersonAt(3).favorite,"preserve viewed district and favourites");
            Step(90);Check(Hash(g.World)==end,"same trade, birthdays and adventures after reload");
            var broken=g.Snapshot();
            broken.others.RemoveAt(1);disk.Write(Archive.Before,broken);
            Check(!g.Load(Archive.Before) && Hash(g.World)==end,"incomplete records do not replace active worlds");
            var damaged=g.Snapshot();
            damaged.others[0].tick++;disk.Write(Archive.Before,damaged);damaged.others[0].tick--;
            bool rejected=false;
            try{disk.Read(Archive.Before,out _);}catch(ArgumentException){rejected=true;}
            Check(rejected && Hash(g.World)==end,"mixed timestamps are rejected");
            var a=new World(Scenario.Provinces);var b=new World(Scenario.Provinces);
            Tick(a,130);Tick(b.Towns[3],130);
            Check(Hash(a)==Hash(b),"observed location does not affect the future");
            g.Saves=null;Key('n');Tap("星渡りの大陸");Step(.4);
            Check(g.World.Population==1200 && g.World.Towns.Count==16 && g.World.Towns.All(t=>t.Now==8),"1,200 simultaneous lives");
            Key('b');Tap(g.World.Towns[15].RegionName);Key('m');Tap("王都の魔王城");
            Check(g.World.Region==0 && !g.MenuVisible && g.Camera.focus.X>40,"return to unique citadel");
            Console.WriteLine("Regions • 400 / 1,200 lives, trade, remote AI, history, notifications, camera, 6-town recovery and invalid region data passed");
        }
        finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
}
