using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        public static int Allowance(int balance,int reserve,int desired=int.MaxValue)
            =>Math.Max(0,Math.Min(desired,balance-Math.Max(0,reserve)));

        public int Reserve(Purse family,int moving=-1)
        {
            int mouths=0;
            foreach(var other in active)if(other.Alive && other.id!=moving && other.family==family.id)mouths++;
            return mouths*Settings.Prices[(int)TradeGood.Groceries]*3*Settings.StapleReserve+
                (mouths==0?0:family.housing==Housing.Lodging?Settings.Lodging*3:family.housing==Housing.Rent?Settings.DailyRent*3:0);
        }

        public Purse SplitHousehold(Person member,int reserve,int desired=int.MaxValue)
        {
            if(!member.Adult || member.IsCreature ||!member.Alive)return null;
            Purse former=Wallet(member);
            int gift=Allowance(former.gold,reserve,desired);
            if(!former.Debit(gift))return null;
            Purse own=new Purse{id=Data.purses.Count,house=0,housing=Housing.Lodging};
            Data.purses.Add(own);own.Credit(gift);
            member.family=own.id;member.home=Town.At(Place.Inn);
            bool occupied=false;
            foreach(var other in Data.people)if(other.Alive && other.family==former.id){occupied=true;break;}
            if(!occupied)
            {
                own.pantry+=former.pantry;former.pantry=0;former.house=-1;former.upstairs=false;former.housing=Housing.Own;
            }
            return own;
        }
        int EmptyHouse()
        {
            foreach(int i in Town.Homes)if(FreeFloor(i)>=0)return i;
            return -1;
        }
        bool HasDependents(Person p)
        {
            foreach(var child in active)
                if(child.Alive && child.Child && child.family==p.family && child.ChildOf(p.id))
                    return true;
            return false;
        }
        void JoinHome(Person p,Person head)
        {
            if(p.family==head.family)return;
            Purse old=Wallet(p);Purse shared=Wallet(head);
            // Minor children stay with their surviving parent if the two households merge.
            foreach(var child in active)
            {
                if(!child.Alive || !child.Child || child.family!=old.id || !child.ChildOf(p.id))continue;
                child.family=shared.id;child.home=head.home;
                if(child.Infant && !child.nursery)child.guardian=p.id;
            }
            int amount=Allowance(old.gold,Reserve(old,p.id));
            if(old.Debit(amount))shared.Credit(amount);
            p.family=shared.id;p.home=head.home;
            bool empty=true;
            foreach(var other in Data.people)if(other.Alive&&other.family==old.id){empty=false;break;}
            if(empty)
            {
                shared.pantry+=old.pantry;old.pantry=0;
                old.house=-1;old.upstairs=false;old.housing=Housing.Own;
            }
        }
        bool OpenToLove(Person a,Person b)=>a!=null&&b!=null&&a!=b&&a.Adult&&b.Adult&&a.Alive&&b.Alive&&
            !a.IsCreature&&!b.IsCreature&&a.spouse<0&&b.spouse<0&&a.army==b.army&&!CloseKin(a,b);
        public bool Confess(Person a,Person b,bool willing,bool consent)
        {
            if(!OpenToLove(a,b)||a.partnerInLove>=0||b.partnerInLove>=0)return false;
            a.recentLoveDay=b.recentLoveDay=Day;
            if(willing)Discuss(a,b,Topic.Heart,5*Hz);
            if(!willing || !consent)
            {
                if(willing){a.Remember(b.id,MemoryKind.Refused,0,Now);a.feeling=Feeling.Worried;a.moodUntil=Now+Hz*64;}
                return false;
            }
            a.partnerInLove=b.id;b.partnerInLove=a.id;
            var evt=Note(Fact.Love,a,$"{a.name}は{b.name}と気持ちを確かめ合い、交際を始めた。",b);
            a.Remember(b.id,MemoryKind.Confessed,evt.id,Now);b.Remember(a.id,MemoryKind.Confessed,evt.id,Now);
            a.Think("伝えられてよかった。",Now);b.Think("私も同じ気持ち。",Now);
            return true;
        }
        public bool Propose(Person a,Person b,bool willing,bool consent)
        {
            if(!OpenToLove(a,b)||a.partnerInLove!=b.id||b.partnerInLove!=a.id)return false;
            a.recentLoveDay=b.recentLoveDay=Day;
            if(willing)Discuss(a,b,Topic.Heart,5*Hz);
            if(!willing||!consent)
            {
                if(willing){b.Think("もう少し考えたい。",Now);a.Remember(b.id,MemoryKind.Refused,0,Now);}
                return false;
            }
            int home=EmptyHouse();
            int budget=Allowance(Wallet(a).gold,Reserve(Wallet(a),a.id));
            if(a.family!=b.family)budget+=Allowance(Wallet(b).gold,Reserve(Wallet(b),b.id));
            // A new marriage must not leave young children alone in their former home.
            if(HasDependents(a))JoinHome(b,a);
            else if(HasDependents(b))JoinHome(a,b);
            else if(home>=0 && budget>=Settings.DailyRent*10+55)
            {
                SplitHousehold(a,Reserve(Wallet(a),a.id));
                JoinHome(b,a);
                var kind=budget>=Settings.BuyHouse+90?Housing.Own:Housing.Rent;
                MoveHouse(a,home,kind);
            }
            else if(Wallet(a).housing==Housing.Own || Wallet(a).gold>=Wallet(b).gold)JoinHome(b,a);
            else JoinHome(a,b);
            if((a==King || b==King) && Available((int)Place.Castle))MoveToCourt(King);
            Data.unions++;a.spouse=b.id;b.spouse=a.id;a.marriedAt=b.marriedAt=Now;
            var evt=Note(Fact.Marriage,a,$"{a.name}と{b.name}が結婚した。",b);
            a.Remember(b.id,MemoryKind.Married,evt.id,Now);b.Remember(a.id,MemoryKind.Married,evt.id,Now);
            a.Think("これからも、そばに。",Now);b.Think("一緒に暮らせるね。",Now);
            return true;
        }
        partial void Conversation(Person a,Person b,bool affection)
        {
            if(a==b||!a.Alive||!b.Alive)return;
            bool first=a.Relationship(b.id)==null;
            a.Regard(b,affection?5:3,Now);b.Regard(a,affection?4:2,Now);
            int meeting=first?Note(Fact.Word,a,$"{a.name}と{b.name}が知り合った。",b).id:0;
            a.Remember(b.id,MemoryKind.Talk,meeting,Now);
            b.Remember(a.id,MemoryKind.Talk,meeting,Now);
            a.feeling=b.feeling=Feeling.Happy;a.moodUntil=b.moodUntil=Now+Hz*70;
            if(!OpenToLove(a,b)||a.recentLoveDay==Day || b.recentLoveDay==Day)return;
            if(a.partnerInLove==b.id && a.Regard(b.id)>85 && b.Regard(a.id)>76)
                Propose(a,b,true,Data.Random01()<.42f+.41f*b.empathy);
            else if(a.Regard(b.id)>63 && b.Regard(a.id)>58)
                Confess(a,b,true,Data.Random01()<.52f+.31f*b.extraversion);
        }
        public bool DropOff(Person adult,Person child)
        {
            if(Destroyed((int)Place.Nursery)||adult==null||child==null||!adult.Adult||adult.family!=child.family||!adult.Alive||adult.IsCreature||
               !child.Alive||!child.Infant||child.nursery||!Wallet(adult).Debit(Settings.NurseryFee))return false;
            child.nursery=true;child.guardian=-1;child.pos=Town.At(Place.Nursery);
            SetAct(child,Intent.Care,30);child.inside=(int)Place.Nursery;
            Note(Fact.Parent,adult,$"{adult.name}が{child.name}を託児所に預けた。",child);
            return true;
        }
        public bool PickUp(Person adult,Person child)
        {
            if(adult==null||child==null||!adult.Adult||adult.family!=child.family||!adult.Alive ||!child.Alive ||adult.IsCreature || adult.battle>=0 || adult.party>=0 ||!child.nursery)return false;
            child.nursery=false;child.guardian=adult.id;child.pos=adult.pos;
            SetAct(child,Intent.Care,30);child.inside=adult.inside;
            Note(Fact.Parent,adult,$"{adult.name}が{child.name}を託児所から迎えた。",child);
            return true;
        }
        Person Carer(Person child,int unavailable=-1)
        {
            bool Ready(Person other)=>other!=null && other.id!=unavailable && other.family==child.family &&
                other.Adult && other.Alive && other.party<0 && other.battle<0 && !other.onDuty &&
                other.rescuing<0 && !other.IsCreature && other.repairing<0 && other.defending<0;
            var current=PersonAt(child.guardian);
            if(Ready(current))return current;
            foreach(var other in active)if(Ready(other))return other;
            return null;
        }
        void WalkBeside(Person child,Person adult)
        {
            // Nearby children use the same walkable paths and footfalls as adults.
            // Replan on a moving target only after a material change in position.
            if(adult.act==Intent.Sleep && AtPalace(child) && child.family==adult.family &&
               Town.CourtAt(adult.pos,PassableSites)==CastlePlan.Royal && CastlePlan.Royal.Free(child.home))
            {
                child.inside=-1;
                if(child.pos.Distance(child.home)<.1f)
                {
                    if(child.act!=Intent.Sleep)
                    {
                        SetAct(child,Intent.Sleep,1);child.sleeps++;
                        child.tired=.03f;child.Face(child.pos+new Spot(0,-1));
                    }
                }
                else if(child.Reached || child.target.Distance(child.home)>.1f)
                {
                    child.speed=1.15f;child.startWalking=Now;
                    child.MoveTo(child.home,PassableSites);
                }
                return;
            }
            child.act=Intent.Care;
            var next=adult.inside>=0?adult.pos:Town.Nearest(adult.pos+new Spot(child.id%2==0?.48f:-.48f,-.37f),.85f,PassableSites);
            if(!Town.Walkable(next,PassableSites))next=adult.pos;
            child.inside=-1;
            if(child.pos.Distance(next)<.13f)
            {
                child.Stay();child.heading=adult.heading;child.inside=adult.inside;return;
            }
            if(!child.Reached && child.target.Distance(next)<.28f)return;
            child.speed=Math.Min(1.65f,adult.speed+.25f);
            child.startWalking=Now;
            if(!child.MoveTo(next,PassableSites))child.MoveTo(adult.pos,PassableSites);
        }
        void ChildTime(Person p)
        {
            if((Now+p.id)%Hz!=0)
            {
                if(!p.nursery && p.guardian>=0)
                {
                    var adultNow=PersonAt(p.guardian);
                    if(adultNow==null || !adultNow.Alive || adultNow.battle>=0 || adultNow.party>=0)return;
                    if(p.age<3){p.pos=adultNow.pos;p.inside=adultNow.inside;p.heading=adultNow.heading;}
                    else if((Now+p.id)%5==0)WalkBeside(p,adultNow);
                }
                return;
            }
            var adult=Carer(p);
            if(adult!=null)
            {
                if(p.nursery)PickUp(adult,p);
                p.guardian=adult.id;
                if(p.age<3)
                {
                    p.pos=adult.pos;p.Stay();p.inside=adult.inside;p.heading=adult.heading;
                }
                else WalkBeside(p,adult);
            }
            else if(!p.nursery)
            {
                if(!DropOff(PersonAt(p.mother),p) && !DropOff(PersonAt(p.father),p) &&
                   (!p.Adopted || !Array.Exists(p.adoptiveParents,id=>DropOff(PersonAt(id),p))))
                {
                    p.guardian=-1;p.pos=p.home;p.Stay();p.inside=Wallet(p).house;
                }
            }
            if(p.act!=Intent.Sleep || adult?.act!=Intent.Sleep)p.act=Intent.Care;
            p.lastDecision=Now;
            if(p.hunger>.6f){p.meals++;p.hunger=.05f;}
            if(p.tired>.72f){p.sleeps++;p.tired=0;}
            if(p.bored>.66f){p.playTimes++;p.bored=0;}
            if(p.lonely>.64f){p.talks++;p.lonely=0;}
            if(p.dirty>.58f){p.baths++;p.dirty=0;}
            if(p.bladder>.64f){p.visits++;p.bladder=0;}
            if(p.homesick>.61f){p.hugs++;p.homesick=0;}
        }
    }
}
