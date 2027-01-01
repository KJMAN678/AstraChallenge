using System;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        public readonly V[] Lamps=new V[8];
        readonly float[] brightness=new float[8];
        public V OcclusionPoint=>look.HasValue?P(look.Value,1.02f+Town.Height(look.Value)):P(0,-500,0);
        void GatherLight()
        {
            V focus=Camera.focus;
            for(int k=0;k<8;k++)brightness[k]=float.MaxValue;
            void Offer(V point)
            {
                float distance=V.DistanceSquared(point,focus);
                if(distance>=brightness[7])return;
                int index=7;
                while(index>0 && brightness[index-1]>distance)
                {
                    brightness[index]=brightness[index-1];Lamps[index]=Lamps[index-1];index--;
                }
                Lamps[index]=point;brightness[index]=distance;
            }
            if(World.IsRealm)
            {
                void CastleLight(CastlePlan a)
                {
                    Offer(P(a.table,1.31f)+P(-1.06f,0,.463f));
                    Offer(P(a.throne,1.63f));
                    Offer(P(a.quarters,1.47f));
                    if(a.dark)Offer(P(CastlePlan.Nest,.97f));
                    foreach(var point in a.sconces)Offer(P(point,1.46f));
                }
                if(World.Available((int)Place.Castle))CastleLight(CastlePlan.Royal);
                CastleLight(CastlePlan.Black);
            }
            Offer(P(-5.07f,1.81f,.78f));Offer(P(5.51f,1.47f,2.585f));Offer(P(10.49f,1.47f,2.585f));
            Offer(P(-11.44f,1.02f,-7.86f));
            for(int i=0;i<Town.Houses.Length;i++)
            {
                if(!World.Available(i))continue;
                var h=Town.Houses[i];
                if(RoofsVisible)Offer(P(h.Door,1.59f)+X(-.81f));
                else if(i!=(int)Place.Toilet && (!World.IsRealm || i!=(int)Place.Castle))
                    Offer(P(h.x+h.width*.5f-.316f,.87f,h.z+h.depth*.5f-.08f));
            }
        }
    }
}
