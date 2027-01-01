using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Lune.Art;
using Lune.Play;
using UnityEngine;
using UnityEngine.Rendering;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;

namespace Lune.Player
{
    [DefaultExecutionOrder(-100)]
    public sealed partial class LunePlayer : MonoBehaviour
    {
        readonly Vector4[] lamps=new Vector4[8];
        Camera eye;
        Light sun;
        Game game;
        int sceneId=-1;
        readonly Dictionary<Geo,Mesh> catalogue=new Dictionary<Geo,Mesh>();
        readonly Dictionary<Surface,Material> paints=new Dictionary<Surface,Material>();
        readonly List<Transform> parts=new List<Transform>();
        HudRenderer hud;
        UnityMusic soundtrack;
        int frames;
        string capture;
        int width,height;
        float scale;
#if UNITY_EDITOR
        public long SimulationTick=>game?.World.Now??-1;
#endif
        static Vector3 Map(V v)=>new Vector3(v.X,v.Y,v.Z);
        static Quaternion Map(Q q)=>new Quaternion(q.X,q.Y,q.Z,q.W);
        static string Option(string flag,string fallback="")
        {
            string[] args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"--lune-"+flag);
            return index>=0 && index+1<args.Length?args[index+1]:fallback;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if(FindFirstObjectByType<LunePlayer>()!=null)return;
            new GameObject("Lune").AddComponent<LunePlayer>();
        }
        void Awake()
        {
            Application.targetFrameRate=60;
            QualitySettings.vSyncCount=0;
            QualitySettings.antiAliasing=4;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=84;
            QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades=1;
            QualitySettings.shadowProjection=ShadowProjection.CloseFit;
            QualitySettings.pixelLightCount=2;
            eye=Camera.main;
            if(!eye){eye=new GameObject("Bell Square",typeof(Camera)).GetComponent<Camera>();eye.tag="MainCamera";}
            if(FindFirstObjectByType<AudioListener>()==null)eye.gameObject.AddComponent<AudioListener>();
            eye.orthographic=true;eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.76f,.81f,.78f);
            eye.allowHDR=false;eye.allowMSAA=true;eye.nearClipPlane=.15f;eye.farClipPlane=150;
            eye.renderingPath=RenderingPath.Forward;
            sun=RenderSettings.sun;
            if(sun==null)sun=new GameObject("Sun",typeof(Light)).GetComponent<Light>();
            sun.type=LightType.Directional;sun.intensity=1;sun.shadows=LightShadows.Soft;
            sun.shadowCustomResolution=4096;sun.shadowBias=.14f;sun.shadowNormalBias=.18f;sun.shadowStrength=1;
            RenderSettings.sun=sun;

            capture=Option("capture");
            diagnostic=capture.Length>0 || Option("check")!="" || Option("bench")!="";
            if(diagnostic)Application.runInBackground=true;
            try
            {
                if(!Enum.TryParse(Option("scene","Morning"),true,out Scenario mode) ||
                    !Enum.IsDefined(typeof(Scenario),mode))mode=Scenario.Morning;
                game=new Game(mode,diagnostic?null:Application.persistentDataPath);
                soundtrack=new UnityMusic(gameObject,game.Music,!diagnostic);
                Measure();
                if(diagnostic)PrepareTest();
                else
                {
                    game.Saves=new Archive(Path.Combine(Application.persistentDataPath,"Lune"));
                    if(Option("scene")=="")game.Load(Archive.Auto,true);
                }
                double.TryParse(Option("seconds","0"),NumberStyles.Float,CultureInfo.InvariantCulture,out double seconds);
                game.StartPreview(seconds,Option("camera"),Option("ui"),width,height);
                if(diagnostic)TestView();
                game.Frame(0,width,height);
                Visuals();
#if !UNITY_EDITOR
                if(diagnostic)StartCoroutine(Capture());
#endif
            }
            catch(Exception ex)
            {
                if(!diagnostic)throw;
                FailCheck(ex);
            }
        }

        void Measure()
        {
            // In a docked Editor, Game view can be smaller than the normal window.
            scale=Mathf.Clamp(Mathf.Min(Screen.width/1250f,Screen.height/780f),.1f,2.5f);
            width=Mathf.RoundToInt(Screen.width/scale);height=Mathf.RoundToInt(Screen.height/scale);
        }
        void Update()
        {
            Measure();
            if(game==null || finished)return;
            if(!diagnostic)game.Frame(frames++==0?0:Math.Min(.2,Time.unscaledDeltaTime),width,height);
            else if(liveTimer!=null)TickLive();
            else if(samples!=null || game.LocalEnabled || checkPlay)game.Frame(1d/60,width,height);
            if(!diagnostic)soundtrack.Apply(Time.unscaledDeltaTime);
            Visuals();
        }
        System.Collections.IEnumerator Capture()
        {
            var end=new WaitForEndOfFrame();
            for(int i=0;i<(samples==null?8:40);i++)yield return end;
            if(Option("check")=="music")
            {
                var test=CheckMusicOutput();
                while(!finished)
                {
                    bool more;
                    try{more=test.MoveNext();}
                    catch(Exception e){FailCheck(e);break;}
                    if(!more)break;
                    yield return test.Current;
                }
                if(finished)yield break;
            }
            if(Option("check")=="live")
            {
                BeginLive();
                while(liveSeconds<185 && liveTimer.Elapsed.TotalSeconds<300)yield return end;
                try{FinishLive();}
                catch(Exception e){FailCheck(e);}
                if(finished)yield break;
            }
            if(samples!=null)
            {
                long start=game.World.Now;
                var timer=System.Diagnostics.Stopwatch.StartNew();
                double previous=0;
                for(int i=0;i<samples.Length;i++)
                {
                    yield return end;
                    double now=timer.Elapsed.TotalMilliseconds;
                    samples[i]=now-previous;previous=now;
                }
                Report(start,previous);
            }
            if(game.LocalEnabled)
            {
                float limit=Time.realtimeSinceStartup+World.TimeToChoose+1;
                while(game.World.Pending>0 && Time.realtimeSinceStartup<limit)yield return end;
                var world=game.World;
                Debug.Log($"LUNE_AI model={LocalStories.Model} accepted={world.Accepted} skipped={world.Skipped} pending={world.Pending} wait={world.WaitSeconds:F3}s {world.LastResult} {world.LastLine}");
            }
            try
            {
                if(capture.Length!=0)
                {
                    Texture2D image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                    image.Apply();
                    File.WriteAllBytes(capture,image.EncodeToPNG());
                    Debug.Log("LUNE_CAPTURE "+capture);
                    Destroy(image);
                }
                finished=true;
                Application.Quit(0);
            }
            catch(Exception ex){FailCheck(ex);}
        }

        public static Mesh MeshFrom(Geo shape)
        {
            var vertices=new Vector3[shape.Count];
            var normals=new Vector3[shape.Count];
            var colors=new Color32[shape.Count];
            for(int i=0;i<shape.Count;i++)
            {
                vertices[i]=Map(shape.points[i]);normals[i]=Map(shape.normals[i]);
                int color=shape.colors[i];
                colors[i]=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
            }
            var mesh=new Mesh{name=shape.label};
            if(shape.Count>=65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.vertices=vertices;mesh.normals=normals;mesh.colors32=colors;
            mesh.SetTriangles(shape.indices,0);
            mesh.RecalculateBounds();
            return mesh;
        }
        Material Paint(Surface kind)
        {
            if(paints.TryGetValue(kind,out var m))return m;
            Shader shader=Resources.Load<Shader>("Lune");
            if(shader==null)throw new InvalidOperationException("Resources/Lune.shader が読み込めません");
            m=new Material(shader){name="Lune "+kind};
            m.SetFloat("_Surface",(float)kind);
            if(kind==Surface.Shade||kind==Surface.Glass||kind==Surface.Weather)
            {
                m.SetInt("_Write",0);
                m.SetInt("_Src",(int)BlendMode.SrcAlpha);
                m.SetInt("_Dst",(int)BlendMode.OneMinusSrcAlpha);
                m.renderQueue=3000;
            }
            if(kind==Surface.Flare)
            {
                m.SetInt("_Write",0);
                m.SetInt("_Src",(int)BlendMode.One);
                m.SetInt("_Dst",(int)BlendMode.One);
                m.renderQueue=3001;
            }
            paints.Add(kind,m);return m;
        }
        void AddPart(Piece part)
        {
            if(part.mesh.Count==0){parts.Add(null);return;}
            var go=new GameObject(part.mesh.label,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            if(!catalogue.TryGetValue(part.mesh,out var mesh))
            {
                mesh=MeshFrom(part.mesh);catalogue.Add(part.mesh,mesh);
                mesh.UploadMeshData(true);
            }
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var render=go.GetComponent<MeshRenderer>();
            render.sharedMaterial=Paint(part.surface);
            render.shadowCastingMode=part.casts?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
            render.receiveShadows=true;
            render.lightProbeUsage=LightProbeUsage.Off;
            render.reflectionProbeUsage=ReflectionProbeUsage.Off;
            parts.Add(go.transform);
        }
        MaterialPropertyBlock flareLight;
        void Visuals()
        {
            Lens lens=game.Camera;
            eye.orthographicSize=lens.height*.5f;
            // The near edge of the ground moves towards the camera as the
            // orthographic view widens. Keep fog relative to the focal plane.
            float distance=lens.EyeDistance;
            eye.transform.SetPositionAndRotation(Map(lens.focus-Lens.Forward*distance),Map(Lens.Orientation));
            eye.farClipPlane=Math.Max(150,2*distance+12);
            float shadows=Math.Max(84,2*distance-8);
            if(QualitySettings.shadowDistance!=shadows)QualitySettings.shadowDistance=shadows;
            Shader.SetGlobalFloat("_EyeDistance",distance);
            sun.transform.rotation=Quaternion.LookRotation(-Map(game.Sun),Vector3.up);
            Shader.SetGlobalFloat("_WorldSeconds",game.Seconds);
            Shader.SetGlobalVector("_DayTone",new Vector4(game.Daylight,game.Amber,game.Wet,0));
            Shader.SetGlobalVector("_Market",new Vector4(-4.995f,1.78f,.755f,0));
            for(int k=0;k<8;k++)lamps[k]=Map(game.Lamps[k]);
            Shader.SetGlobalVectorArray("_Lights",lamps);
            Shader.SetGlobalVector("_Climate",new Vector4(game.World.Season,game.World.WeatherIndex,game.SkyEffect,0));
            Shader.SetGlobalVector("_Tracked",Map(game.OcclusionPoint));
            if(game.generation!=sceneId)
            {
                ClearMeshes();
                foreach(var part in game.Drawables)AddPart(part);
                sceneId=game.generation;
            }
            while(parts.Count<game.Drawables.Count)AddPart(game.Drawables[parts.Count]);
            for(int i=0;i<parts.Count;i++)
            {
                Transform t=parts[i];if(!t)continue;
                Piece p=game.Drawables[i];
                if(p.visible!=t.gameObject.activeSelf)t.gameObject.SetActive(p.visible);
                if(!p.visible)continue;
                if(p.surface==Surface.Flare)
                {
                    if(flareLight==null)flareLight=new MaterialPropertyBlock();
                    flareLight.SetFloat("_Brightness",p.brightness);
                    t.GetComponent<MeshRenderer>().SetPropertyBlock(flareLight);
                }
                t.SetPositionAndRotation(Map(p.position),Map(p.rotation));
                if(!Mathf.Approximately(t.localScale.x,p.scale))t.localScale=Vector3.one*p.scale;
            }
        }
        bool roofKeyHeld;
        void OnApplicationFocus(bool focused)
        {
            if(!focused)roofKeyHeld=false;
        }
        void OnGUI()
        {
            if(game==null || scale<=0)return;
            var e=Event.current;
            if(diagnostic && e.type!=EventType.Repaint)return;
            var pt=e.mousePosition/scale;
            if(e.type==EventType.MouseDown)game.Input(e.button==1||e.control?3:1,pt.x,pt.y,0,0);
            else if(e.type==EventType.MouseUp && e.button==0)game.Input(2,pt.x,pt.y,0,0);
            else if(e.type==EventType.MouseMove || e.type==EventType.MouseDrag)game.Input(0,pt.x,pt.y,0,0);
            else if(e.type==EventType.ScrollWheel)game.Input(4,pt.x,pt.y,-e.delta.y*.45f,0);
            else if(e.type==EventType.KeyUp && e.keyCode==KeyCode.O)roofKeyHeld=false;
            else if(e.type==EventType.KeyDown)
            {
                if(e.keyCode==KeyCode.O)
                {
                    if(roofKeyHeld || e.command || e.control || e.alt)return;
                    roofKeyHeld=true;
                }
                game.Input(5,0,0,0,(int)e.keyCode);
            }
            if(e.type!=EventType.Repaint)return;
            if(!diagnostic)game.Input(0,pt.x,pt.y,0,0);
            if(hud==null)hud=new HudRenderer();
            hud.Draw(game.Hud,scale);
        }
        void ClearMeshes()
        {
            foreach(var t in parts)if(t)Destroy(t.gameObject);
            foreach(var m in catalogue.Values)Destroy(m);
            parts.Clear();catalogue.Clear();
        }
        void OnApplicationQuit()
        {
            soundtrack?.Flush();
            if(game!=null && !diagnostic)game.Input(6,0,0,0,0);
        }
        void OnDestroy()
        {
            soundtrack?.Flush();
            game?.FinishAutoSave();
            if(liveFolder!=null && Directory.Exists(liveFolder))Directory.Delete(liveFolder,true);
            game?.EnableLocal(false);
            ClearMeshes();foreach(var m in paints.Values)Destroy(m);
            hud?.Dispose();
        }
    }
}
