using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        static string Balance(World world,Person patient)
        {
            int need=world.MissingFee(patient);
            return need>0?$"あと{need}G":world.OnCall()==null?"神父を待っています":"蘇生の準備中";
        }
        string RescuePlace(Person p)
        {
            var helper=Get(p.carrier);
            return World.RecoveryOf(p) switch
            {
                RevivalStage.Age=>"寿命を迎えました",
                RevivalStage.Outside=>"戦没　ギルドの救助対象外",
                RevivalStage.Expired=>"戦没　蘇生期限を過ぎました",
                RevivalStage.Awaiting=>"ギルドの救助待ち",
                RevivalStage.Search=>helper?.name+"が捜索中",
                RevivalStage.Transport=>helper?.name+"が教会に搬送中",
                RevivalStage.Church=>"教会　"+Balance(World,p),
                _=>""
            };
        }
        string TimeLeft(Person p)
        {
            long end=p.diedAt+World.RevivalLimit;
            long minutes=(Math.Max(0,end-World.Now)*1440+World.DayTicks-1)/World.DayTicks;
            string left=minutes>=1440?$"{minutes/1440}日{minutes%1440/60}時間":
                minutes>=60?$"{minutes/60}時間{minutes%60}分":minutes==0?"1分未満":$"{minutes}分";
            return "期限　"+Terms.Stamp(end)+"　残り"+left;
        }
        void Memorial(Person p,float x,float y,float width)
        {
            bool pending=World.RescuePending(p);
            Text(RescuePlace(p),x,y,width,28,15,Gold,0,1);
            Text(pending?TimeLeft(p):"没日　"+Terms.Stamp(p.diedAt),x,y+29,width,26,13,Pale);
        }
        void ChapelPage()
        {
            var patient=SelectedPerson;
            if(patient==null){Close();return;}
            if(!World.RescuePending(patient)){Show(Page.Person);Register(true);return;}
            var helper=Get(World.Data.controlled);
            var priest=World.OnCall();
            var purse=World.Wallet(patient);
            int fee=World.MissingFee(patient);
            Sheet(patient.name+" の救助",TimeLeft(patient),593,454,Mark.Leaf);
            float x=pageX+26,y=pageY+102,w=pageW-52;
            void LineItem(string title,string content,int color)
            {
                Text(title,x+3,y,122,32,14,Pale);
                Text(content,x+122,y,w-127,32,15,color,0,1);
                y+=34;
            }
            LineItem("状況",RescuePlace(patient),Gold);
            LineItem("蘇生の費用",Settings.Resuscitation+"G　／　家計 "+purse.gold+"G　／　不足 "+fee+"G",Paper);
            LineItem("教会",World.Destroyed((int)Place.Church)?"再建待ち":priest==null?"神父は不在":priest.name+" が対応できます",priest==null?Pale:Mint);
            LineItem("憑依中",helper==null?"なし":helper.name+"　家計 "+World.Wallet(helper).gold+"G",Paper);
            y+=9;
            Rect(x,y,w,57,Night,7);
            string hint="搬送先は町の教会です。到着後に神父が蘇生を試みます。";
            bool move=false,pay=false;
            if(patient.inChapel)
            {
                if(fee==0)hint="家族の資金で支払えます。神父が蘇生するのを待ちましょう。";
                else if(!World.MaySupport(patient,helper))hint="別の世帯の大人に憑依すると、教会で不足分を出せます。";
                else if(World.Wallet(helper).gold<fee)hint=helper.name+"の家計からは、まだ不足分を払えません。";
                else if(helper.pos.Distance(Town.At(Place.Church))>1.83f)
                {
                    bool moving=helper.moving && helper.target.Distance(Town.At(Place.Church))<1;
                    hint=moving?helper.name+"が教会に向かっています。到着後に金額を確認できます。":"教会まで歩きます。移動だけでは支払いは発生しません。";
                    move=!moving;
                }
                else if(priest==null)hint="神父が教会にいるときに援助できます。";
                else
                {
                    hint=$"蘇生と同時に{helper.name}の家計から{fee}Gを支払います。返済はありません。";
                    pay=true;
                }
            }
            Text(hint,x+11,y+3,w-22,51,14,Paper,1);
            y+=72;
            if(move)Tag("教会に向かう",x,y,w,41,Button.WalkToChapel,helper.id,true);
            if(pay)Tag(fee+"Gを負担して蘇生",x,y,w,41,Button.Support,fee,true);
            y=pageY+pageH-66;
            Tag("人生記録",x,y,w*.5f-5,40,Button.Inspect,patient.id);
            Tag("現地を見る",x+w*.5f+5,y,w*.5f-5,40,Button.Find,patient.id);
        }
    }
}
