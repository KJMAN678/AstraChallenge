using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Lune;
using Lune.Play;

static class MacChecks
{
    static void Require(bool passed,string message)
    {
        if(!passed)throw new InvalidDataException(message);
    }

    internal static int Run(string mode,string root)
    {
        var temp=Directory.CreateTempSubdirectory("LuneMetal-");
        try
        {
            Require(mode=="runtime" || mode=="music" || mode=="all" || mode=="output",
                    "--check runtime|music|output|all");
            if(mode=="runtime" || mode=="all")Stories(temp.FullName);
            if(mode=="music" || mode=="all")Audio(root,temp.FullName);
            if(mode=="output")LiveOutput(root);
            Console.WriteLine("LUNE_METAL PASS "+mode);
            return 0;
        }
        catch(Exception error)
        {
            Console.Error.WriteLine("LUNE_METAL failed "+error);
            return 1;
        }
        finally { temp.Delete(true); }
    }

    static void Stories(string folder)
    {
        var game=new Game(Scenario.Morning,folder){Saves=new Archive(folder)};
        game.Music.Enable();
        void Frame()=>game.Frame(0,1280,800);
        void Key(char key){game.Input(5,0,0,0,key);Frame();}
        bool Visible(string label)=>game.Drawables.Any(p=>p.visible && p.mesh.label==label);
        int count=0;
        foreach(Scenario scene in Enum.GetValues<Scenario>())
        {
            game.SetWorld(World.NewStory(scene));
            game.clock.Rate=0;
            Frame();
            Require(game.RoofsVisible && Visible("Lune · roof and curtain walls") &&
                    Visible("Obsidian · roof and curtain walls"),scene+" exterior");
            Key('o');
            Require(!game.RoofsVisible && Visible("Lune · chambers") && Visible("Obsidian · chambers") &&
                    Visible("Striped awning")==game.World.Available((int)Place.Weapon) &&
                    game.World.Now==0,scene+" interiors");
            Key('o');
            count++;
        }
        Require(count==17,"all stories");
        Key('o');
        var story=game.World;
        Require(game.TryEvent(EventKind.RedMoon,0) && game.InTrial && game.Saves==null,"event trial");
        game.EndTrial();
        Require(game.World==story && game.Saves!=null,"trial return");
        game.clock.Rate=1;
        game.Frame(.1,1280,800);
        game.Input(6,0,0,0,0);
        var fresh=new Game(Scenario.Morning,folder){Saves=new Archive(folder)};
        Require(!fresh.RoofsVisible && fresh.Load(Archive.Auto,true) &&
                fresh.World.Data.scene==Scenario.Legacy && fresh.World.Now==story.Now,"Metal save and preferences");
        Console.WriteLine($"LUNE_STORIES PASS count={count} castles=34 trial=1 resume=1 runtime={RuntimeInformation.ProcessArchitecture}");
    }

    // Verify a live device renders samples without making sound on the user's Mac.
    static void LiveOutput(string root)
    {
        var mix=new MusicMix();
        using var audio=new MacMusic(mix,root,null,silentDevice:true);
        mix.Update(MusicCue.Day,.5f);
        audio.Apply(.5);
        long frame=0;
        for(int i=0;i<60 && frame<MacMusic.Rate/8;i++)
        {
            System.Threading.Thread.Sleep(50);
            audio.Apply(.05);
            frame=MacMusic.musicPosition(0);
        }
        Require(frame>=MacMusic.Rate/8,"real-time output clock");
        Console.WriteLine($"LUNE_OUTPUT PASS frames={frame} muted=true");
    }

    // Actual AVAudioEngine output, independent of the Mac's volume and output device.
    static void Audio(string root,string folder)
    {
        var game=new Game(Scenario.Morning);
        game.clock.Rate=0;
        var mix=game.Music;
        using(var audio=new MacMusic(mix,root,folder,true))
        {
            void Step()
            {
                game.Frame(1.0/60,1280,800);
                audio.Apply(1.0/60);
                Require(MacMusic.musicMeasure(MacMusic.Rate/60,0)>=0,"audio render");
            }
            int[] seconds={96,96,80,64};
            long road=0;
            for(int i=0;i<MusicMix.Count;i++)
            {
                var cue=(MusicCue)i;
                mix.Audition(cue);
                if(i==2)game.clock.Rate=10;
                for(int n=0;n<56;n++)Step();
                Require(mix.Playing==cue && mix.Gain(i)>0,"music transition");
                Require(audio.Frames[i]==seconds[i]*MacMusic.Rate,"duration "+cue+" "+audio.Frames[i]);
                float peak=MacMusic.musicMeasure(audio.Frames[i],0);
                float loop=MacMusic.musicMeasure(MacMusic.Rate,0);
                Require(peak>.0001f && peak<1 && loop>.0001f && loop<1,"stereo loop "+cue);
                if(cue==MusicCue.Road)road=MacMusic.musicPosition(i);
                Console.WriteLine($"LUNE_AUDIO {cue} frames={audio.Frames[i]} peak={peak:F6} loop={loop:F6}");
            }
            game.Input(5,0,0,0,'u');
            for(int n=0;n<45;n++)Step();
            Require(mix.Muted && MacMusic.musicMeasure(MacMusic.Rate,1)==0,"mute both channels");
            game.clock.Rate=0;
            mix.Audition(MusicCue.Road);
            for(int n=0;n<45;n++)Step();
            game.Input(5,0,0,0,'u');
            for(int n=0;n<25;n++)Step();
            long resume=MacMusic.musicPosition((int)MusicCue.Road);
            Require(road>0 && resume>road && resume<road+2*MacMusic.Rate,"resume adventure");
            mix.Audition(MusicCue.Battle);
            for(int n=0;n<49;n++)Step();
            long battle=MacMusic.musicPosition((int)MusicCue.Battle);
            Require(battle>0 && battle<MacMusic.Rate,"new fight starts over");
            mix.SetVolume(37);
            mix.ToggleMute();
        }
        var again=new MusicMix();
        using(var persisted=new MacMusic(again,root,folder,true))
            Require(again.Volume==37 && again.Muted,"persisted volume and mute");
        Console.WriteLine("LUNE_MUSIC PASS stereo loop resume battle restart mute preferences");
    }
}
