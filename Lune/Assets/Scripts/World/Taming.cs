using System;

namespace Lune
{
    public enum Approach { Befriend, Capture, Hatch }
    public sealed partial class Person
    {
        public bool deployed;
        public Approach origin;
        public long hatchAt=-1;
        public int coached, taming=-1;
        public Approach method;
    }
    public sealed partial class World
    {
        public bool IsKeeper(Person p)=>p!=null && p.CanWork && p.job==Profession.Tamer && p.army;
        public bool Tame(Person keeper,Person beast,Approach method)
        {
            if(!IsKeeper(keeper) || !keeper.CanFight || keeper.battle>=0 || keeper.party>=0 ||
               beast==null || keeper==beast || !beast.wild || !beast.CanFight || beast.species!=Species.Monster ||
               beast.battle>=0 || beast.manual || beast.raisedBy>=0 || beast.pos.Distance(keeper.pos)>2.9f ||
               method==Approach.Hatch || (uint)method>1)return false;
            if(method==Approach.Befriend)
            {
                if(beast.Regard(keeper.id)<47)
                {
                    if(keeper.food<=0 && !Wallet(keeper).Debit(4))return false;
                    if(keeper.food>0)keeper.food--;
                    beast.Regard(keeper,8+keeper.handling,Now);keeper.Regard(beast,7,Now);
                    beast.hunger=.08f;keeper.Think("もう少し仲良くなれそう。",Now);
                    if(beast.Regard(keeper.id)<47)return false;
                }
            }
            else if(beast.hp*2>beast.maxHP && keeper.handling+keeper.Level*2<beast.Level*3+4)return false;
            Bond(keeper,beast,method);
            return true;
        }
        void Bond(Person keeper,Person beast,Approach method)
        {
            beast.raisedBy=keeper.id;beast.deployed=false;beast.army=true;beast.wild=false;beast.origin=method;
            beast.home=Town.Pens;beast.dream=Dream.Protect;
            beast.nextRoam=Now+Hz*2;
            keeper.coached++;
            string line=method==Approach.Befriend?$"{beast.name}が{keeper.name}になつき、相棒になった。":
                method==Approach.Capture?$"{keeper.name}が{beast.name}を捕まえて仲間にした。":
                $"{keeper.name}が温めていた卵から{beast.name}が生まれた。";
            var e=Note(Fact.Tame,keeper,line,beast);
            Link(keeper,beast,method==Approach.Capture?37:87);
            keeper.Remember(beast.id,MemoryKind.Companion,e.id,Now);
            beast.Remember(keeper.id,MemoryKind.Companion,e.id,Now);
            SetAct(beast,Intent.Follow,2,"ずっと一緒。");
            keeper.Think("これからよろしく。",Now);
        }
        partial void TameInitially(Person tamer,Person beast)=>Bond(tamer,beast,Approach.Befriend);
        public bool AssignBeast(Person keeper,Person beast,bool toUnit)
        {
            if(!IsKeeper(keeper)||beast==null ||beast.raisedBy!=keeper.id || !beast.Alive || !beast.army ||
               beast.battle>=0 || beast.party>=0 ||beast==Ruler ||beast.deployed==toUnit || IsContestant(beast))return false;
            beast.deployed=toUnit;beast.nextRoam=Now;
            if(!beast.manual)Go(beast,Intent.Follow,Town.Nearest((toUnit?Town.Arena:keeper.pos)+new Spot(-1.05f,.11f)));
            Note(Fact.Duty,beast,toUnit?$"{beast.name}が黒曜城の部隊に配属された。":$"{beast.name}は相棒の{keeper.name}と暮らすことになった。",keeper);
            return true;
        }
        public bool Incubate(Person keeper)
        {
            if(!IsRealm || !IsKeeper(keeper) || keeper.hatchAt>=0 || keeper.battle>=0 || keeper.party>=0 ||
               ArmyStores(true)<6 || !Wallet(keeper).Debit(12))return false;
            UseStores(true,6,false);
            keeper.hatchAt=Now+World.Hz*90;keeper.Think("早く顔が見たいな。",Now);
            Note(Fact.Tame,keeper,$"{keeper.name}が飼育場で卵を温め始めた。");
            return true;
        }
        public Person NearestWild(Person keeper)
        {
            if(!IsKeeper(keeper))return null;
            float best=44;Person chosen=null;
            foreach(var p in Data.people)
            {
                if(!p.wild ||p.species!=Species.Monster ||!p.CanFight||p.manual||p.battle>=0)continue;
                float distance=p.pos.Distance(keeper.pos);
                if(distance>=best)continue;
                best=distance;chosen=p;
            }
            return chosen;
        }
        public bool SeekPartner(Person keeper,Approach method)
        {
            if(!IsKeeper(keeper) || keeper.taming>=0 || keeper.party>=0 || keeper.battle>=0 || IsContestant(keeper))return false;
            if(method==Approach.Hatch)return Incubate(keeper);
            var wild=NearestWild(keeper);
            if(wild==null)return false;
            NoLongerBusy(keeper);
            if(!Go(keeper,Intent.Hunt,Town.Nearest(wild.pos+new Spot(-1,0)),"少し近づいてみよう。"))return false;
            keeper.taming=wild.id;keeper.method=method;keeper.next=Now+18*Hz;
            return true;
        }
        bool HasSpecies(BeastKind form)
        {
            foreach(var beast in active)
                if(beast.army && beast.Alive && beast.IsCreature && beast.form==form)return true;
            return false;
        }
        void TendBeasts()
        {
            int before=active.Count,members=0;
            var host=Data.army;
            for(int i=0;i<before;i++)
            {
                var p=active[i];
                if(p.army)members++;
                if(p.hatchAt>=0 && p.hatchAt<=Now && IsKeeper(p))
                {
                    p.hatchAt=-1;
                    if(Court.keeper==p.id && Court.crack>=0 && Court.crack+ShellSeconds*Hz==Now)HatchDragon(p);
                    else
                    {
                        var b=SpawnBeast(YoungBeast(++host.eggs,0),Town.Pens,1,true);
                        b.age=0;
                        // A keeper can restore an empty habitat from a new egg.
                        // No member is resurrected or re-labelled after joining.
                        if(!HasSpecies(BeastKind.Dragon))
                        {
                            b.form=BeastKind.Dragon;b.speciesName="幼竜";b.female=true;
                            Note(Fact.Birth,b,$"{p.name}が育てた卵から、幼竜{b.name}がかえった。",p);
                        }
                        else if(!HasSpecies(BeastKind.Wing)){b.form=BeastKind.Wing;b.speciesName="月羽鳥";}
                        Bond(p,b,Approach.Hatch);
                    }
                }
                if(p.taming<0)continue;
                var target=PersonAt(p.taming);
                if(p.act!=Intent.Hunt || target==null || !target.wild ||!target.CanFight || p.next<=Now)
                {
                    p.taming=-1;
                    if(p.act==Intent.Hunt)SetAct(p,p.manual?Intent.Manual:Intent.Rest,1,"今回は見送ろう。");
                }
                else if(p.pos.Distance(target.pos)<2.68f)
                {
                    if(Tame(p,target,p.method) || p.method==Approach.Capture)
                    {
                        p.taming=-1;SetAct(p,p.manual?Intent.Manual:Intent.Rest,1);
                    }
                }
                else if(p.Reached)p.MoveTo(Town.Nearest(target.pos+new Spot(-.78f,0)));
            }
            if(host.nextTraining>Now)return;
            host.nextTraining=Now+Hz*RandomInt(135,230);
            bool needDragon=!HasSpecies(BeastKind.Dragon);
            if(members>=11 && !needDragon || members>=15)return;
            foreach(var p in active)
            {
                if(!IsKeeper(p)||p.manual ||p.party>=0||p.battle>=0||p.taming>=0||IsContestant(p)||p==Ruler||p.onDuty)continue;
                int alive=0;
                foreach(var b in active)if(b.Alive && b.raisedBy==p.id)alive++;
                if(alive>=3 && !needDragon || p.hatchAt>=0)continue;
                Approach method=needDragon?Approach.Hatch:(Approach)(host.training%3);
                if(method!=Approach.Hatch && NearestWild(p)==null)method=Approach.Hatch;
                if(SeekPartner(p,method)){host.training++;break;}
            }
        }
    }
}
