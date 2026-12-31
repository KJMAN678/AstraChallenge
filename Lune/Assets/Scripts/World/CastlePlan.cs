using System;
using System.Collections.Generic;

namespace Lune
{
    // A local graph per castle keeps furniture out of pathfinding for the rest
    // of the continent. The gate is shared by the street and the indoor graph.
    public sealed class CastlePlan
    {
        public readonly bool dark;
        public readonly Spot[] sconces;
        public readonly Footprint bounds;
        public readonly Spot gate,table,throne,dining,beds,training,centre,quarters;
        public static readonly Spot Nest=new Spot(44.82f,14.15f), Perch=new Spot(44.32f,21.44f),
            Lair=new Spot(47.06f,15.50f), Kennel=new Spot(54.68f,21.46f), Feeding=new Spot(49.36f,17.6f);
        public static readonly Spot Hearth=new Spot(56.66f,14.37f);
        public static readonly CastlePlan Royal=new CastlePlan(false);
        public static readonly CastlePlan Black=new CastlePlan(true);
        public readonly List<Footprint> walls=new List<Footprint>();
        readonly List<Footprint> solids=new List<Footprint>();
        readonly List<Spot> nodes=new List<Spot>();
        readonly List<int[]> links=new List<int[]>();
        public Spot Speaker=>table+new Spot(1.53f,.06f);
        public Spot Chair=>table+new Spot(-.75f,1.31f);
        public Spot Guest=>table+new Spot(-1.78f,-.52f);
        public Spot Seat(int slot)=>dining+new Spot((slot%3-1)*1.12f,slot%6<3?1.06f:-1.06f);
        public Spot Bed(int slot)
        {
            if(dark)return new Spot((slot%8<4?43.0f:52.89f)+(slot%4)*1.04f,10.29f);
            return beds+new Spot(-1.53f+slot%4*1.02f,slot%8<4?1.25f:-1.25f);
        }
        public Spot FamilyBed(int slot)=>quarters+new Spot(-1.68f+(slot%4)*1.11f,.89f);
        public bool CutAway(Spot focus,float height)
        {
            return height<=18.3f && focus.x>=bounds.x0-1.75f && focus.x<=bounds.x1+1.75f &&
                focus.z>=gate.z-2.3f && focus.z<=bounds.z1+1.3f;
        }
        public bool RoofOver(Spot pos)
        {
            if(!dark)return pos.z>=22.08f || Math.Abs(pos.x-gate.x)>3.06f;
            return pos.z>=24.4f || pos.z<11.54f && pos.x<47.51f ||
                pos.z<15.46f && pos.x>51.21f || Math.Abs(pos.x-Kennel.x)<2.34f && Math.Abs(pos.z-Kennel.z)<1.96f;
        }
        public bool InRoom(Spot pos)=>pos.Distance(table)<3.18f;
        CastlePlan(bool night)
        {
            dark=night;
            gate=night?new Spot(49.36f,8.68f):new Spot(-22.05f,9.745f);
            float x=gate.x;
            float w=night?8.04f:9.17f;
            bounds=new Footprint(x-w,x+w,night?9:10,night?31:28.4f);
            centre=new Spot(x,night?19.9f:19.14f);
            table=new Spot(x+(night?5.22f:6.04f),night?27.3f:24.85f);
            throne=new Spot(x,night?29.21f:26.81f);
            quarters=new Spot(x-(night?5.22f:6.04f),table.z);
            beds=night?new Spot(54.45f,12.54f):new Spot(-15.95f,18.29f);
            dining=night?new Spot(54.45f,12.6f):new Spot(-28.04f,18.34f);
            training=night?new Spot(54.65f,17.32f):new Spot(-15.95f,12.95f);
            sconces=night?new[]{
                new Spot(42.02f,15.5f),new Spot(47.26f,11.16f),new Spot(51.65f,10.51f),
                new Spot(56.98f,20.88f),new Spot(42.12f,21.36f),new Spot(56.78f,14.97f),
                new Spot(x+1.91f,24.89f),new Spot(x-1.91f,24.89f)}:
                new[]{new Spot(-30.74f,18.28f),new Spot(-25.61f,15.89f),new Spot(-13.35f,18.31f),
                new Spot(-18.53f,17.11f),new Spot(-30.74f,12.42f),new Spot(-13.36f,10.48f),
                new Spot(x+2.36f,22.55f),new Spot(x-2.36f,22.55f)};
            float back=night?24.4f:22.08f;
            void Wall(float a,float b,float c,float d)
            {
                var f=new Footprint(a-.09f,b+.09f,c-.09f,d+.09f);
                walls.Add(f);solids.Add(new Footprint(a-.31f,b+.31f,c-.31f,d+.31f));
            }
            void Prop(Spot s,float width,float depth)
            {
                solids.Add(new Footprint(s.x-width/2,s.x+width/2,s.z-depth/2,s.z+depth/2));
            }
            // Walls and door openings are also used to draw the cutaway.
            float end=night?2.62f:3.06f;
            foreach(int side in new[]{-1,1})
            {
                float u=x+end*side;
                Wall(u,u,back,bounds.z1);
                if(!night)
                {
                    Wall(u,u,10,11.88f);Wall(u,u,13.87f,17.3f);Wall(u,u,19.34f,back);
                    Wall(Math.Min(u,x+w*side),Math.Max(u,x+w*side),15.47f,15.47f);
                }
            }
            float outer=night?5.22f:6.04f;
            Wall(x-w,x-outer-1,back,back);Wall(x-outer+1,x-1.14f,back,back);
            Wall(x+1.14f,x+outer-1,back,back);Wall(x+outer+1,x+w,back,back);
            Prop(training+new Spot(0,1.214f),1.12f,.95f);
            Prop(table,2.81f,2.02f);
            Prop(throne+new Spot(0,.59f),1.72f,1.12f);
            Prop(dining,3.53f,1.62f);
            if(!night)
            {
                Prop(centre,1.86f,1.86f);
                Prop(new Spot(-28.1f,12.72f),2.8f,1.68f);
            }
            else
            {
                Prop(Perch+new Spot(0,.88f),3.02f,.58f);
                Prop(Feeding,2.33f,.93f);
                Prop(Nest,1.39f,1.37f);
            }
            foreach(var f in solids)
            foreach(float a in new[]{f.x0-.06f,f.x1+.06f})
            foreach(float b in new[]{f.z0-.06f,f.z1+.06f})
                Node(new Spot(a,b));
            Node(new Spot(x,bounds.z0+.58f));
            foreach(int s in new[]{-1,1})
            {
                Node(new Spot(x+s*outer,back-.56f));Node(new Spot(x+s*outer,back+.56f));
                Node(new Spot(x+s*(end-.61f),18.3f));
                Node(new Spot(x+s*(end-.61f),12.89f));
            }
            for(int i=0;i<nodes.Count;i++)
            {
                var near=new List<int>();
                for(int j=0;j<nodes.Count;j++)if(i!=j && Line(nodes[i],nodes[j]))near.Add(j);
                links.Add(near.ToArray());
            }
        }
        void Node(Spot s){if(Free(s))nodes.Add(s);}
        public bool Free(Spot p)
        {
            if(p.z<bounds.z0+.35f)
                return Math.Abs(p.x-gate.x)<.93f && p.z>=gate.z-.001f;
            if(p.x<bounds.x0+.35f || p.x>bounds.x1-.35f || p.z>bounds.z1-.35f)return false;
            foreach(var f in solids)if(f.Contains(p))return false;
            return true;
        }
        public bool Line(Spot a,Spot b)
        {
            if(a.z> b.z){var tmp=b;b=a;a=tmp;}
            if(a.z<bounds.z0+.35f && b.z>bounds.z0+.35f)
            {
                float t=(bounds.z0+.35f-a.z)/(b.z-a.z);
                if(Math.Abs((a+(b-a)*t).x-gate.x)>.93f)return false;
            }
            foreach(var f in solids)if(f.Intersects(a,b))return false;
            return true;
        }
        internal bool Join(Spot a,Spot b,List<Spot> path)
        {
            if(!Free(a)||!Free(b))return false;
            if(Line(a,b)){path.Add(b);return true;}
            int n=nodes.Count;
            Span<float> dist=stackalloc float[n];
            Span<int> prev=stackalloc int[n];
            for(int i=0;i<n;i++)
            {
                dist[i]=Line(a,nodes[i])?a.Distance(nodes[i]):float.PositiveInfinity;
                prev[i]=-1;
            }
            while(true)
            {
                float best=float.PositiveInfinity;int at=-1;
                for(int i=0;i<n;i++)
                {
                    if(dist[i]<0 || dist[i]>=best)continue;
                    float cost=dist[i]+nodes[i].Distance(b);
                    if(cost<best){at=i;best=cost;}
                }
                if(at<0)return false;
                if(Line(nodes[at],b))
                {
                    int start=path.Count;
                    path.Add(b);
                    for(int i=at;i>=0;i=prev[i])path.Add(nodes[i]);
                    path.Reverse(start,path.Count-start);return true;
                }
                foreach(int j in links[at])
                {
                    if(dist[j]<0)continue;
                    float cost=dist[at]+nodes[at].Distance(nodes[j]);
                    if(cost<dist[j]){dist[j]=cost;prev[j]=at;}
                }
                dist[at]=-1;
            }
        }
    }
}
