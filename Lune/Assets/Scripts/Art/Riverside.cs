using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void Docks()
        {
            var g=Add("Timber landings").mesh;
            void Pier(V root,int facing)
            {
                float half=.99f;
                for(int j=0;j<16;j++)g.Box(root+Z((j-7.5f)*.267f),2*half,.132f,.254f,r.Tone(0x9b724a,.16f));
                for(int i=-1;i<=1;i++)foreach(int side in new[]{1,-1})
                {
                    V post=root+P(side*.89f,0,i*1.839f);
                    g.Pole(post-Y(1.4f),post+Y(.4f),.082f,.094f,Oak,8);
                    g.Pole(post+Y(.393f),post+Y(.43f),.095f,.096f,0xcc9858,8);
                    for(int t=0;t<4;t++)g.Pole(post+Y(.204f+.036f*t),post+Y(.235f+.036f*t),.11f,.11f,0xb49260,8);
                }
                g.Box(root+P(-facing*.906f,-.104f,0),1.61f,.152f,1.066f,Cedar);
                for(int i=0;i<4;i++)Barrel(g,root+P(-.424f*facing+i%2*.761f,.079f,1.233f-i/2*.741f),.81f);
                Crate(g,root+P(-facing*.37f,.084f,-1.159f),.746f);
            }
            Pier(P(6.29f,-.006f,6.45f),1);
            Pier(P(9.63f,-.022f,-5.97f),-1);
            Skiff(P(8.624f,-.48f,6.885f),.316f,true);
            Skiff(P(7.019f,-.48f,-6.427f),2.33f,false);
            Skiff(P(8.85f,-.48f,16.96f),3.67f,false);
        }
        void Skiff(V pos,float phase,bool sail)
        {
            var craft=Add("Merchant skiff");var g=craft.mesh;craft.position=pos;
            boats.Add((craft,pos,phase));
            V Rail(int index,int sign,float level)
            {
                float z=(index-6)/6f,c=1-z*z;
                return P(sign*(.07f+.671f*c)*(.57f+.43f*level),-.226f+.713f*level+z*z*.27f,z*(1.789f+.446f*level));
            }
            for(int i=0;i<12;i++)
            {
                g.Face(Rail(i,-1,.53f),Rail(i+1,-1,.53f),Rail(i+1,1,.53f),Rail(i,1,.53f),r.Tone(Planks,.139f));
                foreach(int dir in new[]{-1,1})
                {
                    for(int j=0;j<4;j++)
                        g.Face(Rail(i,dir,j/4f),Rail(i,dir,(j+1)/4f),Rail(i+1,dir,(j+1)/4f),Rail(i+1,dir,j/4f),
                            r.Tone(j==3?palette.awning:Oak,.098f));
                    g.Beam(Rail(i,dir,1),Rail(i+1,dir,1),.106f,.117f,Planks);
                    g.Beam(Rail(i,dir,.71f),Rail(i+1,dir,.71f),.04f,.043f,0xd1a457);
                }
            }
            for(int k=3;k<=9;k+=3)g.Beam(Rail(k,1,.78f),Rail(k,-1,.78f),.189f,.089f,Planks);
            Barrel(g,P(0,.387f,.94f),.553f);
            Barrel(g,P(.19f,.385f,-.78f),.43f);
            if(!sail)
            {
                Crate(g,P(0,.335f,.029f),.701f);
                g.Beam(P(.14f,.429f,-1.67f),P(.17f,.542f,1.23f),.062f,.048f,0xb47b43);
                return;
            }
            var root=Z(.312f);
            g.Pole(root+Y(.161f),root+Y(3.525f),.059f,.04f,Cedar);
            g.Pole(root+Y(3.282f)-X(.871f),root+Y(3.282f)+X(.871f),.034f,.034f,Cedar);
            V Cloth(int j,int row)
            {
                float x=(j-6)/6f,down=row/8f;
                return root+P(x*(.761f+.145f*down),3.243f-2.183f*down-.088f*(1-x*x),
                    -.034f-.196f*(1-x*x)-.336f*Sin(down*3.14f));
            }
            for(int i=0;i<12;i++)for(int j=0;j<8;j++)
                g.Face(Cloth(i,j),Cloth(i+1,j),Cloth(i+1,j+1),Cloth(i,j+1),
                      r.Tone(i==0||i==11||j==6?palette.awning:Ivory,.042f));
            foreach(int d in new[]{0,12})g.Beam(Cloth(d,8),Rail(2,d==0?-1:1,1),.017f,.017f,0x9b8057);
            g.Tri(root+Y(3.483f),root+Y(3.79f),root+P(.827f,3.71f,-.187f),Oxblood);
        }
        void Farm()
        {
            var g=Add("Ripening barley").mesh;
            void Plot(V root,float size)
            {
                g.Box(root-Y(.069f),size,.114f,size,0x998247);
                for(int i=0;i<14;i++)for(int k=0;k<16;k++)
                {
                    V stem=root+P((i/14f-.46f)*size,0,(k/16f-.47f)*size+r.Range(-.17f,.18f));
                    int shade=r.Tone(0xe1ae48,.16f);
                    V tip=stem+P(.096f,r.Range(.565f,.89f),-.069f);
                    g.Pole(stem,tip,.054f,.044f,0xaa8c37,4);
                    g.Pole(tip-Y(.217f),tip+Y(.144f),.153f,.048f,shade,5);
                }
            }
            Plot(HasCourts?P(-9.27f,0,23.8f):P(-13.29f,0,13.71f),4.87f);
            Plot(P(-8.59f,0,18.07f),4.59f);
            for(int j=0;j<3;j++)Plot(P(-2.32f+4.8f*(j-1),0,19.68f),4.39f);
        }
    }
}
