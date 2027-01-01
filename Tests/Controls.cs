using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Lune;
using Lune.Play;
using Lune.Art;

static partial class Program
{
    static void Controls()
    {
        const int width=1230,height=788;
        var g=new Game(Scenario.Morning);
        void Step(double s=0)=>g.Frame(s,width,height);
        void Mouse(int kind,float x,float y,float scroll=0)=>g.Input(kind,x,y,scroll,0);
        void Click(float x,float y){Mouse(1,x,y);Mouse(2,x,y);Step();}
        void Key(int key){g.Input(5,0,0,0,key);Step();}
        void Ring(Person p)
        {
            var screen=g.Position(p);
            Mouse(3,screen.X,screen.Y);Step();
            Check(g.MenuVisible && g.Selected==p.id,"picked "+p.name);
        }
        void Tap(string name)
        {
            var c=g.Hud.Find(item=>item.kind==1 && item.text==name);
            Check(c.text!=null,"button found "+name);
            Click(c.x+c.w*.5f,c.y+c.h*.5f);
        }
        Step(0);
        Check(g.Hud.Count==0 && !g.PanelVisible,"no initial HUD");
        foreach(var pt in new[]{(1,height/2),(width-1,height/2),(width/2,1),(width/2,height-1)})
        {
            Mouse(0,pt.Item1,pt.Item2);Step(.24);
            Check(!g.PanelVisible,"dwell threshold");
            Step(.015);
            Check(g.PanelVisible,"all four edges");
            var mid=g.Hud.First(c=>c.text=="2×");
            Mouse(0,mid.x+8,mid.y+8);Step(.6);Check(g.PanelVisible,"edge to panel");
            Tap("2×");Check(g.clock.Rate==2,"change time from controls");
            Tap("1×");Mouse(0,width/2,height/2);Step(.34);
            Check(!g.PanelVisible,"hide panel");
        }
        var a=g.World.Hero;
        Ring(a);Check(g.Hud.All(x=>x.text!="追跡"),"one control");Tap("憑依");Step(1.2);
        Check(g.Following==0 && !g.MenuVisible && g.World.Possessing(a) && !a.manual,"possession follows without interrupting");
        var follow=g.Position(a);
        Check(Math.Abs(follow.X-width/2)<2,"target centred");
        Key(' ');long start=g.World.Now;
        var zoom=g.Camera.height;
        Mouse(4,310,250,3);Step(.8);
        Check(g.Camera.height<zoom && g.World.Now==start,"zoom when stopped");
        Mouse(1,450,250);Mouse(0,600,300);Mouse(2,600,300);Step(.3);
        Check(g.Following<0 && g.World.Now==start && g.World.Possessing(a),"drag detaches camera only");
        Key('f');Check(g.Following==a.id,"return camera to controlled person");
        Key(27);Check(g.Following==-1 && !g.World.Possessing(a),"one key releases both");
        Key('c');Key('j');Step(1);
        Check(g.Hud.Any(c=>c.text=="世界年表") && start==g.World.Now,"records while paused");Key(27);

        foreach(int x in new[]{15,width-15})foreach(int y in new[]{15,height-15})
        {
            var center=g.Position(a);
            g.Camera.focus+=g.Camera.OnPlane(center.X/width,center.Y/height)-g.Camera.OnPlane((float)x/width,(float)y/height);
            Step();
            Ring(a);
            foreach(var item in g.Hud.Where(c=>c.kind<3))
                Check(item.x>=0 && item.y>=0 && item.x+item.w<=width && item.y+item.h<=height,"ring fits window");
            Key(27);
        }
        Key('c');Ring(a);Tap("お気に入り");
        Check(a.favorite,"favorite registered");
        Ring(a);Tap("夢を託す");Tap("町を守る");
        Check(a.dream==Dream.Protect && g.Hud.Any(c=>c.text=="町のしらせ"),"favorite goal notice");
        var where=g.Camera.focus;Step(6.1);
        Check(!g.Hud.Any(c=>c.text=="町のしらせ") && where==g.Camera.focus,"six real seconds no auto-jump");
        Ring(a);Tap("夢を託す");Tap("遠くへ冒険に出る");
        Tap("町のしらせ");Check(g.Following==0 && !a.manual && g.World.Possessing(a),"notification links while life continues");
        Ring(a);Tap("憑依解除");Check(g.World.Data.controlled<0 && g.Following<0,"release from ring");
        Ring(a);Tap("憑依");
        Check(g.World.Data.controlled==a.id && g.Following==a.id,"unified mode");
        Ring(a);Key(27);Check(g.World.Possessing(a) && !g.MenuVisible,"Esc closes menu first");
        Key('c');var vendor=g.Position(g.World.Seller);
        Click(vendor.X,vendor.Y);
        Check(g.Hud.Any(item=>item.text=="話しかける") && !a.hasSword,"clicking a vendor alone spends no money");
        Tap("鉄の剣を買う　"+g.World.Data.shop.price+"G");Key(' ');Step(8);
        Check(a.hasSword && a.equipped && g.World.Wallet(a).gold==20,"interact with seller while possessed");
        Key(27);Check(!a.manual && g.World.Data.controlled==-1 && a.equipped,"release retains gear");
        Step(40);
        Check(g.World.Data.atTrail && g.World.Data.shop.sales==1,"resume intent and no double purchase");
        Key('n');Tap("店主の外出");Check(g.World.Data.scene==Scenario.Errand && !g.World.Open,"switch scene");
        var m=g.World.Mage;var b=g.World.Seller;
        Check(g.World.Possess(m.id) && g.World.Possess(b.id) && b.manual && !m.manual,"single possession");
        g.World.Release();Step(45);
        Check(g.World.Data.atTrail,"seller returns");
        g.SetWorld(new World(Scenario.Village));Key(' ');
        var priest=g.World.PersonAt(4);var elna=g.World.PersonAt(7);
        var past=g.World.Note(Fact.Duty,priest,"鐘の祝祭の祈りをささげた。");
        for(int r=0;r<14;r++)g.World.Note(Fact.Work,g.World.Seller,"広場の記録"+r);
        g.World.Note(Fact.Crown,elna,"新しい君主が誕生した。");
        Step();Tap("町のしらせ");Check(g.Following==7,"crown notification target");
        Key('j');Tap("新しい君主が誕生した。");Tap("エルナ");Tap("家系図");Tap("アデルバート");
        Check(g.Selected==4,"life from family");
        Tap(past.line);Tap("世界年表で見る");
        Check(g.Hud.Any(c=>c.text==past.line)&&g.World.Now==0,"world entry remains visible from past timeline");
        var attack=g.World.Note(Fact.Raid,priest,"見張りが襲撃を知らせた。");
        attack.place=Town.At(Place.Forge);
        Key(27);Step();Tap("町のしらせ");
        Check(g.Following<0 && Math.Abs(g.Camera.focus.X-attack.place.x)<.02f,"raid opens the place, not the messenger");
        Key('p');Tap("子ども");Tap("ルカ");Check(g.Selected==9,"children filter");
        Key('n');Tap("リュネ王国");Key('k');
        Check(g.World.Count==75&&g.Hud.Any(c=>c.text=="黒曜城の魔王軍"),"interactive large town");
        Tap("相棒の世話");Tap("部隊に配属");Check(g.World.PersonAt(25).deployed,"post companion");
        Tap("同行に戻す");Check(!g.World.PersonAt(25).deployed,"recall companion");
        Tap("卵を温める");Check(g.World.PersonAt(11).hatchAt>0 && g.Following==11,"arrange incubation and follow tamer");
        Key('c');Key('i');
        Check(g.Selected==11 && g.World.Data.controlled==11,"inspection still refers to the tamer after centering");
        Key(27);Key(27);Key('c');Key('i');Tap("職歴・転職");Tap("魔王軍に志願");
        Check(!g.World.Hero.army,"enrolment confirmation");Tap("入隊する");Check(g.World.Hero.army,"voluntary admission");
        Key('n');Tap("黒曜の継承戦");Key('k');Tap("決闘場を見る");
        Check(Math.Abs(g.Camera.focus.X-Town.Arena.x)<.01f,"arena entrance");
        Key('l');Tap("オフ");Check(g.LocalEnabled,"opt in only");
        Tap("オン");Check(!g.LocalEnabled,"return to regular AI");Key(27);
        Console.WriteLine("Chronicle • notices, deep links, census and three generations passed");
        Console.WriteLine("Controls • 4 edges, 4 corners, real-time notices, resume, direct sale, pause, 2 scenes passed");
    }
}
