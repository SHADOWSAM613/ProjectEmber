using System.Collections.Generic;
using UnityEngine;
namespace Ember
{
    public sealed class ForgeView:MonoBehaviour
    {
        readonly List<Object> owned=new List<Object>();
        readonly Mesh[] actors=new Mesh[5];
        readonly Mesh[,] limbs=new Mesh[5,7];
        EmberMotion motion;
        readonly Material[][] sets=new Material[5][];
        Material template;
        public Material Sweep {get;private set;}
        public int Seen {get;private set;}
        public int Towers {get;private set;}
        T Keep<T>(T value) where T:Object {owned.Add(value);return value;}
        Material Paint(int hex,float shine=.16f){
            var m=Keep(new Material(template));
            var color=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",shine);
            return m;
        }
        Material[] Palette(int a,int b,int c,int d)=>new[]{Paint(a),Paint(b),Paint(c,.46f),Paint(d,.3f)};
        static void Fit(Transform part,Mesh mesh,Material[] paint,float scale=1){
            part.localPosition=Vector3.zero;part.localRotation=Quaternion.identity;part.localScale=Vector3.one*scale;
            part.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.GetComponent<MeshRenderer>();renderer.sharedMaterials=paint;renderer.enabled=true;
        }
        public void Bind(RoomController room){
            var sword=room.player.Combat.SwordView;
            var visual=sword.SwordPivot.parent;
            var body=visual.Find("Body");
            template=body.GetComponent<MeshRenderer>().sharedMaterial;
            for(int i=0;i<actors.Length;i++){
                actors[i]=Keep(ForgeMesh.Actor(i));
                for(int j=0;j<(i==4?7:6);j++)limbs[i,j]=Keep(ForgeMesh.Actor(i,j));
            }
            sets[0]=Palette(0x331829,0xe03626,0xff9c48,0xffef92);
            sets[1]=Palette(0x271838,0x9b50cf,0xd8abcd,0xffefba);
            sets[2]=Palette(0x281f2c,0x64313d,0xce7844,0xffd67e);
            sets[3]=Palette(0x281628,0xa82028,0xff9d27,0xffec82);
            sets[4]=Palette(0x142b42,0x03999d,0xffefd1,0x80fffa);
            Fit(body,limbs[4,0],sets[4]);
            foreach(var r in visual.Find("Facing").GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
            Fit(sword.SwordPivot.Find("Sword"),Keep(ForgeMesh.Blade()),Palette(0x281f2a,0xd8eaea,0xffae53,0x60ffff));
            var shader=Resources.Load<Shader>("EmberSweep");
            if(!shader||!shader.isSupported)throw new System.InvalidOperationException("M7 sweep shader unsupported");
            motion=gameObject.AddComponent<EmberMotion>();
            motion.Bind(room,body,actors,limbs,sets);
            sword.PlayFill=Sweep=Keep(new Material(shader));
            var seal=Keep(ForgeMesh.Tower());
            var stone=Palette(0x232438,0x483740,0x996345,0xff9b39);
            foreach(string label in new[]{"Pillar_A","Pillar_B"}){
                var pillar=GameObject.Find(label);
                if(!pillar)continue;
                var trim=new GameObject("Seal",typeof(MeshFilter),typeof(MeshRenderer));
                trim.transform.SetParent(pillar.transform,false);
                Fit(trim.transform,seal,stone,.5f);
                trim.transform.localPosition=Vector3.down*.5f;
                pillar.GetComponent<MeshRenderer>().enabled=false;Towers++;
            }
            var floor=GameObject.Find("Floor");
            if(!floor)throw new System.InvalidOperationException("Floor missing");
            gameObject.AddComponent<CourtView>().Bind(room.GetComponent<RunDirector>(),
                floor.GetComponent<MeshRenderer>(),Paint(0xffffff,.04f),stone[3]);
        }
        public void Dress(EnemyBrain enemy){
            int k=(int)enemy.data.kind;
            foreach(var r in enemy.model.GetComponentsInChildren<MeshRenderer>(true))r.enabled=false;
            var coat=enemy.model.Find("Coat");
            Fit(coat,limbs[k,0],sets[k],k>=2?1.23f:1);
            motion.Add(enemy,coat);
            enemy.warning.Forge=true;
            Seen|=1<<k;
        }
        void OnDestroy(){foreach(var o in owned)if(o)Destroy(o);}
    }
}
