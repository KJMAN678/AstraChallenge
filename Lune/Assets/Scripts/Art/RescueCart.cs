using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // The guild's covered rescue litter remains identifiable through pickup,
    // transport and delivery. On revival the normal actor takes its place.
    public sealed class RescueCart : Actor
    {
        readonly Person patient;
        readonly Piece bed,chassis;
        readonly Piece[] wheels=new Piece[2];
        const int Cedar=0x744127,Iron=0x3e4546,Oak=0xa97043,Gold=0xe0ac60;
        public RescueCart(Person person)
        {
            patient=person;
            bed=Add("Covered rescue litter");
            var g=bed.mesh;
            g.Box(default,.704f,.093f,1.88f,Oak);
            for(int j=0;j<2;j++)
            {
                int side=j*2-1;
                g.Box(X(.323f*side),.079f,.121f,2.12f,Cedar);
                g.Box(Z(.898f*side),.683f,.171f,.09f,Cedar);
                for(int k=0;k<3;k++)
                    g.Box(P(.323f*side,.017f,(k-1)*.72f),.091f,.123f,.057f,Gold);
            }
            g.Box(Y(.09f),.59f,.122f,1.728f,0x9a795a);
            int fold=g.Count;
            g.Lathe(default,0xeee1bf,10,new Band(-.815f,.099f,.09f),new Band(-.685f,.144f,.143f),
                new Band(-.49f,.154f,.148f),new Band(-.362f,.265f,.17f),new Band(.1f,.242f,.168f),
                new Band(.62f,.173f,.119f),new Band(.824f,.112f,.08f));
            g.Spin(fold,default,Rotation(0,90));
            for(int k=fold;k<g.Count;k++)g.points[k]+=Y(.242f);
            g.Ball(P(0,.237f,-.669f),.158f,.149f,.183f,0xe6d8b8);
            g.Ball(P(0,.237f,.724f),.152f,.122f,.13f,0xe6d8b8);
            int band=g.Count;
            g.Lathe(default,0x34586a,9,new Band(-.361f,.27f,.182f),new Band(.22f,.242f,.172f));
            g.Spin(band,default,Rotation(0,90));
            for(int k=band;k<g.Count;k++)g.points[k]+=Y(.248f);
            g.Box(P(0,.421f,-.085f),.152f,.017f,.152f,Gold,45);
            g.Box(P(0,.432f,-.084f),.087f,.014f,.087f,0x4b716f,45);
            chassis=Add("Litter undercarriage");g=chassis.mesh;
            g.Pole(P(-.525f,.315f,0),P(.525f,.315f,0),.064f,.064f,Iron,8);
            for(int j=0;j<2;j++)
            {
                int side=j*2-1;
                g.Beam(P(.314f*side,.411f,-.871f),P(.26f*side,.76f,1.085f),.072f,.078f,Cedar);
                g.Beam(P(.26f*side,.76f,1.054f),P(.26f*side,.761f,1.362f),.059f,.059f,Oak);
                var wheel=wheels[j]=Add("Litter wheel");
                var m=wheel.mesh;
                m.Pole(X(-.077f),X(.079f),.079f,.076f,Gold,9);
                for(int k=0;k<14;k++)
                {
                    V At(int n)=>P(0,.314f*Sin(Tau*n/14),.314f*Cos(Tau*n/14));
                    m.Beam(At(k),At(k+1),.072f,.049f,Iron);
                    m.Beam(At(k)*.9f,At(k+1)*.9f,.064f,.046f,Oak);
                    if(k%2==0)m.Beam(default,At(k)*.89f,.034f,.03f,Oak);
                }
            }
        }
        public override void Pose(World w,float dt,float fraction=0)
        {
            var mover=w.PersonAt(patient.carrier);
            bool rolling=mover!=null && mover.rescuing==patient.id && mover.act==Intent.Fetch;
            var face=Rotation(rolling?mover.Facing:patient.inChapel?0:patient.heading);
            Spot place=Position(w,patient);
            V surface=P(place,Town.Height(place)+.054f);
            bed.position=surface+Y(rolling?.476f:.117f);bed.rotation=face;
            chassis.visible=rolling;chassis.position=surface;chassis.rotation=face;
            for(int j=0;j<2;j++)
            {
                wheels[j].visible=rolling;
                if(rolling)wheels[j].Place(chassis,P(j==0?-.426f:.426f,.315f,0),Rotation(0,(mover.distance/.318f)%Tau/Deg));
            }
        }
        internal static Spot Position(World w,Person patient)
        {
            var mover=w.PersonAt(patient.carrier);
            bool rolling=mover!=null && mover.rescuing==patient.id && mover.act==Intent.Fetch;
            var face=Rotation(rolling?mover.Facing:patient.heading);
            Spot place=patient.pos;
            if(rolling)
            {
                V behind=V.Transform(Z(-1.41f),face);
                var desired=mover.Ground+new Spot(behind.X,behind.Z);
                place=Town.Clear(mover.Ground,desired,w.PassableSites)?desired:Town.Nearest(desired,1.6f,w.PassableSites);
            }
            else if(patient.inChapel)
            {
                int slot=0;
                foreach(var body in w.Data.people)
                {
                    if(body==patient)break;
                    if(!body.army&&!body.wild && body.inChapel && w.CanReturn(body))slot++;
                }
                place+=new Spot(-1.55f+(slot%5)*.77f,-.59f-2.12f*(slot/5));
            }
            return place;
        }
    }
}
