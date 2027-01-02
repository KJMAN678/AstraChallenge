using System;
using System.IO;
using System.Collections.Generic;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Text;
using static Lune.Art.Draw;
#if !UNITY_5_3_OR_NEWER && !UNITY_6000_3_OR_NEWER
using System.Text.Json;
#endif

namespace Lune.Play
{
    [Serializable] public sealed class Snapshot
    {
        public int version=1, selected=-1, following=-1, speed=1;
        public bool watchingPursuit,overview;
        public double fraction;
        public State town;
        public List<State> others=new List<State>();
        [NonSerialized] internal World restored;
        public float x,y,z,zoom;
        internal Snapshot Freeze()
        {
            var copy=(Snapshot)MemberwiseClone();
            copy.restored=null;
            copy.town=town.CopyForSave();
            copy.others=others.ConvertAll(t=>t.CopyForSave());
            return copy;
        }
    }

    // All changes land in a new file in the same directory. Keep one previous good copy.
    public sealed class Archive
    {
        readonly string directory;
        readonly HashSet<string> recovered=new HashSet<string>();
        public const string Quick="journey", Auto="last", Before="before-switch";
        public Archive(string folder){directory=folder;}
        public string PathFor(string slot)
        {
            if(slot!=Auto && slot!=Quick && slot!=Before)throw new ArgumentException("不明な保存先");
            return Path.Combine(directory,slot+".json.gz");
        }
        // Preserve previous previews' uncompressed files on disk. Read them until
        // the first successful save in the new format.
        string CurrentFile(string slot)
        {
            string file=PathFor(slot);
            if(File.Exists(file)||File.Exists(file+".bak"))return file;
            return file.Substring(0,file.Length-3);
        }
        public bool Has(string slot)
        {
            string file=CurrentFile(slot);
            return File.Exists(file) || File.Exists(file+".bak");
        }
        public string Label(string slot)
        {
            string file=CurrentFile(slot);
            if(!File.Exists(file))file+=".bak";
            return File.Exists(file)?File.GetLastWriteTime(file).ToString("MM/dd   HH:mm"):"空き";
        }
#if UNITY_5_3_OR_NEWER || UNITY_6000_3_OR_NEWER
        static void WriteTo(Stream stream,Snapshot state)
        {
            var bytes=Encoding.UTF8.GetBytes(UnityEngine.JsonUtility.ToJson(state));
            stream.Write(bytes,0,bytes.Length);
        }
        static Snapshot ReadFrom(Stream input)
        {
            // JsonUtility writes a null inline Coronation as a default object.
            // Only undo that exact placeholder. Validate real ceremonies as usual.
            void RestoreAbsence(State state)
            {
                var c=state?.court?.ceremony;
                if(c!=null && c.monarch==-1 && c.summoned==-1 && c.started==-1 && c.guests?.Count==0)
                    state.court.ceremony=null;
            }
            using(var text=new StreamReader(input,Encoding.UTF8))
            {
                var snapshot=UnityEngine.JsonUtility.FromJson<Snapshot>(text.ReadToEnd());
                RestoreAbsence(snapshot?.town);
                if(snapshot?.others!=null)foreach(var other in snapshot.others)RestoreAbsence(other);
                return snapshot;
            }
        }
#else
        static readonly JsonSerializerOptions Options=new JsonSerializerOptions{
            IncludeFields=true,IgnoreReadOnlyProperties=true,MaxDepth=48,
            Encoder=System.Text.Encodings.Web.JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.All)
        };
        static void WriteTo(Stream stream,Snapshot state)=>JsonSerializer.Serialize(stream,state,Options);
        static Snapshot ReadFrom(Stream input)=>JsonSerializer.Deserialize<Snapshot>(input,Options);
#endif
        public void Write(string slot,Snapshot state)
        {
            string file=PathFor(slot),temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            Directory.CreateDirectory(directory);
            try
            {
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    using(var packed=new GZipStream(stream,CompressionLevel.Fastest,true))
                        WriteTo(packed,state);
                    stream.Flush(true);
                }
                if(File.Exists(file))File.Replace(temp,file,recovered.Contains(file)?null:file+".bak");
                else File.Move(temp,file);
                recovered.Remove(file);
            }
            finally {if(File.Exists(temp))File.Delete(temp);}
        }
        public Snapshot Read(string slot,out bool backup)
        {
            string file=PathFor(slot),plain=file.Substring(0,file.Length-3);
            backup=false;
            Exception problem=null;
            foreach(string path in new[]{file,file+".bak",plain,plain+".bak"})
            {
                if(!File.Exists(path))continue;
                try
                {
                    var state=ReadFile(path);
                    backup=problem!=null||path.EndsWith(".bak",StringComparison.Ordinal);
                    if(backup)recovered.Add(file);
                    return state;
                }
                catch(Exception e){problem??=e;}
            }
            throw problem??new FileNotFoundException("保存記録がありません",file);
        }
        static Snapshot ReadFile(string file)
        {
            Snapshot s;
            using(var input=File.OpenRead(file))
            {
                if(file.EndsWith(".gz",StringComparison.Ordinal)||file.EndsWith(".gz.bak",StringComparison.Ordinal))
                {
                    using(var packed=new GZipStream(input,CompressionMode.Decompress))
                        s=ReadFrom(packed);
                }
                else s=ReadFrom(input);
            }
            if(s==null||s.version!=1 || s.town==null || s.town.version!=1 || s.town.tick<0 ||
               !(s.zoom>=2 && s.zoom<=Art.Lens.MaxHeight) || !(s.fraction>=-.00001d && s.fraction<1) ||
               !(Math.Abs(s.x)<200 && Math.Abs(s.y)<100 && Math.Abs(s.z)<200) ||
               Array.IndexOf(Playback.Speeds,s.speed)<0)
                throw new InvalidDataException("記録の形式が異なります");
            s.restored=World.Restore(s.town,s.others);
            return s;
        }
    }

    public sealed partial class Game
    {
        public Archive Saves {get;set;}
        float autoTimer;
        Task autoWrite;
        string pendingLoad;
        int pendingNew=-1;
        public Snapshot Snapshot()=>new Snapshot{
            town=World.Data,others=World.OtherTowns(),selected=selected,following=follow,
            watchingPursuit=watchChase?.Pursuing==true && watchChase.leader==follow,
            x=Camera.focus.X,y=Camera.focus.Y,z=Camera.focus.Z,zoom=Camera.height,overview=Camera.Overview,
            speed=clock.Rate,fraction=clock.Remainder
        };
        internal bool AutoSaving=>autoWrite!=null;
        void SaveError(Exception e)
        {
            Console.Error.WriteLine("Lune save: "+e.Message);
            Message("保存できませんでした。空き容量と権限をご確認ください");
        }
        internal bool BeginAutoSave()
        {
            if(Saves==null || AutoSaving)return false;
            try
            {
                var disk=Saves;
                var state=Snapshot().Freeze();
                autoWrite=Task.Run(()=>disk.Write(Archive.Auto,state));
                autoTimer=0;
                return true;
            }
            catch(Exception e){SaveError(e);return false;}
        }
        // Never overlap writes or change the timeline while the previous file
        // is being replaced. Normal frames only collect already finished work.
        internal bool FinishAutoSave()
        {
            if(autoWrite==null)return true;
            try{autoWrite.GetAwaiter().GetResult();return true;}
            catch(Exception e){SaveError(e);return false;}
            finally{autoWrite=null;}
        }
        public bool Save(string slot,bool silent=false)
        {
            FinishAutoSave();
            if(Saves==null)return false;
            try
            {
                Saves.Write(slot,Snapshot());
                if(!silent)Message("この世界を保存しました");
                autoTimer=0;
                return true;
            }
            catch(Exception e){SaveError(e);return false;}
        }
        public bool Load(string slot,bool silent=false)
        {
            FinishAutoSave();
            if(Saves==null || !Saves.Has(slot))return false;
            try
            {
                Snapshot state=Saves.Read(slot,out bool backup);
                SetWorld(state.restored);autoTimer=0;
                Select(Get(state.selected)?.id??-1);
                follow=Get(state.following)?.id??-1;
                // Old saves had two modes. Keep an order already in progress,
                // but return to daily life after it ends just like a new order.
                if(World.Data.controlled>=0)
                {
                    World.Data.guided=true;
                    if(follow!=World.Data.controlled && Get(follow)?.CanFight==true)follow=-1;
                }
                else if(Get(follow)?.CanFight==true)World.Possess(follow,true);
                if(state.watchingPursuit && World.Party(Get(follow)) is Company chase && chase.Pursuing && chase.leader==follow)
                    watchChase=chase;
                Camera.focus=P(state.x,state.y,state.z);Camera.height=state.zoom;
                if(state.overview)Camera.ShowMap();
                clock.Reset(state.fraction);clock.Rate=state.speed;
                if(backup)Message("直前のバックアップから復元しました");
                else if(!silent)Message("記録から再開しました");
                return true;
            }
            catch(Exception e)
            {
                Console.Error.WriteLine("Lune load: "+e.Message);
                Message("記録を開けませんでした。現在の世界を続けます");
                return false;
            }
        }
        void StoreIfNeeded(float dt)
        {
            if(autoWrite!=null && autoWrite.IsCompleted)FinishAutoSave();
            if(Saves==null || page==Page.Trials || clock.Rate==0 || dt==0)return;
            autoTimer+=dt;
            if(autoTimer>=180 && !AutoSaving)
            {
                autoTimer=0;
                BeginAutoSave();
            }
        }
        void SaveMenu()
        {
            if(Saves==null){Close();return;}
            Sheet("旅の記録","終了時とプレイ中の3分ごとに自動保存します。",553,399,Mark.Book);
            float x=pageX+27,y=pageY+105,w=pageW-54;
            void Row(string name,string slot)
            {
                bool exists=Saves.Has(slot);
                Text(name,x,y,175,48,16,Paper,0,1);
                Text(slot==Archive.Auto && AutoSaving?"保存中…":Saves.Label(slot),x+180,y,139,48,14,exists?Gold:Pale);
                if(exists)
                {
                    bool last=slot==Archive.Auto;
                    Tag("ここから再開",x+w-144,y+4,144,40,Button.Load,slot==Archive.Quick?0:last?1:2);
                }
                y+=61;
            }
            Row("手動セーブ",Archive.Quick);
            Row("自動セーブ",Archive.Auto);
            Row("場面を切り替える前",Archive.Before);
            Tag("手動セーブに保存",x,pageY+pageH-86,w,48,Button.Save,0,true,16);
        }
        void Confirm()
        {
            string label=pendingNew>=0?"「"+sceneTitles[pendingNew]+"」を始めますか？":
                         pendingLoad!=null?"記録を読み込みますか？":"手動セーブを上書きしますか？";
            string help=pendingNew>=0||pendingLoad!=null?"今の世界を「場面を切り替える前」に残してから移動します。":
                "自動セーブと切り替え前の記録はそのまま残ります。";
            Sheet(label,help,570,186);
            Tag("戻る",pageX+26,pageY+112,164,45,Button.Close);
            Tag(pendingNew>=0?"新しく始める":pendingLoad!=null?"読み込む":"上書き保存",pageX+205,pageY+112,pageW-231,45,Button.Accept,0,true);
        }
        void ChangeScene(int id)
        {
            if(InTrial){Show(Page.Trials);return;}
            if(id<0||id>=ScenarioCount)return;
            if(Saves==null){SetWorld(Lune.World.NewStory((Scenario)id));return;}
            pendingNew=id;pendingLoad=null;Show(Page.Confirm);
        }
        void SaveClick(Button b,int arg)
        {
            switch(b)
            {
                case Button.Settings:if(Saves!=null)Show(Page.Preferences);return;
                case Button.Save:
                    if(Saves==null)return;
                    if(!Saves.Has(Archive.Quick)){Close();Save(Archive.Quick);return;}
                    pendingNew=-1;pendingLoad=null;Show(Page.Confirm);return;
                case Button.Load:
                    pendingNew=-1;
                    pendingLoad=arg==0?Archive.Quick:arg==1?Archive.Auto:Archive.Before;
                    Show(Page.Confirm);return;
                case Button.Accept:
                    if(page!=Page.Confirm || Saves==null)return;
                    Close();
                    if(pendingNew>=0)
                    {
                        if(Save(Archive.Before,true))SetWorld(Lune.World.NewStory((Scenario)pendingNew));
                    }
                    else if(pendingLoad!=null)
                    {
                        if(pendingLoad==Archive.Before)
                        {
                            // Load the old world first, then put the current world into its place.
                            var current=Snapshot();
                            if(Load(pendingLoad))
                                try{Saves.Write(Archive.Before,current);}
                                catch(IOException){Message("読み込みましたが、切り替え前の記録は残せませんでした");}
                        }
                        else if(Save(Archive.Before,true))Load(pendingLoad);
                    }
                    else Save(Archive.Quick);
                    return;
            }
        }
    }
}
