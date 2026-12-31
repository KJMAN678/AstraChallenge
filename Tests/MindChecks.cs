using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Lune;

static partial class Program
{
    sealed class Slow : IStoryteller
    {
        public SceneChoice seen;
        public CancellationToken token;
        public int calls;
        public TaskCompletionSource<Proposal> gate;
        public Task<Proposal> Pick(SceneChoice choice,CancellationToken cancel)
        {
            calls++;seen=choice;token=cancel;gate=new TaskCompletionSource<Proposal>(TaskCreationOptions.RunContinuationsAsynchronously);
            return gate.Task;
        }
        public void Finish(int which=0,int turn=-1,string words="一緒にいたい。")
        {
            gate.SetResult(new Proposal{turn=turn<0?seen.turn:turn,option=which,line=words,reason="家族を大切に思っている"});
        }
    }
    static void Minds()
    {
        var w=new World(Scenario.Village);
        var service=new Slow();w.UseOracle(service);
        w.Data.living=true;w.Watched=2;w.PersonAt(3).favorite=true;
        foreach(int i in new[]{1,4,8,2,3})w.Reconsider(w.PersonAt(i),Fact.Goal,null);
        Check(w.Pending==3 && w.Skipped==2,"bounded queue");
        w.PumpDecisions();
        Check(service.seen.who==2 && service.calls==1,"watched first");
        var other=w.PersonAt(10);Tick(w,8);
        Check(w.Now>0 && other.lastDecision>0,"world moves during wait");
        service.Finish(1);w.PumpDecisions();
        Check(w.Accepted==1 && w.Mage.thought=="一緒にいたい。" && service.seen.who==3,"valid feeling only, favourite second");
        service.Finish(1,2087);w.PumpDecisions();
        Check(w.Skipped==3 && w.Accepted==1,"wrong turn id");
        service.Finish(73);w.PumpDecisions();Check(w.Pending==0 && w.Skipped==4,"outside candidate range");
        w.Reconsider(w.Hero,Fact.Goal,null);w.PumpDecisions();service.Finish(1,-1,"交易で18Gをもらえる。");
        w.PumpDecisions();Check(w.Skipped==5,"no statistics in bubbles");
        w.Reconsider(w.Hero,Fact.Goal,null);w.PumpDecisions();
        service.gate.SetException(new InvalidOperationException("stopped"));
        w.PumpDecisions();Check(w.Skipped==6,"provider unavailable");
        w.Reconsider(w.Hero,Fact.Goal,null);w.PumpDecisions();var token=service.token;
        w.GiveDream(0,Dream.Family);service.Finish(1);w.PumpDecisions();
        Check(w.Hero.dream==Dream.Family && token.IsCancellationRequested && w.Discarded==1,"dream chosen after request");
        w.ChooseVocation(w.Hero,Profession.Mage);w.PumpDecisions();
        var old=service.gate;
        int request=service.seen.turn;
        Check(w.Pending==1 && !w.Hero.wantsJob,"vocation pending");
        var copy=Clone(w);
        Check(copy.Pending==0 && copy.Hero.wantsJob && copy.Hero.aspiring==Profession.Mage,"reload uses ordinary action");
        w.RequestTraining(w.Hero,Profession.Smith);w.CompleteTraining(w.Hero,Profession.Smith);
        Check(w.ChangeJob(w.Hero,Profession.Smith),"regular AI definitive job");
        w.PumpDecisions();old.TrySetResult(new Proposal{turn=request,option=0,line="魔法の道へ。",reason="知識欲"});
        w.PumpDecisions();
        Check(!w.Hero.wantsJob && w.Hero.job==Profession.Smith && copy.Hero.aspiring==Profession.Mage,"late answer cannot affect either timeline");
        w.ChooseVocation(w.Hero,Profession.Warrior);w.PumpDecisions();token=service.token;
        w.Data.tick+=World.Hz*130;w.PumpDecisions();
        Check(w.Pending==0 && token.IsCancellationRequested && w.Hero.wantsJob && w.Hero.aspiring==Profession.Warrior,"single timeout resolution");
        w.Reconsider(w.Hero,Fact.Goal,null);w.PumpDecisions();token=service.token;w.UseOracle(null);
        Check(token.IsCancellationRequested && w.Pending==0,"disable cancels work");
        string official="{\"models\":[{\"name\":\"gpt-oss:20b\",\"digest\":\""+LocalStories.Distribution+"\"}]}";
        Check(LocalStories.IsOfficial(official) && !LocalStories.IsOfficial(official.Replace("20b","fork")) &&
            !LocalStories.IsOfficial(official.Replace("f38aa","aaaaa")) && !LocalStories.IsOfficial(official.Replace("\"name\"","\"remote_host\":\"example.invalid\",\"name\"")),"local distribution allowlist");
        using var json=JsonDocument.Parse(LocalStories.Body(new SceneChoice(149,1,"人物",3)));
        var schema=json.RootElement.GetProperty("format").GetProperty("properties");
        Check(schema.GetProperty("turn").GetProperty("enum")[0].GetInt32()==149 &&
            schema.GetProperty("option").GetProperty("enum").GetArrayLength()==3,"turn and choices pinned");
        Check(LocalStories.Parse("{}")==null,"malformed response");
        Console.WriteLine("Mind • priority, stale response, changed profession, reload, invalid JSON, offline, timeout and model provenance passed");
    }
    static int Ollama(string[] args)
    {
        int count=args.Length>1?int.Parse(args[1]):3;
        var test=new World(Scenario.Village);
        test.Data.living=true;
        var subject=test.Hero;var child=test.PersonAt(9);
        subject.empathy=.83f;subject.courage=.69f;
        test.Watched=subject.id;
        test.UseOracle(new LocalStories());
        Console.WriteLine($"Local inference • {LocalStories.Model}   max {World.TimeToChoose}s, {count} trials, simulation 1×");
        for(int i=0;i<count;i++)
        {
            var occasion=new[]{Fact.Birth,Fact.Return,Fact.Revive}[i%3];
            test.Reconsider(subject,occasion,i%3==0?child:i%3==1?test.Mage:test.PersonAt(4));
            var sw=Stopwatch.StartNew();long start=test.Now;int accepted=test.Accepted;
            test.PumpDecisions();
            while(test.Pending>0 && sw.Elapsed.TotalSeconds<World.TimeToChoose+3)
            {
                while(test.Now-start <sw.Elapsed.TotalSeconds*World.Hz)test.Step();
                test.PumpDecisions();Thread.Sleep(5);
            }
            Console.WriteLine($"{i+1} {occasion}: {test.WaitSeconds:F3}s, world {(test.Now-start)/(double)World.Hz:F2}s, {test.LastResult} → {Terms.Goals[(int)subject.dream]}  {(test.Accepted==accepted?"":test.LastLine)}");
        }
        Console.WriteLine($"Accepted {test.Accepted} / {count}   fallback {test.Skipped}, expired {test.Discarded}");
        return test.Accepted==count?0:1;
    }
}
