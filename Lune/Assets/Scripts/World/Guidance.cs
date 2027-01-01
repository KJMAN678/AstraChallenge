using System;

namespace Lune
{
    public enum VisitPurpose { Talk, Near, Care, FirstSword }

    public sealed partial class Person
    {
        public VisitPurpose purpose;
        public long visitUntil;
        public bool namedShop;
        public int orderTarget=-1;
    }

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

        public bool Possessing(Person p)=>p!=null && p.id==Data.controlled && p.Alive;
        public bool Possess(int id,bool keepRoutine=false)
        {
            var p=PersonAt(id);
            if(p==null || !p.CanFight)return false;
            if(!Possessing(p))
            {
                Release();
                Data.controlled=id;
                Data.guided=keepRoutine;
            }
            if(keepRoutine || p.manual)return true;
            TakeControl(p);
            if(p.battle<0)SetAct(p,Intent.Manual,0);
            return true;
        }
        // Only accepted commands interrupt the current task. A camera move or
        // opening a menu never dismisses a customer, a soldier or a council.
        void TakeControl(Person p)
        {
            if(p.manual)return;
            p.nursing=0;ClearPost(p);p.gathering=-1;p.togetherUntil=0;
            p.manual=true;p.revision++;
        }
        void FinishDirection(Person p)
        {
            if(!Data.guided || !p.manual || p.id!=Data.controlled || p.battle>=0)return;
            p.manual=false;
            NoLongerBusy(p);
            SetAct(p,Intent.Rest,1.6f);
        }
        public void Release()
        {
            var p=PersonAt(Data.controlled);
            Data.controlled=-1;Data.guided=false;
            if(p==null)return;
            p.order=Order.Auto;p.orderTarget=-1;
            if(!p.manual)return;
            p.manual=false;p.visit=-1;p.namedShop=false;
            if(p.battle>=0 || p.act==Intent.Dead || p.act==Intent.Fallen)return;
            NoLongerBusy(p);p.training=false;
            if(p.party>=0){MoveParty(Party(p));return;}
            if(Data.living)SetAct(p,Intent.Rest,.45f);
            else if(p==Seller && !Data.atTrail)Go(p,Intent.Return,Town.Vendor,"店を開けよう。");
            else if(Data.groupLeft && !Data.atTrail && (p==Hero || p==Mage))
                ToBridge(p);
            else if(!Data.groupLeft && p==Mage && p.pos.Distance(Town.Seat)<.12f)SetAct(p,Intent.Read,3);
            else SetAct(p,Intent.Rest,.45f);
        }
        public bool CanDirect(Person p)=>Possessing(p) && p.CanFight && p.battle<0 &&
            (!Data.guided || p.party<0 && p.rescuing<0);

        public bool Direct(Spot goal,int who=-1,VisitPurpose purpose=VisitPurpose.Talk)
        {
            Person p=PersonAt(Data.controlled),other=PersonAt(who);
            if(!CanDirect(p))return false;
            if(who>=0)
            {
                if(!MayVisit(p,other,purpose))return false;
                goal=MeetingSpot(p,other);
            }
            goal=Town.Nearest(goal,1.8f,PassableSites);
            if(!Town.Walkable(goal,PassableSites))return false;
            TakeControl(p);NoLongerBusy(p);
            p.visit=who;p.purpose=purpose;
            // Someone en route to work can move again before we get there.
            // Follow on foot for a limited time, never across a battle or a departure.
            p.visitUntil=Now+Hz*120;
            if(Go(p,Intent.Manual,goal))return true;
            p.visit=-1;FinishDirection(p);return false;
        }
        public bool MayVisit(Person p,Person other,VisitPurpose purpose)
        {
            if(!CanDirect(p) || other==null || other==p || !other.CanFight || other.battle>=0)return false;
            switch(purpose)
            {
                case VisitPurpose.Near:return true;
                case VisitPurpose.Talk:return other.act!=Intent.Sleep && other.act!=Intent.Camp;
                case VisitPurpose.Care:return other.Sick && p.Adult && !p.IsCreature && !p.Sick &&
                    (!other.tended || !other.herb && p.remedies>0);
                case VisitPurpose.FirstSword:return !Data.living && p==Hero && other==Seller && Open &&
                    !p.hasSword && Data.shop.swords>0 && Wallet(p).gold>=Data.shop.price;
                default:return false;
            }
        }
        Spot MeetingSpot(Person p,Person other)
        {
            if(other==Seller && Open)return Town.Customer;
            var direction=(p.pos-other.pos).Unit;
            if(direction.Length<.1f)direction=new Spot(0,-1);
            return other.pos+direction*.94f;
        }
        void ArriveManual(Person p)
        {
            if(p.visit<0)return;
            var target=PersonAt(p.visit);
            if(!MayVisit(p,target,p.purpose)){p.visit=-1;p.Think("今は難しそうだ。",Now);return;}
            if(p.pos.Distance(target.pos)>2.1f)
            {
                var step=Town.Nearest(MeetingSpot(p,target),1.8f,PassableSites);
                if(Now<p.visitUntil && p.pos.Distance(step)>.2f && Go(p,Intent.Manual,step))return;
                p.visit=-1;p.Think("また今度にしよう。",Now);return;
            }
            p.visit=-1;p.Face(target.pos);
            if(p.purpose==VisitPurpose.Near)return;
            if(p.purpose==VisitPurpose.Care){GiveCare(p,target);return;}
            if(p.purpose==VisitPurpose.FirstSword)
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
            if(target.Reached && !target.onDuty && !target.manual)target.FaceFromStop(p.Stop);
            Discuss(p,target,SmallTalk(p,target),5*Hz);
            Note(Fact.Word,p,$"{p.name}と{target.name}が言葉を交わした。",target);
        }
    }
}
