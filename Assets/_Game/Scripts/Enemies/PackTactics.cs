using UnityEngine;
namespace Ember {
    public static class PackTactics {
        public const float Beat=.36f;
        public static bool Hold(BrainState state,Species kind,float elapsed){
            return state==BrainState.Windup && (kind==Species.Acolyte||kind==Species.Guardian) && elapsed<Beat;
        }
        public static Vector3 Approach(Vector3 direct,int side,bool escort){
            return (direct+Vector3.Cross(Vector3.up,direct)*(side*(escort?.78f:.51f))).normalized;
        }
        public static bool Delay(EnemyBrain self,RoomController room){
            foreach(var ally in room.Enemies){
                if(ally==self||!ally.life.IsAlive||ally.State!=BrainState.Windup)continue;
                if(Hold(ally.State,ally.data.kind,ally.Skill.windup-ally.Left))return true;
            }
            return false;
        }
        // The lowest live ID takes point. A nearby guardian takes priority.
        public static int Wing(EnemyBrain self,RoomController room,Vector3 target,out bool escort){
            int lower=0;escort=false;
            foreach(var ally in room.Enemies){
                if(ally==self||!ally.life.IsAlive||(ally.Position-target).sqrMagnitude>100)continue;
                if(ally.data.kind==Species.Guardian)escort=true;
                if(ally.data.kind==Species.Acolyte&&ally.Id<self.Id)lower++;
            }
            if(!escort&&lower==0)return 0;
            return ((lower+(escort?1:0))%2==0)?-1:1;
        }
    }
}
