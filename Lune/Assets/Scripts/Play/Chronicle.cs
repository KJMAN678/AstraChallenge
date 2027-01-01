using System;
using System.Collections.Generic;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        int openedEntry=-1,anchorEntry=-1,recordOwner=-2,indexed,censusFilter;
        static readonly string[] censusTabs={"全員","お気に入り","冒険者","商いと職人","子ども","魔王軍","野生","救助中","故人"};
        static readonly string[] memoryLabels={"話した","冒険をともにした","手当てをした","命を救われた","思いを断られた",
            "気持ちを伝えた","結婚した","子が生まれた","幼いころを過ごした","別れを告げた","相棒になった","町を襲われた","王位を争った"};
        readonly Queue<(int region,Entry item)> alerts=new Queue<(int,Entry)>();
        bool InCensus(Person p)=>censusFilter switch{
            0=>p.Alive,1=>p.favorite,2=>World.Adventurer(p),3=>p.CanWork && (p.job==Profession.Merchant||p.job==Profession.Smith),
            4=>p.Alive && p.Child,5=>p.Alive && p.army,6=>p.Alive && p.wild,7=>World.RescuePending(p),_=>p.act==Intent.Dead};
        void ResetRecords()
        {
            openedEntry=anchorEntry=-1;recordOwner=-2;indexed=censusFilter=0;
            rowIds.Clear();alerts.Clear();
            recordRegion=anchorRegion=historyRegion=-1;historyYear=1;historyTopic=0;
            excerpts.Clear();dirtyHistory=true;searched=false;
        }
        void IndexJournal(Person person)
        {
            int owner=person?.id??-1;
            var list=World.Data.journal;
            if(owner!=recordOwner || indexed>list.Count)
            {
                rowIds.Clear();indexed=0;recordOwner=owner;
            }
            for(;indexed<list.Count;indexed++)
            {
                Entry e=list[indexed];
                if(owner<0 || e.Includes(owner))rowIds.Add(indexed);
            }
        }
        Entry ById(int id)
        {
            var list=World.Data.journal;
            return id>0 && id<=list.Count && list[id-1].id==id?list[id-1]:null;
        }
        void ReadEntry(int id,int region=-1)
        {
            int r=region<0?World.Region:region;
            if((uint)r>=World.Towns.Count || id<=0 || id>World.Towns[r].Data.journal.Count)return;
            openedEntry=id;recordRegion=r;searched=page==Page.Almanac;Show(Page.Events);
        }
        void GoToRecord(int id)
        {
            var e=ById(id);if(e==null)return;
            follow=-1;Select(-1);Close();
            MoveCamera(P(e.place,1.08f));Camera.height=8.24f;
        }
        string PlaceOf(World town,Entry e)
        {
            int at=Town.NearestHouse(e.place,2.65f);
            return (World.Towns.Count>1?town.RegionName+"　":"")+
                (at>=0 && at<town.BuildingCount?town.BuildingName(at):town.LocalArea(e.place));
        }
        void EventPage()
        {
            if((uint)recordRegion>=World.Towns.Count){Close();return;}
            World place=World.Towns[recordRegion];
            if(openedEntry<1 || openedEntry>place.Data.eventCount){Close();return;}
            var e=place.Data.journal[openedEntry-1];
            int count=1+(e.other<0?0:1)+(e.third<0?0:1)+(e.participants?.Length??0),i=0;
            int columns=Math.Clamp(count,2,4);
            Sheet("出来事の記録",Terms.Stamp(e.time)+"　／　"+PlaceOf(place,e),count>3?748:657,count>4?477:392,Mark.Book);
            float x=pageX+25,w=pageW-50,y=pageY+109;
            Rect(x,y,w,61,Night,7);
            if(e.happening!=EventKind.None)
            {
                EventSeal(e.happening,x+32,y+30,21);
                Text(e.line,x+64,y+2,w-78,57,15,Paper,0,1);
            }
            else Text(e.line,x+16,y+2,w-32,57,16,Paper,0,1);
            y+=78;
            bool remote=place!=World;
            Text(remote && World.Data.controlled>=0?"人物や現地へ移ると、現在の憑依が解除されます。":"この出来事に関わった人",x+1,y,w,24,14,Pale);
            y+=35;
            void Link(int id)
            {
                var p=place.PersonAt(id);if(p==null)return;
                float width=(w-10*(columns-1))/columns;
                if(i>0 && i%columns==0){y+=83;x=pageX+25;}
                i++;
                bool hot=Area(x,y,width,74,Button.PinLife,id);
                Rect(x,y,width,74,hot?Jade:Smoke,8);
                Text(p.name,x+6,y+6,width-12,32,17,Paper,1,1);
                Text(remote?"町を移って開く":"人生記録を開く",x+6,y+35,width-12,28,13,Gold,1);
                x+=width+10;
            }
            Link(e.who);if(e.other!=e.who)Link(e.other);
            if(e.third!=e.who && e.third!=e.other)Link(e.third);
            if(e.participants!=null)foreach(int id in e.participants)Link(id);
            x=pageX+25;y=pageY+pageH-72;
            Tag("世界年表で見る",x,y,w*.5f-6,44,Button.PinEvent,e.id);
            Tag("今の現地を見る",x+w*.5f+6,y,w*.5f-6,44,Button.EventPlace,e.id,true);
        }
        bool LinkedMemory(Person owner,Recollection memory)
        {
            Entry e=ById(memory.entry);
            if(e==null || !e.Includes(memory.who))return false;
            // Some early saves assigned a conversation to the most recent unrelated
            // entry when the settlement's historical population exceeded 96.
            if(memory.kind==MemoryKind.Talk)return e.Includes(owner.id) &&
                e.fact==Fact.Word && e.time==memory.when;
            return true;
        }
        void Memories()
        {
            var p=SelectedPerson;if(p==null){Close();return;}
            Sheet(p.name+" の思い出","名前から人生記録へ。年表に残る出来事には「記録」が付きます。",735,573,Mark.Leaf);
            float x=pageX+25,w=pageW-50,y=pageY+103;
            var all=p.memories;
            int rows=Math.Max(1,(int)((pageH-176)/49));
            offset=Math.Clamp(offset,0,Math.Max(0,all.Count-1));
            for(int k=0;k<rows && k+offset<all.Count;k++,y+=49)
            {
                var memory=all[all.Count-1-k-offset];var other=Get(memory.who);if(other==null)continue;
                string level=other.id==p.spouse?"配偶者":World.Relative(p,other)?"家族":p.partnerInLove==other.id?"恋人":
                    p.Relationship(other.id)?.Level??"";
                if(Area(x,y,w-86,44,Button.Inspect,other.id))Rect(x,y,w-86,44,Jade,7);
                Text(Terms.Stamp(memory.when),x+3,y,157,44,13,Mint);
                Text(other.name,x+156,y,162,44,15,Paper,0,1);
                Text(level,x+320,y,70,44,13,Pale);
                Text(memoryLabels[(int)memory.kind],x+397,y,w-486,44,14,Paper);
                if(LinkedMemory(p,memory))Tag("記録",x+w-76,y+4,76,36,Button.WorldEvent,memory.entry);
            }
            Navigation(all.Count,rows);
            Tag("人生記録",x+164,pageY+pageH-60,112,36,Button.Inspect,p.id);
            Tag("家系図",x+288,pageY+pageH-60,112,36,Button.Family,p.id);
        }
    }
}
