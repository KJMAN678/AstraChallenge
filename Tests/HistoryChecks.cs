using System;
using System.Linq;
using Lune;
using Lune.Play;

static partial class Program
{
    static void YearbookChecks()
    {
        var g=new Game(Scenario.Continent);
        var w=g.World;
        void Frame()=>g.Frame(0,800,530);
        void Key(int c){g.Input(5,0,0,0,c);Frame();}
        bool Has(string s)=>g.Hud.Any(i=>i.text==s);
        void Tap(string s)
        {
            var label=g.Hud.FirstOrDefault(item=>item.kind==1 && item.text==s);
            Check(label.text!=null,"yearbook control "+s);
            for(int i=1;i<=2;i++)g.Input(i,label.x+label.w*.5f,label.y+label.h*.5f,0,0);
            Frame();
        }
        var a=w.Towns[4];var b=w.Towns[14];
        b.Hero.favorite=true;
        var ea=a.Note(Fact.Birth,a.Hero,"泉の町で家族が増えた。");
        var eb=b.Note(Fact.Birth,b.Hero,"紅葉の丘で家族が増えた。");
        Check(ea.time==eb.time && ea.id==eb.id && a.Hero.id==b.Hero.id,"matching local identifiers");
        Check(w.Possess(0),"local observer in control");
        Key(' ');Key('j');Tap("家族");
        Check(Has(ea.line)&&Has(eb.line),"same local ID shown twice in different towns");
        Tap("お気に入り");
        Check(Has(eb.line)&&!Has(ea.line),"a favourite in another town");
        Tap(eb.line);
        Check(g.World==w && w.Hero.manual && Has(b.Hero.name) && !Has(a.Hero.name),"remote reading leaves local control intact");
        Tap("世界年表で見る");
        Check(Has(eb.line)&&!Has(ea.line),"return to filtered list");
        Tap("すべての町  ▾");Tap(a.RegionName);Tap("家族");
        Check(Has(ea.line)&&!Has(eb.line)&&w.Hero.manual,"one town filter");
        var later=a.Note(Fact.Birth,a.Mage,"新しい家族が生まれた。");
        Frame();Check(Has(later.line),"open year gains new records");
        Tap(ea.line);Tap(a.Hero.name);
        Check(g.World==a && g.Selected==a.Hero.id && Has(ea.line) && !w.Hero.manual && g.clock.Rate==0,"transfer only on explicit life link");
        Key(27);
        foreach(var city in w.Towns)city.Data.tick=World.YearTicks-World.Morning*World.Hz-1;
        var old=a.Note(Fact.Building,a.Hero,"古い年の最後の一軒。");
        foreach(var city in w.Towns)city.Data.tick++;
        var modern=b.Note(Fact.Building,b.Hero,"新年に建った家。");
        Key('j');Tap("町の変化");
        Check(Has(modern.line)&&!Has(old.line),"include exact first tick of this year");
        Tap("前年");Check(Has(old.line)&&!Has(modern.line),"past year excludes next tick");
        Tap("今年");Tap(modern.line);Tap("今の現地を見る");
        Check(g.World==b && !g.MenuVisible && g.Following==-1 && g.clock.Rate==0 && Math.Abs(g.Camera.focus.X-modern.place.x)<.01f,"remote world event jumps to precise spot");
        var p=b.Hero;var other=b.PersonAt(3);
        var wrong=b.Note(Fact.Word,b.Mage,"別の二人の会話。",other);
        p.Remember(other.id,MemoryKind.Talk,wrong.id,b.Now);
        g.Focus(p.id,true);Key('j');Key(27);
        g.StartPreview(0,"","person",800,530);Frame();Tap("思い出");
        Check(!Has("記録"),"ignore unrelated meeting link in previous save files");
        var talk=b.Note(Fact.Word,p,"本当の出会い。",other);
        p.memories.Last().entry=talk.id;Frame();
        Tap("記録");Check(Has(talk.line),"a valid conversation still links to the exact event");
        Console.WriteLine("Almanac • same time and ID in two of 16 towns, favourites, control, calendar cutoff and navigation passed");
    }
}
