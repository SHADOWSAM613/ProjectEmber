using UnityEngine;
using P=UnityEngine.Vector3;
namespace Ember.Roam {
 public sealed partial class Ink {
  // Screen plane for the fixed 57 degree camera. Each brush stroke has its own depth.
  static readonly P rise31=new P(0,.544639f,.838671f),near31=new P(0,.838671f,-.544639f);
  P foot31;float size31,flip31,depth31,cos31,sin31;
  P To31(V q){
   float h=q.z-1;
   return foot31+X*((q.x*cos31-h*sin31)*size31*flip31)+rise31*((1+q.x*sin31+h*cos31)*size31)+near31*depth31;
  }
  void Brush(V a,V b,float r,float s,int tint){
   depth31+=.0018f;
   V n=(b-a).Unit.Side;
   Quad(To31(a-n*r),To31(a+n*r),To31(b+n*s),To31(b-n*s),tint);
  }
  void Rim(V a,V b,float r,float s,int tint){
   V d=(b-a).Unit*.025f;
   Brush(a-d,b+d,r+.033f,s+.027f,0x130f21);Brush(a,b,r,s,tint);
  }
  void Steel31(V h,V axis,float reach,int metal,bool pole){
   V n=axis.Side;
   Rim(h-axis*(pole?.75f:.21f),h+axis*(pole?reach*.72f:.12f),.044f,.039f,0x772a2b);
   Brush(h-n*.17f,h+n*.17f,.039f,.031f,Gold);
   V basePt=h+axis*(pole?reach*.68f:.09f),end=h+axis*reach+n*(pole?0:.105f);
   Rim(basePt,end,pole?.105f:.068f,.009f,metal);
   Brush(basePt+n*.035f,end,.022f,.001f,0xffffe1);
  }
  float gait31,blend31,last31,moveX32,moveY32,side32=1;V prev31;Road owner31;
  public void Paper31(Road a,Foe f,int coat){
   bool hero=f==null;
   DancerPose q=hero?DancerPose.Read(a):default;
   int role=hero?-1:f.type;
   V world=hero?a.pos:f.p,dir=hero?(a.roll>0?a.dash:a.face):f.dir;
   if(dir.Len<.1f)dir=new V(-1,0);
   if(hero){
    if(owner31!=a){owner31=a;gait31=blend31=0;prev31=world;last31=a.time;moveX32=moveY32=0;side32=1;}
    float dt=a.time-last31,ds=(world-prev31).Len;
    if(dt>0){
     float step=ds<1.1f&&a.roll<=0?ds:0;
     if(step>.0001f){
      V travel=(world-prev31).Unit;
      moveX32=travel.x;moveY32=travel.z;
     }
     gait31+=step*3.18f;blend31+=(Mathf.Clamp01(step/(dt*4))-blend31)*Mathf.Clamp01(dt*23);
     prev31=world;last31=a.time;
    }
   }
   float turn=hero&&a.roll>0?-6.283185f*(1-a.roll/.245f):0;
   cos31=Mathf.Cos(turn);sin31=Mathf.Sin(turn);
   size31=hero?1.1f:role==7?1.36f:role==3?1.04f:role==5?.72f:.81f;
   if(hero&&Mathf.Abs(dir.x)>.14f)side32=dir.x<0?-1:1;
   flip31=hero?side32:dir.x<0?-1:1;foot31=At(world,.065f);depth31=hero?1.52f:.58f;
   float wind=hero?0:f.wind>0?Mathf.Clamp01(1-f.wind/f.duration):0;
   float push=hero?q.drive:wind*.55f,tuck=q.tuck;
   float gait=hero?gait31:a.time*13+f.id;
   float amp=hero?blend31*(1-tuck):f.active&&f.wind<=0?.65f:0;
   float stride=Mathf.Sin(gait)*amp;
   V belt=new V(-.05f,.81f-.1f*Mathf.Abs(stride)-q.dip+tuck*.44f);
   V shoulder=belt+new V(.08f+.33f*push+.08f*amp,.54f-.23f*tuck);
   V head=shoulder+new V(.05f,.275f);
   int dark=0x211a31,trim=hero?0xff462a:Gold,light=hero?0x61ffe0:Ivory;
   if(hero)coat=a.immune>0?Ivory:0x0caaa7;
   V tail=shoulder+new V(-.73f-.23f*amp,.1f*Mathf.Sin(a.time*11)-.1f);
   if(hero||role==7){
    Rim(head,tail,.14f,.19f,dark);
    Brush(tail,tail+new V(-.57f,.19f),.19f,0,dark);
    Rim(shoulder,tail,.12f,.073f,trim);
    Brush(tail,tail+new V(-.6f,-.22f*Mathf.Cos(a.time*9)),.088f,.002f,trim);
   }
   for(int j=-1;j<=1;j+=2){
    float lift=Mathf.Max(0,j*Mathf.Cos(gait))*amp;
    float walkX=hero?moveX32*flip31:1;
    float walkY=hero?moveY32:0;
    V toe=new V(j*(.23f+.19f*push)+stride*j*.38f*walkX,.08f+.29f*lift+.24f*walkY*j*stride);
    toe=toe*(1-tuck)+(belt+new V(.26f*j,-.28f))*tuck;
    V knee=(toe+belt)*.5f+new V(.13f+.18f*lift,.06f);
    Rim(belt,knee,.168f,.109f,j<0?dark:0x343048);
    Rim(knee,toe,.102f,.057f,dark);
    Brush(knee,toe,.036f,.01f,coat);
    Rim(toe-new V(.055f,0),toe+new V(.19f,.012f),.062f,.036f,0x372237);
    Brush(toe,toe+new V(.18f,.018f),.022f,.009f,Gold);
   }
   V back=belt+new V(-.53f-.19f*amp,-.35f+.15f*stride);
   Rim(belt,back,.23f,.02f,coat);Brush(belt,back,.047f,.003f,Gold);
   Rim(belt,shoulder,.17f,role==3?.41f:.263f,coat);
   Brush(shoulder-new V(.14f,0),belt+new V(.09f,0),.095f,.048f,dark);
   Brush(belt-new V(.21f,0),belt+new V(.22f,.04f),.06f,.034f,trim);
   if(hero){
    Brush(belt-new V(.07f,0),back+new V(.02f,.05f),.078f,.004f,0x105063);
    Brush(belt-new V(.08f,.01f),back+new V(-.1f,.125f),.032f,.001f,0x2eeac0);
    Brush(shoulder-new V(.16f,.045f),belt-new V(.105f,0),.08f,.023f,0x095163);
    Brush(shoulder+new V(.144f,0),belt-new V(.04f,0),.036f,.01f,Gold);
    Brush(tail,tail+new V(-.46f,.09f),.057f,.001f,0x96142c);
    Brush(shoulder,tail,.024f,.005f,0xffad58);
    Rim(shoulder,head,.104f,.11f,dark);
    depth31+=.002f;
    V mid=head+new V(-.008f,.052f);
    int first=v.Count;
    Quad(To31(mid+new V(-.338f,-.339f)),To31(mid+new V(.338f,-.339f)),
         To31(mid+new V(.338f,.337f)),To31(mid+new V(-.338f,.337f)),Ivory);
    shade[first]=new Color32(0,0,0,0);shade[first+1]=new Color32(255,0,0,0);
    shade[first+2]=new Color32(255,255,0,0);shade[first+3]=new Color32(0,255,0,0);
    Rim(shoulder-new V(.18f,0),shoulder+new V(.21f,.024f),.083f,.064f,trim);
   }else{
   Rim(head-new V(.06f,.22f),head+new V(0,.2f),.19f,.223f,dark);
   Rim(head+new V(.075f,.126f),head+new V(.12f,-.202f),.191f,.056f,hero?Ivory:0xf5c998);
   Brush(head+new V(-.04f,.023f),head+new V(.21f,-.034f),.045f,.017f,0x21142a);
   Brush(head+new V(.12f,.01f),head+new V(.2f,0),.025f,.01f,Red);
   Brush(head+new V(.01f,.18f),head+new V(.12f,.052f),.047f,.01f,trim);
   Rim(shoulder-new V(.18f,0),shoulder+new V(.21f,.024f),.083f,.064f,trim);
   if(role==7||role==3||hero)for(int j=-1;j<=1;j+=2)
    Brush(head+new V(-.114f,.105f),head+new V(-.24f+j*.143f,role==7?.64f:.35f),.074f,0,Gold);
   }
   int w=hero?a.weapon:role==2||role==4?2:role==5?1:0;
   float restAngle=(w==2?.13f:w==1?-.57f:-.32f)*flip31;
   float offset=q.yaw-(w==0?54:w==1?69:36);
   float angle=hero?restAngle+offset*.0174533f*flip31:wind*1.6f;
   if(hero&&q.style<0)angle=restAngle;
   float ca=Mathf.Cos(angle),sa=Mathf.Sin(angle);
   V axis=new V((dir.x*ca-dir.z*sa)*flip31,(dir.z*ca+dir.x*sa)*.84f).Unit;
   float swing=hero?stride*(1-push):0;
   V grip=shoulder+new V(.22f+push*.18f-swing*.12f,-.22f+.07f*Mathf.Abs(swing))+axis*.24f;
   if(hero&&w==0)grip=grip+new V(-.31f,-.16f)*q.draw;
   if(hero&&w==2)grip=grip+axis*(push*.14f);
   for(int j=-1;j<=1;j+=2){
    V wrist=j==1?grip:w>=2?grip-axis*.42f:shoulder+new V(-.36f+.19f*stride,-.32f+.15f*push);
    V top=shoulder+new V(j*.134f,0),elbow=(top+wrist)*.5f+new V(-.09f,-.166f+.075f*push);
    Rim(top,elbow,.14f,.115f,coat);Rim(elbow,wrist,.104f,.068f,dark);
    Brush(elbow,wrist,.042f,.021f,light);
    if(j==1&&w>=3){
     V side=axis.Side,tip=wrist+axis*(w==5?.68f:1.2f);
     Rim(wrist-axis*.51f,tip,.076f,.062f,0x712c48);
     if(w==3){
      Rim(tip-side*.38f,tip+side*.38f,.28f,.22f,0xe65b32);
      Brush(tip-side*.26f,tip+side*.28f,.116f,.1f,Gold);
      Brush(tip-side*.35f-axis*.22f,tip-side*.35f+axis*.22f,.045f,.045f,Ivory);
     }else if(w==4){
      V hook=tip+side*.57f-axis*.22f;
      Rim(tip-axis*.12f,hook,.19f,.12f,0xc089ff);
      Rim(hook,tip+side*.82f-axis*.91f,.12f,0,Ivory);
     }else{
      for(int m=-1;m<=1;m+=2){
       V end=tip+side*(m*.68f)-axis*.39f;
       Rim(tip,end,.11f,.043f,Jade);
       Brush(end,wrist-axis*.23f,.017f,.017f,Ivory);
      }
      if(a.ammo>0)Brush(wrist,tip+axis*.41f,.04f,.02f,Gold);
     }
    }else if(j==1||w==1)Steel31(wrist,j==1?axis:new V(-axis.x,-axis.z),w==2?1.68f:w==1?.77f:1.14f,light,w==2);
   }
   if(role==1||role==6){
    for(int j=-1;j<=1;j+=2)Brush(grip,grip+new V(-.22f,j*.53f),.063f,.017f,Gold);
   }
  }
 }
}
