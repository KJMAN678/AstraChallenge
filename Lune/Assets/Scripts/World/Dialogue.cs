using System;

namespace Lune
{
    // A short exchange starts when the participants actually meet. The viewer
    // can change cameras or reload without starting either turn a second time.
    public enum Topic { None, Adventure, Sword, Shield, Coins, Meal, Medicine, Heart, Home, Book, Song,
                        Paw, Crown, Forge, Sun, Rain, Snow, Treasure }

    [Serializable] public struct Dialogue
    {
        public Topic subject;
        public int other;
        public long start,end;
        public bool reply;

        // Return the speaker and progress through this turn. Both the hand
        // gesture and the balloon use simulation time, including while paused.
        internal bool Speaking(Topic partner,long now,double fraction,out float progress)
        {
            long ticks=end-start;
            int turns=Math.Max(subject==partner?1:2,(int)((ticks+World.Hz)/(2*World.Hz)));
            double phase=(now-start+fraction)*turns/ticks;
            int beat=Math.Clamp((int)phase,0,turns-1);
            progress=Math.Clamp((float)(phase-beat),0,1);
            return (beat%2!=0)==reply;
        }
    }

    public sealed partial class Person
    {
        public Dialogue dialogue;
    }

    public sealed partial class World
    {
        static bool CanChat(Person p)=>p!=null && p.Alive && p.Reached && p.battle<0 &&
            p.act!=Intent.Sleep && p.act!=Intent.Camp && p.act!=Intent.Fallen && p.act!=Intent.Bath && p.act!=Intent.Toilet;

        static bool WithinEarshot(Person a,Person b)
        {
            if(!CanChat(a) || !CanChat(b) || a==b || a.inside!=b.inside)return false;
            bool table=a.act==b.act && (a.act==Intent.Council || a.act==Intent.Mess);
            if(a.Ground.Distance(b.Ground)>=(table?4.3f:2.85f))return false;
            return !MoonHalls.Inside(a.Ground) && !MoonHalls.Inside(b.Ground) || Town.Clear(a.Ground,b.Ground);
        }

        internal bool InDialogue(Person p)
        {
            if(p==null || p.dialogue.subject==Topic.None || p.dialogue.end<=Now || p.dialogue.start>Now || p.dialogue.start<0)return false;
            var q=PersonAt(p.dialogue.other);
            return q!=null && q.dialogue.subject!=Topic.None && q.dialogue.other==p.id && q.dialogue.reply!=p.dialogue.reply &&
                q.dialogue.start==p.dialogue.start && q.dialogue.end==p.dialogue.end && WithinEarshot(p,q);
        }
        void Discuss(Person a,Person b,Topic subject,long ticks,Topic reply=Topic.None)
        {
            if(!WithinEarshot(a,b) || ticks<=0)return;
            var turn=new Dialogue {subject=subject,other=b.id,start=Now,end=Now+ticks};
            a.dialogue=turn;
            turn.reply=true;turn.other=a.id;
            if(reply!=Topic.None)turn.subject=reply;
            b.dialogue=turn;
        }
        static Topic Wares(TradeGood good)=>good switch
        {
            TradeGood.Sword or TradeGood.SteelBlade or TradeGood.MoonBlade=>Topic.Sword,
            TradeGood.Armour or TradeGood.SteelPlate or TradeGood.MoonPlate=>Topic.Shield,
            TradeGood.Remedy=>Topic.Medicine,_=>Topic.Meal
        };
        // Use circumstances the two residents share, with no extra random
        // draws or generated text that could affect the simulation.
        Topic SmallTalk(Person a,Person b,bool affection=false)
        {
            if(a.spouse==b.id || a.partnerInLove==b.id)return Topic.Heart;
            if(a.family==b.family || a.mother==b.id || a.father==b.id ||
                b.mother==a.id || b.father==a.id || a.AdoptedBy(b.id) || b.AdoptedBy(a.id))return Topic.Home;
            if(affection)return Topic.Heart;
            if(a.IsCreature || b.IsCreature)return Topic.Paw;
            if(a.hunger>.63f || b.hunger>.63f || b.act==Intent.Mess)return Topic.Meal;
            if(b==King || b==Ruler)return Topic.Crown;
            if(b.act==Intent.Tend || a.act==Intent.Tend)return Topic.Coins;
            if(b.act==Intent.Perform || b.act==Intent.Play || a.job==Profession.Bard)return Topic.Song;
            if(b.act==Intent.Read || b.act==Intent.Study)return Topic.Book;
            if(b.act==Intent.Forge || b.job==Profession.Smith)return Topic.Forge;
            if(b.act==Intent.Train)return Topic.Sword;
            if(b.act==Intent.Patrol || b.act==Intent.Watch)return Topic.Shield;
            if(b.job==Profession.Tamer)return Topic.Paw;
            if(WeatherIndex>=2)return WeatherIndex==3?Topic.Snow:Topic.Rain;
            return a.dream switch
            {
                Dream.Adventure or Dream.Roam=>Topic.Adventure,Dream.DefeatKing=>Topic.Sword,
                Dream.Trade=>Topic.Coins,Dream.Read=>Topic.Book,Dream.Ruler=>Topic.Crown,
                Dream.Family=>Topic.Home,Dream.Protect=>Topic.Shield,_=>Topic.Sun
            };
        }
    }
}
