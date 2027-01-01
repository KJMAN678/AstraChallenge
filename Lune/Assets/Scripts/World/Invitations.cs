using System;

namespace Lune
{
    public sealed partial class Person
    {
        public int gathering=-1;
        public long togetherUntil;
    }
    public sealed partial class World
    {
        public bool InviteAtCourt(Person host,Person guest,Intent activity)
        {
            if(!IsRealm || !FreeToMeet(host) || !FreeToMeet(guest) || host==guest || host.army!=guest.army ||
               !host.army && !Available((int)Place.Castle) || host.gathering>=0 || guest.gathering>=0 ||
               activity!=Intent.Audience && activity!=Intent.Mess && activity!=Intent.Train)return false;
            string occasion=activity==Intent.Mess?"食事":activity==Intent.Audience?"謁見":"稽古";
            float interest=guest.Regard(host.id)*.005f+guest.extraversion*.27f+guest.empathy*.17f+
                (activity==Intent.Mess?guest.hunger*.5f:activity==Intent.Train?guest.courage*.34f:.22f);
            guest.invitedAfter=Now+Hz*92;
            if(guest.tired>.80f || guest.act==Intent.Sleep || guest.act==Intent.Camp || guest.hunger>.85f && activity!=Intent.Mess ||
               guest.onDuty && guest.diligence>.68f || interest<.44f)
            {
                var e=Note(Fact.Word,guest,$"{guest.name}は{host.name}からの{occasion}の誘いを断った。",host);
                host.Remember(guest.id,MemoryKind.Refused,e.id,Now);
                guest.Think(guest.tired>.8f?"少し休ませて。":"今は手が離せない。",Now);
                Discuss(host,guest,activity==Intent.Mess?Topic.Meal:activity==Intent.Train?Topic.Sword:Topic.Crown,3*Hz);
                return false;
            }
            var area=host.army?CastlePlan.Black:CastlePlan.Royal;
            Spot Mark(bool first)=>activity==Intent.Mess?area.Seat(first?1:4):
                activity==Intent.Audience?area.throne+new Spot(0,first?0:-1.74f):
                area.training+new Spot(first?-1:1,0);
            void Join(Person p,Person other,bool first)
            {
                NoLongerBusy(p);p.gathering=other.id;p.togetherUntil=0;
                Go(p,activity,Mark(first),first?"一緒に"+occasion+"はどうかな。":"喜んで。");
                p.next=Now+Hz*74;
            }
            Join(host,guest,true);Join(guest,host,false);
            Note(Fact.Word,host,$"{host.name}と{guest.name}が{occasion}の約束をした。",guest).place=Mark(true);
            return true;
        }
        bool Gathering(Person p)
        {
            if(p.gathering<0)return false;
            var other=PersonAt(p.gathering);
            bool Present(Person q)=>q!=null && !q.manual && q.CanFight && q.battle<0 && q.party<0 &&
                (q.act==Intent.Audience || q.act==Intent.Mess || q.act==Intent.Train);
            if(!Present(p) || !Present(other) || other.gathering!=p.id || p.next<=Now ||
                p.togetherUntil>0 && Now>=p.togetherUntil || p.army!=other.army)
            {
                p.gathering=-1;p.togetherUntil=0;
                if(Present(p))SetAct(p,Intent.Rest,1);
                return false;
            }
            if(!p.Reached || !other.Reached || p.togetherUntil>0)return true;
            p.togetherUntil=other.togetherUntil=Now+Hz*14;
            var topic=p.act==Intent.Mess?Topic.Meal:p.act==Intent.Train?Topic.Sword:
                p.AdoptedBy(other.id)||other.AdoptedBy(p.id)?Topic.Home:Topic.Crown;
            Discuss(p,other,topic,p.togetherUntil-Now);
            foreach(var member in new[]{p,other})
            {
                var partner=member==p?other:p;
                member.FaceFromStop(partner.Stop);
                member.Regard(partner,6,Now);member.lonely*=.37f;member.talks++;
                if(member.act==Intent.Mess)
                {
                    if(ServeFood(member,false)){member.hunger=.04f;member.meals++;member.Think("温かいうちに食べよう。",Now);}
                    else member.Think("もう食料がない……。",Now);
                }
                else if(member.act==Intent.Train)
                {
                    EarnXP(member,5);member.bored*=.42f;Recognise(member,1,0);
                    member.Think("もう一本！",Now);
                }
                else if(partner.AdoptedBy(member.id))member.Think("これからは、私たちが家族だ。",Now);
                else if(member.AdoptedBy(partner.id))member.Think("いつか私も、この町を守りたい。",Now);
                else member.Think(member==King || member==Ruler?"困り事はないか。":"今日は、お願いがあって。",Now);
            }
            var e=Note(Fact.Word,p,$"{p.name}と{other.name}が城で{(p.act==Intent.Train?"手合わせをした":p.act==Intent.Mess?"食卓を囲んだ":"言葉を交わした")}。",other);
            p.Remember(other.id,MemoryKind.Talk,e.id,Now);
            other.Remember(p.id,MemoryKind.Talk,e.id,Now);
            return true;
        }
        void FindGuest(bool dark)
        {
            long next=dark?Court.blackInvitation:Court.royalInvitation;
            if(Now<next)return;
            if(dark)Court.blackInvitation=Now+Hz*16;else Court.royalInvitation=Now+Hz*16;
            var host=dark?Ruler:King??Regent();
            if(!FreeToMeet(host) || host.gathering>=0 || host.act==Intent.Sleep || host.act==Intent.Camp || host.hunger>.83f || host.tired>.82f)return;
            var area=dark?CastlePlan.Black:CastlePlan.Royal;
            if(Town.CourtAt(host.pos,PassableSites)!=area)return;
            Person choice=null;float high=float.MinValue;
            foreach(var p in active)
            {
                if(host==p || p.army!=dark || p.gathering>=0 || p.invitedAfter>Now ||
                   !dark && !Soldier(p) && !RoyalFamily(p) || !FreeToMeet(p))continue;
                float score=host.Regard(p.id)*.16f-p.pos.Distance(host.pos)+
                    (dark && p.IsCreature || !dark && Soldier(p)?8:0);
                if(score>high){choice=p;high=score;}
            }
            if(choice==null)return;
            var activity=host.hunger>.43f || choice.hunger>.57f?Intent.Mess:
                ((Now/Hz)/60)%2==0?Intent.Audience:Intent.Train;
            if(InviteAtCourt(host,choice,activity))
            {
                if(dark)Court.blackInvitation=Now+Hz*106;else Court.royalInvitation=Now+Hz*106;
            }
        }
    }
}
