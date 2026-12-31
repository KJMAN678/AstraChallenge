using System;
using System.Linq;
using Lune;
using Lune.Play;
using static Lune.Art.Draw;

static partial class Program
{
    static void MusicChecks()
    {
        const int width=1280,height=800;
        var g=new Game(Scenario.Morning);
        var mix=g.Music;
        void Draw(double dt=0)=>g.Frame(dt,width,height);
        void Key(int key){g.Input(5,0,0,0,key);Draw();}
        void Mouse(int kind,float x,float y)=>g.Input(kind,x,y,0,0);
        void Tap(string word)
        {
            var item=g.Hud.Find(v=>v.kind==1 && v.text==word);
            Check(item.text!=null,"music control "+word);
            float x=item.x+item.w/2,y=item.y+item.h/2;
            Mouse(1,x,y);Mouse(2,x,y);Draw();
        }
        mix.Enable();
        Draw();
        Check(g.Hud.Count==0 && mix.Scene==MusicCue.Day && mix.Volume==55,"default, hidden and daytime");
        Key(32);long paused=g.World.Now;
        Draw(.5);
        float day=mix.Gain(0);
        Check(day>.3f && day<.5f && g.World.Now==paused,"music during pause");
        Mouse(0,width/2,1);Draw(.27);
        Tap("音楽");Tap("月明かりの窓");Draw(.8);
        Check(mix.Preview==MusicCue.Night && mix.Playing==MusicCue.Night && mix.Gain(1)==day && mix.Gain(0)==0,
            "listen to the night in daytime");
        Tap("石橋の向こうへ");Draw(.12);Tap("刃は踊る");Draw(.8);
        Check(mix.Gain(3)==day && mix.Gain(1)==0 && mix.Scene==MusicCue.Day,"switch preview mid-fade");
        Tap("自動選曲に戻る");Draw(.8);
        Check(mix.Preview==null && mix.Gain(0)==day,"resume real scene");
        var knob=g.Hud.Find(v=>v.kind==2 && v.w==15);
        Check(knob.w>0,"slider thumb");
        float y=knob.y+knob.h/2;
        Mouse(1,knob.x+7.5f,y);
        Mouse(0,width/2f-11f,y);Mouse(2,width/2f-11f,y);Draw(.45);
        Check(mix.Volume==50 && !mix.Muted && g.Following==-1,"volume drag");
        Tap("消音   U");Draw(.3);
        Check(mix.Silent && mix.Volume==50 && mix.Gain(0)==0,"mute keeps volume");
        Key('u');Draw(.3);
        Check(!mix.Silent && mix.Volume==50 && mix.Gain(0)>.35f,"unmute restores level");
        Tap("刃は踊る");Key(27);Draw(1);
        Check(!g.MenuVisible && !mix.Preview.HasValue && mix.Gain(0)>.35f && g.World.Now==paused,"close stops preview");
        Key('v');Tap("月明かりの窓");Key('h');Draw(1);
        Check(mix.Preview==null && g.Hud.Any(i=>i.text=="V / U"),"other page cancels audition");Key(27);
        mix.SetVolume(-10);Key('u');Check(mix.Volume==MusicMix.DefaultVolume && !mix.Silent,"zero level is reversible");
        mix.SetVolume(140);Check(mix.Volume==100,"max volume");
        mix.SetVolume(41);
        void TimeAt(int hour)
        {
            g.World.Data.tick=((long)hour*World.DayTicks/24-World.Morning*World.Hz+World.DayTicks)%World.DayTicks;
            Draw(5);
        }
        TimeAt(18);Check(mix.Scene==MusicCue.Night && mix.Gain(1)>0,"sunset");
        TimeAt(5);Check(mix.Scene==MusicCue.Night,"before dawn");
        TimeAt(6);Check(mix.Scene==MusicCue.Day,"dawn");
        void Look(Spot at,double duration){g.Camera.focus=P(at,1);Draw(duration);}
        Look(Town.Meadow,.1);
        Check(mix.Scene==MusicCue.Day,"quick glance across the bridge");
        Look(Town.Fountain,.5);
        Look(Town.Trail,3);
        Check(mix.Scene==MusicCue.Road && mix.Gain(2)>.2f,"eastern bank");
        TimeAt(23);Look(Town.Vault,3);Check(mix.Scene==MusicCue.Road,"night in the dungeon");

        var w=new World(Scenario.Expedition);Tick(w,35);
        g.SetWorld(w);g.clock.Rate=0;Draw(3);
        Check(w.Fight(w.Hero)!=null && mix.Scene==MusicCue.Day,"do not score a distant encounter");
        g.Focus(w.Hero.id,true);Draw(.2);
        Check(mix.Playing==MusicCue.Battle,"watched expedition fight");Draw(.7);
        Check(mix.Gain(3)>.2f && mix.Volume==41,"volume survives a new world");
        Key('c');Draw(.3);
        Check(mix.Scene==MusicCue.Battle,"battle release delay");
        Draw(2);Check(mix.Scene==MusicCue.Day && mix.Gain(3)==0,"leave battle out of frame");
        g.SetWorld(new World(Scenario.Sparring));Draw(3);
        Check(mix.Scene==MusicCue.Day,"practice is not a real encounter");
        g.SetWorld(new World(Scenario.Provinces));g.clock.Rate=0;
        var clash=g.World.BeginEncounter(new[]{0},new[]{2});
        Check(clash!=null,"start a local battle");
        g.Focus(0,true);Draw(1);
        Check(mix.Scene==MusicCue.Battle,"fight in the square");
        g.VisitRegion(1);Draw(3);
        Check(mix.Scene==MusicCue.Day && !clash.ended,"battle in another town cannot change music");

        var restored=new MusicMix();restored.Enable(63,true);
        restored.Update(MusicCue.Battle,.4f);
        restored.Update(MusicCue.Road,3);
        Check(restored.Playing==MusicCue.Road && restored.Gain(2)==0,"follow scenes while muted on startup");
        restored.ToggleMute();
        restored.Update(MusicCue.Road,.6f);
        Check(restored.Volume==63 && restored.Gain(2)>.49f && restored.Gain(3)==0,"unmute the current scene");
        restored.Update(MusicCue.Battle,.08f);
        restored.Update(MusicCue.Road,.3f);
        restored.Update(MusicCue.Battle,.08f);
        Check(restored.Playing==MusicCue.Road,"intermittent glimpse of combat during a pan");
        restored.Audition(MusicCue.Day);
        restored.Update(MusicCue.Battle,.8f);
        Check(restored.Scene==MusicCue.Battle && restored.Gain(0)>.49f,"continue a preview when a fight starts");
        restored.Audition(null);
        restored.Update(MusicCue.Battle,.7f);
        Check(restored.Gain(3)>.49f && restored.Gain(0)==0,"return from preview to the new scene");

        var test=new MusicMix();test.Enable(100);
        test.Update(MusicCue.Day,1);
        var rng=new Random(15);
        for(int i=0;i<250;i++)
        {
            var cue=(MusicCue)rng.Next(4);
            test.Audition(cue);
            test.Update(MusicCue.Day,0);
            for(int frame=0;frame<4;frame++)
            {
                test.Update(MusicCue.Day,1f/60);
                float power=0;
                for(int c=0;c<MusicMix.Count;c++)power+=test.Gain(c)*test.Gain(c);
                Check(Math.Abs(power-1)<.0001f,"smooth constant-power blend on repeated cuts");
            }
        }
        Console.WriteLine("Music • four cues, camera and regions, pause, preview, slider, mute and interrupted fades passed");
    }
}
