using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        readonly List<(Piece branches,Piece leaves,V top,float radius)> canopies=new List<(Piece,Piece,V,float)>();
        readonly List<Spot> fighting=new List<Spot>(12);
        void RevealBattles(World world,Lens lens,Spot? tracked)
        {
            fighting.Clear();
            foreach(var person in world.Living)
            {
                if(!person.Alive || person.battle<0 && person.act!=Intent.Fetch)continue;
                var centre=lens.Project(P(person.Ground,1));
                if(centre.X<0 || centre.X>1 || centre.Y<0 || centre.Y>1)continue;
                fighting.Add(person.Ground);
            }
            // Retain the sightline to the wreckage after the last blow.
            foreach(var job in world.Data.works)
            {
                if(world.Now-job.started>World.Hz*72 && job.finish<0)continue;
                var entrance=Town.Door(job.site);var at=lens.Project(P(entrance,1));
                if(at.X>.11f&&at.X<.89f && at.Y>.11f&&at.Y<.89f)fighting.Add(entrance);
            }
            foreach(var tree in canopies)
            {
                bool clear=true;
                foreach(var spot in fighting)if(Hides(tree.top,tree.radius,spot)){clear=false;break;}
                // Retain surrounding foliage when a single passer-by is followed; the
                // shader clears only the small portion covering the character.
                tree.branches.visible=clear && (!tracked.HasValue || !Hides(tree.top,tree.radius*.68f,tracked.Value));
                tree.leaves.visible=clear;
            }
        }
        static bool Hides(V centre,float radius,Spot point)
        {
            V d=centre-P(point,1);
            float along=V.Dot(d,Lens.Forward);
            if(along>0)return false;
            V lateral=d-along*Lens.Forward;
            return lateral.LengthSquared()<(radius+.43f)*(radius+.43f);
        }
        bool ConcealsFight(int site)
        {
            if(fighting.Count==0)return false;
            var building=Town.Houses[site];
            var f=Lens.Forward;
            var reach=new Spot(f.X,f.Z)*((building.wall+2.45f)/-f.Y);
            foreach(var position in fighting)
            {
                if(position.z<building.Bounds.z0 || Math.Abs(position.x-building.x)>building.width+6.8f)continue;
                if(building.Bounds.Intersects(position,position-reach))return true;
            }
            return false;
        }
    }
}
