using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // A cot and a pair of seats opposite each other use the same amount of floor.
    // Pack the occupied places first. Fold any unused furniture away at night.
    internal readonly struct RoomPlan
    {
        public readonly int beds,tables;
        public readonly float scale;
        readonly int columns;
        readonly bool westTable;
        readonly float left,back,front,pitch;
        const float Depth=2.092f,Aisle=.727f;
        public RoomPlan(int site,int asleep,int eating,int visiting)
        {
            var h=Town.Houses[site];
            bool inn=site==(int)Place.Inn;
            int usual=inn?5:4,need=(eating+1)/2;
            float width=h.width-.344f,depth=h.depth-.283f;
            float spacing=width/usual;
            // Large regional inns can house a dozen people. Find the roomiest
            // row count, keeping the table together and an aisle for visitors.
            int rows=1;
            columns=usual;
            scale=0;
            for(int r=1;r<=Math.Max(1,asleep);r++)
            {
                int n=Math.Max(usual,Math.Max(need,(asleep+need+r-1)/r));
                int aisles=(visiting+n-1)/n;
                float k=Math.Min(width/(n*spacing),depth/(Depth*r+aisles*Aisle));
                if(k>scale){scale=k;columns=n;rows=r;}
                if(k>=.9999f || Depth*r*scale>=depth)break;
            }
            // The awning in front of the inn covers the south-east corner
            // from our fixed viewing angle. Keep the near right places free.
            if(inn && rows>1)
            {
                columns=Math.Max(columns,(int)(width/(spacing*scale)));
                columns=Math.Max(columns,asleep+need-3);
                scale=Math.Min(scale,width/(spacing*columns));
            }
            westTable=inn && (eating>4 || asleep>1);
            scale=Math.Min(1,scale);
            beds=asleep==0 && need<columns?1:asleep;
            int free=columns*rows-beds;
            tables=rows>1 || free<2?need:Math.Max(need,Math.Min(inn?4:2,free));
            pitch=scale*spacing;
            left=h.x-(columns-1)*pitch*.5f;
            back=h.z+depth*.5f-Depth*.5f*scale;
            front=h.z-depth*.5f+Aisle*.5f*scale;
        }
        public Spot Bed(int index)
        {
            if(westTable || index>=columns-tables)index+=tables;
            return new Spot(left+index%columns*pitch,back-index/columns*Depth*scale);
        }
        public Spot Table(int index)=>new Spot(left+((westTable?0:columns-tables)+index)*pitch,back);
        public Spot Seat(int index)
        {
            // Fill the far side first, then the seats furthest from the market awning.
            bool near=index>=tables;
            return Table(near?index-tables:index)+new Spot(0,(near?-.686f:.686f)*scale);
        }
        public Spot Visitor(int index)=>new Spot(left+index%columns*pitch,front+index/columns*Aisle*scale);
    }

    // The simulation leaves residents at a doorway. Only the view needs their
    // exact positions inside. Furniture, bodies, picking and the camera share them.
    internal sealed class RoomLayout
    {
        struct Counts {public int beds,meals,others;}
        bool court;
        readonly Counts[] counts=new Counts[Town.Houses.Length];
        readonly Dictionary<Person,int> places=new Dictionary<Person,int>();
        readonly List<Person> guests=new List<Person>(48);
        static readonly Comparison<Person> Arrival=(a,b)=>
            a.begun!=b.begun?a.begun.CompareTo(b.begun):a.id.CompareTo(b.id);
        internal readonly RoomPlan[] plans=new RoomPlan[Town.Houses.Length];
        static bool Sleeping(Person p)=>p.age>=3 && p.act==Intent.Sleep;
        internal static bool Eating(Person p)=>p.age>=3 && (p.act==Intent.Cook || p.act==Intent.Eat);
        public void Arrange(World world)
        {
            court=world.IsRealm;
            Array.Clear(counts,0,counts.Length);
            places.Clear();
            guests.Clear();
            foreach(var p in world.Living)
                if(p.Alive && p.inside>=0 && p.inside<counts.Length)guests.Add(p);
            // A late arrival with a lower ID should not move everyone already in bed.
            guests.Sort(Arrival);
            foreach(var p in guests)
            {
                ref var room=ref counts[p.inside];
                places[p]=Sleeping(p)?room.beds++:Eating(p)?room.meals++:room.others++;
            }
            void ArrangeRoom(int site)
            {
                var c=counts[site];
                plans[site]=new RoomPlan(site,c.beds,c.meals,c.others);
            }
            ArrangeRoom((int)Place.Inn);
            foreach(int site in Town.Homes)ArrangeRoom(site);
        }
        public float Scale(Person p)
        {
            if(p.inside<0 || p.inside>=plans.Length)return 1;
            float scale=plans[p.inside].scale;
            return scale>0?scale:1;
        }
        public float DiningYaw(Person p)
        {
            if(!places.TryGetValue(p,out int i))return 180;
            int far=plans[p.inside].tables;
            bool near=far>0?i>=far:court && p.inside==(int)Place.Castle && i%6>=3;
            return near?0:180;
        }
        public Spot At(Person p)
        {
            int site=p.inside;
            if(site<0 || !places.TryGetValue(p,out int index))return p.Ground;
            if(court && site==(int)Place.Castle)
            {
                var a=CastlePlan.Royal;
                if(Sleeping(p))return a.FamilyBed(index);
                if(Eating(p))return a.Seat(index);
                return a.quarters+new Spot((index%4-1)*.81f,-.71f-(index/4)*.86f);
            }
            var plan=plans[site];
            if(plan.scale>0)return Sleeping(p)?plan.Bed(index):Eating(p)?plan.Seat(index):plan.Visitor(index);
            var h=Town.Houses[site];
            var room=counts[site];
            int total=room.others+room.meals+room.beds;
            if(!Sleeping(p))index+=room.beds+(Eating(p)?0:room.meals);
            // Space the visitors across the usable floor of a public facility.
            int across=Math.Min(total,Math.Max(3,(int)(h.width/.75f)));
            int rows=(total+across-1)/across;
            float x=h.x+(index%across-(across-1)*.5f)*Math.Min(.876f,(h.width-.34f)/across);
            float z=h.z+(index/across-(rows-1)*.5f)*Math.Min(1.06f,(h.depth-.38f)/rows);
            return new Spot(x,z);
        }
        public V Root(Person p)=>p.inside<0?Indoors.Root(p):
            P(At(p),court && p.inside==(int)Place.Castle?Village.RugTop:.104f);
    }
}
