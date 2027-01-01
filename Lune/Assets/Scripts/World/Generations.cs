using System;
using System.Collections.Generic;

namespace Lune
{
    [Serializable] public sealed partial class Rules
    {
        public int[] lifespan={82,160,114,74,136,48,21};
        public float birthProbability=.011f,rareTalent=.054f,ancestorColour=.16f;
        public int maxResidentChildren=4;
    }
    public sealed partial class State
    {
        public Rules rules=new Rules();
        public int births,naturalDeaths,unions,lastBirthDay=-1;
    }
    public sealed partial class World
    {
        static readonly int[] Hairs={0x492c20,0xb68345,0x57352a,0x35211c,0x7b3725,0x301e30,0xd0b698};
        static readonly int[] Complexion={0x955739,0xba794f,0xd7976b,0xe09c77,0xe8b085,0xedbb9b};
        public void Appearance(Person p)
        {
            p.hair=p.id==0?0x683021:p.id==1?0x543022:p.id==2?0x83412a:Hairs[(p.id*13+9)%Hairs.Length];
            p.skinTone=p.species==Species.Demon?0xb17478:p.id==0?0xcd895c:p.id==1?0xe0a273:p.id==2?0xf3c099:
                Complexion[(p.id*7+1)%Complexion.Length];
            p.recessiveHair=Hairs[(p.id+3)%Hairs.Length];
            p.longevity=Math.Max(p.age+4,Data.rules.lifespan[(int)p.species]+(p.id*71%17-8));
        }
        int ChildCount(Person p)
        {
            int n=0;
            foreach(var child in Data.people)
                if(child.ChildOf(p.id))n++;
            return n;
        }
        void GeneticTraits(Person baby,Person a,Person b)
        {
            int pick(int x,int y)=>Choose(2)==0?x:y;
            var ancestor=PersonAt(a.mother)??PersonAt(a.father)??PersonAt(b.mother)??PersonAt(b.father);
            baby.hair=pick(a.hair,b.hair);
            baby.recessiveHair=pick(a.hair==baby.hair?a.recessiveHair:a.hair,b.hair==baby.hair?b.recessiveHair:b.hair);
            if(Data.Random01()<Data.rules.ancestorColour)
            {
                int latent=ancestor?.hair??pick(a.recessiveHair,b.recessiveHair);
                if(latent!=a.hair&&latent!=b.hair && latent!=0){baby.hair=latent;baby.inheritedPast=true;}
            }
            baby.skinTone=pick(a.skinTone,b.skinTone);
            baby.longevity=Data.rules.lifespan[(int)baby.species]+RandomInt(-8,8);
            float Blend(float x,float y)=>Math.Clamp((x+y)*.5f+Random(-.202f,.202f),.04f,.98f);
            baby.courage=Blend(a.courage,b.courage);baby.thrift=Blend(a.thrift,b.thrift);
            baby.diligence=Blend(a.diligence,b.diligence);baby.empathy=Blend(a.empathy,b.empathy);
            baby.extraversion=Blend(a.extraversion,b.extraversion);baby.curiosity=Blend(a.curiosity,b.curiosity);
            for(int i=2;i<16;i++)
                baby.traits[i]=Math.Clamp((a.traits[i]+b.traits[i])/2+RandomInt(-3,3),2,23);
            if(Data.Random01()<Data.rules.rareTalent)
            {
                baby.talent=(Talent)(1+Choose(5));
                baby.traits[baby.talent switch{
                    Talent.Defender=>3,Talent.Spark=>5,Talent.Craft=>11,Talent.Bond=>13,_=>9}]+=7;
            }
            baby.traits[0]=baby.hp=75+baby.vitality*3;baby.traits[1]=baby.mp=40+baby.intellect*3;
        }
        public Person Birth(Person mother,Person father)
        {
            if(mother==null||father==null||!mother.Adult||!father.Adult||mother==father||
               mother.IsCreature||father.IsCreature||!mother.Alive||!father.Alive||mother.spouse!=father.id ||father.spouse!=mother.id)return null;
            var preferred=Choose(2)==0?mother.job:father.job;
            if(preferred==Profession.Hero)preferred=Profession.Warrior;
            var child=AddResident(HouseholdName(Count,father),0,preferred,Choose(2)==0?mother.species:father.species,
                Choose(2)==0,mother.home,0,0,Dream.Family,mother.id);
            child.mother=mother.id;child.father=father.id;child.guardian=mother.id;
            child.royal=mother.royal || father.royal;
            child.born=Now;child.nextBirthday=Now+YearTicks;child.army=mother.army && father.army;
            child.spouse=-1;child.levels=new int[Terms.Jobs.Length];child.apprentice=true;child.inside=Wallet(mother).house;
            if(IsRealm && King!=null && AtPalace(mother) && King.family==child.family)
            {
                MoveToCourt(King);
                child.pos=mother.pos;child.Stay();child.inside=mother.inside;
            }
            GeneticTraits(child,mother,father);
            Link(child,mother,92);Link(child,father,88);
            var entry=Note(Fact.Birth,child,$"{mother.name}と{father.name}に{child.name}が生まれた。",mother);
            entry.third=father.id;
            foreach(var parent in new[]{mother,father})
            {
                parent.Remember(child.id,MemoryKind.Parent,entry.id,Now);
                parent.feeling=Feeling.Happy;parent.moodUntil=Now+Hz*168;
                child.Remember(parent.id,MemoryKind.Childhood,entry.id,Now);
                Reconsider(parent,Fact.Birth,child);
            }
            Data.births++;
            return child;
        }
        partial void FrontierDay()
        {
            if(Data.lastBirthDay==Day)return;
            Data.lastBirthDay=Day;
            int before=Count;
            for(int i=0;i<before;i++)
            {
                Person a=PersonAt(i);
                if(!a.Adult ||!a.Alive ||a.IsCreature || !a.female|| a.spouse<0||a.age>=46)continue;
                Person b=PersonAt(a.spouse);
                if(b==null||!b.Adult||!b.Alive || b.spouse!=a.id||b.female || !a.CanFight ||!b.CanFight)continue;
                a.birthRolls++;
                if(Data.Random01()<Data.rules.birthProbability && ChildCount(a)<Data.rules.maxResidentChildren)Birth(a,b);
            }
            KingdomDay();
        }
        partial void KingdomDay();
        public Profession FirstJob(Person p)
        {
            var parent=p.Adopted?PersonAt(p.adoptiveParents[0]):PersonAt(p.mother)??PersonAt(p.father);
            Profession inherited=parent?.job??p.job;
            if(inherited==Profession.Hero)inherited=Profession.Warrior;
            if(p.dream==Dream.Trade)return Profession.Merchant;
            if(p.dream==Dream.Read||p.talent==Talent.Spark)return Profession.Mage;
            if(p.dream==Dream.Adventure || p.dream==Dream.DefeatKing)return Profession.Warrior;
            if(p.dream==Dream.Protect)return Profession.Guard;
            if(p.talent==Talent.Craft)return Profession.Smith;
            return inherited;
        }
        partial void AgeUp(Person p)
        {
            if(p.age>=p.longevity && p.battle<0 && p.party<0)
            {
                if(p==King)WelcomeHeir(p);
                Die(p,Cause.Age);Data.naturalDeaths++;return;
            }
            if(p.IsCreature)
            {
                if(p.form==BeastKind.Dragon && p.age>=3)p.speciesName="琥珀竜";
                return;
            }
            if(p.age==6)
            {
                p.guardian=-1;p.nursery=false;p.speed=1.08f+p.diligence*.33f;SetAct(p,Intent.Rest,1);
            }
            if(p.age==13)
            {
                Dream idea=p.courage>.7f?Dream.Adventure:p.thrift>.75f?Dream.Trade:p.empathy>.72f?Dream.Family:Dream.Mastery;
                if(p.dream==Dream.Family)GiveDream(p.id,idea);
            }
            if(p.age==18)
            {
                p.apprentice=true;
                p.leavingHome=!p.army;
                if(p.legend==LegendOrigin.Birth && Awaken(p))return;
                ChooseVocation(p,FirstJob(p));
            }
        }
        partial void DeathInFamily(Person p)
        {
            foreach(var other in Data.people)
            {
                if(other==p||!other.Alive)continue;
                if(other.spouse==p.id ||other.partnerInLove==p.id ||other.family==p.family||other.Regard(p.id)>=72)
                {
                    other.Remember(p.id,MemoryKind.Farewell,Data.eventCount,Now);
                    other.feeling=Feeling.Grief;other.moodUntil=Now+DayTicks;
                    other.Think("また会いたかった。",Now);
                }
            }
            if(p.shop>=0)
            {
                var s=Shop(p.shop);
                if(s!=null&&s.owner==p.id){s.owner=-1;s.closed=true;}
            }
        }
        public Dream Reflect(Person p,Fact occasion)
        {
            if(occasion==Fact.Birth && p.empathy>.52f && p.courage<p.empathy+.175f)
                return p.job==Profession.Warrior||p.job==Profession.Guard?Dream.Protect:Dream.Family;
            if(occasion==Fact.Revive && p.courage<.5f)return Dream.Family;
            if(occasion==Fact.Skill && p.curiosity>.7f)return Dream.Mastery;
            return p.dream;
        }
        public void Reconsider(Person p,Fact occasion,Person other)
        {
            if(!p.Alive || p.Champion && p.dream==Dream.DefeatKing)return;
            bool pending=false;
            OfferDecision(p,other,occasion,ref pending);
            if(!pending)GiveDream(p.id,Reflect(p,occasion));
        }
        partial void OfferDecision(Person p,Person other,Fact occasion,ref bool pending);
        partial void SpecialDuty(Person p,ref bool handled)
        {
            if(p.Infant){ChildTime(p);handled=true;return;}
            MilitaryDuty(p,ref handled);
        }
        partial void MilitaryDuty(Person p,ref bool handled);
    }
}
