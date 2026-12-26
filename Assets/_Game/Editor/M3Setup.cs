using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace Ember.EditorTools
{
    public static class M3Setup
    {
        const string Base="Assets/_Game/";
        public const string ScenePath=Base+"Scenes/ArenaTest.unity";
        static int Layer(string key){
            var tag=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var a=tag.FindProperty("layers");
            for(int i=8;i<a.arraySize;i++)if(a.GetArrayElementAtIndex(i).stringValue==key)return i;
            for(int i=9;i<a.arraySize;i++){
                var p=a.GetArrayElementAtIndex(i);
                if(string.IsNullOrEmpty(p.stringValue)){p.stringValue=key;tag.ApplyModifiedProperties();return i;}
            }
            throw new InvalidOperationException("No free layer "+key);
        }
        static T Data<T>(string rel,Action<T> init) where T:ScriptableObject {
            string path=Base+rel+".asset";var d=AssetDatabase.LoadAssetAtPath<T>(path);
            if(d)return d;
            d=ScriptableObject.CreateInstance<T>();init(d);AssetDatabase.CreateAsset(d,path);return d;
        }
        static Material Mat(string name,Color color,string shader="Universal Render Pipeline/Lit"){
            string path=Base+"Materials/Enemies/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
            var sh=Shader.Find(shader);
            if(!sh)throw new InvalidOperationException(shader);
            m=new Material(sh){color=color};AssetDatabase.CreateAsset(m,path);return m;
        }
        static GameObject Part(Transform parent,string name,PrimitiveType shape,Vector3 pos,Vector3 size,Material m){
            var g=GameObject.CreatePrimitive(shape);g.name=name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial=m;return g;
        }
        static GameObject Prefab(string name,Action<GameObject> make){
            string path=Base+"Prefabs/Enemies/"+name+".prefab";
            var old=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(old)return old;
            var root=new GameObject(name);
            try{make(root);return PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally{Object.DestroyImmediate(root);}
        }
        static void BuildEnemy(GameObject root,EnemyDefinition d,Material ink,int body,int hurt){
            bool big=d.kind==Species.Guardian, bow=d.kind==Species.Archer;
            root.layer=body;
            var brain=root.AddComponent<EnemyBrain>();brain.data=d;
            var cc=brain.body=root.AddComponent<CharacterController>();
            cc.height=big?2.25f:1.75f;cc.center=Vector3.up*(cc.height/2);cc.radius=d.radius;
            cc.minMoveDistance=0;cc.skinWidth=.03f;cc.stepOffset=.15f;
            brain.life=root.AddComponent<Health>();brain.life.ConfigureMaxHp(d.hp,null);
            brain.warning=root.AddComponent<EnemyTelegraph>();brain.warning.ink=ink;
            for(int i=0;i<2;i++){
                var zone=new GameObject(i==0?"Body":"Head");zone.layer=hurt;zone.transform.SetParent(root.transform,false);
                var col=zone.AddComponent<SphereCollider>();col.isTrigger=true;col.radius=d.radius;
                col.center=Vector3.up*cc.height*(i==0?.43f:.81f);
            }
            var m=brain.model=new GameObject("Model").transform;m.SetParent(root.transform,false);
            var metal=Mat("Iron",new Color(.18f,.12f,.16f));
            var fire=Mat("Brass",new Color(1,.62f,.12f));
            var cloth=Mat(d.kind.ToString(),big?new Color(.64f,.14f,.06f):bow?new Color(.49f,.16f,.73f):new Color(.83f,.11f,.085f));
            Part(m,"Coat",big?PrimitiveType.Cube:PrimitiveType.Capsule,new Vector3(0,.86f,0),big?new Vector3(1.18f,1.55f,.9f):new Vector3(.69f,.78f,.65f),cloth);
            Part(m,"Helm",PrimitiveType.Sphere,new Vector3(0,big?1.9f:1.56f,0),Vector3.one*(big?.73f:.55f),metal);
            Part(m,"Visor",PrimitiveType.Cube,new Vector3(0,big?1.94f:1.59f,big?.32f:.24f),new Vector3(.39f,.11f,.1f),fire);
            if(big){
                Part(m,"Shield",PrimitiveType.Cube,new Vector3(0,1,.62f),new Vector3(1.6f,1.75f,.24f),metal);
                Part(m,"Crest",PrimitiveType.Cube,new Vector3(0,1,.76f),new Vector3(.18f,1.52f,.05f),fire);
            }else if(bow){
                Part(m,"Staff",PrimitiveType.Cylinder,new Vector3(.49f,1,.12f),new Vector3(.105f,1,.105f),metal);
                Part(m,"Orb",PrimitiveType.Sphere,new Vector3(.49f,2,.12f),Vector3.one*.37f,fire);
            }else Part(m,"Knife",PrimitiveType.Cube,new Vector3(.38f,1,.46f),new Vector3(.13f,.12f,1.02f),fire);
        }
        [MenuItem("Ember/M3/Build Arena")]
        public static void Build(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit play first");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            foreach(string p in new[]{"Materials/Enemies","Prefabs/Enemies","Settings/Enemies","Settings/Rooms"})
                Directory.CreateDirectory(Base+p);
            AssetDatabase.Refresh();
            int body=Layer("EnemyBody"),hurt=Layer("EnemyHurtbox"),bullet=Layer("EnemyProjectile"),hero=Layer("ArenaPlayer");
            var ink=Mat("Telegraph",Color.white,"Sprites/Default");
            var prefabs=new EnemyBrain[3];
            for(int i=0;i<3;i++){
                Species k=(Species)i;
                var d=Data<EnemyDefinition>("Settings/Enemies/"+k,x=>x.Defaults(k));d.Validate();
                prefabs[i]=Prefab(k.ToString(),g=>BuildEnemy(g,d,ink,body,hurt)).GetComponent<EnemyBrain>();
            }
            var bolt=Prefab("EmberBolt",g=>{
                g.layer=bullet;g.AddComponent<EmberBolt>();
                Part(g.transform,"Core",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.36f,Mat("Bolt",new Color(1,.26f,.035f),"Universal Render Pipeline/Unlit"));
            }).GetComponent<EmberBolt>();
            var definition=Data<RoomDefinition>("Settings/Rooms/Arena01",x=>x.Defaults());
            bool exists=File.Exists(ScenePath);
            var scene=EditorSceneManager.OpenScene(exists?ScenePath:Base+"Scenes/CombatLab.unity",OpenSceneMode.Single);
            if(!exists){
                var lab=Object.FindFirstObjectByType<CombatLab>();
                var player=lab.Player;
                foreach(var dummy in lab.Dummies)Object.DestroyImmediate(dummy.gameObject);
                Object.DestroyImmediate(lab.gameObject);
                player.gameObject.layer=hero;
                PrefabUtility.RecordPrefabInstancePropertyModifications(player.gameObject);
                var detector=player.GetComponentInChildren<MeleeHitDetector>(true);
                var so=new SerializedObject(detector);
                so.FindProperty("targetMask").intValue=detector.TargetMask.value|(1<<hurt);
                so.ApplyModifiedPropertiesWithoutUndo();
                var root=new GameObject("ArenaDirector");
                var r=root.AddComponent<RoomController>();
                r.player=player;r.follow=Object.FindFirstObjectByType<CameraFollow>();r.definition=definition;
                r.spawner=root.AddComponent<EnemySpawner>();
                r.spawner.prefabs=prefabs;r.spawner.bolt=bolt;r.spawner.ink=ink;
                root.AddComponent<ArenaClock>().room=r;root.AddComponent<ArenaHUD>().room=r;
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException(ScenePath);
            }
            var paths=EditorBuildSettings.scenes.Where(x=>x.path!=ScenePath).ToList();
            paths.Add(new EditorBuildSettingsScene(ScenePath,true));EditorBuildSettings.scenes=paths.ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
            var room=Object.FindFirstObjectByType<RoomController>();
            if(!room||!room.player||!room.spawner||!room.follow||room.player.gameObject.layer!=hero||
               Object.FindFirstObjectByType<CombatLab>()||Object.FindFirstObjectByType<TrainingDummy>()||
               room.spawner.prefabs.Length!=3 || !room.spawner.bolt || room.definition.waves.Length!=3||
               room.spawner.prefabs.Any(e=>!e||!e.warning||!e.life||!e.body)||
               (room.player.GetComponentInChildren<MeleeHitDetector>(true).TargetMask.value&(1<<hurt))==0)
                throw new InvalidOperationException("Arena topology invalid");
            Debug.Log("[M3Setup] PASS "+AssetDatabase.AssetPathToGUID(ScenePath));
        }
    }
}
