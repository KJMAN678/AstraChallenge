using System;
using System.Collections.Generic;

namespace Lune.Play
{
    public sealed partial class Game
    {
        readonly List<int> children=new List<int>();
        void FamilyPage()
        {
            var p=SelectedPerson;
            if(p==null){Close();return;}
            Sheet(p.name+" の家系図","名前を選ぶと、その人の人生記録を開きます。",751,539,Mark.Leaf);
            float x=pageX+27,w=pageW-54,m=x+w*.5f;
            float parentY=pageY+108,childY=pageY+pageH-161,selfY=(parentY+childY)*.5f;
            var partner=Get(p.spouse);
            int previous=-1;
            foreach(var person in World.Data.people)
                if(!person.Alive && person.spouse==p.id && person.id!=p.spouse &&
                   (previous<0 || Get(previous).diedAt<person.diedAt))previous=person.id;
            if(partner==null)partner=Get(previous);
            bool spouse=partner!=null;
            float centre=spouse?m-99:m;
            void CardAt(Person relative,float cx,float y,float bw,string role,bool active=false)
            {
                if(relative==null)return;
                bool hot=Area(cx-bw*.5f,y,bw,72,Button.Inspect,relative.id);
                Rect(cx-bw*.5f,y,bw,72,hot?Smoke:active?Jade:Night,8);
                Text(role+"　"+(relative.Alive?relative.age+"歳":"故人"),cx-bw*.5f+6,y+6,bw-12,25,13,Gold,1);
                int size=Math.Clamp((int)((bw-11)/Math.Max(1,relative.name.Length)),11,17);
                Text(relative.name,cx-bw*.5f+4,y+28,bw-8,34,size,Paper,1,1);
            }
            var mother=Get(p.mother);var father=Get(p.father);
            bool former=previous>=0 && previous!=partner?.id;
            if(p.Adopted)
            {
                int count=(mother!=null?1:0)+(father!=null?1:0)+p.adoptiveParents.Length;
                float span=w-(former?147:0);
                float gap=Math.Min(177,span/count);
                float mid=Math.Clamp(centre,x+gap*count*.5f,x+span-gap*count*.5f);
                float left=mid-gap*(count-1)*.5f;
                Line(left,parentY+38,left+gap*(count-1),parentY+38,Faint,2);
                Line(mid,parentY+38,mid,parentY+83,Faint,2);
                if(mid!=centre)Line(mid,parentY+83,centre,parentY+83,Faint,2);
                Line(centre,parentY+83,centre,selfY,Faint,2);
                int column=0;
                if(mother!=null)CardAt(mother,left+gap*column++,parentY,gap-9,"実母");
                if(father!=null)CardAt(father,left+gap*column++,parentY,gap-9,"実父");
                foreach(int id in p.adoptiveParents)
                {
                    var adopter=Get(id);
                    CardAt(adopter,left+gap*column++,parentY,gap-9,adopter.female?"養母":"養父");
                }
            }
            else if(mother==null && father==null)
                Text("上の世代は記録されていません",x,parentY,w,59,14,Pale,1);
            else
            {
                if(mother!=null && father!=null)Line(centre-105,parentY+37,centre+105,parentY+37,Faint,2);
                Line(centre,parentY+37,centre,selfY,Faint,2);
                CardAt(mother,centre-(father!=null?110:0),parentY,174,"母");
                CardAt(father,centre+(mother!=null?110:0),parentY,174,"父");
            }
            children.Clear();
            foreach(var child in World.Data.people)if(child.ChildOf(p.id))children.Add(child.id);
            if(former)CardAt(Get(previous),p.Adopted?x+w-71:m+208,parentY,p.Adopted?142:190,"以前の配偶者");
            if(spouse)Line(m-99,selfY+37,m+99,selfY+37,Gold,2);
            if(children.Count>0)
            {
                offset=Math.Clamp(offset,0,((children.Count-1)/4)*4);
                int count=Math.Min(4,children.Count-offset);
                float gap=Math.Min(182,w/count),from=m-(count-1)*gap*.5f;
                bool shared=spouse;
                for(int i=0;i<count;i++)
                {
                    var c=Get(children[offset+i]);
                    if(!spouse || !c.ChildOf(partner.id))shared=false;
                }
                float origin=shared?m:centre;
                Line(origin,selfY+48,origin,childY-34,Faint,2);
                if(!shared)Line(origin,childY-34,m,childY-34,Faint,2);
                Line(from,childY-34,from+gap*(count-1),childY-34,Faint,2);
                for(int i=0;i<count;i++)
                {
                    float xx=from+i*gap;
                    Line(xx,childY-34,xx,childY,Faint,2);
                    var child=Get(children[offset+i]);
                    CardAt(child,xx,childY,gap-10,child.AdoptedBy(p.id)?"養子":"子");
                }
            }
            else Text("子どもの記録はありません",x,childY,w,55,14,Pale,1);
            CardAt(p,centre,selfY,175,"本人",true);
            if(spouse)CardAt(partner,m+99,selfY,175,"配偶者");
            if(children.Count>4)
            {
                float y=pageY+pageH-64;
                if(offset>0)Tag("前へ",x+297,y,70,41,Button.Prev,4);
                Text((offset/4+1)+" / "+((children.Count+3)/4),x+368,y,84,41,14,Pale,1);
                if(offset+4<children.Count)Tag("次へ",x+453,y,70,41,Button.Next,4);
            }
            Tag("人物詳細",x,pageY+pageH-64,134,41,Button.Details,p.id);
            Tag("人生記録",x+147,pageY+pageH-64,134,41,Button.Inspect,p.id);
            Tag("世界年表",x+w-134,pageY+pageH-64,134,41,Button.Records);
        }
    }
}
