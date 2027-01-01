using System;
using System.Collections.Generic;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        // The real world stays in memory, never advances and never goes through
        // the archive. The temporary world has no handle to a save directory.
        sealed class SuspendedStory
        {
            public World world;
            public Snapshot view;
            public Archive archive;
            public int resume,source;
            public bool followHeir;
            public float autoTimer,time;
            public Entry notice;
            public (int region,Entry item)[] alerts;
            public (int region,Entry item)? special;
        }
        SuspendedStory suspended;
        public bool InTrial=>suspended!=null;
        Entry trialEntry;
        Company trialRaid;
        int trialOption;

        internal bool TryEvent(EventKind kind,int variant)
        {
            if(!TryVariants(kind,variant))return false;
            int seed=kind switch{
                EventKind.Quake=>91627,EventKind.Storm=>91630,
                EventKind.Incursion when variant==2=>91652,
                EventKind.Legend when variant==1=>91625,EventKind.Legend when variant==2=>91627,_=>91623
            };
            bool rescue=kind==EventKind.Legend && variant==(int)LegendOrigin.Deed;
            var demo=new World(rescue?Scenario.Chapel:Scenario.Kingdom,seed);
            demo.SetAutoAttack(false,false);demo.SetAutoAttack(true,false);
            int seconds=rescue?3:kind==EventKind.RedMoon?362:157;
            for(int i=0;i<seconds*Lune.World.Hz;i++)demo.Step();
            if(rescue)
            {
                // Play the chapel rescue so the deed also appears in the hero's history.
                var patient=demo.PersonAt(14);
                if(!demo.Possess(demo.Hero.id) || !demo.Sponsor(patient,demo.MissingFee(patient)))return false;
                demo.Release();
            }
            int before=demo.Data.eventCount;
            if(!demo.StartEvent(kind,0,variant))return false;
            if(!InTrial)
            {
                if(!FinishAutoSave())return false;
                suspended=new SuspendedStory{
                    world=World,view=Snapshot(),resume=lastRate,followHeir=followHeir,archive=Saves,
                    autoTimer=autoTimer,time=notifyTime,source=noticeTown,notice=notice,
                    alerts=alerts.ToArray(),special=specialNews
                };
                Saves=null;
            }
            SetWorld(demo);
            trialOption=variant;trialRaid=demo.ForeignColumn;
            trialEntry=demo.Data.journal.FindLast(e=>e.fact==Fact.WorldEvent);
            previousEvents[0]=before;
            CentreOnEvent(trialEntry);
            return true;
        }
        static bool TryVariants(EventKind kind,int variant)=>kind switch{
            EventKind.Quake or EventKind.Storm or EventKind.Legend=>variant>=1 && variant<=3,
            EventKind.Incursion=>variant==1 || variant==2,
            EventKind.Plague or EventKind.RedMoon=>variant==0,
            _=>false
        };
        internal void EndTrial()
        {
            if(!InTrial)return;
            var saved=suspended;
            var view=saved.view;
            SetWorld(saved.world);
            suspended=null;trialEntry=null;trialRaid=null;
            Saves=saved.archive;autoTimer=saved.autoTimer;
            Select(view.selected);follow=view.following;followHeir=saved.followHeir;
            if(view.watchingPursuit)watchChase=World.Party(Get(follow));
            Camera.focus=P(view.x,view.y,view.z);Camera.height=view.zoom;
            if(view.overview)Camera.ShowMap();
            clock.Reset(view.fraction);clock.Rate=view.speed;lastRate=saved.resume;
            noticeTown=saved.source;notice=saved.notice;notifyTime=saved.time;specialNews=saved.special;
            foreach(var entry in saved.alerts)alerts.Enqueue(entry);
            Message("元の世界に戻りました");
        }
        void CentreOnEvent(Entry e)
        {
            if(e==null)return;
            if((e.happening==EventKind.Legend || e.happening==EventKind.Plague ||
                e.happening==EventKind.Incursion) && Get(e.who)?.Alive==true)
            {
                Camera.height=e.happening==EventKind.Legend?(Get(e.who).Infant?3.65f:4.65f):
                    e.happening==EventKind.Plague?5.45f:7.6f;
                Focus(e.who,true);return;
            }
            follow=-1;Select(-1);Close();
            if(e.happening==EventKind.RedMoon){ViewCourt(3);return;}
            MoveCamera(P(e.place,1.18f));
            Camera.height=e.happening==EventKind.Quake || e.happening==EventKind.Storm?13.4f:8.6f;
        }

        string TrialReport()
        {
            var s=World.Events;
            var actor=Get(trialEntry.who);
            bool ended=s.active==EventKind.None;
            if(s.count>1)return "年表からその後をたどれます";
            switch(trialEntry.happening)
            {
                case EventKind.Quake:case EventKind.Storm:
                    if(!s.struck)return World.Magnitudes[s.grade]+"　住人が避難中";
                    return (World.Data.abandoned?"壊滅　":ended?"収束　":World.Magnitudes[s.grade]+"　")+
                        $"被災{s.damage}棟　死者{s.casualties}人";
                case EventKind.Incursion:
                    string target=trialRaid.targetFort?"黒曜城":"リュネ城";
                    return trialRaid.stage switch{
                        Journey.Lost=>target+"の守備隊が撃退",
                        Journey.Engage=>target+"の守備隊と交戦中",
                        Journey.Returning or Journey.Complete=>(trialRaid.stage==Journey.Complete?"帰国":"撤退中")+
                            $"　兵糧{trialRaid.seizedFood}食・{trialRaid.seizedGold}G",
                        _=>target+"の備蓄を狙い進軍中"
                    };
                case EventKind.Legend:
                    if(actor==null || !actor.Alive)return "勇者の足跡は年表へ";
                    if(actor.Child)return actor.name+"　成人すると覚醒";
                    var party=World.Party(actor);
                    if(party?.mission==Mission.Castle)return $"魔王討伐へ　{party.roster.Count}人の旅";
                    return actor.name+"　"+actor.JobName+" Lv."+actor.Level;
                case EventKind.Plague:return $"発症{s.patients}人　看病{s.cared}人　回復{s.cured}人";
                default:return ended?"夜明けとともに魔力が戻った":"夜明けまで魔族の魔力が2倍";
            }
        }
        void TrialBar()
        {
            if(!InTrial || MenuVisible || panel)return;
            bool wide=W>=656;
            float w=Math.Min(wide?648:490,W-30),x=(W-w)*.5f,y=H-70;
            Rect(x,y+3,w,57,Night,12,.3f);Rect(x,y,w,57,Ink,12,.98f);
            if(wide)
            {
                var k=trialEntry.happening;
                EventSeal(k,x+33,y+28,20);
                Text("試遊中　／　"+World.EventNames[(int)k],x+63,y+6,211,21,13,EventTint(k),0,1);
                Text(TrialReport(),x+63,y+26,211,24,13,Paper);
            }
            else Text("試遊中",x+12,y+7,64,43,14,Gold,1,1);
            float start=wide?277:77,b=(w-start-10)/3;
            Tag("現地を見る",x+start,y+10,b-6,37,Button.EventCentre,0,false,14);
            Tag("別の異変",x+start+b,y+10,b-6,37,Button.Trials,0,false,14);
            Tag("元の世界へ",x+start+2*b,y+10,b,37,Button.LeaveTrial,0,true,14);
        }
        static readonly string[] ScenesOfChange={"","広場への避難と建物の再建","暴風雨と滞る荷運び",
            "ノルド公国軍の襲撃と迎撃","家族や神父が薬草を届ける","星の印と魔王討伐への旅","夜明けまで魔族の魔力が倍に"};
        void TrialPicker()
        {
            Sheet("世界の異変を試す","別の世界で体験します。元の世界の時間は止まり、セーブは変わりません。",870,618,Mark.Diamond);
            int columns=pageW>=755?3:2,rows=6/columns;
            float gap=12,w=(pageW-48-gap*(columns-1))/columns;
            float height=(pageH-177-gap*(rows-1))/rows;
            for(int i=1;i<=6;i++)
            {
                EventKind k=(EventKind)i;
                float x=pageX+24+(i-1)%columns*(w+gap),y=pageY+105+(i-1)/columns*(height+gap);
                int tint=EventTint(k);
                Rect(x,y,w,height,Night,11,.95f);
                Rect(x+13,y+11,3,17,tint,1.5f);
                Text("0"+i,x+21,y+8,40,22,12,tint,0,1);
                bool small=height<161;
                if(small)
                {
                    EventSeal(k,x+33,y+height*.4f,19);
                    Text(World.EventNames[i],x+63,y+height*.39f-18,w-66,34,17,Paper,0,1);
                }
                else
                {
                    EventSeal(k,x+w*.5f,y+height*.245f,Math.Min(35,height*.17f));
                    Text(World.EventNames[i],x+6,y+height*.445f,w-12,26,18,Paper,1,1);
                    Text(ScenesOfChange[i],x+3,y+height*.59f,w-6,21,13,Pale,1);
                }
                void Option(int v,string label,int column,int n)
                {
                    float step=(w-19)/n;
                    bool current=trialEntry?.happening==k && trialOption==v;
                    Tag(label,x+12+column*step,y+height-(small?40:50),step-5,small?31:37,Button.TryEvent,i*10+v,current,13);
                }
                switch(k)
                {
                    case EventKind.Quake:case EventKind.Storm:
                        Option(1,"小規模",0,3);Option(2,"中規模",1,3);Option(3,"大災害",2,3);break;
                    case EventKind.Incursion:
                        Option(1,"王城へ",0,2);Option(2,"魔王城へ",1,2);break;
                    case EventKind.Legend:
                        Option(1,"誕生",0,3);Option(2,"若者",1,3);Option(3,"功績",2,3);break;
                    case EventKind.Plague:Option(0,"発症を見守る",0,1);break;
                    default:Option(0,"月の出を見る",0,1);break;
                }
            }
            float foot=pageY+pageH-58;
            Text(InTrial?"試遊中　同じ場面もやり直せます。":"通常の物語でも、世界全体で平均年1回起こります。",pageX+26,foot,pageW-255,38,13,Mint);
            Tag(InTrial?"元の世界に戻る":"閉じる",pageX+pageW-206,foot,181,39,InTrial?Button.LeaveTrial:Button.Close,0,true);
        }
    }
}
