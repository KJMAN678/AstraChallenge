using System;

namespace Lune
{
    public sealed partial class World
    {
        public Person PersonAt(int id)=>id<0 || id>=Data.people.Count?null:Data.people[id];
        public bool CanDream(Person p,Dream goal)
        {
            if(p==null || !p.Alive || (uint)goal>=(uint)Terms.Goals.Length)return false;
            if(p.species==Species.Wildlife)return goal==Dream.Friends||goal==Dream.Roam||goal==Dream.Family;
            if(p.species==Species.Monster)return goal==Dream.Ruler||goal==Dream.Protect||goal==Dream.Friends||goal==Dream.Roam;
            if(goal==Dream.DefeatKing)return IsRealm && !p.army && (p.job==Profession.Warrior || p.job==Profession.Priest || p.job==Profession.Mage || p.job==Profession.Hero);
            if(goal==Dream.Ruler)return p.army||p.species==Species.Demon||p.job==Profession.Tamer;
            if(goal==Dream.Read)return p.job==Profession.Mage||p.job==Profession.Priest;
            return goal!=Dream.Roam;
        }
        public bool GiveDream(int id,Dream goal)
        {
            var p=PersonAt(id);
            if(!CanDream(p,goal) || goal==p.dream)return false;
            p.dream=goal;p.priorDream=0;p.revision++;
            p.Think(goal switch{
                Dream.Adventure=>"あの橋の先へ行ってみたい。",
                Dream.Trade=>"いつか、行列のできる店に。",
                Dream.Read=>"あの古い文字を解き明かしたい。",
                Dream.Mastery=>"もっと腕を磨こう。",
                Dream.Family=>"みんなの笑顔が見たい。",
                Dream.Friends=>"気の合う仲間に会いたいな。",
                Dream.Ruler=>"次の王は、私だ。",
                Dream.DefeatKing=>"黒曜城の王に挑むんだ。",
                Dream.Roam=>"森の奥には何があるんだろう。",
                _=>"この町を守りたい。"},Now);
            Note(Fact.Goal,p,$"{p.name}は「{Terms.Goals[(int)goal]}」を新しい夢にした。");
            if(p==Hero && !Data.living && !Data.groupLeft && !p.manual && p.partner<0)
                SetAct(p,Intent.Rest,1.35f);
            return true;
        }

        public bool Possess(int id)
        {
            Person p=PersonAt(id);
            if(p==null || p.act==Intent.Fallen || !p.Alive)return false;
            if(p.manual)return true;
            Release();
            p.nursing=0;
            ClearPost(p);p.gathering=-1;p.togetherUntil=0;
            Data.controlled=id;p.manual=true;p.revision++;
            if(p.battle<0)SetAct(p,Intent.Manual,0);
            return true;
        }
        public void Release()
        {
            var p=PersonAt(Data.controlled);
            Data.controlled=-1;
            if(p==null)return;
            p.manual=false;p.order=Order.Auto;
            if(p.battle>=0 || p.act==Intent.Dead || p.act==Intent.Fallen)return;
            if(p.party>=0){MoveParty(Party(p));return;}
            if(Data.living)SetAct(p,Intent.Rest,.45f);
            else if(p==Seller && !Data.atTrail)Go(p,Intent.Return,Town.Vendor,"店を開けよう。");
            else if(Data.groupLeft && !Data.atTrail && (p==Hero || p==Mage))
                Go(p,Intent.Depart,p==Hero?Town.Exit:Town.Exit+new Spot(-.77f,-.55f));
            else if(!Data.groupLeft && p==Mage && p.pos.Distance(Town.Seat)<.12f)SetAct(p,Intent.Read,3);
            else SetAct(p,Intent.Rest,.45f);
        }
        public bool Direct(Spot goal,int who=-1)
        {
            Person p=PersonAt(Data.controlled), other=PersonAt(who);
            if(p==null || !p.manual || p.battle>=0 || p.act==Intent.Dead || p.act==Intent.Fallen)return false;
            if(other!=null && other!=p)
                goal=other==Seller && Open?Town.Customer:other.pos+(p.pos-other.pos).Unit*.94f;
            goal=Town.Nearest(goal,1.8f,PassableSites);
            if(!Town.Walkable(goal,PassableSites))return false;
            p.visit=who;
            return Go(p,Intent.Manual,goal);
        }
        void ArriveManual(Person p)
        {
            if(p.visit<0)return;
            var target=PersonAt(p.visit);
            p.visit=-1;
            if(target==null||p.pos.Distance(target.pos)>2.1f)return;
            p.Face(target.pos);
            if(target.Sick && p.Adult && !p.IsCreature && !p.Sick && (!target.tended || !target.herb && p.remedies>0))
            {GiveCare(p,target);return;}
            if(target==Seller && Open && p.job==Profession.Warrior && !p.hasSword)
            {
                Discuss(p,target,Topic.Sword,4*Hz,Topic.Coins);
                if(Purchase(p))
                {
                    p.equipped=true;p.Think("手に馴染むな。",Now);
                    Note(Fact.Gear,p,$"{p.name}が鉄の剣を装備した。");
                }
                else p.Think(Data.shop.swords==0?"売り切れか。":"お金が足りないな。",Now);
                return;
            }
            p.Think($"{target.name}、元気にしてた？",Now);
            target.Think("会えてよかった。",Now);
            Discuss(p,target,SmallTalk(p,target),5*Hz);
            Note(Fact.Word,p,$"{p.name}と{target.name}が言葉を交わした。",target);
        }
    }
}
