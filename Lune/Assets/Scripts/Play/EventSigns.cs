using System;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        (int region,Entry item)? specialNews;
        static int EventTint(EventKind k)=>k switch{
            EventKind.Quake=>0xf3a978,EventKind.Storm=>0x94d3ef,EventKind.Incursion=>0x77d8c5,
            EventKind.Plague=>0xb4d988,EventKind.Legend=>0xfbd376,_=>0xff8783
        };

        // Each emblem is also used in the notification and the chronicle.
        void EventSeal(EventKind kind,float x,float y,float r)
        {
            int tint=EventTint(kind);
            const int back=0x142b35;
            float k=r/30;
            void D(float u,float v,float size,int c)=>Dot(x+k*u,y+k*v,k*size,c);
            void L(float a,float b,float c,float d,int col,float w=2.4f)
                =>Line(x+k*a,y+k*b,x+k*c,y+k*d,col,Math.Max(1,k*w));
            void B(float a,float b,float w,float h,int c,float round=0)
                =>Rect(x+k*a,y+k*b,k*w,k*h,c,k*round);
            D(0,0,30,tint);D(0,0,28.9f,back);D(0,0,26,Mix(back,tint,.13f));
            void Glint(float a,float b,float rad)
            {
                L(a-rad,b,a+rad,b,Paper,1.65f);L(a,b-rad,a,b+rad,Paper,1.65f);
            }
            switch(kind)
            {
                case EventKind.Quake:
                    L(-18,-2,-4,-15,Paper,3.2f);L(-4,-15,9,-5,Paper,3.2f);
                    L(-14,-5,-14,9,tint,3);L(-14,9,-5,9,tint,3);
                    L(9,-2,14,9,tint,3);L(13,9,19,7,tint,3);
                    B(-9,-3,5,6,tint,1);
                    L(7,-19,0,-3,back,6);L(0,-3,5,-3,back,6);
                    L(7,-19,0,-3,tint);L(0,-3,5,-3,tint);L(5,-3,-3,14,tint);
                    L(-19,14,-8,14,Paper,2);L(2,15,16,12,Paper,2);break;
                case EventKind.Storm:
                    D(-11,-4,7,tint);D(0,-9,9.2f,Paper);D(11,-4,7.2f,tint);B(-11,-9,22,12,Paper,3);
                    L(1,0,-5,10,back,6);L(1,0,-5,10,Gold,3.8f);L(-6,10,3,9,Gold,3.8f);
                    L(3,9,-3,19,Gold,3.6f);
                    L(-12,6,-16,14,tint);L(13,6,9,14,tint);break;
                case EventKind.Incursion:
                    L(-14,14,12,-13,Paper,3.7f);L(-12,-13,14,14,Paper,3.7f);
                    L(-16,6,-6,16,Gold,3);L(16,6,6,16,Gold,3);
                    L(-13,-14,-10,-9,tint,3);L(13,-14,10,-9,tint,3);
                    D(-14,14,2.8f,tint);D(14,14,2.8f,tint);
                    B(-8,-4,16,13,tint,3);L(-6,7,0,12,tint,3);L(6,7,0,12,tint,3);
                    L(0,-1,0,8,back,2);break;
                case EventKind.Plague:
                    B(-6,-13,12,10,Paper,2);B(-9,-16,18,5,Gold,1.5f);
                    D(0,5,12,Paper);D(0,5,9,0x426958);
                    L(-5,5,5,5,tint,3);L(0,0,0,10,tint,3);
                    Glint(13,-7,3);D(-15,-5,1.9f,tint);break;
                case EventKind.Legend:
                    for(int i=0;i<8;i++)
                    {
                        float a=i*Tau/8,w=i%2==0?20:13;
                        L(5*Sin(a),5*Cos(a),w*Sin(a),w*Cos(a),tint,i%2==0?3.3f:2);
                    }
                    D(0,0,10,tint);D(0,0,7,back);
                    L(0,-8,5,0,Paper,2.4f);L(0,-8,-5,0,Paper,2.4f);
                    L(0,8,5,0,Paper,2.4f);L(0,8,-5,0,Paper,2.4f);
                    break;
                case EventKind.RedMoon:
                    D(-2,0,16,0x9e3d4a);D(-3,-1,14,0xe55c59);
                    D(-5,-3,12,tint);D(1,5,3,0xc85555);D(-8,-5,2.7f,0xe5615a);
                    D(-4,8,2,0xda5856);Glint(14,-11,4);Glint(13,13,2.3f);break;
            }
        }

        void OmenSymbols()
        {
            if(MenuVisible)return;
            // The fixed overhead lens never sees the horizon. Keep the moon at
            // the edge of the view while its light moves with the scene.
            if(World.Crimson && !panel && W>=670)
            {
                float t=(World.Now-World.Events.started+(float)clock.Remainder)/World.Hz;
                float x=78,y=73;
                for(int i=0;i<7;i++)Dot(x,y,63-i*5+1.7f*Sin(t),0xdd3949,.049f);
                Dot(x,y,34,0x521937);Dot(x,y,32,0xffb174);
                Dot(x,y,31,0xe44143);Dot(x-3,y-3,28,0xff6544);
                Dot(x-6,y-4,23,0xff8857);Dot(x-8,y-7,18,0xff985c);
                Dot(x-16,y-9,5,0xd34441,.5f);Dot(x-9,y-12,2,0xef6347);
                Dot(x+8,y+8,8,0xbd303b,.43f);Dot(x+1,y+16,3,0xcf3a40,.64f);
                Dot(x-14,y+13,4,0xdb5143,.47f);Dot(x+17,y-11,4,0xd74744,.47f);
                for(int i=0;i<3;i++)
                {
                    float a=x+(i==1?20:-34)+9*Sin(t*.32f+3*i);
                    float b=y+(i==0?-16:16+i*4);
                    Rect(a-37,b,69,4,0x612037,2,.62f);Rect(a-20,b-4,35,6,0x612037,3,.53f);
                }
                for(int j=0;j<7;j++)
                {
                    float a=x+53*Sin(j*2.7f),b=y+46*Cos(j*2.7f),r=1.7f+Sin(t*1.4f+j);
                    Line(a-r,b,a+r,b,0xffcc9e,1.3f);Line(a,b-1.6f*r,a,b+1.6f*r,0xffdfbc,1.3f);
                }
            }
            if(Camera.height>24)return;
            foreach(var p in World.Living)
            {
                if(p.legend==LegendOrigin.None && !p.Sick && p.nursing==0)continue;
                if(!p.Alive || World.InDialogue(p) || !VisibleInside(p))continue;
                var head=Head(p);
                float x=head.X,y=head.Y-13+1.8f*Sin(Seconds*2.65f+p.id);
                if(p.Infant)y=(Art.Indoors.Carried(World,p,out var adult)?Head(adult).Y:Position(p,1.48f).Y)-16;
                if(x<12 || x>W-12 || y<14 || y>H-21)continue;
                if(p==SelectedPerson && bubbleTime>0 && bubble.Length!=0)continue;
                if(p.Sick || p.nursing!=0)
                {
                    int color=p.Sick?0xf59f65:0xabdb8c;
                    Dot(x,y,12,Night,.91f);Dot(x,y,10,color);
                    if(p.Sick && !p.tended)
                    {
                        Rect(x-2.8f,y-7,5.6f,12,Ink,2.8f);
                        Dot(x,y+4,4,Ink);Dot(x,y+4,2,Paper);
                        Line(x,y+3,x,y-4,Paper,1.64f);
                    }
                    else{Rect(x-6,y-2,12,4,Ink,1);Rect(x-2,y-6,4,12,Ink,1);}
                }
                else
                {
                    Dot(x,y,14,0x9b5d21,.66f);Dot(x,y,12,0x4c3823,.94f);
                    for(int j=0;j<8;j++)
                    {
                        float r=j%2==0?13:7,a=j*Tau/8;
                        Line(x,y,x+r*Sin(a),y+r*Cos(a),0xffcd55,j%2==0?3:2);
                    }
                    Dot(x,y,5,0xffdc63);Dot(x,y,3,0xfffae6);
                }
            }
        }

        void DrawNews(Entry entry)
        {
            int color=EventTint(entry.happening);
            float width=Math.Min(W-28,Math.Max(394,entry.line.Length*14+102)),x=W-width-17,y=18;
            bool hover=Area(x,y,width,92,Button.NotifyEvent,entry.id);
            Rect(x,y+4,width,92,Night,13,.31f);
            Rect(x,y,width,92,hover?Jade:Night,13,.97f);
            Rect(x+7,y+14,3,63,color,1.5f);
            EventSeal(entry.happening,x+45,y+45,24);
            Text(World.EventNames[(int)entry.happening]+"　／　"+World.Towns[noticeTown].RegionName,
                x+82,y+10,width-200,23,14,color,0,1);
            Text("現地を見る  ›",x+width-138,y+10,120,22,13,Gold,2,1);
            Text(entry.line,x+82,y+37,width-96,38,14,Paper);
            Rect(x+20,y+89,(width-40)*Math.Min(1,notifyTime/12),2,color);
        }
    }
}
