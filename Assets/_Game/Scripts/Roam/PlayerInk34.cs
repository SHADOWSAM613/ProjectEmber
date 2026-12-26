using UnityEngine;
namespace Ember.Roam {
 public sealed partial class Ink {
  const int Pine34=0x146270,Sea34=0x16b3a6,Night34=0x192039,Fire34=0xee3545;
  Road track34;V previous34,travel34;float clock34,phase34,pace34,hurt34,land34,side34=1,aim34;
  int knocks34;bool rolled34;
  public float blade34,breath34,recoil34,step34,fold34,reach34,tilt34;
  static V Blend34(V x,V y,float k)=>x+(y-x)*k;
  static float Smooth34(float k){k=Mathf.Clamp01(k);return k*k*(3-2*k);}
  static V Polar34(float angle)=>new V(Mathf.Cos(angle),Mathf.Sin(angle));
  static V Solve34(V root,V tip,float length,float sign){
   V line=tip-root;
   return (root+tip)*.5f+line.Unit.Side*(sign*Mathf.Sqrt(Mathf.Max(0,length*length-.25f*line.Dot(line))));
  }
  void Leg34(V hip,V ankle,int j,float lift){
   V knee=Solve34(hip,ankle,.449f,1);
   int fabric=j>0?0x7b514a:0x473448;
   Rim(hip,knee,.153f,.128f,fabric);
   V pleat=Blend34(hip,knee,.64f);
   Oval34(pleat,.146f,.156f,fabric);
   Brush(hip+new V(.084f,-.043f),knee+new V(.096f,.061f),.062f,.038f,j>0?0xe49963:0x975344);
   Brush(hip+new V(.067f,-.065f),pleat+new V(.034f,0),.024f,.01f,j>0?0xffcf84:0xd07c53);
   Brush(knee+new V(-.086f,.114f),knee+new V(.097f,.03f),.025f,.008f,0x432638);
   Brush(hip+new V(.064f,0),knee+new V(.059f,0),.04f,.016f,j>0?0xd58352:0x975448);
   Brush(hip+new V(-.022f,-.085f),Blend34(hip,knee,.86f),.052f,.004f,0x1c2238);
   Oval34(knee,.105f,.089f,Night34);
   Rim(knee,ankle,.082f,.043f,Night34);
   Brush(ankle+new V(.006f,.003f),ankle+new V(.18f,-.027f),.046f,.017f,0x854133);
   Brush(knee,knee+(ankle-knee)*.24f,.087f,.077f,j>0?Pine34:0x163645);
   Brush(knee+(ankle-knee)*.3f,knee+(ankle-knee)*.37f,.077f,.071f,Brass34);
   V toe=ankle+new V(.195f,-.035f-.035f*lift);
   Rim(ankle-new V(.045f,0),toe,.062f,.031f,0x241934);
   Brush(ankle-new V(.035f,.049f),toe-new V(0,.021f),.014f,.015f,0xe7aa5a);
  }
  void Arm34(V shoulder,V hand,bool front){
   V delta=hand-shoulder;
   float elbowArc=Mathf.Sqrt(Mathf.Max(.002f,.1156f-.25f*delta.Dot(delta)));
   V elbow=(shoulder+hand)*.5f+new V(-.86f,-.64f-.68f*delta.x).Unit*elbowArc;
   Rim(shoulder,elbow,.117f,.065f,front?Sea34:Pine34);
   Brush(shoulder+(elbow-shoulder)*.28f,elbow,.063f,.04f,front?Pine34:Night34);
   Rim(elbow,hand,.08f,.05f,0x282439);
   Brush(elbow,Blend34(elbow,hand,.62f),.066f,.042f,front?0xc58656:0x793b42);
   Brush(Blend34(elbow,hand,.62f),Blend34(elbow,hand,.73f),.066f,.065f,Gold);
  }
  void Face34(V o,float breeze,float hurt){
   V H(float x,float y)=>o+new V(x,y);
   Oval34(H(-.116f,.169f),.104f,.102f,Outline34);
   Brush(H(-.22f,.09f),H(-.092f,.188f),.026f,.03f,Brass34);
   Stroke34(H(-.18f,.13f),H(-.32f,.22f+breeze),H(-.389f,.084f+breeze),.08f,.001f,Night34);
   Oval34(o,.207f,.228f,Outline34);
   Oval34(H(.055f,-.007f),.14f,.176f,hurt>.52f?Ivory:0xffcb8c);
   Q34(H(-.098f,-.008f),H(.204f,-.019f),H(.127f,-.173f),H(-.036f,-.19f),0x292340);
   Brush(H(.034f,-.046f),H(.182f,-.026f),.017f,.009f,Pine34);
   Brush(H(.04f,.064f),H(.185f,.017f),.021f,.011f,Outline34);
   Brush(H(.084f,.023f),H(.164f,.009f),.012f,.005f,Ivory);
   Brush(H(.129f,.024f),H(.129f,-.006f),.012f,.01f,Outline34);
   Stroke34(H(-.138f,.047f),H(-.045f,.252f),H(.248f,.11f),.103f,.032f,Night34);
   Brush(H(-.102f,.08f),H(.035f,-.082f),.087f,.001f,Outline34);
   Brush(H(.073f,.166f),H(.036f,.002f),.049f,.001f,Night34);
   Brush(H(-.195f,.064f),H(-.048f,.155f),.022f,.013f,Sea34);
   Brush(H(-.179f,.139f),H(-.247f,.04f),.041f,.002f,0x2b314f);
   Brush(H(-.056f,.2f),H(.199f,.145f),.022f,.004f,0x53627d);
   Brush(H(-.08f,.176f),H(.125f,.157f),.025f,.002f,0x53627d);
  }
  void Hero34(Road a){
   var q=rendered;int w=a.weapon;
   bool fresh=track34!=a;
   if(fresh){
    track34=a;previous34=a.pos;clock34=a.time;travel34=new V(1,0);
    aim34=phase34=pace34=hurt34=land34=0;side34=1;rolled34=false;knocks34=a.knocks;
   }
   float dt=Mathf.Max(0,a.time-clock34);
   bool roll=a.roll>0;
   if(dt>0){
    V delta=a.pos-previous34;
    float dist=delta.Len;
    if(roll||rolled34||dist>dt*8.1f)dist=0;
    if(dist>.0001f)travel34=Blend34(travel34,delta.Unit,Mathf.Clamp01(dt*22));
    phase34+=dist*2.85f;
    pace34+=(Mathf.Clamp01(dist/(dt*5.6f))-pace34)*Mathf.Clamp01(dt*17);
    hurt34=Mathf.Max(0,hurt34-dt);land34=Mathf.Max(0,land34-dt);
    if(rolled34&&!roll)land34=.13f;
    if(knocks34!=a.knocks){hurt34=.22f;knocks34=a.knocks;}
    previous34=a.pos;clock34=a.time;
   }
   float cycle=roll?Mathf.Clamp01(1-a.roll/.245f):0;
   float fold=fold34=roll?Mathf.Sin(cycle*3.14159f):0;
   float land=land34/.13f;
   float pain=recoil34=hurt34>0?Mathf.Sin(Mathf.Sqrt(Mathf.Clamp01(1-hurt34/.24f))*3.14159f):0;
   if(!roll&&Mathf.Abs(a.face.x)>.12f)side34=a.face.x<0?-1:1;
   float target=(float)System.Math.Atan2(a.face.z*.84f,a.face.x*side34);
   if(!roll)aim34+=(target-aim34)*(q.style>=0?1:Mathf.Clamp01(dt*22));
   float spin=-6.2831853f*Smooth34(cycle)*(a.dash.x*side34<-.1f?-1:1);
   cos31=Mathf.Cos(spin);sin31=Mathf.Sin(spin);flip31=side34;
   foot31=At(a.pos,.055f)-rise31*(fold*.28f);size31=1.12f;depth31=1.55f;
   float stride=step34=Mathf.Sin(phase34)*pace34*(1-fold),lift=Mathf.Cos(phase34)*pace34*(1-fold);
   float breath=breath34=Mathf.Sin(a.time*3.55f)*.022f*(1-pace34);
   float drive=q.drive*(1-fold),turn=q.turn*.00125f;
   float sink=q.dip*.58f+land*.105f+pain*.087f;
   V hip=new V(-.045f+.121f*drive-.07f*pain,.935f-.055f*Mathf.Abs(stride)-sink+.2f*breath+.082f*fold);
   float lean=tilt34=(w==3?.02f:w==5?.131f:.085f)+.163f*pace34*travel34.x*side34+.178f*drive-.226f*pain+.09f*fold;
   V chest=hip+new V(lean,.536f+breath-.22f*fold-.062f*drive);
   V head=chest+new V(.053f+.114f*fold-.036f*pain,.25f-.19f*fold+.27f*breath);
   Cloth34A(a,chest+new V(-.128f,.074f),dt,fresh,fold,pain,drive);
   for(int j=-1;j<=1;j+=2){
    float up=Mathf.Max(0,j*lift);
    V ankle=new V(j*((.246f-.185f*pace34)+.12f*drive+(w==3?.067f:0))+stride*j*.449f*travel34.x*side34,.104f+.296f*up+.056f*j*stride*travel34.z);
    ankle=Blend34(ankle,hip+new V(j*.128f,-.223f),fold);
    V root=hip+new V(j*.073f,0);
    if((ankle-root).Len>.892f)ankle=root+(ankle-root).Unit*.892f;
    Leg34(root,ankle,j,up);
   }
   // Animate a weapon-specific arc through the aim vector on the existing contact tick.
   float neutral=w==0?-.27f:w==1?-.55f:w==2?.095f:w==3?.68f:w==4?.21f:.03f;
   float arc=neutral,backAngle=-2.7f+.22f*stride;
   if(q.style>=0){
    int s=q.style%4;
    float lead=Mathf.Max(.001f,a.full-a.lockTime+a.wind);
    float pre=Smooth34((1-a.wind/lead)/.62f);
    float strike=Smooth34(1-a.wind/(.38f*lead));
    float follow=Smooth34(-a.wind/.102f);
    float returnBlend=Smooth34((-a.wind-.105f)/Mathf.Max(.05f,a.full-lead-.105f));
    bool line=w==5||w==2&&s!=2||w==4&&s==3||q.style==3;
    float sign=s==1?-1:1;
    float windAngle=line?(w==5?.09f:-.26f):sign*(w==3?1.38f:w==4?1.15f:.96f);
    float finish=line?(w==5?.17f:-.075f):-sign*(s==2?1.25f:.82f);
    if(q.style==3){windAngle=-.94f;finish=.62f;}
    if(q.style==7){windAngle=1.35f;finish=-4.93f;follow=Smooth34(-a.wind/.238f);returnBlend=Smooth34((-a.wind-.238f)/.13f);}
    arc=((neutral+(windAngle-neutral)*pre)*(1-strike)+finish*follow)*(1-returnBlend)+(q.style==7?neutral-6.2831853f:neutral)*returnBlend;
    if(w==1)backAngle+=(s==3?-6.2831853f*follow:sign*.98f*pre*(1-returnBlend));
   }
   float theta=aim34+arc+.055f*stride+.083f*pain;
   theta+=(float)System.Math.Atan2(Mathf.Sin(-1.17f-theta),Mathf.Cos(-1.17f-theta))*fold;
   blade34=theta;V axis=Polar34(theta);
   V aim=Polar34(aim34);
   V pivot=chest+new V(.235f+.1f*drive-.102f*stride,-.245f+.091f*drive+.035f*lift)+aim*(.067f*drive)-new V(.176f,.08f)*q.draw;
   pivot=Blend34(pivot,hip+new V(.245f,.074f),fold);
   float reachScale=1-.75f*fold;
   float gap=(w==5?.297f:.387f)*reachScale;
   V hand=w>=2?pivot+axis*(gap*.5f):pivot+axis*.114f;
   V back=w>=2?hand-axis*gap:chest+new V(-.252f+.223f*stride-.13f*drive,-.314f+.13f*drive);
   if(w<2)back=Blend34(back,hip+new V(.12f,.14f),fold);
   V rear=chest+new V(-.076f,0),front=chest+new V(.072f+.077f*Mathf.Sin(turn*10),-.025f);
   // Translate both grips together so the front arm never stretches off the stock.
   for(int k=0;k<2;k++){
    V span=k==0?hand-front:back-rear;
    if(span.Len>.673f){
     V correction=span.Unit*(span.Len-.673f);
     if(w>=2||k==0)hand=hand-correction;
     if(w>=2||k==1)back=back-correction;
    }
   }
   reach34=Mathf.Max((back-rear).Len,(hand-front).Len);
   Arm34(rear,back,false);

   if(w==1)Weapon34(1,back,Polar34(backAngle),reachScale,0,-1);
   V hem=hip+new V(-.258f-.092f*pace34,-.33f+.064f*stride+.1f*fold);
   Stroke34(hip,hip+new V(-.178f,-.178f),hem,.12f,.032f,0x263053);
   Brush(hem,hip+new V(-.024f,-.053f),.039f,.016f,Brass34);
   Rim(hip,chest,.139f,.245f,pain>.66f?0xffbe8c:Pine34);
   Brush(chest+new V(-.129f,.015f),hip+new V(-.09f,0),.085f,.045f,Sea34);
   Brush(chest+new V(.157f,.032f),hip+new V(-.036f,0),.084f,.04f,Night34);
   Brush(chest+new V(.077f,.063f),hip+new V(-.093f,0),.025f,.009f,Edge34);
   Brush(hip-new V(.177f,0),hip+new V(.184f,.052f),.063f,.047f,0x8f2434);
   Oval34(hip+new V(.052f,.029f),.055f,.055f,Gold);
   Brush(hip+new V(.13f,-.02f),hip+new V(.025f-.064f*stride,-.314f),.054f,.016f,Fire34);
   Brush(hip+new V(.06f,-.052f),hip+new V(-.048f,-.197f),.025f,.006f,Gold);
   Face34(head,.059f*Mathf.Sin(a.time*10),pain);
   Stroke34(chest+new V(-.213f,.108f),chest+new V(.047f,-.133f),chest+new V(.198f,.074f),.075f,.066f,0x8b1839);
   Stroke34(chest+new V(-.214f,.108f),chest+new V(.039f,-.04f),chest+new V(.215f,.098f),.076f,.043f,Fire34);
   Stroke34(chest+new V(-.18f,.153f),chest+new V(.035f,.027f),chest+new V(.207f,.114f),.012f,.009f,0xff9756);
   Arm34(front,hand,true);
   Weapon34(w,hand,axis,reachScale,w==3?a.charge:drive,1);
   Brush(hand+new V(-.038f,-.01f),hand+new V(.038f,.01f),.06f,.06f,Outline34);
   Oval34(back,.063f,.066f,0x812637);
   Oval34(hand,.065f,.061f,Brass34);
   Brush(hand+new V(-.04f,.02f),hand+new V(.038f,.021f),.015f,.016f,Edge34);
  }
 }
}
