using System;
using System.Collections.Generic;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        // The same small set of drawing commands works in Unity and the native
        // preview. A speech balloon never registers a mouse target.
        readonly List<(int who,Topic what,float x,float y)> conversations=new List<(int,Topic,float,float)>(8);
        internal IReadOnlyList<(int who,Topic what,float x,float y)> Conversations=>conversations;

        void ConversationBubbles()
        {
            conversations.Clear();
            if(MenuVisible || Camera.height>=28 || W<96 || H<104)return;
            float scale=Clamp(1.24f-Camera.height*.027f,.68f,1.13f);
            float visibility=Clamp((28-Camera.height)/4,0,1);
            var focus=Get(follow)??SelectedPerson;
            // Give the selected pair first choice of space in a crowd.
            if(World.InDialogue(focus))TryPair(focus.dialogue.reply?Get(focus.dialogue.other):focus);
            foreach(var p in World.Living)
            {
                if(p.dialogue.reply || p.dialogue.end<=World.Now || p==focus || p.dialogue.other==focus?.id)continue;
                if(World.InDialogue(p))TryPair(p);
            }

            void TryPair(Person a)
            {
                var b=Get(a.dialogue.other);
                if(!VisibleInside(a)||!VisibleInside(b))return;
                var speaker=a.dialogue.Speaking(b.dialogue.subject,World.Now,clock.Remainder,out float progress)?a:b;
                var other=speaker==a?b:a;
                float pop=Clamp((1-progress)*13,0,1)*Clamp(.42f+progress*8,0,1);
                var top=Head(speaker);var beside=Head(other);
                if(top.X<0 || top.X>W || top.Y<3 || top.Y>H-5)return;
                float y=top.Y-39*scale;
                float direction=top.X<beside.X?-1:1;
                float x=top.X+direction*12*scale;
                bool Fits(float xx,float yy)
                {
                    if(yy<29*scale+5 || yy>H-(panel?85:5)-29*scale)return false;
                    if(Math.Abs(xx-beside.X)<41*scale && yy>beside.Y-27*scale && yy<Position(other,0).Y+27*scale)return false;
                    for(int j=0;j<conversations.Count;j++)
                    {
                        var c=conversations[j];
                        if(Math.Abs(c.x-xx)<71*scale && Math.Abs(c.y-yy)<64*scale)return false;
                    }
                    return true;
                }
                float Confine(float u)=>Clamp(u,37*scale+4,W-37*scale-4);
                x=Confine(x);
                if(!Fits(x,y))
                {
                    x=Confine(top.X+direction*40*scale);
                    if(!Fits(x,y))
                    {
                        x=Confine(top.X-direction*35*scale);
                        if(!Fits(x,y))return;
                    }
                }
                var topic=speaker.dialogue.subject;
                conversations.Add((speaker.id,topic,x,y));
                var k=scale*(.9f+.10f*pop+.025f*Sin(progress*Tau));
                float alpha=visibility*(.54f+.46f*pop);
                y+=1.15f*Sin(progress*Tau);
                TalkBalloon(x,y,top.X,top.Y,k,alpha);
                DrawTopic(topic,x,y-.5f*k,k,alpha);
            }
        }
        V Head(Person p)
        {
            bool monarch=p==World.King||p==World.Ruler;
            float h=p.act==Intent.Read?1.55f:1.94f;
            if(p.IsCreature && p.form!=BeastKind.Hearth)
                h=p.form==BeastKind.Dragon?2.57f:p.form==BeastKind.Wing?1.73f:1.29f;
            if(monarch)h+=.38f;
            else if(p.job==Profession.Mage||p==World.Captain)h+=.21f;
            return Position(p,p.Child?h:h*p.Stature);
        }
        void TalkBalloon(float x,float y,float px,float py,float k,float a)
        {
            const int cream=0xfff9e9,rim=0x283336;
            void Shell(float off,int c,float opacity,float inset)
            {
                Rect(x-(32-inset)*k,y+off-(26-inset)*k,(64-2*inset)*k,(52-2*inset)*k,c,(21-inset)*k,opacity);
                // Taper the tail toward the speaker even near the screen edge.
                float dx=px-x;
                for(int i=0;i<6;i++){
                    float u=i*.16f;
                    Dot(x+dx*(.43f+.55f*u),y+off+(py-y)*(.48f+.45f*u),
                        Math.Max(.45f,9.7f*(1-u)-inset*.75f)*k,c,opacity);
                }
            }
            Shell(3*k,Night,.21f*a,0);
            Shell(0,rim,a,0);
            Shell(0,cream,a,2.15f);
            Line(x-13*k,y-21*k,x+13*k,y-21*k,0xffffff,2*k,.92f*a);
        }

        // Pictograms are drawn at a common physical size, independently of
        // typography, language, colour emoji support or installed fonts.
        void DrawTopic(Topic what,float x,float y,float k,float a)
        {
            const int navy=0x253b46,red=0xcd5047,amber=0xe89a2b,sky=0x4d92af,teal=0x2c8178,
                sand=0xfcdb7a,brown=0x84532f,white=0xfff9e9;
            void Stroke(float x0,float y0,float x1,float y1,int c,float w=3)
                =>Line(x+x0*k,y+y0*k,x+x1*k,y+y1*k,c,w*k,a);
            void Circle(float u,float v,float r,int c)=>Dot(x+u*k,y+v*k,r*k,c,a);
            void Box(float u,float v,float w,float h,int c,float radius=1)
                =>Rect(x+(u-w/2)*k,y+(v-h/2)*k,w*k,h*k,c,radius*k,a);
            void Star(float u,float v,float s,int c)
            {Stroke(u-s,v,u+s,v,c,2);Stroke(u,v-s,u,v+s,c,2);}
            switch(what)
            {
                case Topic.Adventure:
                    // A folded trail map with a vermilion destination cross.
                    for(int i=-1;i<=1;i++)
                    {
                        float u=11*i,v=i==0?-2:2;
                        Box(u,v,13,24,navy,2);Box(u,v,9,20,i==0?0xe1b664:0xffdc87);
                    }
                    Circle(-12,6,2.7f,teal);Circle(-7,2,1.7f,teal);Circle(-3,5,1.7f,teal);
                    Circle(2,5,1.7f,teal);Circle(6,2,1.7f,teal);
                    Stroke(9,-7,15,-1,red,3.1f);Stroke(9,-1,15,-7,red,3.1f);break;
                case Topic.Sword:
                    Stroke(-13,13,11,-11,navy,9);Stroke(8,-8,15,-15,navy,4);
                    Stroke(-5,5,11,-11,0xb5d9e3,5.4f);Stroke(-6,4,11,-13,white,1.8f);
                    Stroke(-13,13,-7,7,brown,4);Circle(-14,14,3.5f,navy);Circle(-14,14,2.1f,amber);
                    Stroke(-14,0,0,14,navy,6);Stroke(-14,0,0,14,amber,3.5f);
                    Circle(-7,7,2.8f,red);Star(-10,-10,3.2f,amber);break;
                case Topic.Shield:
                    Box(0,-4,28,20,navy,4);Box(0,-4,23,16,sky,3);
                    for(int side=-1;side<=1;side+=2){
                        Stroke(side*11,4,0,14,navy,6);Stroke(side*9,3,0,11,sky,5);}
                    Box(0,3,10,11,sky);Stroke(0,-10,0,10,sand,4);Stroke(-9,-3,9,-3,sand,4);break;
                case Topic.Coins:
                    for(int j=0;j<3;j++)
                    {
                        Box(-6,10-6*j,23,8,brown,4);Box(-6,9-6*j,19,4,amber,2);
                    }
                    Circle(7,-3,12,brown);Circle(7,-3,10,sand);Circle(7,-3,7,amber);
                    Star(7,-3,3.8f,white);Star(-11,-11,3,amber);break;
                case Topic.Meal:
                    Box(0,12,15,4,brown);Box(0,5,25,14,red,7);Box(0,0,34,6,brown,3);
                    Box(0,-1,29,3,sand);Stroke(-8,4,-4,7,white,2);
                    for(int j=-1;j<=1;j++){Stroke(j*8,-6,j*8+2,-10,teal,2.6f);Stroke(j*8+2,-10,j*8,-15,teal,2.6f);}break;
                case Topic.Medicine:
                    Box(0,-9,12,13,navy,2);Circle(0,4,12.5f,navy);Circle(0,4,10,red);
                    Box(0,-14,15,5,brown);Star(0,4,5,white);break;
                case Topic.Heart:
                    Circle(-7,-5,9.5f,red);Circle(7,-5,9.5f,red);
                    for(int j=0;j<5;j++)Box(0,1+3*j,29-6*j,5,red,2);
                    Stroke(-11,-7,-8,-10,0xffb2a0,2.2f);break;
                case Topic.Home:
                    Box(0,4,26,21,brown,2);Box(0,4,21,17,sand,1);
                    Box(0,9,7,12,brown);Box(8,-6,5,14,brown);
                    Stroke(-16,0,0,-14,red,5);Stroke(0,-14,16,0,red,5);break;
                case Topic.Book:
                    for(int s=-1;s<=1;s+=2){
                        Box(s*8,2,17,24,navy,2);Box(s*8,-1,13,20,sand,2);
                        for(int i=-1;i<=1;i++)Stroke(5*s,i*5,11*s,i*5,brown,1.6f);}
                    Box(0,2,3,26,teal);break;
                case Topic.Song:
                    Stroke(-9,9,-9,-9,navy,3.5f);Stroke(10,5,10,-13,navy,3.6f);Stroke(-9,-8,10,-12,navy,6);
                    Circle(-12,9,5.7f,teal);Circle(7,5,5.7f,teal);Star(-1,-1,2.3f,amber);break;
                case Topic.Paw:
                    Circle(0,5,8,0x845436);Circle(-6,9,5,brown);Circle(6,9,5,brown);
                    for(int s=-1;s<=1;s+=2){Circle(5*s,-10,4.6f,brown);Circle(14*s,-3,4,brown);}break;
                case Topic.Crown:
                    Box(0,6,29,12,brown,3);Box(0,5,26,9,amber);
                    for(int s=-1;s<=1;s+=2){
                        Stroke(11*s,4,16*s,-9,brown,5);Stroke(15*s,-7,7*s,1,amber,4);
                        Stroke(7*s,2,0,-10,brown,6);Stroke(6*s,4,0,-8,amber,6);Circle(s*16,-10,3.2f,amber);}
                    Circle(0,-12,3.5f,amber);Circle(0,5,3.2f,red);break;
                case Topic.Forge:
                    Stroke(-11,13,9,-8,brown,7);Stroke(-1,-15,15,0,navy,11);
                    Stroke(-2,-16,14,-1,sky,4);Star(-11,-5,4,amber);break;
                case Topic.Sun:
                    Circle(0,0,9,amber);
                    for(int j=0;j<8;j++)
                    {float t=j*Tau/8;Stroke(13*Cos(t),13*Sin(t),17*Cos(t),17*Sin(t),amber,3.4f);}break;
                case Topic.Rain:case Topic.Snow:
                    Circle(0,-7,9,sky);Circle(-10,-3,6.8f,sky);Circle(10,-3,6.8f,sky);
                    Box(0,0,21,8,sky);
                    for(int j=-1;j<=1;j++)
                        if(what==Topic.Snow)Star(j*10,11,3,navy);else Stroke(j*10+2,8,j*10-1,14,teal,3);break;
                case Topic.Treasure:
                    Box(0,2,33,24,brown,5);Box(0,1,29,18,red,4);
                    Box(0,0,33,4,sand);Box(0,2,8,9,amber);Circle(0,1,2,navy);Star(-8,-13,4,amber);break;
            }
        }
    }
}
