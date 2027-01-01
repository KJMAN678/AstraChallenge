using System;
using System.Linq;
using Lune;
using Lune.Play;

static partial class Program
{
    static void Stories()
    {
        var game=new Game(Scenario.Hearth);
        void Step(double seconds=0)=>game.Frame(seconds,1280,800);
        void Key(int key){game.Input(5,0,0,0,key);Step();}
        void Click(float x,float y){game.Input(1,x,y,0,0);game.Input(2,x,y,0,0);Step();}
        bool Has(string label)=>game.Hud.Exists(c=>c.text==label);
        void Choose(string label)
        {
            var hit=game.Hud.FirstOrDefault(c=>c.text==label);
            Check(hit.text!=null,"story button "+label);
            Click(hit.x+hit.w/2,hit.y+hit.h/2);
        }
        Step(1);
        var w=game.World;
        var father=w.PersonAt(3);var mother=w.PersonAt(7);
        var baby=w.PersonAt(15);var older=w.PersonAt(9);
        Check(older.age==4 && baby.age==0 && baby.favorite && baby.family==older.family,"two generations in the square");
        Check(Lune.Art.Indoors.Carried(w,baby,out var main) && main==mother,"carried by mother");
        var target=game.Position(baby);
        Click(target.X,target.Y);
        Check(game.Selected==baby.id,"select carried child independently");
        var first=older.pos;
        w.Go(father,Intent.Rest,Town.Exit);
        bool walking=false;
        for(int i=0;i<World.Hz*3;i++)
        {
            var p=older.pos;
            w.Step();
            Check(older.pos.Distance(p)<.091f && Town.Walkable(older.pos,w.PassableSites),"young child follows the path");
            walking|=older.moving;
        }
        Check(walking && older.pos.Distance(first)>1,"walks with guardian");
        for(int j=0;j<4;j++)w.Birth(mother,father);
        var youngest=w.Living.Last();
        game.Focus(mother.id,true);Key('i');Choose("家系図");
        Check(Has(older.name) && !Has(youngest.name),"first siblings");
        Choose("次へ");Check(Has(youngest.name) && !Has(older.name),"later siblings");
        Choose(youngest.name);Check(game.Selected==youngest.id,"youngest child biography");
        Key('n');Check(Has("小さな手") && Has("星渡りの大陸") && Has("教会の灯"),"story selection");
        Choose("教会の灯");Step(1);
        w=game.World;var alan=w.PersonAt(14);var priest=w.OnCall();
        Check(w.IsRealm && w.Destroyed(3) && w.Data.rescued==1 && priest!=null && w.MissingFee(alan)==21 &&
              w.RecoveryOf(alan)==RevivalStage.Church,"church opening");
        var litter=game.Position(alan);
        Click(litter.X,litter.Y);
        Check(game.Selected==14 && Has("アラン の救助") && !Has("21Gを負担して蘇生"),"observe without paying");
        Key(27);
        var hero=game.Position(w.Hero);
        game.Input(3,hero.X,hero.Y,0,0);Step();Choose("憑依");
        Click(litter.X,litter.Y);Choose("21Gを負担して蘇生");
        Check(alan.Alive && w.Wallet(alan).gold==0 && w.Wallet(w.Hero).gold==79 && w.Data.revivals==1 &&
              game.Following==14 && w.Possessing(alan) && !alan.manual && alan.Recalls(0,MemoryKind.Rescued),"pay and observe recovery");
        Key(27);
        var restored=Clone(w);Tick(restored,390);
        Check(restored.PersonAt(14).Alive && restored.Data.rebuilt>=1 && restored.Available(3),"life resumes, workshop rebuilt");
        Console.WriteLine("Stories • baby and guardian, child walking, family pagination, story menu, rescue litter, possession, aid and reconstruction passed");
    }
}
