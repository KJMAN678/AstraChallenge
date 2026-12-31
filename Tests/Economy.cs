using System;
using System.Linq;
using System.Collections.Generic;
using Lune;

static partial class Program
{
    static int Economy(string[] args)
    {
        int years=int.Parse(args[1]);
        var w=new World(Scenario.Kingdom,args.Length>2?int.Parse(args[2]):91623);
        long lastNet=0;
        Console.WriteLine("yr living cash(gross) spendable empty_estates median poorest richest noIncome shortages sales spend imports cashFlow");
        var income=new Dictionary<int,int>();
        IEnumerable<Purse> Families()=>w.Living.Where(p=>!p.IsCreature).Select(p=>w.Wallet(p)).Distinct();
        for(int yr=0;yr<=years;yr++)
        {
            if(yr!=0)Tick(w,World.YearTicks/(double)World.Hz);
            var wallets=Families().OrderBy(p=>p.gold).ToArray();
            long gross=w.Data.purses.Sum(p=>(long)p.gold),liquid=wallets.Sum(p=>(long)p.gold);
            int flat=wallets.Count(p=>p.earned==income.GetValueOrDefault(p.id));
            Console.WriteLine($"{yr,3}{w.Living.Count,6}{gross,12}{liquid,10}{gross-liquid,11}{wallets[wallets.Length/2].gold,7}"+
                $"{wallets[0].gold,7}{wallets.Last().gold,9}{flat,6}{w.Data.shortages,8}"+
                $"{w.Data.stalls.Sum(s=>s.revenue)+w.Data.shop.revenue,10}"+
                $"{w.Data.purses.Sum(p=>(long)p.spent),10}{w.Data.importsMoney,9}{gross-lastNet,10}");
            lastNet=gross;
            foreach(var p in wallets)income[p.id]=p.earned;
        }
        foreach(var wallet in Families().OrderByDescending(p=>p.gold))
        {
            Console.WriteLine($"{wallet.id,3} {wallet.housing,-8} G {wallet.gold,7} +{wallet.earned,-8} -{wallet.spent,-8} pantry {wallet.pantry,3} "+
                string.Join(", ",w.Living.Where(p=>p.family==wallet.id).Select(p=>$"{p.JobName} {p.age}/L{p.Level} x{p.tasks}")));
        }
        foreach(var shop in w.Data.stalls.Prepend(w.Data.shop))
        {
            var owner=w.PersonAt(shop.owner);
            Console.WriteLine($"  market {shop.building,2} family {owner?.family,3} net {shop.revenue-shop.outlay,6} sales {shop.sales} "+
                string.Join(", ",Enum.GetValues<TradeGood>().Where(g=>shop.Carries(g)).Select(g=>$"{g}: {shop.Count(g)}@{shop.Price(g)} G")));
        }
        return 0;
    }
}
