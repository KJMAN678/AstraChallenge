using System;

namespace Lune
{
    public sealed partial class World
    {
        // When a public service loses its last worker, post a single opening.
        // A volunteer keeps working at the old job until they pass ordinary training.
        static readonly Profession[] Essential={Profession.Guard,Profession.Priest,Profession.Smith,Profession.Merchant};
        readonly int[] occupations=new int[Terms.Jobs.Length];
        int OpenPosts()
        {
            Array.Clear(occupations,0,occupations.Length);
            int filled=0;
            foreach(var p in active)
            {
                if(p.army || !p.Alive || p.IsCreature || !p.Adult)continue;
                if(!p.apprentice)
                {
                    filled|=1<<(int)p.job;
                    if(!p.wantsJob)occupations[(int)p.job]++;
                }
                if(p.wantsJob)filled|=1<<(int)p.aspiring;
            }
            return ~filled;
        }
        static float Vocation(Person p,Profession role)
        {
            if(role==Profession.Guard)
            {
                bool purpose=p.dream==Dream.Protect || p.talent==Talent.Defender;
                if(!purpose && !(p.courage>=.58f && (p.empathy>=.48f || p.RecallsRescue())))return -1;
                return (purpose?3:0)+p.courage+p.empathy*.32f+(p.strength+p.vitality+p.agility)*.02f;
            }
            if(role==Profession.Priest)
            {
                if(!p.RecallsRescue() && p.empathy<.58f && p.dream!=Dream.Family)return -1;
                return (p.RecallsRescue()?3:0)+p.empathy+p.spirit*.04f+p.intellect*.02f;
            }
            if(role==Profession.Merchant)
            {
                bool wants=p.dream==Dream.Trade;
                if(!wants && p.trade<8 && (p.thrift<.58f || p.sociability<7))return -1;
                return (wants?3:0)+p.thrift+p.trade*.06f+p.sociability*.03f;
            }
            if(p.talent!=Talent.Craft && p.dream!=Dream.Mastery && (p.forging<8 || p.diligence<.55f))return -1;
            return (p.talent==Talent.Craft?3:0)+p.diligence+p.forging*.06f;
        }
        internal Person InviteVolunteer()
        {
            if(!IsTown || Data.abandoned)return null;
            int open=OpenPosts();
            foreach(var role in Essential)
            {
                if(!Available(School(role)))continue;
                if(role==Profession.Merchant)
                {
                    if(occupations[(int)role]>=3 || VacantShop()<0 ||
                       active.Exists(p=>p.Alive && !p.army && p.wantsJob && p.aspiring==role))continue;
                }
                else if((open & (1<<(int)role))==0)continue;
                // Give a rescue team time to bring the last member back.
                if(Data.people.Exists(p=>p.job==role && RescuePending(p)))continue;
                float highest=-1;
                Person best=null;
                foreach(var p in active)
                {
                    if(!p.CanWork || p.manual || p.wantsJob || p.army || p.shopAmbition || p.onDuty ||
                       p.party>=0 || p.battle>=0 || p.repairing>=0 || p.rescuing>=0 || p.defending>=0 ||
                       p.job==Profession.Merchant || occupations[(int)p.job]<2 || !EligiblePath(p,role) ||
                       p.age+1>=p.longevity || p.dream==Dream.DefeatKing || p.dream==Dream.Ruler)continue;
                    if(role==Profession.Merchant && Wallet(p).gold<Settings.BusinessCapital+Reserve(Wallet(p)))continue;
                    float score=Vocation(p,role);
                    if(score<=highest)continue;
                    highest=score;best=p;
                }
                if(best==null)continue;
                RequestTraining(best,role);
                best.Think(role==Profession.Guard?"この町を、私が守ろう。":role==Profession.Priest?
                    "今度は私が誰かを救いたい。":role==Profession.Merchant?"空いた店で、商いを始めよう。":"この町で鍛冶の腕を磨こう。",Now);
                Note(Fact.Change,best,$"{best.name}は空席になった{Terms.Jobs[(int)role]}の募集に応じた。");
                return best;
            }
            return null;
        }
    }
}
