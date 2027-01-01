using System;
using System.Collections.Generic;
using Lune.Art;
using static Lune.Art.Draw;
using Realm=Lune.World;

namespace Lune.Play
{
    public sealed partial class Game
    {
        readonly List<int> enlisted=new List<int>(4);
        readonly List<Person> selectable=new List<Person>();
        int mark=-1,military=50;
        Directive instruction;
        static readonly string[] tasks={"配給のみ","守備","進軍","任務解除"};
        bool OnTable(Person p,float x,float y)
        {
            if(RoofsVisible || !World.MayCommand(p) || Camera.height>Lens.LocalHeight)return false;
            var centre=(p.army?CastlePlan.Black:CastlePlan.Royal).table;
            var hit=Camera.OnPlane(x/W,y/H,.93f);
            return Math.Abs(hit.X-centre.x)<1.29f && Math.Abs(hit.Z-centre.z)<.9f;
        }
        void TableHint()
        {
            var p=Get(World.Data.controlled);
            if(RoofsVisible || !World.MayCommand(p) || dragging || Camera.height>Lens.LocalHeight)return;
            var centre=(p.army?CastlePlan.Black:CastlePlan.Royal).table;
            var uv=Camera.Project(P(centre,1));
            if(uv.X<.05f || uv.X>.95f || uv.Y<.04f || uv.Y>.94f)return;
            if(!OnTable(p,mx,my))return;
            float x=Clamp(mx-70,8,W-152),y=Clamp(my-50,8,H-44);
            Rect(x,y,141,34,Night,6,.95f);
            Text("軍議卓を開く",x,y,141,34,14,Gold,1,1);
        }
        bool TableClicked(float x,float y)
        {
            if(!OnTable(Get(World.Data.controlled),x,y))return false;
            OpenCouncil();return true;
        }
        void OpenCouncil()
        {
            var p=Get(World.Data.controlled);
            if(!World.MayCommand(p))return;
            Select(p.id);enlisted.Clear();mark=-1;
            instruction=p.army?Directive.Advance:Directive.Defend;
            military=World.Council(p.army).military;
            Show(Page.Strategy);
        }
        void CouncilInput(Button button,int value)
        {
            var leader=Get(World.Data.controlled);
            if(page!=Page.Strategy || !World.MayCommand(leader)){Close();return;}
            switch(button)
            {
                case Button.MoreUnits:offset=Math.Max(0,offset+value);break;
                case Button.Directives:
                    instruction=(Directive)value;mark=-1;break;
                case Button.MarkSite:mark=value;break;
                case Button.Supply:military=value;break;
                case Button.SelectUnit:
                    if(!enlisted.Remove(value) && enlisted.Count<4)enlisted.Add(value);
                    break;
                case Button.Command:
                    if(!World.IssueOrders(leader,instruction,mark,enlisted,military))return;
                    Close();Message(World.Council(leader.army).decision+"　命令を伝えました");
                    break;
            }
        }
        void CommandMap()
        {
            var leader=Get(World.Data.controlled);
            if(!World.MayCommand(leader)){Close();return;}
            bool dark=leader.army;
            var briefing=World.Council(dark);
            string title=dark?"黒曜城の軍議":"リュネ城の軍議";
            Sheet(title+"　／　"+leader.name,
                "隊員と任務を選び、地図の拠点をクリック。食料を配分して命令を確定します。   ·   軍議中は一時停止",1056,704,Mark.Diamond,dark);
            float x=pageX+25,y=pageY+105,w=pageW-50,h=pageH-304;
            float list=Math.Min(260,w*.28f),mapX=x+list+14,mapW=w-list-14;
            float cell=mapW/4;
            for(int i=0;i<4;i++)Tag(tasks[i],mapX+cell*i,y,cell-5,35,Button.Directives,i,(int)instruction==i,14);
            Rect(x,y,list,h,Night,9);
            Text($"部隊　{enlisted.Count} / 4",x+13,y+1,list-108,35,15,Gold,0,1);
            selectable.Clear();
            foreach(var member in World.Living)
                if(World.AvailableForOrders(member,dark))selectable.Add(member);
            int shown=Math.Min(7,Math.Max(3,(int)((h-50)/43)));
            float row=(h-51)/shown;
            if(offset>=selectable.Count)offset=0;
            if(offset>0)Tag("前",x+list-83,y+4,34,28,Button.MoreUnits,-shown,false,13);
            if(offset+shown<selectable.Count)Tag("次",x+list-43,y+4,34,28,Button.MoreUnits,shown,false,13);
            for(int i=0;i<shown && offset+i<selectable.Count;i++)
            {
                var member=selectable[i+offset];
                int index=enlisted.IndexOf(member.id);
                bool selected=index>=0;
                float top=y+41+row*i;
                bool over=Area(x+6,top,list-12,row-3,Button.SelectUnit,member.id);
                Rect(x+6,top,list-12,row-3,selected?Jade:over?Smoke:Ink,5);
                Dot(x+23,top+row*.47f,10,selected?Gold:Smoke);
                if(selected)Text((index+1).ToString(),x+13,top,20,row-3,13,Ink,1,2);
                Text(member.name,x+42,top+1,list-112,row*.49f,14,Paper,0,1);
                Text($"Lv {member.Level}",x+list-61,top+1,44,row*.49f,12,Gold,2);
                string duty=member.posting==Posting.Defend?Realm.StationName(member.dutyStation)+" 守備中":member.JobName;
                Text(duty,x+42,top+row*.47f,list-55,row*.45f,12,Pale);
            }
            if(selectable.Count==0)Text("今は全員が任務中です",x+14,y+49,list-22,29,13,Pale);
            BattlePlan(dark,mapX,y+43,mapW-4,h-43);
            y+=h+12;
            int stock=World.Stores(dark),share=Realm.Portions(stock,military);
            int cost=Realm.DispatchCost(dark,instruction,enlisted.Count);
            Text($"備蓄　{stock} 食",x,y,w*.2f,27,16,Paper,0,1);
            Text($"兵糧　{share} 食  ·  {military}％"+(cost>0?$"　うち出撃 {cost} 食":""),x+w*.22f,y,w*.43f,27,15,Gold,0,1);
            Text($"子ども・負傷者　{stock-share} 食  ·  {100-military}％",x+w*.60f,y,w*.4f,27,15,Mint,2,1);
            y+=31;
            float piece=w/11;
            for(int i=0;i<=10;i++)
            {
                bool over=Area(x+i*piece,y,piece,31,Button.Supply,10*i);
                Rect(x+i*piece,y,piece-3,31,over?Paper:i*10==military?Gold:i*10<military?0x876838:Jade,5);
                Text(i*10+"％",x+i*piece,y,piece-3,31,13,over||i*10==military?Night:Paper,1,1);
            }
            y+=77;
            string error=World.OrderError(dark,instruction,mark,enlisted,military);
            string target=mark==-1?"":Realm.StationName(mark)+"　";
            string chosen=instruction==Directive.Supply?"配給のみ":$"{enlisted.Count}名　{target}{tasks[(int)instruction]}";
            Text(error!=""?error:chosen,x,y,w-211,23,16,error!=""?Gold:Mint,0,1);
            Text(briefing.report!=""?"斥候　"+briefing.report:"金色の地名から、任務の対象を選択できます。",x,y+24,w-210,25,13,Pale);
            if(error=="")Tag("命令を下す",x+w-176,y,176,48,Button.Command,0,true,16);
            else {Rect(x+w-176,y,176,48,Night,8);Text("命令を下す",x+w-176,y,176,48,16,Faint,1,1);}
        }
        void BattlePlan(bool dark,float x,float y,float w,float h)
        {
            float X(float u)=>x+w*u;
            float Y(float v)=>y+h*v;
            Rect(x,y,w,h,0x274943,10);
            for(int i=0;i<40;i++)
            {
                float a=.04f+(i*137%87)*.0105f,b=.06f+(i*43%33)*.026f;
                Dot(X(a),Y(b),6+i%9,a<.5f?0x365951:0x23443d,.66f);
            }
            for(int i=1;i<8;i++)Line(X(i/8f),y,X(i/8f),Y(1),Paper,1,.043f);
            for(int i=1;i<5;i++)Line(x,Y(i/5f),X(1),Y(i/5f),Paper,1,.043f);
            void Path(float u,float v,float a,float b,int colour=0xb49d6a,float size=2.5f)
                =>Line(X(u),Y(v),X(a),Y(b),colour,size,.76f);
            Path(.46f,.01f,.49f,.37f,0x509998,10);Path(.49f,.37f,.418f,.82f,0x509998,10);
            Path(.418f,.82f,.45f,1,0x509998,10);
            Path(.135f,.16f,.33f,.55f);Path(.135f,.16f,.125f,.84f);Path(.333f,.22f,.331f,.84f);
            Path(.125f,.52f,.56f,.52f);Path(.56f,.52f,.71f,.70f);Path(.71f,.70f,.90f,.39f);
            Path(.1f,.84f,.32f,.84f);Path(.125f,.67f,.333f,.67f);
            Path(.9f,.39f,.78f,.17f);Path(.9f,.39f,.90f,.80f);
            Path(.432f,.52f,.496f,.52f,0xb98a5b,8);
            Text("リュネ王国",X(.05f),Y(.012f),w*.37f,h*.096f,12,0xaad0ba,1,1);
            Text("黒曜の砦",X(.69f),Y(.012f),w*.26f,h*.096f,12,0xeab29a,1,1);
            void Node(int site,string name,float u,float v)
            {
                float cx=X(u),cy=Y(v),width=name.Length*13+21,rh=Math.Min(30,h*.128f);
                bool enabled=World.ValidStation(dark,instruction,site) &&
                    instruction!=Directive.Supply && instruction!=Directive.StandDown;
                bool over=enabled && Area(cx-width/2,cy-rh/2,width,rh,Button.MarkSite,site);
                bool current=site==mark;
                if(current)Rect(cx-width/2-3,cy-rh/2-3,width+6,rh+6,Gold,7);
                Rect(cx-width/2,cy-rh/2,width,rh,current?Gold:over?Paper:enabled?Night:0x243939,6,current||enabled?1:.91f);
                Text(name,cx-width/2,cy-rh/2,width,rh,13,current||over?Ink:enabled?Gold:Pale,1,1);
            }
            Node((int)Place.Castle,"リュネ城",.13f,.18f);Node((int)Place.Church,"教会",.33f,.22f);
            Node((int)Place.Barracks,"兵舎",.125f,.35f);Node((int)Place.Bakery,"菓子工房",.33f,.38f);
            Node((int)Place.Forge,"鍛冶場",.125f,.52f);Node((int)Place.Weapon,"武具店",.31f,.54f);
            Node((int)Place.Mill,"水車小屋",.125f,.69f);Node((int)Place.Inn,"白鹿亭",.31f,.7f);
            Node((int)Place.Stone,"石工の家",.125f,.86f);Node((int)Place.Goods,"道具店",.31f,.86f);
            Node(Realm.Bridge,"石橋",.462f,.52f);Node(Realm.Field,"草原",.588f,.52f);
            Node(Realm.Ruins,"地下遺跡",.684f,.7f);Node(Realm.Hatchery,"竜の巣",.775f,.17f);
            Node(Realm.DarkGate,"砦門",.805f,.523f);Node(Realm.Keep,"黒曜城",.90f,.36f);
            Node(Realm.ArenaPost,"決闘場",.894f,.8f);
        }
    }
}
