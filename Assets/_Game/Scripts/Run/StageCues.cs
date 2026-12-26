using UnityEngine;
namespace Ember {
    // Render hints only. The director re-evaluates eligibility on the actual resolution tick.
    [DefaultExecutionOrder(720)]
    public sealed class StageCues : MonoBehaviour {
        RunDirector owner;
        readonly LineRenderer[] strokes=new LineRenderer[9];
        public int Bits {get;private set;}
        public int Prints,Locks,Twins,Occupied,Vacant,Pins,Reservations,Dirty;
        public static float Remaining(float value,float max)=>max>0?Mathf.Clamp01(value/max):0;
        public static bool Candidate(float distance,float radius,bool visible)=>visible&&distance>=0&&distance<=radius;
        public static int TicketMask(int count)=>((1<<Mathf.Clamp(count,0,3))-1)<<4;
        static readonly Color Ivory=new Color(1,.94f,.68f), Jade=new Color(.31f,1,.86f), Gold=new Color(1,.72f,.23f);
        public void Bind(RunDirector director){
            if(owner)return;
            owner=director;
            for(int i=0;i<strokes.Length;i++){
                var go=new GameObject("StageCue"+i);
                go.transform.SetParent(transform,false);
                var l=strokes[i]=go.AddComponent<LineRenderer>();
                l.enabled=false;l.useWorldSpace=true;l.sharedMaterial=owner.room.spawner.ink;
                l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
                l.positionCount=i>=7?2:i==1||i>=4?3:33;
            }
        }
        void OnDisable(){
            foreach(var l in strokes)if(l)l.enabled=false;
            Bits=0;
        }
        void Arc(int index,Vector3 point,float radius,float amount,Color ink,float width){
            var l=strokes[index];
            l.startColor=l.endColor=ink;l.widthMultiplier=width;
            for(int j=0;j<=32;j++){
                float a=2*Mathf.PI*amount*j/32;
                l.SetPosition(j,point+new Vector3(Mathf.Sin(a)*radius,.109f,Mathf.Cos(a)*radius));
            }
        }
        void Chevron(int index,Vector3 pos,float size,Color color){
            var l=strokes[index];l.widthMultiplier=.065f;l.startColor=l.endColor=color;
            var p=pos+Vector3.up*.15f;
            l.SetPosition(0,p+new Vector3(-size,0,-size));l.SetPosition(1,p);
            l.SetPosition(2,p+new Vector3(size,0,-size));
        }
        void LateUpdate(){
            if(!owner)return;
            int mask=0;
            if(owner.Mode==RunMode.Battle && owner.Build!=null){
                var s=owner.Stagecraft;
                var feet=EnemyMotor.Flat(owner.room.player.transform.position);
                if(s.Waiting){
                    Prints++;mask|=1;
                    float left=Remaining(s.Delay,.5f);
                    Arc(0,s.Spot,1.49f,left,Ivory,.066f);
                    bool twin=owner.Build.Has(Relic.Blast);
                    float best=1.65f;EnemyBrain target=null;
                    bool link=twin&&ScissorLine.Open(s.Spot,feet);
                    int near=0,along=0;
                    foreach(var e in owner.room.Enemies){
                        if(!e.life.IsAlive)continue;
                        float d=Vector3.Distance(s.Spot,e.Position);
                        if(d<=best && Candidate(d,best,EnemyMotor.Visible(s.Spot,e.Position))){
                            best=d;target=e;
                        }
                        if(twin){
                            int lane=ScissorLine.Lane(s.Spot,feet,e.Position,link);
                            if(lane==1)near++;
                            if(lane==2)along++;
                        }
                    }
                    if(target){
                        Locks++;mask|=2;
                        Chevron(1,target.Position-Vector3.forward*.39f,.24f,Ivory);
                    }
                    if(twin){
                        Twins++;mask|=4;
                        if(link){
                            mask|=384;
                            var side=Vector3.Cross(Vector3.up,feet-s.Spot).normalized*ScissorLine.HalfWidth;
                            for(int j=7;j<=8;j++){
                                var offset=Vector3.up*.097f+(j==7?side:-side);
                                var edge=strokes[j];
                                edge.SetPosition(0,s.Spot+offset);
                                edge.SetPosition(1,feet+offset);
                                edge.startColor=edge.endColor=along>0?Jade:new Color(.58f,.64f,.75f);
                                edge.widthMultiplier=along>0?.056f:.029f;
                            }
                        }
                        if(near>0)Occupied++;else Vacant++;
                        Arc(2,feet,2.25f,left,near>0?Jade:new Color(.56f,.6f,.67f),near>0?.085f:.035f);
                    }
                }
                if(s.Life>0&&owner.Build.Has(Relic.Bolt)){
                    Pins++;mask|=8;
                    bool ready=owner.Build.LightProgress==2;
                    Arc(3,s.Anchor,.52f,Remaining(s.Life,4),ready?Gold:Ivory,ready?.096f:.05f);
                }
                if(s.Pledged>0){
                    Reservations++;mask|=TicketMask(s.Pledged);
                    for(int i=0;i<s.Pledged;i++)
                        Chevron(4+i,feet+new Vector3(.32f*(i-(s.Pledged-1)*.5f),0,-.63f),.116f,Gold);
                }
            }
            int actual=0;
            for(int i=0;i<strokes.Length;i++){
                var l=strokes[i];
                bool show=(mask&(1<<i))!=0;
                if(l.enabled!=show)l.enabled=show;
                if(l.enabled&&l.gameObject.activeInHierarchy)actual|=1<<i;
            }
            Bits=actual;if(actual!=mask)Dirty++;
        }
    }
}
