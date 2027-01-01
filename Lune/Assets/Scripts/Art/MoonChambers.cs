using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;
using static Lune.MoonHalls;

namespace Lune.Art
{
    public sealed partial class Village
    {
        void CrystalSpring(Geo g,Geo river,Geo light)
        {
            void Spray(V v,float scale)
            {
                g.Ball(v,.64f*scale,.39f*scale,.68f*scale,mine.Tone(0x423858,.22f),7,3);
                for(int k=0;k<6;k++)
                {
                    var d=Rad(k*2.39996f);
                    V a=v+d*(k==0?0:.282f*scale);
                    V b=a+Y((k==0?1.65f:mine.Range(.52f,1.22f))*scale)+d*(k==0?.036f:.31f)*scale;
                    float rad=(k==0?.252f:.158f)*scale;
                    int hue=k%3==1?0x195294:k%3==2?0x3945a5:0x168698;
                    for(int j=0;j<5;j++)
                    {
                        float arc=Tau/5;
                        V e=Rad(j*arc)*rad,f=Rad((j+1)*arc)*rad;
                        int tint=mine.Tone(hue,.36f);
                        light.Face(a+e,a+f,b+f*.86f,b+e*.86f,Shade(tint,.56f),tint);
                        light.Tri(b+e*.86f,b+f*.86f,b+(b-a)*.243f,mine.Tone(0x50b6dd,.38f));
                    }
                }
            }
            river.Ball(P(25.2f,.004f,-6.08f),1.41f,.047f,2.49f,0x196585,23,4);
            for(int j=0;j<34;j++)
            {
                var d=Rad(Tau*j/34);
                g.Ball(P(25.18f+1.31f*d.X,.034f,-6.08f+2.31f*d.Z),.262f,
                    mine.Range(.128f,.36f),.316f,mine.Tone(0x574e74,.26f),6,3);
            }
            Spray(P(24.48f,.04f,-4.28f),1.39f);Spray(P(25.51f,.04f,-3.93f),.88f);
            Spray(P(24.45f,.04f,-6.46f),.84f);Spray(P(25.47f,.04f,-8.17f),.69f);
            Spray(P(32.31f,.02f,-7.65f),1.22f);Spray(P(31.29f,.02f,-8.31f),.74f);
            Spray(P(32.73f,.03f,-8.95f),.63f);
            for(int j=0;j<28;j++)
            {
                V v=(j<13?P(26.41f,.02f,-4.5f):P(31.91f,.02f,-7.42f))+Rad(1.91f*j)*mine.Range(.56f,1);
                float h=mine.Range(.124f,.325f);
                g.Pole(v,v+Y(h),.045f,.022f,0xdbcdbf,5);
                light.Pole(v+Y(.86f*h),v+Y(h*1.28f),h*.556f,h*.18f,j%3==0?0xc56f3b:0x995691,6);
            }
            for(int j=0;j<5;j++)
                g.Ball(P(23.68f,.04f,-4.31f-j*1.03f),.62f,mine.Range(.68f,1.4f),.97f,Basalt,6,3);
        }

        void ArchiveRoom(Geo g,Geo light)
        {
            int[] covers={0x2f6874,0xab4941,0x684266,0x968058,0x49785c,0x76362b,0x31506e};
            void Case(float x,float z,bool east)
            {
                int start=g.Count;
                g.Box(P(0,1,0),2.4f,2,.18f,Dark);
                for(int j=0;j<5;j++)
                {
                    float y=.165f+j*.482f;
                    g.Box(P(0,y,-.19f),2.49f,.096f,.61f,Cedar);
                    if(j==4)continue;
                    float at=-1.09f;
                    while(at<.98f)
                    {
                        float width=mine.Range(.101f,.192f),h=mine.Range(.27f,.387f);
                        var v=P(at+width/2,y+.048f,-.28f);
                        g.Box(v+Y(h/2),width-.009f,h,.339f,mine.Tone(covers[mine.Next(covers.Length)],.121f));
                        if(mine.Next(3)!=0)g.Box(v+P(0,h*.71f,-.173f),width-.031f,.024f,.016f,0xd2a864);
                        at+=width;
                    }
                }
                for(int j=-1;j<=1;j+=2)g.Box(P(j*1.17f,1,-.19f),.122f,2.09f,.63f,Oak);
                g.Box(P(0,2.16f,-.19f),2.52f,.114f,.69f,Planks);
                g.Box(P(0,2.115f,-.222f),2.54f,.045f,.631f,brass);
                g.Spin(start,default,Rotation(east?90:-90));
                for(int i=start;i<g.Count;i++)g.points[i]+=P(x,0,z);
            }
            for(int j=0;j<2;j++)
            {
                Case(40.88f,-4.89f-j*2.60f,true);
                Case(34.18f,-4.89f-j*2.60f,false);
            }
            var desk=P(35.96f,0,-6.40f);
            for(int k=0;k<4;k++)
                g.Box(desk+P((k/2-.5f)*.83f,.385f,(k%2-.5f)*1.89f),.122f,.77f,.124f,Cedar);
            for(int j=-1;j<=1;j++)g.Box(desk+P(j*.38f,.83f,0),.373f,.147f,2.18f,mine.Tone(Planks));
            g.Box(desk+Y(.91f),.823f,.025f,1.16f,0xc39c68,12);
            for(int j=0;j<9;j++)
            {
                float z=-.32f+j*.08f;
                float x=Sin(8.2f*z)*.19f;
                g.Box(desk+P(x,.932f,z),.054f,.017f,.048f,0x374c66,45);
            }
            g.Box(desk+P(.19f,.941f,.351f),.171f,.012f,.031f,0x9f231f,45);
            g.Box(desk+P(.19f,.942f,.351f),.031f,.012f,.171f,0x9f231f,45);
            for(int j=-1;j<=1;j+=2)
            {
                var o=desk+P(j*.117f,.941f,j*.567f);
                g.Pole(o+P(-.44f,0,.093f),o+P(.44f,0,-.093f),.066f,.066f,0xeac082);
                g.Box(desk+P(.08f,.933f,j*.29f),.415f,.018f,.016f,Oak,12);
                V baseAt=desk+P(-.18f,.90f,j*.86f);
                g.Pole(baseAt,baseAt+Y(.356f),.051f,.051f,Ivory);
                light.Pole(baseAt+Y(.347f),baseAt+Y(.504f),.06f,0,0xffb42a);
            }
            g.Box(P(Wood,.009f,-6.31f),2.271f,.015f,5.78f,0x813040);
            for(int side=-1;side<=1;side+=2)
            {
                g.Box(P(Wood+side*.971f,.021f,-6.31f),.038f,.011f,5.67f,Inlay);
                g.Box(P(Wood,.019f,-6.31f+side*2.71f),2.22f,.011f,.048f,Inlay);
                g.Box(P(Wood,.024f,-6.31f+side*2.35f),.237f,.011f,.237f,Inlay,45);
            }
            foreach(float x in new[]{34.32f,40.62f})
            {
                V v=P(x,0,-9.18f);
                Column(g,v,.87f);Beacon(g,light,v+Y(.87f),.82f);
            }
        }
    }
}
