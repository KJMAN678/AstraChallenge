using System;
using System.IO;
using Lune.Play;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Lune.Player
{
    // These checks run through the same standalone runtime, serializer and renderer as a game.
    // The player's archive is never opened by diagnostic runs.
    public sealed partial class LunePlayer
    {
        bool diagnostic,finished,checkPlay;
        double[] samples;
        void FailCheck(Exception problem)
        {
            finished=true;
            Debug.LogError("LUNE_CHECK failed "+problem);
            Application.Quit(1);
        }
        static void Expect(bool ok,string label)
        {
            if(!ok)throw new InvalidDataException(label);
        }
        void PrepareTest()
        {
            Debug.Log($"LUNE_ENV Unity={Application.unityVersion} version={Application.version} editor={Application.isEditor} renderer={SystemInfo.graphicsDeviceType} target={Application.persistentDataPath}/Lune");
            if(Option("check")!="live" && int.TryParse(Option("bench"),out int count) && count>0)
            {
                samples=new double[Math.Clamp(count,30,36000)];
                Application.targetFrameRate=-1;
            }
            checkPlay=Option("check")=="editor";
            if(Option("check")=="runtime" || checkPlay)
            {
                CheckMusicAssets();
                VerifyPlayer();
            }
            var source=Option("from");
            if(source!="")
            {
                var timer=Stopwatch.StartNew();
                var snapshot=new Archive(source).Read(Archive.Auto,out bool backup);
                game.SetWorld(snapshot.restored);
                Debug.Log($"LUNE_READ date={game.World.Date} alive={game.World.Population} towns={game.World.Towns.Count} backup={backup} elapsed={timer.Elapsed.TotalSeconds:F3}s");
            }
            if(int.TryParse(Option("region"),out int index))Expect(game.VisitRegion(index,false),"region");
            if(Option("check")=="archive")CheckArchive(game);
        }
        void CheckMusicAssets()
        {
            Expect(game.Music.Enabled,"music unavailable");
            int[] seconds={96,96,80,64};
            for(int i=0;i<MusicMix.Count;i++)
            {
                var source=soundtrack.Source(i);
                var clip=source.clip;
                Debug.Log($"LUNE_CLIP {(MusicCue)i} {clip.loadType} {clip.loadState} samples={clip.samples} frequency={clip.frequency} channels={clip.channels}");
                Expect(source.loop && !source.playOnAwake && source.spatialBlend==0 && source.pitch==1 &&
                    clip.channels==2 && clip.frequency==48000 && clip.loadType==AudioClipLoadType.CompressedInMemory &&
                    Math.Abs(clip.length-seconds[i])<.05f,"music import "+i);
            }
        }
        void TestView()
        {
            if(int.TryParse(Option("rate"),out int rate) && Array.IndexOf(Playback.Speeds,rate)>=0)game.clock.Rate=rate;
            if(int.TryParse(Option("who"),out int id))game.Focus(id,true);
            if(Option("ai")=="on")
            {
                game.EnableLocal(true);
                Expect(game.ReflectNow(game.Selected>=0?game.Selected:0),"No local prompt");
                if(Option("ui")=="ai")game.Input(5,0,0,0,'l');
            }
        }
        void Report(long start,double ms)
        {
            Array.Sort(samples);
            var w=game.World;
            double P(double q)=>samples[(int)Math.Ceiling(q*samples.Length)-1];
            double memory=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576d;
            Debug.Log($"LUNE_BENCH {w.Data.scene} {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} MSAA={QualitySettings.antiAliasing} frames={samples.Length} fixed_dt=1/60 rate={game.clock.Rate} world_s={(w.Now-start)/(double)World.Hz:F2} towns={w.Towns.Count} alive={w.Population} in_view={game.OnScreen} mean_ms={ms/samples.Length:F3} median_ms={P(.5):F3} p95_ms={P(.95):F3} p99_ms={P(.99):F3} max_ms={P(1):F3} unity_alloc_MiB={memory:F1} gc_heap_MiB={GC.GetTotalMemory(false)/1048576d:F1}");
        }
        // A wall-clock run at the normal 60 Hz cap exercises real automatic saves.
        string liveFolder;
        Stopwatch liveTimer;
        double liveSeconds,livePrevious;
        long liveStart,liveAtSave;
        readonly System.Collections.Generic.List<double> liveFrames=new System.Collections.Generic.List<double>();
        void BeginLive()
        {
            liveFolder=Path.Combine(Path.GetTempPath(),"Lune.Live."+Guid.NewGuid().ToString("N"));
            game.Saves=new Archive(liveFolder);
            liveStart=game.World.Now;
            Debug.Log($"LUNE_LIVE start scene={game.World.Data.scene} alive={game.World.Population} rate={game.clock.Rate} date={game.World.Date}");
            liveTimer=Stopwatch.StartNew();
        }
        void TickLive()
        {
            double now=liveTimer.Elapsed.TotalMilliseconds;
            liveFrames.Add(now-livePrevious);
            livePrevious=now;
            double dt=Math.Min(.2,Time.unscaledDeltaTime);
            game.Frame(dt,width,height);
            liveSeconds+=dt;
            if(liveAtSave==0 && game.AutoSaving)
            {
                liveAtSave=game.World.Now;
                Debug.Log($"LUNE_AUTOSAVE started at {liveSeconds:F3}s tick={liveAtSave}");
            }
        }
        void FinishLive()
        {
            liveTimer.Stop();
            var elapsed=liveTimer.Elapsed.TotalSeconds;
            liveTimer=null;
            double progress=(game.World.Now-liveStart)/(double)World.Hz;
            Expect(liveSeconds>=185 && liveAtSave!=0 && game.FinishAutoSave(),"timed autosave");
            Expect(Math.Abs(progress-game.clock.Rate*liveSeconds)<.051,"simulated clock");
            var disk=game.Saves;
            var at=disk.Read(Archive.Auto,out bool backup).restored;
            Expect(!backup && at.Now==liveAtSave && game.World.Now>at.Now && game.World.Towns.Count==at.Towns.Count,"autosave instant");
            long gap=game.World.Now-at.Now;
            for(long i=0;i<gap;i++)at.Step();
            Compare(game.World,at);
            game.Saves=null;
            liveFrames.Sort();
            double Percentile(double q)=>liveFrames[(int)Math.Ceiling(q*liveFrames.Count)-1];
            Debug.Log($"LUNE_LIVE PASS real_s={elapsed:F3} game_s={progress:F2} saved_tick={liveAtSave} replay_s={gap/(double)World.Hz:F3} resolution={Screen.width}x{Screen.height} capped={Application.targetFrameRate} frames={liveFrames.Count} fps={liveFrames.Count/elapsed:F2} median_ms={Percentile(.5):F3} p95_ms={Percentile(.95):F3} p99_ms={Percentile(.99):F3} max_ms={Percentile(1):F3} alive={game.World.Population} local={game.World.Living.Count} visible={game.OnScreen} date={game.World.Date}");
        }
        static void Compare(World w,World copy)
        {
            Expect(w.Region==copy.Region && w.Towns.Count==copy.Towns.Count,"regional index");
            foreach(var a in w.Towns)
            {
                var b=copy.Towns[a.Region];
                Expect(a.Now==b.Now && a.Data.rng==b.Data.rng && a.Data.eventCount==b.Data.eventCount &&
                       a.Count==b.Count && a.Living.Count==b.Living.Count && a.Data.purses.Count==b.Data.purses.Count,
                       "replay of "+a.Region+" at "+a.Now);
                Expect(a.AutoAttack(false)==b.AutoAttack(false) && a.AutoAttack(true)==b.AutoAttack(true) &&
                       a.Court.nextTruce==b.Court.nextTruce && a.Court.refusals==b.Court.refusals,"attack policies and truce clock");
                foreach(var group in a.Data.companies)
                {
                    var other=b.Data.companies[group.id];
                    Expect(group.pursuit==other.pursuit && group.recalled==other.recalled && group.pursued==other.pursued &&
                        group.playerOrder==other.playerOrder && group.stage==other.stage,"company order replay");
                }
                foreach(var purse in a.Data.purses)Expect(purse.gold==b.Data.purses[purse.id].gold,"household funds");
                foreach(var p in a.Living)
                {
                    var q=b.PersonAt(p.id);
                    Expect(p.name==q.name && p.act==q.act && p.hp==q.hp && p.pos.x==q.pos.x && p.pos.z==q.pos.z &&
                           p.Ground.Distance(q.Ground)<.0001f && p.Stop.Distance(q.Stop)<.0001f,
                           "resident "+p.name+" in "+a.Region);
                }
            }
        }
        static void CheckArchive(Game g)
        {
            string folder=Path.Combine(Path.GetTempPath(),"Lune.Verify."+Guid.NewGuid().ToString("N"));
            var disk=new Archive(folder);
            var previous=g.Saves;
            try
            {
                g.Saves=disk;
                var before=g.World;
                long tick=before.Now;
                var timer=Stopwatch.StartNew();
                Expect(g.BeginAutoSave() && !g.BeginAutoSave(),"single auto writer");
                double freeze=timer.Elapsed.TotalMilliseconds;
                for(int i=0;i<World.Hz*20;i++)before.Step();
                Expect(g.FinishAutoSave(),"write while playing");
                double wait=timer.Elapsed.TotalSeconds;
                timer.Restart();
                var restored=disk.Read(Archive.Auto,out bool backup).restored;
                double load=timer.Elapsed.TotalSeconds;
                Expect(!backup && restored.Now==tick,"save boundary");
                for(int i=0;i<World.Hz*20;i++)restored.Step();
                Compare(before,restored);
                int entries=0;
                foreach(var t in before.Towns)entries+=t.Data.eventCount;
                Debug.Log($"LUNE_ARCHIVE OK towns={before.Towns.Count} region={before.Region} alive={before.Population} facts={entries} tick={tick} replay=20s freeze_ms={freeze:F3} write_and_sim_s={wait:F3} read_s={load:F3} disk_MiB={new FileInfo(disk.PathFor(Archive.Auto)).Length/1048576d:F2}");
            }
            finally
            {
                g.FinishAutoSave();g.Saves=previous;
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }
        static void CheckStops(Game game)
        {
            // Read an old layout with two pairs sharing the bench and its back.
            var w=new World(Scenario.Village);
            w.Data.living=true;
            foreach(var p in w.Living)
            {
                p.ClearApproach();p.pos=p.home;p.onDuty=false;w.SetAct(p,Intent.Rest,60);
            }
            foreach(int id in new[]{2,12,6,10})
            {
                var p=w.PersonAt(id);
                p.pos=p.job==Profession.Mage?Town.Seat:Town.Seats[2];
                w.SetAct(p,p.job==Profession.Mage?Intent.Read:Intent.Play,60);
            }
            w.Data.stopsAssigned=false;
            game.SetWorld(w);game.clock.Reset();
            game.Camera.focus=new System.Numerics.Vector3(2.06f,.95f,1.41f);game.Camera.height=5.5f;
            Expect(game.Save(Archive.Quick,true) && game.Load(Archive.Quick,true),"legacy positions");
            game.Frame(0,1280,720);
            w=game.World;
            var guest=w.PersonAt(12);
            Expect(w.Mage.Ground.Distance(guest.Ground)>.75f &&
                w.PersonAt(6).Ground.Distance(w.PersonAt(10).Ground)>.75f &&
                game.Drawables.FindAll(x=>x.visible && x.mesh.label=="Book").Count==2,"two books and two distinct viewers");
            var pt=game.Position(guest);
            game.Input(1,pt.X,pt.Y,0,0);game.Input(2,pt.X,pt.Y,0,0);
            Expect(game.Selected==12,"select standing reader");
            var start=guest.Ground;
            game.clock.Rate=0;game.Frame(1,1280,720);
            Expect(guest.Ground.Distance(start)<.0001f && w.Now==0,"paused feet");
            guest.plan=Intent.Play;
            Expect(w.Go(guest,Intent.Travel,Town.Seats[2]),"walk to crowded spot");
            game.clock.Rate=1;game.Frame(.35,1280,720);
            var mid=guest.Ground;var reserved=guest.Stop;
            Expect(mid.Distance(start)>.01f && game.Save(Archive.Quick,true) && game.Load(Archive.Quick,true),"save approach");
            guest=game.World.PersonAt(12);
            Expect(guest.Ground.Distance(mid)<.0001f && guest.Stop.Distance(reserved)<.0001f,"resume approach");
            game.clock.Rate=10;game.Frame(.8,1280,720);
            Expect(guest.Ground.Distance(reserved)<.001f && !guest.Walking,"finish approach");
            Debug.Log("LUNE_STANDING OK legacy layout, two readers, pick, pause, reserve, resume, x10");
        }
        static void CheckExploration(Game g)
        {
            g.SetWorld(new World(Scenario.Expedition));
            void Frame(double dt=0)=>g.Frame(dt,1280,800);
            bool Showing(Topic topic,int who)
            {
                foreach(var c in g.Conversations)if(c.who==who && c.what==topic)return true;
                return false;
            }
            Frame(5.85);
            Expect(Showing(Topic.Sword,0) && !g.Hud.Exists(c=>c.kind==1),"a customer points to the sword");
            g.Focus(0,true);Frame(1);
            Expect(Showing(Topic.Coins,1) && !g.Hud.Exists(c=>c.kind==1 && c.text==g.World.Hero.thought),"seller replies with coins");
            g.clock.Rate=0;Frame(2);
            Expect(g.Save(Archive.Quick,true) && g.Load(Archive.Quick,true),"save an exchange");
            Frame();
            Expect(Showing(Topic.Coins,1),"resume on the same speaker");
            g.clock.Rate=1;
            Frame(53);
            Expect(g.World.Party(g.World.Hero)?.depth==Descent.Library,"descend to the archive");
            var end=g.World.Now+World.Hz*52;
            while(!g.World.ChestOpen && g.World.Now<end)Frame(.25);
            Expect(g.World.ChestOpen && Showing(Topic.Treasure,0) && g.World.Data.victories>=3,"treasure after the guardian");
            long opened=g.World.Data.chestAt;
            Expect(g.Save(Archive.Quick,true) && g.Load(Archive.Quick,true),"resume the open chest");
            Frame(80);
            Expect(g.World.Data.chestAt==opened && g.World.Data.returns>0 && g.World.Hero.party<0 &&
                g.World.Data.journal.FindAll(e=>e.fact==Fact.Quest && e.line.Contains("宝箱")).Count==1,
                "one chest and a safe return");
            Debug.Log($"LUNE_DEPTHS OK icons, pause, saved speaker, three battles, chest={opened/(float)World.Hz:F2}s, reload and home");
        }
        static void CheckWorldEvents(Game g)
        {
            void Frame(double dt=0)=>g.Frame(dt,1280,800);
            void Tap(string title)
            {
                var item=g.Hud.Find(h=>h.kind==1 && h.text==title);
                Expect(item.text!=null,"event control "+title);
                float x=item.x+item.w*.5f,y=item.y+item.h*.5f;
                g.Input(1,x,y,0,0);g.Input(2,x,y,0,0);Frame();
            }
            g.SetWorld(new World(Scenario.Village));
            Frame(166);
            var original=g.World;var disk=g.Saves;
            g.Focus(original.Mage.id,true);
            g.clock.Rate=10;
            Expect(g.Save(Archive.Quick,true),"save the original world");
            long tick=original.Now;
            g.Input(5,0,0,0,'e');Frame(.5);
            Expect(g.MenuVisible && g.Hud.Exists(h=>h.text=="世界の異変を試す") && g.World.Now==tick,"open event menu");
            Tap("発症を見守る");
            Expect(g.InTrial && g.Saves==null && !g.BeginAutoSave() && !g.Save(Archive.Quick) && !g.Load(Archive.Quick),
                "trial cannot read or write the player's slots");
            Frame(12);
            Expect(g.World.Events.patients>=2 && g.World.Living.Count>1,"household illness");
            Tap("別の異変");Tap("功績");
            Expect(g.World.PersonAt(g.World.Events.anchor).Champion,"save a life and become a hero");
            Tap("別の異変");Tap("魔王城へ");
            var raid=g.World.ForeignColumn;
            Frame(13);
            Expect(raid?.intercepted==true && !g.World.AutoAttack(true) && !g.World.AutoAttack(false),
                "defend without a declaration of war");
            Frame(55);
            Expect(raid.stage==Journey.Complete && raid.seizedFood>0 && raid.seizedGold>0 &&
                raid.roster.TrueForAll(id=>g.World.PersonAt(id).act==Intent.Abroad),"raiders carry loot across the border");
            Tap("別の異変");Tap("王城へ");
            raid=g.World.ForeignColumn;
            Frame(68);
            Expect(raid.stage==Journey.Lost && raid.seizedFood==0 && raid.seizedGold==0 &&
                g.World.ForeignColumn==null,"guards can defeat the raiders on the road");
            Tap("別の異変");Tap("月の出を見る");
            Expect(g.World.Crimson && g.SkyEffect==1 && g.World.Hour==18,"moon at dusk");
            Tap("元の世界へ");
            Expect(!g.InTrial && g.Saves==disk && g.World==original && g.World.Now==tick && g.clock.Rate==10 &&
                g.Following==original.Mage.id && disk.Read(Archive.Quick,out _).town.tick==tick,"resume same world, camera and rate");
            var pos=g.Camera.focus;
            Expect(original.StartEvent(EventKind.Quake,0,2),"start quake");
            Frame();
            Expect(g.Camera.focus==pos && g.clock.Rate==10 && g.Hud.Exists(h=>h.text=="現地を見る  ›"),"passive notification");
            Tap("現地を見る  ›");Frame(.4);
            var s=original.Events;
            Expect(s.struck && s.damage>=2 && g.Following<0 && g.clock.Rate==10,"observe damaged buildings");
            Expect(g.Save(Archive.Auto,true) && g.Load(Archive.Auto,true) && g.World.Events.active==EventKind.Quake &&
                g.World.Events.damage==s.damage && g.World.Events.due==s.due && g.World.Events.random==s.random,
                "Unity event serialization");
            Frame(5);
            Expect(g.World.Events.active==EventKind.None && g.World.Events.count==1,"finish without duplicate damage");
            Debug.Log("LUNE_EVENTS OK E, isolation, care, champion, repulse and loot, moon, alert at x10, quake and reload");
        }
        static void VerifyPlayer()
        {
            string folder=Path.Combine(Path.GetTempPath(),"Lune.Play."+Guid.NewGuid().ToString("N"));
            var g=new Game(Scenario.Morning,folder){Saves=new Archive(folder)};
            void Frame(double dt=0)=>g.Frame(dt,1280,800);
            void Key(int key){g.Input(5,0,0,0,key);Frame();}
            void Tap(string label)
            {
                var b=g.Hud.Find(c=>c.kind==1 && c.text==label);
                Expect(b.text!=null,"button "+label);
                float x=b.x+b.w/2,y=b.y+b.h/2;
                g.Input(1,x,y,0,0);g.Input(2,x,y,0,0);Frame();
            }
            int Balance()=>g.World.Wallet(g.World.Hero).gold;
            try
            {
                Frame();Expect(g.Hud.Count==0 && Balance()==100,"hidden opening");
                var pos=g.Position(g.World.Hero);
                g.Input(3,pos.X,pos.Y,0,0);Frame();Tap("憑依");
                Key(32);Frame(1);
                Expect(g.World.Now==0 && g.Following==0 && g.World.Possessing(g.World.Hero) &&
                    !g.World.Hero.manual,"possession follows without interrupting the errand, pause");
                Key(32);Frame(7);
                Expect(Balance()==100 && g.World.Data.shop.sales==0,"before payment");
                Frame(2.45);
                Expect(Balance()==20 && g.World.Hero.equipped && g.World.Data.shop.revenue==80,"after payment");
                Key('s');Tap("手動セーブに保存");
                Frame(22);Expect(g.World.Data.atTrail,"bridge crossing");
                Expect(g.Load(Archive.Quick) && g.World.Now==189 && g.Following==0 &&
                    g.World.Possessing(g.World.Hero) && Balance()==20,"manual load");
                Expect(g.World.Court.ceremony==null,"no ceremony after loading a normal day");
                Frame(22);Expect(g.World.Data.atTrail && g.World.Data.shop.sales==1,"no double billing");
                Expect(g.Save(Archive.Quick),"replace");
                File.WriteAllText(g.Saves.PathFor(Archive.Quick),"truncated");
                Expect(g.Load(Archive.Quick) && g.World.Now==189 && Balance()==20,"backup recovery");
                Debug.Log("LUNE_SHOP OK 100G -> 20G, 1 sale, 80G revenue, follow, pause, save, travel and backup recovery");
                Key('n');Tap("星渡りの大陸");Tap("新しく始める");
                Expect(g.World.Population==1200 && g.Saves.Has(Archive.Before),"new world");
                Key('b');Tap("港町ベルナ");Key('x');Frame(15.6);
                Expect(g.World.Region==3 && g.World.Now==3120 && g.World.Towns.Count==16,"clock and atlas");
                CheckArchive(g);
                g.Input(6,0,0,0,0);
                Key('o');
                var fresh=new Game(Scenario.Morning,folder){Saves=g.Saves};
                Expect(fresh.Load(Archive.Auto) && fresh.clock.Rate==10,"quit and reopen");
                Compare(g.World,fresh.World);
                Expect(fresh.Load(Archive.Before) && fresh.World.Now==189,"restore previous scene");
                Expect(!fresh.RoofsVisible,"shared cutaway across restart and both earlier saves");
                Key('o');
                Key('n');Tap("小さな手");Tap("新しく始める");
                Frame(1);
                var infant=g.World.PersonAt(15);
                Expect(g.World.Data.scene==Scenario.Hearth && infant.guardian==7 && infant.mother==7 && infant.father==3 &&
                       g.World.Wallet(infant)==g.World.Wallet(g.World.PersonAt(3)),"same household");
                g.Focus(7,true);Key('i');Tap("家系図");
                Expect(g.Hud.Exists(c=>c.text=="ルカ") && g.Hud.Exists(c=>c.text==infant.name),"both children");
                Key('n');Tap("教会の灯");Tap("新しく始める");
                Frame(1);
                var guard=g.World.PersonAt(14);
                Expect(g.World.RecoveryOf(guard)==RevivalStage.Church && g.World.OnCall()!=null &&
                    g.World.MissingFee(guard)==21 && g.World.Destroyed(3),"at the chapel");
                pos=g.Position(g.World.Hero);g.Input(3,pos.X,pos.Y,0,0);Frame();Tap("憑依");
                pos=g.Position(guard);
                g.Input(1,pos.X,pos.Y,0,0);g.Input(2,pos.X,pos.Y,0,0);Frame();
                Tap("21Gを負担して蘇生");
                Expect(g.Following==guard.id && g.World.Possessing(guard) && !guard.manual &&
                    guard.Alive && Balance()==79 && guard.Recalls(0,MemoryKind.Rescued),"help from a neighbour");
                Expect(g.Save(Archive.Quick) && g.Load(Archive.Quick) && g.World.PersonAt(14).Alive &&
                    g.Following==14 && g.World.Possessing(g.World.PersonAt(14)),"possession after revival and reload");
                Debug.Log("LUNE_STORIES OK family tree, possession, litter hit, 21G aid, revived, follow and reopen");
                Key('n');Tap("噴水前の三つの輪");Tap("新しく始める");
                Frame(15.075);
                Expect(g.World.Data.scene==Scenario.Juggling && g.World.PersonAt(6).act==Intent.Perform &&
                    g.World.PersonAt(9).companion==6 && g.World.King!=null && g.World.Ruler!=null,"fountain show and both courts");
                int CountRings()=>g.Drawables.FindAll(p=>p.visible && p.mesh.label.EndsWith(" hoop",StringComparison.Ordinal)).Count;
                Expect(CountRings()==3,"visible hoops");
                var blue=g.Drawables.Find(p=>p.visible && p.mesh.label=="Sapphire hoop").position;
                Expect(blue.Y>3.5f && g.Camera.Project(blue).Y>.065f,"high toss framed");
                Expect(g.Save(Archive.Quick,true),"save a throw");
                Key('x');Frame(2);
                Expect(g.World.PersonAt(6).tasks==1 && CountRings()==0,"paid after bow, no extra props");
                Expect(g.Load(Archive.Quick),"restore a throw");Frame();
                var replay=g.Drawables.Find(p=>p.visible && p.mesh.label=="Sapphire hoop");
                Expect(CountRings()==3 && replay!=null && (replay.position-blue).Length()<.0001f,"sub-frame reconstruction");
                Key(32);Frame(2);
                Expect(g.World.Now==301 && (replay.position-blue).Length()<.0001f,"frozen in flight");
                Key(32);Frame(21);
                Expect(g.World.PersonAt(9).act!=Intent.Rest && g.World.PersonAt(6).tasks==1,"crowd and work resume");
                Debug.Log("LUNE_JUGGLING OK menu, three hoops, high throw, save, x10, resume, pause, dispersal");
                Key('n');Tap("大剣の稽古");Tap("新しく始める");
                Frame(3.175);
                int Visible(string name)=>g.Drawables.FindAll(p=>p.visible && p.mesh.label==name).Count;
                var loan=g.Drawables.Find(p=>p.mesh.label=="Stored greatsword");
                var target=g.Drawables.Find(p=>p.mesh.label=="Willow and straw");
                Expect(g.World.Data.scene==Scenario.Sparring && Town.Practising(g.World.Hero)==0 &&
                    !g.World.Hero.hasSword && !g.World.Hero.equipped && Balance()==100,"training without purchase");
                Expect(!loan.visible && Visible("Stored greatsword")==2 && Visible("Practice greatsword")==1 &&
                    Visible("Flying straw")>0,"first stroke");
                var before=g.Drawables.Find(p=>p.visible && p.mesh.label=="Practice greatsword");
                var point=before.World(Art.Draw.Y(-Art.TrainingBlade.Length));
                var bent=target.rotation;
                var fibre=g.Drawables.Find(p=>p.visible && p.mesh.label=="Flying straw").position;
                Key('i');
                Expect(g.Hud.Exists(c=>c.text!=null && c.text.Contains("大剣（稽古場の備品）")),"loan label");
                Key(27);
                Expect(g.Save(Archive.Quick,true),"save after the first stroke");
                Frame(2);
                Expect(target.rotation!=bent && Visible("Flying straw")==0,"straw settles");
                Frame(4.01);
                Expect(Visible("Flying straw")>0 && !loan.visible && g.World.Hero.tasks==0,"second stroke");
                Expect(g.Load(Archive.Quick),"restore drill");Frame();
                var restored=g.Drawables.Find(p=>p.visible && p.mesh.label=="Practice greatsword");
                Expect(restored!=null && (restored.World(Art.Draw.Y(-Art.TrainingBlade.Length))-point).Length()<.0001f &&
                    target.rotation==bent && !loan.visible && Visible("Stored greatsword")==2 &&
                    g.Drawables.Exists(p=>p.visible && p.mesh.label=="Flying straw" && (p.position-fibre).Length()<.0001f),
                    "sub-frame blade, post, rack and straw");
                Expect(g.World.Hero.next==256,"12.8 seconds on the simulation clock");
                Frame(9.60);
                Expect(g.World.Now==255 && !loan.visible && restored.visible,"held to the final tick");
                Frame(.05);
                Expect(loan.visible && !restored.visible && g.World.Hero.tasks==1 && !g.World.Hero.hasSword &&
                    !g.World.Hero.equipped && g.World.Now==256,"return on normal completion");
                Key('m');Tap("稽古場");
                foreach(var part in g.Drawables)
                    if(part.mesh.label=="Stored greatsword" || part.mesh.label=="Willow and straw")
                    {
                        var screen=g.Camera.Project(part.position);
                        Expect(screen.X>.04f && screen.X<.96f && screen.Y>.04f && screen.Y<.96f,"yard map framing");
                    }
                Expect(g.RoofsVisible && Visible(Town.Houses[(int)Place.Goods].name)==1,"default roofs stay up at the yard");
                Key(32);long paused=g.World.Now;
                g.Input(0,640,799,0,0);Frame(.3);
                Tap("屋根");
                Expect(!g.RoofsVisible && g.Hud.Exists(t=>t.text=="非表示") && g.World.Now==paused &&
                    Visible("Striped awning")==1 && Visible("Lune · chambers")==1 && Visible("Obsidian · chambers")==1,
                    "edge button opens both courts and retains canopies");
                g.Input(0,640,400,0,0);Frame(.4);Key(32);
                Expect(!g.Drawables.Exists(part=>part.visible && part.mesh.label==Town.Houses[(int)Place.Goods].name),
                       "foreground roof cutaway");
                Debug.Log("LUNE_SPARRING OK menu, loan label, two impacts, mid-stroke save, replay, return and yard map");
                CheckStops(g);
                Key('n');Tap("王女と軍議卓");Tap("新しく始める");
                Frame(3.85);
                Expect(g.World.King!=null && g.World.Court.royal.Active && Visible("Council · map pointer")==1,
                    "king, apprentice and officer");
                Expect(g.Save(Archive.Quick,true),"save council");
                Frame(12);
                Expect(g.World.Court.royal.meetings==1 && !g.World.Court.royal.Active,"council ends");
                string command=g.World.Court.royal.decision;
                Expect(g.Load(Archive.Quick),"load council");
                Frame(12);
                Expect(g.World.Court.royal.meetings==1 && g.World.Court.royal.decision==command,"replay council order");
                Key('r');Tap("軍議卓へ");
                Key('n');Tap("黒曜城の初鳴き");Tap("新しく始める");
                Frame(4.55);
                Expect(Visible("Firestone · shard")==8 && g.World.Court.hatchling<0 && g.Save(Archive.Quick,true),"save cracking egg");
                Frame(6.25);
                int chick=g.World.Court.hatchling;
                Expect(chick>=0 && g.World.PersonAt(chick).mother==g.World.Court.dragon && Visible("Amber dragon")==2,"life at the nest");
                Expect(g.Load(Archive.Quick),"load incubating egg");Frame(6.25);
                Expect(g.World.Court.hatchling==chick && g.World.PersonAt(chick).raisedBy==g.World.Court.keeper &&
                    g.World.Count==76 && Visible("Amber dragon")==2,"exactly one companion after resume");
                Frame(7);
                Expect(!g.World.NestActive && Visible("Firestone · shard")==0,"shell settled");
                Key('k');Tap("軍議卓へ");
                void ClickTable(CastlePlan area)
                {
                    var uv=g.Camera.Project(Art.Draw.P(area.table,.93f));
                    g.Input(1,uv.X*1280,uv.Y*800,0,0);g.Input(2,uv.X*1280,uv.Y*800,0,0);
                    long stamp=g.World.Now;
                    Frame(1);
                    Expect(g.MenuVisible && g.World.Now==stamp && g.Hud.Exists(x=>x.text=="配給のみ"),"plan while paused");
                }
                Expect(g.World.Possess(g.World.Ruler.id),"dark command");Frame();
                ClickTable(CastlePlan.Black);
                Tap("自動攻撃  ON");Expect(!g.World.AutoAttack(true),"fortress table switch");
                Tap("配給のみ");Tap("40％");Tap("命令を下す");
                Expect(!g.MenuVisible && g.World.Court.black.military==40,"black ration split");
                Key('n');Tap("王女と軍議卓");Tap("新しく始める");
                var rulerAt=g.Position(g.World.King);
                g.Input(3,rulerAt.X,rulerAt.Y,0,0);Frame();Tap("憑依");
                ClickTable(CastlePlan.Royal);
                Tap("自動攻撃  ON");Expect(!g.World.AutoAttack(false),"royal table switch");
                var unit=g.World.Data.people.Find(p=>g.World.AvailableForOrders(p,false));
                Tap(unit.name);Tap("守備");Tap("教会");Tap("30％");Tap("命令を下す");
                Expect(!g.MenuVisible && unit.posting==Posting.Defend && unit.dutyStation==(int)Place.Church &&
                    g.World.Court.royal.military==30 && g.Save(Archive.Quick,true) && g.Load(Archive.Quick),"post and save");
                Frame(35);
                Expect(g.World.PersonAt(unit.id).pos.Distance(Town.At(Place.Church))<1.3f,"march to posted facility");
                Debug.Log("LUNE_CASTLES OK two stories, mid-report and egg reloads, one birth, both maps, pause, rations, watch and resume");
                Key('n');Tap("王家を継ぐ子");Tap("新しく始める");
                Frame(5);
                var wards=g.World.Successors();
                Expect(wards.Count==1 && wards[0].AdoptedBy(g.World.King.id) && wards[0].age==17,"minor ward");
                int heir=wards[0].id;
                Key('r');Tap("家系図");
                Expect(g.Hud.Exists(b=>b.text!=null && b.text.StartsWith("養子",StringComparison.Ordinal)),"adoption in family tree");
                Key(27);
                Frame(30);
                Expect(g.World.Interregnum && g.World.Regent()?.name=="リゼット" &&
                    g.Save(Archive.Quick,true) && g.Load(Archive.Quick),"restore the regency");
                Frame(26);
                Expect(g.World.King?.id==heir && g.World.King.age==18 && g.World.Court.sovereigns==2 &&
                    g.World.King.adoptiveParents.Length==2 && g.World.Data.journal.FindAll(e=>e.fact==Fact.Adoption).Count==1,
                    "adopted heir takes the crown at adulthood");
                for(int i=0;i<100 && g.World.Court.ceremony?.started<0;i++)Frame(1);
                Frame(2);
                var ceremony=g.World.Court.ceremony;
                long ceremonyTick=g.World.Now;
                Expect(ceremony?.started>=0 && ceremony.guests.Count>0 && g.Save(Archive.Quick,true) &&
                    g.Load(Archive.Quick),"save and load during the coronation");
                var resumed=g.World.Court.ceremony;
                Expect(g.World.Now==ceremonyTick && resumed?.monarch==heir && resumed.started==ceremony.started &&
                    resumed.summoned==ceremony.summoned && resumed.guests.Count==ceremony.guests.Count,"same coronation");
                for(int i=0;i<ceremony.guests.Count;i++)
                    Expect(resumed.guests[i]==ceremony.guests[i],"same guest in each seat");
                Frame(Coronation.Duration);
                Expect(g.World.Court.ceremony==null && g.World.Data.journal.FindAll(e=>e.fact==Fact.Coronation).Count==1,
                    "end the restored celebration exactly once");
                Debug.Log("LUNE_LEGACY OK adoption, family tree, minority, regency, one accession and mid-ceremony reload");
                int both=0,quiet=0;
                foreach(Scenario story in Enum.GetValues(typeof(Scenario)))
                {
                    int number=(int)story+1;
                    Key('n');Tap(number.ToString("00"));Tap("新しく始める");
                    var world=g.World;
                    bool initial=number>6 && number!=11 && number!=13 && number!=14;
                    if(!initial)quiet++;
                    Expect(world.AutoAttack(false)==initial && world.AutoAttack(true)==initial && !world.TrucePending,story+" defaults");
                    Expect(world.Data.scene==story && world.IsRealm && world.King!=null && world.Court.founded &&
                        (story==Scenario.Succession?world.Data.army.predecessor>=0:world.Ruler!=null),story+" royal households");
                    Key('m');Tap("王城");
                    Expect(Visible("Lune · chambers")==1 && Visible("Lune · council")==1 &&
                        Visible("Lune · roof and curtain walls")==0 && g.OnScreen>0,story+" open palace");
                    Key('m');Tap("魔王城");
                    Expect(Visible("Obsidian · chambers")==1 && Visible("Obsidian · council")==1 &&
                        Visible("Obsidian · roof and curtain walls")==0 && Visible("Lune · chambers")==1 &&
                        Visible("Amber dragon")==1 && g.OnScreen>0 && g.World==world && world.Now==0,story+" open fortress");
                    g.Input(4,640,400,-80,0);Frame();
                    Expect(g.Camera.Overview && Visible("Lune · chambers")==1 && Visible("Obsidian · chambers")==1,
                        story+" zoom keeps interiors");
                    Key('o');
                    Expect(g.RoofsVisible && g.Camera.Overview && Visible("Lune · roof and curtain walls")==1 &&
                        Visible("Obsidian · roof and curtain walls")==1 && Visible("Obsidian · chambers")==0 &&
                        Visible(Town.Houses[(int)Place.Inn].name)==1 && world.Now==0,story+" show all roofs");
                    Key('o');
                    Expect(!g.RoofsVisible && Visible("Lune · chambers")==1 && Visible("Obsidian · chambers")==1 &&
                        Visible(Town.Houses[(int)Place.Inn].name+"・室内")==1,story+" hide all roofs");
                    Key('r');Tap(initial?"自動攻撃  ON":"自動攻撃  OFF");
                    Expect(world.AutoAttack(false)!=initial,story+" R switch");
                    bool previousDark=world.AutoAttack(true);
                    Key('k');Tap(previousDark?"自動攻撃  ON":"自動攻撃  OFF");
                    Expect(world.AutoAttack(true)!=previousDark,story+" K switch");
                    both++;
                }
                Debug.Log($"LUNE_ROOFS OK stories={both} O key, edge panel, courtyards, awning, zoom and preference reload");
                Debug.Log($"LUNE_ALL_COURTS OK stories={both} interiors={both*2} via N and M");
                Key('c');Key('m');Tap("全景を見る");
                Expect(g.Camera.Overview && !g.MenuVisible && g.Save(Archive.Quick,true),"whole capital shortcut");
                Key('c');Expect(!g.Camera.Overview && g.Load(Archive.Quick,true),"return to the square and resume");
                g.Frame(0,900,1200);
                Expect(g.Camera.Overview && g.Camera.height>120,"portrait overview");
                Frame();Expect(g.Camera.Overview && g.Camera.height<80,"landscape overview");
                Debug.Log($"LUNE_OVERVIEW OK stories={both} wheel, atlas, save, portrait and landscape");
                Key('n');Tap("05");Tap("新しく始める");
                Key('k');Tap("自動攻撃  OFF");Key(27);Frame(1.35);
                Expect(g.World.AutoAttack(true) && !g.World.AutoAttack(false) && !g.World.TrucePending,"one side only");
                Key('r');Tap("自動攻撃  OFF");g.World.Data.rng=1;
                Key('k');Tap("自動攻撃  ON");
                long deadline=g.World.Now+15*World.Hz;
                Expect(g.World.TrucePending && g.World.Court.nextTruce==deadline &&
                    g.Hud.Exists(t=>t.text!=null && t.text.Contains("次の判定まで 15秒")),"immediate response");
                Expect(g.Save(Archive.Quick,true) && g.Load(Archive.Quick) && g.World.Court.nextTruce==deadline &&
                    g.World.AutoAttack(false) && !g.World.AutoAttack(true),"resume pending response");
                Frame(14.95);
                Expect(g.World.Court.refusals==1 && g.World.Now==deadline-1,"wait 299 ticks");
                Frame(.05);
                Expect(g.World.Court.refusals!=1 && g.World.Now==deadline,"retry at 300 ticks");
                Debug.Log($"LUNE_TRUCE OK defaults_off={quiet} defaults_on={both-quiet} switches={both*2} tables=2 retry_ticks={15*World.Hz} save=OK");
                CheckExploration(g);
                CheckWorldEvents(g);
                Debug.Log("LUNE_CHECK PASS runtime");
            }
            finally
            {
                g.FinishAutoSave();
                if(Directory.Exists(folder))Directory.Delete(folder,true);
            }
        }
    }
}
