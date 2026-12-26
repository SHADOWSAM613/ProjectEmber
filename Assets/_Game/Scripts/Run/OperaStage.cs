using UnityEngine;
namespace Ember {
    [DefaultExecutionOrder(710)]
    public sealed class OperaStage:MonoBehaviour {
        RunDirector run;
        readonly Mesh[] parts=new Mesh[3];
        readonly Material[] inks=new Material[4];
        readonly Transform[] joints=new Transform[3];
        GameObject puppet;
        public bool Open=>puppet && puppet.activeInHierarchy;
        public Vector3 Ground=>puppet.transform.position;
        public int Frames {get;private set;}
        public int LateFrames {get;private set;}
        public int Dirty {get;private set;}
        public int PinFrames {get;private set;}
        public int HeroVertices {get;private set;}
        public static float Sweep(float progress){
            float eased=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.98f,progress));
            return Mathf.Lerp(-56,45,eased);
        }
        public void Bind(RunDirector owner){
            if(puppet)return;
            run=owner;
            var playerBody=owner.room.player.Combat.SwordView.SwordPivot.parent.Find("Body");
            HeroVertices=playerBody.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            var baseInk=playerBody.GetComponent<MeshRenderer>().sharedMaterial;
            int[] tones={0x342032,0xc8442c,0xffe6aa,0xffba35};
            for(int i=0;i<4;i++){
                int c=tones[i];inks[i]=new Material(baseInk);
                inks[i].SetColor("_BaseColor",new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
            }
            puppet=new GameObject("OperaPaper");puppet.SetActive(false);
            puppet.transform.SetParent(transform,false);
            for(int i=0;i<3;i++){
                var piece=new GameObject("Fold"+i,typeof(MeshFilter),typeof(MeshRenderer));
                joints[i]=piece.transform;joints[i].SetParent(puppet.transform,false);
                parts[i]=ForgeMesh.Effigy(i);
                piece.GetComponent<MeshFilter>().sharedMesh=parts[i];
                var skin=piece.GetComponent<MeshRenderer>();skin.sharedMaterials=inks;
                skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;skin.receiveShadows=false;
                if(i>0)joints[i].localPosition=new Vector3(i==1?-.17f:.17f,.075f,.069f);
            }
        }
        void LateUpdate(){
            if(!run||!puppet)return;
            var b=run.Stagecraft;
            bool live=run.Mode==RunMode.Battle;
            if(live&&run.Build!=null&&run.Build.Has(Relic.Bolt)&&b.Life>0)PinFrames++;
            bool wanted=live&&b.Waiting;
            if(puppet.activeSelf!=wanted)puppet.SetActive(wanted);
            if(Open!=wanted)Dirty++;
            if(!wanted)return;
            float progress=Mathf.Clamp01(1-2*b.Delay);
            puppet.transform.position=b.Spot+Vector3.up*.113f;
            joints[1].localRotation=Quaternion.Euler(0,23*progress-11,0);
            joints[2].localRotation=Quaternion.Euler(0,Sweep(progress),0);
            Frames++;if(progress>.7f)LateFrames++;
        }
        void OnDisable(){if(puppet)puppet.SetActive(false);}
        void OnDestroy(){
            if(puppet)Destroy(puppet);
            foreach(var m in parts)if(m)Destroy(m);
            foreach(var ink in inks)if(ink)Destroy(ink);
        }
    }
}
