using UnityEngine;
namespace Ember
{
    [System.Serializable] public struct EnemySlot
    {
        public Species kind;
        public Vector2 point;
        public EnemySlot(Species type,float x,float z){ kind=type; point=new Vector2(x,z); }
        public Vector3 Position=>new Vector3(point.x,0,point.y);
    }
    [System.Serializable] public class Wave
    {
        public EnemySlot[] slots;
        public Wave(params EnemySlot[] entries){slots=entries;}
    }
    public sealed class RoomDefinition:ScriptableObject
    {
        public float spawnDelay=.8f,breakTime=2;
        public Wave[] waves;
        public void Defaults()
        {
            const Species a=Species.Acolyte,b=Species.Archer,c=Species.Guardian;
            waves=new[]{
                new Wave(new EnemySlot(a,-4,4),new EnemySlot(a,4,5),new EnemySlot(a,0,-5)),
                new Wave(new EnemySlot(a,-6,1),new EnemySlot(a,6,-1),new EnemySlot(b,-3,6),new EnemySlot(b,3,-6)),
                new Wave(new EnemySlot(a,-5,5),new EnemySlot(a,5,-5),new EnemySlot(b,0,7),new EnemySlot(c,0,-6))};
        }
    }
}
