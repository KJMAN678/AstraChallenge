using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // The grip origin is the centre of the forward hand. -Y runs through the
    // blade, X across the two cutting edges. The shop sword remains unchanged.
    static class TrainingBlade
    {
        public const float Length=1.401f, Grip=.205f;
        public static void Build(Geo g)
        {
            const int steel=0xabbec9,light=0xe5eff2,polish=0xfffbeb,shadow=0x617a8f;
            const int brass=0xe9ab47,bronze=0xa46628,gilt=0xffdd86,leather=0x50291e;
            // A diamond section with two ground bevels, central fuller and taper.
            for(int side=-1;side<=1;side+=2)
            {
                void Run(float a,float b,float ra,float rb,float fa,float fb)
                {
                    V At(float axis,float r,float thickness,float x,float z)
                        =>P(side*r*x,-axis,side*thickness*z);
                    void Strip(float x,float z,float to,float h,int color)
                    {
                        var start=At(a,ra,fa,x,z);
                        var end=At(a,ra,fa,to,h);
                        if(rb==0)g.Tri(start,Y(-b),end,color);
                        else g.Face(start,At(b,rb,fb,x,z),At(b,rb,fb,to,h),end,color);
                    }
                    Strip(-1,0,-.72f,.67f,polish);
                    Strip(-.72f,.67f,-.18f,1,steel);
                    Strip(-.18f,1,-.076f,.72f,shadow);
                    Strip(-.076f,.72f,.076f,.72f,0x527286);
                    Strip(.076f,.72f,.18f,1,0xb6d3dc);
                    Strip(.18f,1,.72f,.67f,0xd6e2ea);
                    Strip(.72f,.67f,1,0,light);
                }
                Run(.132f,.282f,.087f,.106f,.031f,.030f);
                Run(.282f,1.163f,.106f,.071f,.030f,.018f);
                Run(1.163f,Length,.071f,0,.018f,0);
                // A gold lozenge on both faces above the ricasso.
                g.Box(P(0,-.314f,side*.031f),.046f,.046f,.009f,brass,0,0,45);
                g.Box(P(0,-.314f,side*.036f),.022f,.022f,.007f,bronze,0,0,45);
                g.Beam(P(0,-.108f,0),P(side*.175f,-.119f,0),.050f,.064f,brass);
                g.Beam(P(side*.168f,-.119f,0),P(side*.241f,-.065f,0),.043f,.053f,bronze);
                g.Ball(P(side*.243f,-.065f,0),.032f,.043f,.035f,gilt,6,4);
            }
            g.Pole(Y(-.125f),Y(.293f),.029f,.031f,leather,10);
            for(int i=0;i<=11;i++)
                g.Pole(Y(-.069f+.03f*i),Y(-.061f+.03f*i),.032f,.032f,i%5==0?brass:0x915635,9);
            g.Pole(Y(.286f),Y(.315f),.04f,.044f,bronze,10);
            g.Lathe(default,brass,8,new Band(.302f,.038f),new Band(.343f,.060f),
                new Band(.374f,.042f),new Band(.388f,0));
            g.Box(Y(-.123f),.121f,.121f,.093f,bronze,0,0,45);
            g.Box(Y(-.124f),.094f,.094f,.101f,gilt,0,0,45);
            g.Box(Y(-.125f),.064f,.064f,.110f,0x9f1e22,0,0,45);
            g.Box(Y(-.201f),.195f,.023f,.066f,brass);
        }
    }
}
