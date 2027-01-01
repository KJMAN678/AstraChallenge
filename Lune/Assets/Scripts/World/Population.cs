using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        bool MarketStory=>Data.scene<Scenario.Village;
        // Once a short market opening ends, its residents also need ordinary
        // vacancies, housing and new neighbours to recover from casualties.
        public bool IsTown=>!MarketStory || Data.living;
        public int Count=>Data.people.Count;
        static readonly string[] GivenNames={
            "ツバキ","ノア","ヤン","ヘレナ","リュカ","カスパル","エダ","オリバー","イリス","アデル",
            "イヴ","ハンナ","ヨハン","アルト","レミ","イスカ","オルガ","フラン","カイ","ネリ",
            "フレイヤ","セオ","オスカー","ティナ","イサク","マノン","フィン","アレン","ラウラ","ルーン",
            "シルヴァ","ロラン","エリカ","ネロ","カレン","ソフィ","フィオナ","シグ","ローザ","アッシュ",
            "イアン","ソラ","ハンス","ネイト","アーニャ","ミーナ","ネヴィン","アスター","ラフ","カトリ",
            "エリン","リオ","オリガ","フーゴ","クレア","メイ","ランス","ノエル","アーサー","シエナ",
            "エミル","フェイ","ユノ","マリー","ペトラ","ラズ","ロシュ","ソル","リン","エディ"};
        string NameFor(int id)
        {
            if(id>=GivenNames.Length && Region>0 || id>=GivenNames.Length+15)return HouseholdName(id);
            if(Region>0)return GivenNames[(Region*13+id)%GivenNames.Length]+"・"+KinNames[Region];
            return GivenNames[Math.Max(0,id-15)];
        }
        float Random(float low,float high)=>low+(high-low)*Data.Random01();
        int Choose(int length)=>(int)(Data.Roll()%(uint)length);
        void Decorate(Person p)
        {
            p.army=p.job==Profession.Tamer;p.aspiring=p.job;p.nextBirthday=Now+YearTicks;
            if(p.id>2)
            {
                p.empathy=Random(.21f,.98f);p.courage=Random(.2f,.96f);p.thrift=Random(.11f,.95f);
                p.speed=Random(1.08f,1.41f);
                p.levels[(int)p.job]=p.Adult?2+Choose(8):0;
            }
            for(int j=2;j<p.traits.Length;j++)p.traits[j]=3+Choose(10);
            int emphasis=p.job switch{
                Profession.Warrior=>2,Profession.Merchant=>10,Profession.Mage=>5,
                Profession.Priest=>6,Profession.Guard=>3,Profession.Tamer=>13,Profession.Smith=>11,_=>15};
            p.traits[emphasis]+=6;
            p.traits[0]=75+p.traits[3]*3;p.traits[1]=40+p.traits[5]*3;
            p.hp=p.maxHP;p.mp=p.maxMP;
            p.curiosity=Random(.18f,.97f);p.diligence=Random(.33f,.97f);p.extraversion=Random(.18f,.96f);
            p.hunger=Random(.07f,.69f);p.tired=Random(.04f,.41f);p.bored=Random(.08f,.58f);
            p.dirty=Random(.06f,.55f);p.bladder=Random(.06f,.56f);p.lonely=Random(.07f,.61f);p.homesick=Random(.04f,.51f);
            if(p.Adult){p.completedTraining|=1<<(int)p.job;Learn(p);}
            p.campingKit=p.job==Profession.Warrior ||p.job==Profession.Tamer;
        }
        public Person AddResident(string name,int age,Profession job,Species kind,bool female,Spot pos,int house,
                                  int savings,Dream dream,int familyOf=-1)
        {
            var p=Create(Region>0 && Count<15?NameFor(Count):name,job,Town.Nearest(pos,3),savings,dream);
            p.age=age;p.species=kind;p.female=female;
            if(familyOf>=0)
            {
                var other=PersonAt(familyOf);p.family=other.family;
                Data.purses.RemoveAt(Data.purses.Count-1);p.home=other.home;
            }
            else MoveHouse(p,house,house==0?Housing.Lodging:Housing.Own,false);
            Decorate(p);Appearance(p);
            SetAct(p,Intent.Rest,Random(.1f,4.5f));p.Face(Town.Fountain);
            return p;
        }
        void AddPriest(Spot position)
        {
            int home=FreeFloor(23)>=0?23:Math.Max(0,EmptyHouse());
            var priest=AddResident("アデルバート",51,Profession.Priest,Species.Human,false,position,home,110,Dream.Protect);
            priest.levels[(int)Profession.Priest]=6;Learn(priest);
        }
        partial void InitialiseWorld()
        {
            if(Region>0)
            {
                Data.living=true;
                Hero.name=NameFor(0);Seller.name=NameFor(1);Mage.name=NameFor(2);
            }
            Data.lastDay=Day;Data.nextDaily=DayTicks-Morning*Hz;
            MoveHouse(Hero,7,Housing.Own,false);MoveHouse(Seller,3,Housing.Own,false);MoveHouse(Mage,6,Housing.Own,false);
            Decorate(Hero);Decorate(Seller);Decorate(Mage);
            Seller.shop=(int)Place.Weapon;Data.shop.owner=Seller.id;
            Data.shop.building=Seller.shop;
            if(MarketStory){SeedKingdom();return;}
            var smith=AddResident("ブルーノ",39,Profession.Smith,Species.Dwarf,false,new Spot(-1.07f,-2.13f),4,121,Dream.Mastery);
            AddPriest(new Spot(1.13f,3.35f));
            AddResident("カトリナ",27,Profession.Guard,Species.Human,true,new Spot(4.21f,.63f),8,77,Dream.Protect);
            AddResident("ロッコ",22,Profession.Bard,Species.Beastfolk,false,new Spot(2.65f,-1.66f),0,105,Dream.Friends);
            var baker=AddResident("エルナ",35,Profession.Merchant,Species.Human,true,AtShop(2),4,0,Dream.Family,smith.id);
            var goods=AddResident("フェリクス",30,Profession.Merchant,Species.Elf,false,AtShop(16),21,210,Dream.Trade);
            var child=AddResident("ルカ",8,Profession.Smith,Species.Dwarf,false,new Spot(-2.66f,-2.53f),4,0,Dream.Friends,smith.id);
            var warrior=AddResident("セリス",32,Profession.Warrior,Species.Elf,true,new Spot(-6.61f,-1.7f),25,124,Dream.Adventure);
            AddResident("ダリオ",26,Region>0?Profession.Guard:Profession.Tamer,Species.Demon,false,new Spot(15.88f,.9f),9,88,Dream.Mastery);
            AddResident("ニノ",23,Profession.Mage,Species.Elf,false,new Spot(2.93f,4.19f),24,103,Dream.Read);
            var armour=AddResident("グリタ",43,Profession.Merchant,Species.Dwarf,true,AtShop(15),20,222,Dream.Trade);
            AddResident("アラン",28,Profession.Guard,Species.Beastfolk,false,new Spot(-9.39f,-.88f),22,29,Dream.Family);
            OpenShop(baker,2);OpenShop(goods,16);OpenShop(armour,15);
            foreach(var p in new[]{baker,goods,armour})
            {
                SetAct(p,Intent.Tend,Random(45,104));p.onDuty=true;p.Face(p.pos+new Spot(0,-1));
            }
            smith.goodsCrafted=2;warrior.courage=.74f;warrior.nextSupply=Hz*35;
            foreach(var soldier in Data.people)if(soldier.job==Profession.Guard) soldier.hasSword=soldier.equipped=true;
            Hero.hunger=.21f;Mage.tired=.19f;Seller.tired=.26f;Seller.hunger=.34f;
            SetAct(Seller,Intent.Tend,69);Seller.onDuty=true;
            SetupFamilies(smith,baker,child);
            SeedRegion();
            // Keep the newborn in its original family and at the same ID as in
            // previous releases. The castle residents follow the local cast.
            if(Data.scene==Scenario.Hearth)FamilyOpening();
            if(IsRealm)SeedKingdom();
            if(Data.scene==Scenario.Sparring){SparringOpening();return;}
            if(Data.scene==Scenario.Juggling){JugglingOpening();return;}
            if(Data.scene==Scenario.Hearth)return;
            if(Data.scene==Scenario.Chapel){ChapelOpening();return;}
            Note(Fact.Arrival,Seller,IsRealm?"鐘の音とともに、町と二つの城で一日が始まった。":$"{RegionName}の市場に、朝日が差し込んだ。");
        }
        partial void SeedRegion();
        partial void SetupFamilies(Person a,Person b,Person child);
        partial void RestoreWorld()
        {
            if(Data.nextDaily<=0)Data.nextDaily=(Day+1L)*DayTicks-Morning*Hz;
            if(Data.shop.building<0){Data.shop.owner=1;Data.shop.building=3;Seller.shop=3;}
            foreach(var p in Data.people)
            {
                if(p.nextBirthday<=0)p.nextBirthday=p.born+YearTicks;
                // The first eight occupations retain their previous indices.
                if(p.levels?.Length==8 && p.experience?.Length==8 && (uint)p.job<8)
                {
                    Array.Resize(ref p.levels,Terms.Jobs.Length);
                    Array.Resize(ref p.experience,Terms.Jobs.Length);
                }
                if(p.levels==null ||p.levels.Length!=Terms.Jobs.Length || (uint)p.job>=Terms.Jobs.Length || p.traits==null||p.traits.Length!=16 ||
                   p.experience==null ||p.experience.Length!=Terms.Jobs.Length ||(uint)p.act>(uint)Intent.Coronation || (uint)p.species>6 ||(uint)p.dream>=Terms.Goals.Length || p.targetPlace>=Town.Houses.Length)
                    throw new ArgumentException("住人のデータが読み込めません");
            }
        }
        public bool MoveHouse(Person p,int id,Housing arrangement,bool charge=true)
        {
            if(p==null || !Available(id) || (id!=0 && !Town.IsHome(id)))return false;
            if(arrangement==Housing.Lodging != (id==0))return false;
            var funds=Wallet(p);
            int cost=arrangement==Housing.Own?Settings.BuyHouse:arrangement==Housing.Rent?Settings.DailyRent:Settings.Lodging;
            int floor=id==0?0:FreeFloor(id,p.family);
            if(charge)
            {
                if(floor<0 || !funds.Debit(cost))return false;
                funds.rentPaid+=cost;
            }
            funds.evacuatedFrom=-1;funds.house=id;funds.housing=arrangement;funds.upstairs=floor==1;
            foreach(var other in Data.people)if(other.family==p.family)other.home=Town.Door(id);
            if(charge)Note(Fact.Move,p,$"{p.name}の世帯が{Address(funds)}に引っ越した。");
            return true;
        }
    }
}
