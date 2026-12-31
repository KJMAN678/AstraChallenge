using System;
using System.Collections.Generic;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        void Court()
        {
            var h=World.Data.army;
            var king=World.Ruler;
            var rank=World.Candidates(-1);
            int number=0;
            foreach(var resident in World.Living)if(resident.army)number++;
            var duel=h.duel>=0?World.Data.encounters[h.duel]:null;
            string coronation=duel!=null?Get(duel.left[0]).name+" と "+Get(duel.right[0]).name+" が決闘中":
                h.contenders.Count>0?"次の決闘を準備中":"玉座は空いています";
            Sheet("黒曜城の魔王軍",$"所属 {number}　　備蓄 {h.supplies}　　遠征 {h.attacks}回　　魔王交代 {h.crowns}回",806,651,Mark.Diamond,true);
            float x=pageX+26,y=pageY+106,w=pageW-52;
            Rect(x,y,w,76,Jade,8);
            Text(king==null?"王位のゆくえ":"魔王　"+king.name,x+19,y+6,w-174,33,18,Gold,0,1);
            Text(king==null?coronation:king.JobName+"　／　"+king.Traits,x+19,y+39,w-156,26,14,Paper);
            if(king!=null)Tag("追いかける",x+w-136,y+17,119,42,Button.Find,king.id,true);
            else Tag("決闘場を見る",x+w-136,y+17,119,42,Button.OpenDuel,0,true);
            y+=91;
            Text(king==null?"王位を争う候補":"現王に続く実力者",x,y,267,25,15,Paper,0,1);
            Text("総合戦闘力の上位4名が決闘へ",x+299,y,w-300,25,13,Pale,2);y+=33;
            if(king!=null)rank.Remove(king.id);
            else if(h.contenders.Count+h.winners.Count>0)
            {
                rank.RemoveAll(id=>!World.IsContestant(Get(id)));
            }
            float row=(pageY+pageH-173-y)/4;
            for(int i=0;i<Math.Min(4,rank.Count);i++)
            {
                var p=Get(rank[i]);
                bool over=Area(x,y,w-107,row-4,Button.Inspect,p.id);
                Rect(x,y,w-107,row-4,over?Jade:Night,6);
                Text((i+1).ToString("00"),x+13,y,46,row-4,14,Gold,0,1);
                Text(p.name,x+63,y,159,row-4,16,Paper,0,1);
                Text(p.JobName,x+230,y,107,row-4,14,Pale);
                Text(p.act==Intent.Duel?"決闘中":h.winners.Contains(p.id)?"勝ち上がり":p.party>=0?"遠征中":p.deployed?"配属中":
                     p.raisedBy>=0?"相棒":"",x+341,y,99,row-4,13,Mint);
                Text(World.Power(p).ToString(),x+w-217,y,89,row-4,15,Gold,2,1);
                Tag("追跡",x+w-98,y+2,98,row-9,Button.Find,p.id);
                y+=row;
            }
            CouncilNotes(true,x,pageY+pageH-160,w);
            y=pageY+pageH-72;
            float bw=(w-36)/5;
            Tag("黒曜城へ",x,y,bw,43,Button.Visit,3);
            Tag("軍議卓へ",x+bw+9,y,bw,43,Button.Visit,18);
            Tag("決闘場へ",x+(bw+9)*2,y,bw,43,Button.OpenDuel);
            Tag("相棒の世話",x+(bw+9)*3,y,bw,43,Button.Keepers,-1);
            Tag("世界年表",x+w-bw,y,bw,43,Button.Records);
        }
        readonly List<Person> trainers=new List<Person>(),companions=new List<Person>();
        void OpenKeeper(int id)
        {
            var p=Get(id);
            if(!World.IsKeeper(p))p=World.Data.people.Find(World.IsKeeper);
            if(p==null){Message("今はテイマーがいません");Close();return;}
            Select(p.id);Show(Page.Tamer);
        }
        void Keepers()
        {
            var master=SelectedPerson;
            if(!World.IsKeeper(master)){Close();return;}
            trainers.Clear();companions.Clear();
            foreach(var p in World.Living)
            {
                if(World.IsKeeper(p))trainers.Add(p);
                if(p.raisedBy==master.id && p.Alive)companions.Add(p);
            }
            int pointer=trainers.IndexOf(master);
            Sheet("相棒の世話",master.name+"　／　育成 "+master.handling+"　　育てた魔物 "+master.coached+
                "頭　　家計 "+World.Wallet(master).gold+"G",708,528,Mark.Leaf);
            float x=pageX+25,y=pageY+104,w=pageW-50;
            Tag("テイマーを追跡",x,y,148,39,Button.Find,master.id);
            if(trainers.Count>1)
            {
                var next=trainers[(pointer+1)%trainers.Count];
                Tag("次の担当　"+next.name,x+w-199,y,199,39,Button.Keepers,next.id);
            }
            y+=51;
            var nearest=World.NearestWild(master);
            string close=nearest==null?"近くに野生の魔物はいません":"近くにいる魔物　"+nearest.name;
            Text(master.taming<0?close:"魔物を迎えに向かっています",x,y,w*.55f,29,14,Pale);
            Text(master.hatchAt<0?"卵の世話　12G と 備蓄6":$"孵化まで {Math.Max(0,(master.hatchAt-World.Now+19)/20)}秒",
                x+w*.55f,y,w*.45f,29,14,Pale,2);
            y+=34;
            void Method(int i,string label,bool available)
            {
                float width=w/3,at=x+i*width;
                bool ready=master.battle<0 && master.party<0 && master.taming<0 && !World.IsContestant(master);
                if(available && ready)Tag(label,at,y,width-6,41,Button.Befriend,i);
                else{Rect(at,y,width-6,41,Night,7);Text(label,at,y,width-6,41,14,Pale,1);}
            }
            Method(0,"餌で懐かせる",nearest!=null);
            Method(1,"捕まえる",nearest!=null);
            Method(2,"卵を温める",master.hatchAt<0&&World.Data.army.supplies>=6 && World.Wallet(master).gold>=12);
            y+=53;
            Line(x,y,x+w,y,Smoke);y+=11;
            int rows=3;
            float step=(pageY+pageH-87-y)/rows;
            offset=Math.Clamp(offset,0,Math.Max(0,companions.Count-1));
            for(int i=0;i<rows && i+offset<companions.Count;i++)
            {
                var b=companions[i+offset];
                if(Area(x,y,w-285,step-4,Button.Inspect,b.id))Rect(x,y,w-285,step-4,Jade,6);
                string how=b.origin==Approach.Befriend?"懐いた":b.origin==Approach.Capture?"捕獲":"卵から育成";
                Text(b.name,x+9,y,142,step-4,16,Paper,0,1);
                Text(how,x+155,y,99,step-4,14,Pale);
                Text(b==World.Ruler?"魔王":World.IsContestant(b)?"継承候補":b.deployed?"配属中":"同行中",x+266,y,104,step-4,14,Gold);
                Tag("追跡",x+w-255,y+2,84,step-9,Button.Find,b.id);
                if(b!=World.Ruler && b.party<0 && b.battle<0 && !World.IsContestant(b))
                    Tag(b.deployed?"同行に戻す":"部隊に配属",x+w-159,y+2,153,step-9,Button.Assign,b.id);
                y+=step;
            }
            Navigation(companions.Count,rows);
            Tag("魔王軍",x+168,pageY+pageH-60,111,36,Button.Court);
            Tag("飼育場へ",x+290,pageY+pageH-60,124,36,Button.Visit,14);
        }
        void Volunteer()
        {
            var p=SelectedPerson;if(p==null){Close();return;}
            Sheet(p.name+" が魔王軍に志願",p.shop>=0?"入隊すると店を閉め、魔王軍に移ります。":"入隊すると黒曜城に仕え、次の魔王の候補にもなります。",587,187,Mark.Diamond);
            Tag("戻る",pageX+25,pageY+116,172,43,Button.JobMenu,p.id);
            Tag("入隊する",pageX+211,pageY+116,pageW-236,43,Button.JoinArmy,p.id,true);
        }
        void CourtClick(Button button,int id)
        {
            var p=SelectedPerson;
            switch(button)
            {
                case Button.Court:Show(Page.Army);break;
                case Button.OpenDuel:
                    Close();follow=-1;Select(-1);MoveCamera(P(Town.Arena,1.16f));Camera.height=7.85f;break;
                case Button.Keepers:OpenKeeper(id);break;
                case Button.Volunteer:Select(id);Show(Page.Volunteer);break;
                case Button.JoinArmy:
                    bool ok=World.Enlist(p);Close();Message(ok?p.name+" が入隊しました":"今は入隊できません");break;
                case Button.Befriend:
                    if(World.SeekPartner(p,(Approach)id)){Focus(p.id,true);Message(id==2?"卵を温め始めました":"魔物のもとへ向かいます");}
                    else {Close();Message("今は世話を始められません");}
                    break;
                case Button.Assign:
                    var b=Get(id);
                    if(!World.AssignBeast(p,b,!b.deployed))Message("今は配属を変えられません");
                    break;
            }
        }
    }
}
