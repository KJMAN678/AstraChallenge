using System;
using System.Collections.Generic;
using Lune.Art;
using static Lune.Art.Draw;
using V=System.Numerics.Vector3;

namespace Lune.Play
{
    public sealed partial class Game
    {
        const int Ink=0x192d34, Night=0x102329, Jade=0x285354, Mint=0xa2d1bc, Paper=0xfff5df, Gold=0xedc881,
                  Clay=0xc27a54, Pale=0xbac9c1, Faint=0x66817f, Smoke=0x4b6566;
        static float Clamp(float a,float lo,float hi)=>hi<lo?(lo+hi)/2:Math.Clamp(a,lo,hi);
        void Rect(float x,float y,float w,float h,int rgb,float radius=0,float alpha=1)
            =>Hud.Add(new UIItem{rgb=rgb,x=x,y=y,w=w,h=h,radius=radius,alpha=alpha});
        void Text(string text,float x,float y,float w,float h,int size=15,int rgb=Paper,int align=0,int font=0,float alpha=1)
            =>Hud.Add(new UIItem{kind=1,text=text,rgb=rgb,x=x,y=y,w=w,h=h,radius=font,size=size,alpha=alpha,align=align});
        void Dot(float x,float y,float r,int rgb,float alpha=1)
            =>Hud.Add(new UIItem{kind=2,rgb=rgb,x=x-r,y=y-r,w=r*2,h=r*2,alpha=alpha});
        void Line(float x,float y,float x1,float y1,int rgb,float width=1,float alpha=1)
            =>Hud.Add(new UIItem{kind=3,rgb=rgb,x=x,y=y,w=x1,h=y1,radius=width,alpha=alpha});
        bool Over(float x,float y,float w,float h)=>mx>=x && mx<=x+w && my>=y && my<=y+h;
        bool Area(float x,float y,float w,float h,Button action,int arg=0,bool circle=false)
        {
            var hit=new Hotspot{x=x,y=y,w=w,h=h,button=action,arg=arg,circle=circle};
            hits.Add(hit);return hit.Contains(mx,my);
        }
        void Tag(string text,float x,float y,float w,float h,Button action,int arg=0,bool primary=false,int fontSize=14)
        {
            bool hover=Area(x,y,w,h,action,arg);
            Rect(x,y,w,h,primary?(hover?Paper:Gold):(hover?Smoke:Jade),6);
            Text(text,x,y,w,h,fontSize,primary?Night:Paper,1,1);
        }
        void Card(float x,float y,float w,float h)
        {
            Rect(x-3,y+5,w+6,h+2,Night,18,.23f);
            Rect(x,y,w,h,Gold,15,.86f);Rect(x+1,y+1,w-2,h-2,Ink,14,.985f);
            Area(x,y,w,h,Button.None);
        }
        // Small line drawings keep glyph availability independent of installed symbol fonts.
        enum Mark{Eye,Star,Leaf,Hand,Book,Plus,Sun,Diamond,Note}
        void Icon(Mark mark,float x,float y,int color,float r=10)
        {
            void L(float ax,float ay,float bx,float by,float width=1.65f)
                =>Line(x+ax*r,y+ay*r,x+bx*r,y+by*r,color,width);
            void Diamond(float w,float h,float v)
            {L(-w,v,0,v-h);L(0,v-h,w,v);L(w,v,0,v+h);L(0,v+h,-w,v);}
            switch(mark)
            {
                case Mark.Eye:
                    for(int i=0;i<12;i++)
                    {
                        float t=i*Tau/12,t1=(i+1)*Tau/12;
                        L(Cos(t),.68f*Sin(t),Cos(t1),.68f*Sin(t1));
                    }
                    Dot(x,y,r*.34f,color);break;
                case Mark.Star:
                    for(int i=0;i<10;i++)
                    {
                        float a=i*Tau/10,b=(i+1)*Tau/10;
                        float q=i%2==0?1.05f:.51f,s=i%2==0?.51f:1.05f;
                        L(q*Sin(a),-q*Cos(a),s*Sin(b),-s*Cos(b));
                    }
                    break;
                case Mark.Leaf:
                    L(-.7f,.91f,-.19f,-.46f);L(-.19f,-.46f,.91f,-1);L(.91f,-1,.56f,.3f);
                    L(.56f,.3f,-.57f,.65f);L(-.57f,.65f,.32f,-.31f);L(-1,-.53f,-.52f,-.53f);L(-.76f,-.8f,-.76f,-.26f);
                    break;
                case Mark.Hand:
                    Dot(x,y-r*.38f,r*.35f,color);
                    L(-.84f,.44f,0,.96f);L(0,.96f,.84f,.44f);
                    L(-.88f,-.12f,-.52f,.29f);L(-.52f,.29f,0,.37f);L(0,.37f,.52f,.29f);L(.52f,.29f,.88f,-.12f);break;
                case Mark.Book:
                    for(int s=-1;s<=1;s+=2){L(0,-.53f,.44f*s,-.75f);L(.44f*s,-.75f,.94f*s,-.75f);L(.94f*s,-.75f,.94f*s,.55f);
                        L(.94f*s,.55f,.44f*s,.55f);L(.44f*s,.55f,0,.78f);}
                    L(0,-.53f,0,.78f);break;
                case Mark.Plus:L(-.5f,-.5f,.5f,.5f);L(-.5f,.5f,.5f,-.5f);break;
                case Mark.Note:
                    L(-.35f,.56f,-.35f,-.62f);L(.72f,.32f,.72f,-.89f);
                    L(-.35f,-.62f,.72f,-.89f,3);
                    Dot(x-.61f*r,y+.61f*r,.34f*r,color);Dot(x+.46f*r,y+.38f*r,.34f*r,color);break;
                case Mark.Sun:
                    Dot(x,y,r*.52f,color);
                    for(int i=0;i<8;i++){float a=i*Tau/8;L(.77f*Cos(a),.77f*Sin(a),Cos(a),Sin(a));}
                    break;
                case Mark.Diamond:Diamond(.66f,1,0);Dot(x,y,r*.22f,color);break;
            }
        }
        void Ring()
        {
            var p=SelectedPerson;
            if(p==null){Close();return;}
            float k=Math.Min(1,Math.Min(H,W)/332f),dist=108*k,r=39*k;
            float x=Clamp(ringX,156*k,W-156*k),y=Clamp(ringY,156*k,H-138*k);
            var anchor=Position(p);
            if(Math.Abs(x-anchor.X)>90||Math.Abs(y-anchor.Y)>90)
                Line(x,y,anchor.X,anchor.Y,Gold,1.7f,.82f);
            Dot(x,y,dist+2,Night,.24f);
            for(int j=0;j<60;j++)
            {
                float a=j*Tau/60;
                Dot(x+Sin(a)*dist,y-Cos(a)*dist,j%3==0?1.64f:.92f,Gold,.85f);
            }
            Dot(x,y+4,58*k,Night,.26f);Dot(x,y,56*k,Gold);Dot(x,y,54.5f*k,Night);
            Dot(x,y,50*k,Ink);
            Text(p.name,x-49*k,y-27*k,98*k,30*k,(int)(Math.Min(20,88/Math.Max(1,p.name.Length))*k),Paper,1,2);
            Text(p.JobName,x-52*k,y+5*k,104*k,21*k,(int)(13*k),Gold,1);
            Area(x-56*k,y-56*k,112*k,112*k,Button.Close,0,true);

            bool linked=World.Possessing(p);
            void Node(int i,string label,Mark icon,Button cmd,int arg=0,bool active=false)
            {
                float a=i*Tau/(linked?6:5),cx=x+Sin(a)*dist,cy=y-Cos(a)*dist;
                bool hot=Area(cx-r,cy-r,r*2,r*2,cmd,arg,true);
                int col=hot?Gold:active?Jade:Ink;
                Dot(cx,cy+3,r+1,Night,.36f);Dot(cx,cy,r,active?Mint:Gold);
                Dot(cx,cy,r-(hot?2.2f:1.25f),col);
                Icon(icon,cx,cy-10*k,hot?Ink:active?Mint:Gold,10*k);
                Text(label,cx-r,cy+3*k,r*2,21*k,(int)((label.Length>4?12:14)*k),hot?Ink:Paper,1,1);
            }
            Node(0,linked?"憑依解除":"憑依",Mark.Hand,Button.Control,p.id,linked);
            Node(1,"夢を託す",Mark.Leaf,Button.Give);
            Node(2,"人物詳細",Mark.Eye,Button.Details,p.id);
            Node(3,"人生記録",Mark.Book,Button.Inspect,p.id);
            Node(4,p.favorite?"登録解除":"お気に入り",Mark.Star,Button.Star,0,p.favorite);
            if(linked)Node(5,"行動",Mark.Sun,Button.Act,p.id);
        }

        void Speech()
        {
            var p=SelectedPerson;if(p==null || bubbleTime<=0 || bubble.Length==0 || !VisibleInside(p))return;
            // Dialogue is visual even for the followed character. Don't replay
            // a line from that exchange as a thought when it ends.
            if(World.InDialogue(p) || p.act==Intent.Council || p.dialogue.subject!=Topic.None &&
                seenThought>=p.dialogue.start && seenThought<p.dialogue.end)
            {bubbleTime=0;return;}
            var pt=Position(p,p==World.Ruler?2.46f:p.act==Intent.Read?1.54f:1.98f);
            if(pt.X<-8||pt.X>W+8||pt.Y>H-12||pt.Y<-32)return;
            float width=Math.Min(436,bubble.Length*15+34),x=Clamp(pt.X-width*.5f,12,W-width-12);
            float y=Clamp(pt.Y-54,12,H-68);
            float anchor=Clamp(pt.X,x+14,x+width-14);
            float alpha=Math.Min(1,bubbleTime*3.4f);
            Dot(anchor-4,y+40,5,Night,.18f*alpha);
            Dot(anchor-4,y+39,5,Paper,alpha);Dot(anchor,y+47,2.5f,Paper,alpha);
            Rect(x,y+2,width,38,Night,17,.21f*alpha);
            Rect(x,y,width,38,Paper,17,.975f*alpha);
            Text(bubble,x+8,y,width-16,38,15,Ink,1,0,alpha);
        }
        void Notify(float dt)
        {
            foreach(var t in World.Towns)
            {
                int region=t.Region,previousEvent=previousEvents[region];
                if(previousEvent==t.Data.eventCount)continue;
                var entries=t.Data.journal;
                for(int i=previousEvent;i<entries.Count;i++)
                {
                    var e=entries[i];
                    if(e.fact==Fact.Coronation || e.fact==Fact.WorldEvent && e.happening!=EventKind.None){specialNews=(region,e);continue;}
                    bool global=e.fact==Fact.Adoption || e.fact==Fact.Crown || e.fact==Fact.Raid || e.fact==Fact.Truce;
                    bool important=e.fact==Fact.Goal || e.fact==Fact.Birth || e.fact==Fact.Change ||
                        e.fact==Fact.Marriage || e.fact==Fact.Loss || e.fact==Fact.Revive || e.fact==Fact.Departure;
                    if(!global)
                    {
                        if(!important)continue;
                        bool fav=t.PersonAt(e.who)?.favorite==true || t.PersonAt(e.other)?.favorite==true || t.PersonAt(e.third)?.favorite==true;
                        if(!fav && e.participants!=null)foreach(int member in e.participants)if(t.PersonAt(member)?.favorite==true){fav=true;break;}
                        if(!fav)continue;
                    }
                    if(alerts.Count>=8)alerts.Dequeue();
                    alerts.Enqueue((region,e));
                }
                previousEvents[region]=t.Data.eventCount;
            }
            if(!MenuVisible && specialNews.HasValue)
            {
                (noticeTown,notice)=specialNews.Value;specialNews=null;notifyTime=notice.fact==Fact.Coronation?6:12;
            }
            else if(!MenuVisible && notifyTime<=0 && alerts.Count>0)
            {
                (noticeTown,notice)=alerts.Dequeue();notifyTime=notice==null?0:6;
            }
            if(softer(dt,ref snackTime) && !MenuVisible)
            {
                float width=Math.Min(W-24,snack.Length*14+50),top=H-(panel?144:InTrial?128:76);
                Rect((W-width)/2,top,width,42,Night,21,.936f);
                Text(snack,(W-width)/2+10,top,width-20,42,14,Paper,1);
            }
            if(!MenuVisible && softer(dt,ref notifyTime) && notice!=null)
            {
                if(notice.happening!=EventKind.None){DrawNews(notice);return;}
                float w=Math.Min(W-32,Math.Max(280,notice.line.Length*14f+52)),x=W-w-18,y=19;
                bool over=Area(x,y,w,62,Button.NotifyEvent,notice.id);
                Rect(x,y,w,62,over?Jade:Night,10,.95f);
                Icon(Mark.Diamond,x+23,y+30,Gold,9);
                Text(World.Towns.Count>1?World.Towns[noticeTown].RegionName+" のしらせ":"町のしらせ",x+44,y+6,w-62,21,12,Gold,0,1);
                Text(notice.line,x+44,y+25,w-52,29,14);
                Rect(x+11,y+60,(w-22)*notifyTime/6,2,Gold);
            }
        }
        static bool softer(float dt,ref float time)
        {
            time=Math.Max(0,time-dt);return time>0;
        }
    }
}
