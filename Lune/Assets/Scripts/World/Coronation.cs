using System;
using System.Collections.Generic;

namespace Lune
{
    // The title changes at succession. Only the public celebration may wait.
    [Serializable] public sealed class Coronation
    {
        public const int Duration=12;
        public int monarch=-1;
        public long summoned=-1,started=-1;
        public List<int> guests=new List<int>();
        public static Spot Dais=>CastlePlan.Royal.throne+new Spot(0,-1.18f);
        public static Spot Seat(int i)=>Dais+new Spot((i%2==0?-1:1)*(i<2?1.54f:1.19f),i<2?-.56f:-2.02f);
        internal Coronation Copy()
        {
            var copy=(Coronation)MemberwiseClone();copy.guests=new List<int>(guests);return copy;
        }
    }

    public sealed partial class World
    {
        bool ValidCeremony()
        {
            var c=Court.ceremony;
            if(c==null)return true;
            if(c.monarch<0 || c.monarch!=Court.king || c.guests==null || c.guests.Count>4 ||
                c.summoned< -1 || c.summoned>Now || c.started< -1 || c.started>Now ||
                c.started>=0 && (c.summoned<0 || c.started<c.summoned))return false;
            for(int i=0;i<c.guests.Count;i++)
            {
                int id=c.guests[i];
                if((uint)id>=Count || id==c.monarch || c.guests.IndexOf(id)!=i)return false;
            }
            return true;
        }
        void CloseCeremony()
        {
            var c=Court.ceremony;
            if(c==null)return;
            void Leave(int id)
            {
                var p=PersonAt(id);
                if(p!=null && p.act==Intent.Coronation && p.battle<0 && p.party<0 && !p.manual)
                    SetAct(p,Intent.Rest,2);
            }
            Leave(c.monarch);
            foreach(int id in c.guests)Leave(id);
            Court.ceremony=null;
        }
        void UpdateCeremony()
        {
            var c=Court.ceremony;
            if(c==null)return;
            var king=King;
            if(king==null || king.id!=c.monarch){CloseCeremony();return;}
            bool usable=Available((int)Place.Castle);
            if(c.summoned<0)
            {
                if(!usable || !FreeToMeet(king) || Council(false).Active)return;
                bool Call(Person p,Spot at)
                {
                    NoLongerBusy(p);
                    if(!Go(p,Intent.Coronation,at))return false;
                    p.next=Now+Hz*130;
                    p.FaceFromStop(p==king?CastlePlan.Royal.gate:Coronation.Dais);
                    return true;
                }
                if(!Call(king,Coronation.Dais))return;
                c.summoned=Now;
                // First the guard of honour, then family and neighbours. Only
                // invite people who can actually walk here and spare the time.
                for(int i=0;i<4;i++)
                {
                    Person chosen=null;float best=float.NegativeInfinity;
                    foreach(var p in active)
                    {
                        if(p==king || p.army || p.IsCreature || p.age<7 || !FreeToMeet(p) || p.inside>=0 ||
                           !Data.living && p.id<3 || p.act==Intent.Sleep || p.hunger>.93f || p.tired>.93f ||
                           p.act==Intent.Tend || p.act==Intent.Care || p.act==Intent.Revive)continue;
                        float dist=p.Ground.Distance(Coronation.Dais);
                        if(dist>32)continue;
                        float score=(i<2?Soldier(p)?80:0:RoyalFamily(p)?80:!Soldier(p)?40:0)+(p==Captain?10:0)-dist;
                        if(score>best){best=score;chosen=p;}
                    }
                    if(chosen!=null && Call(chosen,Coronation.Seat(i)))c.guests.Add(chosen.id);
                }
                return;
            }
            bool Attending(Person p)=>p!=null && p.CanFight && !p.army && p.battle<0 && p.party<0 &&
                p.act==Intent.Coronation && !p.manual && !p.Sick;
            bool Arrived(Person p)=>Attending(p) && p.Reached && !p.Walking;
            if(!usable || !Attending(king) || Now-c.summoned>120*Hz)
            {
                bool retry=c.started<0;
                CloseCeremony();
                if(retry)Court.ceremony=new Coronation{monarch=king.id};
                return;
            }
            if(c.started<0)
            {
                if(!Arrived(king))return;
                if(Now-c.summoned<42*Hz)
                    foreach(int id in c.guests)
                        if(Attending(PersonAt(id)) && !Arrived(PersonAt(id)))return;
                c.started=Now;
                king.FaceFromStop(CastlePlan.Royal.gate);
                var e=Note(Fact.Coronation,king,$"リュネ城で{king.name}の戴冠式が始まった。");
                e.place=Coronation.Dais;
                var present=new List<int>();
                foreach(int id in c.guests)
                {
                    var guest=PersonAt(id);
                    if(!Arrived(guest))continue;
                    guest.FaceFromStop(Coronation.Dais);
                    present.Add(id);
                }
                e.With(present.ToArray());
            }
            if(Now-c.started>=Coronation.Duration*Hz)CloseCeremony();
        }
    }
}
