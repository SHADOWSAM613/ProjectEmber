using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Ember.EditorTools
{
    public static class M4Setup
    {
        const string Base="Assets/_Game/";
        public const string ScenePath=Base+"Scenes/EmberRun.unity";
        static T Asset<T>(string key,Action<T> init) where T:ScriptableObject
        {
            string path=Base+"Settings/Run/"+key+".asset";
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(asset)return asset;
            asset=ScriptableObject.CreateInstance<T>();init(asset);AssetDatabase.CreateAsset(asset,path);return asset;
        }
        static Wave Group(string pattern,int offset){
            Vector2[] points={new Vector2(-4,4),new Vector2(4,5),new Vector2(0,-5),new Vector2(-6,-2),new Vector2(7,-2),new Vector2(-1,7)};
            var slots=new EnemySlot[pattern.Length];
            for(int i=0;i<slots.Length;i++){
                Vector2 p=points[(offset+i)%points.Length];
                slots[i]=new EnemySlot(pattern[i]=='A'?Species.Acolyte:pattern[i]=='B'?Species.Archer:Species.Guardian,p.x,p.y);
            }
            return new Wave(slots);
        }
        [MenuItem("Ember/M4/Build Run")]
        public static void Build(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(Base+"Settings/Run");AssetDatabase.Refresh();
            var lib=new RelicDefinition[12];
            for(int i=0;i<lib.Length;i++){var key=(Relic)i;lib[i]=Asset<RelicDefinition>(key.ToString(),a=>a.Configure(key));}
            string[][] patterns={
                new[]{"AAA","AAAA"},
                new[]{"AAB","AABB","AAAB"},
                new[]{"AAAB","AAC","AABC"},
                new[]{"AABB","AAAC","AABBC"},
                new[]{"AAABB","AABC","AABBC","AABBCC"}};
            var stages=new RoomDefinition[5];
            for(int i=0;i<5;i++){
                int n=i;stages[i]=Asset<RoomDefinition>("Room0"+(i+1),a=>{
                    a.waves=patterns[n].Select((pattern,j)=>Group(pattern,n+j)).ToArray();
                });
            }
            if(!File.Exists(ScenePath)){
                if(!File.Exists(M3Setup.ScenePath))throw new FileNotFoundException(M3Setup.ScenePath);
                var source=EditorSceneManager.OpenScene(M3Setup.ScenePath,OpenSceneMode.Single);
                if(!EditorSceneManager.SaveScene(source,ScenePath))throw new IOException(ScenePath);
                var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                var room=Object.FindFirstObjectByType<RoomController>();
                var hud=room.GetComponent<ArenaHUD>();if(hud)Object.DestroyImmediate(hud);
                var run=room.gameObject.AddComponent<RunDirector>();
                run.room=room;run.clock=room.GetComponent<ArenaClock>();run.library=lib;run.stages=stages;
                room.definition=stages[0];room.gameObject.AddComponent<RunPanel>().run=run;
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException(ScenePath);
            }
            var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var result=Object.FindFirstObjectByType<RunDirector>();
            if(!result||!result.room||!result.clock||result.library.Length!=12||
               result.library.Any(a=>!a)||result.stages.Length!=5||result.stages.Any(s=>!s||s.waves.Length==0))
               throw new InvalidOperationException("Incomplete M4 scene");
            Debug.Log("[M4Setup] PASS "+AssetDatabase.AssetPathToGUID(ScenePath));
        }
    }
}
