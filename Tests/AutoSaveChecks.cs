using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections;
using System.Reflection;
using Lune;
using Lune.Play;

static partial class Program
{
    // Fail tests if new reference-type fields point back to the running simulation.
    static void CheckCopy(object a,object b)
    {
        if(a==null || a is string || a.GetType().IsValueType)return;
        if(a is Entry || a is Recollection || a is Shipment || a is Statement)return;
        if(b==null || ReferenceEquals(a,b))throw new Exception("Mutable reference in freeze: "+a.GetType().Name);
        if(a is IList x && b is IList y)
        {
            if(x.Count!=y.Count)throw new Exception("Unequal list in freeze");
            for(int i=0;i<x.Count;i++)CheckCopy(x[i],y[i]);
        }
        else foreach(var field in a.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public))
            if(!field.FieldType.IsValueType)CheckCopy(field.GetValue(a),field.GetValue(b));
    }
    static void AutoSaveChecks()
    {
        string folder=Path.Combine(Path.GetTempPath(),"Lune.Auto."+Guid.NewGuid().ToString("N"));
        var disk=new Archive(folder);
        var g=new Game(Scenario.Provinces){Saves=disk};
        string JsonState(Snapshot state)=>JsonSerializer.Serialize(state,Json);
        try
        {
            Directory.CreateDirectory(folder);
            Tick(g.World,155);
            var view=g.Snapshot();
            var frozen=view.Freeze();
            CheckCopy(view,frozen);
            string expected=JsonState(view);
            Check(JsonState(frozen)==expected,"no fields lost on snapshot");
            string previous=Path.Combine(folder,Archive.Auto+".json");
            Tick(g.World,68);
            Check(JsonState(frozen)==expected && JsonState(view)!=expected,"snapshot stays still during siege and reconstruction");
            File.WriteAllText(previous,expected);
            Check(disk.Has(Archive.Auto) && disk.Label(Archive.Auto)!="空き" && g.Load(Archive.Auto),"old uncompressed slots work");
            Check(g.BeginAutoSave() && !g.BeginAutoSave(),"one writer per game");
            Tick(g.World,257);
            Check(JsonState(frozen)==expected,"a detached world has no shared mutable fields");
            Check(g.FinishAutoSave() && !g.AutoSaving,"finish first write");
            var verify=disk.Read(Archive.Auto,out bool backup);
            Check(!backup && JsonState(verify)==expected,"snapshot contains pre-advance state");
            Check(File.ReadAllText(previous)==expected && new FileInfo(disk.PathFor(Archive.Auto)).Length<new FileInfo(previous).Length,
                "compression retains old uncompressed save");
            File.WriteAllText(disk.PathFor(Archive.Auto),"interrupted");
            Check(g.Load(Archive.Auto) && JsonState(g.Snapshot())==expected,"recover from old version if first compressed write damaged");
            g.Frame(179.9,990,650);Check(!g.AutoSaving,"before three minutes");
            g.Frame(.105,990,650);Check(g.AutoSaving,"autosave is asynchronous");
            long captured=g.World.Now;
            Tick(g.World,7);
            Check(g.Load(Archive.Auto) && !g.AutoSaving && g.World.Now==captured,"pending writer drained before reload");
            Check(g.BeginAutoSave(),"queue before quit");
            Tick(g.World,20);
            g.Input(6,0,0,0,0);
            var final=disk.Read(Archive.Auto,out backup);
            Check(!backup && final.town.tick==g.World.Now && !g.AutoSaving,"quit flushes most recent state");
            Check(!Directory.EnumerateFiles(folder,"*.tmp").Any(),"no partial writes left behind");
            var blocked=new Archive(previous);
            g.Saves=blocked;
            Check(g.BeginAutoSave() && !g.FinishAutoSave() && !g.AutoSaving,"disk error clears pending write and reports to main thread");
            g.Saves=disk;
            Check(g.BeginAutoSave() && g.FinishAutoSave(),"retry works after IO failure");
            Console.WriteLine("Autosave • detached 6-town state, gzip migration, damaged first save, reload, quit, retry and no double writes passed");
        }
        finally
        {
            g.FinishAutoSave();
            if(Directory.Exists(folder))Directory.Delete(folder,true);
        }
    }
}
