using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    internal static class Regalia
    {
        public static void Crown(Geo mesh,V origin,float k)
        {
            const int gold=0xf5b745,high=0xffdf87,deep=0x996329,garnet=0xc31f36,velvet=0x7e142b;
            V At(float x,float y,float z)=>origin+P(x,y,z)*k;
            mesh.Lathe(origin,velvet,14,new Band(.019f*k,.129f*k),new Band(.095f*k,.12f*k),
                new Band(.125f*k,.094f*k),new Band(.142f*k,.023f*k));
            mesh.Pole(At(0,0,0),At(0,.076f,0),.154f*k,.147f*k,gold,14);
            mesh.Pole(At(0,0,0),At(0,.013f,0),.159f*k,.161f*k,deep,14);
            mesh.Pole(At(0,.065f,0),At(0,.082f,0),.153f*k,.154f*k,high,14);
            for(int i=0;i<7;i++)
            {
                V u=Rad(i*Tau/7);
                float h=i==0?.191f:.137f;
                var tip=At(0,h,0)+u*(.163f*k);
                mesh.Pole(At(0,.076f,0)+u*.126f*k,tip,.044f*k,.008f*k,gold,4);
                mesh.Ball(tip,.014f*k,.017f*k,.014f*k,high,6,3);
                mesh.Ball(At(0,.043f,0)+u*(.1535f*k),k*.022f,k*.026f,k*.022f,i%2==0?garnet:0x275966,6,3);
            }
            mesh.Ball(At(0,.144f,0),.029f*k,.034f*k,.029f*k,high,6,3);
        }
    }
}
