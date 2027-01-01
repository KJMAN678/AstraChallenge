using System;
using System.Collections.Generic;

namespace Lune
{
    // A successful contact is briefly visible even when the same tick closes
    // the encounter and clears both participants' targets. Never replay a cue
    // on loading a save, or infer a hit from a cancelled wind-up.
    public sealed partial class Person
    {
        [NonSerialized] internal long contactAt=-100,interruptedAt=-100;
        [NonSerialized] internal float attackFacing;
        [NonSerialized] internal Spot contactPoint;
        [NonSerialized] internal bool blocked;
        [NonSerialized] internal AttackKind contactKind;
        internal void CancelCast(long now)
        {
            if(castingAt<0)return;
            interruptedAt=now;attackFacing=heading;castingAt=-1;
        }
        internal void Contact(Person other,long now)
        {
            contactAt=now;contactPoint=other.Ground;contactKind=technique;attackFacing=heading;
            blocked=other.guarding && technique!=AttackKind.Heal;
        }
    }

    public sealed partial class World
    {
        bool ReadySide(int[] people,HashSet<int> used)
        {
            if(people==null ||people.Length<1 || people.Length>4)return false;
            foreach(int id in people)
            {
                var p=PersonAt(id);
                if(p==null || !p.CanFight || p.battle>=0 || !used.Add(id))return false;
            }
            return true;
        }
        public Encounter BeginEncounter(int[] left,int[] right,bool duel=false)
        {
            var used=new HashSet<int>();
            if(!ReadySide(left,used)||!ReadySide(right,used))return null;
            int slot=Data.encounters.FindIndex(x=>x.ended && Now-x.endedAt>=Hz*2);
            var e=new Encounter{id=slot>=0?slot:Data.encounters.Count,left=(int[])left.Clone(),right=(int[])right.Clone(),
                started=Now,duel=duel,at=PersonAt(left[0]).pos};
            if(slot>=0)Data.encounters[slot]=e;else Data.encounters.Add(e);
            foreach(int id in used)EnterBattle(e,PersonAt(id));
            var a=PersonAt(left[0]);var b=PersonAt(right[0]);
            Note(Fact.Clash,a,duel?$"王位を懸けて{a.name}と{b.name}が決闘を始めた。":
                $"{LocalArea(a.pos)}で{a.name}と{b.name}が戦闘になった。",b).With(e.left,e.right);
            a.Think("来るぞ！",Now);return e;
        }
        void EnterBattle(Encounter e,Person p)
        {
            var group=Party(p);
            // During a chase, reserved formation slots may still be in
            // motion. Begin melee at each actor's feet, not its waypoint.
            if(p.HasApproach && group!=null && (group.Pursuing || group.recalled))
            {
                p.pos=p.Ground;p.distance=p.WalkDistance;p.ClearApproach();
            }
            p.battle=e.id;
            p.escaped=false;p.guarding=false;p.order=Order.Auto;p.orderTarget=-1;p.enemy=p.castingAt=-1;
            p.readyAt=Now+RandomInt(5,16);
            p.onDuty=false;
            SetAct(p,e.duel?Intent.Duel:Intent.Battle,0);
            p.Face(PersonAt(Array.IndexOf(e.left,p.id)>=0?e.right[0]:e.left[0]).pos);
            if(group!=null)group.stage=Journey.Engage;
        }
        public Order TargetOrder(Person p,Person target)
        {
            var fight=Fight(p);
            if(!Possessing(p) || !p.CanFight || p.escaped || fight==null || fight.ended || fight.duel ||
               target==null || target==p || !target.CanFight || target.escaped || Fight(target)!=fight)return Order.Auto;
            return (Array.IndexOf(fight.left,p.id)>=0)==(Array.IndexOf(fight.left,target.id)>=0)?Order.Defend:Order.Attack;
        }
        public bool CommandAt(int who)
        {
            var p=PersonAt(Data.controlled);
            var order=TargetOrder(p,PersonAt(who));
            if(order==Order.Auto || !Command(order))return false;
            p.orderTarget=who;
            return true;
        }
        public bool Command(Order order)
        {
            var p=PersonAt(Data.controlled);
            if(p==null || !p.CanFight || p.battle<0 ||p.act==Intent.Duel ||(uint)order>3)return false;
            p.order=order;p.orderTarget=-1;
            if(order==Order.Retreat)
            {
                p.CancelCast(Now);p.Stay();p.readyAt=Now;p.Think("ここは退こう！",Now);
            }
            else if(order==Order.Defend)p.Think("背中は任せて。",Now);
            else if(order==Order.Attack)p.Think("突破する！",Now);
            return true;
        }
        static int[] Side(Encounter e,bool left)=>left?e.left:e.right;
        bool Standing(int[] side)
        {
            foreach(int id in side){Person p=PersonAt(id);if(p.hp>0 && !p.escaped)return true;}
            return false;
        }
        bool Fled(int[] side)
        {
            foreach(int id in side)if(PersonAt(id).escaped)return true;
            return false;
        }
        public int Power(Person p)
        {
            int martial=p.strength*3+p.vitality*2+p.agility+p.Level*3;
            int arcane=CanUse(p,Skill.Fire)?p.intellect*3+9:CanUse(p,Skill.Heal)?p.spirit*2+5:0;
            return martial+MagicPower(p,arcane)+(CanUse(p,Skill.Sunblade)?26:0)+p.maxHP/4+(p.equipped?14+2*p.BladeBonus:0)+(p.hasArmour?10+2*p.ArmourBonus:0)+(p.talent!=Talent.None?5:0);
        }

        void Strike(Person p,Person target)
        {
            AttackKind type=p.technique;
            float reach=Reach(type);
            if(target==null || target.battle!=p.battle ||!target.CanFight || target.escaped ||
               p.pos.Distance(target.pos)>reach+.84f)return;
            if(type==AttackKind.Heal)
            {
                if(!CanUse(p,Skill.Heal)||p.mp<6)return;
                p.mp-=6;target.hp=Math.Min(target.maxHP,target.hp+MagicPower(p,12+p.spirit+p.Level));
                target.Think("助かった……。",Now);
                p.Contact(target,Now);
                RecordAid(p,target);return;
            }
            int raw;
            if(type==AttackKind.Ember || type==AttackKind.Frost)
            {
                if(!CanUse(p,type==AttackKind.Ember?Skill.Fire:Skill.Frost)||p.mp<5)return;
                p.mp-=5;
                raw=MagicPower(p,7+p.intellect/2+p.Level+(type==AttackKind.Frost?4:0))-target.spirit/4;
            }
            else
            {
                raw=4+p.strength/2+p.Level/2+(p.equipped?5+p.BladeBonus:0)+(type==AttackKind.Crush?5:0)-target.vitality/4;
            }
            if(CanUse(p,Skill.Sunblade))raw+=target.army?10:6;
            if(GuardedByHero(target))raw=raw*4/5;
            if(target.hasArmour)raw-=3+target.ArmourBonus;
            if(target.guarding)raw=(int)(raw*.52f);
            int damage=Math.Max(2,raw+RandomInt(-2,3));
            if(Choose(100)<Math.Min(18,p.luck))damage=damage*3/2;
            target.hp=Math.Max(0,target.hp-damage);target.hitAt=Now;target.lastHurtBy=p.id;
            p.Contact(target,Now);
            if(target.hp<=0)Down(target);
        }
        partial void RecordAid(Person healer,Person hurt);
        public void Down(Person target)
        {
            if(target==null || target.battle<0||!target.Alive)return;
            target.hp=0;target.castingAt=-1;target.fallenAt=Now;SetAct(target,Intent.Fallen,0,"動けない……。");
        }
        static float Reach(AttackKind kind)=>kind switch
        {
            AttackKind.Ember=>4.62f, AttackKind.Frost=>4.96f,AttackKind.Heal=>4.86f,
            AttackKind.Claw=>1.63f,AttackKind.Crush=>1.65f,_=>1.56f
        };
        void DecideCombat(Person p,int[] friends,int[] enemies,Encounter fight)
        {
            if(!p.CanFight||p.escaped)return;
            if(p.castingAt>=0)
            {
                if(Now>=p.resolveAt)
                {
                    Strike(p,PersonAt(p.castingAt));p.castingAt=-1;
                    p.readyAt=Now+Math.Max(11,31-p.agility/2)+Choose(7);
                }
                return;
            }
            if(p.order==Order.Retreat)
            {
                if(p.pos.Distance(fight.at)>4.67f || p.Reached && Now-p.readyAt>Hz*4)
                {
                    p.escaped=true;p.Stay();return;
                }
                if(p.Reached)
                {
                    Spot g=p.pos+new Spot(-5.6f,-.21f);
                    if(!p.MoveTo(Town.Nearest(g,4,PassableSites),PassableSites))p.escaped=true;
                }
                return;
            }
            if(p.orderTarget>=0 && TargetOrder(p,PersonAt(p.orderTarget))!=p.order)p.orderTarget=-1;
            p.guarding=p.order==Order.Defend;
            if(Now<p.readyAt || UseRemedy(p))return;
            Person target=null;
            AttackKind technique=p.IsCreature?AttackKind.Claw:AttackKind.Cut;
            if(CanUse(p,Skill.Heal) && p.mp>=6 && p.order!=Order.Attack)
            {
                foreach(int id in friends)
                {
                    var ally=PersonAt(id);
                    if(!ally.CanFight || ally.escaped || ally.hp*2>=ally.maxHP)continue;
                    if(ally.id==p.orderTarget){target=ally;break;}
                    if(target==null || ally.hp<target.hp)target=ally;
                }
                if(target!=null)technique=AttackKind.Heal;
            }
            if(target==null)
            {
                float best=float.MaxValue;
                foreach(int id in enemies)
                {
                    Person foe=PersonAt(id);
                    if(!foe.CanFight||foe.escaped)continue;
                    float score=p.pos.Distance(foe.pos)+(foe.guarding?-3.15f:0);
                    if(p.order==Order.Attack && id==p.orderTarget){target=foe;break;}
                    if(p.order==Order.Attack)score+=foe.hp*.023f;
                    if(p.order==Order.Defend && p.orderTarget>=0)
                    {
                        if(foe.enemy==p.orderTarget || foe.castingAt==p.orderTarget)score-=100;
                        else score+=foe.pos.Distance(PersonAt(p.orderTarget).pos);
                    }
                    if(p.order==Order.Defend && foe.enemy>=0 && foe.enemy!=p.id)score-=2.5f;
                    if(score<best){target=foe;best=score;}
                }
                if(target==null)return;
                if(CanUse(p,Skill.Fire) && p.mp>=5)
                    technique=CanUse(p,Skill.Frost)&&Choose(3)==0?AttackKind.Frost:AttackKind.Ember;
                else if(CanUse(p,Skill.HeavyCut) && Choose(3)==0)technique=AttackKind.Crush;
            }
            p.enemy=target.id;
            float distance=p.pos.Distance(target.pos);
            if(Reach(technique)>3 && target!=p && distance<1.89f && technique!=AttackKind.Heal && !p.guarding)
            {
                var away=(p.pos-target.pos).Unit;
                Spot safe=p.pos+away*1.14f;
                if(Town.Walkable(safe,PassableSites) && Town.Clear(p.pos,safe,PassableSites) && p.MoveTo(safe,PassableSites)) {p.readyAt=Now+9;return;}
            }
            if(distance>Reach(technique) || !Town.Clear(p.pos,target.pos,PassableSites))
            {
                if(p.Reached || p.target.Distance(target.pos)>1.58f)
                {
                    var side=(p.pos-target.pos).Unit;
                    Spot dest=target.pos+side*(p.IsCreature?1.374f:1.26f);
                    p.MoveTo(Town.Nearest(dest,1.8f,PassableSites),PassableSites);
                }
                p.readyAt=Now+4;
                return;
            }
            p.Stay();p.Face(target.pos);p.technique=technique;p.castingAt=target.id;
            p.windup=Now;p.resolveAt=Now+(Reach(technique)>3?16:10);
            fight.rounds++;
        }
        public void ResolveEncounter(Encounter e)
        {
            if(e==null||e.ended)return;
            bool left=Standing(e.left),right=Standing(e.right);
            if(left && right)return;
            e.victor=left?0:right?1:-1;e.ended=true;e.endedAt=Now;
            Company a=Party(PersonAt(e.left[0])),b=Party(PersonAt(e.right[0]));
            bool fledL=Fled(e.left),fledR=Fled(e.right);
            for(int side=0;side<2;side++)
            {
                int[] team=Side(e,side==0);
                bool won=e.victor==side;
                bool wiped=!won && !(side==0?fledL:fledR);
                bool rescued=won && !e.duel && (a?.mission==Mission.Incursion || a?.mission==Mission.Raid ||
                    team.Length>1 && Array.Exists(team,id=>PersonAt(id).hp*3<=PersonAt(id).maxHP));
                foreach(int id in team)
                {
                    var p=PersonAt(id);
                    p.CancelCast(Now);
                    p.battle=-1;p.enemy=-1;p.guarding=false;p.order=Order.Auto;p.orderTarget=-1;p.escaped=false;
                    if(p.hp<=0 && wiped && !e.duel)
                    {
                        Die(p,Cause.Combat);
                        continue;
                    }
                    if(p.hp<=0){p.hp=1;p.Think("手当てをしてもらった。",Now);}
                    if(won && !e.duel)
                    {
                        EarnXP(p,11);Recognise(p,4,0);
                        if(rescued && !p.foreigner && !p.army)p.lastDeed=Now;
                    }
                    SetAct(p,p.manual?Intent.Manual:Intent.Rest,2);
                }
            }
            if(e.duel){FinishDuel(e);return;}
            var lead=PersonAt(e.left[0]);var foe=PersonAt(e.right[0]);
            if(left)Data.victories++;else if(!fledL)Data.defeats++;
            Note(Fact.Clash,lead,fledL||fledR?"一行は戦場を離れた。":
                 left?$"{lead.name}の一行が勝利した。":$"{lead.name}の一行が全滅した。",foe).With(e.left,e.right);
            ContinueTrip(a,left,fledL);ContinueTrip(b,right,fledR);
            AfterFight(e);
        }
        partial void FinishDuel(Encounter fight);
        partial void AfterFight(Encounter fight);
        void SpreadCombatants(Encounter e)
        {
            int length=e.left.Length+e.right.Length;
            Person At(int index)=>PersonAt(index<e.left.Length?e.left[index]:e.right[index-e.left.Length]);
            for(int i=0;i<length;i++)
            for(int j=i+1;j<length;j++)
            {
                var a=At(i);var b=At(j);
                if(!a.CanFight || !b.CanFight || a.escaped || b.escaped)continue;
                float min=a.IsCreature && b.IsCreature?1.54f:a.IsCreature||b.IsCreature?1.32f:.88f;
                Spot d=a.pos-b.pos;
                if(d.Length>=min)continue;
                Spot push=(d.Length<.001f?new Spot(.74f,.672f):d.Unit)*Math.Min(.085f,(min-d.Length)*.51f);
                void Slide(Person p,Spot destination)
                {
                    if(p.Reached && Town.Walkable(destination,PassableSites)&&Town.Clear(p.pos,destination,PassableSites))
                    {
                        p.pos=destination;p.Stay();
                    }
                }
                Slide(a,a.pos+push);Slide(b,b.pos-push);
            }
        }
        void TickCombat()
        {
            for(int i=Data.encounters.Count-1;i>=0;i--)
            {
                Encounter e=Data.encounters[i];
                if(e.ended)continue;
                if(e.right.Length<4 && PersonAt(e.left[0]).foreigner)ReinforceBorder(e);
                if(Now-e.started>85*Hz && Standing(e.left)&&Standing(e.right))
                {
                    // If the passage is blocked, disengage. A succession match ends by surrender.
                    if(e.duel)
                    {
                        var a=PersonAt(e.left[0]);var b=PersonAt(e.right[0]);
                        Down(a.hp*100/a.maxHP>=b.hp*100/b.maxHP?b:a);
                    }
                    else foreach(int id in e.left)if(PersonAt(id).hp>0)PersonAt(id).escaped=true;
                }
                // The runners already moved on their contact tick.
                if(e.started<Now || Party(PersonAt(e.left[0]))?.Pursuing!=true)SpreadCombatants(e);
                foreach(int id in e.left)DecideCombat(PersonAt(id),e.left,e.right,e);
                foreach(int id in e.right)DecideCombat(PersonAt(id),e.right,e.left,e);
                ResolveEncounter(e);
            }
        }
    }
}
