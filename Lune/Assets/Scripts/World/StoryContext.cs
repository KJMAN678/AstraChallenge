using System;
using System.Text;

namespace Lune
{
    public sealed partial class Person
    {
        public bool RecallsRescue()=>memories.Exists(item=>item.kind==MemoryKind.Rescued);
    }
    public sealed partial class World
    {
        string ContextFor(TurningPoint t)
        {
            var p=PersonAt(t.who);var other=PersonAt(t.subject);
            var context=new StringBuilder(400);
            context.Append("この人物として決める。").Append(p.name).Append("、").Append(p.age).Append("歳。")
                .Append(Terms.Peoples[(int)p.species]).Append("の").Append(p.JobName).Append("。性格は")
                .Append(p.Traits).Append("。現在の夢は「").Append(Terms.Goals[(int)p.dream]).Append("」。");
            if(p.army)context.Append(p==Ruler?"魔王として城を治めている。":"魔王軍で仲間と暮らしている。");
            else if(p.spouse>=0 && PersonAt(p.spouse).Alive)context.Append("配偶者は").Append(PersonAt(p.spouse).name).Append("。");
            context.Append(t.occasion switch{
                Fact.Birth=>"子どもが生まれた。",
                Fact.Revive=>"命を救われて教会に戻った。",
                Fact.Return=>"冒険から皆と無事に帰った。",
                Fact.Change=>"これからどの職業の訓練を受けるか考えている。",
                _=>"ふと、これからの生き方に思いを巡らせた。"});
            if(other!=null)context.Append("そばにいるのは").Append(other.name).Append("。");
            int found=0;
            for(int i=p.memories.Count-1;i>=0&&found<3;i--)
            {
                var m=p.memories[i];var who=PersonAt(m.who);
                if(who==null)continue;
                string memory=m.kind switch{
                    MemoryKind.Rescued=>"に命を救われた",MemoryKind.Helped=>"を助けた",
                    MemoryKind.Joined=>"と旅をした",MemoryKind.Farewell=>"と別れた",
                    MemoryKind.Companion=>"と相棒になった",MemoryKind.Invaded=>"に町を襲われた",
                    MemoryKind.Married=>"と結婚した",MemoryKind.Duel=>"と王位を争った",_=>null};
                if(memory==null)continue;
                found++;context.Append(who.name).Append(memory).Append("。");
            }
            context.Append(t.career?"選べる職業":"これからの夢の候補");
            for(int i=0;i<t.options.Length;i++)
                context.Append("　").Append(i).Append("＝").Append((t.career?Terms.Jobs:Terms.Goals)[t.options[i]]);
            context.Append("。出力のturnは").Append(t.id).Append("。optionは候補の番号。");
            return context.ToString();
        }
    }
}
