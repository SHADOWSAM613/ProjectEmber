using UnityEngine;
namespace Ember
{
    // All effects are cosmetic. Only resolved hits can create markers.
    public sealed class RelicDisplay:MonoBehaviour
    {
        sealed class Stroke{
            public LineRenderer line;
            public int group,room;
            public float start,duration;
            public Vector3 from,to;
        }
        readonly Stroke[] pool=new Stroke[32];
        readonly Texture2D[] icons=new Texture2D[12];
        int cursor;
        RunDirector run;
        public int CardMask {get;private set;}
        public int VisibleMask {get;private set;}
        public int EverVisible {get;private set;}
        public int OnScreen {get;private set;}
        public int SettlementLeaks {get;private set;}
        public int ReusedLive {get;private set;}
        public int BurnHits {get;private set;}
        public int StormHits {get;private set;}
        public int BlastHits {get;private set;}
        public int Bursts {get;private set;}
        public int MaxEquipped {get;private set;}
        public void Bind(RunDirector owner){
            if(run)return;run=owner;
            for(int i=0;i<icons.Length;i++)icons[i]=RelicArt.Make((Relic)i);
            for(int i=0;i<pool.Length;i++){
                var g=new GameObject("RelicStroke"+i);
                g.transform.SetParent(transform,false);
                var l=g.AddComponent<LineRenderer>();
                l.enabled=false;l.useWorldSpace=true;l.sharedMaterial=run.room.spawner.ink;
                l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                l.receiveShadows=false;l.numCapVertices=2;
                pool[i]=new Stroke{line=l};
            }
            run.RelicVisual+=Signal;
        }
        public void Icon(Relic key,Rect rect,bool card){
            var saved=GUI.color;GUI.color=RelicArt.Tint(key);
            GUI.DrawTexture(rect,icons[(int)key],ScaleMode.ScaleToFit,true);
            GUI.color=saved;
            if(Event.current.type==EventType.Repaint){
                if(card)CardMask|=1<<(int)key;
                else MaxEquipped=Mathf.Max(MaxEquipped,run.Build.Owned.Count);
            }
        }
        Stroke Get(int group,Vector3 from,Vector3 to,float duration){
            var s=pool[cursor];cursor=(cursor+1)%pool.Length;
            if(s.line.enabled&&s.room==run.room.RunId&&run.room.GameTime-s.start<s.duration)ReusedLive++;
            s.from=from;s.to=to;s.group=group;s.start=run.room.GameTime;
            s.duration=duration;s.room=run.room.RunId;s.line.enabled=true;
            s.line.loop=group==4;s.line.positionCount=group==4?36:group==2?9:5;
            return s;
        }
        void Signal(string kind,Vector3 from,Vector3 to,int target,int applied){
            if(!isActiveAndEnabled)return;
            if(kind=="Ignition"){
                Bursts++;Get(4,from,to,.24f);return;
            }
            if(kind=="Storm"){
                StormHits++;Get(2,from,to,.19f);
            }else if(kind=="Burn"){
                BurnHits++;Get(1,from,to,.20f);
            }else if(kind=="Blast"){
                BlastHits++;Get(8,from,to,.16f);
            }
        }
        static void Paint(Stroke s,float u){
            var l=s.line;
            Color tint=RelicArt.Tint(s.group==2?Relic.Bolt:s.group==1?Relic.Burn:Relic.Blast);
            Color c=Color.Lerp(Color.white,tint,Mathf.Clamp01(.2f+u*3));
            c.a=(1-u*u)*.95f;l.startColor=l.endColor=c;
            l.widthMultiplier=(1-.72f*u)*(s.group==4?.064f:.092f);
            if(s.group==4){
                float r=.18f+2.22f*(1-(1-u)*(1-u));
                for(int i=0;i<36;i++){
                    float a=i*Mathf.PI/18;
                    l.SetPosition(i,s.from+new Vector3(Mathf.Cos(a)*r,.075f,Mathf.Sin(a)*r));
                }
            }else if(s.group==2){
                Vector3 a=s.from+Vector3.up*.93f,b=s.to+Vector3.up*.93f;
                if((b-a).sqrMagnitude<.01f)a+=new Vector3(.52f,1.45f,.24f);
                for(int i=0;i<=8;i++){
                    float t=i/8f;
                    l.SetPosition(i,Vector3.Lerp(a,b,t)+Vector3.up*(.4f*(1-u)*Mathf.Sin(t*Mathf.PI)));
                }
            }else{
                Vector3 p=s.to+Vector3.up*(.78f+.68f*u);
                if(s.group==1){
                    Vector3 q=Vector3.right*.39f,v=Vector3.up*.46f;
                    l.SetPosition(0,p-q);l.SetPosition(1,p+v);l.SetPosition(2,p+q);
                    l.SetPosition(3,p-v);l.SetPosition(4,p-q);
                }else{
                    Vector3 dir=(s.to-s.from).normalized;
                    for(int i=0;i<5;i++)l.SetPosition(i,p+dir*(.16f*i+.36f*u)+Vector3.up*(.09f*i));
                }
            }
        }
        void LateUpdate(){
            if(!run)return;
            VisibleMask=0;OnScreen=0;
            bool battle=run.Mode==RunMode.Battle;
            for(int i=0;i<pool.Length;i++){
                var s=pool[i];if(!s.line.enabled)continue;
                float age=(run.room.GameTime-s.start)/s.duration;
                if(!battle||s.room!=run.room.RunId||age>=1||age<0){s.line.enabled=false;continue;}
                Paint(s,age);VisibleMask|=s.group;OnScreen++;
            }
            EverVisible|=VisibleMask;
            if(!battle)foreach(var s in pool)if(s.line.enabled)SettlementLeaks++;
        }
        void OnDisable(){foreach(var s in pool)if(s!=null&&s.line)s.line.enabled=false;}
        void OnDestroy(){
            if(run)run.RelicVisual-=Signal;
            foreach(var icon in icons)if(icon)Destroy(icon);
        }
    }
}
