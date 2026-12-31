using System;

namespace Lune.Play
{
    public enum MusicCue { Day, Night, Road, Battle }

    // This clock belongs to the listener, not to any of the simulated towns.
    // Gains are stored as power so a pan during a fade can start from the mix
    // already being heard, including a third cue, without restarting anything.
    public sealed class MusicMix
    {
        public const int Count=4, DefaultVolume=55;
        public bool Enabled {get; private set;}
        public int Volume {get; private set;}=DefaultVolume;
        public bool Muted {get; private set;}
        public bool Silent=>Muted || Volume==0;
        public MusicCue Scene {get; private set;}
        public MusicCue Playing {get; private set;}
        public MusicCue? Preview {get; private set;}
        readonly float[] power=new float[Count], from=new float[Count];
        MusicCue candidate;
        bool started,previewing;
        float held,progress=1,period=1,level;

        public void Enable(int volume=DefaultVolume,bool muted=false)
        {
            Enabled=true;
            Volume=Math.Clamp(volume,0,100);
            Muted=muted;
        }
        public void SetVolume(int value)
        {
            Volume=Math.Clamp(value,0,100);
            Muted=false;
        }
        public void ToggleMute()
        {
            if(Volume==0){SetVolume(DefaultVolume);return;}
            Muted=!Muted;
        }
        public void Audition(MusicCue? cue)=>Preview=cue;
        public float Gain(int index)=>level*(float)Math.Sqrt(power[index]);

        public void Update(MusicCue view,float dt)
        {
            if(!Enabled)return;
            if(!started)
            {
                started=true;
                Playing=Scene=candidate=view;
                power[(int)view]=1;
            }
            if(candidate!=view){candidate=view;held=0;}
            if(Scene!=view)
            {
                held+=dt;
                // Give a brief glimpse of a fight at the edge of a pan time to pass.
                float delay=view==MusicCue.Battle?.10f:Scene==MusicCue.Battle?.65f:.38f;
                if(held>=delay)Scene=view;
            }
            MusicCue next=Preview??Scene;
            if(next!=Playing)
            {
                period=previewing || Preview.HasValue?.65f:
                    next==MusicCue.Battle?.55f:Playing==MusicCue.Battle?1.55f:
                    next==MusicCue.Road || Playing==MusicCue.Road?2.35f:4f;
                Array.Copy(power,from,Count);
                progress=0;
                Playing=next;
            }
            previewing=Preview.HasValue;
            if(progress<1)
            {
                progress=Math.Min(1,progress+dt/period);
                float u=progress*progress*(3-2*progress);
                for(int i=0;i<Count;i++)power[i]=from[i]*(1-u)+(i==(int)Playing?u:0);
            }
            // Keep speed changes and pauses independent of music playback.
            float target=Silent?0:(float)Math.Pow(Volume*.01f,1.5);
            float change=target-level;
            level+=Math.Clamp(change,-5f*dt,2.6f*dt);
        }
    }

    public sealed partial class Game
    {
        public readonly MusicMix Music=new MusicMix();

        // Check real combatants rather than the original clash position. The
        // actors can have moved, and a remote town might be fighting too.
        bool FightInView(int[] side,int battle)
        {
            foreach(int id in side)
            {
                var p=Get(id);
                if(p==null || p.battle!=battle || p.escaped || !p.CanFight || !VisibleInside(p))continue;
                var pos=Camera.Project(Aim(p));
                if(pos.X>=0 && pos.X<=1 && pos.Y>=0 && pos.Y<=1)return true;
            }
            return false;
        }
        internal MusicCue ViewMusic()
        {
            foreach(var clash in World.Data.encounters)
                if(!clash.ended && (FightInView(clash.left,clash.id) || FightInView(clash.right,clash.id)))
                    return MusicCue.Battle;
            if(Camera.focus.X>=Town.FarBank)return MusicCue.Road;
            return World.Hour>=6 && World.Hour<18?MusicCue.Day:MusicCue.Night;
        }
    }
}
