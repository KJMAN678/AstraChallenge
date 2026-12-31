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
            Offer(P(-5.07f,1.81f,.78f));Offer(P(5.51f,1.47f,2.585f));Offer(P(10.49f,1.47f,2.585f));
            Offer(P(-11.44f,1.02f,-7.86f));
            for(int i=0;i<Town.Houses.Length;i++)
            {
                if(!World.Available(i))continue;
                var h=Town.Houses[i];Offer(P(h.Door,1.59f)+X(-.81f));
                if(look.HasValue && h.Bounds.Contains(look.Value))Offer(P(h.x+.71f,1.41f,h.z+h.depth/2-.45f));
            }
        }
    }
}
