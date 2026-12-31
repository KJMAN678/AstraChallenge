using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Lune.Player;

namespace Lune.Tools
{
    // Invoked in an isolated batch editor. Never touches an interactive editor.
    public static class LuneEditorCheck
    {
        const string Active="Lune.Verifying.Play";
        const string Failed="Lune.Verifying.Failure";
        static bool Enabled=>Application.isBatchMode && SessionState.GetBool(Active,false);
        static double started;
        static int count;
        public static void Run()
        {
            string[] args=Environment.GetCommandLineArgs();
            int at=Array.IndexOf(args,"--lune-check");
            if(!Application.isBatchMode || at<0 || at+1>=args.Length || args[at+1]!="editor")
                throw new InvalidOperationException("Use --lune-check editor in the batch copy only");
            // Let the editor finish indexing and its initial scene import first.
            started=EditorApplication.timeSinceStartup;
            EditorApplication.update+=WaitForImport;
        }
        static void WaitForImport()
        {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup-started<1.5d)return;
            EditorApplication.update-=WaitForImport;
            SessionState.SetBool(Active,true);
            SessionState.SetBool(Failed,false);
            EditorSceneManager.OpenScene(LuneBuild.Entry,OpenSceneMode.Single);
            Subscribe();
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Subscribe()
        {
            if(!Enabled)return;
            started=EditorApplication.timeSinceStartup;
            EditorApplication.update-=Check;
            EditorApplication.update+=Check;
            Application.logMessageReceived-=OnMessage;
            Application.logMessageReceived+=OnMessage;
        }
        static void OnMessage(string message,string stack,LogType kind)
        {
            if(kind==LogType.Error || kind==LogType.Exception || kind==LogType.Assert)SessionState.SetBool(Failed,true);
        }
        static void Check()
        {
            if(!Enabled)return;
            bool failed=SessionState.GetBool(Failed,false);
            if(!failed && EditorApplication.timeSinceStartup-started<60)
            {
                if(!EditorApplication.isPlaying || !Application.isPlaying || ++count<8)return;
                var players=UnityEngine.Object.FindObjectsByType<LunePlayer>(FindObjectsSortMode.None);
                if(players.Length==1 && players[0].SimulationTick>10 && players[0].transform.childCount>100 && Camera.main!=null &&
                   Camera.main.orthographic && RenderSettings.sun!=null && Shader.Find("Lune/Painted Stone")!=null)
                {
                    Debug.Log($"LUNE_EDITOR PASS scene={players[0].gameObject.scene.path} children={players[0].transform.childCount} frame={Time.frameCount} tick={players[0].SimulationTick} camera=orthographic");
                    Finish(0);
                    return;
                }
                if(Time.frameCount<180)return;
            }
            Debug.LogError("LUNE_EDITOR failed to enter Play mode or initialize the scene.");
            Finish(1);
        }
        static void Finish(int status)
        {
            SessionState.SetBool(Active,false);
            EditorApplication.update-=Check;
            Application.logMessageReceived-=OnMessage;
            EditorApplication.Exit(status);
        }
    }
}
