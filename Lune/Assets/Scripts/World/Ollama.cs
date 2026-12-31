using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#if !UNITY_5_3_OR_NEWER && !UNITY_6000_3_OR_NEWER
using System.Text.Json;
#endif

namespace Lune
{
    public sealed class LocalStories : IStoryteller
    {
        public const string Model="gpt-oss:20b";
        public const string Distribution="f38aa0c53da5f8c49d08c43a99df24ff53167fe68e24664a7777288e7656fdfe";
        const string Instructions="中世の架空の町の人物になり、候補の中から一つだけ選ぶ。JSONのみ。turnは指定番号、optionは候補番号。"+
            "reasonに本人の動機を日本語で短く一文。lineはその人の自然な話し言葉で5〜18字の独り言を一文。"+
            "例『今度は一緒に行きたいな。』『帰ってこられてよかった。』。詩や標語、比喩、名前、数字、説明、引用符は避ける。";
        static readonly HttpClient Local=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false,UseCookies=false})
        {
            BaseAddress=new Uri("http://127.0.0.1:11434/"),MaxResponseContentBufferSize=524288,
            Timeout=TimeSpan.FromSeconds(World.TimeToChoose)
        };

        [Serializable] sealed class Catalog {public Item[] models=Array.Empty<Item>();}
        [Serializable] sealed class Item
        {
            public string name="",digest="",remote_model="",remote_host="";
        }
        [Serializable] sealed class Envelope
        {
            public string model="";
            public bool done=false;
            public string done_reason="";
            public Chat message=null;
        }
        [Serializable] sealed class Chat {public string role="",content="";}
        [Serializable] sealed class Input
        {
            public string model=Model,think="low",keep_alive="3m";
            public bool stream=false;
            public Chat[] messages;
            public SettingsAI options=new SettingsAI();
            public OutputSchema format=new OutputSchema();
        }
        [Serializable] sealed class SettingsAI
        {
            public int num_ctx=4096,num_predict=420;
            public float temperature=.36f;
        }
        [Serializable] sealed class OutputSchema
        {
            public string type="object";
            public SchemaFields properties=new SchemaFields();
            public string[] required={"turn","option","reason","line"};
            public bool additionalProperties=false;
        }
        [Serializable] sealed class SchemaFields
        {
            public IntegerField turn=new IntegerField(),option=new IntegerField();
            public TextField reason=new TextField(),line=new TextField();
        }
        [Serializable] sealed class IntegerField {public string type="integer";public int[] @enum;}
        [Serializable] sealed class TextField {public string type="string";}
#if UNITY_5_3_OR_NEWER || UNITY_6000_3_OR_NEWER
        static string Encode(Input data)=>UnityEngine.JsonUtility.ToJson(data);
        static T Decode<T>(string data)=>UnityEngine.JsonUtility.FromJson<T>(data);
#else
        static readonly JsonSerializerOptions Json=new JsonSerializerOptions{IncludeFields=true,MaxDepth=20};
        static string Encode(Input data)=>JsonSerializer.Serialize(data,Json);
        static T Decode<T>(string data)=>JsonSerializer.Deserialize<T>(data,Json);
#endif
        public static bool IsOfficial(string list)
        {
            if(string.IsNullOrEmpty(list))return false;
            var catalog=Decode<Catalog>(list);
            if(catalog?.models==null)return false;
            int matches=0;
            foreach(var item in catalog.models)
            {
                if(item==null || item.name!=Model)continue;
                if(item.digest!=Distribution || !string.IsNullOrEmpty(item.remote_model) || !string.IsNullOrEmpty(item.remote_host))return false;
                matches++;
            }
            return matches==1;
        }
        public static string Body(SceneChoice choice)
        {
            if(choice.turn<=0 || choice.count<2 || choice.count>16)throw new ArgumentException("候補の形式");
            var data=new Input {messages=new[]{new Chat{role="system",content=Instructions},new Chat{role="user",content=choice.prompt}}};
            var fields=data.format.properties;
            fields.turn.@enum=new[]{choice.turn};
            fields.option.@enum=new int[choice.count];
            for(int i=0;i<choice.count;i++)fields.option.@enum[i]=i;
            return Encode(data);
        }
        public static Proposal Parse(string envelope)
        {
            if(string.IsNullOrEmpty(envelope))return null;
            var answer=Decode<Envelope>(envelope);
            if(answer==null || answer.model!=Model || !answer.done || answer.done_reason!="stop" ||
                answer.message==null || answer.message.role!="assistant" || string.IsNullOrEmpty(answer.message.content) ||
                answer.message.content.Length>1000)return null;
            return Decode<Proposal>(answer.message.content);
        }

        public Task<Proposal> Pick(SceneChoice choice,CancellationToken cancel)=>Task.Run(async ()=>{
            // Read the installed manifest first. There is no pull, redirect, tool call or alternate endpoint.
            using(var tags=await Local.GetAsync("api/tags",cancel).ConfigureAwait(false))
            {
                tags.EnsureSuccessStatusCode();
                if(!IsOfficial(await tags.Content.ReadAsStringAsync().ConfigureAwait(false)))
                    throw new InvalidOperationException("対象のローカルモデルがありません");
            }
            using(var data=new StringContent(Body(choice),Encoding.UTF8,"application/json"))
            using(var response=await Local.PostAsync("api/chat",data,cancel).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var content=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                cancel.ThrowIfCancellationRequested();
                return Parse(content);
            }
        },cancel);
    }
}
