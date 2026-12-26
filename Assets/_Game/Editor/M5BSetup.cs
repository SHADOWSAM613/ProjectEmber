using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Ember.EditorTools
{
    public static class M5BSetup
    {
        public const string PathName="Assets/_Game/Scenes/EmberDemo.unity";
        public static void Build(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Use Run-M5B.ps1");
            if(!File.Exists(PathName)){
                var original=EditorSceneManager.OpenScene(M5ASetup.ScenePath);
                if(!EditorSceneManager.SaveScene(original,PathName,true))throw new IOException(PathName);
                var scene=EditorSceneManager.OpenScene(PathName);
                var r=Object.FindFirstObjectByType<RunDirector>();
                var shell=r.gameObject.AddComponent<DemoShell>();
                shell.run=r;
                if(!Object.FindFirstObjectByType<AudioListener>())Camera.main.gameObject.AddComponent<AudioListener>();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException(PathName);
            }
            var scenes=EditorBuildSettings.scenes.Where(x=>x.path!=PathName).ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(PathName,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            EditorSceneManager.OpenScene(PathName);
            var demo=Object.FindFirstObjectByType<DemoShell>();
            if(!demo||!demo.run||demo.run.stages.Length!=6||!demo.GetComponent<RunPanel>()||
               Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length!=1)
                throw new InvalidOperationException("Demo scene invalid");
            PlayerSettings.productName="Project Ember";
            PlayerSettings.companyName="Ember Workshop";
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;
            PlayerSettings.runInBackground=false;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            AssetDatabase.SaveAssets();
            Debug.Log("[M5BSetup] PASS "+AssetDatabase.AssetPathToGUID(PathName));
        }
        public static void Windows(){
            var dir=Environment.GetEnvironmentVariable("EMBER_BIN");
            if(string.IsNullOrEmpty(dir)||!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("Windows x64 Mono support or EMBER_BIN missing");
            Directory.CreateDirectory(dir);
            var rep=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{PathName},locationPathName=Path.Combine(dir,"Ember.exe"),
                target=BuildTarget.StandaloneWindows64,options=BuildOptions.StrictMode});
            var s=rep.summary;
            Debug.Log($"[EmberWin] {s.result} errors={s.totalErrors} warnings={s.totalWarnings} bytes={s.totalSize}");
            if(s.result!=BuildResult.Succeeded||s.totalErrors!=0)throw new Exception("Build failed");
        }
    }
}
