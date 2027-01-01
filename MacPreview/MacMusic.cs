using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using NVorbis;
using Lune.Play;

// The simulation owns the mix. The Mac host only decodes the four bundled
// originals and applies their gains on the independent audio clock.
sealed class MacMusic : IDisposable
{
    [DllImport("LuneMac")] static extern int musicTrack(int i,[In] float[] pcm,int frames);
    [DllImport("LuneMac")] static extern int musicStart(int offline);
    [DllImport("LuneMac")] static extern int musicApply([In] float[] gains,int current);
    [DllImport("LuneMac")] static extern void musicClose();
    [DllImport("LuneMac")] internal static extern float musicMeasure(int frames,int silent);
    [DllImport("LuneMac")] internal static extern long musicPosition(int index);

    internal const int Rate=48000;
    readonly MusicMix mix;
    readonly bool offline,silentDevice;
    readonly string setting;
    readonly float[] gains=new float[MusicMix.Count];
    readonly Task decode;
    internal readonly int[] Frames=new int[MusicMix.Count];
    int volume;
    bool mute,dirty,running,failed;
    double elapsed,retry;

    internal MacMusic(MusicMix mix,string root,string directory,bool offline=false,bool silentDevice=false)
    {
        this.mix=mix;
        this.offline=offline;
        this.silentDevice=silentDevice;
        if(directory!=null)setting=Path.Combine(directory,"music.txt");
        volume=MusicMix.DefaultVolume;
        try
        {
            if(File.Exists(setting))
            {
                var values=File.ReadAllLines(setting);
                if(values.Length==2 && int.TryParse(values[0],out var v) && v>=0 && v<=100 &&
                   bool.TryParse(values[1],out var muted)){volume=v;mute=muted;}
            }
        }
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
        { Console.Error.WriteLine("音量設定を読み込めませんでした。"); }
        mix.Enable(volume,mute);
        // Keep the window responsive on first launch. Playback only starts
        // once all four buffers are ready, even when the user jumps to battle.
        decode=Task.Run(()=>{
            for(int i=0;i<Frames.Length;i++)
            {
                string name=((MusicCue)i).ToString();
                using var reader=new VorbisReader(Path.Combine(root,"Music",name+".ogg"));
                if(reader.Channels!=2 || reader.SampleRate!=Rate || reader.TotalSamples<=0 || reader.TotalSamples>Rate*180)
                    throw new InvalidDataException("BGM format: "+name);
                int frames=checked((int)reader.TotalSamples);
                var pcm=new float[frames*2];
                int read=0;
                while(read<pcm.Length)
                {
                    int n=reader.ReadSamples(pcm,read,pcm.Length-read);
                    if(n<=0)throw new InvalidDataException("BGM truncated: "+name);
                    read+=n;
                }
                if(musicTrack(i,pcm,frames)==0)throw new InvalidDataException("BGM buffer: "+name);
                Frames[i]=frames;
            }
        });
    }

    internal void Apply(double seconds)
    {
        if(volume!=mix.Volume || mute!=mix.Muted)
        {
            volume=mix.Volume;mute=mix.Muted;elapsed=0;dirty=true;
        }
        if(dirty && (elapsed+=seconds)>=.5)Flush();
        if(failed || (!offline && !silentDevice && !decode.IsCompleted))return;
        if(!running)
        {
            try { decode.GetAwaiter().GetResult(); }
            catch(Exception e) when(!offline)
            {
                failed=true;Console.Error.WriteLine("BGM: "+e.Message);
                return;
            }
            if((retry-=seconds)>0)return;
            running=musicStart(offline?1:silentDevice?2:0)!=0;
        }
        for(int i=0;i<gains.Length;i++)gains[i]=mix.Gain(i);
        if(!running || musicApply(gains,(int)mix.Playing)==0)
        {
            if(offline || silentDevice)throw new InvalidOperationException("AVAudioEngine");
            running=false;retry=5;
        }
    }
    void Flush()
    {
        if(setting==null || (!dirty && volume==mix.Volume && mute==mix.Muted))return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(setting));
            string tmp=setting+"."+Environment.ProcessId+".tmp";
            File.WriteAllLines(tmp,new[]{mix.Volume.ToString(),mix.Muted.ToString()});
            File.Move(tmp,setting,true);
        }
        catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
        { Console.Error.WriteLine("音量設定を保存できませんでした。"); }
        dirty=false;
    }
    public void Dispose()
    {
        Flush();
        // Native buffers are shared with the loader. Do not free one under it.
        try {decode.GetAwaiter().GetResult();}
        catch(Exception) when(!offline) {}
        finally {musicClose();}
    }
}
