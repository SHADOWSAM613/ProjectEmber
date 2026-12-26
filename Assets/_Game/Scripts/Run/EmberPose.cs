using UnityEngine;
namespace Ember
{
    // Read-only samples in the original combat timeline. x=pitch, y=yaw, z=roll.
    public struct EmberPose
    {
        public Vector3 spine,blade;
        public float drop,reach;
        public static float Unit(float t,float d)=>Mathf.Clamp01(t/Mathf.Max(.00001f,d));
        public static EmberPose Swing(int id,float t,float wind,float live,float recover){
            bool heavy=id==3;
            float sign=id==1?-1:1;
            float turn=heavy?62:id==2?44:id==1?34:28;
            float range=heavy?180:id==2?80:id==1?65:55;
            var drawn=new EmberPose{
                spine=new Vector3(heavy?-14:-7,-turn*sign,-7*sign),
                blade=new Vector3(heavy?-25:id==2?-51:-32,-range*sign,14*sign),
                drop=heavy?.137f:id==2?.085f:.046f,reach=.28f};
            var cut=new EmberPose{
                spine=new Vector3(heavy?24:id==2?21:14,turn*sign,8*sign),
                blade=new Vector3(heavy?-8:6,range*sign,-12*sign),
                drop=heavy?.085f:.035f,reach=.88f};
            if(t<wind){
                float u=Unit(t,wind);
                var p=Blend(default,drawn,Mathf.SmoothStep(0,1,u));
                p.blade.x-=(heavy?36:15)*Mathf.Sin(u*Mathf.PI);return p;
            }
            if(t<wind+live){
                float u=Unit(t-wind,live);
                float arc=heavy?u*(2-u):u;
                var p=Blend(drawn,cut,Mathf.SmoothStep(0,1,arc));
                p.blade.y=Mathf.Lerp(drawn.blade.y,cut.blade.y,arc);
                p.blade.x+=(heavy?20:9)*Mathf.Sin(Mathf.PI*u);
                p.reach+=.32f*Mathf.Sin(Mathf.PI*u);
                return p;
            }
            float q=Mathf.SmoothStep(0,1,Unit(t-wind-live,recover));
            var back=Blend(cut,default,q);
            if(heavy)back.blade.y=180+180*q;
            return back;
        }
        static EmberPose Blend(EmberPose a,EmberPose b,float u)=>new EmberPose{
            spine=Vector3.Lerp(a.spine,b.spine,u),blade=Vector3.Lerp(a.blade,b.blade,u),
            reach=Mathf.Lerp(a.reach,b.reach,u),drop=Mathf.Lerp(a.drop,b.drop,u)};
        public static EmberPose Threat(MoveType kind,BrainState state,float left,Strike skill){
            var ready=new EmberPose{spine=new Vector3(-13,-34,-8),drop=.075f,reach=-.78f};
            var impact=new EmberPose{spine=new Vector3(21,32,6),drop=.06f,reach=1};
            switch(kind){
                case MoveType.Shot:ready.spine=new Vector3(-7,26,0);ready.reach=.82f;impact.spine=new Vector3(-12,-9,0);impact.reach=.48f;break;
                case MoveType.Charge:ready.spine=new Vector3(12,-13,0);ready.drop=.15f;ready.reach=-.28f;impact.spine=new Vector3(24,0,0);impact.reach=.3f;break;
                case MoveType.Eruption:case MoveType.Slam:ready.spine=new Vector3(-21,0,0);ready.reach=1.48f;impact.spine=new Vector3(30,0,0);impact.reach=-.2f;break;
            }
            if(state==BrainState.Windup)return Blend(default,ready,Mathf.SmoothStep(0,1,(1-Unit(left,skill.windup))*1.32f));
            if(state==BrainState.Active)return Blend(ready,impact,Mathf.SmoothStep(0,1,(1-Unit(left,skill.active))*3));
            if(state==BrainState.Recovery)return Blend(default,impact,Mathf.SmoothStep(0,1,Unit(left,skill.recovery)));
            return default;
        }
    }
}
