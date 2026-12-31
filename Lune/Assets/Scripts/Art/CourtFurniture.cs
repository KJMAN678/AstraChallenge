using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void AtHome(CourtView v,Heraldry c)
        {
            var a=v.plan;
            var g=v.garden.mesh;
            // The seats are also the destinations used by the household simulation.
            for(int i=0;i<6;i++)
            {
                var p=P(a.Seat(i));
                float s=i<3?1:-1;
                for(int j=-1;j<=1;j+=2)
                {
                    var leg=p+X(j*.203f);
                    g.Box(leg+Y(.223f),.082f,.445f,.382f,Oak);
                    g.Box(leg+Y(.053f),.101f,.088f,.477f,Dark);
                }
                g.Box(p+Y(.16f),.52f,.057f,.061f,Cedar);
                g.Box(p+Y(.409f),.597f,.074f,.436f,Planks);
                g.Box(p+P(0,.458f,s*.021f),.548f,.046f,.391f,c.cloth);
                g.Box(p+P(0,.486f,s*.137f),.517f,.01f,.028f,Gold);
            }
            // Winged standards frame the throne without hiding a seated ruler.
            var dais=P(a.throne);
            for(int side=-1;side<=1;side+=2)
            {
                var p=dais+P(side*1.48f,0,.65f);
                g.Pole(p,p+Y(.19f),.356f,.248f,c.dark);
                g.Pole(p+Y(.19f),p+Y(.74f),.207f,.169f,c.rock);
                g.Pole(p+Y(.74f),p+Y(.81f),.23f,.289f,c.edge);
                if(a.dark)
                {
                    for(int j=0;j<4;j++)
                    {
                        var root=p+Y(.81f)+Rad(j*2.14f)*.144f;
                        var tip=root+Y(.754f-j*.144f)+Rad(j*2.14f)*.125f;
                        g.Pole(root,tip,.116f,.081f,0x703653,5);
                        v.light.mesh.Pole(tip,tip+Y(.21f),.081f,.001f,0xfc8354,5);
                    }
                    for(int k=0;k<3;k++)
                    {
                        var claw=dais+P(side*(.68f+.103f*k),1.26f,.88f);
                        g.Pole(claw-Y(.72f),claw+P(.151f*side,.88f-.197f*k,0),.121f,.019f,0x382336,5);
                        g.Pole(claw+P(.151f*side,.88f-.197f*k,0),claw+P(.191f*side,1.061f-.197f*k,0),.051f,.004f,Gold,5);
                    }
                }
                else
                {
                    g.Pole(p+Y(.813f),p+Y(1.073f),.155f,.247f,brass);
                    g.Ball(p+Y(1.15f),.327f,.279f,.317f,Pine);
                    for(int k=0;k<11;k++)
                    {
                        var flower=p+Y(1.175f+.113f*Sin(k*5))+Rad(2.43f*k)*.258f;
                        g.Ball(flower,.089f,.083f,.095f,k%3==1?0xcd4a45:Ivory,6,3);
                    }
                }
            }
            var room=P(a.quarters);
            if(a.dark)
            {
                // The ruler's writing desk, ink, scrolls and fallen scales.
                var writing=room+P(1.01f,0,1.12f);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Box(writing+P(.807f*j,.406f,0),.122f,.781f,.702f,Dark);
                    g.Box(writing+P(.807f*j,.132f,0),.205f,.103f,.772f,brass);
                }
                g.Box(writing+Y(.815f),2.13f,.128f,.86f,Cedar);
                g.Box(writing+Y(.89f),1.12f,.019f,.643f,Plaster,-5);
                for(int i=0;i<5;i++)
                    g.Box(writing+P(-.075f,.905f,i*.068f-.13f),.56f-.071f*(i%3),.009f,.013f,Dark,-5);
                var ink=writing+P(.723f,.879f,0);
                g.Pole(ink,ink+Y(.127f),.098f,.063f,0x313345);
                g.Pole(ink+Y(.108f),ink+P(.116f,.486f,.098f),.009f,.023f,Ivory,5);
                g.Beam(ink+P(.063f,.222f,.044f),ink+P(.156f,.558f,.12f),.093f,.021f,0x40a9ad);
                g.Disc(P(CastlePlan.Hearth,.018f),.593f,0xb9753f,11);
                g.Disc(P(CastlePlan.Hearth,.021f),.481f,0x694251,11);
            }
            else
            {
                var valance=room+P(-1.125f,0,1.736f);
                for(int j=-1;j<=1;j+=2)
                {
                    var root=valance+X(1.027f*j);
                    g.Pole(root,root+Y(1.55f),.065f,.057f,Oak);
                    g.Ball(root+Y(1.58f),.089f,.099f,.086f,brass);
                    g.Box(root+P(-.142f*j,1.05f,0),.283f,.864f,.067f,c.cloth);
                    g.Box(root+P(-.142f*j,.89f,0),.294f,.056f,.081f,Gold);
                }
                g.Box(valance+Y(1.491f),2.194f,.103f,.127f,brass);
                g.Box(valance+Y(1.361f),2.022f,.211f,.153f,c.cloth);
                for(int k=-5;k<=5;k++)
                    g.Ball(valance+P(.18f*k,1.245f,-.023f),.116f,.107f,.067f,c.cloth);
            }
            ArmsRack(v,c);
        }
        void ArmsRack(CourtView v,Heraldry c)
        {
            var a=v.plan;
            var g=a.dark?v.courtyard.mesh:v.rooms.mesh;
            var rack=P(a.bounds.x1-.256f,0,a.training.z-.144f);
            foreach(int s in new[]{-1,1})
            {
                var end=rack+Z(s*1.186f);
                g.Box(end+Y(.528f),.142f,1.052f,.116f,Dark);
                g.Box(end+Y(.099f),.326f,.174f,.164f,Oak);
                g.Pole(end+Y(1.04f),end+Y(1.17f),.116f,.012f,brass);
            }
            g.Box(rack+Y(.684f),.154f,.128f,2.47f,Cedar);
            for(int i=0;i<5;i++)
            {
                var baseAt=rack+P(-.056f,0,.337f+i*.168f);
                g.Pole(baseAt,baseAt+Y(1.472f),.031f,.026f,Planks);
                g.Pole(baseAt+Y(1.468f),baseAt+Y(1.816f),.073f,.001f,SilverCup,5);
                g.Pole(baseAt+Y(1.33f),baseAt+Y(1.451f),.041f,.048f,c.cloth);
            }
            for(int i=0;i<2;i++)
            {
                var shield=rack+P(-.12f,.626f,i*.629f-.884f);
                g.Pole(shield,shield-X(.079f),.32f,.317f,brass,12);
                g.Pole(shield-X(.08f),shield-X(.096f),.278f,.278f,c.cloth,12);
                g.Box(shield-X(.099f),.02f,.441f,.056f,brass);
                g.Box(shield-X(.102f),.02f,.056f,.432f,brass);
                g.Ball(shield-X(.118f),.061f,.081f,.081f,Gold);
            }
        }
    }
}
