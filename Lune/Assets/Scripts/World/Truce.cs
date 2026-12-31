using System;

namespace Lune
{
    public sealed partial class World
    {
        public const int TruceInterval=15*Hz;
        public bool TrucePending=>IsRealm && Court.nextTruce>0;
        public static bool DefaultAutoAttack(Scenario story)=>story>Scenario.Expedition &&
            story!=Scenario.Hearth && story!=Scenario.Juggling && story!=Scenario.Sparring;
        public bool AutoAttack(bool dark)=>IsRealm && (Council(dark).attacks switch
        {
            AttackPolicy.On=>true,
            AttackPolicy.Off=>false,
            _=>DefaultAutoAttack(Data.scene)
        });
        static string SideName(bool dark)=>dark?"魔王軍":"リュネ王国";
        Person Spokesperson(bool dark)=>dark?Ruler??PersonAt(Data.army.predecessor)??Hero:King??Regent()??Hero;

        // The timer is armed only by an actual ON -> OFF transition. Starting
        // with a single side enabled is a valid, persistent choice.
        public void SetAutoAttack(bool dark,bool enabled)
        {
            if(!IsRealm || AutoAttack(dark)==enabled)return;
            if(TrucePending)
            {
                EndTalks();
                if(enabled)Note(Fact.Truce,Spokesperson(dark),SideName(dark)+"が停戦の申し入れを取り下げた。");
            }
            Council(dark).attacks=enabled?AttackPolicy.On:AttackPolicy.Off;
            if(enabled)return;
            RecallForces(dark);
            if(AutoAttack(!dark))
            {
                Note(Fact.Duty,Spokesperson(dark),SideName(dark)+"が停戦を申し入れた。",Spokesperson(!dark));
                AnswerTruce(!dark);
            }
            else Note(Fact.Truce,Spokesperson(dark),"両軍が自動攻撃を停止した。");
        }
        void EndTalks()
        {
            Court.nextTruce=0;Court.refusals=0;
            foreach(var c in Data.companies)
                if(c.Pursuing)Recall(c);
        }
        // Percentage points. A healthy field force favours pressing on.
        // Repeated refusals gradually outweigh even a well-supplied hawk.
        public int TruceChance(bool dark)
        {
            var ruler=dark?Ruler:King??Regent();
            if(ruler==null)return 100;
            int fit=0,wounded=0;
            foreach(var p in active)
            {
                if(!p.Alive || p.wild || p.army!=dark || p==ruler)continue;
                if(dark?(p.IsCreature?!ReadyBeast(p):!p.Adult):p.job!=Profession.Guard || !p.Adult)continue;
                if(p.hp<p.maxHP)wounded++;
                if(p.CanFight && p.hp*2>=p.maxHP)fit++;
            }
            int disposition=(int)Math.Round(25*(ruler.empathy-ruler.courage));
            int pressure=Math.Clamp(5-fit,-4,5)*4+Math.Min(24,5*wounded)+Math.Max(0,24-Stores(dark));
            return Math.Clamp(34+disposition+pressure+Court.refusals*12,5,100);
        }
        void AnswerTruce(bool dark)
        {
            var leader=Spokesperson(dark);
            int percent=TruceChance(dark);
            if(Choose(100)<percent)
            {
                Council(dark).attacks=AttackPolicy.Off;
                RecallForces(dark);
                EndTalks();
                Note(Fact.Truce,leader,SideName(dark)+"が停戦を受け入れ、両軍が自動攻撃を停止した。",Spokesperson(!dark));
                return;
            }
            Court.refusals++;
            Court.nextTruce=Now+TruceInterval;
            Note(Court.refusals==1?Fact.Truce:Fact.Duty,leader,SideName(dark)+"が停戦を見送った。",Spokesperson(!dark));
            OrderPursuit(dark);
        }
        void RecallForces(bool dark)
        {
            // Snapshot the order at the transition, including columns sent by
            // the player. New orders issued while OFF are still permitted.
            foreach(var group in Data.companies)
            {
                if(group.FromFort!=dark)continue;
                if(!group.royalOrder && group.mission!=Mission.Raid && !group.Pursuing &&
                   (group.mission!=Mission.Castle || group.roster.TrueForAll(id=>PersonAt(id).dream==Dream.DefeatKing)))continue;
                Recall(group);
            }
        }
        void Recall(Company group)
        {
            if(group.recalled || group.stage!=Journey.Going && group.stage!=Journey.Rest && group.stage!=Journey.Engage)return;
            bool fighting=group.stage==Journey.Engage;
            group.recalled=group.retreat=true;
            if(!fighting)ReturnFromField(group);
            var lead=PersonAt(group.leader);
            Note(Fact.Duty,lead,lead.name+"の部隊に帰還命令。"+(fighting?"戦闘が終わり次第、帰還する。":"進軍を中止し、引き返した。"))
                .With(group.roster.ToArray());
        }
    }
}
