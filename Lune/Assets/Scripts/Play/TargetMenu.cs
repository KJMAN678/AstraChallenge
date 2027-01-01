using System;
using System.Collections.Generic;
using Lune.Art;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        enum TargetKind { Site, Person, Square, Practice, Throne, Table, Waypoint }
        enum TargetAction { Move, Talk, Care, Trade, FirstSword, Stock, Design, Use, Drill, Sit, Perform, Play, Strategy, Battle, Look, Details }
        readonly struct Target
        {
            public readonly TargetKind kind;
            public readonly string title;
            public readonly Spot at;
            public readonly int id;
            public readonly CastlePlan court;
            public Target(TargetKind kind,string title,Spot at,int id=-1,CastlePlan court=null)
            {this.kind=kind;this.title=title;this.at=at;this.id=id;this.court=court;}
        }
        Target clicked;
        int subject,fromMap;
        bool mapBehind;
        float anchorX,anchorY;
        readonly List<(string label,TargetAction action,Intent activity)> actions=new List<(string,TargetAction,Intent)>();

        Target SiteTarget(int site,string title=null)
        {
            var shop=World.Shop(site);
            return new Target(TargetKind.Site,title??Town.Houses[site].name,
                shop!=null?Lune.World.CounterAt(shop):Town.Door(site),site);
        }

        void SelectAt(float x,float y,int person)
        {
            var p=Get(World.Data.controlled);
            if(p==null)return;
            if(person==p.id)
            {
                if(p.battle<0){Select(p.id);Show(Page.Actions);}
                else Message("敵か仲間を選ぶと、戦う相手や守る仲間を指定できます");
                return;
            }
            if(Get(person) is Person other)
            {
                Offer(new Target(TargetKind.Person,other.name,other.Ground,other.id));return;
            }
            if(PickObject(x,y,out var target)){Offer(target);return;}
            SendTo(Ground(x,y));
        }

        void SendTo(Spot at)
        {
            var p=Get(World.Data.controlled);
            if(p==null)return;
            if(!World.Direct(at)){Message(Blocked(p));return;}
            Select(p.id);Close();Pin(p);
        }
        string Blocked(Person p)=>p.battle>=0?"交戦中です。敵か守りたい仲間を選んでください":
            p.party>=0?"部隊と一緒に行動しています":p.rescuing>=0?"今は救助中です":"今はそこへ行けません";

        void Offer(Target target,int location=-1)
        {
            subject=World.Data.controlled;
            var p=Get(subject);
            if(!World.Possessing(p))return;
            Select(subject);
            mapBehind=page==Page.Map;
            clicked=target;fromMap=location;anchorX=mx;anchorY=my;
            actions.Clear();
            void Add(string label,TargetAction action,Intent activity=Intent.Rest)=>actions.Add((label,action,activity));
            void Store(Stock shop)
            {
                if(shop==null || shop.closed || !World.Available(shop.building))return;
                if(shop.owner==subject)
                {
                    if(World.OwnStore(p)==shop)Add("商品の仕入れ",TargetAction.Stock);
                }
                else if(!p.Infant && !p.IsCreature && shop.owner>=0)Add("この店で買い物",TargetAction.Trade);
            }

            if(target.kind==TargetKind.Person)
            {
                var other=Get(target.id);
                var tactic=World.TargetOrder(p,other);
                if(tactic!=Order.Auto)Add(tactic==Order.Attack?"優先して攻撃する":"この仲間を守る",TargetAction.Battle);
                if(World.MayVisit(p,other,VisitPurpose.Care))
                    Add(!other.herb && p.remedies>0?"薬草を使って看病する":"看病する",TargetAction.Care);
                if(World.MayVisit(p,other,VisitPurpose.Talk))
                {
                    Add("話しかける",TargetAction.Talk);
                    if(World.MayVisit(p,other,VisitPurpose.FirstSword))Add("鉄の剣を買う　"+World.Data.shop.price+"G",TargetAction.FirstSword);
                    if(other.shop>=0 && World.Shop(other.shop)?.owner==other.id)Store(World.Shop(other.shop));
                }
                if(World.MayVisit(p,other,VisitPurpose.Near))Add("そばへ行く",TargetAction.Move);
                Add("人物詳細",TargetAction.Details);
            }
            else if(World.CanDirect(p))
            {
                int site=target.id;
                if(target.kind==TargetKind.Site)
                {
                    void Use(string label,Intent activity)
                    {
                        if(World.CanUseSite(p,site,activity))Add(label,TargetAction.Use,activity);
                    }
                    Store(World.Shop(site));
                    if(World.CanUseSite(p,site,Intent.Forge))Add("装備の開発",TargetAction.Design);
                    Use("店を開ける",Intent.Tend);Use("鍛冶仕事をする",Intent.Forge);
                    Use("祈りを捧げる",Intent.Pray);Use("魔法の研究をする",Intent.Study);
                    Use("食事をする　8G",Intent.Eat);Use("芸を披露する",Intent.Perform);
                    Use("入浴する",Intent.Bath);Use("お手洗いを使う",Intent.Toilet);
                    Use("自炊する",Intent.Cook);Use("眠る",Intent.Sleep);
                }
                if(target.kind==TargetKind.Practice && World.CanDrill(p,target.court))
                    Add(target.court==null?"大剣で稽古する":"的を斬る稽古をする",TargetAction.Drill);
                if(target.kind==TargetKind.Throne && p==(target.court.dark?World.Ruler:World.King))
                    Add("玉座に座る",TargetAction.Sit);
                if(target.kind==TargetKind.Table && World.MayCommand(p) && p.army==target.court.dark)
                    Add("軍議卓を開く",TargetAction.Strategy);
                if(target.kind==TargetKind.Square && !p.Infant)
                {
                    if(p.job==Profession.Bard && p.CanWork && !p.army)Add("芸を披露する",TargetAction.Perform);
                    Add("広場で遊ぶ",TargetAction.Play);
                }
                Add("ここへ移動",TargetAction.Move);
            }
            if(location>=0)Add("現地を見る",TargetAction.Look);
            if(actions.Count==0){Message(Blocked(p));return;}
            Show(Page.Target);
        }

        void TargetMenu()
        {
            var p=Get(subject);
            if(!World.Possessing(p)){Close();return;}
            if(mapBehind)
            {
                Atlas();Rect(0,0,W,H,Night,0,.31f);
                // A click anywhere outside the foreground menu returns to the map.
                hits.Clear();
                Icon(Mark.Diamond,anchorX,anchorY,Gold,10);
            }
            float w=Math.Min(254,W-30),h=82+42*actions.Count;
            float x=Clamp(anchorX+w+24<W?anchorX+15:anchorX-w-15,10,W-w-10);
            float y=Clamp(anchorY-41,10,H-h-12);
            Card(x,y,w,h);
            Icon(Mark.Hand,x+23,y+24,Gold,9);
            Text(p.name+" に指示",x+40,y+10,w-86,27,13,Mint,0,1);
            Text(clicked.title,x+15,y+34,w-32,29,17,Paper,0,1);
            Tag("×",x+w-42,y+11,30,28,Button.Back,0,false,17);
            for(int i=0;i<actions.Count;i++)
                Tag(actions[i].label,x+12,y+69+i*42,w-24,36,Button.Target,i,i==0);
        }

        void DoTarget(int index)
        {
            var p=Get(subject);
            if(page!=Page.Target || !World.Possessing(p) || (uint)index>=actions.Count){Close();return;}
            var choice=actions[index];
            var t=clicked;
            int id=t.id;
            switch(choice.action)
            {
                case TargetAction.Look:Visit(fromMap);return;
                case TargetAction.Details:Select(id);Show(Page.Details);return;
                case TargetAction.Strategy:Close();OpenCouncil();return;
                case TargetAction.Design:Show(Page.Workshop);return;
                case TargetAction.Stock:StockClick(Button.Stockroom,subject);return;
                case TargetAction.Trade:
                    int shop=t.kind==TargetKind.Site?id:Get(id)?.shop??-1;
                    if(shop<0 || t.kind==TargetKind.Person && World.Shop(shop)?.owner!=id)
                    {Close();Message("今はこの店で買い物ができません");return;}
                    OpenMarket(subject,shop);return;
            }
            bool ok=choice.action switch
            {
                TargetAction.Move=>t.kind==TargetKind.Person?World.Direct(t.at,id,VisitPurpose.Near):World.Direct(t.at),
                TargetAction.Talk=>World.Direct(t.at,id,VisitPurpose.Talk),
                TargetAction.Care=>World.Direct(t.at,id,VisitPurpose.Care),
                TargetAction.FirstSword=>World.Direct(t.at,id,VisitPurpose.FirstSword),
                TargetAction.Use=>World.DirectSite(id,choice.activity),
                TargetAction.Drill=>World.DirectDrill(t.court,id),
                TargetAction.Sit=>World.DirectThrone(t.court),
                TargetAction.Perform=>World.DirectSquare(true),
                TargetAction.Play=>World.DirectSquare(false),
                TargetAction.Battle=>World.CommandAt(id),
                _=>false
            };
            Close();
            if(!ok){Message(choice.action==TargetAction.Drill?"今はこの的を使えません":"状況が変わり、指示を出せませんでした");return;}
            if(p.battle>=0)return;
            Pin(p);
            Message(p.name+"　／　"+t.title+"　"+choice.label);
        }

        Spot pin;
        float pinTime;
        int pinOwner;
        void Pin(Person p){pin=p.target;pinOwner=p.id;pinTime=1.65f;}
        void DrawPin(float dt)
        {
            if(pinTime<=0)return;
            pinTime-=dt;
            if(pinTime<=0 || page!=Page.None || World.Data.controlled!=pinOwner)return;
            var at=Camera.Project(P(pin,Town.Height(pin)+.06f));
            float x=at.X*W,y=at.Y*H;
            if(x<20 || y<36 || x>W-20 || y>H-10)return;
            float lift=16+3*Sin(pinTime*8);
            Dot(x,y,5,Night);Dot(x,y,3,Gold);
            Icon(Mark.Diamond,x,y-lift,Gold,8);
        }
    }
}
