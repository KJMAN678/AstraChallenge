using System;
using System.Collections.Generic;

namespace Lune
{
    public enum Place
    {
        Inn, Tower, Bakery, Weapon, Stone, Forge, River, Roof, Watch, Mill, Bath, Toilet,
        Nursery, Church, Guild, Armour, Goods, Barracks, Castle, Lodge, Blue, Wind, Well, Grove,
        Owl, Garden, Vine
    }
    public static partial class Town
    {
        public static readonly int[] Homes={6,7,3,4,8,9,19,20,21,22,23,24,25,26,27,28,29,30,31,32,33,34,35,36,37,38,39,40,41,42,43,44,45,46,47};
        public static readonly Spot Training=new Spot(-20.15f,-3.52f);
        public static readonly Spot Concert=new Spot(-1.10f,-1.53f);
        public static readonly Spot[] Seats={new Spot(1.66f,1.03f),new Spot(-1.5f,1.44f),new Spot(1.89f,2.72f),
            new Spot(-2.18f,3.37f),new Spot(2.73f,-1.21f),new Spot(3.51f,.45f)};
        public static Spot Door(int building)=>Houses[building].Door;
        public static Spot At(Place place)=>Houses[(int)place].Door;
        public static bool IsHome(int building)=>Array.IndexOf(Homes,building)>=0;
        public static int NearestHouse(Spot p,float limit=1.6f)
        {
            int id=-1;
            for(int i=0;i<Houses.Length;i++)
            {
                float d=p.Distance(Door(i));
                if(d<limit){limit=d;id=i;}
            }
            return id;
        }
    }
}
