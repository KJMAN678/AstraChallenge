using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        LocalStories local;
        public bool LocalEnabled=>World.Oracle!=null;
        public void EnableLocal(bool enabled)
        {
            if(enabled && local==null)local=new LocalStories();
            World.UseOracle(enabled?local:null);
        }
        public bool ReflectNow(int id)
        {
            var p=Get(id);
            if(!LocalEnabled || p==null || !p.CanFight || p.manual || p.Infant || p.battle>=0 ||
                World.Data.deliberating.Exists(t=>t.who==p.id))return false;
            int serial=World.Data.serial;
            World.Watched=p.id;
            World.Reconsider(p,Fact.Goal,null);
            if(World.Data.serial<=serial)return false;
            Focus(p.id,true);return true;
        }
        void Intelligence()
        {
            var p=SelectedPerson??World.Hero;bool on=LocalEnabled;
            Sheet("住人の考え方","いつもの生活は、欲求、性格、思い出をもとに住人自身が決めます。",660,484,Mark.Leaf);
            float x=pageX+26,y=pageY+106,w=pageW-52;
            Rect(x,y,w,83,Night,8);
            Text("転機にローカルAIを使う",x+18,y+9,w-180,34,17,Paper,0,1);
            Text("Ollama　／　OpenAI　"+LocalStories.Model,x+18,y+42,w-179,27,14,Pale);
            Tag(on?"オン":"オフ",x+w-138,y+18,119,47,Button.ToggleAI,0,on,16);
            y+=102;
            Text("出産や初めての帰還、蘇生、初職を選ぶときに、今の夢や思い出を振り返ります。",x,y,w,24,14,Paper);
            Text("このMacだけで処理します。返事がないときは通常の判断で進めます。",x,y+29,w,24,14,Paper);
            Text(on?"追跡中・お気に入りの住人を優先します。次の起動時はオフに戻ります。":"起動時はオフです。オンにするには上のボタンを押してください。",x,y+58,w,24,13,Pale);
            y+=99;
            Line(x,y,x+w,y,Smoke);y+=13;
            string last=World.Pending>0?(clock.Rate==0?"一時停止中。再開すると続きを考えます":
                (Get(World.ThinkingAbout)?.name??"住人")+" が考えています　　順番待ち "+Math.Max(0,World.Pending-1)+"人"):
                World.LastResult.Length!=0?World.LastResult:"通常の判断で進めています";
            Text(last,x,y,w,30,15,Gold,0,1);
            string stats=$"今の世界で採用 {World.Accepted}回　　通常の判断 {World.Skipped}回";
            if(World.WaitSeconds>0)stats+=$"　　前回の待ち時間 {World.WaitSeconds:F1}秒";
            Text(stats,x,y+32,w,25,13,Pale);
            y=pageY+pageH-74;
            Tag("閉じる",x,y,161,45,Button.Close);
            if(on && !p.manual && p.CanFight && !p.Infant && p.battle<0&&!World.Data.deliberating.Exists(t=>t.who==p.id))
                Tag(p.name+"が夢を見直す",x+174,y,w-174,45,Button.Reflect,p.id,true);
            else if(on)Text("今は転機を待っています",x+174,y,w-174,45,14,Pale,1);
            else Text("オフのままでも全員の生活は続きます",x+174,y,w-174,45,14,Mint,1);
        }
    }
}
