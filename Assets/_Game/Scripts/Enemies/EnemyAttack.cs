using UnityEngine;
namespace Ember
{
    public static class EnemyAttack
    {
        public static bool InSector(Vector3 delta,Vector3 facing,float range,float degrees)
        {
            delta=EnemyMotor.Flat(delta);
            return delta.magnitude<=range+.00001f && (degrees>=180 || delta.sqrMagnitude<1e-7f ||
                Vector3.Dot(delta.normalized,facing)>=Mathf.Cos(degrees*Mathf.Deg2Rad)-.00001f);
        }
        public static bool Applies(Vector3 p,Vector3 origin,Vector3 facing,Strike s) =>
            InSector(p-origin,facing,s.range,s.halfWidth) && EnemyMotor.Visible(origin,p);
    }
}
