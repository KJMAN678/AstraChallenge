using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        // Infants share the family complexion and hair, with a cloth wrap in place of work gear.
        void Swaddle(Geo g,Geo straps)
        {
            g.Lathe(default,Linen,13,new Band(.01f,.033f,.04f),new Band(.043f,.087f,.083f),
                new Band(.19f,.114f,.09f),new Band(.307f,.113f,.084f),new Band(.335f,.063f,.054f));
            g.Lathe(default,cloth,13,new Band(.004f,.031f),new Band(.027f,.085f,.079f),
                new Band(.122f,.117f,.1f),new Band(.218f,.122f,.091f));
            g.Lathe(default,Thread,13,new Band(.197f,.123f,.095f),new Band(.216f,.124f,.094f));
            for(int i=-1;i<2;i+=2)
            {
                g.Beam(P(.088f*i,.304f,.054f),P(-.028f*i,.215f,.095f),.028f,.01f,cloth2);
                g.Ball(P(.049f*i,.268f,.087f),.026f,.026f,.025f,skin,7,4);
                straps.Beam(P(.092f*i,.12f,-.01f),P(.16f*i,.641f,-.19f),.035f,.023f,cloth2);
                straps.Beam(P(.16f*i,.641f,-.19f),P(.147f*i,.604f,-.305f),.036f,.024f,cloth);
            }
            var cradle=book.mesh;
            cradle.Box(Y(.138f),.394f,.122f,.7f,Chestnut);
            cradle.Box(Y(.2f),.361f,.063f,.67f,Linen);
            for(int k=-1;k<2;k+=2)
            {
                for(int i=0;i<3;i++)
                {
                    float y=.12f+i*.039f;
                    cradle.Box(P(k*.19f,y,0),.028f,.034f,.684f,Leather);
                    cradle.Box(P(0,y,k*.333f),.37f,.034f,.029f,Leather);
                }
                for(int j=-1;j<=1;j+=2)cradle.Box(P(k*.184f,.113f,j*.306f),.034f,.226f,.036f,Buckle);
            }
        }
        void PoseYoung(World world,float t,float fraction)
        {
            bool carried=Indoors.Carried(world,person,out var adult);
            var root=carried?Indoors.CarrierPoint(adult,person):Indoors.Root(person);
            float facing=carried?adult.Facing+180:person.heading;
            float bob=Sin(t*2.83f+person.id)*.004f;
            if(carried && adult.Walking)
            {
                root+=P(adult.Velocity)*(fraction/World.Hz);
                bob+=.014f*Sin(Tau*adult.WalkDistance/.61f);
            }
            var turn=Rotation(facing);
            float k=.91f+.074f*person.age;
            body.position=root+(carried?Y(bob):V.Transform(P(0,.322f+bob,.225f),turn)*k);
            body.rotation=turn*Rotation(0,carried?-5:-86,2*Sin(t*1.1f));
            body.scale=k;
            head.Place(body,P(0,.396f,.012f),Rotation(14*Sin(t*.93f),9+4*Sin(t*1.63f)));
            head.scale=.68f*k;
            shade.visible=!carried;shade.position=root+Y(.001f);shade.scale=.48f*k;
            book.visible=!carried;book.position=root;book.rotation=turn;book.scale=k;
            wrap.visible=carried;wrap.Place(body,default);
            sword.visible=shield.visible=tool.visible=false;
        }
    }
}
