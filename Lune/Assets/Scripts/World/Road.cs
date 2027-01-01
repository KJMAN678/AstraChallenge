using System;
using System.Collections.Generic;

namespace Lune
{
    public static partial class Town
    {
        public static readonly Spot Meadow=new Spot(21.73f,1.48f);
        public static readonly Spot Arch=new Spot(28.35f,1.46f);
        public static readonly Spot Vault=new Spot(34.67f,2.36f);
        public static readonly Spot Beyond=new Spot(40.57f,2.03f);
        public static readonly Spot Citadel=new Spot(49.37f,4.3f);
        public static readonly Spot Pens=new Spot(45.73f,-3.4f);
        public static readonly Spot Den=new Spot(51.5f,-3.65f);
        public static readonly Spot Arena=new Spot(48.23f,.14f);
        public static readonly Spot[] Waystones={new Spot(13.45f,1.45f),Meadow,Arch,Vault,Beyond,Citadel};
        public static bool Underground(Spot s)=>MoonHalls.Inside(s) || s.x>=28.3f && s.x<=39.58f && s.z>MoonHalls.North && s.z<7.2f;
        public static string Region(Spot p)
        {
            if(MoonHalls.Inside(p))return MoonHalls.Room(p);
            if(p.x>41)return "黒曜城と北の領地";
            if(Underground(p))return "月白の地下回廊";
            if(p.x>=17.28f)return "鹿鳴きの森";
            if(p.x>=FarBank)return "東の街道";
            if(p.x>=NearBank)return "川を渡る石橋";
            if(p.x<-16 && p.z>1)return "リュネ城";
            if(p.x<-10)return "西の職人街";
            if(p.z<-7)return "南の住宅街";
            return "鐘の広場";
        }
        static void EastPass()
        {
            // Open arches on both ends connect the buried cloister to the main road.
            void Wall(float x,float z,float w,float d)=>blocks.Add(new Footprint(x-w/2-.19f,x+w/2+.19f,z-d/2-.19f,z+d/2+.19f));
            Wall(24.25f,15.96f,10.4f,5.05f);
            Wall(24.25f,15.96f,7.83f,6.83f);
            Wall(28.35f,22.4f,25.2f,6.1f);
            Wall(34.01f,6.34f,11.55f,.82f);
            foreach(float x in new[]{28.62f,39.41f})
            {
                Wall(x,-1.08f,.74f,2.43f);Wall(x,4.79f,.74f,2.85f);
            }
            Wall(31.81f,.06f,.6f,3.93f);Wall(37.41f,4.6f,.63f,2.85f);
            Wall(34.51f,4.72f,1.45f,.5f);
            Wall(35.79f,-.56f,1.65f,.51f);
            Wall(49.36f,10.6f,10.27f,2.66f);
            Wall(43.55f,7.26f,1.75f,2.82f);Wall(54.97f,7.26f,1.75f,2.82f);
            Wall(51.5f,-6.68f,4.32f,3.1f);
        }
        static void DeepPass()
        {
            void Block(Footprint f)=>blocks.Add(new Footprint(f.x0-.19f,f.x1+.19f,f.z0-.19f,f.z1+.19f));
            foreach(var wall in MoonHalls.Walls)Block(wall);
            foreach(var water in MoonHalls.Channel)Block(water);
            foreach(var fixture in MoonHalls.Fixtures)Block(fixture);
        }
    }
}
