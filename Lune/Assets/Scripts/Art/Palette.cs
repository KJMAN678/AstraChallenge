using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        readonly struct Palette
        {
            public readonly int roof,tiled,lime,trim,awning,river;
            public Palette(int region)
            {
                (roof,tiled,lime,trim,awning,river)=region switch
                {
                    1=>(0x917048,0xb55230,0xefd695,0x687145,0xac5424,0x42948d),
                    2=>(0x495f58,0x617852,0xece5cf,0x55665a,0x34735c,0x448282),
                    3=>(0x3e737b,0x456287,0xe9e6cd,0x296672,0x256c8c,0x318c9e),
                    4=>(0xb06456,0x805362,0xeddbd2,0x6e4857,0xb74960,0x57a3a3),
                    5=>(0x574e4b,0x7d5039,0xac9b81,0x734832,0xb86331,0x537674),
                    6=>(0x997342,0x6d593f,0xe8ce98,0x467752,0x6d8633,0x439886),
                    7=>(0x415564,0x3d7f80,0xc0d9e2,0x46707e,0x25686d,0x397e91),
                    8=>(0x685854,0x95452d,0xd8bea9,0x92483a,0x902f36,0x52827f),
                    9=>(0x725844,0x506670,0xe7dbc3,0x3f5c4b,0x7a5d37,0x508688),
                    10=>(0x9b5031,0xd18148,0xedc488,0x455469,0x96382c,0x4a8e83),
                    11=>(0x433f44,0x72584c,0xb0a899,0x5e413c,0x804b4e,0x547675),
                    12=>(0xaf5138,0x417b77,0xf4e5c6,0x126e7b,0x158597,0x378ca5),
                    13=>(0x45609b,0x5e8494,0xd1e2e7,0x39536c,0x3d6096,0x378699),
                    14=>(0x83351f,0xb76239,0xe3c592,0x804423,0xbd502a,0x4d8d81),
                    15=>(0x4c5b64,0x876442,0xd7c8b3,0x545645,0x705b81,0x4c847d),
                    _=>(0xa64d32,0xb6653e,0xe6bf88,0x8d422d,0xc53d2e,0x429498)
                };
            }
        }
        Piece rotor,minute,hour,beacon;
        readonly List<(Piece part,V origin,float phase)> boats=new List<(Piece,V,float)>();
        void UpdateLandmarks(World w,float seconds)
        {
            bool show=masks[(int)Place.Tower].visible && w.Available((int)Place.Tower);
            if(rotor!=null){rotor.visible=show;rotor.rotation=Rotation(0,0,-seconds*(9+Region*.51f)%360);}
            if(minute!=null)
            {
                hour.visible=minute.visible=show;
                minute.rotation=Rotation(0,0,(float)w.Hour*360);
                hour.rotation=Rotation(0,0,(float)w.Hour*30);
            }
            if(beacon!=null)beacon.visible=show;
            foreach(var b in boats)
            {
                b.part.position=b.origin+Y(.049f*Sin(seconds*2.3f+b.phase));
                b.part.rotation=Rotation(b.phase*7-9,1.1f*Sin(seconds*1.8f),2.2f*Cos(seconds*2.1f+b.phase));
            }
        }
        void TownCentre(Geo g,V p)
        {
            switch(identity)
            {
                case Landmark.Windmill:Mill(g,p);break;
                case Landmark.Grove:GreatTree(g,p);break;
                case Landmark.Beacon:Lighthouse(g,p);break;
                case Landmark.Clock:Clocktower(g,p);break;
                default:Sanctuary(g,p);break;
            }
        }
        void FurnishDistrict()
        {
            if(Region==0)return;
            if(identity==Landmark.Beacon)Docks();
            if(identity==Landmark.Windmill)Farm();
        }

        void Manor(Geo g,V p,float width,float depth)
        {
            float d=depth*.73f,front=-d/2;
            g.Box(p+Y(2.15f),width,4.3f,d,palette.lime);
            g.Box(p+Y(.51f),width+.13f,1.04f,d+.1f,0x998f7d);
            foreach(int side in new[]{-1,1})
            {
                var root=p+X(side*(width*.49f));
                Turret(g,root,1.25f,5.05f,new Heraldry(false),true,false);
            }
            g.Box(p+Y(2.6f),width+.3f,.19f,d+.18f,Oak);
            for(int j=0;j<10;j++)
                g.Box(p+Y(4.39f+.191f*j),width+.63f-.15f*j,.229f,d+.7f-.44f*j,Shade(palette.roof,.86f+.025f*j));
            for(int k=-2;k<=2;k++)
            {
                var face=p+P(k*1.07f,0,front-.071f);
                Lancet(g,face+Y(2.95f),.73f,new Heraldry(false),true);
                if(k!=0)Window(g,face+Y(1.62f),3,true);
            }
            Door(g,p+Z(front),true);
            Banner(g,p+P(-1.34f,2.61f,front-.42f),.8f,palette.awning);
            Banner(g,p+P(1.34f,2.61f,front-.42f),.8f,palette.awning);
        }
        void Waystation(Geo g)
        {
            V p=P(49.36f,0,10.48f);
            StoneCourses(g,p,5.8f,1.55f,4.25f);
            for(int j=0;j<9;j++)
                g.Box(p+Y(4.24f+.206f*j),11.92f-j*.066f,.234f,3.75f-.36f*j,r.Tone(palette.roof,.08f));
            for(int side=-1;side<=1;side+=2)
            {
                Turret(g,p+P(side*5.69f,0,-3.12f),1.17f,5.67f,new Heraldry(false),true,true);
                var root=P(49.3f+side*4.58f,0,-4.43f);
                upperGate.mesh.Box(root+Y(1.31f),3.84f,2.64f,2.65f,palette.lime);
                for(int j=0;j<7;j++)upperGate.mesh.Box(root+Y(2.72f+.17f*j),4.21f,.197f,2.98f-.43f*j,palette.roof);
                for(int j=0;j<4;j++)Lancet(g,p+P(side*(1.4f+.96f*j),2.2f,-1.64f),.85f,new Heraldry(false),false);
            }
            Portcullis(g,p+Z(-1.74f),1.18f,new Heraldry(false));
            for(int j=0;j<8;j++)Barrel(g,P(43.79f+(j%2)*.86f,0,2.89f+j/2*.78f),.87f);
        }
        void StoneCourses(Geo g,V p,float x,float z,float h)
        {
            g.Box(p+Y(h/2),x*2,h,z*2,0xa39177);
            for(int j=0;j<h/.36f;j++)
            {
                int n=(int)Math.Ceiling(x*2/.76f);
                float w=x*2/n;
                for(int i=0;i<n;i++)
                {
                    float off=(j%2)*.21f;
                    g.Box(p+P((i+.5f)*w-x+off,.15f+j*.36f,-z-.03f),w-.019f,.336f,.094f,r.Tone(0xb2a28a,.17f));
                }
            }
        }
    }
}
