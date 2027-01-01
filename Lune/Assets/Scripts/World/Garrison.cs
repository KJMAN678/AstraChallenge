using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        public bool CanEnlist(Person p)=>IsRealm && p!=null && p.CanFight && !p.Sick && !p.Champion && !p.foreigner && !p.army && !p.wild && p!=King &&
            p.species!=Species.Wildlife && (p.IsCreature || p.Adult) && p.battle<0 && p.party<0 && p.rescuing<0;
        public bool Enlist(Person p)
        {
            if(!CanEnlist(p))return false;
            if(p.id<3 && !Data.living)Data.living=true;
            if(p.job==Profession.Merchant && p.shop>=0)
            {
                var shop=Shop(p.shop);
                if(shop!=null && shop.owner==p.id){shop.owner=-1;shop.closed=true;}
                p.shop=-1;
            }
            NoLongerBusy(p);p.army=true;
            SetGarrison(p);
            if(!p.manual)Go(p,Intent.Rest,Town.Arena,"黒曜城へ行こう。");
            Note(Fact.Duty,p,$"{p.name}が志願し、魔王軍に加わった。",Ruler);
            if(p.dream==Dream.DefeatKing)GiveDream(p.id,Dream.Ruler);
            if(Ruler==null && Data.army.contenders.Count==0)StartSuccession();
            return true;
        }
        static readonly Spot[] offDuty={new Spot(45.11f,4.17f),new Spot(51.92f,6.63f),
            new Spot(52.93f,1.41f),new Spot(46.21f,.69f),new Spot(49.42f,7.16f)};
        Spot RestStop()=>offDuty[Choose(offDuty.Length)]+new Spot(Random(-.61f,.61f),Random(-.6f,.6f));
        bool GarrisonPlan(Person p,Choice choice)
        {
            var post=Town.Nearest(Town.Citadel+new Spot(Random(-3.54f,3.42f),Random(-2,2.35f)));
            var den=Town.Nearest(Town.Den+new Spot(Random(-1.3f,1.3f),Random(-.4f,1.3f)));
            switch(choice.action)
            {
                case Intent.Work:
                    if(p==Ruler)TravelTo(p,Intent.Work,Town.Citadel,"城の守りを確かめよう。");
                    else if(p.job==Profession.Tamer)
                        TravelTo(p,Intent.Work,Town.Pens+new Spot(Random(-1.6f,1.71f),Random(-.6f,.53f)),"今日も元気かな。");
                    else if(p.job==Profession.Guard)
                        TravelTo(p,Intent.Patrol,Choose(2)==0?Town.Beyond:post,"門を見回ろう。");
                    else if(p.job==Profession.Smith)TravelTo(p,Intent.Forge,den,"装備を整えよう。");
                    else if(p.job==Profession.Priest)TravelTo(p,Intent.Pray,post,"皆が無事でありますように。");
                    else if(p.job==Profession.Mage)TravelTo(p,Intent.Study,post);
                    else if(p.job==Profession.Bard)TravelTo(p,Intent.Perform,post);
                    else if(p.job==Profession.Merchant)TravelTo(p,Intent.Work,den,"食料の備えを見よう。");
                    else TravelTo(p,Intent.Train,post,"もうひと勝負だ。");
                    return true;
                case Intent.Eat:
                    if(Wallet(p).pantry==0)
                    {
                        if(Wallet(p).Debit(4))Wallet(p).pantry++;
                        else if(ArmyStores(true)>0){UseStores(true,1,false);Wallet(p).pantry++;}
                        else {TravelTo(p,Intent.Eat,den,"野草を摘んでこよう。");return true;}
                    }
                    TravelTo(p,Intent.Cook,den,"食事にしよう。");return true;
                case Intent.Sleep:TravelTo(p,Intent.Sleep,den,"眠くなってきた。");return true;
                case Intent.Bath:case Intent.Toilet:TravelTo(p,choice.action,den);return true;
                case Intent.Play:case Intent.Rest:TravelTo(p,choice.action,RestStop());return true;
                case Intent.SeekSword:
                    if(Wallet(p).Debit(Settings.Prices[0]))
                    {
                        p.hasSword=true;SetAct(p,Intent.Fit,2,"軍の剣だ。");
                        Note(Fact.Sale,p,$"{p.name}は魔王軍の工房で剣を買った。");
                    }
                    else{p.nextSupply=Now+100*Hz;SetAct(p,Intent.Rest,2);}
                    return true;
                case Intent.Change:TravelTo(p,Intent.Change,p.aspiring==Profession.Tamer?Town.Pens:post);return true;
                case Intent.Affection:case Intent.Social:
                    if(BestNeighbour(p,choice.action==Intent.Affection)==null)
                    {
                        TravelTo(p,choice.action,RestStop());return true;
                    }
                    break;
            }
            return false;
        }
        partial void MilitaryDuty(Person p,ref bool handled)
        {
            if(!IsRealm||!p.army)return;
            if(p==Ruler && p.act==Intent.March && p.Reached)p.Face(p.pos+new Spot(-.36f,-1));
            if(p.taming>=0){handled=true;return;}
            if(Data.army.contenders.Contains(p.id) || Data.army.winners.Contains(p.id))
            {
                handled=true;
                return;
            }
            if(p.raisedBy>=0 && !p.deployed && p!=Ruler)
            {
                var master=PersonAt(p.raisedBy);
                if(p.form==BeastKind.Wolf && master?.act==Intent.Nest && NestActive)
                {
                    if(p.act!=Intent.Follow || p.target.Distance(CastlePlan.Kennel)>.1f)
                        Go(p,Intent.Follow,CastlePlan.Kennel);
                    if(p.Reached)p.Face(CastlePlan.Nest);
                    handled=true;return;
                }
                if(master!=null && master.Alive && master.pos.Distance(p.pos)>2.88f && Now>=p.nextRoam && p.act!=Intent.Camp && p.act!=Intent.Travel && p.act!=Intent.Council)
                {
                    var path=Town.Nearest(master.pos+new Spot(-1.03f,-.54f));
                    if(Go(p,Intent.Follow,path))p.nextRoam=Now+Hz*2;
                    handled=true;
                }
            }
        }
        partial void ArmyUpdate()
        {
            if(!IsRealm){if(Data.works.Count>0)RebuildTown();return;}
            StepCrown();
            RoyalUpdate();
            UpdateCeremony();
            TendBeasts();
            if(Now>=Court.nextEgg)PrepareNest(false);
            AttendNest();
            CouncilUpdate();
            FindGuest(false);FindGuest(true);
            RebuildTown();
        }
        partial void KingdomDay()
        {
            if(!IsRealm)return;
            FillRanks();
            int delivered=0,hunted=0,levy=0;
            foreach(var p in active)
            {
                if(!p.Alive)continue;
                if(!p.army)
                {
                    if(p.lastWorkDay>=Day-1 && p.tasks>0)levy++;
                    continue;
                }
                if(p.IsCreature)
                {
                    // Independent packs forage near the fort, including in a short-handed army.
                    if(p.age>=2 && p.hp*2>=p.maxHP && p.party<0 && p.battle<0)hunted+=p.deployed?4:3;
                }
                else if(p.tasks>0 && p.lastWorkDay>=Day-1)delivered+=6;
            }
            int before=Stores(true);
            Restock(true,delivered+hunted+Choose(6));
            Restock(false,levy);
            if(before<18 && Stores(true)>=18 && Ruler!=null)
                Note(Fact.Supply,Ruler,$"黒曜城に狩りと仕事の収穫が届いた。備蓄は{Stores(true)}食に回復した。");
        }
        void FillRanks()
        {
            int total=0,keepers=0,regulars=0;
            foreach(var member in active)
            {
                if(!member.army || !member.Alive)continue;
                total++;
                if(!member.IsCreature && member.CanWork)regulars++;
                if(IsKeeper(member))keepers++;
            }
            // A brood of young beasts still needs staff to feed, train and command it.
            if(total>=7 && regulars>=5 && keepers>0)return;
            if(keepers==0)
            {
                foreach(var p in active)
                    if(p.army && p.CanWork && p!=Ruler && p.handling>=9 && !p.wantsJob && p.party<0)
                    {RequestTraining(p,Profession.Tamer);keepers++;break;}
            }
            if(total>=14 || total>=7 && regulars>=5 && keepers>0)return;
            // Citizens with royal ambitions can enlist, as can travellers from the eastern pass.
            foreach(var p in active)
            {
                if(p.dream==Dream.Ruler && CanEnlist(p) && !p.manual && !p.favorite)
                {
                    if(Enlist(p))return;
                }
            }
            if(total>3 && (Day%2==0 || Choose(4)==0))return;
            var job=keepers==0?Profession.Tamer:total%4==0?Profession.Priest:
                    total%4==1?Profession.Warrior:total%4==2?Profession.Guard:Profession.Mage;
            var traveller=Veteran(NameFor(Count),Choose(3)==0?(Species)Choose(4):Species.Demon,
                job,RandomInt(19,42),Choose(2)==0,new Spot(54.73f,-2.15f),Dream.Ruler,RandomInt(3,8));
            Note(Fact.Duty,traveller,$"東の峠を越えた{traveller.name}が魔王軍に志願した。",Ruler);
            Go(traveller,Intent.March,Town.Arena,"自分の力を試してみたい。");
            if(Ruler==null)StartSuccession();
        }
        partial void RebuildTown();
    }
}
