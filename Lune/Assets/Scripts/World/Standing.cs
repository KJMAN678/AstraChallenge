using System;
using System.Collections.Generic;

namespace Lune
{
    public static partial class Town
    {
        internal const float ViewAngle=20;
        // The same pots decorate the square and keep people from stopping in them.
        internal static readonly (Spot at,float height)[] Planters={
            (new Spot(-1.635f,2.52f),.01f),(new Spot(-5.25f,.062f),0),(new Spot(-2.15f,1.14f),.01f),
            (new Spot(2.546f,1.28f),.014f),(new Spot(-4.97f,-.868f),.01f),(new Spot(1.63f,4.59f),.01f),
            (new Spot(4.887f,.031f),0),(new Spot(-5.8f,3.45f),0)};

        internal static bool RoomToStand(Spot s)
        {
            if(s.x<-6.5f || s.x>5.5f || s.z<-1.6f || s.z>5.3f)return true;
            if(s.Distance(Fountain)<1.31f)return false;
            foreach(var pot in Planters)if(s.Distance(pot.at)<.56f)return false;
            return true;
        }
    }

    public sealed partial class State
    {
        public bool stopsAssigned;
    }

    public sealed partial class Person
    {
        // pos/target are the simulation's interaction points. Ground and Stop
        // are the person's actual feet and reserved end of the approach. A
        // separate path exists only when a shared interaction point is in use.
        public List<Spot> approach=new List<Spot>();
        public Spot foot,anchor;
        public int leg;
        public float pace,stride;
        public bool needsStop;
        internal bool HasApproach=>approach.Count!=0;
        public Spot Ground=>HasApproach?foot:pos;
        public Spot Stop=>HasApproach?approach[approach.Count-1]:Reached?pos:target;
        public bool Walking=>HasApproach?leg<approach.Count && (moving || Reached):moving;
        public float WalkDistance=>HasApproach?stride:distance;
        public Spot Velocity
        {
            get
            {
                if(!Walking)return default;
                if(HasApproach)return (approach[leg]-foot).Unit*pace;
                return Reached?default:(path[waypoint]-pos).Unit*speed;
            }
        }
        public float Facing
        {
            get
            {
                if(!HasApproach || !Walking)return heading;
                var d=approach[leg]-foot;
                return (float)(Math.Atan2(d.x,d.z)*180/Math.PI);
            }
        }
        internal void ClearApproach()
        {
            approach.Clear();leg=0;
        }
        internal void StepFeet(float speed)
        {
            float left=pace*speed/World.Hz;
            while(leg<approach.Count && left>1e-5f)
            {
                var d=approach[leg]-foot;
                float length=d.Length, step=Math.Min(length,left);
                // Different corner counts can put the last footfall one tick
                // ahead of the door opening. Split it across the two ticks.
                if(leg==approach.Count-1 && !Reached && step>=length-.0001f)
                {
                    foot+=d*.5f;stride+=length*.5f;break;
                }
                if(step>=length-.0001f)foot=approach[leg++];
                else foot+=d*(step/length);
                left-=step;stride+=step;
            }
            if(leg==approach.Count && Reached && foot.Distance(pos)<.001f)ClearApproach();
        }
        internal void Approach(Spot stop,ulong ruins,bool immediate)
        {
            var start=Ground;
            var goal=Reached?pos:target;
            if(!HasApproach && stop.Distance(goal)<.001f)return;
            if(HasApproach && anchor.Distance(goal)<.001f && Stop.Distance(stop)<.001f)return;
            if(immediate)start=stop;
            stride=WalkDistance;
            if(start.Distance(pos)<.001f && stop.Distance(goal)<.001f)
            {
                ClearApproach();return;
            }
            foot=start;anchor=goal;leg=0;
            if(!Town.Route(start,stop,approach,ruins)){ClearApproach();return;}
            if(start.Distance(stop)<.001f){leg=approach.Count;return;}
            // Match the last footfall to the start of the activity. A short
            // interrupted trip is completed at walking speed, without snapping.
            float Length(Spot at,List<Spot> steps,int first)
            {
                float d=0;
                for(int i=first;i<steps.Count;i++){d+=at.Distance(steps[i]);at=steps[i];}
                return d;
            }
            float remaining=Length(pos,path,waypoint);
            float route=Length(start,approach,0);
            float ticks=(float)Math.Ceiling(remaining*World.Hz/speed);
            pace=remaining<.005f?speed:Math.Min(1.36f*speed,route*World.Hz/ticks);
        }
    }

    public sealed partial class World
    {
        static Intent Purpose(Person p)=>p.act==Intent.Travel?p.plan:p.act;
        static bool Outside(Person p)=>p.Alive && (p.IsCreature?p.army:p.age>=3) &&
            p.inside<0 && p.battle<0 && p.act!=Intent.Fallen;
        static bool HasPlace(Person p)
        {
            if(!Outside(p))return false;
            if(p.Reached || p.act!=Intent.Travel || p.targetPlace<0)return true;
            return p.plan!=Intent.Cook && p.plan!=Intent.Sleep && p.plan!=Intent.Bath &&
                p.plan!=Intent.Toilet && p.plan!=Intent.Eat;
        }
        bool FixedPlace(Person p,Spot goal)
        {
            var act=Purpose(p);
            // Even the introductory party can share a destination with a
            // patrol. Only the owner and a practising fighter need exact marks.
            return act==Intent.Council || act==Intent.Coronation || act==Intent.Nest ||
                act==Intent.Tend && (p.shop>=0 || p==Seller) ||
                !Data.living && p==Seller && act==Intent.Return ||
                act==Intent.Train && Town.PracticePost(goal,p.Stature)>=0;
        }

        readonly struct Neighbour
        {
            public readonly Spot at;
            public readonly float space;
            public Neighbour(Spot point,float clearance){at=point;space=clearance;}
        }
        // There can be dozens of arrivals in the same square. Expand beyond
        // the first few rings only when they are full.
        const float FirstRing=.965f, RingStep=.35f, MaxRadius=15f;
        readonly List<Neighbour> nearby=new List<Neighbour>(32);
        static float Space(Person p)
        {
            if(!p.IsCreature)return Purpose(p)==Intent.Perform?.71f:Math.Max(.38f,.435f*p.Stature);
            return p.form switch
            {
                BeastKind.Dragon=>p.age>=3?1.13f:p.age<1?.443f:.731f,
                BeastKind.Wing=>.59f,BeastKind.Hearth=>.441f,_=>.691f
            };
        }
        void Consider(Person p,Person other,Spot goal)
        {
            if(p==other || !HasPlace(other) || !Data.stopsAssigned && other.needsStop)return;
            var at=other.Stop;
            if(Math.Abs(at.x-goal.x)>MaxRadius+2.4f || Math.Abs(at.z-goal.z)>MaxRadius+2.4f)return;
            float gap=Space(p)+Space(other);
            if(Purpose(p)==Intent.Shop && Purpose(other)==Intent.Shop)gap=.76f;
            nearby.Add(new Neighbour(at,gap));
        }
        // Rank places by free space on the ground first. When two are equally
        // close, favour standing alongside neighbours in the fixed overhead view.
        float Cost(Spot s)
        {
            float overlap=0;
            for(int i=0;i<nearby.Count;i++)
            {
                var item=nearby[i];
                var d=item.at-s;
                float d2=d.x*d.x+d.z*d.z;
                if(d2<item.space*item.space)return float.PositiveInfinity;
                if(d2>5.76f)continue;
                var right=directions[0];
                float across=Math.Abs(d.x*right.x+d.z*right.z);
                float depth=Math.Abs(d.z*right.x-d.x*right.z);
                if(across<.40f && depth<1.40f)return float.PositiveInfinity;
                overlap+=Math.Max(0,.73f-across)*Math.Max(0,2.2f-depth);
            }
            return overlap;
        }
        static readonly Spot[] directions=CreateDirections();
        static Spot[] CreateDirections()
        {
            var steps=new Spot[24];
            for(int j=0;j<steps.Length;j++)
            {
                double a=(j*15-Town.ViewAngle)*Math.PI/180;
                steps[j]=new Spot((float)Math.Cos(a),(float)Math.Sin(a));
            }
            return steps;
        }
        Spot FreePlace(Person p,Spot goal)
        {
            bool counter=Purpose(p)==Intent.Shop;
            var friend=Purpose(p)==Intent.Social || Purpose(p)==Intent.Affection?PersonAt(p.companion):null;
            if(friend!=null && (!friend.Reached || friend.inside>=0 || goal.Distance(friend.pos)>2.1f))friend=null;

            var best=goal;
            float price=float.PositiveInfinity;
            var incoming=(p.Ground-goal).Unit;
            for(int ring=0;FirstRing+RingStep*ring<=MaxRadius;ring++)
            {
                float radius=ring==0 && counter?.785f:FirstRing+RingStep*ring;
                if(radius>price)break;
                for(int j=0;j<directions.Length;j++)
                {
                    Spot direction=directions[(j+p.id)%directions.Length];
                    Spot candidate=goal+direction*radius;
                    float cost=Cost(candidate);
                    if(float.IsPositiveInfinity(cost))continue;
                    cost=radius+.89f*cost+.19f*(1-direction.x*incoming.x-direction.z*incoming.z);
                    if(friend!=null)cost+=.8f*Math.Max(0,candidate.Distance(friend.Ground)-1.2f);
                    // Keep secondary stops clear of temporarily demolished walls too.
                    if(cost>=price || !Town.RoomToStand(candidate) || !Town.Walkable(candidate))continue;
                    // On a packed narrow street, a walk around the corner is preferable to stacking.
                    if(!Town.Clear(goal,candidate,PassableSites))cost+=2.5f;
                    if(cost>=price)continue;
                    best=candidate;price=cost;
                }
                if(ring==0 && counter && price<3)break;
            }
            return best;
        }
        void ReserveStop(Person p,bool initial=false)
        {
            p.needsStop=false;
            var goal=p.Reached?p.pos:p.target;
            if(!Outside(p))
            {
                p.ClearApproach();return;
            }
            var stop=goal;
            if(HasPlace(p) && !FixedPlace(p,goal))
            {
                if(p.HasApproach && p.anchor.Distance(goal)<.01f)stop=p.Stop;
                else if(p.act==Intent.Care && PersonAt(p.guardian) is Person adult && adult.Reached && adult.inside<0 &&
                        goal.Distance(adult.pos)<1.4f)stop=adult.Stop;
                nearby.Clear();
                foreach(var other in active)Consider(p,other,stop);
                // A returning owner or trainee must find the counter or drill mark free.
                void KeepFree(Spot place,float padding=0)
                {
                    if(place.Distance(stop)<MaxRadius+2.4f)nearby.Add(new Neighbour(place,Space(p)+.45f+padding));
                }
                if(Data.shop.building>=0 && Data.shop.owner>=0 && !Data.shop.closed)KeepFree(AtShop(Data.shop.building));
                foreach(var stall in Data.stalls)if(stall.owner>=0 && !stall.closed)KeepFree(AtShop(stall.building));
                // The stance moves along the strike axis with adult stature
                // (0.80 to 1.035). Keep that whole range free for the next user.
                if(stop.Distance(Town.Training)<MaxRadius+5)
                    for(int i=0;i<Town.Posts;i++)KeepFree(Town.Mark(i,.92f),.12f*Town.DrillReach);
                if(IsRealm && Town.CourtAt(stop,PassableSites) is CastlePlan area)
                {
                    foreach(var point in area.sconces)KeepFree(point,-.21f);
                    // A keeper and the two dragons need these three marks to be
                    // free when they arrive. Reserve them for the duration of incubation.
                    if(area.dark && NestActive)
                    {
                        if(p.id!=Court.keeper)KeepFree(KeeperMark);
                        if(p.id!=Court.dragon)KeepFree(CastlePlan.Lair,.47f);
                        if(p.id!=Court.hatchling)KeepFree(HatchMark);
                    }
                }
                if(float.IsPositiveInfinity(Cost(stop)))stop=FreePlace(p,stop);
            }
            p.Approach(stop,PassableSites,initial && p.Reached);
        }

        // Only new orders compete for a place. Cancellations, deaths and
        // departures release spots automatically. The camera plays no part.
        void CheckNewStops()
        {
            foreach(var p in active)if(p.needsStop)ReserveStop(p);
        }

        void ArrangeStops()
        {
            if(Data.stopsAssigned)return;
            int Rank(Person p)
            {
                if(FixedPlace(p,p.target))return 0;
                if(!p.Reached)return 3;
                return p.act==Intent.Read || p.act==Intent.Perform?1:2;
            }
            var order=active.FindAll(HasPlace);
            order.Sort((a,b)=>{
                int byRole=Rank(a).CompareTo(Rank(b));
                if(byRole!=0)return byRole;
                int byStart=a.begun.CompareTo(b.begun);
                return byStart==0?a.id.CompareTo(b.id):byStart;
            });
            foreach(var p in order)p.needsStop=true;
            foreach(var p in order)ReserveStop(p,true);
            Data.stopsAssigned=true;
        }
    }
}
