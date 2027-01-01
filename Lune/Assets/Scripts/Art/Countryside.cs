using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void Foliage()
        {
            foreach(var t in new[]{P(-8.98f,2.8f,-1.72f),P(-9.19f,3.6f,-7.8f),
                P(-1.77f,2.24f,3.98f),P(4.167f,3.094f,4.03f),P(4.522f,2.5f,-6.33f),
                P(2.87f,2.06f,-9.56f),P(-7.93f,3.09f,-8.63f),P(11.89f,3.86f,3.88f),
                P(12.32f,2.71f,-1.77f),P(15.88f,4.17f,4.52f),P(15.843f,3.56f,-2.43f)})
                Tree(P(t.X,0,t.Z),t.Y);
            foreach(var pot in Town.Planters)Flowers(P(pot.at,pot.height),.44f,true);
            for(int i=0;i<260;i++)
            {
                float x=i<130?r.Range(4.62f,5.2f):r.Range(10.81f,11.49f);
                float z=r.Range(-13,17);
                if(Math.Abs(z-Town.BridgeZ)<1.43f)continue;
                Bush(P(x,-.071f,z),r.Range(.09f,.372f));
            }
            for(int i=0;i<68;i++)
            {
                float a=r.Range(0,Tau);
                var p=Rad(a)*r.Range(4.96f,7.59f);
                if(Math.Abs(p.X)<1.46f || p.X>=4.76f || (p.X<0&&p.Z>-.48f) || Math.Abs(p.Z-Town.BridgeZ)<1.52f)continue;
                Bush(p-Y(.065f),r.Range(.127f,.359f));
            }
            for(int i=0;i<46;i++)
            {
                V v=P(r.Range(-5.73f,-2.26f),r.Range(2.29f,2.63f),4.129f);
                masks[0].mesh.Ball(v,.113f,r.Range(.12f,.36f),.17f,r.Tone(Moss,.27f),6,3);
            }
        }
        void Tree(V p,float centre)
        {
            var top=p+Y(centre);
            var branch=Add("Boughs");
            var crown=Add("Crown",Surface.Canopy);
            canopies.Add((branch,crown,top,centre*.626f));
            int bark=identity==Landmark.Grove?0xc8bda1:Oak;
            int green=Region==14?0xb45625:identity==Landmark.Grove?0x558049:0x788c37;
            float k=centre/3.1f;
            branch.mesh.Pole(p-Y(.15f),top,.152f*k,.056f*k,bark,7);
            for(int j=0;j<8;j++)
            {
                V f=Rad(j*2.4f),v=top+(f*r.Range(.37f,1.11f)+Y(r.Range(-.526f,.43f)))*k;
                branch.mesh.Pole(p+Y(centre*.445f),v,.075f*k,.028f*k,r.Tone(bark),6);
                float rad=r.Range(.688f,1.017f)*k;
                crown.mesh.Ball(v,rad,rad*.92f,rad*.94f,r.Tone(j%2==1?green:Region==14?0xcf7f2a:0x8c9d37,.22f),7,4);
                for(int i=0;i<6;i++)
                {
                    V a=v+Rad(i*Tau/6)*rad*.82f+Y(r.Range(-.439f,.515f)*rad);
                    crown.mesh.Ball(a,rad*.524f,rad*.4f,rad*.483f,r.Tone(i%3==0?(Region==14?0xf2a030:0x99a647):green,.25f),6,3);
                }
            }
            crown.mesh.Ball(top+Y(.657f*k),1.05f*k,.839f*k,1.04f*k,r.Tone(Region==14?0xe69731:Sap),8,4);
            ShadowRing(p+Y(.024f),1.65f*k,1.43f*k);
        }
        void Bush(V p,float k)
        {
            leaves.Ball(p+Y(.42f*k),k,.966f*k,.85f*k,r.Tone(Moss,.32f),6,3);
            for(int i=0;i<6;i++)
            {
                V v=p+Y(.319f*k)+Rad(i*Tau/6)*k*.8f;
                leaves.Ball(v,.467f*k,.559f*k,.464f*k,r.Tone(i%3==1?Pine:Sap,.21f),5,3);
                if(r.Next(4)==1)leaves.Ball(v+Y(.6f*k),.041f,.032f,.035f,r.Next(4)==1?0xf9b833:Ivory,5,2);
            }
        }
        void Flowers(V p,float k,bool planter)
        {
            if(planter)
            {
                detail.Lathe(p,0xa24f34,9,new Band(0,k*.41f),new Band(k*.69f,k*.6f),
                              new Band(k*.86f,k*.66f),new Band(k*.93f,k*.645f));
                detail.Pole(p+Y(.813f*k),p+Y(.90f*k),k*.71f,k*.713f,0xd5834a,9);
                ShadowRing(p+Y(.034f),k*.92f,k*.86f);
                p+=Y(k*.9f);
            }
            for(int i=0;i<26;i++)
            {
                var a=p+Rad(i*2.4f)*r.Range(0,.63f)*k;
                V b=a+Rad(i*2.4f)*.227f*k+Y(k*r.Range(.223f,.867f));
                V c=(a+b)*.5f;
                leaves.Pole(a,b,.012f,.009f,r.Tone(Pine,.16f),4);
                leaves.Ball(c,k*.27f,k*.35f,k*.24f,r.Tone(Moss,.29f),5,3);
                int tint=i%3==0 ? 0xffbb42 : i%4==0?0xe35031:0xfff3d8;
                leaves.Ball(b,.052f,.045f,.052f,tint,6,3);
            }
        }
        void Outskirts()
        {
            for(int i=0;i<270;i++)
            {
                float x=r.Range(-35,51),z=r.Range(-31,40);
                if(MoonHalls.Inside(new Spot(x,z),1.7f))continue;
                if(HasCourts && (x>39 && z>7 && z<33 || x< -11.5f && x>-33 && z>7 && z<30))continue;
                if((x>-27 && x<18 && z>-21 && z<18) || (x>17 && z>-13 && z<14) || (x>4.75f&&x<11.25f) || Math.Abs(z-1.45f)<1.8f)continue;
                if(x>=-30.82f && x<=-20 && z>=-26.07f && z<8 || x>=-20 && x<5 && z>=-25.76f && z<=-19.95f ||
                   x>11.25f && x<21.18f && z>=-25.49f && z< -2.2f)continue;
                V v=P(x,-.085f,z);
                float h=r.Range(1.8f,5.4f);
                // Keep the southern foreground below the chest and the exit
                // even when the viewer is panning without a tracked resident.
                if(x>19 && x<43 && z<MoonHalls.South && z>MoonHalls.South-9)
                    h=Math.Min(h,Math.Max(.94f,(MoonHalls.South-z)*.46f));
                detail.Pole(v,v+Y(h*.75f),.151f,.086f,Cedar,6);
                for(int j=0;j<3;j++)
                    leaves.Pole(v+Y(h*(.18f+j*.212f)),v+Y(h*(.63f+j*.212f)),h*(.24f-.046f*j),0,r.Tone(j==0?0x32583e:0x52743f,.27f),8);
            }
        }
    }
}
