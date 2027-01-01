using System;
using System.Collections.Generic;

namespace Lune
{
    public enum Housing { Own, Rent, Lodging }
    public enum TradeGood { Sword, Groceries, Ration, Armour, Remedy, SteelBlade, SteelPlate, MoonBlade, MoonPlate }
    public enum WhenClosed { Wait, TryAnother, ComeBack }
    public enum Talent { None, Defender, Spark, Craft, Bond, Fortune }
    public enum Skill { Parry, HeavyCut, Publish, Bargain, Fire, Frost, Heal, Return, Hold, Intercept, Command, Bond, Charm, Haste, Temper, Masterwork, Sunblade, Aegis }
    public enum Feeling { Calm, Happy, Grateful, Worried, Afraid, Angry, Grief, Inspired }

    public sealed partial class Purse
    {
        public Housing housing;
        public int house=-1, pantry, expensesDue, rentPaid;
    }

    public sealed partial class Person
    {
        public int[] experience=new int[Terms.Jobs.Length];
        public int[] traits={100,60,10,10,10,10,10,10,10,10,5,5,5,5,5,5};
        public int maxHP=>traits[0];
        public int maxMP=>traits[1];
        public int strength=>traits[2];
        public int vitality=>traits[3];
        public int agility=>traits[4];
        public int intellect=>traits[5];
        public int spirit=>traits[6];
        public int dexterity=>traits[7];
        public int charm=>traits[8];
        public int luck=>traits[9];
        public int trade=>traits[10];
        public int forging=>traits[11];
        public int cooking=>traits[12];
        public int handling=>traits[13];
        public int leadership=>traits[14];
        public int sociability=>traits[15];
        public int completedTraining, learned;
        public int targetPlace=-1, inside=-1, companion=-1;
        public int tasks, meals, sleeps, talks, baths, visits, playTimes, hugs, waits, backLater, elsewhere;
        public int shop=-1, goodsCrafted, savings, lastWorkDay=-1, lastMealDay=-1;
        public float diligence=.57f, curiosity=.5f, extraversion=.5f;
        public bool hasArmour, campingKit, onDuty, army;
        public long nextWork, nextSupply, nextTrip, nextBirthday, lastDecision, nextTraining;
        public Profession aspiring;
        public bool training,wantsJob,apprentice;
        public Intent plan;
        public TradeGood shopping;
        public Feeling feeling;
        public Talent talent;
        public long moodUntil;
        public int remedies,loot,travelRations;
        public string Traits
        {
            get {
                var labels=new List<string>();
                if(courage>=.69f)labels.Add("勇敢");else if(courage<.36f)labels.Add("慎重");
                if(thrift>=.67f)labels.Add("倹約家");else if(thrift<.33f)labels.Add("気前がいい");
                if(empathy>=.67f)labels.Add("思いやり");
                if(extraversion>=.68f)labels.Add("社交的");else if(extraversion<.33f)labels.Add("物静か");
                if(curiosity>=.70f)labels.Add("好奇心旺盛");
                if(diligence>=.73f)labels.Add("働き者");
                if(labels.Count==0)labels.Add("おだやか");
                return string.Join("・",labels);
            }
        }
        public bool Adult=>age>=18;
        public bool Alive=>act!=Intent.Dead && act!=Intent.Abroad;
        public bool IsCreature=>species==Species.Wildlife || species==Species.Monster;
        public bool CanWork=>Alive && Adult && !IsCreature && !apprentice && act!=Intent.Fallen && !Sick && !foreigner;
    }

    public static class Settings
    {
        public static readonly int[] Prices={80,5,8,68,12,118,94,160,134};
        public static readonly string[] Goods={"鉄の剣","食材","携帯食","胸当て","薬草","鋼の剣","鋼の胸当て","月白の剣","月白の鎧"};
        public static readonly string[] SkillNames={"受け流し","剛剣","呼び込み","値切り","火の矢","氷の槍","癒やし","蘇生",
            "盾の構え","かばう","合図","心を結ぶ","軽業","声援","焼き入れ","名工の一打","暁の剣","仲間の加護"};
        public static readonly string[] Moods={"穏やか","うれしい","感謝","心配","恐れ","怒り","悲しみ","ひらめき"};
        public static readonly string[] Attributes={"HP","MP","筋力","耐久力","素早さ","知力","精神力","器用さ","魅力","運","商才","鍛冶","調理","育成","統率","社交"};
        public const int EmergencyMoney=160, DailyRent=6, Lodging=12, BuyHouse=310, Resuscitation=50, BusinessCapital=85;
        public const int NurseryFee=3, StapleReserve=3;
        public static string Activity(Intent intent)
        {
            switch(intent)
            {
                case Intent.Shelter:return "避難";
                case Intent.Infirm:return "療養";
                case Intent.Nurse:return "看病";
                case Intent.Abroad:return "帰国";
                case Intent.Tend:return "店番";
                case Intent.SeekSword:case Intent.Shop:case Intent.Pay:return "買い物";
                case Intent.Fit:return "装備を確認";
                case Intent.Eat:case Intent.Cook:return "食事";
                case Intent.Sleep:return "就寝";
                case Intent.Read:return "読書";
                case Intent.Toilet:return "お手洗い";
                case Intent.Bath:return "入浴";
                case Intent.Affection:return "大事な人と過ごす";
                case Intent.Social:case Intent.Meet:case Intent.Join:case Intent.Invite:return "会話";
                case Intent.Guard:case Intent.Patrol:return "見回り";
                case Intent.Play:return "気晴らし";
                case Intent.Study:return "魔法の研究";
                case Intent.Perform:return "芸を披露";
                case Intent.Care:return "子守り";
                case Intent.Forge:return "鍛冶仕事";
                case Intent.Pray:return "祈り";
                case Intent.Depart:case Intent.Explore:return "冒険";
                case Intent.Return:return "帰還";
                case Intent.Camp:return "野営";
                case Intent.Battle:case Intent.Duel:return "戦闘";
                case Intent.Rescue:return "救助";
                case Intent.Fallen:return "戦闘不能";
                case Intent.Dead:return "故人";
                case Intent.Train:case Intent.Change:return "修行";
                case Intent.March:return "行軍";
                case Intent.Council:return "軍議";
                case Intent.Coronation:return "戴冠式";
                case Intent.Nest:return "竜の孵化";
                case Intent.Audience:return "謁見";
                case Intent.Mess:return "会食";
                case Intent.Watch:return "拠点の守備";
                case Intent.Rebuild:return "家の再建";
                case Intent.Work:return "仕事";
                case Intent.Manual:return "憑依中";
                case Intent.Travel:return "移動中";
                default:return "ひと休み";
            }
        }
    }
    public sealed partial class State
    {
        public bool living;
        public int lastDay;
        public long nextDaily;
        public int closedVisits,imports,importsMoney,craftSales,shortages,shortStock,reliefMeals,foodBought,ateOut;
    }
}
