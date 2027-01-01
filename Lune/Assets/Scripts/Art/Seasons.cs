using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        const int Layers=8;
        readonly Piece[] flakes=new Piece[Layers],drops=new Piece[Layers],squalls=new Piece[Layers];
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
        void BuildSqualls()
        {
            var storm=new Seed(78401);
            for(int j=0;j<Layers;j++)
            {
                var slant=squalls[j]=Add("Gusts",Surface.Weather);
                for(int i=0;i<245;i++)
                {
                    var pos=Lens.Right*storm.Range(-2.4f,2.9f)+Lens.Up*storm.Range(-.77f,.77f);
                    var tip=(Lens.Up+Lens.Right*.91f)*storm.Range(.014f,.057f);
                    var edge=(Lens.Right-Lens.Up)*storm.Range(.00042f,.00086f);
                    slant.mesh.Tri(pos-edge,pos+tip,pos+edge,i%3==0?0xc9e8ee:0x89a8c4);
                }
            }
        }
        void Clouds(World world,float t,Lens lens)
        {
            bool snowy=world.WeatherIndex==3,wet=world.WeatherIndex==2;
            if(lens.height<23 && Town.Underground(new Spot(lens.focus.X,lens.focus.Z)))snowy=wet=false;
            for(int j=0;j<Layers;j++)
            {
                var b=flakes[j];var a=drops[j];
                b.visible=snowy;a.visible=wet && !world.Storming;squalls[j].visible=wet && world.Storming;
                if(!(snowy||wet))continue;
                Piece actor=snowy?b:world.Storming?squalls[j]:a;
                if(actor==squalls[j])
                {
                    float phase=(t*(.93f+j*.034f)+.137f*j)%1;
                    float x=(.5f-phase)*2.36f+.062f*Sin(2.1f*t+j);
                    actor.scale=lens.height;
                    actor.position=lens.focus+(Lens.Up*((.5f-phase)*2.6f)+Lens.Right*x-Lens.Forward*.69f)*lens.height;
                    continue;
                }
                float time=(t*(snowy?.14f:.94f)*(1+.047f*j)+.127f*j)%1;
                actor.scale=lens.height;
                actor.position=lens.focus+(Lens.Up*((.5f-time)*2.62f)+Lens.Right*
                    (snowy?.113f*Sin(t*.74f+j):.08f-time*.39f)-Lens.Forward*.73f)*lens.height;
            }
        }
    }
}
