using System;

namespace Lune
{
    public static partial class Town
    {
        public const int Posts=3;
        public const float DrillReach=1.80f;
        public static Spot BladeRack=>Training+new Spot(-1.9f,-3.35f);
        public static Spot StrawPost(int index)=>Training+new Spot(-1.12f+index*1.81f,.955f);
        public static Spot Mark(int index,float stature=1)
        {
            // Allow each fighter room for both the wind-up and the step in.
            double yaw=(index==0?99:index==1?11:-72)*Math.PI/180;
            return StrawPost(index)-new Spot((float)Math.Sin(yaw),(float)Math.Cos(yaw))*(DrillReach*stature);
        }
        public static int PracticePost(Spot spot,float stature)
        {
            if(spot.Distance(Training)>5)return -1;
            for(int j=0;j<Posts;j++)if(spot.Distance(Mark(j,stature))<.035f)return j;
            return -1;
        }
        // Old saves may contain a valid route through a newly solid prop.
        // Leave the exact path and clock of every other traveller intact.
        internal static void RestoreOutdoorPath(Person p,ulong ruins)
        {
            bool Crosses(Spot a,Spot b)
            {
                for(int i=yardStart;i<=yardStart+Posts;i++)
                    if(blocks[i].Intersects(a,b))return true;
                if(Math.Max(a.x,b.x)>=MoonHalls.West-1 && Math.Min(a.z,b.z)<=MoonHalls.North+1)
                    for(int i=deepStart;i<courtStart;i++)
                        if(blocks[i].Intersects(a,b))return true;
                return false;
            }
            bool inside=Crosses(p.pos,p.pos);
            if(inside){p.pos=Nearest(p.pos,4,ruins);p.ClearApproach();}
            if(p.HasApproach)
            {
                var foot=p.foot;
                if(Crosses(foot,foot)){p.ClearApproach();p.needsStop=true;}
                for(int i=p.leg;i<p.approach.Count;i++)
                {
                    if(Crosses(foot,p.approach[i])){p.ClearApproach();p.needsStop=true;break;}
                    foot=p.approach[i];
                }
            }
            if(p.Reached)
            {
                if(inside)p.Stay();
                return;
            }
            var last=p.pos;
            for(int i=p.waypoint;i<p.path.Count;i++)
            {
                if(inside || Crosses(last,p.path[i]))
                {
                    p.MoveTo(Nearest(p.target,4,ruins),ruins);
                    return;
                }
                last=p.path[i];
            }
        }
        public static int Practising(Person p)
        {
            if(p.act!=Intent.Train || p.job!=Profession.Warrior || !p.CanWork || p.moving || p.Walking ||
                !p.Reached || p.inside>=0)return -1;
            return PracticePost(p.pos,p.Stature);
        }
    }

    public sealed partial class World
    {
        // Travellers reserve a station with their existing destination, so
        // interruption, possession and loading require no extra booking state.
        bool TryTrainingPlace(Person pupil,out Spot mark)
        {
            int first=Choose(Town.Posts),step=Choose(2)==0?1:-1;
            for(int i=0;i<Town.Posts;i++)
            {
                int index=(Town.Posts+first+i*step)%Town.Posts;
                mark=Town.Mark(index,pupil.Stature);
                if(!Town.Walkable(mark,PassableSites))continue;
                bool occupied=false;
                foreach(var other in active)
                {
                    if(other==pupil)continue;
                    if(other.act==Intent.Travel && other.plan==Intent.Train && other.target.Distance(mark)<.55f ||
                        other.act==Intent.Train && other.pos.Distance(mark)<.55f)
                    {occupied=true;break;}
                }
                if(!occupied)return true;
            }
            mark=Town.Training+new Spot(-2.84f+.68f*(pupil.id%4),-2.62f);
            return false;
        }

        const float AudienceRadius=4.5f;
        bool CanWatch(Person p)=>p.Alive && !p.IsCreature && !p.Infant && !p.moving && !p.Walking &&
            !p.manual && p.inside<0 && p.Reached && (p.act==Intent.Rest || p.act==Intent.Play);
        bool InView(Person viewer,Person performer,out float distance)
        {
            distance=viewer.Stop.Distance(performer.Stop);
            return distance>=1.14f && distance<AudienceRadius && Town.Clear(viewer.Stop,performer.Stop,PassableSites);
        }

        // Pick a viewer once. A conversation or a passing resident must not spin
        // the performer and the airborne rings halfway through a throw.
        void FaceAudience(Person performer)
        {
            Person closest=null;
            float best=AudienceRadius;
            foreach(var p in active)
            {
                if(!CanWatch(p) || !InView(p,performer,out float distance))continue;
                if(p.companion>=0 && PersonAt(p.companion)?.act==Intent.Perform)continue;
                var to=performer.Stop-p.Stop;
                double yaw=p.heading*Math.PI/180;
                if(to.x*Math.Sin(yaw)+to.z*Math.Cos(yaw)<.6*distance)continue;
                p.FaceFromStop(performer.Stop);
                p.companion=performer.id;
                if(distance<best){closest=p;best=distance;}
            }
            performer.FaceFromStop(closest?.Stop??Town.Fountain);
        }

        void LookForShow(Person viewer)
        {
            if(!CanWatch(viewer))return;
            float best=AudienceRadius;
            foreach(var p in active)
            {
                if(p.act!=Intent.Perform || !p.Alive || p.inside>=0 || p.moving ||
                    !InView(viewer,p,out float distance) || distance>=best)continue;
                viewer.companion=p.id;viewer.FaceFromStop(p.Stop);best=distance;
            }
        }
    }
}
