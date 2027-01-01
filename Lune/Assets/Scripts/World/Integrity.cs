using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        // Validate indexes on the candidate state before replacing the user's current world.
        void ValidateState()
        {
            void Require(bool ok,string part)
            {
                if(!ok)throw new ArgumentException("記録を確認できません　"+part);
            }
            bool Reference(int id)=>id==-1 || (uint)id<Count;
            bool PlaceId(int id)=>id==-1 || (uint)id<BuildingCount;
            bool ValidPoint(Spot a)=>a.x>=-1000 && a.x<=1000 && a.z>=-1000 && a.z<=1000;
            bool ValidMembers(IEnumerable<int> ids)
            {
                if(ids==null)return false;
                foreach(int id in ids)if((uint)id>=Count)return false;
                return true;
            }
            Require(Data.newHomes>=0 && Data.newHomes<=Town.Houses.Length-Town.OriginalBuildings &&
                Data.ruins>>BuildingCount==0 && Data.rng!=0 && Data.rules?.lifespan?.Length==7 &&
                Data.stalls!=null && Data.companies!=null && Data.encounters!=null && Data.deliberating!=null &&
                Data.works!=null && Data.army!=null && Data.journal!=null && Data.freight!=null,"町");
            Require(Data.lofts>>BuildingCount==0,"二階の住まい");
            Require(Data.chestDay>=0 && Data.chestDay<=Day+1 && Data.chestAt>=0 && Data.chestAt<=Now,"宝物庫");
            for(int i=0;i<BuildingCount;i++)if(HasLoft(i))
                Require(Town.IsHome(i) && i!=(int)Place.Weapon && i!=(int)Place.Mill,"改装した住宅");
            Require(Data.eventCount==Data.journal.Count && Reference(Data.controlled) && (!Data.guided || Data.controlled>=0),"年表");
            long latest=0;
            for(int i=0;i<Data.journal.Count;i++)
            {
                var e=Data.journal[i];
                Require(e!=null && e.id==i+1 && e.time>=latest && e.time<=Now && !string.IsNullOrEmpty(e.line) &&
                    (uint)e.who<Count && Reference(e.other) && Reference(e.third) && ValidPoint(e.place) &&
                    (uint)e.fact<=(uint)Fact.Coronation && (uint)e.happening<=(uint)EventKind.RedMoon && (e.participants==null || ValidMembers(e.participants)),"出来事");
                latest=e.time;
            }
            foreach(var p in Data.people)
            {
                var talk=p.dialogue;
                Require(talk.subject==Topic.None || (uint)talk.subject<=(uint)Topic.Treasure &&
                    (uint)talk.other<Count && talk.other!=p.id && talk.start>=0 && talk.start<=Now &&
                    talk.end>talk.start && talk.end-talk.start<=DayTicks,"会話");
                Require(!string.IsNullOrWhiteSpace(p.name) && p.thought!=null && ValidPoint(p.pos) && ValidPoint(p.target) &&
                    ValidPoint(p.home) && p.speed>0 && p.speed<100 && (uint)p.feeling<Settings.Moods.Length &&
                    (uint)p.aspiring<Terms.Jobs.Length && (uint)p.shopping<Settings.Goods.Length && p.ValidGear() && p.memories!=null && p.ties!=null &&
                    p.age>=0 && p.hp>=0 && p.maxHP>0 && (p.id==Data.controlled?p.manual || Data.guided:!p.manual),"人物");
                Require(Reference(p.mother) && Reference(p.father) && Reference(p.spouse) && Reference(p.guardian) &&
                    Reference(p.partner) && Reference(p.partnerInLove) && Reference(p.raisedBy) && Reference(p.carrier) &&
                    Reference(p.visit) && Reference(p.orderTarget) && (uint)p.purpose<=(uint)VisitPurpose.FirstSword &&
                    Reference(p.rescuing) && Reference(p.enemy) && Reference(p.castingAt) && Reference(p.taming) &&
                    p.father!=p.id && p.mother!=p.id && p.spouse!=p.id,"人間関係");
                p.adoptiveParents??=Array.Empty<int>();
                Require(p.adoptiveParents.Length<=2 && (!p.Adopted || p.royal),"養子縁組");
                foreach(int id in p.adoptiveParents)
                    Require((uint)id<Count && id!=p.id && id!=p.mother && id!=p.father &&
                        !PersonAt(id).IsCreature && !DescendsFrom(PersonAt(id),p),"養親");
                Require(p.adoptiveParents.Length!=2 || p.adoptiveParents[0]!=p.adoptiveParents[1],"養親の重複");
                foreach(var r in p.ties)Require(r!=null && (uint)r.with<Count,"好感度");
                foreach(var m in p.memories)Require(m!=null && (uint)m.who<Count && (uint)m.kind<=(uint)MemoryKind.Duel,"思い出");
                Require(PlaceId(p.inside) && PlaceId(p.shop) && PlaceId(p.targetPlace) &&
                    (p.repairing<0 || p.repairing<Town.Houses.Length) && p.battle>=-1 && p.battle<Data.encounters.Count &&
                    p.party>=-1 && p.party<Data.companies.Count,"行動");
                foreach(var spot in p.path)Require(ValidPoint(spot),"移動経路");
                Require((uint)p.leg<=p.approach.Count && ValidPoint(p.foot) && ValidPoint(p.anchor) &&
                    p.pace>=0 && p.pace<160 && (p.leg==p.approach.Count || p.pace>0),"立ち位置");
                foreach(var spot in p.approach)Require(ValidPoint(spot),"立ち位置への経路");
            }
            for(int i=0;i<Data.purses.Count;i++)
            {
                var purse=Data.purses[i];
                Require(purse!=null && purse.id==i && purse.gold>=0 && PlaceId(purse.house) &&
                    PlaceId(purse.evacuatedFrom) && purse.ledger!=null && purse.ledger.Count<=12,"家計");
                foreach(var day in purse.ledger)Require(day!=null && day.day>=0 && day.day<=Day,"家計簿");
            }
            var stores=new HashSet<int>();
            void Store(Stock s)
            {
                s?.UpgradeShelves();
                int length=Settings.Goods.Length;
                Require(s!=null && s.building>=0 && PlaceId(s.building) && stores.Add(s.building) &&
                    Reference(s.owner) && s.amounts?.Length==length && s.prices?.Length==length &&
                    s.inbound?.Length==length && s.due?.Length==length && s.sold?.Length==length,"店主");
                for(int i=0;i<length;i++)Require(s.Count((TradeGood)i)>=0 && s.Price((TradeGood)i)>0 &&
                    s.inbound[i]>=0 && s.due[i]>=0,"在庫");
            }
            Store(Data.shop);foreach(var s in Data.stalls)Store(s);
            var sites=new HashSet<int>();
            foreach(var s in Data.works)
                Require(s!=null && (uint)s.site<Town.Houses.Length && Reference(s.worker) && sites.Add(s.site) &&
                    (!s.loft || !s.expansion) && (s.expansion?s.site==BuildingCount:s.loft?MayConvert(s.site):Destroyed(s.site)),"工事");
            for(int i=0;i<Data.companies.Count;i++)
            {
                var c=Data.companies[i];
                Require(c!=null && c.id==i && c.roster!=null && c.roster.Count>0 && c.roster.Count<=4 &&
                    ValidMembers(c.roster) && c.roster.Contains(c.leader) && PlaceId(c.site) &&
                    (uint)c.mission<=(uint)Mission.Incursion && (c.mission!=Mission.Incursion || c.roster.TrueForAll(id=>PersonAt(id).foreigner)) && (uint)c.depth<=(uint)Descent.Exit && (c.depth==Descent.Road ||
                        c.mission==Mission.Dungeon && !c.royalOrder && c.waypoint==3) &&
                    (uint)c.pursuit<=Count && (!c.Pursuing || !c.roster.Contains(c.pursuit-1)),"一行");
            }
            for(int i=0;i<Data.encounters.Count;i++)
            {
                var battle=Data.encounters[i];
                Require(battle!=null && battle.id==i && ValidMembers(battle.left) && ValidMembers(battle.right) &&
                    battle.left.Length>0 && battle.right.Length>0,"戦闘");
            }
            foreach(var t in Data.deliberating)
            {
                Require(t!=null && (uint)t.who<Count && Reference(t.subject) && t.options!=null,"転機");
                foreach(int item in t.options)Require((uint)item<(t.career?Terms.Jobs.Length:Terms.Goals.Length),"転機の候補");
            }
            Require(Reference(Data.army.ruler) && Reference(Data.army.predecessor) &&
                ValidMembers(Data.army.contenders) && ValidMembers(Data.army.winners),"魔王軍");
        }
    }
}
