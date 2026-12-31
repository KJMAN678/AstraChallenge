using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        const int Layers=8;
        readonly Piece[] flakes=new Piece[Layers],drops=new Piece[Layers];
        void Weather()
        {
            for(int j=0;j<Layers;j++)
            {
                var flake=flakes[j]=Add("Snow",Surface.Weather);
                var drop=drops[j]=Add("Rain",Surface.Weather);
                float z=2.58f-j*.83f;
                for(int i=0;i<189;i++)
                {
                    float u=r.Range(-2.25f,2.25f),v=r.Range(-.8f,.8f);
                    V pos=Lens.Right*u+Lens.Up*v+Lens.Forward*z*.088f;
                    float s=r.Range(.0007f,.00256f);
                    flake.mesh.Face(pos-Lens.Right*s,pos+Lens.Up*s*1.23f,pos+Lens.Right*s,pos-Lens.Up*s,0xeef8ff);
                    V up=Lens.Up*r.Range(.015f,.035f)+Lens.Right*.0058f;
                    drop.mesh.Tri(pos-Lens.Right*.00055f,pos+up,pos+Lens.Right*.00055f,0xb6d5e9);
                }
            }
        }
        void Clouds(World world,float t,Lens lens)
        {
            bool snowy=world.WeatherIndex==3,wet=world.WeatherIndex==2;
            for(int j=0;j<Layers;j++)
            {
                var b=flakes[j];var a=drops[j];
                b.visible=snowy;a.visible=wet;
                if(!(snowy||wet))continue;
                Piece actor=snowy?b:a;
                float time=(t*(snowy?.14f:.94f)*(1+.047f*j)+.127f*j)%1;
                actor.scale=lens.height;
                actor.position=lens.focus+(Lens.Up*((.5f-time)*2.62f)+Lens.Right*
                    (snowy?.113f*Sin(t*.74f+j):.08f-time*.39f)-Lens.Forward*.73f)*lens.height;
            }
        }
    }
}
