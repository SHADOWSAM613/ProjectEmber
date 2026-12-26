using UnityEngine;
namespace Ember {
    public static class ScissorLine {
        public const float Radius=2.4f, Reach=8f, HalfWidth=.8f;
        public static bool InRange(float d)=>d>Radius && d<=Reach;
        public static bool Open(Vector3 spot,Vector3 feet)=>
            InRange(Vector3.Distance(spot,feet)) && EnemyMotor.Visible(spot,feet);
        public static bool Inside(Vector3 spot,Vector3 feet,Vector3 point){
            var v=feet-spot;
            float length2=v.sqrMagnitude;
            float dot=Vector3.Dot(point-spot,v);
            if(length2<.0001f||dot<0||dot>length2)return false;
            return (point-(spot+v*(dot/length2))).sqrMagnitude<=HalfWidth*HalfWidth;
        }
        // Radial priority guarantees a single damage dispatch per target.
        public static int Lane(Vector3 spot,Vector3 feet,Vector3 p,bool open){
            if(Vector3.Distance(p,feet)<=Radius)return EnemyMotor.Visible(feet,p)?1:0;
            return open && Inside(spot,feet,p) && EnemyMotor.Visible(spot,p) && EnemyMotor.Visible(feet,p)?2:0;
        }
    }
}
