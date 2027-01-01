using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Lune
{
    // A request is a copy of a moment in the simulation. No worker holds mutable world objects.
    public readonly struct SceneChoice
    {
        public readonly int turn,who,count;
        public readonly string prompt;
        public SceneChoice(int id,int person,string context,int choices)
        {turn=id;who=person;prompt=context;count=choices;}
    }
    [Serializable] public sealed class Proposal
    {
        public int turn=-1,option=-1;
        public string reason="",line="";
    }
    public interface IStoryteller
    {
        Task<Proposal> Pick(SceneChoice choice,CancellationToken cancel);
    }
    [Serializable] public sealed partial class TurningPoint
    {
        public int id,who,subject=-1,revision;
        public bool career,army;
        public Profession job;
        public Dream goal;
        public Fact occasion;
        public long expires;
        public int[] options;
    }
    public sealed partial class Person
    {
        public int revision,journeysHome;
    }
    public sealed partial class State
    {
        public int serial;
        public List<TurningPoint> deliberating=new List<TurningPoint>();
    }
    public sealed partial class World
    {
        public int Watched=-1;
        public IStoryteller Oracle {get;private set;}
        public int Accepted {get;private set;}
        public int Skipped {get;private set;}
        public int Discarded {get;private set;}
        public int Pending=>Data.deliberating.Count;
        public int ThinkingAbout=>busy?.who??-1;
        public string LastMotive {get;private set;}="";
        public string LastLine {get;private set;}="";
        public string LastResult {get;private set;}="";
        public double WaitSeconds {get;private set;}
        public const int MaxWaiting=3;
        public const int TimeToChoose=15;
        TurningPoint busy;
        Task<Proposal> response;
        CancellationTokenSource cancellation;
        readonly Stopwatch timer=new Stopwatch();

        public void UseOracle(IStoryteller source)
        {
            if(Oracle==source)return;
            CancelRequests(true);
            Oracle=source;
            LastResult=source==null?"停止中":"次の転機を待っています";
        }
        public void CancelRequests(bool resolve)
        {
            StopWaiting();
            if(resolve)
            {
                foreach(var t in Data.deliberating)FinishChoice(t,null,"通常の判断で続行");
            }
            Data.deliberating.Clear();
        }
        void StopWaiting()
        {
            timer.Stop();
            if(cancellation!=null)
            {
                cancellation.Cancel();
                cancellation.Dispose();cancellation=null;
            }
            busy=null;response=null;
        }
        public void ChooseVocation(Person p,Profession preferred)
        {
            if(!p.Adult || !p.Alive || p.IsCreature || p.manual)return;
            if(p.apprentice)preferred=AvailableJob(p,preferred);
            if(Oracle==null){RequestTraining(p,preferred);return;}
            var options=new List<int>();
            void Add(Profession job)
            {
                if(!options.Contains((int)job) && EligiblePath(p,job))options.Add((int)job);
            }
            Add(preferred);
            if(p.RecallsRescue())Add(Profession.Priest);
            Add(p.job);Add(p.courage>.59f?Profession.Warrior:Profession.Bard);
            Add(p.intellect>8?Profession.Mage:Profession.Smith);
            if(options.Count>=2)QueueChoice(p,null,Fact.Change,true,options);
            else if(options.Count>0)RequestTraining(p,(Profession)options[0]);
        }
        bool EligiblePath(Person p,Profession job)=>p.Adult && !p.IsCreature && (job!=p.job||p.apprentice) &&
            (job!=Profession.Hero || p.legend!=LegendOrigin.None && !p.army) &&
            (job!=Profession.Tamer || p.army) && (job!=Profession.Merchant ||
             (!p.army && VacantShop()>=0 && Wallet(p).gold>=Settings.BusinessCapital));
        partial void OfferDecision(Person p,Person other,Fact occasion,ref bool pending)
        {
            if(Oracle==null || p.manual || !p.CanFight || p.battle>=0 || p.Infant)return;
            var options=new List<int>();
            void Add(Dream goal)
            {
                if(!options.Contains((int)goal) && CanDream(p,goal))options.Add((int)goal);
            }
            Add(Reflect(p,occasion));Add(p.dream);
            if(occasion==Fact.Birth){Add(Dream.Family);Add(Dream.Protect);}
            else if(occasion==Fact.Revive){Add(Dream.Friends);Add(Dream.Family);}
            else if(occasion==Fact.Return){Add(Dream.Adventure);Add(Dream.Mastery);Add(Dream.Protect);}
            else if(p.army){Add(Dream.Ruler);Add(Dream.Protect);Add(Dream.Friends);}
            else
            {
                Add(p.job==Profession.Merchant?Dream.Trade:p.courage>.68f?Dream.Adventure:Dream.Mastery);
                Add(p.empathy>.46f?Dream.Family:Dream.Friends);Add(Dream.Protect);Add(Dream.Roam);
            }
            if(options.Count<2)return;
            pending=true;QueueChoice(p,other,occasion,false,options);
        }
        int Priority(TurningPoint t)=>t.who==Watched?3:t.who==Data.controlled?2:PersonAt(t.who)?.favorite==true?1:0;
        void QueueChoice(Person p,Person other,Fact occasion,bool career,List<int> options)
        {
            foreach(var x in Data.deliberating)
                if(x.who==p.id && x.career && !career)return;
            for(int i=Pending-1;i>=0;i--)
            {
                var x=Data.deliberating[i];if(x.who!=p.id)continue;
                if(busy==x)StopWaiting();
                Data.deliberating.RemoveAt(i);Discarded++;
            }
            var t=new TurningPoint{id=++Data.serial,who=p.id,subject=other?.id??-1,revision=p.revision,job=p.job,
                goal=p.dream,army=p.army,career=career,occasion=occasion,options=options.ToArray(),expires=Now+Hz*128};
            Data.deliberating.Add(t);
            if(Pending<=MaxWaiting)return;
            TurningPoint low=t;
            for(int i=Pending-2;i>=0;i--)
            {
                var x=Data.deliberating[i];
                if(Priority(x)<Priority(low))low=x;
            }
            if(low==busy)StopWaiting();
            Data.deliberating.Remove(low);
            FinishChoice(low,null,"ほかの転機を優先");
        }
        bool Current(TurningPoint t)
        {
            var p=PersonAt(t.who);var subject=PersonAt(t.subject);
            return p!=null && p.Alive && !p.manual && p.revision==t.revision && p.job==t.job && p.dream==t.goal &&
                p.army==t.army && (t.subject<0 || subject!=null && subject.Alive);
        }
        static bool Suitable(string line,int max,bool speech)
        {
            if(string.IsNullOrWhiteSpace(line) || line.Length>max)return false;
            bool japanese=false;
            foreach(char c in line)
            {
                if(char.IsControl(c) || char.IsSurrogate(c) || c=='<' || c=='>' || c=='{' || c=='}' || (speech&&char.IsDigit(c)))return false;
                if(c>='ぁ' && c<='ヿ' || c>='一' && c<='龯')japanese=true;
            }
            return japanese && !line.Contains("http") && !line.Contains("システム") && !line.Contains("選択肢") && !line.Contains("AI");
        }
        void FinishChoice(TurningPoint t,Proposal result,string failure)
        {
            if(!Current(t)){Discarded++;LastResult="状況が変わったため破棄";return;}
            var p=PersonAt(t.who);
            bool Valid(int option)=>t.career?EligiblePath(p,(Profession)option):CanDream(p,(Dream)option);
            bool use=result!=null && result.turn==t.id && (uint)result.option<t.options.Length &&
                Suitable(result.line,24,true) && Suitable(result.reason,96,false) && Valid(t.options[result.option]);
            int which=use?result.option:Array.FindIndex(t.options,opt=>Valid(opt));
            if(which<0){Discarded++;LastResult="実行できる候補がありません";return;}
            int decision=t.options[which];
            if(t.career)RequestTraining(p,(Profession)decision);
            else GiveDream(p.id,(Dream)decision);
            if(use)
            {
                Accepted++;LastMotive=result.reason;LastLine=result.line.Trim(' ','「','」');
                p.Think(LastLine,Now);LastResult=p.name+"の転機に応答しました";
            }
            else
            {
                Skipped++;LastResult=failure.Length>0?failure:"候補を確認できず通常の判断で続行";
            }
        }
        public void PumpDecisions()
        {
            if(Pending==0)return;
            for(int i=Pending-1;i>=0;i--)
            {
                var t=Data.deliberating[i];
                if(Oracle!=null && Current(t) && Now<t.expires && (busy!=t || timer.Elapsed.TotalSeconds<TimeToChoose))continue;
                if(t==busy){WaitSeconds=timer.Elapsed.TotalSeconds;StopWaiting();}
                Data.deliberating.RemoveAt(i);FinishChoice(t,null,"待ち時間を超えたため通常の判断で続行");
            }
            if(busy!=null && response.IsCompleted)
            {
                var closing=busy;
                WaitSeconds=timer.Elapsed.TotalSeconds;
                Proposal reply=response.Status==TaskStatus.RanToCompletion?response.Result:null;
                string failure=response.IsFaulted?"接続を確認できず通常の判断で続行":response.IsCanceled?"待ち時間を超過":"";
                if(response.IsFaulted)_=response.Exception;
                Data.deliberating.Remove(closing);StopWaiting();
                FinishChoice(closing,reply,failure);
            }
            if(busy!=null || Pending==0 || Oracle==null)return;
            foreach(var t in Data.deliberating)if(busy==null || Priority(t)>Priority(busy))busy=t;
            var request=new SceneChoice(busy.id,busy.who,ContextFor(busy),busy.options.Length);
            cancellation=new CancellationTokenSource(TimeSpan.FromSeconds(TimeToChoose));
            timer.Restart();
            try{response=Oracle.Pick(request,cancellation.Token)??Task.FromResult<Proposal>(null);}
            catch(Exception e){response=Task.FromException<Proposal>(e);}
            if(!response.IsCompleted)
                _=response.ContinueWith(done=>{_=done.Exception;},CancellationToken.None,TaskContinuationOptions.OnlyOnFaulted,TaskScheduler.Default);
        }
    }
}
