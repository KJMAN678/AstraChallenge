using System;
using System.Collections.Generic;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        sealed class Body
        {
            public int type;
            public Actor model;
            public bool seen;
        }
        readonly Dictionary<int,Body> cast=new Dictionary<int,Body>();
        public int OnScreen {get;private set;}
        int inactiveModels;
        partial void ResetView()
        {
            ClearInput();
            cast.Clear();inactiveModels=0;
            Animate(0);
        }
        void Recycle()
        {
            // Evict distant mesh sets from both GPU and host, preserving simulation IDs.
            Drawables.Clear();Drawables.AddRange(town.pieces);Drawables.AddRange(flashes.pieces);
            var remove=new List<int>();
            foreach(var pair in cast)
            {
                if(!pair.Value.seen)remove.Add(pair.Key);
                else Drawables.AddRange(pair.Value.model.pieces);
            }
            foreach(int id in remove)cast.Remove(id);
            inactiveModels=0;generation++;
        }
        // A cutaway represents the room in use by the person we are following.
        // Hide other apartments, private facilities and sleepers in different beds.
        bool VisibleInside(Person p)
        {
            if(p.inside<0)
            {
                if(!World.IsRealm || p.Ground.z<9 || Camera.height<=18.3f && look.HasValue && look.Value.Distance(p.Ground)<.1f)return true;
                var area=Town.CourtAt(p.Ground,World.PassableSites);
                return area==null || !area.RoofOver(p.Ground) ||
                    area.CutAway(new Spot(Camera.focus.X,Camera.focus.Z),Camera.height) ||
                    look.HasValue && area.CutAway(look.Value,Camera.height);
            }
            var host=Get(follow);
            if(host==p)return true;
            if(host==null || host.inside!=p.inside || host.family!=p.family)return false;
            if(host.act==Intent.Toilet || host.act==Intent.Bath || p.act==Intent.Toilet || p.act==Intent.Bath)return false;
            return Indoors.At(p).Distance(Indoors.At(host))>.82f;
        }
        partial void Animate(float dt)
        {
            if(inactiveModels>45 || cast.Count>Math.Max(OnScreen+120,190))Recycle();
            OnScreen=0;
            foreach(var p in World.Data.people)
            {
                bool patient=World.RescuePending(p);
                if(!p.Alive && !patient && !cast.ContainsKey(p.id))continue;
                var v=Camera.Project(Aim(p));
                bool show=(CanSee(p)||patient) && VisibleInside(p) && v.X>-.09f && v.X<1.09f && v.Y>-.22f && v.Y<1.22f;
                cast.TryGetValue(p.id,out var body);
                if(!show)
                {
                    if(body!=null && body.seen)
                    {
                        foreach(var part in body.model.pieces)part.visible=false;
                        body.seen=false;
                    }
                    continue;
                }
                bool ruler=p==World.Ruler || p==World.King;
                int key=(p.royal?1<<25:0)+((int)p.form<<21)+(p==World.Captain?1<<24:0)+(patient?1<<20:0)+(ruler?1<<18:0)+(p.age>=64?1<<19:0)+(int)p.job+((int)p.species<<4)+(Math.Min(p.age,18)<<8)+(p.female?65536:0);
                if(body==null || body.type!=key)
                {
                    if(body!=null)
                    {
                        foreach(var part in body.model.pieces)part.visible=false;
                        inactiveModels++;
                    }
                    body=new Body{model=patient?(Actor)new RescueCart(p):
                        !p.IsCreature || p.form==BeastKind.Hearth?new Walker(p,ruler,p==World.Captain):
                        p.form==BeastKind.Dragon || p.form==BeastKind.Wing?new SkyBeast(p,ruler):new Beast(p,ruler),type=key};
                    cast[p.id]=body;Drawables.AddRange(body.model.pieces);
                }
                if(!body.seen)foreach(var part in body.model.pieces)part.visible=true;
                body.model.Pose(World,!body.seen||dt<=0?2:dt*clock.Rate,(float)clock.Remainder);
                body.seen=true;
                if(v.X>=0 && v.X<=1 && v.Y>=0 && v.Y<=1)OnScreen++;
            }
        }
    }
}
