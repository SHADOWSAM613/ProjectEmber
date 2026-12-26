using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Ember.EditorTools
{
    public static class M5ASetup
    {
        const string Root="Assets/_Game/";
        public const string ScenePath=Root+"Scenes/EmberFinal.unity";
        static T Make<T>(string key,Action<T> init) where T:ScriptableObject {
            string path=Root+"Settings/Run/"+key+".asset";
            var a=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!a){a=ScriptableObject.CreateInstance<T>();init(a);AssetDatabase.CreateAsset(a,path);}
            return a;
        }
        static EnemyBrain Regent(EnemyBrain guardian,EnemyDefinition d){
            string path=Root+"Prefabs/Enemies/Regent.prefab";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(!asset){
                var g=Object.Instantiate(guardian.gameObject);
                try{
                    g.name="Regent";var b=g.GetComponent<EnemyBrain>();b.data=d;
                    b.life.ConfigureMaxHp(d.hp,null);
                    b.body.radius=d.radius;b.body.height=2.65f;b.body.center=Vector3.up*1.325f;
                    foreach(var c in g.GetComponentsInChildren<SphereCollider>()){c.radius=d.radius;c.center*=1.16f;}
                    b.model.localScale=Vector3.one*1.16f;
                    var gold=b.model.Find("Visor").GetComponent<Renderer>().sharedMaterial;
                    for(int i=0;i<8;i++){
                        var t=GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Object.DestroyImmediate(t.GetComponent<Collider>());
                        t.name="Crown"+i;t.transform.SetParent(b.model,false);
                        t.transform.localRotation=Quaternion.Euler(0,i*45,0);
                        t.transform.localPosition=Vector3.up*2.26f+t.transform.localRotation*Vector3.forward*.36f;
                        t.transform.localScale=new Vector3(.14f,i%2==0?.68f:.38f,.14f);
                        t.GetComponent<Renderer>().sharedMaterial=gold;
                    }
                    asset=PrefabUtility.SaveAsPrefabAsset(g,path);
                }finally{Object.DestroyImmediate(g);}
            }
            return asset.GetComponent<EnemyBrain>();
        }
        [MenuItem("Ember/M5A/Build Final")]
        public static void Build(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException();
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!File.Exists(ScenePath)){
                var src=EditorSceneManager.OpenScene(M4Setup.ScenePath,OpenSceneMode.Single);
                if(!EditorSceneManager.SaveScene(src,ScenePath,true))throw new IOException(ScenePath);
                var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                var r=Object.FindFirstObjectByType<RunDirector>();
                var data=Make<EnemyDefinition>("Regent",a=>a.Defaults(Species.Regent));
                var room=Make<RoomDefinition>("Furnace",a=>a.waves=new[]{new Wave(new EnemySlot(Species.Regent,0,6))});
                var sp=r.room.spawner;
                sp.prefabs=sp.prefabs.Concat(new[]{Regent(sp.prefabs[2],data)}).ToArray();
                r.stages=r.stages.Concat(new[]{room}).ToArray();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException(ScenePath);
            }
            var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).ToList();
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var run=Object.FindFirstObjectByType<RunDirector>();
            var boss=run.room.spawner.prefabs[3];
            if(run.stages.Length!=6||run.stages[5].waves.Single().slots.Single().kind!=Species.Regent||
               boss.data.kind!=Species.Regent||boss.data.hp!=900||!boss.model.Find("Crown7"))
                throw new InvalidOperationException("Invalid final encounter");
            Debug.Log("[M5ASetup] PASS "+AssetDatabase.AssetPathToGUID(ScenePath));
        }
    }
}
