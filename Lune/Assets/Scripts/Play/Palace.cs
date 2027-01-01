using System;
using System.Collections.Generic;
using Lune.Art;
using static Lune.Art.Draw;
using Realm=Lune.World;
using V=System.Numerics.Vector3;

namespace Lune.Play
{
    public sealed partial class Game
    {
        string AttackSwitch(bool dark,float x,float y,string subtitle)
        {
            bool enabled=World.AutoAttack(dark);
            bool hover=Area(x,y,172,37,Button.AutoAttack,dark?1:0);
            Rect(x,y,172,37,hover?Smoke:Night,9);
            Text(enabled?"自動攻撃  ON":"自動攻撃  OFF",x+7,y,110,37,14,enabled?Gold:Paper,1,1);
            Rect(x+119,y+8,43,21,enabled?Gold:Faint,11);
            Dot(x+(enabled?151:130),y+18.5f,7.8f,enabled?Night:Paper);
            if(World.TrucePending)
            {
                var chase=World.Data.companies.Find(c=>c.Pursuing);
                if(chase!=null && page!=Page.Strategy)
                    Tag(chase.stage==Journey.Engage?"交戦を見る":"追撃を見る",x-109,y,100,37,Button.WatchChase,chase.leader,false,13);
                bool responder=World.AutoAttack(true);
                string side=responder?"魔王軍":"リュネ王国";
                long seconds=(World.Court.nextTruce-World.Now+Realm.Hz-1)/Realm.Hz;
                string paused=page==Page.Strategy || clock.Rate==0?"　（一時停止中）":"";
                return $"{side}が停戦を保留　　次の判定まで {seconds}秒　　受け入れの見込み {World.TruceChance(responder)}％{paused}";
            }
            if(!hover)return subtitle;
            if(enabled)return (World.AutoAttack(!dark)?"相手に停戦を求めます。":"自動攻撃を停止します。")+
                "手動で出撃した部隊も、進軍中なら撤退、交戦中なら決着後に帰還します。";
            return "クリックで自動攻撃を許可します。出撃は軍議で判断します。守備と手動命令は常に有効です。";
        }
        // Fit both formations in the fixed oblique projection. Zooming by
        // hand returns control to the player without losing the leader.
        V FramePursuit(V centre,float blend)
        {
            var column=World.Party(Get(watchChase.pursuit-1));
            if(column==null || !watchChase.Pursuing || follow!=watchChase.leader)
            {watchChase=null;return centre;}
            float left=0,right=0,top=0,bottom=0;
            void Include(Company c)
            {
                foreach(int id in c.roster)
                {
                    var p=Get(id);
                    if(!p.Alive)continue;
                    var point=Aim(p)-centre;
                    float x=V.Dot(point,Lens.Right),y=V.Dot(point,Lens.Up);
                    left=Math.Min(left,x);right=Math.Max(right,x);
                    bottom=Math.Min(bottom,y);top=Math.Max(top,y);
                }
            }
            Include(watchChase);Include(column);
            float required=Math.Max((right-left+5)*H/W,top-bottom+4.5f);
            Camera.height+=(Math.Clamp(required,6.4f,25)-Camera.height)*blend;
            Camera.width=Camera.height*W/H;
            return centre+Lens.Right*((left+right)/2)+Lens.Up*((top+bottom)/2);
        }
        void ViewCourt(int which)
        {
            var area=which==1 || which==16?CastlePlan.Royal:CastlePlan.Black;
            follow=-1;
            if(RoofsVisible)
            {
                // Frame the facade on arrival. Zooming and toggling the roof
                // afterwards never recenter the camera or change its distance.
                Camera.focus=P(area.centre,4.32f);
                Camera.height=area.dark?24.65f:22.69f;
                Message("O キーで屋根を隠すと、城内を見られます");
                return;
            }
            if(which==17)
            {
                Camera.focus=P(CastlePlan.Nest+new Spot(.50f,.82f),.82f);
                Camera.height=4.21f;
            }
            else if(which==16 || which==18)
            {
                Camera.focus=P(area.table+new Spot(-.04f,.22f),1.02f);Camera.height=3.86f;
            }
            else
            {
                Camera.focus=P(area.centre,1.08f);Camera.height=area.dark?16.97f:15.62f;
            }
        }
        void CouncilNotes(bool dark,float x,float y,float width)
        {
            var b=World.Council(dark);
            string verdict=b.Active?"軍議中":b.decision==""?"次の軍議を待っています":"前回の軍議　"+b.decision;
            Text($"{verdict}　　兵糧 {World.ArmyStores(dark)}食　救護 {World.ReliefStores(dark)}食",x,y,width,24,15,Gold,0,1);
            string subject=dark?"魔王":"国王";
            string hint=World.Data.controlled==(dark?World.Data.army.ruler:World.Court.king) && World.Data.controlled>=0?
                "「軍議卓へ」を押し、地図の載った卓をクリックすると部隊を指揮できます。":
                subject+"を右クリックして憑依し、軍議卓をクリックすると部隊を指揮できます。";
            if(RoofsVisible)hint="O キーで屋根を隠すと、"+subject+"への憑依や軍議卓の操作ができます。";
            if(dark && World.Ruler==null)hint="魔王の座を争う決闘が終わると、新しい魔王に憑依できます。";
            if(!dark && World.Interregnum)hint=World.Regency?"蘇生の期限までは代行者が政務を担います。":
                "成人した継承候補が現れるまで、合議で守備と食料の配分を決めます。";
            if(!dark && World.Destroyed((int)Place.Castle))hint="王城の復興後に軍議を再開できます。";
            if(World.TrucePending)hint=World.AutoAttack(dark)?"自動攻撃をOFFにすると停戦を受け入れ、追撃部隊に帰還を命じます。":
                "自動攻撃をONに戻すと、停戦の申し入れを取り下げます。";
            Text(b.Active && b.report!=""?b.report:b.reason!=""?b.reason:dark?"子どもや負傷者への配給で、体力や空腹が回復します。":
                "指揮と戦功は兵士の支持に、救助と復興は町の支持につながります。",x,y+25,width,24,14,Pale);
            Text(hint,x,y+51,width,24,13,Mint);
        }
        void RoyalHouse()
        {
            if(!World.IsRealm){Close();return;}
            var c=World.Court;var ruler=World.King;var family=World.Successors();
            var commander=World.Captain;
            var leader=ruler??World.Regent();
            string status=ruler!=null?$"第{c.sovereigns}代国王　{ruler.name}　{ruler.age}歳":
                World.Regency?$"代理統治中　{Get(c.king).name}の蘇生を待っています":"空位　"+World.JointRule;
            string familyName=ruler!=null && Get(ruler.spouse)?.Alive==true?"王配　"+Get(ruler.spouse).name:
                World.Interregnum?"代表　"+(leader?.name??"不在"):"配偶者なし";
            Sheet("リュネ王家","成人した子孫から、兵士と町の支持を半分ずつ合わせて次の国王を選びます。",826,643,Mark.Diamond,false);
            float x=pageX+25,y=pageY+106,w=pageW-50;
            Rect(x,y,w,73,Jade,9);
            Text(status,x+16,y+5,w-158,32,18,Gold,0,1);
            string end=World.Regency?"　　期限　"+Terms.Stamp(Get(c.king).diedAt+Realm.RevivalLimit):"";
            Text(familyName+"　　近衛隊長　"+(commander?.name??"不在")+end,x+16,y+37,w-168,28,14,Paper);
            if(leader!=null)Tag("追いかける",x+w-128,y+15,112,42,Button.Find,leader.id,true);
            y+=87;
            Text("継承候補",x+13,y,w*.3f,28,15,Paper,0,1);
            Text("兵士の支持",x+w*.35f,y,w*.17f,28,13,Pale);
            Text("町の支持",x+w*.57f,y,w*.16f,28,13,Pale);
            Text("総合",x+w*.80f,y,56,28,13,Pale);
            if(offset>=family.Count)offset=Math.Max(0,family.Count-1);
            float row=(pageH-404)/4;
            y+=32;
            if(family.Count==0)Text("現在、王位を継げる子孫はいません。",x+12,y,w-24,38,14,Pale);
            void Gauge(float lx,float val,int colour)
            {
                float lw=w*.11f;
                Rect(lx,y+row*.5f-4,lw,6,Smoke,3);
                if(val>.1f)Rect(lx,y+row*.5f-4,lw*val/100,6,colour,3);
                Text(val.ToString("0"),lx+lw+7,y,42,row-4,15,colour,0,1);
            }
            for(int i=0;i<4 && i+offset<family.Count;i++)
            {
                var p=family[i+offset];var rank=World.Confidence(p);
                bool over=Area(x,y,w,row-5,Button.Inspect,p.id);
                Rect(x,y,w,row-5,over?Smoke:Night,7);
                Text(p.name,x+13,y,w*.17f,row-4,15,Paper,0,1);
                string age=p.age+"歳"+(p.Adult?"":" 未成年")+(p.Adopted?" 養子":"");
                Text(age,x+w*.19f,y,w*.16f,row-4,13,p.Adult?Gold:Pale);
                Gauge(x+w*.35f,rank.guard,Gold);Gauge(x+w*.57f,rank.town,Mint);
                Text(rank.Total.ToString("0.0"),x+w*.8f,y,48,row-4,16,Paper,0,1);
                Tag("追跡",x+w-70,y+4,64,row-13,Button.Find,p.id,false,13);y+=row;
            }
            y=pageY+pageH-169;
            CouncilNotes(false,x,y,w-(family.Count>4?132:0));
            if(offset>0)Tag("前へ",x+w-127,y,59,33,Button.MoreRoyals,-4);
            if(offset+4<family.Count)Tag("次へ",x+w-59,y,59,33,Button.MoreRoyals,4);
            y=pageY+pageH-74;
            Tag("リュネ城へ",x,y,135,43,Button.Visit,1);
            Tag("軍議卓へ",x+146,y,121,43,Button.Visit,16);
            if(World.Regency)Tag("蘇生の状況",x+278,y,122,43,Button.Chapel,c.king);
            else if(ruler!=null || family.Count>0)Tag("家系図",x+278,y,122,43,Button.Family,ruler?.id??family[0].id);
            Tag("世界年表",x+w-130,y,130,43,Button.Records);
        }
    }
}
