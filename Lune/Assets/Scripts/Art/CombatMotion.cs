using System;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // Seconds relative to the simulation's strike tick, not a second clock.
    // Subtract integer ticks before converting to float, even after generations.
    internal readonly struct CombatMotion
    {
        public readonly float time,coil,drive,air,weight,recoil;
        public readonly bool active,spell,leap,reverse,interrupted;
        public static float Rise(float t,float a,float b)
        {
            float x=Math.Clamp((t-a)/(b-a),0,1);
            return x*x*(3-2*x);
        }
        public static float Window(float t,float a,float b,float c,float d)
            =>Rise(t,a,b)*(1-Rise(t,c,d));
        internal static bool Dropping(Person p,long now)
            =>p.hp==0 && p.fallenAt==p.hitAt && now-p.fallenAt<10 &&
                (p.act==Intent.Fallen || p.cause==Cause.Combat);

        public CombatMotion(Person p,long now,float fraction)
        {
            fraction=Math.Max(0,fraction);
            time=(now-p.resolveAt+fraction)/World.Hz;
            spell=p.technique==AttackKind.Ember || p.technique==AttackKind.Frost || p.technique==AttackKind.Heal;
            bool pending=p.battle>=0 && p.castingAt>=0;
            interrupted=!pending && p.contactAt!=p.resolveAt && p.interruptedAt>=p.windup && p.interruptedAt<p.resolveAt;
            float landing=1;
            if(interrupted)
            {
                // Someone else may have landed the killing blow at the apex.
                // Finish the descent from the current pose, without a new hit.
                time=(p.interruptedAt-p.resolveAt)/(float)World.Hz;
                landing=1-Rise((now-p.interruptedAt+fraction)/World.Hz,0,.24f);
            }
            bool finished=p.contactAt==p.resolveAt ||
                (p.battle>=0 && p.enemy>=0 && p.order!=Order.Retreat && p.readyAt>p.resolveAt);
            active=p.CanFight && p.resolveAt>p.windup && now>=p.windup && time<.56f &&
                (interrupted?landing>0:pending || now>=p.resolveAt && finished);
            int variant=(int)((p.windup/2+p.id)%3);
            leap=active && (p.technique==AttackKind.Crush ||
                p.technique==AttackKind.Cut && (variant==2 || p.job==Profession.Hero));
            reverse=active && !leap && variant==1;
            float hurt=(now-p.hitAt+fraction)/World.Hz;
            recoil=Window(hurt,-.025f,.06f,.085f,.38f)*(p.guarding?.35f:1);
            weight=active?Window(time,spell?-.8f:-.5f,spell?-.48f:-.27f,.22f,.56f)*landing:0;
            drive=active?Window(time,spell?-.52f:-.235f,spell?-.31f:0,.1f,.46f)*landing:0;
            coil=active?weight*(1-Rise(time,spell?-.53f:-.25f,spell?-.34f:-.065f)):0;
            float arc=Math.Clamp((time+.34f)/.34f,0,1);
            air=active?4*arc*(1-arc)*landing:0;
        }
    }
}
