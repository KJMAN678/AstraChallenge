using System;
using System.Collections.Generic;

namespace Lune.Play
{
    public sealed partial class Game
    {
        static readonly string[] subjects={"すべて","お気に入り","家族","仕事と夢","冒険","王家と魔王軍","町の変化","死と救助","異変"};
        readonly List<(int region,Entry e)> excerpts=new List<(int,Entry)>();
        int[] readThrough=Array.Empty<int>();
        int historyYear,historyTopic,historyRegion=-1,recordRegion=-1,anchorRegion=-1;
        bool searched,dirtyHistory;
        int CurrentYear=>World.Day/12+1;

        void RecordBrowser(bool reset)
        {
            if(reset)
            {
                historyYear=CurrentYear;historyTopic=0;historyRegion=-1;
                dirtyHistory=true;
            }
            Show(Page.Almanac);
        }
        void ShowRecords()
        {
            if(World.Towns.Count>1)RecordBrowser(true);
            else Show(Page.Register);
        }
        bool Match(World t,Entry e)
        {
            switch(historyTopic)
            {
                case 1:
                    if(t.PersonAt(e.who)?.favorite==true || t.PersonAt(e.other)?.favorite==true ||
                       t.PersonAt(e.third)?.favorite==true)return true;
                    if(e.participants!=null)
                        foreach(int member in e.participants)if(t.PersonAt(member)?.favorite==true)return true;
                    return false;
                case 2:return e.fact==Fact.Adoption || e.fact==Fact.Love || e.fact==Fact.Marriage || e.fact==Fact.Birth || e.fact==Fact.Parent || e.fact==Fact.Move;
                case 3:return e.fact==Fact.Change || e.fact==Fact.Goal || e.fact==Fact.Work || e.fact==Fact.Skill || e.fact==Fact.Sale;
                case 4:return e.happening==EventKind.Legend || e.fact==Fact.Departure || e.fact==Fact.Journey || e.fact==Fact.Crossing || e.fact==Fact.Return ||
                    e.fact==Fact.Clash || e.fact==Fact.Quest || e.fact==Fact.Gear;
                case 5:return e.happening==EventKind.Incursion || e.happening==EventKind.RedMoon || e.fact==Fact.Adoption || e.fact==Fact.Crown || e.fact==Fact.Coronation || e.fact==Fact.Raid || e.fact==Fact.Duty || e.fact==Fact.Tame || e.fact==Fact.Truce;
                case 6:return e.fact==Fact.WorldEvent || e.fact==Fact.Outcome || e.fact==Fact.Building || e.fact==Fact.Storm || e.fact==Fact.Raid || e.fact==Fact.Supply;
                case 7:return e.fact==Fact.Rescue || e.fact==Fact.Loss || e.fact==Fact.Aid || e.fact==Fact.Revive;
                case 8:return e.happening!=EventKind.None;
                default:return true;
            }
        }
        // Each journal is append-only. Seek to the first tick of the requested year
        // rather than walking every record since the founding of the capital.
        static int FirstOn(List<Entry> journal,long tick)
        {
            int a=0,b=journal.Count;
            while(a<b)
            {
                int mid=a+(b-a)/2;
                if(journal[mid].time<tick)a=mid+1;
                else b=mid;
            }
            return a;
        }
        void IndexYear()
        {
            long from=(historyYear-1L)*World.YearTicks-World.Morning*World.Hz;
            long until=from+World.YearTicks;
            if(dirtyHistory || readThrough.Length!=World.Towns.Count)
            {
                excerpts.Clear();readThrough=new int[World.Towns.Count];
                foreach(var t in World.Towns)
                    readThrough[t.Region]=FirstOn(t.Data.journal,from);
                dirtyHistory=false;
            }
            int prior=excerpts.Count;
            foreach(var t in World.Towns)
            {
                if(historyRegion>=0 && historyRegion!=t.Region)continue;
                var items=t.Data.journal;
                int i=readThrough[t.Region];
                while(i<items.Count && items[i].time<until)
                {
                    var e=items[i++];
                    if(Match(t,e))excerpts.Add((t.Region,e));
                }
                readThrough[t.Region]=i;
            }
            if(excerpts.Count==prior || World.Towns.Count==1 || historyRegion>=0)return;
            // Events can have the same time and id in different towns.
            // An already displayed year usually gains just one new entry.
            int Compare((int region,Entry e) a,(int region,Entry e) b)
            {
                int order=a.e.time.CompareTo(b.e.time);
                if(order==0)order=b.region.CompareTo(a.region);
                return order!=0?order:a.e.id.CompareTo(b.e.id);
            }
            if(prior==0)excerpts.Sort(Compare);
            else
            {
                int start=prior;long first=excerpts[prior].e.time;
                for(int j=prior+1;j<excerpts.Count;j++)first=Math.Min(first,excerpts[j].e.time);
                while(start>0 && excerpts[start-1].e.time>=first)start--;
                if(excerpts.Count-start>1)excerpts.Sort(start,excerpts.Count-start,
                    Comparer<(int region,Entry e)>.Create(Compare));
            }
        }
        void ChangeYear(int shift)
        {
            historyYear=shift==0?CurrentYear:Math.Clamp(historyYear+shift,1,CurrentYear);
            dirtyHistory=true;offset=0;anchorEntry=-1;
        }
        void YearRegions()
        {
            int n=World.Towns.Count;
            Sheet("年表に載せる町","記録だけを絞り込みます。視点や憑依中の人物は変わりません。",608,Math.Min(590,197+(n+1)/2*47));
            float x=pageX+27,y=pageY+103,w=pageW-54;
            Tag("すべての町",x,y,w,37,Button.HistoryRegion,-1,historyRegion<0);
            float row=(pageH-169)/((n+1)/2);
            foreach(var place in World.Towns)
            {
                int i=place.Region;
                Tag(place.RegionName,x+i%2*(w+9)*.5f,y+49+i/2*row,(w-9)*.5f,row-6,Button.HistoryRegion,i,historyRegion==i);
            }
        }
        void Almanac()
        {
            IndexYear();
            bool many=World.Towns.Count>1;
            string scope=historyRegion<0?"すべての町":World.Towns[historyRegion].RegionName;
            var region=World.RegionName;
            Sheet("世界年表",World.Date+"　／　現在地　"+region+"　　 "+(many?"町ごとの記録を同じ時刻で並べています。":"記録を選ぶと、関係した人物をたどれます。"),872,645);
            float x=pageX+25,w=pageW-50,y=pageY+101;
            void Shift(string text,float at,float size,int step)
            {
                if(step!=0 && (historyYear==1 && step<0 || historyYear==CurrentYear && step>0))
                    Text(text,x+at,y,size,35,13,Faint,1);
                else Tag(text,x+at,y,size,35,Button.HistoryYear,step,false,13);
            }
            Shift("10年前",0,70,-10);Shift("前年",76,62,-1);
            Text(historyYear+"年",x+144,y,88,35,18,Gold,1,1);
            Shift("翌年",238,62,1);Shift("10年後",306,70,10);Shift("今年",382,62,0);
            if(many)Tag(scope+"  ▾",x+454,y,w-588,35,Button.YearRegions,0,false,13);
            Tag("町の近況",x+w-124,y,124,35,Button.Latest,0,false,13);
            y+=46;
            float tab=(w+5)/subjects.Length;
            for(int i=0;i<subjects.Length;i++)Tag(subjects[i],x+tab*i,y,tab-5,34,Button.HistoryTopic,i,i==historyTopic,tab<80?11:13);
            y+=47;
            int rows=Math.Max(1,(int)((pageH-265)/45)),total=excerpts.Count;
            if(anchorEntry>0)
            {
                int index=excerpts.FindIndex(p=>p.region==anchorRegion && p.e.id==anchorEntry);
                if(index>=0)offset=Math.Clamp(total-index-1-rows/2,0,Math.Max(0,total-rows));
            }
            offset=Math.Clamp(offset,0,Math.Max(0,total-1));
            if(total==0)Text("この条件に合う記録はありません",x,y+40,w,36,15,Pale,1);
            for(int j=0;j<rows && j+offset<total;j++,y+=45)
            {
                int index=total-1-j-offset;
                var item=excerpts[index];var e=item.e;
                bool hit=Area(x,y,w,42,Button.HistoryEvent,index);
                bool linked=e.id==anchorEntry && item.region==anchorRegion;
                if(hit || linked)Rect(x,y,w,42,hit?Smoke:Jade,6);
                if(linked)Rect(x,y+4,3,34,Gold,1);
                Text(Terms.Stamp(e.time),x+7,y,144,42,13,Mint);
                float start=151;
                if(many)
                {
                    Text(World.Towns[item.region].RegionName,x+150,y,109,42,13,TownColor(item.region),0,1);
                    start=264;
                }
                if(e.happening!=EventKind.None)
                {
                    EventSeal(e.happening,x+start+14,y+21,14);
                    start+=34;
                }
                Text(e.line,x+start,y,w-start-5,42,14,e.fact==Fact.WorldEvent?EventTint(e.happening):Paper);
            }
            Navigation(total,rows);
            float bottom=pageY+pageH-60;
            if(offset>0)Tag("最新",x+w-262,bottom,69,36,Button.HistoryEnd,0,false,13);
            if(total>offset+rows)Tag("最初",x+w-337,bottom,69,36,Button.HistoryEnd,total-rows,false,13);
        }
        void ShowLinkedRecord(int id)
        {
            if(!searched){Show(Page.Register);anchorEntry=id;return;}
            RecordBrowser(false);anchorEntry=id;anchorRegion=recordRegion;
        }
        void VisitParticipant(int id)
        {
            int entry=openedEntry;
            if(recordRegion!=World.Region && !VisitRegion(recordRegion))return;
            Select(id);Show(Page.Person);anchorEntry=entry;
        }
    }
}
