using System;
using System.Collections;
using Lune.Play;
using Unity.Collections;
using UnityEngine;

namespace Lune.Player
{
    public sealed partial class LunePlayer
    {
        // Test the imported clips through Unity's stereo mixer. Only this
        // player's output is rendered, with no microphone or speaker access.
        IEnumerator CheckMusicOutput()
        {
            CheckMusicAssets();
            var end=new WaitForEndOfFrame();
            const int fps=60;
            Time.captureFramerate=fps;
            Application.targetFrameRate=-1;
            Expect(AudioRenderer.Start(),"audio capture");
            try
            {
                int channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;
                int rate=AudioSettings.outputSampleRate;
                Debug.Log($"LUNE_MUSIC recording rate={rate} channels={channels}");
                game.clock.Rate=0;
                int roadPosition=0;
                for(int i=0;i<=MusicMix.Count;i++)
                {
                    bool mute=i==MusicMix.Count;
                    var cue=mute?MusicCue.Battle:(MusicCue)i;
                    var source=soundtrack.Source((int)cue);
                    if(mute)game.Input(5,0,0,0,'u');
                    else game.Music.Audition(cue);
                    if(i==2)game.Input(5,0,0,0,'x');
                    float peak=0;
                    int count=0;
                    bool wrapped=false;
                    for(int frame=0;frame<(mute?60:150);frame++)
                    {
                        game.Frame(1d/fps,width,height);
                        soundtrack.Apply(1f/fps);
                        if(!mute && frame==60)
                        {
                            Expect(source.isPlaying && source.volume>0,"music did not start "+cue);
                            source.timeSamples=source.clip.samples-source.clip.frequency*2/3;
                        }
                        yield return end;
                        int samples=AudioRenderer.GetSampleCountForCaptureFrame();
                        // A frame may be shorter than one DSP block. Even a
                        // zero-length render advances the capture timeline.
                        using(var pcm=new NativeArray<float>(samples*channels,Allocator.Temp))
                        {
                            Expect(AudioRenderer.Render(pcm),"render music");
                            if((mute && frame>=36) || (!mute && frame>=116))
                            {
                                count+=samples;
                                for(int n=0;n<pcm.Length;n++)peak=Math.Max(peak,Math.Abs(pcm[n]));
                            }
                        }
                        if(!mute && frame>=80 && source.isPlaying && source.timeSamples<source.clip.frequency)wrapped=true;
                    }
                    Debug.Log($"LUNE_AUDIO {(mute?"mute":cue.ToString())} rate={rate} samples={count} peak={peak:F6} loop={wrapped} speed={game.clock.Rate}");
                    Expect(count>0 && (mute?peak<.00001f:wrapped && peak>.0001f && peak<1),"rendered music "+cue);
                    if(cue==MusicCue.Road)roadPosition=source.timeSamples;
                }
                // End a fight in silence. The road should resume, but the
                // next battle should play from the very first downbeat.
                game.clock.Rate=0;
                foreach(var cue in new[]{MusicCue.Road, MusicCue.Battle})
                {
                    game.Music.Audition(cue);
                    for(int frame=0;frame<50;frame++)
                    {
                        if(cue==MusicCue.Road && frame==5)game.Input(5,0,0,0,'u');
                        game.Frame(1d/fps,width,height);
                        soundtrack.Apply(1f/fps);
                        yield return end;
                        int samples=AudioRenderer.GetSampleCountForCaptureFrame();
                        using(var pcm=new NativeArray<float>(samples*channels,Allocator.Temp))
                            Expect(AudioRenderer.Render(pcm),"resume music");
                        if(cue==MusicCue.Road && frame==4)
                            Expect(game.Music.Silent && !soundtrack.Source((int)cue).isPlaying,"stay muted after battle");
                    }
                    var source=soundtrack.Source((int)cue);
                    int position=source.timeSamples;
                    Debug.Log($"LUNE_RETURN {cue} samples={position} savedRoad={roadPosition}");
                    Expect(source.isPlaying && (cue==MusicCue.Road?
                        position>roadPosition && position<roadPosition+2*source.clip.frequency:
                        position>0 && position<source.clip.frequency),"return position "+cue);
                }
                game.Music.Audition(null);
                game.clock.Rate=1;
                Debug.Log("LUNE_MUSIC PASS stereo, loop, pause, 10x and mute");
            }
            finally
            {
                for(int i=0;i<MusicMix.Count;i++)soundtrack.Source(i).Stop();
                AudioRenderer.Stop();
                Time.captureFramerate=0;
            }
        }
    }
}
