using System;
using System.Collections.Generic;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        enum Page { None, Ring, Register, Person, Goals, Guide, Scenes, Residents, Household, Actions, Preferences, Confirm, Details, Jobs, Map, Relations, Events, Dreams, Army, Tamer, Volunteer, Provinces, Freight, Purse, Market, Chapel, Almanac, YearRegions, Music, Royal, Strategy, Trials, Stockroom, Workshop, Target }
        enum Button { None, Close, WatchChase, Star, Control, Give, Choose, Inspect, Records, Centre, Speed, Residents,
                      Guide, Scenes, New, Next, Prev, Find, Home, Family, Act, Settings, Save, Load, Accept, Back, Select, WorldEvent, Tactic, Details, JobMenu, Training, Atlas, Visit, Instruct, Lore, JoinArmy, Relatives, Decision, ToggleAI, PinEvent, EventPlace, Filter, Memories, PinLife, NotifyEvent, Court, Keepers, Volunteer, Befriend, Assign, OpenDuel, Reflect, Provinces, ToRegion, Freight, Trader, ProvinceNews, Accounts, Market, Purchase, Chapel, WalkToChapel, Support, Almanac, HistoryTopic, HistoryYear, HistoryEvent, Latest, HistoryEnd, YearRegions, HistoryRegion, Sound, Volume, Mute, Listen, StopListening, Royal, SelectUnit, MarkSite, Supply, Directives, Command, MoreUnits, MoreRoyals, AutoAttack, Trials, TryEvent, EventCentre, LeaveTrial, Roofs, Stockroom, StockGood, StockCount, StockOrder, StockClass, Workshop, Design, MarketClass, Target, MapGround }
        struct Hotspot
        {
            public float x,y,w,h;
            public bool circle;
            public Button button;
            public int arg;
            public bool Contains(float a,float b)
            {
                if(a<x||a>x+w||b<y||b>y+h)return false;
                if(!circle)return true;
                float dx=a-x-w*.5f,dy=b-y-h*.5f;
                return dx*dx+dy*dy<=w*w*.25f;
            }
        }
        readonly List<Hotspot> hits=new List<Hotspot>();
        int W=1280,H=800;
        float mx=-20,my=-20,downX,downY,atEdge,leavePanel,ringX,ringY;
        Company watchChase;
        bool down,dragging,panel;
        V dragOrigin;
        int selected=-1,follow=-1,lastRate=1,offset;
        int[] previousEvents=Array.Empty<int>();
        int noticeTown;
        Page page;
        float bubbleTime,notifyTime,snackTime;
        long seenThought;
        string bubble="",snack="";
        Entry notice;
        public int Selected=>selected;
        public int Following=>follow;
        public bool PanelVisible=>panel;
        public bool MenuVisible=>page!=Page.None;
        Person SelectedPerson=>Get(selected);
        Person Get(int id)=>id<0||id>=World.Data.people.Count?null:World.Data.people[id];

        void ClearInput()
        {
            LeaveMusic();
            selected=follow=-1;look=null;watchChase=null;pinTime=0;marketSite=-1;actions.Clear();
            hits.Clear();down=dragging=panel=false;
            atEdge=leavePanel=bubbleTime=notifyTime=snackTime=0;
            ResetRecords();notice=null;specialNews=null;page=Page.None;offset=0;
            previousEvents=new int[World.Towns.Count];
            foreach(var t in World.Towns)previousEvents[t.Region]=t.Data.eventCount;
            Camera.height=8.35f;Camera.focus=P(.15f,.71f,.1f);
            clock.Reset();lastRate=1;
            if(World.Data.controlled>=0)Focus(World.Data.controlled);
        }
        void Select(int id)
        {
            selected=id;
            var p=Get(id);
            bubbleTime=0;seenThought=-1;
            if(p!=null && p.thought!="" && World.Now-p.thoughtAt<World.Hz*15)
                Say(p);
        }
        void Say(Person p)
        {
            bubble=p.thought;seenThought=p.thoughtAt;
            bubbleTime=Math.Clamp(1.75f+bubble.Length*.14f,2.7f,6f);
        }
        public void Message(string text)
        {
            snack=text;snackTime=3.65f;
        }
        V Aim(Person person,float height=.9f)
        {
            if(World.RescuePending(person))
            {
                var at=RescueCart.Position(World,person);
                return P(at,Town.Height(at)+.38f);
            }
            if(Indoors.Carried(World,person,out var carer))
            {
                if(Indoors.InArms(carer,person))return new CradlePose(World,carer,person,0).centre;
                return Indoors.CarrierPoint(carer,person)+Y(.36f);
            }
            float lift=height*(person.Child?Walker.Stature(person):1)-.02f;
            if(person.inside>=0)
            {
                if(person.age<3)lift=.31f;
                else if(person.act==Intent.Sleep)lift=.63f;
                else if(RoomLayout.Eating(person))lift=.54f+Math.Max(0,height-.84f)*person.Stature;
            }
            return town.layout.Root(person)+Y(lift*town.layout.Scale(person));
        }
        // Keep the high toss in frame while following. Picking continues to use
        // the body itself, not the space over the performer's head.
        V FollowPoint(Person p)
        {
            if(p.act==Intent.Perform && p.job==Profession.Bard)return Indoors.Root(p)+Y(1.66f*p.Stature);
            if(p.act==Intent.Council && !p.Walking && p.Reached && Camera.height>=3.8f)
            {
                var table=(p.army?CastlePlan.Black:CastlePlan.Royal).table;
                return V.Lerp(Aim(p),P(table,1.05f),.76f);
            }
            int post=Town.Practising(p);
            if(post>=0)return P(p.pos*.57f+Town.StrawPost(post)*.43f,1.419f*p.Stature);
            return Aim(p);
        }
        public V Position(Person p,float elevation=.87f)
        {
            var uv=Camera.Project(Aim(p,elevation));
            return P(uv.X*W,uv.Y*H,uv.Z);
        }
        int Pick(float x,float y)
        {
            float best=float.MaxValue;int id=-1;
            foreach(var p in World.Data.people)
            {
                if(!CanSee(p) && !World.RescuePending(p) || !VisibleInside(p))continue;
                var screen=Position(p);
                float k=H/Camera.height*town.layout.Scale(p);
                bool asleep=p.inside>=0 && p.age>=3 && p.act==Intent.Sleep;
                if(asleep)
                {
                    // A sleeper is a horizontal target. Use the closest point on
                    // the projected pillow-to-foot line, even at a tight zoom.
                    float ax=Lens.Right.Z*k,ay=-Lens.Up.Z*k;
                    float along=((x-screen.X)*ax+(y-screen.Y)*ay)/Math.Max(.001f,ax*ax+ay*ay);
                    along=Clamp(along,-.78f*p.Stature,.73f*p.Stature);
                    screen.X+=ax*along;screen.Y+=ay*along;
                }
                float dx=(x-screen.X)/Math.Max(13,k*.36f);
                float dy=(y-screen.Y)/Math.Max(17,k*(asleep?.25f:p.act==Intent.Read?.61f:.86f));
                float error=dx*dx+dy*dy;
                if(error>1.35f)continue;
                error+=screen.Z*.008f;
                if(error>=best)continue;
                id=p.id;best=error;
            }
            return id;
        }
        static bool CanSee(Person p)=>p.Alive;
        public void Focus(int id,bool instant=false)
        {
            var subject=Get(id);
            if(subject==null)return;
            if(subject.CanFight)World.Possess(id,true);
            else if(World.Data.controlled>=0 && World.Data.controlled!=id)
            {
                // Inspect a fallen participant without directing clicks to a different body.
                Select(id);follow=-1;Close();MoveCamera(Aim(subject));return;
            }
            watchChase=null;
            if(Camera.height>Lens.LocalHeight)Camera.height=8.35f;
            Select(id);follow=id;
            if(instant)Camera.focus=FollowPoint(Get(id));
            Close();
            if(RoofsVisible && !VisibleInside(Get(id)))Message("O キーで屋根を隠すと、室内を見られます");
        }
        void Close()
        {
            LeaveMusic();
            page=Page.None;offset=0;hits.Clear();
        }
        void Show(Page which)
        {
            LeaveMusic();
            page=which;offset=0;anchorEntry=-1;hits.Clear();
        }
        void Pause()
        {
            if(clock.Rate==0)clock.Rate=lastRate;
            else {lastRate=clock.Rate;clock.Rate=0;}
        }
        void Centre()
        {
            follow=-1;Select(-1);Close();
            Camera.focus=P(.15f,.71f,.1f);Camera.height=8.35f;
        }
        void LeaveBody()
        {
            World.Release();
            follow=-1;watchChase=null;
            Close();Message("憑依を解除しました");
        }
        void Back()
        {
            if(page==Page.Target && mapBehind){Show(Page.Map);return;}
            if(MenuVisible){Close();return;}
            if(World.Data.controlled>=0){LeaveBody();return;}
            if(panel){panel=false;atEdge=0;return;}
            follow=-1;Select(-1);
        }
        void Key(int key)
        {
            switch(key)
            {
                case 27:Back();break;
                case 32:Pause();break;
                case '0':case '1':case '2':case '5':
                    clock.Rate=key-'0';break;
                case 'x':clock.Rate=10;break;
                case 'h':case '?':Show(Page.Guide);break;
                case 'j':ShowRecords();break;
                case 'c':Centre();break;
                case 'o':case 'O':ToggleRoofs();break;
                case 'f':Focus(World.Data.controlled>=0?World.Data.controlled:selected<0?0:selected,true);break;
                case 'p':Show(Page.Residents);break;
                case 'n':Show(InTrial?Page.Trials:Page.Scenes);break;
                case 'e':if(page==Page.Trials)Close();else Show(Page.Trials);break;
                case 'm':Show(Page.Map);break;
                case 'g':if(selected<0)Select(World.Data.controlled>=0?World.Data.controlled:0);Show(Page.Purse);break;
                case 'b':if(World.Towns.Count>1)Show(Page.Provinces);break;
                case 'l':Show(Page.Dreams);break;
                case 'r':if(World.IsRealm)Show(Page.Royal);break;
                case 'k':if(World.IsRealm)Show(Page.Army);break;
                case 't':if(World.IsRealm)OpenKeeper(selected);break;
                case 'i':if(selected<0)Select(World.Data.controlled>=0?World.Data.controlled:0);Show(Page.Details);break;
                case 'a':if(World.Data.controlled>=0){Select(World.Data.controlled);Show(Page.Actions);}break;
                case 's':if(InTrial)Message("試遊中は元の世界の記録を保護しています");else if(Saves!=null)Show(Page.Preferences);break;
                case 'v':
                    if(Music.Enabled){if(page==Page.Music)Close();else Show(Page.Music);}
                    break;
                case 'u':if(Music.Enabled)SoundSwitch();break;
            }
        }
        void OpenRing(int who,float x,float y)
        {
            Select(who);ringX=x;ringY=y;Show(Page.Ring);
        }
        void MoveCamera(V at)
        {
            Camera.focus=P(Math.Clamp(at.X,-32,58),Math.Clamp(at.Y,0,2),Math.Clamp(at.Z,-27,37));
        }
        Spot Ground(float x,float y)
        {
            var v=Camera.OnPlane(x/W,y/H);
            for(int i=0;i<3;i++)
                v=Camera.OnPlane(x/W,y/H,Town.Height(new Spot(v.X,v.Z)));
            return new Spot(v.X,v.Z);
        }
        partial void React(int kind,float x,float y,float delta,int key)
        {
            if(kind==5){Key(key);return;}
            if(kind==3 || kind==4 || kind==0 && down)followHeir=false;
            if(kind==6){if(InTrial)EndTrial();Save(Archive.Auto,true);return;}
            mx=x;my=y;
            if(slidingVolume)
            {
                if(kind==0 || kind==2)ChangeLevel(x);
                if(kind!=0)slidingVolume=false;
                if(kind==0 || kind==2)return;
            }
            if(kind==0 && down)
            {
                if(Math.Abs(x-downX)+Math.Abs(y-downY)>4)dragging=true;
                if(!dragging)return;
                follow=-1;
                V d=Camera.OnPlane(downX/W,downY/H)-Camera.OnPlane(x/W,y/H);
                MoveCamera(dragOrigin+d);
                return;
            }
            if(kind==4)
            {
                if(MenuVisible)
                {
                    if((page==Page.Register||page==Page.Person||page==Page.Residents||page==Page.Relations||page==Page.Almanac||page==Page.Purse) && Math.Abs(delta)>.015f)
                        {anchorEntry=-1;offset=Math.Max(0,offset-Math.Sign(delta));}
                    return;
                }
                watchChase=null;
                V before=Camera.OnPlane(x/W,y/H);
                float previous=Camera.height;
                Camera.height=Math.Clamp(previous*(float)Math.Exp(-delta*.095f),2.2f,Camera.Limit);
                Camera.width=Camera.height*W/H;
                if(Camera.height==Camera.Limit)Camera.ShowMap();
                else if(Get(follow) is Person tracked)Camera.focus=Camera.TrackingTarget(FollowPoint(tracked));
                else if(Camera.height>Lens.LocalHeight && Camera.height>previous)
                {
                    // Move towards the centre only while pulling back. Zooming
                    // in again keeps the place under the pointer in view.
                    float start=Math.Max(previous,Lens.LocalHeight);
                    Camera.focus=V.Lerp(Camera.focus,Lens.MapCentre,(Camera.height-start)/(Camera.Limit-start));
                }
                else MoveCamera(Camera.focus+before-Camera.OnPlane(x/W,y/H));
                return;
            }
            if(kind==3)
            {
                down=dragging=false;
                if(MenuVisible){Back();return;}
                int id=Pick(x,y);
                if(World.RescuePending(Get(id))){Select(id);Show(Page.Chapel);}
                else if(id>=0)OpenRing(id,x,y);
                return;
            }
            if(kind==1)
            {
                down=dragging=false;
                for(int i=hits.Count-1;i>=0;i--)
                {
                    var hit=hits[i];
                    if(hit.Contains(x,y)){Click(hit.button,hit.arg);return;}
                }
                if(MenuVisible){Back();return;}
                downX=x;downY=y;dragOrigin=Camera.focus;down=true;
            }
            if(kind==2 && down)
            {
                down=false;
                if(dragging){dragging=false;return;}
                if(TableClicked(x,y))return;
                int who=Pick(x,y);
                if(World.RescuePending(Get(who))){Select(who);Show(Page.Chapel);return;}
                if(World.Data.controlled>=0)
                {
                    SelectAt(x,y,who);
                    return;
                }
                if(who!=follow)follow=-1;
                Select(who);
            }
        }

        void Click(Button button,int value)
        {
            var p=SelectedPerson;
            switch(button)
            {
                case Button.Close:Close();break;
                case Button.Target:DoTarget(value);break;
                case Button.MapGround:MapClick();break;
                case Button.Royal:Show(Page.Royal);break;
                case Button.WatchChase:
                    if(World.Party(Get(value)) is Company chase && chase.Pursuing)
                    {
                        notifyTime=0;Focus(value,true);watchChase=chase;
                        Camera.focus=FramePursuit(Aim(Get(value)),1);
                    }
                    break;
                case Button.AutoAttack:
                    bool dark=value==1;
                    World.SetAutoAttack(dark,!World.AutoAttack(dark));
                    break;
                case Button.MoreRoyals:offset=Math.Max(0,offset+value);break;
                case Button.SelectUnit:case Button.MarkSite:case Button.Supply:case Button.Directives:
                case Button.Command:case Button.MoreUnits:CouncilInput(button,value);break;
                case Button.Sound:Show(Page.Music);break;
                case Button.Volume:slidingVolume=true;ChangeLevel(mx);break;
                case Button.Mute:SoundSwitch();break;
                case Button.Listen:
                    Music.Audition((MusicCue)value==Music.Preview?null:(MusicCue?)value);
                    break;
                case Button.StopListening:Music.Audition(null);break;
                case Button.Decision:Show(Page.Dreams);break;
                case Button.ToggleAI:EnableLocal(!LocalEnabled);break;
                case Button.Reflect:if(!ReflectNow(value)){Close();Message("今は選べる夢がありません");}break;
                case Button.Back:Back();break;
                case Button.Star:
                    if(p==null)break;
                    p.favorite=!p.favorite;
                    Message(p.name+(p.favorite?"をお気に入りに追加しました":"をお気に入りから外しました"));Close();
                    break;
                case Button.Control:
                    if(World.Possessing(p))LeaveBody();
                    else if(World.Possess(selected,true))
                    {
                        Focus(selected);
                        if(p.battle<0 && World.MayCommand(p))Message(RoofsVisible?
                            "O キーで屋根を隠し、軍議卓をクリックしてください":"城の軍議卓をクリックして指示を出せます");
                        else if(p.battle<0 && VisibleInside(p))Message(p.name+" に憑依中　左クリックで指示　A 行動　Esc 解除");
                    }
                    else {Close();Message("今は憑依できません");}
                    break;
                case Button.Give:Show(Page.Goals);break;
                case Button.Choose:
                    if(World.GiveDream(selected,(Dream)value)){Close();Message("新しい夢を託しました");}
                    else {Close();Message("今はその夢を選べません");}
                    break;
                case Button.Inspect:Select(value);Show(Page.Person);break;
                case Button.Chapel:Select(value);Show(Page.Chapel);break;
                case Button.WalkToChapel:
                    if(value!=World.Data.controlled || !World.MaySupport(p,Get(value)) ||
                        !World.Direct(Town.At(Place.Church)))Message("今は教会へ向かえません");
                    else follow=value;
                    break;
                case Button.Support:
                    if(World.Sponsor(p,value))
                    {
                        Focus(p.id,true);
                        Message(p.name+"が戻ってきました");
                    }
                    else Message("状況が変わったため、支払いを取りやめました");
                    break;
                case Button.Records:ShowRecords();break;
                case Button.Almanac:RecordBrowser(true);break;
                case Button.Latest:Show(Page.Register);break;
                case Button.HistoryTopic:historyTopic=value;dirtyHistory=true;anchorEntry=-1;offset=0;break;
                case Button.HistoryYear:ChangeYear(value);break;
                case Button.YearRegions:Show(Page.YearRegions);break;
                case Button.HistoryRegion:historyRegion=value;dirtyHistory=true;RecordBrowser(false);break;
                case Button.HistoryEvent:
                    if((uint)value<excerpts.Count)ReadEntry(excerpts[value].e.id,excerpts[value].region);
                    break;
                case Button.HistoryEnd:offset=value;anchorEntry=-1;break;
                case Button.WorldEvent:ReadEntry(value);break;
                case Button.PinEvent:ShowLinkedRecord(value);break;
                case Button.PinLife:VisitParticipant(value);break;
                case Button.EventPlace:
                    if(recordRegion==World.Region || VisitRegion(recordRegion))GoToRecord(value);
                    break;
                case Button.NotifyEvent:
                    notifyTime=0;
                    if(notice!=null)JumpNews(noticeTown,notice);
                    break;
                case Button.Provinces:Show(Page.Provinces);break;
                case Button.ToRegion:VisitRegion(value);break;
                case Button.Freight:Show(Page.Freight);break;
                case Button.Trader:VisitMerchant(value);break;
                case Button.ProvinceNews:ReadProvinceNews(value);break;
                case Button.Filter:censusFilter=value;offset=0;break;
                case Button.Memories:Select(value);Show(Page.Relations);break;
                case Button.Centre:Centre();break;
                case Button.Roofs:ToggleRoofs();break;
                case Button.Speed:clock.Rate=value;break;
                case Button.Residents:Show(Page.Residents);break;
                case Button.Guide:Show(Page.Guide);break;
                case Button.Scenes:Show(InTrial?Page.Trials:Page.Scenes);break;
                case Button.Trials:Show(Page.Trials);break;
                case Button.TryEvent:
                    if(page==Page.Trials && !TryEvent((EventKind)(value/10),value%10))Message("試遊を始められませんでした");
                    break;
                case Button.LeaveTrial:EndTrial();break;
                case Button.EventCentre:CentreOnEvent(trialEntry);break;
                case Button.Tactic:World.Command((Order)value);break;
                case Button.New:ChangeScene(value);break;
                case Button.Save:case Button.Load:case Button.Accept:case Button.Settings:SaveClick(button,value);break;
                case Button.Next:anchorEntry=-1;offset+=value;break;
                case Button.Prev:anchorEntry=-1;offset=Math.Max(0,offset-value);break;
                case Button.Find:
                    notifyTime=0;
                    if(Get(value)!=null)Focus(value,true);
                    break;
                case Button.Home:
                    if(p!=null){follow=-1;MoveCamera(P(p.home,1));Close();}
                    break;
                default:MoreButtons(button,value);break;
            }
        }
        partial void MoreButtons(Button button,int value);

        partial void PreviewUI(string camera,string mode,int w,int h)
        {
            W=w;H=h;
            foreach(var t in World.Towns)previousEvents[t.Region]=t.Data.eventCount;
            switch(mode)
            {
                case "news":if(trialEntry!=null)specialNews=(World.Region,trialEntry);break;
                case "orders":World.Possess(0);Focus(0,true);break;
                case "ring":var at=Position(World.Hero);OpenRing(0,at.X,at.Y);break;
                case "panel":mx=W/2;my=H-1;atEdge=1;panel=true;break;
                case "bubble":Select(0);break;
                case "follow":Focus(0,true);break;
                case "people":Show(Page.Residents);break;
                case "journal":ShowRecords();break;
                case "archive":RecordBrowser(true);break;
                case "realm":RecordBrowser(true);historyTopic=5;ChangeYear(-1);break;
                case "families":RecordBrowser(true);historyTopic=2;ChangeYear(-1);break;
                case "changes":RecordBrowser(true);historyTopic=6;ChangeYear(-1);break;
                case "omens":RecordBrowser(true);historyTopic=8;break;
                case "person":Select(0);Show(Page.Person);break;
                case "rescue":Select(14);Show(Page.Person);break;
                case "chapel":Select(14);Show(Page.Chapel);break;
                case "goals":Select(0);Show(Page.Goals);break;
                case "events":Show(Page.Trials);break;
                case "scenes":Show(Page.Scenes);break;
                case "details":Select(0);Show(Page.Details);break;
                case "actions":World.Possess(0);Select(0);Show(Page.Actions);break;
                case "jobs":Select(0);Show(Page.Jobs);break;
                case "ai":Show(Page.Dreams);break;
                case "court":Show(Page.Army);break;
                case "royals":Show(Page.Royal);break;
                case "strategy":
                    var lord=camera=="warchamber"?World.Ruler:World.King;
                    if(lord!=null && World.Possess(lord.id)){Select(lord.id);OpenCouncil();}
                    break;
                case "tamer":OpenKeeper(11);break;
                case "history":ReadEntry(World.Data.eventCount);break;
                case "ties":Select(World.Count>7?7:0);Show(Page.Relations);break;
                case "tree":Select(World.Count>9?7:0);Show(Page.Household);break;
                case "adoption":
                    var entry=World.Data.journal.FindLast(e=>e.fact==Fact.Adoption);
                    if(entry!=null){Select(entry.other);Show(Page.Household);}
                    break;
                case "map":Show(Page.Map);break;
                case "regions":Show(Page.Provinces);break;
                case "freight":Show(Page.Freight);break;
                case "market":World.Possess(0);Select(0);Show(Page.Market);break;
                case "purse":Select(World.Count>7?7:0);Show(Page.Purse);break;
                case "guide":Show(Page.Guide);break;
                case "save":Show(Page.Preferences);break;
                case "music":if(Music.Enabled)Show(Page.Music);break;
            }
        }
    }
}
