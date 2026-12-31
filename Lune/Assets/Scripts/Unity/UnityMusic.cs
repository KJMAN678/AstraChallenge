using Lune.Play;
using UnityEngine;

namespace Lune.Player
{
    // A compressed clip for each location. Only audible layers run. Return to
    // the town where its melody left off and start a fresh attack for combat.
    internal sealed class UnityMusic
    {
        const string LevelKey="Music.Volume", MuteKey="Music.Muted";
        readonly AudioSource[] layers=new AudioSource[MusicMix.Count];
        readonly bool[] paused=new bool[MusicMix.Count];
        readonly MusicMix mix;
        readonly bool remember;
        int volume;
        bool muted,dirty;
        float quietTime;

        internal UnityMusic(GameObject host,MusicMix music,bool preferences)
        {
            mix=music;
            remember=preferences;
            for(int i=0;i<layers.Length;i++)
            {
                string path="Music/"+(MusicCue)i;
                var clip=Resources.Load<AudioClip>(path);
                if(!clip || clip.loadState==AudioDataLoadState.Failed)
                {
                    Debug.LogWarning("音楽を読み込めませんでした　"+path);
                    return;
                }
                var source=host.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.clip=clip;
                source.loop=true;
                source.spatialBlend=0;
                source.dopplerLevel=0;
                source.priority=32;
                source.volume=0;
                layers[i]=source;
            }
            volume=remember?PlayerPrefs.GetInt(LevelKey,MusicMix.DefaultVolume):MusicMix.DefaultVolume;
            muted=remember && PlayerPrefs.GetInt(MuteKey,0)!=0;
            mix.Enable(volume,muted);
        }

        internal AudioSource Source(int i)=>layers[i];

        internal void Apply(float seconds)
        {
            if(!mix.Enabled)return;
            for(int i=0;i<layers.Length;i++)
            {
                var layer=layers[i];
                float gain=mix.Gain(i);
                layer.volume=gain;
                if(gain>0)
                {
                    if(paused[i])layer.UnPause();
                    else if(!layer.isPlaying)layer.Play();
                    paused[i]=false;
                }
                else if((MusicCue)i==MusicCue.Battle && mix.Playing!=MusicCue.Battle && (paused[i] || layer.isPlaying))
                {
                    // A fight can end while muted, when isPlaying is false.
                    layer.Stop();
                    paused[i]=false;
                }
                else if(layer.isPlaying)
                {
                    layer.Pause();
                    paused[i]=true;
                }
            }

            if(!remember)return;
            if(volume!=mix.Volume || muted!=mix.Muted)
            {
                volume=mix.Volume;muted=mix.Muted;
                dirty=true;quietTime=0;
            }
            // One write after a drag, independent of the world's save slots.
            if(dirty && (quietTime+=seconds)>=.5f)Flush();
        }
        internal void Flush()
        {
            if(!remember || !mix.Enabled)return;
            if(!dirty && volume==mix.Volume && muted==mix.Muted)return;
            PlayerPrefs.SetInt(LevelKey,mix.Volume);
            PlayerPrefs.SetInt(MuteKey,mix.Muted?1:0);
            PlayerPrefs.Save();
            dirty=false;
        }
    }
}
