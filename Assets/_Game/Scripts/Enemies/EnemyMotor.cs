using UnityEngine;
namespace Ember
{
    public static class EnemyMotor
    {
        public static Vector3 Flat(Vector3 v){ v.y=0;return v; }
        public static Vector3 Chest(Vector3 v){v.y=1;return v;}
        public static float Clear(Vector3 from,Vector3 dir,float length,float radius=0)
        {
            if(length<.00001f)return 0;
            RaycastHit hit;
            bool found=radius>0 ? Physics.SphereCast(Chest(from),radius,dir,out hit,length,1,QueryTriggerInteraction.Ignore):
                Physics.Raycast(Chest(from),dir,out hit,length,1,QueryTriggerInteraction.Ignore);
            return found?Mathf.Max(0,hit.distance-.01f):length;
        }
        public static bool Visible(Vector3 a,Vector3 b) =>
            !Physics.Linecast(Chest(a),Chest(b),1,QueryTriggerInteraction.Ignore);
        public static float SegmentDistance(Vector3 p,Vector3 a,Vector3 b)
        {
            Vector3 q=Flat(p-a),v=Flat(b-a);
            return (q-v*Mathf.Clamp01(Vector3.Dot(q,v)/Mathf.Max(.0000001f,v.sqrMagnitude))).magnitude;
        }
        // Visibility graph over expanded corners of the two fixed arena pillars.
        static readonly Vector3[] corners=MakeCorners();
        static Vector3[] MakeCorners()
        {
            var result=new Vector3[8];int i=0;
            for(int p=-1;p<=1;p+=2) for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                result[i++]=new Vector3(5*p+x*1.78f,0,3*p+z*1.78f);
            return result;
        }
        static bool CanWalk(Vector3 a,Vector3 b,float r)
        {
            Vector3 d=Flat(b-a);
            return Clear(a,d.normalized,d.magnitude,r)>=d.magnitude-.001f;
        }
        public static Vector3 Waypoint(Vector3 p,Vector3 target,float radius)
        {
            if(CanWalk(p,target,radius))return target;
            float[] costs=new float[8];int[] first=new int[8];bool[] used=new bool[8];
            for(int i=0;i<8;i++){
                costs[i]=CanWalk(p,corners[i],radius)?Flat(p-corners[i]).magnitude:float.PositiveInfinity;
                first[i]=i;
            }
            float best=float.PositiveInfinity;Vector3 point=target;
            for(int n=0;n<8;n++){
                int i=-1;
                for(int j=0;j<8;j++)if(!used[j]&&(i<0||costs[j]<costs[i]))i=j;
                if(i<0||costs[i]>=best)break;
                used[i]=true;
                float v=costs[i]+Flat(target-corners[i]).magnitude;
                if(v<best&&CanWalk(corners[i],target,radius)){best=v;point=corners[first[i]];}
                for(int j=0;j<8;j++)if(!used[j]){
                    float c=costs[i]+Vector3.Distance(corners[i],corners[j]);
                    if(c<costs[j]&&CanWalk(corners[i],corners[j],radius)){costs[j]=c;first[j]=first[i];}
                }
            }
            return point;
        }
    }
}
