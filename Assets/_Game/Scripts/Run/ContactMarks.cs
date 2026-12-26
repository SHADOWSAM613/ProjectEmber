using UnityEngine;
namespace Ember {
    // Cosmetic only. A fixed set of strokes shared across the entire run.
    public sealed class ContactMarks:MonoBehaviour {
        const int Slots=10;
        readonly LineRenderer[] brands=new LineRenderer[4], rays=new LineRenderer[Slots*4];
        readonly float[] start=new float[Slots];
        readonly Vector3[] point=new Vector3[Slots], direction=new Vector3[Slots];
        readonly bool[] strong=new bool[Slots];
        RunDirector run;
        int cursor;
        public int Visible {get;private set;}
        public int Branded {get;private set;}
        LineRenderer Make(int n){
            var g=new GameObject("ForgeStroke");
            g.transform.SetParent(transform,false);
            var l=g.AddComponent<LineRenderer>();
            l.enabled=false;l.sharedMaterial=run.room.spawner.ink;
            l.positionCount=n;l.useWorldSpace=true;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
            return l;
        }
        public void Bind(RunDirector owner){
            run=owner;
            for(int i=0;i<rays.Length;i++)rays[i]=Make(2);
            for(int i=0;i<brands.Length;i++)brands[i]=Make(i==0?33:i==1?5:i==2?12:17);
            Clear();
        }
        public void Clear(){
            Visible=Branded=cursor=0;
            for(int i=0;i<Slots;i++)start[i]=-10;
            foreach(var l in rays)if(l)l.enabled=false;
            foreach(var l in brands)if(l)l.enabled=false;
        }
        void OnDisable()=>Clear();
        public void Contact(Vector3 p,bool heavy){
            int slot=cursor;cursor=(cursor+1)%Slots;
            var v=p-run.room.player.transform.position;v.y=0;
            direction[slot]=v.sqrMagnitude>.001f?v.normalized:Vector3.forward;
            point[slot]=p+Vector3.up*1.25f;
            strong[slot]=heavy;start[slot]=Time.unscaledTime;
        }
        void LateUpdate(){
            if(!run)return;
            if(run.Mode!=RunMode.Battle){if(Visible+Branded+cursor!=0)Clear();return;}
            Visible=Branded=0;
            for(int i=0;i<brands.Length;i++){
                if(i==2)continue;
                var l=brands[i];
                var b=run.Stagecraft;
                bool print=i!=1;
                bool show=print?b.Waiting:(run.Build.Has(Relic.Bolt)&&b.Life>0);
                if(!show || (i==3 && !run.Build.Has(Relic.Blast))){l.enabled=false;continue;}
                l.enabled=true;if(i<2)Branded++;
                var p=(print?b.Spot:b.Anchor)+Vector3.up*.08f;
                l.startColor=l.endColor=RelicArt.Tint(print?Relic.Burn:Relic.Bolt);
                l.widthMultiplier=print?.055f:.082f;
                if(i==3){
                    var foot=EnemyMotor.Flat(run.room.player.transform.position)+Vector3.up*.054f;
                    l.startColor=l.endColor=RelicArt.Tint(Relic.Blast);l.widthMultiplier=.033f;
                    for(int j=0;j<=16;j++){
                        float a=j*Mathf.PI/8;
                        l.SetPosition(j,foot+2.4f*new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
                    }
                }else if(print){
                    for(int j=0;j<=32;j++){
                        float a=j*Mathf.PI/16;
                        l.SetPosition(j,p+1.65f*new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
                    }
                    l.widthMultiplier=.04f+.065f*(1-2*b.Delay);
                }else{
                    l.SetPosition(0,p+Vector3.left*.26f);l.SetPosition(1,p+Vector3.up*.65f);
                    l.SetPosition(2,p+Vector3.right*.26f);l.SetPosition(3,p+Vector3.left*.26f);
                    var tip=EnemyMotor.Flat(run.room.player.transform.position)+Vector3.up*.08f;
                    l.SetPosition(4,EnemyMotor.Visible(p,tip)?tip:p);
                }
            }
            for(int i=0;i<Slots;i++){
                if(start[i]<0)continue;
                bool h=strong[i];
                float t=(Time.unscaledTime-start[i])/(h?.155f:.085f);
                var d=direction[i];
                for(int j=0;j<4;j++){
                    var l=rays[i*4+j];
                    if(t>=1||(!h && j>1)){l.enabled=false;continue;}
                    l.enabled=true;Visible++;
                    var side=Vector3.Cross(d,Vector3.up)*(j%2==0?1:-1);
                    var v=(side*.74f+d*(j<2?.8f:-.8f)).normalized;
                    var a=point[i]+v*(.16f+t*(h?.94f:.54f));
                    l.SetPosition(0,a);l.SetPosition(1,a+v*((1-t)*(h?.82f:.42f)));
                    l.startColor=Color.white;l.endColor=h?new Color(1,.56f,.14f):new Color(.48f,.97f,1);
                    l.startWidth=(1-t)*(h?.128f:.077f);l.endWidth=.004f;
                }
                if(t>=1)start[i]=-10;
            }
        }
    }
}
