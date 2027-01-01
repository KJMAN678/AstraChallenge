using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Lune;
using Lune.Art;
using Lune.Play;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

static class MetalPlayer
{
    [StructLayout(LayoutKind.Sequential)]
    struct Vertex { public V vertex,normal; public uint tint; }
    [StructLayout(LayoutKind.Sequential)]
    struct Instance { public int model,flags; public V position;public float scale;public Q rotation;public float brightness; }
    delegate void UpdateCallback(double dt,int w,int h);
    delegate void EventCallback(int mode,float x,float y,float delta,int key);
    [DllImport("LuneMac")]static extern int startLune(string shader,int width,int height,string output,int probe,int samples,UpdateCallback frame,EventCallback input);
    [DllImport("LuneMac")]static extern int addShape([In]Vertex[] v,int bytes,[In]int[] i,int n);
    [DllImport("LuneMac")]static extern void clearShapes();
    [DllImport("LuneMac")]static extern void displayShapes([In]float[] camera,[In]Instance[] p,int n);
    [DllImport("LuneMac")]static extern void submitUI(int kind,int color,float opacity,float x,float y,float w,float h,float r,int size,int align,string text);
    static readonly UpdateCallback frame=Update;
    static readonly EventCallback input=Input;
    static readonly Dictionary<Geo,int> ids=new Dictionary<Geo,int>();
    static Instance[] calls=new Instance[128];
    static int count,triangles;
    static readonly float[] lens=new float[64];
    static double initialTime,baselineTime;
    static string cameraOption,uiOption;
    static bool shot,first=true,reflect;
    static int bench,probe,rate=1,frames,who=-1;
    static int generation=-1;
    static Game game;
    static MacMusic music;
    static float uiScale=1;
    [DllImport("LuneMac")] static extern void scaleHUD(float scale);
    static string Resources()
    {
        var bin=Path.GetDirectoryName(Environment.ProcessPath);
        if(Path.GetFileName(bin)=="MacOS" && Path.GetFileName(Path.GetDirectoryName(bin))=="Contents")
            return Path.GetFullPath(Path.Combine(bin,"..","Resources"));
        return AppContext.BaseDirectory;
    }

    static int Main(string[] args)
    {
        string Find(string name,string fallback="")
        {
            int index=Array.IndexOf(args,"--"+name);
            return index>=0 && index+1<args.Length?args[index+1]:fallback;
        }
        string resources=Resources();
        if(Find("check")!="")return MacChecks.Run(Find("check"),resources);
        string outFile=Find("out");
        shot=outFile.Length>0;
        bench=int.Parse(Find("bench","0"));probe=int.Parse(Find("probe","0"));rate=int.Parse(Find("rate","1"));
        var config=(Scenario)Enum.Parse(typeof(Scenario),Find("scene","Morning"),true);
        string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string saves=Find("saves",Path.Combine(home,"Library","Application Support","AstraChallenge","LuneMetal"));
        bool interactive=!shot && probe==0 && bench==0 && saves!="off";
        game=new Game(config,interactive?saves:null);
        if(interactive)
        {
            game.Saves=new Archive(saves);
            if(Find("scene")=="")game.Load(Archive.Auto,true);
        }
        else if(shot && Find("ui")=="save" && Find("saves")!="" && saves!="off")game.Saves=new Archive(saves);
        if(Find("from")!="")
        {
            // Explicit, read-only load for reproducible long-run captures.
            if(!shot && probe==0 && bench==0)throw new ArgumentException("--from requires --out, --probe or --bench");
            var src=new Archive(Find("from"));
            var snapshot=src.Read(Archive.Auto,out bool fallback);
            game.SetWorld(snapshot.restored);
            game.Saves=null;
            config=game.World.Data.scene;
            baselineTime=game.World.Now/(double)World.Hz;
            Console.WriteLine($"Loaded {config} at {game.World.Date}, backup={fallback}, population={game.World.Population}");
        }
        if(Find("region")!="")game.VisitRegion(int.Parse(Find("region")),false);
        if(Find("ai")=="on")game.EnableLocal(true);
        reflect=Find("reflect")=="yes";
        who=int.Parse(Find("who","-1"));
        cameraOption=Find("camera");uiOption=Find("ui");
        initialTime=double.Parse(Find("time","0"),System.Globalization.CultureInfo.InvariantCulture);
        if(!shot && bench==0 && probe==0)music=new MacMusic(game.Music,resources,interactive?saves:null);
        else game.Music.Enable();
        string source=Path.Combine(resources,"Lune.metal");
        int w=int.Parse(Find("width",shot?"1600":"1280")),h=int.Parse(Find("height",shot?"1000":"800"));
        int status;
        try { status=startLune(source,w,h,outFile,probe,bench,frame,input); }
        finally { music?.Dispose();game.FinishAutoSave(); }
        if(bench>0)Console.WriteLine($"Scene {config}, alive {game.World.Population} in {game.World.Towns.Count} towns, local {game.World.Living.Count}, {rate}x, {frames} total frames, {game.World.Now/(double)World.Hz-initialTime-baselineTime:0.00}s world, on screen {game.OnScreen}, meshes {count}, triangles {triangles:N0}");
        if(game.LocalEnabled)
        {
            var wld=game.World;
            Console.WriteLine($"Local AI • {LocalStories.Model}, accepted={wld.Accepted}, pending={wld.Pending}, fallback={wld.Skipped}, discarded={wld.Discarded}, last={wld.WaitSeconds:F3}s. {wld.LastResult}  {wld.LastLine}");
            game.EnableLocal(false);
        }
        return status;
    }

    static void Input(int kind,float x,float y,float delta,int key)
    {
        if(kind==6)
        {
            music?.Dispose();
            music=null;
        }
        game.Input(kind,x/uiScale,y/uiScale,delta,key);
    }
    static void Update(double dt,int w,int h)
    {
        uiScale=Math.Clamp(Math.Min(w/1250f,h/780f),.1f,2.5f);
        scaleHUD(uiScale);
        w=(int)Math.Round(w/uiScale);h=(int)Math.Round(h/uiScale);
        if(first)
        {
            first=false;
            game.StartPreview(initialTime,cameraOption,uiOption,w,h);
            if(bench>0 || probe>0)game.clock.Rate=rate;
            if(who>=0)game.Focus(who,true);
            if(reflect)game.ReflectNow(who<0?0:who);
        }
        game.Frame(dt,w,h);frames++;
        music?.Apply(dt);
        if(game.generation!=generation){clearShapes();ids.Clear();generation=game.generation;}
        count=0;triangles=0;
        foreach(var obj in game.Drawables)
        {
            var g=obj.mesh;
            if(!obj.visible || g.Count==0 || obj.scale<.00001f)continue;
            if(!ids.TryGetValue(g,out int id))
            {
                var verts=new Vertex[g.Count];
                for(int j=0;j<verts.Length;j++)
                {
                    verts[j].vertex=g.points[j];
                    verts[j].normal=g.normals[j];
                    verts[j].tint=(uint)g.colors[j]|((uint)obj.surface<<24);
                }
                id=addShape(verts,verts.Length*Marshal.SizeOf<Vertex>(),g.indices.ToArray(),g.indices.Count);
                ids[g]=id;
            }
            if(count==calls.Length)Array.Resize(ref calls,count*2);
            calls[count++]=new Instance{model=id,flags=obj.surface==Surface.Flare?2:obj.casts?1:0,position=obj.position,scale=obj.scale,rotation=obj.rotation,brightness=obj.brightness};
            triangles+=g.indices.Count/3;
        }
        var cam=game.Camera;
        void Set(int slot,V v,float a)
        {
            int j=slot*4;lens[j]=v.X;lens[j+1]=v.Y;lens[j+2]=v.Z;lens[j+3]=a;
        }
        Set(0,cam.focus,0);Set(1,Lens.Right,cam.width);Set(2,Lens.Up,cam.height);
        Set(3,game.Sun,Math.Max(9,cam.width*1.05f));
        Set(4,P(-5.16f,1.78f,1.26f),0);Set(5,P(game.Seconds,game.Daylight,game.Amber),game.Wet);
        Set(6,P(game.World.Season,game.World.WeatherIndex,game.SkyEffect),0);
        Set(7,game.OcclusionPoint,0);
        for(int i=0;i<8;i++)Set(8+i,game.Lamps[i],0);
        displayShapes(lens,calls,count);
        foreach(var c in game.Hud)submitUI(c.kind,c.rgb,c.alpha,c.x,c.y,c.w,c.h,c.radius,c.size,c.align,c.text);
        if(shot)Console.WriteLine($"Rendered {count} meshes • {triangles:n0} triangles • {game.World.Date}");
    }
}
