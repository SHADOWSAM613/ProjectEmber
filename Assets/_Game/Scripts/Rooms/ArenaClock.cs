using UnityEngine;
using UnityEngine.InputSystem;
namespace Ember
{
    [DefaultExecutionOrder(-40)]
    public sealed class ArenaClock:MonoBehaviour
    {
        public RoomController room;
        public bool manual;
        void Update(){
            if(manual)return;
            if(room.Run){room.Run.ReadControls();return;}
            if(Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame){room.Restart();return;}
            if(!room.Ended)Advance(room.player.ReadFrame(),Time.deltaTime);
        }
        public void Advance(PlayerInputFrame input,float dt){
            if(room.Run && room.Run.Mode!=RunMode.Battle)return;
            var p=room.player;
            while(dt>.000001f&&!room.Ended){
                float slice=Mathf.Min(dt,1f/120);
                var stop=p.Combat.HitStop;
                float skip=stop.IsActive?Mathf.Min(slice,stop.Remaining):0;
                p.Tick(input,slice,slice);
                input.LightAttackPressed=input.HeavyAttackPressed=input.DodgePressed=false;
                float elapsed=slice-skip;
                if(elapsed>PlayerDodge.TimeEpsilon){
                    Physics.SyncTransforms();
                    room.Step(elapsed);
                }
                dt-=slice;
            }
        }
    }
}
