using System;

namespace Lune
{
    // The army keeps the east-west road. The two doors on its south side
    // lead to a loop used only by parties on a dungeon contract.
    public enum Descent { Road, Library, Guardian, Treasure, WestBank, Grotto, Exit }

    internal static class MoonHalls
    {
        internal const float West=23.5f,East=41.5f,South=-22.4f,North=-2.47f;
        internal const float Divide=33.5f,Near=-10,Far=-15,Stone=28.4f,Wood=38,HalfBridge=1.30f;
        internal static readonly Spot Chest=new Spot(33,-17.56f);
        internal static readonly Spot Wolf=new Spot(37.55f,-18.65f);
        internal static readonly Spot[] Stops={
            default,new Spot(Wood,-6.83f),new Spot(Wood,-16.86f),
            Chest+new Spot(0,-1.41f),new Spot(Stone,Far-.83f),
            new Spot(Stone,-6.37f),new Spot(30.10f,-.54f)
        };
        // Unpadded bounds shared with scenery, cartography and routing.
        internal static readonly Footprint[] Walls={
            new Footprint(West,29,North-.39f,North+.39f),
            new Footprint(31.25f,36.5f,North-.39f,North+.39f),
            new Footprint(38.98f,East,North-.39f,North+.39f),
            new Footprint(West-.34f,West+.34f,South,North),
            new Footprint(East-.34f,East+.34f,South,North),
            new Footprint(West,East,South-.34f,South+.34f),
            new Footprint(Divide-.34f,Divide+.34f,Near,North)
        };
        internal static readonly Footprint[] Channel={
            new Footprint(West,Stone-HalfBridge,Far,Near),
            new Footprint(Stone+HalfBridge,Wood-HalfBridge,Far,Near),
            new Footprint(Wood+HalfBridge,East,Far,Near)
        };
        internal static readonly Footprint[] Fixtures={
            new Footprint(24,26.57f,-8.46f,-3.42f),     // crystal spring
            new Footprint(30.66f,33.16f,-9.26f,-6.86f),
            new Footprint(34,34.91f,-8.96f,-3.55f),    // library stacks
            new Footprint(40.14f,41.27f,-8.87f,-3.59f),
            new Footprint(35.36f,36.53f,-7.54f,-5.29f), // reading table
            new Footprint(Chest.x-1.18f,Chest.x+1.18f,Chest.z-.59f,Chest.z+.59f),
            new Footprint(30.64f,35.36f,-16.55f,-15.5f), // crescent arch
            new Footprint(24.12f,25.65f,-21.86f,-15.51f),
            new Footprint(40,41.26f,-21.89f,-16.69f)
        };
        internal static bool Inside(Spot p,float margin=0)=>p.x>=West-margin && p.x<=East+margin &&
            p.z>=South-margin && p.z<=North+margin;
        internal static string Room(Spot p)=>p.z<=Far?"月白の宝物庫":p.z<Near?
            (p.x<Divide?"水晶の石橋":"書庫の吊り橋"):p.x<Divide?"水晶の洞窟":"月白の地下書庫";
        internal static float Height(Spot p)
        {
            if(p.z<Far-.4f || p.z>Near+.4f)return 0;
            bool stone=Math.Abs(p.x-Stone)<HalfBridge;
            if(!stone && Math.Abs(p.x-Wood)>=HalfBridge)return 0;
            float t=(p.z-Far+.4f)/(Near-Far+.8f);
            return 4*t*(1-t)*(stone?.30f:.125f);
        }
        internal static Spot Slot(Descent leg,int i)
        {
            // Form two files before the stone bridge. A shortest path straight
            // from the chest funnels everyone through its south-east corner.
            if(leg==Descent.WestBank || leg==Descent.Grotto)
                return Stops[(int)leg]+new Spot(i%2==0?.61f:-.69f,-1.57f*(i/2));
            float side=i==0?0:i==1?-.66f:i==2?.66f:0;
            float behind=i==0?0:i==3?1.66f:.85f;
            if(leg==Descent.Treasure){side*=2.05f;behind*=.81f;}
            if(leg>=Descent.Treasure)behind=-behind;
            return Stops[(int)leg]+new Spot(side,behind);
        }
    }

    public sealed partial class World
    {
        public bool ChestOpen=>Data.chestDay==Day+1;
        internal const int ChestShare=12;

        void AdvanceDestination(Company c)
        {
            c.stage=Journey.Going;
            if(c.waypoint<EndPoint(c)){c.waypoint++;MoveParty(c);return;}
            if(c.mission!=Mission.Dungeon || c.royalOrder || c.depth==Descent.Exit)
            {
                JourneyHome(c,false);return;
            }
            var here=c.depth++;
            if(here==Descent.Road || here==Descent.Guardian || here==Descent.WestBank){MoveParty(c);return;}

            // Stop to read the map, examine the treasure or admire the spring.
            // The next leg is already stored so a reload can't claim the chest twice.
            var leader=PersonAt(c.leader);
            bool treasure=here==Descent.Treasure;
            bool found=treasure && !ChestOpen && leader.Ground.Distance(MoonHalls.Chest)<2.35f;
            if(found)
            {
                Data.chestDay=Day+1;Data.chestAt=Now;
                c.spoils+=ChestShare;
                Note(Fact.Quest,leader,$"{leader.name}の一行が月白の宝物庫で宝箱を開いた。帰還時に一人{ChestShare}Gの取り分。").With(c.roster.ToArray());
            }
            long pause=found?4*Hz:3*Hz;
            c.stage=Journey.Rest;c.wake=Now+pause;
            Spot focus=treasure?MoonHalls.Chest:here==Descent.Library?new Spot(36,-6.39f):new Spot(25,-5.92f);
            foreach(int id in c.roster)
            {
                var p=PersonAt(id);
                if(!p.CanFight)continue;
                SetActTicks(p,Intent.Rest,pause);p.Face(focus);
            }
            if(c.roster.Count>1)
                Discuss(leader,PersonAt(c.roster[1]),found?Topic.Treasure:here==Descent.Library?Topic.Book:Topic.Adventure,
                    pause,found?Topic.Coins:Topic.Adventure);
        }
    }
}
