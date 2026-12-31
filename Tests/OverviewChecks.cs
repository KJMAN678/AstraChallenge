using System;
using System.IO;
using System.Linq;
using Lune;
using Lune.Art;
using Lune.Play;
using V=System.Numerics.Vector3;

static partial class Program
{
    static void OverviewChecks()
    {
        string folder=Path.Combine(Path.GetTempPath(),"Lune.Overview."+Guid.NewGuid().ToString("N"));
        try
        {
            var g=new Game(Scenario.Morning){Saves=new Archive(folder)};
            var lens=g.Camera;
            int w=1440,h=900;
            void Frame()=>g.Frame(0,w,h);
            void Wheel(float amount){g.Input(4,.28f*w,.64f*h,amount,0);Frame();}
            bool Framed(V world)
            {
                var p=lens.Project(world);
                return p.X>.015f && p.X<.985f && p.Y>.015f && p.Y<.985f && Math.Abs(p.Z)<lens.EyeDistance;
            }
            Frame();
            V opening=lens.focus;
            float original=lens.height;
            for(int i=0;i<35;i++)Wheel(-1);
            var sizes=new[]{(1440,900),(1920,1080),(1024,768),(900,900),(2520,1080),(900,1600)};
            foreach(var size in sizes)
            {
                (w,h)=size;Frame();
                Check(lens.Overview && Math.Abs(lens.width/lens.height-(float)w/h)<.0001f,"overview fits "+size);
                var land=Town.Outdoor;
                foreach(float x in new[]{land.x0,land.x1})
                foreach(float z in new[]{land.z0,land.z1})
                    Check(Framed(new V(x,0,z)),"playable corner within "+size);
                foreach(var part in g.Drawables.Where(p=>p.surface==Surface.House || p.mesh.label=="The eastern bridge"))
                    Check(part.mesh.points.TrueForAll(v=>Framed(part.World(v))),part.mesh.label+" fits "+size);
                // Even the closest ground at the lower edge must remain in front of the near plane.
                Check(lens.Project(lens.OnPlane(.5f,1,-.49f)).Z+lens.EyeDistance>1,"foreground depth "+size);
            }
            V anchor=lens.OnPlane(.28f,.64f);
            Wheel(1);
            Check(!lens.Overview && V.Distance(anchor,lens.OnPlane(.28f,.64f))<.002f,"zoom in under the pointer");
            Wheel(-80);
            Check(lens.Overview && g.Save(Archive.Quick,true),"save portrait overview");
            (w,h)=(1440,900);
            g.Input(5,0,0,0,'c');Frame();
            Check(lens.focus==opening && lens.height==original,"C returns to the plaza");
            Check(g.Load(Archive.Quick,true),"read portrait save");Frame();
            Check(lens.Overview && lens.height<80,"refit the view on a wider screen");
            int id=g.World.Ruler.id;
            g.Focus(id,true);Frame();
            Check(g.Following==id && lens.height==original,"explicit focus leaves the overview");
            Wheel(-80);
            for(int i=0;i<60;i++)g.Frame(1.0/60,w,h);
            Check(g.Following==id && lens.Overview && g.Save(Archive.Quick,true),"overview stable while following");
            g.Input(5,0,0,0,'c');Frame();
            Check(g.Load(Archive.Quick,true),"load tracked overview");Frame();
            Check(g.Following==id && lens.Overview,"preserve tracking across a save");
            Wheel(80);
            var pos=g.Position(g.World.Ruler);
            Check(g.Following==id && lens.height==2.2f && Math.Abs(pos.X-w*.5f)<1 && Math.Abs(pos.Y-h*.5f)<h*.1f,
                "zoom back to the tracked person");
            Console.WriteLine($"Overview • {sizes.Length} aspect ratios, playable bounds, houses, bridge, wheel, follow and save passed");
        }
        finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
    }
}
