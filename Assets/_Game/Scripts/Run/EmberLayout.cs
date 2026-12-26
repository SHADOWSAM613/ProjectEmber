using UnityEngine;
namespace Ember {
    public static class EmberLayout {
        // All coordinates are in RunPanel's 1280 x 720 reference space.
        public static Rect Seal(float center)=>new Rect(center-146,49,292,32);
        public static Rect Pulse(float center,float height,bool boss)=>
            new Rect(center-238,boss?height-138:70,476,38);
        public static Rect Pin(float left,float row)=>new Rect(left,row-38,125,31);
        public static bool Conflict(Rect pulse,Rect seal,float height)=>
            pulse.Overlaps(seal)||pulse.yMax>height-96||pulse.yMin<0;
        public static float Share(float part,float total)=>total<=0?0:Mathf.Clamp01(part/total);
        public static bool Suspend(RunDirector run,bool focused,bool title,bool audit){
            if(!run||focused||title||audit||run.Mode!=RunMode.Battle)return false;
            run.Pause();return true;
        }
    }
}
