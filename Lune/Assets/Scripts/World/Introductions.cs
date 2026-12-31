namespace Lune
{
    public sealed partial class World
    {
        // Count the two timed openings in whole ticks. Passing 12.8f through
        // Ceiling can cost an extra tick on Mono when the product is widened.
        public const int PracticeTicks=128*Hz/10;
        const int ShowTicks=3235*Hz/100;
        const int ChapelSeconds=140;

        // Only autonomous marches wait for the opening. Life in the castles,
        // defensive posts and direct orders remain available from the first tick.
        internal bool OpeningUnderway=>Data.scene switch
        {
            Scenario.Council=>Now<CouncilSeconds*Hz,
            Scenario.Chapel=>Now<ChapelSeconds*Hz,
            Scenario.Succession=>Data.army.crowns==0,
            Scenario.Hearth=>Now<14*Hz,
            Scenario.Juggling=>Now<ShowTicks,
            Scenario.Sparring=>Now<PracticeTicks,
            Scenario.Hatchling=>Now<NestSeconds*Hz,
            Scenario.Legacy=>Now<60*Hz,
            Scenario.Expedition=>!Data.living || Party(Hero) is {mission:Mission.Dungeon} group &&
                group.started<=45*Hz && Now<=group.due,
            _=>!Data.living
        };

        // Only the initial conditions are preset. The same rules handle every later choice.
        void SparringOpening()
        {
            Data.living=true;
            Hero.pos=Town.Mark(0);
            Hero.Face(Hero.pos+new Spot(.42f,.964f));
            SetActTicks(Hero,Intent.Train,PracticeTicks);
            Hero.onDuty=true;
            Note(Fact.Work,Hero,"レオンは稽古場の大剣を借り、両手で柄を握った。");
        }

        void JugglingOpening()
        {
            Data.living=true;
            // Let Leon shop and train before his trip across the square. This
            // keeps the bridge approach clear during the high throw.
            Hero.nextTrip=35*Hz;
            var bard=PersonAt(6);
            var stage=Town.Concert+new Spot(3.653f,.27f);
            bard.pos=stage;
            void Watch(int id,Spot offset)
            {
                var viewer=PersonAt(id);
                viewer.pos=Town.Nearest(stage+offset);
                SetAct(viewer,Intent.Rest,35);
                viewer.Face(stage);
            }
            Watch(9,new Spot(-1.002f,-1.409f));
            Watch(3,new Spot(1.467f,-1.252f));
            Watch(5,new Spot(-2.07f,-.58f));
            Watch(2,new Spot(2.26f,1.95f));
            SetActTicks(bard,Intent.Perform,ShowTicks);
            bard.onDuty=true;
            FaceAudience(bard);
            Note(Fact.Work,bard,"噴水の前でロッコが三つの輪を掲げた。ルカが身を乗り出した。",PersonAt(9));
        }
        void FamilyOpening()
        {
            Data.living=true;
            var father=PersonAt(3);var mother=PersonAt(7);var elder=PersonAt(9);
            father.pos=new Spot(-1.15f,-1.24f);
            mother.pos=new Spot(-2.26f,-1.09f);
            elder.pos=new Spot(-.58f,-1.54f);elder.age=4;elder.guardian=father.id;
            father.Face(mother.pos);mother.Face(father.pos);elder.Face(mother.pos);
            mother.onDuty=false;
            SetAct(father,Intent.Rest,11,"ルカ、赤ちゃんに会ってみるかい？");
            SetAct(mother,Intent.Rest,14,"ほら、目を開けたよ。");
            SetAct(elder,Intent.Care,1,"ぼくがお兄ちゃん？");
            var baby=Birth(mother,father);
            baby.pos=mother.pos;baby.inside=-1;baby.favorite=true;baby.guardian=mother.id;
            SetAct(baby,Intent.Care,0);
            father.nextWork=mother.nextWork=96*Hz;
            Note(Fact.Parent,elder,$"{elder.name}は{baby.name}の小さな手に触れた。",baby);
        }
        void ChapelOpening()
        {
            Data.living=true;
            var guard=PersonAt(14);
            var priest=PersonAt(4);
            Spot porch=Town.At(Place.Church);
            Note(Fact.Raid,guard,"東門での戦いで、アランの守備隊は全滅した。",Ruler);
            Die(guard,Cause.Combat);
            guard.favorite=true;guard.carrier=Hero.id;Hero.rescuing=guard.id;
            Hero.pos=Town.Nearest(porch+new Spot(-.27f,-1.11f));
            priest.pos=Town.Nearest(porch+new Spot(1.59f,-.53f));
            BringToChurch(guard,Hero);
            Hero.Face(porch+new Spot(-1.5f,-.63f));priest.Face(Hero.pos);
            SetAct(Hero,Intent.Rest,ChapelSeconds,"あと"+MissingFee(guard)+"Gあれば、アランを救える。");
            SetAct(priest,Intent.Pray,160,"教会で待っています。");
            priest.onDuty=true;
            Hero.nextTrip=180*Hz;
            Data.army.attacks=1;Data.army.nextCouncil=420*Hz;
            Destroy((int)Place.Weapon,Ruler);
            UpdatePopulation();
        }
    }
}
