using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;
using static Lune.MoonHalls;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void Reliquary(Geo g,Geo light)
        {
            V o=P(Chest);
            // A compass of brass and lapis leads from either bridge to the chest.
            for(int i=0;i<64;i++)
            {
                float a=Tau*i/64;
                V centre=o+P(0,.016f,-1.15f);
                g.Box(centre+Rad(a)*3.07f,.29f,.023f,.192f,i%2==0?Granite:Basalt,a/Deg);
                g.Box(centre+Rad(a)*2.92f,.291f,.016f,.045f,Inlay,a/Deg);
                if(i%4!=0)continue;
                V u=centre+Rad(a)*2.76f,l=centre+Rad(a-Tau/72)*2.21f,r=centre+Rad(a+Tau/72)*2.21f;
                g.Tri(l,u,r,i%2==0?Inlay:0x5e929b);
                light.Box(centre+Y(.015f)+Rad(a)*3.07f,.124f,.017f,.122f,0x6ec7d4,a/Deg+45);
            }
            for(int side=-1;side<=1;side+=2)
            {
                V p=o+P(2.02f*side,0,1.38f);
                Column(g,p,1.75f);Beacon(g,light,p+Y(1.75f));
                // Broken vaults flank the intact central arch.
                for(int i=0;i<4;i++)
                {
                    V v=P(side<0?24.73f:40.62f,0,-16.88f-i*1.45f);
                    Column(g,v,i==0?2.95f:i==1?1.65f:.98f);
                    if(i==1)Beacon(g,light,v+Y(1.65f),.88f);
                    for(int j=0;j<4;j++)
                        g.Ball(v+Rad(j*1.85f)*.43f,.42f,mine.Range(.19f,.58f),.41f,mine.Tone(Granite,.21f),5,3);
                }
                V pier=o+P(side*1.27f,0,1.67f);
                Column(g,pier,2.12f);
                g.Box(pier+P(0,1.24f,-.283f),.243f,.247f,.036f,Inlay,0,0,45);
                light.Box(pier+P(0,1.24f,-.308f),.152f,.153f,.03f,0x50aace,0,0,45);
            }
            var axis=o+P(0,2.09f,1.67f);
            for(int j=0;j<13;j++)
            {
                float a=Tau*(j+.5f)/26;
                V d=P(Cos(a),Sin(a),0);
                g.Box(axis+d*1.27f,.58f,.308f,.68f,j==6?Inlay:mine.Tone(Granite,.22f),0,0,a/Deg);
                g.Box(axis+d*1.01f-Z(.354f),.057f,.25f,.035f,Inlay,0,0,a/Deg);
            }
            // A crescent hangs from the arch's keystone.
            V moon=axis+P(0,.015f,-.023f);
            for(int i=0;i<24;i++)
            {
                V Ray(int j,float t)
                {
                    float a=Tau*(.15625f+j*(.6875f/24));
                    // The two circular arcs meet only at the crescent's tips.
                    return moon+P(.67f*Cos(a)+t*.42f*Sin(j*Tau/48),.67f*Sin(a)* (1-.2f*t*Sin(j*Tau/48)),-.031f);
                }
                light.Face(Ray(i,0),Ray(i+1,0),Ray(i+1,1),Ray(i,1),0xef9227);
            }
            g.Pole(moon+Y(.60f)-Z(.031f),moon+Y(1.13f),.023f,.022f,Inlay,6);
            light.Box(moon+X(.38f),.153f,.157f,.11f,0x5fdfee,0,0,45);

            // Brass straps follow a curved wooden lid hinged at its back edge.
            g.Box(o+Y(.06f),2.28f,.12f,1.16f,Basalt);
            g.Box(o+Y(.14f),2.15f,.067f,1.10f,Vein);
            g.Box(o+Y(.48f),1.69f,.62f,.89f,0x4a232b);
            for(int j=0;j<3;j++)g.Box(o+P(0,.355f+.147f*j,-.456f),1.66f,.136f,.034f,mine.Tone(0x9b412e));
            int band=0xe49536;
            foreach(float h in new[]{.235f,.745f})g.Box(o+Y(h),1.78f,.097f,.97f,band);
            foreach(float x in new[]{-.802f,-.53f,.53f,.802f})g.Box(o+P(x,.483f,0),.112f,.51f,.996f,band);
            g.Box(o+P(0,.684f,-.516f),.279f,.275f,.071f,Inlay,0,0,45);
            light.Box(o+P(0,.686f,-.563f),.147f,.141f,.045f,0x179fb8,0,0,45);
            for(int j=0;j<46;j++)
            {
                float x=mine.Range(-.711f,.711f),z=mine.Range(-.34f,.337f);
                V v=o+P(x,.791f+mine.Range(-.005f,.033f),z);
                light.Pole(v,v+Y(.027f),.077f,.077f,mine.Tone(0xeb9b31,.18f),7);
            }
            cofferLid=Add("Hinged moon coffer",Surface.Vault);
            cofferLid.position=o+P(0,.825f,.47f);
            var lid=cofferLid.mesh;
            for(int j=0;j<9;j++)
            {
                float a=Tau*(j+.5f)/18;
                V along=P(0,Sin(a),Cos(a)),p=along*.454f-Z(.47f);
                lid.Box(p,1.71f,.167f,.063f,mine.Tone(0x993e27),0,-a/Deg);
                foreach(float x in new[]{-.802f,-.53f,.53f,.802f})
                    lid.Box(p+X(x),.119f,.174f,.097f,band,0,-a/Deg);
            }
            foreach(float x in new[]{-.86f,.86f})
                for(int i=0;i<9;i++)
                {
                    V at=X(x)-Z(.47f);
                    V Edge(int j)=>at+P(0,Sin(Tau*j/18),Cos(Tau*j/18))*.46f;
                    lid.Tri(at,Edge(i),Edge(i+1),Cedar);
                }
            lid.Box(P(0,.024f,-.47f),1.75f,.062f,.973f,Inlay);
            treasureGleam=Add("Gold motes",Surface.Rune);
            for(int j=0;j<15;j++)
            {
                V v=Rad(j*2.4f)*mine.Range(.22f,.84f)+Y(mine.Range(0,.71f));
                treasureGleam.mesh.Box(v,.031f,.13f,.03f,0xffd56b,20);
                treasureGleam.mesh.Box(v,.11f,.031f,.03f,0xffd56b,20);
            }
        }

        void AnimateTreasure(World world,float seconds)
        {
            float t=world.ChestOpen?(world.Now-world.Data.chestAt)/(float)World.Hz:-1;
            float f=Math.Clamp(t/.68f,0,1);
            cofferLid.rotation=Rotation(0,103*f*f*(3-2*f));
            treasureGleam.visible=t>.23f && t<3;
            if(!treasureGleam.visible)return;
            treasureGleam.scale=Math.Clamp(Math.Min((t-.23f)*3,3-t),0,1);
            treasureGleam.position=P(Chest,.872f+t*.55f);
            treasureGleam.rotation=Rotation(seconds*27f);
        }
    }
}
