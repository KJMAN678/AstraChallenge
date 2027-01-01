using System;

namespace Lune
{
    public sealed partial class World
    {
        public const int ShellSeconds=5, NestSeconds=17;
        public static readonly Spot ShellMark=CastlePlan.Nest+new Spot(.08f,.73f);
        public static readonly Spot HatchMark=CastlePlan.Nest+new Spot(.804f,1.21f);
        public static readonly Spot KeeperMark=CastlePlan.Nest+new Spot(-1.45f,.48f);
        public float NestTime=>!IsRealm || Court.crack<0?float.NegativeInfinity:(Now-Court.crack)/(float)Hz;
        public bool NestActive=>NestTime>=-90 && NestTime<NestSeconds;
        bool FreeToMeet(Person p)=>p!=null && !p.Sick && p.nursing==0 && !p.foreigner && p.act!=Intent.Shelter && p.CanFight && !p.manual && !p.Infant && p.battle<0 && p.party<0 &&
            p.rescuing<0 && p.taming<0 && p.defending<0 && p.repairing<0 && !IsContestant(p) && !p.training &&
            p.posting==Posting.Free && p.gathering<0 && p.act!=Intent.Nest && p.act!=Intent.Council && p.act!=Intent.Coronation &&
            p.act!=Intent.Audience && p.act!=Intent.Mess;
        void PrepareNest(bool opening)
        {
            var court=Court;
            court.nextEgg=Now+Hz*48;
            var mother=PersonAt(court.dragon);
            if(NestActive)return;
            if(mother?.Alive!=true || !mother.army || mother==Ruler)
            {
                mother=active.Find(b=>b.form==BeastKind.Dragon && b.army && b.Alive && b.age>=3 && b!=Ruler);
                if(mother==null)return;
                court.dragon=mother.id;
            }
            // This nest raises one brood at a time. Tamer-initiated eggs have their own timers.
            if(!opening && active.Exists(child=>child.Alive && child.mother==mother.id && child.age<3))return;
            Person keeper=null;
            foreach(var p in active)
            {
                if(!IsKeeper(p) || p==Ruler || !FreeToMeet(p) || p.hatchAt>=0 || p.hunger>.8f || p.tired>.83f)continue;
                if(keeper==null || p.Regard(mother.id)>keeper.Regard(mother.id))keeper=p;
            }
            if(keeper==null || !Incubate(keeper))return;
            if(opening)keeper.hatchAt=Now+ShellSeconds*Hz;
            court.crack=keeper.hatchAt-ShellSeconds*Hz;
            court.nextEgg=Now+DayTicks*3;
            court.keeper=keeper.id;court.hatchling=-1;
            AttendNest();
        }
        void AttendNest()
        {
            if(!NestActive || NestTime< -34)return;
            var mother=PersonAt(Court.dragon);
            var keeper=PersonAt(Court.keeper);
            if(NestTime<ShellSeconds && (!IsKeeper(keeper) || keeper.hatchAt<0))
            {Court.crack=-1;return;}
            void Attend(Person p,Spot mark)
            {
                if(p==null || !p.Alive || p==Ruler || !p.army || p.manual || p.battle>=0 || p.party>=0)return;
                if(p.act!=Intent.Nest && FreeToMeet(p) && (p==mother || IsKeeper(p)) && NestTime<ShellSeconds)
                {
                    NoLongerBusy(p);
                    if(Go(p,Intent.Nest,mark))p.next=Court.crack+NestSeconds*Hz;
                }
                if(p.act==Intent.Nest && p.Reached)p.FaceFromStop(NestTime>7?HatchMark:CastlePlan.Nest);
            }
            Attend(mother,CastlePlan.Lair);Attend(keeper,KeeperMark);
            if(keeper?.act==Intent.Nest && NestTime==1)keeper.Think("ほら、動いた……！",Now);
            if(keeper?.act==Intent.Nest && NestTime==10)keeper.Think("よく頑張ったね。",Now);
        }
        void HatchDragon(Person keeper)
        {
            var b=SpawnBeast(YoungBeast(++Data.army.eggs,0),ShellMark,1,true);
            var mother=PersonAt(Court.dragon);
            b.age=0;b.form=BeastKind.Dragon;b.speciesName="幼竜";b.mother=Court.dragon;
            Court.hatchling=b.id;
            Bond(keeper,b,Approach.Hatch);
            b.home=HatchMark;
            Link(b,mother,94);
            var e=Note(Fact.Birth,b,$"黒曜城で{mother?.name}の卵がかえり、幼竜{b.name}が生まれた。",mother);
            e.third=keeper.id;
            if(mother!=null)
            {
                mother.Remember(b.id,MemoryKind.Parent,e.id,Now);
                b.Remember(mother.id,MemoryKind.Childhood,e.id,Now);
            }
            Go(b,Intent.Nest,HatchMark);
            b.speed=.38f;b.startWalking=Now+Hz*2;b.next=Court.crack+Hz*NestSeconds;
            b.Face(CastlePlan.Lair);b.nextRoam=b.next;
        }
        bool WatchingEgg(Person p)
        {
            if(p.act!=Intent.Nest)return false;
            if(!NestActive || Now>=p.next)
            {
                if(p==PersonAt(Court.hatchling))p.speed=1.32f;
                SetAct(p,Intent.Rest,1);return false;
            }
            if(p.Reached && p.id==Court.hatchling)p.Face(CastlePlan.Lair);
            return true;
        }
    }
}
