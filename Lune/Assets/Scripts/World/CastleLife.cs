using System;

namespace Lune
{
    public sealed partial class World
    {
        public bool OnLeave(Person p)=>IsRealm && Soldier(p) && (Day+p.id)%4==0 && !p.onDuty && p.posting==Posting.Free;
        int BedIndex(Person p)
        {
            int index=0;
            foreach(var q in active)
            {
                if(q==p)break;
                if(p.army?q.army && !q.IsCreature && q!=Ruler:Soldier(q))index++;
            }
            return index;
        }
        bool CastleRoutine(Person p,Intent wish)
        {
            bool dark=p.army;
            var c=dark?CastlePlan.Black:CastlePlan.Royal;
            bool soldier=Soldier(p);
            bool sovereign=p==King || p==Ruler;
            if(!dark && (!Available((int)Place.Castle) || !soldier && !AtPalace(p)))return false;
            if(wish==Intent.Sleep)
            {
                Spot bed=soldier || dark && !sovereign?c.Bed(BedIndex(p)):
                    dark?c.FamilyBed(0):p.home;
                TravelTo(p,Intent.Sleep,bed,soldier?"兵舎で休もう。":"そろそろ床に就こう。");
                return true;
            }
            if(wish==Intent.Eat)
            {
                if(!dark && OnLeave(p) && p.pos.z<9)return false;
                TravelTo(p,Intent.Mess,c.Seat(p.id+p.meals),"食堂に寄ろう。");
                return true;
            }
            if(wish==Intent.Bath || wish==Intent.Toilet)
            {
                if(!dark && soldier)return false;
                TravelTo(p,wish,c.quarters+new Spot(-1.77f,-1.53f),null,dark?-1:(int)Place.Castle);
                return true;
            }
            if(soldier && !p.manual && OnLeave(p) && (wish==Intent.Play || wish==Intent.Work || wish==Intent.Rest))
            {
                p.nextWork=Now+Hz*87;
                TravelTo(p,Intent.Play,Town.Seats[(p.id+Day+p.playTimes)%Town.Seats.Length],"今日は休みだ。広場へ行こう。");
                return true;
            }
            if(wish==Intent.Work && p.CanWork)
            {
                if(sovereign)
                {
                    var where=p.tasks%3==0?c.throne:p.tasks%3==1?c.training+new Spot(-1.4f,0):c.Chair;
                    TravelTo(p,Intent.Work,where,p.tasks%3==0?"皆の話を聞こう。":"守りを確かめよう。");
                    return true;
                }
                if(soldier)
                {
                    int phase=(p.tasks+p.id)%3;
                    if(phase==0)TravelTo(p,Intent.Train,c.training+new Spot(p.id%2==0?-.92f:.92f,-.52f),"剣の稽古だ。");
                    else if(phase==1)TravelTo(p,Intent.Patrol,c.gate+new Spot(.56f,1.27f),"門の見張りを交代しよう。");
                    else return false;
                    return true;
                }
                if(dark)
                {
                    if(p.job==Profession.Tamer)
                    {
                        var where=p.tasks%3==0?KeeperMark:p.tasks%3==1?c.training:CastlePlan.Kennel+new Spot(-1.01f,0);
                        TravelTo(p,Intent.Work,where,"魔物の様子を見てこよう。");return true;
                    }
                    if(p.tasks%3==2)return false;
                    TravelTo(p,p.job==Profession.Guard?Intent.Patrol:p.job==Profession.Mage?Intent.Study:Intent.Train,
                        p.tasks%2==0?c.training+new Spot(.8f,0):c.gate+new Spot(.2f,1.19f));return true;
                }
                if(AtPalace(p) && p.job==Profession.Mage)
                {
                    TravelTo(p,Intent.Study,c.quarters+new Spot(1.4f,-1.27f),"古い書物を調べよう。");return true;
                }
            }
            if(wish==Intent.Play || wish==Intent.Rest)
            {
                var pos=dark?c.centre+new Spot(p.id%3-1,0):c.centre+new Spot((p.id%2==0?-1:1)*1.62f,-.86f+p.playTimes%3);
                TravelTo(p,wish,pos,"中庭の風が気持ちいい。");return true;
            }
            return false;
        }
        void EatAtTable(Person p)
        {
            if(!ServeFood(p,false))
            {
                var purse=Wallet(p);
                if(p.food>0)p.food--;
                else if(purse.pantry>0)purse.pantry--;
                else if(!purse.Debit(5))
                {
                    if(p.army)TravelTo(p,Intent.Eat,Town.Den,"野草を探そう。");
                    else MealPlan(p);
                    return;
                }
            }
            EatNow(p,false);
            p.FaceFromStop((p.army?CastlePlan.Black:CastlePlan.Royal).dining);
        }
        Spot BeastPlace(Person b,Intent wish)
        {
            var c=CastlePlan.Black;
            if(b==Ruler && wish!=Intent.Eat)return wish==Intent.Camp?c.FamilyBed(0):c.throne;
            if(wish==Intent.Camp)return b.form switch{
                BeastKind.Dragon=>b.id==Court.dragon?CastlePlan.Lair:CastlePlan.Nest+new Spot(-1.21f,.75f),
                BeastKind.Wing=>CastlePlan.Perch,BeastKind.Hearth=>CastlePlan.Hearth,
                _=>CastlePlan.Kennel+new Spot((b.id%3-1)*.9f,-.45f)};
            if(wish==Intent.Eat)return b.form switch{
                BeastKind.Hearth=>c.Seat(b.id),
                BeastKind.Dragon=>CastlePlan.Feeding+new Spot(-1.55f,0),
                BeastKind.Wing=>CastlePlan.Feeding+new Spot(.45f,.81f),
                _=>CastlePlan.Feeding+new Spot(.7f,-.84f)};
            var offset=new Spot(Random(-.84f,.84f),Random(-.69f,.69f));
            if(b.raisedBy>=0 && !b.deployed && PersonAt(b.raisedBy)?.Alive==true && b.playTimes%3!=0)
                return PersonAt(b.raisedBy).pos+offset;
            return b.form switch{
                BeastKind.Wing=>(b.playTimes%2==0?CastlePlan.Perch:c.training)+offset,
                BeastKind.Dragon=>(b.playTimes%2==0?CastlePlan.Lair:c.training)+offset,
                BeastKind.Hearth=>b.playTimes%2==0?c.Seat(1):CastlePlan.Feeding+new Spot(1.62f,-.16f),
                _=>(b.playTimes%2==0?c.training:CastlePlan.Kennel)+offset};
        }
        void DrillBeast(Person b)
        {
            // Playing in the practice ring teaches an older beast the skills of
            // the pack. Time spent at the roost or with a keeper does not.
            if(b.age<1 || b.Level>=10 || b.pos.Distance(CastlePlan.Black.training)>1.62f)return;
            int skill=(int)b.job;
            b.experience[skill]+=6;
            if(b.experience[skill]<ExperienceCost(b.Level))return;
            b.experience[skill]-=ExperienceCost(b.Level);
            b.levels[skill]++;b.traits[0]+=4;b.hp+=4;b.traits[2]++;
            if(b.Level%2==0)b.traits[3]++;
            if(b.Level==5 || b.Level==10)Note(Fact.Skill,b,$"{b.name}が訓練場で腕を磨き、Lv.{b.Level}になった。",PersonAt(b.raisedBy));
        }
        void BeastDay(Person b)
        {
            if(!b.Reached || Now<b.nextRoam)return;
            if(b.act==Intent.Travel && (b.plan==Intent.Camp || b.plan==Intent.Eat || b.plan==Intent.Play))
            {
                var plan=b.plan;b.plan=Intent.Rest;
                if(plan==Intent.Camp)
                {
                    SetAct(b,Intent.Camp,85,"すやすや……。");b.tired=.03f;b.sleeps++;b.hp=b.maxHP;
                }
                else if(plan==Intent.Eat)
                {
                    if(ServeFood(b,false)){b.hunger=.02f;b.meals++;SetAct(b,Intent.Eat,13);}
                    else {b.hunger*=.52f;SetAct(b,Intent.Hunt,20,"木の実を探そう。");}
                    b.Face(b.form==BeastKind.Hearth?CastlePlan.Black.dining:CastlePlan.Feeding);
                }
                else
                {
                    SetAct(b,Intent.Play,12+b.id%11);
                    DrillBeast(b);
                    b.playTimes++;b.bored*=.1f;b.lonely*=.78f;
                    if(b==Ruler)b.Face(CastlePlan.Black.gate);
                    else if(b.form==BeastKind.Hearth)
                    {
                        b.Face(b.playTimes%2==1?CastlePlan.Black.dining:CastlePlan.Feeding);
                        if(b.playTimes%3==1){Restock(true,2);b.Think("熱いうちに、みんなに配ろう。",Now);}
                    }
                }
                b.nextRoam=b.next;return;
            }
            var wish=b.tired>.77f?Intent.Camp:b.hunger>.56f?Intent.Eat:Intent.Play;
            TravelTo(b,wish,BeastPlace(b,wish));b.nextRoam=Now+Hz;
        }
    }
}
