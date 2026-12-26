using System.Collections.Generic;
using UnityEngine;
namespace Ember
{
    // Presentation pass only. No root transforms, ray queries, gameplay timers or randomness.
    [DefaultExecutionOrder(640)]
    public sealed class EmberMotion:MonoBehaviour
    {
        sealed class Puppet
        {
            readonly Transform[] joints=new Transform[7];
            readonly MeshRenderer[] skin=new MeshRenderer[7];
            readonly Transform root,space;
            readonly float size;
            readonly MaterialPropertyBlock block;
            Vector3 last,travel;
            float stride,weight;
            public float Step {get;private set;}
            public EnemyBrain enemy;
            public int generation;
            public Puppet(Transform origin,Transform coat,int id,Mesh[,] pieces,Material[] palette){
                root=origin;space=coat.parent;size=coat.localScale.x;
                joints[0]=coat;skin[0]=coat.GetComponent<MeshRenderer>();
                if(id==4)block=new MaterialPropertyBlock();
                for(int i=1;i<(id==4?7:6);i++){
                    var g=new GameObject("Joint"+i,typeof(MeshFilter),typeof(MeshRenderer));
                    var tr=joints[i]=g.transform;tr.SetParent(space,false);tr.localScale=Vector3.one*size;
                    g.GetComponent<MeshFilter>().sharedMesh=pieces[id,i];
                    skin[i]=g.GetComponent<MeshRenderer>();skin[i].sharedMaterials=palette;
                }
                Reset();
            }
            public void Reset(){
                last=root.position;weight=stride=Step=0;travel=Vector3.forward;
            }
            void Place(int i,Vector3 pivot,Quaternion rot,Vector3 target){
                joints[i].localRotation=rot;
                joints[i].localPosition=(target-rot*pivot)*size;
            }
            public void Pose(float dt,EmberPose p,Transform sword=null,float evade=0){
                Vector3 delta=root.position-last;last=root.position;delta.y=0;
                float length=delta.magnitude;
                if(length>1.35f){Reset();length=0;}
                if(dt>0){
                    if(length>.0001f)travel=space.InverseTransformDirection(delta.normalized);
                    stride=Mathf.Repeat(stride+length*(Mathf.PI*2/(size*2.15f)),Mathf.PI*2);
                    weight=Mathf.MoveTowards(weight,Mathf.Clamp01(length/(dt*2.6f)),dt*12);
                }
                float walk=weight*(1-evade);
                Step=Mathf.Sin(stride)*walk;
                float lift=Mathf.Abs(Step);
                Vector3 hip=Vector3.up*.7f;
                Vector3 shift=Vector3.up*(.046f*lift-p.drop*.58f-.16f*evade);
                Quaternion lean=Quaternion.Euler(p.spine+new Vector3(6*walk+38*evade,-7*Step,-4*Step));
                Place(0,hip,lean,hip+shift);
                var cape=Vector3.up*1.04f+Vector3.back*.09f;
                Place(5,cape,lean*Quaternion.Euler(24*walk+5*lift+18*evade,7*Step,0),hip+shift+lean*(cape-hip));
                Vector3 grip=Vector3.zero;
                if(sword){
                    // Blade pivot is a child of Visual, independent of the detector and the sector.
                    var rot=Quaternion.Euler(p.blade+new Vector3(16*evade,0,0));
                    var shoulder=new Vector3(.35f,1.2f,0);
                    Vector3 anchor=hip+shift+lean*(shoulder-hip);
                    var target=new Vector3(.24f,.97f,.36f)+shift;
                    target+=rot*Vector3.forward*(p.reach*.26f);
                    target+=new Vector3(-.06f,.08f,0)*p.reach;
                    grip=anchor+(target-anchor).normalized*.482f;
                    sword.localPosition=grip-rot*Vector3.forward*.08f;sword.localRotation=rot;
                }
                for(int i=1;i<=2;i++){
                    float side=i==1?-1:1;
                    var foot=new Vector3(side*.165f,.46f,side*.075f);
                    var offset=travel*(side*Step*.213f);
                    offset.y=.108f*walk*Mathf.Max(0,side*Mathf.Cos(stride))+.094f*evade;
                    var tilt=Quaternion.AngleAxis(13*side*Step,Vector3.Cross(travel,Vector3.up));
                    // Keep soles at ground height on the planted half-stride.
                    offset.y+=Mathf.Abs(Step)*.031f;
                    Place(i+2,foot,tilt,foot+offset);
                    var joint=new Vector3(side*.35f,1.2f,0);
                    var socket=hip+shift+lean*(joint-hip);
                    var arm=lean*Quaternion.Euler(side*Step*25-38*p.reach-evade*23,0,side*evade*18);
                    if(sword&&i==2)arm=Quaternion.FromToRotation(new Vector3(0,-.45f,.24f),grip-socket);
                    Place(i,joint,arm,socket);
                }
                if(block!=null){
                    skin[0].GetPropertyBlock(block);
                    for(int i=1;i<=5;i++)skin[i].SetPropertyBlock(block.isEmpty?null:block);
                }
            }
        }
        sealed class Ash
        {
            public Transform tr;
            public MeshFilter mesh;
            public MeshRenderer renderer;
            public Vector3 origin;
            public Quaternion facing;
            public float age,scale;
        }
        readonly Ash[] ash=new Ash[10];
        readonly List<Puppet> enemies=new List<Puppet>();
        RoomController room;
        Puppet hero;
        Mesh[] shapes;
        Mesh[,] pieces;
        Material[][] colors;
        LineRenderer marker;
        RunPanel panel;
        ImpactRig rig;
        LineRenderer[] effects;
        int cycle=-1,next;
        float time;
        public int Swings {get;private set;}
        public int Threats {get;private set;}
        public int Falls {get;private set;}
        public int CloseFrames {get;private set;}
        public int WalkFrames {get;private set;}
        public int RollFrames {get;private set;}
        public int Settled {get;private set;}
        public int Leftovers {get;private set;}
        public int LiveAsh {
            get{int n=0;foreach(var a in ash)if(a.tr.gameObject.activeSelf)n++;return n;}
        }
        public float Stride=>hero.Step;
        public float Twist {get;private set;}
        public bool Locator=>marker.enabled;
        public bool Falling {get;private set;}
        public void Bind(RoomController owner,Transform body,Mesh[] full,Mesh[,] limbMeshes,Material[][] palettes){
            room=owner;shapes=full;pieces=limbMeshes;colors=palettes;
            hero=new Puppet(room.player.transform,body,4,pieces,colors[4]);
            for(int i=0;i<ash.Length;i++){
                var g=new GameObject("Ash "+i,typeof(MeshFilter),typeof(MeshRenderer));
                g.transform.SetParent(transform,false);g.SetActive(false);
                ash[i]=new Ash{tr=g.transform,mesh=g.GetComponent<MeshFilter>(),renderer=g.GetComponent<MeshRenderer>()};
            }
            marker=new GameObject("Near crown").AddComponent<LineRenderer>();
            marker.transform.SetParent(transform,false);marker.enabled=false;marker.useWorldSpace=true;
            marker.sharedMaterial=room.spawner.ink;marker.positionCount=3;marker.widthMultiplier=.071f;
            marker.startColor=marker.endColor=new Color(.24f,1,1);
            marker.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void Start(){
            rig=FindFirstObjectByType<ImpactRig>();
            panel=room.GetComponent<RunPanel>();
            var list=new List<LineRenderer>();
            if(rig)foreach(var l in rig.GetComponentsInChildren<LineRenderer>(true))
                if(l.name.StartsWith("Ember "))list.Add(l);
            effects=list.ToArray();
        }
        public void Add(EnemyBrain e,Transform coat){
            int id=(int)e.data.kind;
            int birth=room.RunId;
            e.life.Died+=()=>{if(this&&room&&birth==room.RunId&&e)Drop(e);};
            enemies.Add(new Puppet(e.transform,coat,id,pieces,colors[id]){enemy=e,generation=room.RunId});
        }
        void Drop(EnemyBrain e){
            var a=ash[next];next=(next+1)%ash.Length;
            int k=(int)e.data.kind;
            a.mesh.sharedMesh=shapes[k];a.renderer.sharedMaterials=colors[k];
            a.origin=e.transform.position;a.facing=e.transform.rotation;
            a.scale=e.model.lossyScale.x*(k>=2?1.23f:1);a.age=0;
            a.tr.gameObject.SetActive(true);Falls++;
        }
        void Sink(float dt){
            Falling=false;
            foreach(var a in ash){
                if(!a.tr.gameObject.activeSelf)continue;
                float u=EmberPose.Unit(a.age+=dt,.265f);
                if(u>=1){a.tr.gameObject.SetActive(false);continue;}
                float t=Mathf.SmoothStep(0,1,u);
                a.tr.localScale=Vector3.one*(a.scale*(1-t*t));
                a.tr.SetPositionAndRotation(a.origin+a.facing*Vector3.back*(.36f*t)+Vector3.up*(.15f*Mathf.Sin(t*Mathf.PI)),
                    a.facing*Quaternion.Euler(-76*t,22*t,12*t));
                if(u>.25f&&u<.75f)Falling=true;
            }
        }
        // SwordTip is a dedicated leaf holding only the TrailRenderer.
        // Remove it from transform sampling before either sword pose reset.
        bool suspended;
        public int LatePoints {get;private set;}
        public int LiveLines {
            get{
                int count=0;
                if(effects!=null)foreach(var l in effects)if(l&&l.enabled)count++;
                return count;
            }
        }
        void RestoreTip(TrailRenderer tip){
            if(!suspended)return;
            // Only restore a tip we parked. Do not reactivate a hidden parent.
            bool emitting=tip.emitting;
            tip.emitting=false;
            tip.gameObject.SetActive(true);
            tip.enabled=true;
            tip.Clear();
            tip.emitting=emitting;
            suspended=false;
        }
        void ClearCombat(SwordView view){
            var tip=view.Trail;
            tip.emitting=false;
            tip.Clear();
            tip.enabled=false;
            tip.gameObject.SetActive(false);
            suspended=true;
            view.RenderIdle();marker.enabled=false;Falling=false;
            foreach(var a in ash)if(a.tr.gameObject.activeSelf)a.tr.gameObject.SetActive(false);
            if(effects!=null)foreach(var l in effects)if(l)l.enabled=false;
        }
        void LateUpdate(){
            if(!room||!room.Run||!room.player)return;
            var pc=room.player.Combat;var view=pc.SwordView;
            if(cycle!=room.RunId){
                cycle=room.RunId;time=0;hero.Reset();
                foreach(var a in ash)a.tr.gameObject.SetActive(false);
                enemies.RemoveAll(x=>x.generation!=cycle);
            }
            // The final backdrop must not cross-fade from an exposed combat frame.
            if(panel)panel.impact=room.Run.Mode==RunMode.Won?null:rig;
            if(room.Run.Mode==RunMode.Paused)return;
            float dt=Mathf.Clamp(room.GameTime-time,0,.1f);time=room.GameTime;
            if(room.Run.Mode!=RunMode.Battle){
                ClearCombat(view);
                hero.Reset();hero.Pose(0,default,view.SwordPivot);Twist=0;
                // The final pose moves SwordPivot after RenderIdle. Flush again here.
                view.Trail.Clear();
                LatePoints=view.Trail.positionCount;
                if(room.Run.Mode==RunMode.Won||room.Run.Mode==RunMode.Lost){
                    Settled++;
                    if(view.IsArcVisible||view.IsArcEdgeVisible||view.Trail.emitting||LatePoints>0||
                       view.Trail.enabled||view.Trail.gameObject.activeSelf||LiveAsh!=0||Locator||LiveLines>0)
                        Leftovers++;
                }
                return;
            }
            RestoreTip(view.Trail);
            LatePoints=view.Trail.positionCount;
            EmberPose player=default;
            if(pc.IsAttacking){
                var d=pc.CurrentAttack;
                player=EmberPose.Swing(pc.AttackIndex,pc.Elapsed,d.Windup,d.Active,d.Recovery);
                if(pc.Phase==CombatPhase.Active)Swings|=1<<pc.AttackIndex;
            }
            var roll=room.player.Dodge;
            float evade=roll.IsDodging?Mathf.Sin(Mathf.PI*EmberPose.Unit(roll.RemainingDuration,roll.Duration)):0;
            hero.Pose(dt,player,view.SwordPivot,evade);Twist=player.spine.y;
            if(Mathf.Abs(Stride)>.45f)WalkFrames++;
            if(evade>.5f)RollFrames++;
            bool near=false;
            for(int i=enemies.Count-1;i>=0;i--){
                var puppet=enemies[i];var e=puppet.enemy;
                if(!e||!e.life.IsAlive){
                    enemies.RemoveAt(i);continue;
                }
                var pose=EmberPose.Threat(e.Skill.type,e.State,e.Left,e.Skill);
                if(e.State==BrainState.Windup)Threats|=1<<(int)e.data.kind;
                puppet.Pose(dt,pose);
                if(e.data.kind==Species.Regent&&(e.transform.position-room.player.transform.position).sqrMagnitude<5.29f)near=true;
            }
            Sink(dt);
            marker.enabled=near;
            if(near){
                var t=room.follow.transform;
                var p=room.player.transform.position+Vector3.up*2.12f-t.forward*2.6f;
                marker.SetPosition(0,p-t.right*.225f+t.up*.135f);marker.SetPosition(1,p);
                marker.SetPosition(2,p+t.right*.225f+t.up*.135f);CloseFrames++;
            }
        }
    }
}
