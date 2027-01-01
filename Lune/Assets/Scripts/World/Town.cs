using System;
using System.Collections.Generic;

namespace Lune
{
    // Ground coordinates, in metres. Keeping the map independent of Unity makes it testable in a console.
    [Serializable]
    public struct Spot
    {
        public float x, z;
        public Spot(float x, float z) { this.x=x; this.z=z; }
        public static Spot operator +(Spot a, Spot b) => new Spot(a.x+b.x,a.z+b.z);
        public static Spot operator -(Spot a, Spot b) => new Spot(a.x-b.x,a.z-b.z);
        public static Spot operator *(Spot a, float f) => new Spot(a.x*f,a.z*f);
        public float Length => (float)Math.Sqrt(x*x + z*z);
        public float Distance(Spot b) => (this-b).Length;
        public Spot Unit => this * (1f/Math.Max(0.00001f,Length));
        public override string ToString() => $"({x:0.00},{z:0.00})";
    }

    [Serializable]
    public struct Footprint
    {
        public float x0, x1, z0, z1;
        public Footprint(float x0,float x1,float z0,float z1)
        {
            this.x0=x0; this.x1=x1; this.z0=z0; this.z1=z1;
        }
        public bool Contains(Spot p) => p.x>=x0 && p.x<=x1 && p.z>=z0 && p.z<=z1;
        public bool Intersects(Spot a, Spot b)
        {
            if ((a.x<x0 && b.x<x0) || (a.x>x1 && b.x>x1) ||
                (a.z<z0 && b.z<z0) || (a.z>z1 && b.z>z1)) return false;
            float start=0, end=1;
            return Clip(a.x,b.x-a.x,x0,x1,ref start,ref end)
                && Clip(a.z,b.z-a.z,z0,z1,ref start,ref end);
        }
        static bool Clip(float origin,float delta,float lo,float hi,ref float start,ref float end)
        {
            if (Math.Abs(delta)<1e-7f) return origin>=lo && origin<=hi;
            float l=(lo-origin)/delta, h=(hi-origin)/delta;
            start=Math.Max(start,Math.Min(l,h));
            end=Math.Min(end,Math.Max(l,h));
            return start<=end;
        }
    }

    public readonly struct House
    {
        public readonly string name;
        public readonly float x,z,width,depth,wall;
        public readonly int style;
        public House(string name,float x,float z,float width,float depth,float wall,int style=0)
        {
            this.name=name; this.x=x; this.z=z; this.width=width;
            this.depth=depth; this.wall=wall; this.style=style;
        }
        public Spot Door => new Spot(x,z-depth*.5f-.52f);
        public Footprint Bounds => new Footprint(x-width*.5f-.18f,x+width*.5f+.18f,z-depth*.5f-.18f,z+depth*.5f+.18f);
    }

    public static partial class Town
    {
        public const float NearBank=5.4f, FarBank=10.6f, BridgeZ=1.45f, BridgeHalf=1.24f;
        public static readonly Spot Fountain = new Spot(.1f,1.10f);
        public static readonly Spot Counter = new Spot(-3.68f,1.26f);
        public static readonly Spot Customer = new Spot(-3.55f,.46f);
        public static readonly Spot Vendor = new Spot(-3.72f,1.99f);
        public static readonly Spot Seat = new Spot(1.66f,1.03f);
        public static readonly Spot Greeting = new Spot(1.60f,-.36f);
        public static readonly Spot Exit = new Spot(13.45f,1.45f);
        public static readonly Spot Trail = new Spot(18.6f,1.2f);
        public static readonly Spot Inn = new Spot(-3.98f,3.75f);
        public static readonly Spot Wait = new Spot(-1.48f,-.65f);
        public static readonly Spot Start = new Spot(-.63f,-3.78f);
        public const int OriginalBuildings=36;
        public static readonly House[] Houses = {
            new House("白鹿亭",-4.32f,5.91f,4.15f,3.15f,4.05f,1),
            new House("時告げの塔",-.1f,6.45f,2.38f,2.4f,4.65f,2),
            new House("菓子工房",3.05f,6.85f,2.95f,3.92f,3.63f,3),
            new House("リラの武具店",-7.11f,1.57f,3.22f,3.66f,3.35f),
            new House("石工の家",-8.1f,6.18f,3.06f,3.38f,3.26f),
            new House("銀の蹄鉄",-12.55f,-5.26f,3.58f,3.3f,2.91f,4),
            new House("川辺の家",3.09f,-12.9f,3.14f,3.36f,3.35f,3),
            new House("赤い屋根の家",-2.6f,-15.1f,3.6f,3.65f,4.1f),
            new House("橋守の家",12.9f,5.56f,3.31f,3.2f,3.29f,1),
            new House("水車小屋",13.6f,-4.23f,3.75f,3.4f,3.1f,4),
            new House("共同浴場",-8.23f,-12.03f,4.12f,3.31f,2.74f,4),
            new House("公衆トイレ",-6.12f,-6.23f,2.49f,2.18f,2.24f,3),
            new House("こまどり託児所",-9.12f,-17.37f,4.16f,3.31f,3.38f,1),
            new House("白百合教会",-14.49f,6.26f,4.43f,4.11f,4.91f,4),
            new House("冒険者ギルド",-13.54f,.25f,4.50f,3.42f,3.74f,1),
            new House("青鷺の防具店",-13.41f,-10.56f,3.21f,3.02f,3.09f,4),
            new House("三日月の道具屋",-17.15f,-5.32f,3.39f,3.4f,3.35f,3),
            new House("近衛兵の兵舎",-20.17f,1.86f,4.26f,3.6f,3.24f,4),
            new House("リュネ城",-22.05f,13.18f,7.1f,5.83f,5.73f,4),
            new House("菩提樹の長屋",-2.12f,-10.2f,3.25f,3.16f,2.87f),
            new House("青い扉の家",-13.40f,-16.69f,3.31f,3.18f,3.18f,3),
            new House("風見の家",-18.28f,-10.88f,3.74f,3.18f,3.02f,1),
            new House("古井戸の家",-18.11f,-16.45f,3.21f,3.35f,3.14f),
            new House("木立の家",-8.42f,12.49f,3.21f,3.18f,3.15f,1),
            new House("梟の家",-3.76f,13.33f,3.37f,3.08f,3.23f,4),
            new House("菜園の家",1.72f,13.32f,3.57f,3.42f,3.33f,3),
            new House("葡萄の家",13.58f,11.34f,3.17f,3.57f,3.46f,1),
            new House("柊の家",-23.02f,-10.78f,3.36f,3.17f,2.93f,1),
            new House("馬蹄通りの家",-23.08f,-16.94f,3.46f,3.13f,3.31f,3),
            new House("羊飼いの家",-17.41f,-22.23f,3.46f,3.13f,2.81f),
            new House("藍染の長屋",-12.38f,-22.37f,3.71f,3.28f,3.32f,4),
            new House("林檎の家",-7.43f,-22.23f,3.46f,3.13f,3.04f,1),
            new House("南風荘",-2.75f,-22.13f,3.46f,3.13f,2.98f),
            new House("鏡石の家",2.48f,-21.22f,3.17f,3.57f,3.14f,4),
            new House("水草の家",13.36f,-10.84f,3.42f,3.03f,3.12f,3),
            new House("柳の家",13.17f,-16.26f,3.31f,3.23f,3.48f),
            // Lots are ordered by the building sequence. Existing addresses never change.
            new House("野ばらの家",-22.75f,-22.23f,3.59f,3.15f,3.25f,1),
            new House("小麦の家",-27.93f,-22.17f,3.52f,3.31f,3.11f),
            new House("南西の長屋",-28.12f,-16.72f,3.74f,3.13f,3.15f,4),
            new House("のばと荘",-28.04f,-10.74f,3.44f,3.31f,2.93f,3),
            new House("白壁の家",-28.08f,-5.29f,3.6f,3.15f,3.44f,1),
            new House("麦酒通りの家",-28.03f,-.21f,3.32f,3.14f,3.24f),
            new House("羊毛の家",-28.22f,5.03f,3.74f,3.35f,3.91f,3),
            new House("水辺の家",13.31f,-22.26f,3.63f,3.35f,3.29f,4),
            new House("朝霧荘",18.56f,-22.07f,3.4f,3.19f,2.97f),
            new House("草原の家",18.48f,-16.71f,3.65f,3.23f,3.19f,1),
            new House("旅鳥の家",18.5f,-11.04f,3.57f,3.2f,3.22f),
            new House("楡の長屋",18.41f,-5.32f,3.45f,3.25f,3.54f,3),
        };
        // Footprints include a traveller's radius. The bridge is the only outdoor crossing.
        static readonly int houseStart, yardStart, deepStart, courtStart;
        const ulong ClosedGates=1UL<<63;
        internal static ulong GateMask(bool open)=>open?0:ClosedGates;
        static readonly List<Footprint> blocks=new List<Footprint>();
        static readonly List<Spot> corners=new List<Spot>();
        static readonly List<List<int>> visibility=new List<List<int>>();
        internal static readonly Footprint Outdoor=new Footprint(-34,58,-30,42);
        static Town()
        {
            blocks.Add(new Footprint(NearBank-.12f,FarBank+.12f,-40,BridgeZ-BridgeHalf+.28f));
            blocks.Add(new Footprint(NearBank-.12f,FarBank+.12f,BridgeZ+BridgeHalf-.28f,50));
            blocks.Add(new Footprint(-.91f,1.11f,.39f,1.81f));
            blocks.Add(new Footprint(-.62f,.82f,.11f,2.09f));
            blocks.Add(new Footprint(-5.22f,-2.07f,.79f,1.71f));
            blocks.Add(new Footprint(-5.25f,-4.66f,1.63f,2.85f));
            blocks.Add(new Footprint(-2.67f,-2.06f,1.63f,2.85f));
            blocks.Add(new Footprint(1.04f,2.33f,1.22f,1.89f));
            blocks.Add(new Footprint(-1.91f,-1.32f,2.30f,2.89f));
            blocks.Add(new Footprint(3.54f,4.35f,2.99f,3.92f));
            houseStart=blocks.Count;
            foreach(var house in Houses) blocks.Add(house.Bounds);
            yardStart=blocks.Count;
            for(int j=0;j<Posts;j++)
            {
                var at=StrawPost(j);
                blocks.Add(new Footprint(at.x-.36f,at.x+.36f,at.z-.36f,at.z+.36f));
            }
            var rack=BladeRack;
            blocks.Add(new Footprint(rack.x-1.31f,rack.x+1.31f,rack.z-.46f,rack.z+.46f));
            EastPass();
            deepStart=blocks.Count;
            DeepPass();
            courtStart=blocks.Count;
            blocks.Add(CastlePlan.Royal.bounds);
            blocks.Add(CastlePlan.Black.bounds);
            foreach(var b in blocks)
            {
                foreach(float x in new[]{b.x0-.07f,b.x1+.07f})
                foreach(float z in new[]{b.z0-.07f,b.z1+.07f})
                {
                    var p=new Spot(x,z);
                    if(StreetWalkable(p,0))corners.Add(p);
                }
            }
            for(int i=0;i<corners.Count;i++)
            {
                visibility.Add(new List<int>());
                for(int j=0;j<i;j++) if(StreetClear(corners[i],corners[j],0))
                {
                    visibility[i].Add(j); visibility[j].Add(i);
                }
            }
        }

        public static float Height(Spot p)
        {
            if(p.z<0 && p.x>=MoonHalls.West)return MoonHalls.Height(p);
            float t=(p.x-NearBank)/(FarBank-NearBank);
            if(t<=0 || t>=1 || Math.Abs(p.z-BridgeZ)>BridgeHalf+.26f)return 0;
            return 4*t*(1-t)*.56f;
        }
        public static CastlePlan CourtAt(Spot p,ulong ruins=0)
        {
            if(p.z<8.68f || (ruins&ClosedGates)!=0)return null;
            var plan=p.x<0?CastlePlan.Royal:CastlePlan.Black;
            if(!plan.dark && (ruins&(1UL<<(int)Place.Castle))!=0)return null;
            if(plan.bounds.Contains(p) || p.z>plan.gate.z+.00001f && p.z<plan.bounds.z0 &&
                Math.Abs(p.x-plan.gate.x)<.93f)return plan;
            return null;
        }
        public static bool Walkable(Spot p,ulong ruins=0)
        {
            var area=CourtAt(p,ruins);
            return area!=null?area.Free(p):StreetWalkable(p,ruins);
        }
        static bool StreetWalkable(Spot p,ulong ruins)
        {
            if(!Outdoor.Contains(p))return false;
            for(int i=0;i<blocks.Count;i++)
                if(blocks[i].Contains(p) && !Cleared(i,ruins))return false;
            return true;
        }
        static bool Cleared(int i,ulong ruins)=>ruins!=0 && ((uint)(i-houseStart)<(uint)Houses.Length && (ruins & 1UL<<(i-houseStart))!=0 ||
            i>=4 && i<=6 && (ruins & 1UL<<(int)Place.Weapon)!=0 ||
            i>=courtStart && ((ruins&ClosedGates)!=0 || i==courtStart && (ruins&1UL<<(int)Place.Castle)!=0));
        public static bool Clear(Spot a,Spot b,ulong ruins=0)
        {
            if(a.z>=8.68f || b.z>=8.68f)
            {
                var first=CourtAt(a,ruins);var last=CourtAt(b,ruins);
                var area=first??last;
                if(area!=null)return (first==last || (first==null?a:b).Distance(area.gate)<.001f) && area.Line(a,b);
            }
            return StreetClear(a,b,ruins);
        }
        static bool StreetClear(Spot a,Spot b,ulong ruins)
        {
            for(int i=0;i<blocks.Count;i++)
                if(blocks[i].Intersects(a,b) && !Cleared(i,ruins))return false;
            return true;
        }
        public static Spot Nearest(Spot p, float radius=1.8f,ulong ruins=0)
        {
            if(Walkable(p,ruins))return p;
            for(float r=.14f;r<=radius;r+=.14f)
            for(int i=0;i<32;i++)
            {
                Spot candidate=p+new Spot((float)Math.Cos(i*Math.PI/16),(float)Math.Sin(i*Math.PI/16))*r;
                if(Walkable(candidate,ruins))return candidate;
            }
            return p;
        }
        // A* on a visibility graph. Only the two endpoints change from one trip to the next.
        public static bool Route(Spot a,Spot b,List<Spot> path,ulong ruins=0)
        {
            path.Clear();
            if(!Walkable(a,ruins)||!Walkable(b,ruins))return false;
            var first=CourtAt(a,ruins);var last=CourtAt(b,ruins);
            if(first!=null && first==last)return first.Join(a,b,path);
            if(first==null && last==null)return StreetRoute(a,b,path,ruins);
            if(first!=null && !first.Join(a,first.gate,path))return false;
            var from=first?.gate??a;var to=last?.gate??b;
            if(from.Distance(to)>.0001f)
            {
                var street=new List<Spot>();
                if(!StreetRoute(from,to,street,ruins)){path.Clear();return false;}
                path.AddRange(street);
            }
            if(last!=null && !last.Join(last.gate,b,path)){path.Clear();return false;}
            return true;
        }
        static bool StreetRoute(Spot a,Spot b,List<Spot> path,ulong ruins)
        {
            if(StreetClear(a,b,ruins)){path.Add(b);return true;}
            int n=corners.Count;
            var distances=new float[n];
            var previous=new int[n];
            var closed=new bool[n];
            for(int i=0;i<n;i++)
            {
                distances[i]=StreetClear(a,corners[i],ruins)?a.Distance(corners[i]):float.PositiveInfinity;
                previous[i]=-1;
            }
            while(true)
            {
                int at=-1; float best=float.PositiveInfinity;
                for(int i=0;i<n;i++)if(!closed[i])
                {
                    float score=distances[i]+corners[i].Distance(b);
                    if(score<best){best=score;at=i;}
                }
                if(at<0)return false;
                Spot here=corners[at];
                if(StreetClear(here,b,ruins))
                {
                    path.Add(b);
                    for(int i=at;i!=-1;i=previous[i])path.Add(corners[i]);
                    path.Reverse();
                    return true;
                }
                closed[at]=true;
                foreach(int i in visibility[at])
                {
                    float trial=distances[at]+here.Distance(corners[i]);
                    if(!closed[i] && trial<distances[i]){distances[i]=trial;previous[i]=at;}
                }
            }
        }
    }
}
