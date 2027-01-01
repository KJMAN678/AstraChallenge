using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Lune;
using Lune.Play;

static partial class Program
{
    static void Archiving()
    {
        string scratch=Path.Combine(Path.GetTempPath(),"Lune.Test."+Guid.NewGuid().ToString("N"));
        string Fingerprint(Game game)=>JsonSerializer.Serialize(game.World.Data,Json);
        try
        {
            var disk=new Archive(scratch);
            var g=new Game(Scenario.Morning){Saves=disk};
            void Step(double t)=>g.Frame(t,1200,750);
            Step(6.331);
            g.World.Hero.favorite=true;g.Focus(0,true);g.clock.Rate=5;
            Check(g.Save(Archive.Quick),"manual save");
            var original=Fingerprint(g);
            double pause=g.clock.Remainder;
            Step(3.334);
            var after=Fingerprint(g);
            Check(g.Load(Archive.Quick),"read existing record");
            Check(g.Following==0 && pause==g.clock.Remainder && g.clock.Rate==5,"restore camera and clock");
            Check(Fingerprint(g)==original,"atomic world snapshot");
            Step(3.334);Check(Fingerprint(g)==after,"resume mid exchange once");
            Check(g.Save(Archive.Quick),"new replaces old");
            File.WriteAllText(disk.PathFor(Archive.Quick),"{");
            Check(g.Load(Archive.Quick) && Fingerprint(g)==original,"fallback to previous good save");
            g.Focus(2,true);g.World.Direct(Town.Inn);
            g.Input(6,0,0,0,0);
            Check(disk.Has(Archive.Auto),"quit autosave");
            var manual=Fingerprint(g);Step(7);
            Check(g.Load(Archive.Auto)&& Fingerprint(g)==manual && g.World.Data.controlled==2,"control, route, money and ids persist");
            Check(!g.Load(Archive.Before) && Fingerprint(g)==manual,"missing file changes nothing");
            // Recreate the two save layouts from before following and possession merged.
            g.World.Data.guided=false;
            Check(g.Save(Archive.Before) && g.Load(Archive.Before) && g.World.Data.guided && g.World.Mage.manual,
                "old manual direction in progress");
            Tick(g.World,12);
            Check(g.World.Possessing(g.World.Mage) && !g.World.Mage.manual && g.Following==2,
                "legacy control resumes autonomous behaviour on arrival");
            g.World.Release();
            Check(g.Save(Archive.Before) && g.Load(Archive.Before) && g.World.Possessing(g.World.Mage) &&
                g.Following==2 && !g.World.Mage.manual,"old camera-only save attaches passively");
            Console.WriteLine("Archive • mid-sale, paths, auto/manual slots, corrupted primary recovery passed");
        }
        finally{if(Directory.Exists(scratch))Directory.Delete(scratch,true);}
    }
}
