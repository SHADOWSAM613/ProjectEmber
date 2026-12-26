using UnityEngine;
namespace Ember.Roam {
 public sealed partial class Ink {
  // Two independent chains, in camera-plane space relative to the collar.
  // A damped angular spring follows the neighbour. Reconstructing from angles
  // conserves each link length even on reversal, roll or a large delta.
  sealed class Ribbon34A {
   readonly float[] angle,speed;
   readonly V[] points,edge;
   readonly int n;readonly float link;readonly bool shortTail;
   public V tip;public float lag,stretch;
   public Ribbon34A(int links,float length,bool second){
    n=links;link=length/n;shortTail=second;
    angle=new float[n];speed=new float[n];points=new V[n+1];edge=new V[n+1];
   }
   static float Diff(float a)=> (float)System.Math.Atan2(Mathf.Sin(a),Mathf.Cos(a));
   public void Draw(Ink ink,V root,float dt,float t,bool reset,float run,float fold,float hurt,float swing,V acceleration,V travel){
    float side=ink.side34;
    float start=shortTail?1.23f:.65f;
    if(reset)for(int i=0;i<n;i++){
     angle[i]=side>0?-3.141593f+start+.55f*i/n:-start-.55f*i/n;
     speed[i]=0;
    }
    float h=Mathf.Min(.1f,dt);
    int steps=System.Math.Max(1,Mathf.CeilToInt(h*120));
    h/=steps;
    if(dt>0)for(int b=0;b<steps;b++){
     for(int i=0;i<n;i++){
      float f=(i+.5f)/n;
      float wave=Mathf.Sin(4.6f*t-4.7f*f+(shortTail?2.15f:0))*(.115f+.27f*run);
      float drop=start+.59f*f+wave-.79f*run+.4f*fold-.61f*hurt-.57f*swing;
      drop=Mathf.Max(-.39f,Mathf.Min(1.51f,drop));
      V target=new V(-side*Mathf.Cos(drop),-Mathf.Sin(drop));
      target=target-travel*(run*.56f)-acceleration*((.41f+.48f*f)*(1-fold));
      target.z+=.19f*run+.1f*Mathf.Sin(t*10-5*f)*run;
      float desired=(float)System.Math.Atan2(target.z,target.x);
      float neighbour=i==0?desired:angle[i-1];
      float pull=Diff(desired-angle[i]);
      float stiffness=shortTail?34f:29f;
      float driver=i==0?pull:.39f*pull+.61f*Diff(neighbour-angle[i]);
      float accel=stiffness*stiffness*driver-(1.52f-.29f*f)*stiffness*speed[i];
      speed[i]=Mathf.Max(-15,Mathf.Min(15,speed[i]+accel*h));
      angle[i]=Diff(angle[i]+speed[i]*h);
      if(i>0)angle[i]=angle[i-1]+Mathf.Max(-.47f,Mathf.Min(.47f,Diff(angle[i]-angle[i-1])));
     }
    }
    points[0]=root;stretch=0;
    float len=link*(1-.53f*fold);
    for(int i=0;i<n;i++){
     V axis=Polar34(angle[i]);
     // Invert the figure roll and reflection, keeping gravity vertical on screen.
     float x=axis.x*side;
     V local=new V(x*ink.cos31+axis.z*ink.sin31,axis.z*ink.cos31-x*ink.sin31);
     points[i+1]=points[i]+local*len;
     stretch=Mathf.Max(stretch,Mathf.Abs((points[i+1]-points[i]).Len-len));
    }
    V p=points[n]-root;
    tip=new V((p.x*ink.cos31-p.z*ink.sin31)*side,p.x*ink.sin31+p.z*ink.cos31);
    lag=Diff(angle[n-1]-angle[0]);
    for(int i=0;i<=n;i++){
     float f=i/(float)n;
     V tangent=points[i<n?i+1:n]-points[i>0?i-1:0];
     float width=(shortTail?.062f:.091f)*(1-.61f*f+.16f*Mathf.Sin(f*5.2f+t*4))*(1-.48f*fold);
     edge[i]=tangent.Unit.Side*width;
    }
    for(int i=0;i<n;i++){
     V a=points[i],b=points[i+1],u=edge[i],v=edge[i+1];
     if(i==n-1)b=b+(b-a).Unit*.024f;
     ink.Q34(a-u,a+u,b+v,b-v,shortTail?0x741737:0xb21e3b);
     ink.Q34(a-u,a+u*.37f,b+v*.37f,b-v,shortTail?0xe33a40:0xff5037);
     ink.Q34(a-u,a-u*.72f,b-v*.72f,b-v,i==n-2?0xffdc87:shortTail?0xff7054:0xff9260);
    }
   }
  }
  readonly Ribbon34A long34A=new Ribbon34A(9,1.04f,false),short34A=new Ribbon34A(6,.67f,true);
  V prevSpeed34A,root34A,clothWorld34A;
  float lastDrive34A;
  public V MainTip34A=>long34A.tip;
  public V OtherTip34A=>short34A.tip;
  public float TailLag34A=>long34A.lag;
  public float Stretch34A=>Mathf.Max(long34A.stretch,short34A.stretch);
  void Cloth34A(Road a,V root,float dt,bool fresh,float fold,float pain,float drive){
   V world=a.pos-clothWorld34A;
   V rootOffset=new V((root.x*cos31-(root.z-1)*sin31)*side34,root.x*sin31+(root.z-1)*cos31);
   V movement=new V(world.x,world.z*.84f);
   V change=rootOffset-root34A;
   if(fresh||movement.Len>1.35f){
    prevSpeed34A=default;lastDrive34A=drive;fresh=true;movement=change=default;
   }
   V speed=dt>0?(movement+change*.42f)*(1/(dt*6.9f)):prevSpeed34A;
   if(speed.Len>1.6f)speed=speed.Unit*1.6f;
   V accel=speed-prevSpeed34A;
   float sweep=drive*.58f+Mathf.Max(-.76f,Mathf.Min(.76f,(drive-lastDrive34A)*4));
   if(dt>0||fresh){clothWorld34A=a.pos;root34A=rootOffset;lastDrive34A=drive;prevSpeed34A=speed;}
   V travel=travel34;
   if(a.roll>0)travel=a.dash;
   float run=Mathf.Max(pace34,fold);
   short34A.Draw(this,root,dt,a.time,fresh,run,fold,pain,sweep,accel,travel);
   long34A.Draw(this,root,dt,a.time,fresh,run,fold,pain,sweep,accel,travel);
  }
 }
}
