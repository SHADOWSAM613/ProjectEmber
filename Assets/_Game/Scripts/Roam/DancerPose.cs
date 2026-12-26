using System;
namespace Ember.Roam {
 // All phase boundaries come from the current swing's clocks. No simulation writes.
 public struct DancerPose {
  public float yaw,lift,drive,turn,dip,draw,tuck,cut,tail;
  public int style;
  static float Ease(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
  static float Mix(float a,float b,float u)=>a+(b-a)*u;
  static readonly float[] Prep={-119,115,-160,-142,-94,98,-125,-125,65,-67,-139,31,94,-103,145,114,-68,98,-137,33,20,18,22,26};
  static readonly float[] End={97,-105,149,106,88,-90,130,235,-12,15,157,-7,-54,67,-108,-48,116,-97,146,-26,-6,-8,-11,-13};
  static readonly float[] Pitch={.16f,-.23f,.45f,.08f,-.21f,.28f,.1f,.04f,.15f,-.17f,.03f,-.09f,.46f,-.36f,.61f,.87f,.18f,-.2f,.32f,.1f,.02f,.03f,.04f,.09f};
  public static DancerPose Read(Road a){
   float idle=a.weapon==0?54:a.weapon==1?69:36;
   var x=new DancerPose{style=-1,yaw=idle,lift=.12f};
   if(a.roll>0){
    float t=1-a.roll/.245f;
    x.tuck=(float)Math.Sin(Math.PI*t);x.dip=x.tuck*.38f;
    x.turn=42*x.tuck;x.yaw=Mix(idle,151,x.tuck);x.lift=.27f;return x;
   }
   if(a.lockTime<=0||a.full<=0)return x;
   int s=x.style=a.style;
   float elapsed=a.full-a.lockTime;
   float lead=Math.Max(.001f,elapsed+a.wind);
   float pre=Ease(elapsed/(lead*.69f));
   float post=Math.Max(0,-a.wind);
   float follow=Ease((post-.048f)/Math.Max(.06f,a.full-lead-.048f));
   float sweep=Ease((elapsed-lead*.69f)/(.31f*lead+.065f));
   if(s==7)sweep=Ease((elapsed-lead*.74f)/.31f);
   x.cut=sweep;x.tail=follow;
   x.yaw=Mix(Mix(Mix(idle,Prep[s],pre),End[s],sweep),s==7?idle+360:idle,follow);
   x.turn=Mix(Prep[s]*.37f,End[s]*.34f,sweep)*pre*(1-follow);
   if(s==7)x.turn=Mix(-36,324,sweep)*pre+36*follow;
   x.drive=pre*(1-follow)*(.24f+.76f*Ease((elapsed-lead*.74f)/(.26f*lead)));
   x.lift=Mix(.12f,Pitch[s]*(1-2*sweep),pre*(1-follow));
   x.dip=pre*(1-follow)*(s%4==3?.27f:.15f);
   if(s==3){
    x.draw=Ease((post-.105f)/.14f)*(1-Ease((post-.24f)/.09f));
    x.yaw=Mix(x.yaw,-81,x.draw);x.turn-=34*x.draw;
   }
   if(s==15){x.dip+=.22f*a.charge;x.turn+=a.charge*19;}
   if(s==19)x.drive+=.36f*pre*(1-follow);
   if(s>=20){x.turn*=.45f;x.drive=.28f*pre*(1-follow)-.26f*Ease(post/.055f)*(1-follow);}
   return x;
  }
 }
}
