using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember
{
    // Owned by the final demo scene. Combat stays authoritative.
    public sealed class ImpactRig:MonoBehaviour
    {
        public static readonly string[] Assets={"cut0","cut1","cut2","light00","light01","light10","light11","light20","light21",
            "draw","sweep","crush0","crush1","hurt","proc","open","choice","won","lost"};
        readonly Dictionary<string,AudioClip> bank=new Dictionary<string,AudioClip>();
        readonly AudioSource[] bus=new AudioSource[6];
        readonly int[] variants=new int[4];
        readonly LineRenderer[] streaks=new LineRenderer[36];
        readonly LineRenderer[] coils=new LineRenderer[2];
        readonly Vector3[] points=new Vector3[6];
        readonly Vector3[] arc=new Vector3[25];
        readonly Vector3[] ring=new Vector3[64];
        LineRenderer wave;
        RunDirector run;
        PlayerCombat pc;
        Camera cam;
        Vector3 original,center;
        bool shifted,muted,landed,heavy,swiping;
        float stamp=-10,procTime=-10,hurtTime=-10;
        int serial,contacts;
        static readonly Color Fire=new Color(1,.54f,.12f),Hot=new Color(1,.95f,.68f);
        public event Action Played;
        public event Action<string> Trace;
        public int HeavyHits {get;private set;}
        public int LightHits {get;private set;}
        public int Contacts {get;private set;}
        public int HeavyReleases {get;private set;}
        public int Kicks {get;private set;}
        public float PeakKick {get;private set;}
        public bool Muted=>muted;
        public float Age=>Time.unscaledTime-stamp;
        public void Bind(RunDirector owner){
            run=owner;
            pc=run.room.player.Combat;
            cam=run.room.follow.GetComponent<Camera>();
            foreach(string key in Assets){
                var clip=Resources.Load<AudioClip>("EmberSound/"+key);
                if(!clip)throw new InvalidOperationException("Missing M6 sample "+key);
                if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
                bank.Add(key,clip);
            }
            for(int i=0;i<bus.Length;i++){
                var a=bus[i]=gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;a.spatialBlend=0;a.dopplerLevel=0;a.priority=i==2?12:70;
            }
            for(int i=0;i<coils.Length;i++)coils[i]=Line("Draw",25,false);
            for(int i=0;i<streaks.Length;i++)streaks[i]=Line("Contact",2,false);
            wave=Line("Impact",64,true);
            pc.SwordView.EmberHeavy=true;
            pc.SwingStarted+=Begin;pc.StrikeReleased+=Release;pc.Detector.Confirmed+=Contact;
            run.room.CombatLog+=Other;run.Audit+=Transition;
        }
        LineRenderer Line(string label,int count,bool loop){
            var g=new GameObject("Ember "+label);g.transform.SetParent(transform,false);
            var l=g.AddComponent<LineRenderer>();l.sharedMaterial=run.room.spawner.ink;
            l.enabled=false;l.positionCount=count;l.loop=loop;l.useWorldSpace=true;
            l.shadowCastingMode=ShadowCastingMode.Off;l.receiveShadows=false;
            return l;
        }
        void OnEnable(){
            RenderPipelineManager.beginCameraRendering+=Kick;
            RenderPipelineManager.endCameraRendering+=Restore;
        }
        void OnDisable(){
            RenderPipelineManager.beginCameraRendering-=Kick;
            RenderPipelineManager.endCameraRendering-=Restore;
            RestorePose();
            if(wave)ClearFx();
        }
        void OnDestroy(){
            if(pc){
                pc.SwingStarted-=Begin;pc.StrikeReleased-=Release;
                if(pc.Detector)pc.Detector.Confirmed-=Contact;
                if(pc.SwordView)pc.SwordView.EmberHeavy=false;
            }
            if(run){run.Audit-=Transition;if(run.room)run.room.CombatLog-=Other;}
        }
        public void SetMute(bool value){
            muted=value;
            foreach(var a in bus){a.mute=value;if(value)a.Stop();}
        }
        void Audio(int lane,string name,float volume){
            if(muted||!isActiveAndEnabled)return;
            var a=bus[lane];
            a.clip=bank[name];a.volume=volume;a.Play();
            Played?.Invoke();
        }
        public void Cue(string name)=>Audio(5,name,.64f);
        void Log(string evt,string sound){
            if(Trace!=null)Trace(FormattableString.Invariant($"{run.Attempt},{run.room.RunId},{Time.frameCount},{Time.unscaledTime:F5},{serial},{pc.AttackId},{evt},{sound},{pc.Elapsed:F5},{contacts},{muted}"));
        }
        void Transition(string row){
            if(!row.Contains(",enter,"))return;
            ClearFx();procTime=hurtTime=-10;swiping=false;landed=false;
            for(int i=0;i<5;i++)bus[i].Stop();
        }
        void ClearFx(){
            stamp=-10;wave.enabled=false;
            foreach(var l in coils)l.enabled=false;
            foreach(var l in streaks)l.enabled=false;
        }
        void Begin(int id,string key,bool buffered){
            serial=id;contacts=0;heavy=key=="Heavy";landed=false;swiping=false;
            if(heavy)Audio(0,"draw",.84f);
            Log("start",heavy?"draw":"-");
        }
        void Air(){
            if(swiping)return;
            swiping=true;
            string name=heavy?"sweep":"cut"+pc.AttackIndex;
            Audio(1,name,heavy?.71f:.77f);
            Log("air",name);
        }
        void Release(int id,string key){
            if(id!=serial)return;
            Air();
            if(heavy)HeavyReleases++;
            Log("release","-");
        }
        void Contact(DamageInfo hit){
            if(hit.swingId!=serial||!pc.IsAttacking)return;
            if(heavy && contacts<points.Length)points[contacts]=hit.point+Vector3.up*.85f;
            contacts++;Contacts++;
            if(landed){Log("extra","-");return;}
            landed=true;
            int i=pc.AttackIndex;
            string key=heavy?"crush"+(variants[3]++%2):"light"+i+(variants[i]++%2);
            if(heavy){
                HeavyHits++;stamp=Time.unscaledTime;center=pc.transform.position;
                bus[4].Stop();
            }else LightHits++;
            Audio(2,key,heavy?.87f:.90f);
            Log("impact",key);
        }
        void Other(string row){
            if(!row.Contains(",hit,")||row.EndsWith(",immune"))return;
            float t=Time.unscaledTime;
            if(row.Contains(",hit,player,")){
                if(t-hurtTime>.075f){hurtTime=t;Audio(3,"hurt",.61f);}
            }else if((row.Contains(",Storm,")||row.Contains(",Blast,")||row.Contains(",Burn,"))&&
                     t-procTime>.18f && Age>.26f){
                procTime=t;Audio(4,"proc",.41f);
            }
        }
        bool ShowStrike=>run.Mode==RunMode.Battle ||
            ((run.Mode==RunMode.Pick||run.Mode==RunMode.Won)&&Age<.245f);
        void LateUpdate(){
            if(!pc||!run)return;
            if(!ShowStrike||!pc.isActiveAndEnabled){ClearFx();return;}
            bool drawing=run.Mode==RunMode.Battle && pc.IsAttacking && pc.Phase==CombatPhase.Windup && pc.SwingId==serial;
            if(drawing && pc.CurrentAttack.Windup-pc.Elapsed<=(heavy?.052f:.063f))Air();
            if(!drawing && !pc.IsAttacking && !swiping && bus[0].isPlaying)bus[0].Stop();
            for(int j=0;j<2;j++){
                var l=coils[j];l.enabled=drawing&&heavy;
                if(!l.enabled)continue;
                float q=Mathf.Clamp01(pc.Elapsed/pc.CurrentAttack.Windup);
                for(int i=0;i<arc.Length;i++){
                    float v=i/24f,angle=180*j+q*q*220-v*110;
                    arc[i]=pc.transform.position+Vector3.up*(.25f+.5f*v*q)+Quaternion.Euler(0,angle,0)*Vector3.forward*(1.64f-q+.31f*v);
                }
                l.SetPositions(arc);l.startWidth=.062f+.055f*q;l.endWidth=.005f;
                l.startColor=Color.Lerp(Fire,Hot,q);l.endColor=new Color(1,.38f,.05f,0);
            }
            float a=Age;
            if(a>=.245f){if(wave.enabled||streaks[0].enabled)ClearFx();return;}
            float s=Mathf.Clamp01(a/.225f),e=1-(1-s)*(1-s);
            for(int i=0;i<ring.Length;i++)ring[i]=center+Vector3.up*.14f+
                Quaternion.Euler(0,i*5.625f,0)*Vector3.forward*(.64f+1.63f*e);
            wave.enabled=true;wave.SetPositions(ring);
            wave.widthMultiplier=.105f*(1-s);
            wave.startColor=wave.endColor=new Color(1,.77f,.31f,1-s);
            for(int n=0;n<streaks.Length;n++){
                var l=streaks[n];int k=n/6;
                float p=Mathf.Clamp01(a/(.16f+.016f*(n%6)));
                l.enabled=k<contacts&&p<1;
                if(!l.enabled)continue;
                float angle=n*2.399963f;
                Vector3 dir=new Vector3(Mathf.Cos(angle),.5f+(n%4)*.28f,Mathf.Sin(angle));
                Vector3 pos=points[k]+dir*(.11f+(1.12f-.42f*p)*p)-Vector3.up*(p*p*.65f);
                l.SetPosition(0,pos);l.SetPosition(1,pos+dir*(.39f*(1-p)));
                l.startWidth=.096f*(1-p);l.endWidth=.008f;
                l.startColor=Color.Lerp(Hot,Fire,p);l.endColor=new Color(1,.38f,.06f,1-p);
            }
        }
        public static Vector2 Offset(float t){
            if(t<0||t>=.145f)return Vector2.zero;
            float q=1-t/.145f;
            return new Vector2(.043f*Mathf.Sin(143*t),-.093f*Mathf.Cos(106*t))*(q*q);
        }
        void Kick(ScriptableRenderContext ctx,Camera camera){
            if(camera!=cam||!run||!ShowStrike)return;
            RestorePose();
            var v=Offset(Age);
            if(v.sqrMagnitude<1e-9f)return;
            var tr=cam.transform;original=tr.position;shifted=true;
            tr.position+=tr.right*v.x+tr.up*v.y;
            Kicks++;PeakKick=Mathf.Max(PeakKick,v.magnitude);
        }
        void Restore(ScriptableRenderContext ctx,Camera camera){if(camera==cam)RestorePose();}
        void RestorePose(){if(shifted&&cam)cam.transform.position=original;shifted=false;}
    }
}
