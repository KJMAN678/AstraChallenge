using System;
using System.Collections.Generic;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        readonly List<(int region, Shipment load)> orders=new List<(int,Shipment)>();
        (int region,Entry fact) news;
        public bool VisitRegion(int index,bool announce=true)
        {
            if((uint)index>=World.Towns.Count)return false;
            if(index==World.Region){Close();return true;}
            var next=World.Towns[index];
            bool manual=World.Data.controlled>=0;
            if(manual)World.Release();
            double fraction=clock.Remainder;
            int rate=clock.Rate,resume=lastRate;
            var queue=alerts.ToArray();var special=specialNews;
            SetWorld(next);
            Camera.height=10.62f;Camera.focus=P(.24f,1.84f,3.35f);
            clock.Reset(fraction);clock.Rate=rate;lastRate=resume;
            foreach(var alert in queue)alerts.Enqueue(alert);
            specialNews=special;
            if(announce)Message(World.RegionName+(manual?"　／　憑依を解除しました":""));
            return true;
        }
        void JumpNews(int from,Entry entry)
        {
            if(entry==null)return;
            if(from!=World.Region)VisitRegion(from);
            if(entry.happening!=EventKind.None){CentreOnEvent(entry);return;}
            if(entry.fact==Fact.Coronation)
            {
                Close();follow=-1;watchChase=null;Select(-1);
                MoveCamera(P(entry.place,1));Camera.height=5.9f;
                if(RoofsVisible)Message("O で屋根を隠すと玉座の間が見えます");
                return;
            }
            if(entry.fact!=Fact.Raid && Get(entry.who)?.Alive==true)Focus(entry.who,true);
            else GoToRecord(entry.id);
        }
        void ReadProvinceNews(int place)
        {
            if(news.fact==null || place!=news.region)return;
            int id=news.fact.id;
            if(place!=World.Region)VisitRegion(place);
            ReadEntry(id);
        }
        void VisitMerchant(int index)
        {
            if((uint)(index/2)>=orders.Count)return;
            var row=orders[index/2];
            int region=index%2==0?row.load.source:row.region;
            int id=index%2==0?row.load.vendor:row.load.customer;
            if(region!=World.Region)VisitRegion(region);
            if(Get(id)?.Alive==true)Focus(id,true);
            else {Select(id);Show(Page.Person);}
        }
        // Positions on the atlas are separate from the fixed local camera.
        static readonly (float u,float v)[] Six={
            (.46f,.41f),(.16f,.25f),(.71f,.16f),(.85f,.58f),(.57f,.82f),(.21f,.72f)};
        static readonly int[] Seats={6,9,2,7,10,5,12,15,0,1,13,8,3,14,11,4};
        static readonly int[] Roads={0,0,0,0,0,0,5,3,9,5,3,7,1,12,4,14};
        int TownColor(int region)=>(region%5) switch{
            0=>0xdab878,1=>0xd08660,2=>0x94c6a3,3=>0x84bbc6,_=>0xd09588};
        void Provinces()
        {
            if(World.Towns.Count<2){Show(Page.Map);return;}
            int n=World.Towns.Count;
            string hint=World.Data.controlled<0?"点を選ぶと、その町へ移動します。":"ほかの町へ移ると、憑依を解除します。";
            Sheet($"リュネ広域図　　 {n}の町　・　{World.Population:N0}の命",
                $"現在地　{World.RegionName}　　 {World.Date}　　"+hint,915,671,Mark.Diamond);
            float x=pageX+22,y=pageY+104,w=pageW-44,h=pageH-194;
            Rect(x,y,w,h,0x243e3f,10);
            float U(float u)=>x+u*w;
            float V(float v)=>y+v*h;
            (float a,float b) Pos(int index)
            {
                if(n==6)return (U(Six[index].u),V(Six[index].v));
                int k=Seats[index],row=k/4;
                return (U(.13f+.239f*(k%4)+.031f*(row%2)),V(.121f+.249f*row+(k%2==1?.027f:0f)));
            }
            // Rivers and ridgelines are intentionally quiet behind the route network.
            for(int i=0;i<65;i++)
            {
                float f=i/65f;
                float Curve(float t)=>.32f+Sin(7*t+.81f)*.102f+Sin(17*t)*.025f;
                float a=Curve(f),b=Curve(f+1/65f);
                Line(U(a),V(.026f+.948f*f),U(b),V(.026f+.948f*(f+1/65f)),0x38696c,12);
                if(i%4!=0)Line(U(a),V(.026f+.948f*f),U(b),V(.026f+.948f*(f+1/65f)),0x519096,1.2f);
                float u=.036f+.92f*((i*79)%67)/67f,v=.065f+.88f*((i*39)%71)/71f;
                float px=U(u),py=V(v);
                if(Math.Abs(u-Curve(v))<.021f)continue;
                if(i%3==1)
                {
                    Line(px-10,py+4,px-2,py-7,0x57746b,1.65f);
                    Line(px-2,py-7,px+5,py+4,0x57746b,1.65f);
                    Line(px+2,py,px+6,py-4,0x57746b,1.65f);
                    Line(px+6,py-4,px+12,py+4,0x57746b,1.65f);
                }
                else for(int j=0;j<4;j++)Dot(px+Sin(i+j*5)*7,py+Cos(j*5)*5,2+j%2,0x34564c);
            }
            void Path(int a,int b)
            {
                var f=Pos(a);var t=Pos(b);
                Line(f.a,f.b,t.a,t.b,0x152e32,5.6f);
                Line(f.a,f.b,t.a,t.b,0x9b8861,2.25f);
            }
            for(int i=1;i<n;i++)Path(Roads[i],i);
            if(n==6){Path(1,5);Path(3,4);Path(2,3);}
            else {Path(6,1);Path(4,13);Path(9,2);Path(15,8);}
            long latest=-1;news=(-1,null);
            foreach(var district in World.Towns)
            {
                var ledger=district.Data.journal;
                for(int i=ledger.Count-1;i>=0 && ledger[i].time>latest;i--)
                {
                    var fact=ledger[i];
                    if(fact.fact==Fact.Work || fact.fact==Fact.Meal || fact.fact==Fact.Rest)continue;
                    latest=fact.time;news=(district.Region,fact);break;
                }
            }
            float cardW=Math.Min(164,w*.213f),cardH=Math.Min(n==6?77:64,h*.192f);
            foreach(var t in World.Towns)
            {
                int id=t.Region;
                var a=Pos(id);
                int color=TownColor(id);
                bool here=id==World.Region;
                float left=a.a-cardW/2,top=a.b-cardH/2;
                bool over=Area(left-1,top-1,cardW+2,cardH+2,Button.ToRegion,id);
                Rect(left-2,top+3,cardW+4,cardH+2,Night,9,.42f);
                Rect(left-1,top-1,cardW+2,cardH+2,here?Gold:over?Paper:0x426461,9);
                Rect(left,top,cardW,cardH,here?Gold:over?Jade:Night,8);
                int ink=here?Ink:Paper;
                float glyph=left+19,cy=top+cardH*.49f;
                Dot(glyph,cy,9,here?Ink:color);
                Icon(id==0?Mark.Diamond:Mark.Leaf,glyph,cy,here?Gold:Ink,5.4f);
                Text(t.RegionName,left+37,top+3,cardW-40,cardH*.51f,cardW<155?13:15,ink,0,1);
                Text(t.Living.Count+"の命　 "+t.SkyName,left+37,top+cardH*.48f,cardW-40,cardH*.43f,12,here?Ink:Pale);
            }
            float by=pageY+pageH-72;
            if(news.fact!=null)
            {
                bool hot=Area(x,by,w-259,54,Button.ProvinceNews,news.region);
                Text("近況　／　"+World.Towns[news.region].RegionName,x+4,by,w-265,20,13,Gold,0,1);
                Text(news.fact.line,x+4,by+21,w-265,26,14,hot?Gold:Paper);
            }
            Tag("町の地図",x+w-251,by+3,111,43,Button.Atlas);
            Tag("交易の記録",x+w-131,by+3,131,43,Button.Freight,0,true);
        }
    }
}
