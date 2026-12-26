using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Ember.Roam {
 public static class M26Builder {
  const string scene="Assets/_Game/Scenes/NightRoad.unity";
  public static void Setup(){
   if(!File.Exists(scene)){
    var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    new GameObject("M26").AddComponent<NightRoad>();
    if(!EditorSceneManager.SaveScene(s,scene))throw new Exception("save");
   }
   var opened=EditorSceneManager.OpenScene(scene);
   if(opened.rootCount!=1||!opened.GetRootGameObjects()[0].GetComponent<NightRoad>())throw new Exception("scene");
   var font=Resources.Load<Font>("EmberZh");
   foreach(char c in Resources.Load<TextAsset>("M26Glyphs").text.Trim())
    if(!font.HasCharacter(c))throw new Exception("glyph "+c);
   if(!Resources.Load<Shader>("M26Ink"))throw new Exception("shader");
   AssetDatabase.SaveAssets();Debug.Log("ROAD SETUP OK");
  }
  public static void Windows(){
   Setup();
   string exe=Path.Combine(Environment.GetEnvironmentVariable("M26_BIN"),"Ember.exe");
   var res=BuildPipeline.BuildPlayer(new[]{scene},exe,BuildTarget.StandaloneWindows64,BuildOptions.None);
   if(res.summary.result!=BuildResult.Succeeded||res.summary.totalErrors>0)throw new Exception("M26 build failure");
   Debug.Log("ROAD BUILD OK");
  }
 }
}
