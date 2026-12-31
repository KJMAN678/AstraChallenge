using System;
using System.Linq;
using System.IO;
using Lune;
using Lune.Play;

static partial class Program
{
    static void ProvisionChecks()
    {
        var g=new Game(Scenario.Expedition);
        var w=g.World;var hero=w.Hero;
        const int width=800,height=530;
        void Step(double n=0)=>g.Frame(n,width,height);
        void Tap(string label,int skip=0)
        {
            var u=g.Hud.Where(e=>e.text==label).Skip(skip).FirstOrDefault();
            Check(u.text!=null,"goods list button "+label);
            foreach(int i in new[]{1,2})g.Input(i,u.x+u.w*.5f,u.y+u.h*.5f,0,0);
            Step();
        }
        void Open(){g.Input(5,0,0,0,'a');Step();Tap("買い物に行く");}
        Step();Check(w.Possess(0),"watch the buyer");
        Open();Tap("店へ行く",1);
        Check(hero.act==Intent.Travel && hero.shopping==TradeGood.Armour && w.Wallet(hero).gold==100,"no remote purchase");
        Step(26);
        Check(hero.manual && hero.hasArmour && w.Wallet(hero).gold==32 && w.Shop(15).Count(TradeGood.Armour)==2,"ownership after seller interaction");
        Open();Check(g.Hud.Any(c=>c.text=="予算不足") && g.Hud.Any(c=>c.text=="所持済み"),"current stock and budget");
        Tap("店へ行く");Step(23);
        Check(hero.remedies==1 && w.Wallet(hero).gold==20,"medicine from shop");
        w.Release();
        var encounter=w.BeginEncounter(new[]{0},new[]{15});
        Check(encounter!=null,"enter skirmish");
        hero.hp=12;hero.readyAt=w.Now;
        Check(w.UseRemedy(hero) && hero.remedies==0 && hero.hp==40 && !w.UseRemedy(hero),"one real dose");
        w=new World(Scenario.Expedition);hero=w.Hero;var mage=w.Mage;
        var leader=w.Gather(hero,Mission.Woods);
        Check(w.Invite(leader,mage)&&w.Dispatch(leader),"travel in company");
        hero.hunger=.92f;hero.food=0;mage.pos=hero.pos;mage.food=1;mage.hunger=.24f;
        Check(w.TravelNeed(hero)==FieldNeed.Eat && w.EatOnRoad(hero) && mage.food==0 && hero.food==0,"borrow a single ration");
        hero.hunger=.93f;Check(w.TravelNeed(hero)==FieldNeed.Return,"return without supplies");
        hero.courage=.25f;var careful=w.ExpeditionRisk(hero,Mission.Castle);
        Check(hero.Traits.Contains("慎重") && careful.reason.Contains("慎重"),"risk context and cautious trait");
        hero.courage=.82f;var brave=w.ExpeditionRisk(hero,Mission.Castle);
        Check(hero.Traits.Contains("勇敢") && brave.reason.Contains("勇敢") && brave.score>careful.score+.2f,"risk scored with courage");
        Console.WriteLine("Provisions • in-person shopping, cost, armour, first aid, ration sharing, bravery and supply risk passed");
    }
    static void RecoveryChecks()
    {
        string directory=Path.Combine(Path.GetTempPath(),"Lune.Records."+Guid.NewGuid().ToString("N"));
        try
        {
            var files=new Archive(directory);
            var g=new Game(Scenario.Kingdom){Saves=files};
            Check(g.Save(Archive.Quick),"first backup source");
            g.Frame(11.45,960,600);var second=g.World.Now;
            Check(g.Save(Archive.Quick),"second intact primary");
            var invalid=g.Snapshot();
            invalid.town.shop.owner=g.World.Count+1;
            files.Write(Archive.Quick,invalid);
            Check(g.Load(Archive.Quick) && g.World.Now==second && g.World.Data.shop.owner==1,"bad shop index in valid json");
            g.Frame(4,960,600);Check(g.Save(Archive.Quick),"save after fallback");
            File.WriteAllText(files.PathFor(Archive.Quick),"broken primary");
            Check(g.Load(Archive.Quick) && g.World.Now==second,"recovered save cannot replace a good backup with damaged primary");
            void CheckBad(Action<State> change)
            {
                var fresh=new World(Scenario.Kingdom);
                change(fresh.Data);
                bool rejected=false;
                try{_=new World(fresh.Data);}catch(ArgumentException){rejected=true;}
                Check(rejected,"structural fault rejected");
            }
            CheckBad(state=>state.journal[0].id=2);
            CheckBad(state=>state.people[5].inside=234);
            CheckBad(state=>state.stalls[0].amounts=new int[2]);
            CheckBad(state=>state.people[7].traits=null);
            CheckBad(state=>state.people[7].family=-1);
            CheckBad(state=>state.people[5].spouse=5);
            CheckBad(state=>state.army.ruler=9999);
            CheckBad(state=>state.people[3].battle=0);
            CheckBad(state=>state.newHomes=444);
            CheckBad(state=>state.works.Add(new Restoration{site=999}));
            Console.WriteLine("Recovery • valid JSON with broken references, second corruption after recovery and 10 structural failures passed");
        }
        finally{if(Directory.Exists(directory))Directory.Delete(directory,true);}
    }
}
