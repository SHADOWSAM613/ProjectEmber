using UnityEngine;
namespace Ember
{
    public sealed class EmberBolt:MonoBehaviour
    {
        RoomController room;
        Vector3 direction;
        Strike spec;
        int source,sequence;
        float left;
        public void Launch(RoomController owner,int id,int serial,Vector3 from,Vector3 forward,Strike attack)
        {
            room=owner;source=id;sequence=serial;spec=attack;direction=forward.normalized;
            transform.position=EnemyMotor.Chest(from);left=spec.range;
        }
        public bool Step(float dt)
        {
            Vector3 a=transform.position;
            float travel=Mathf.Min(left,spec.velocity*dt);
            if(Physics.CheckSphere(a,spec.halfWidth,1,QueryTriggerInteraction.Ignore))return false;
            float open=EnemyMotor.Clear(a,direction,travel,spec.halfWidth);
            Vector3 b=a+direction*open;
            Vector3 p=room.player.transform.position;
            if(EnemyMotor.SegmentDistance(p,a,b)<=spec.halfWidth+.35f && EnemyMotor.Visible(a,p)){
                room.StrikePlayer(source,sequence,spec,direction);
                return false;
            }
            transform.position=b;left-=travel;
            return open>=travel && left>.00001f;
        }
    }
}
