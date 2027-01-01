using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lune.Tools
{
    public static class LuneBuild
    {
        public const string Entry="Assets/Scenes/Lune.unity";
        [MenuItem("Lune/Build macOS")]
        public static void Mac()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new BuildFailedException("再生を止めてからビルドしてください。");
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string output=Path.GetFullPath(Path.Combine(root,"..","Builds","Unity","Lune.app"));
            string[] args=Environment.GetCommandLineArgs();
            int arg=Array.IndexOf(args,"--lune-output");
            if(arg>=0 && arg+1<args.Length)output=Path.GetFullPath(args[arg+1]);
            if(!output.EndsWith(".app",StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("macOS の出力先には .app を指定してください。");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            CreateScene();
            var target=NamedBuildTarget.Standalone;
            PlayerSettings.companyName="AstraChallenge";
            PlayerSettings.productName="Lune";
            PlayerSettings.bundleVersion="0.12.1";
            PlayerSettings.SetApplicationIdentifier(target,"local.astrachallenge.lune");
            PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1280;
            PlayerSettings.defaultScreenHeight=800;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.runInBackground=false;
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Lune.png");
            if(icon)PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Application);
            EditorUserBuildSettings.SetPlatformSettings("Standalone","OSXUniversal","Architecture","ARM64");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Entry}, locationPathName=output, target=BuildTarget.StandaloneOSX,
                options=BuildOptions.StrictMode
            });
            var s=report.summary;
            Debug.Log($"LUNE_BUILD result={s.result} errors={s.totalErrors} warnings={s.totalWarnings} bytes={s.totalSize} seconds={s.totalTime.TotalSeconds:F1} output={s.outputPath}");
            if(s.result!=BuildResult.Succeeded)throw new BuildFailedException(s.result.ToString());
        }
        public static void CreateScene()
        {
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(Entry))return;
            Directory.CreateDirectory("Assets/Scenes");
            bool batch=Application.isBatchMode;
            if(!batch && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new BuildFailedException("現在のシーンを保存してからもう一度実行してください。");
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,batch?NewSceneMode.Single:NewSceneMode.Additive);
            try
            {
                var obj=new GameObject("Lune");
                SceneManager.MoveGameObjectToScene(obj,scene);
                obj.AddComponent<Player.LunePlayer>();
                if(!EditorSceneManager.SaveScene(scene,Entry))throw new BuildFailedException(Entry);
            }
            finally{if(!batch)EditorSceneManager.CloseScene(scene,true);}
            if(EditorBuildSettings.scenes.Length==0)
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Entry,true)};
        }
    }
}
