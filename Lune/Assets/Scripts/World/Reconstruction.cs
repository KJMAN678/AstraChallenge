using System;
using System.Collections.Generic;

namespace Lune
{
    [Serializable] public sealed partial class Restoration
    {
        public int site,worker=-1;
        public bool expansion,loft;
        public long started,earliest,finish=-1;
    }
    public sealed partial class Purse
    {
        public int evacuatedFrom=-1;
        public Housing formerHousing;
    }
    public sealed partial class State
    {
        public ulong ruins;
        public int destroyed,rebuilt,collapses,resettlements;
        public bool abandoned;
        public List<Restoration> works=new List<Restoration>();
    }
    public sealed partial class Person
    {
        public int repairing=-1, defending=-1;
    }
    public sealed partial class World
    {
        public bool Destroyed(int building)=>building>=0 && building<Town.Houses.Length && (Data.ruins&(1UL<<building))!=0;
        public bool OpenRoute(Spot a,Spot b,List<Spot> points)=>Town.Route(a,b,points,PassableSites);
        // Rooms in the cutaway have their own destinations. Their occupants don't use
        // the hidden "inside" flag that ties an ordinary resident to a house.
        bool EvacuateCourt(Person p)
        {
            if(p.army || p.IsCreature || p.rescuing>=0 || p.repairing>=0 || p.defending>=0 ||
               p.act==Intent.Fallen || p.act==Intent.Battle)return false;
            bool here=Town.CourtAt(p.pos)==CastlePlan.Royal || Town.CourtAt(p.Ground)==CastlePlan.Royal;
            if(!here && (p.Reached || Town.CourtAt(p.target)!=CastlePlan.Royal))return false;
            NoLongerBusy(p);
            ClearPost(p);
            p.gathering=-1;p.togetherUntil=0;p.visit=-1;
            if(!here || p.Infant && !p.manual)
            {
                // Stop incoming visitors. Young children follow their carer out.
                SetAct(p,p.manual?Intent.Manual:Intent.Rest,1,"城には近づけない。");
                return true;
            }
            var rally=CastlePlan.Royal.gate+new Spot((p.id%5-2)*.92f,-.87f-p.id/5%2);
            var safe=Town.Nearest(rally,3,PassableSites);
            if(!Go(p,p.manual?Intent.Manual:Intent.Rest,safe,"南門から逃げよう！"))
                Go(p,p.manual?Intent.Manual:Intent.Rest,CastlePlan.Royal.gate);
            return true;
        }
        public bool Destroy(int building,Person aggressor)=>IsRealm && aggressor!=null && DamageSite(building,aggressor);
        bool DamageSite(int building,Person aggressor=null)
        {
            if(!Available(building))return false;
            bool raid=aggressor!=null;
            var witness=aggressor??PersonAt(Events.anchor)??Hero;
            var interrupted=Data.works.Find(job=>job.site==building && job.loft);
            if(interrupted!=null)
            {
                ReleaseBuilder(interrupted);
                Data.improvementFund=Math.Min(Settings.BuyHouse*3,Data.improvementFund+LoftCost);
            }
            Data.ruins|=1UL<<building;
            var house=Town.Houses[building];Data.destroyed++;
            var damage=new Restoration{site=building,started=Now,earliest=Now+Hz*115};
            Data.works.Add(damage);
            var shop=Shop(building);
            if(shop!=null)shop.closed=true;
            string reason=raid?"襲撃":EventNames[(int)Here];
            var entry=Note(Fact.Building,witness,$"{BuildingName(building)}が{reason}で崩れ落ちた。",shop==null?null:PersonAt(shop.owner));
            entry.place=house.Door;
            foreach(var wallet in Data.purses)
            {
                if(wallet.house!=building)continue;
                if(wallet.evacuatedFrom<0)
                {
                    wallet.evacuatedFrom=building;
                    wallet.formerHousing=wallet.housing;
                }
                wallet.house=Destroyed(0)?-1:0;
                wallet.housing=wallet.house<0?Housing.Own:Housing.Lodging;
                foreach(var resident in Data.people)
                {
                    if(resident.family!=wallet.id)continue;
                    resident.home=wallet.house<0?Town.Training:Town.At(Place.Inn);
                    if(!resident.Alive)continue;
                    resident.feeling=Feeling.Afraid;resident.moodUntil=Now+DayTicks;
                    if(raid)resident.Remember(aggressor.id,MemoryKind.Invaded,entry.id,Now);
                    resident.Think("家族はどこにいる？",Now);
                }
            }
            bool palace=building==(int)Place.Castle;
            if(palace && Court.royal.Active)EndCouncil(false,Court.royal.beat>=5);
            foreach(var p in Data.people)
            {
                if(!p.Alive ||p.party>=0||p.battle>=0)continue;
                if(palace && EvacuateCourt(p))continue;
                if(p.nursery && building==(int)Place.Nursery)p.nursery=false;
                if(p.inside!=building && p.targetPlace!=building && !(p.shop==building&&p.onDuty))continue;
                NoLongerBusy(p);
                SetAct(p,p.manual?Intent.Manual:Intent.Rest,3,"外へ逃げよう。");
            }
            if(!Data.abandoned && (Data.destroyed-Data.rebuilt>=6 || Destroyed((int)Place.Castle)&&Destroyed(0)&&Destroyed(3)))
            {
                Data.abandoned=true;Data.collapses++;
                var fallen=raid?Note(Fact.Raid,witness,"リュネの町は陥落し、生き残った人々が避難した。"):
                    Note(Fact.Outcome,witness,$"{RegionName}は{reason}で壊滅した。生き残った住人が避難を始めた。");
                fallen.place=Town.At(Place.Castle);
                foreach(var p in Data.people)
                {
                    if(p.army ||p.IsCreature||!p.Alive ||p.battle>=0||p.party>=0||p.manual||p.Infant)continue;
                    NoLongerBusy(p);
                    Go(p,Intent.Rest,Town.Nearest(Town.Training+new Spot(Random(-1,3),Random(-1.1f,1.1f))),"ここで立て直そう。");
                    p.next=Now+30*Hz;
                }
            }
            return true;
        }
        void ReleaseBuilder(Restoration job)
        {
            var assigned=PersonAt(job.worker);
            if(assigned!=null)
            {
                assigned.repairing=-1;
                if(assigned.act==Intent.Rebuild)SetAct(assigned,Intent.Rest,4,"形になってきた。");
            }
            Data.works.Remove(job);
        }
        public bool RestoreBuilding(int building,Person builder)
        {
            var job=Data.works.Find(w=>w.site==building);
            bool expansion=building==BuildingCount && job?.expansion==true;
            bool loft=job?.loft==true && MayConvert(building);
            if(!expansion && !loft && !Destroyed(building) || builder==null || !builder.Alive)return false;
            var h=Town.Houses[building];
            if(job!=null)ReleaseBuilder(job);
            if(loft)
            {
                Data.lofts|=1UL<<building;
                Note(Fact.Building,builder,$"{builder.name}たちが{h.name}の二階に新しい住まいを作った。").place=h.Door;
                HouseLodger(building);
                return true;
            }
            Recognise(builder,0,5);
            if(expansion)Data.newHomes++;
            else {Data.ruins&=~(1UL<<building);Data.rebuilt++;}
            var s=Shop(building);
            if(s!=null)s.closed=s.owner<0 || PersonAt(s.owner)?.Alive!=true;
            foreach(var wallet in Data.purses)
            {
                if(wallet.evacuatedFrom!=building)continue;
                wallet.house=building;wallet.housing=wallet.formerHousing;wallet.evacuatedFrom=-1;
                foreach(var p in Data.people)if(p.family==wallet.id)p.home=h.Door;
            }
            if(building==(int)Place.Castle && King!=null)MoveToCourt(King);
            RepairBlockedRoutes(h.Door);
            if(building==(int)Place.Castle)
            {
                // During the siege guards can seek temporary shelter in town.
                // When the barracks reopen, use the real route back to a bunk.
                foreach(var p in active)
                {
                    if(!Soldier(p) || p.battle>=0 || p.party>=0 ||
                       !(p.act==Intent.Sleep || p.act==Intent.Travel && p.plan==Intent.Sleep))continue;
                    NoLongerBusy(p);
                    CastleRoutine(p,Intent.Sleep);
                }
            }
            var item=Note(Fact.Building,builder,expansion?$"{builder.name}たちが{h.name}を新築した。":$"{builder.name}たちが{h.name}を建て直した。");
            item.place=h.Door;
            if(expansion)HouseLodger(building);
            if(Data.abandoned && !Destroyed((int)Place.Castle) && !Destroyed(0) && !Destroyed(3) && Data.destroyed-Data.rebuilt<=1)
            {
                Data.abandoned=false;Data.resettlements++;
                item=Note(Fact.Building,builder,(IsRealm?"リュネ":RegionName)+"に再び人が集まり、町が復興した。");item.place=Town.Fountain;
            }
            return true;
        }
        // A rebuilt house has a known door. Older saves may instead acquire
        // two whole castles at once, so find the nearest free floor locally.
        // Preserve any route and foot placement that remain valid.
        void RepairBlockedRoutes(Spot? door=null)
        {
            ulong sites=PassableSites;
            Spot Safe(Spot point)=>door??Town.Nearest(point,12,sites);
            bool Blocked(Spot from,List<Spot> path,int leg)
            {
                for(int i=leg;i<path.Count;i++)
                {
                    if(!Town.Clear(from,path[i],sites))return true;
                    from=path[i];
                }
                return false;
            }
            foreach(var p in Data.people)
            {
                if(p.HasApproach && (!Town.Walkable(p.Ground,sites) || Blocked(p.Ground,p.approach,p.leg)))
                {
                    p.ClearApproach();p.needsStop=true;
                }
                bool occupied=!Town.Walkable(p.pos,sites);
                if(!occupied && !Blocked(p.pos,p.path,p.waypoint))continue;
                if(occupied)p.pos=Safe(p.pos);
                var target=Town.Walkable(p.target,sites)?p.target:Safe(p.target);
                if(p.Reached || !p.MoveTo(target,sites))p.Stay();
            }
        }
        partial void RebuildTown()
        {
            if(Data.works.Count==0)return;
            for(int i=Data.works.Count-1;i>=0;i--)
            {
                var site=Data.works[i];if(Now<site.earliest)continue;
                var p=PersonAt(site.worker);
                if(p!=null)
                {
                    if(!p.CanWork || p.manual || p.act!=Intent.Rebuild ||p.party>=0 ||p.battle>=0)
                    {
                        p.repairing=-1;site.worker=-1;site.finish=-1;
                    }
                    else if(p.Reached)
                    {
                        if(site.finish<0)
                        {
                            site.finish=Now+Hz*(p.job==Profession.Smith?54:90);
                            p.Face(Town.Door(site.site)+new Spot(0,1));
                            p.Think(site.expansion?"もうすぐ屋根がかかる。":"みんなのために直そう。",Now);
                        }
                        if(site.finish<=Now)
                        {
                            if(RestoreBuilding(site.site,p))Wallet(p).Credit(24);
                        }
                    }
                    continue;
                }
                Person builder=null;
                foreach(var other in Data.people)
                {
                    if(other.army || !other.CanWork ||other.party>=0 ||other.battle>=0||other.manual ||other.rescuing>=0||
                       other.repairing>=0||other.defending>=0||other.nursing!=0||other.act==Intent.Shelter||other.onDuty || other.tired>=.82f||other.hunger>=.72f)continue;
                    if(other.job!=Profession.Smith && Now-site.earliest<90*Hz)continue;
                    if(other.job!=Profession.Smith && other.job!=Profession.Guard && Now-site.earliest<DayTicks/2)continue;
                    if(builder==null||other.forging>builder.forging)builder=other;
                }
                if(builder==null)continue;
                NoLongerBusy(builder);
                if(Go(builder,Intent.Rebuild,Town.Door(site.site),site.expansion?"家を建てに行こう。":"町を建て直さないと。"))
                {
                    site.worker=builder.id;builder.repairing=site.site;
                }
            }
        }
    }
}
