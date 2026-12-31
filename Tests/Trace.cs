using System;
using System.Globalization;
using Lune;

static partial class Program
{
    static int Trace(string[] args)
    {
        var s=Enum.Parse<Scenario>(args[1],true);
        var w=new World(s);
        if(args.Length>4)w=w.Towns[int.Parse(args[4])];
        int id=args.Length>2?int.Parse(args[2]):-1;
        double seconds=args.Length>3?double.Parse(args[3],CultureInfo.InvariantCulture):900;
        for(int i=0;i<seconds*World.Hz;i++)
        {
            w.Step();
            for(int j=0;j<w.Count;j++)
            {
                Person a=w.PersonAt(j);
                if(a.begun==w.Now && (id<0||id==j))
                    Console.WriteLine($"{w.Now/(float)World.Hz,8:0.00} {a.id,2} {a.name,-7} {a.act,-9} {a.pos} -> {a.target} site={a.inside} hp={a.hp} gold={w.Wallet(a).gold}");
            }
        }
        foreach(var e in w.Data.journal)Console.WriteLine($"{e.time/(float)World.Hz:0.00} {e.line}");
        return 0;
    }
}
