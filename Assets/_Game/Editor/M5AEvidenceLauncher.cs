#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Ember.EditorTools
{
    [InitializeOnLoad]
    public static class M5AEvidenceLauncher
    {
        const string Key="Ember.M5A.Recording";
        static M5AEvidenceLauncher(){EditorApplication.update+=Poll;}
        public static void Run(){
            Directory.CreateDirectory(RunPaths.Root+"/M5A");
            EditorSceneManager.OpenScene(M5ASetup.ScenePath,OpenSceneMode.Single);
            var t=Type.GetType("UnityEditor.GameView,UnityEditor");
            if(t!=null){var w=EditorWindow.GetWindow(t);w.maximized=true;w.Focus();}
            SessionState.SetInt(Key,1);
            EditorApplication.delayCall+=()=>EditorApplication.EnterPlaymode();
        }
        static void Poll(){
            int s=SessionState.GetInt(Key,0);if(s==0)return;
            if(s==1&&Application.isPlaying&&File.Exists(RunPaths.Root+"/M5A/result.txt")){
                SessionState.SetInt(Key,2);EditorApplication.ExitPlaymode();
            }else if(s==2&&!EditorApplication.isPlayingOrWillChangePlaymode){
                SessionState.SetInt(Key,0);
                EditorApplication.Exit(File.ReadAllText(RunPaths.Root+"/M5A/result.txt").StartsWith("PASS")?0:2);
            }
        }
    }
}
#endif
