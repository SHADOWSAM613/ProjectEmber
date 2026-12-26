using UnityEngine;
namespace Ember.Roam {
 public sealed partial class Ink {
  const int Outline34=0x0b1021,Brass34=0xe5983e,Edge34=0xfff1b4,Glow34=0x70fff1;
  // All points use the same local screen plane as the joint rig.
  void Q34(V a,V b,V c,V d,int tint){
   depth31+=.0011f;
   Quad(To31(a),To31(b),To31(c),To31(d),tint);
  }
  void Oval34(V center,float rx,float ry,int color){
   for(int i=0;i<5;i++){
    float p=i*.62831853f,q=p+.62831853f;
    float x=rx*Mathf.Cos(p),y=ry*Mathf.Sin(p),u=rx*Mathf.Cos(q),v0=ry*Mathf.Sin(q);
    Q34(center+new V(x,y),center+new V(u,v0),center+new V(u,-v0),center+new V(x,-y),color);
   }
  }
  void Stroke34(V a,V b,V c,float r,float end,int col,int steps=5){
   V last=a,normal=(b-a).Unit.Side*r;
   for(int j=1;j<=steps;j++){
    float t=j/(float)steps,k=1-t;
    V next=a*(k*k)+b*(2*t*k)+c*(t*t);
    V width=((b-a)*k+(c-b)*t).Unit.Side*(r+(end-r)*t);
    Q34(last-normal,last+normal,next+width,next-width,col);
    normal=width;last=next;
   }
  }
  void Weapon34(int w,V h,V axis,float scale,float kick,int hand){
   V d=axis*scale,b=d.Side*hand;
   V A(float x,float y=0)=>h+d*x+b*y;
   void Line(float x,float y,float u,float z,float r,float s,int color)=>Brush(A(x,y),A(u,z),r*scale,s*scale,color);
   void Plate(float x,float y,float u,float z,float f,float g,float j,float k,int col)=>Q34(A(x,y),A(u,z),A(f,g),A(j,k),col);
   float heel=w<2?.24f:w==2?.94f:w==5?.52f:.73f;
   float end=w<2?.22f:w==5?.59f:w==2?1.35f:1.08f;
   Line(-heel,0,end,0,.075f,.058f,Outline34);
   Line(-heel,0,end,0,.046f,.031f,w==4?0x875f99:0x984335);
   Line(-heel,.037f,end,.028f,.01f,.013f,Edge34);
   Line(-heel-.065f,0,-heel+.072f,0,.018f,.074f,Brass34);
   for(int j=0;j<3;j++){float x=end-.09f-j*.071f;Line(x,-.046f,x+.025f,.045f,.013f,.012f,Gold);}
   if(w==0){
    // Narrow spine, rising belly, split crescent guard.
    Stroke34(A(.17f),A(1.15f,-.055f),A(1.75f,.31f),.123f,.016f,Outline34,8);
    Stroke34(A(.19f),A(1.15f,-.055f),A(1.74f,.305f),.093f,.002f,0x429fb4,8);
    Stroke34(A(.21f,-.055f),A(1.31f,-.085f),A(1.74f,.305f),.027f,.004f,0xe2ffff,8);
    Line(.19f,.052f,1.14f,.077f,.022f,.002f,Glow34);
    Plate(.14f,-.18f,.25f,-.24f,.24f,.1f,.12f,.15f,Brass34);
    Line(.15f,.11f,.38f,.25f,.059f,.002f,Edge34);
    Line(.17f,-.015f,.25f,.022f,.048f,.034f,0xfe3440);
   }else if(w==1){
    Plate(.11f,-.12f,.67f,-.17f,1.06f,.18f,.35f,.13f,Outline34);
    Plate(.18f,-.065f,.64f,-.122f,1,.15f,.34f,.092f,hand>0?0x20cfcf:0xde5864);
    Plate(.19f,-.085f,.66f,-.136f,1,.15f,.63f,-.049f,0xfff6d5);
    Line(.18f,0,.76f,.045f,.043f,.004f,Outline34);
    Line(.13f,-.165f,.16f,.17f,.035f,.07f,Gold);
    Line(.16f,.16f,.36f,.24f,.055f,.001f,Edge34);
   }else if(w==2){
    Plate(1.15f,0,1.48f,.18f,2.18f,0,1.48f,-.18f,Outline34);
    Plate(1.26f,0,1.49f,.139f,2.13f,0,1.49f,-.13f,0x41bcc9);
    Plate(1.26f,0,1.54f,0,2.13f,0,1.49f,-.13f,Ivory);
    Line(1.31f,0,1.91f,0,.038f,.002f,InkBlue);
    for(int j=-1;j<=1;j+=2)Line(1.35f,0,1.16f,j*.2f,.053f,.002f,Gold);
    Line(1.2f,0,.8f,-.21f,.084f,.035f,0xff3743);
    Line(.82f,-.196f,.53f,-.12f,.039f,.002f,Red);
    Line(-.87f,0,-1.14f,0,.077f,.001f,Ivory);
   }else if(w==3){
    // Forged wedge, counter-pick, split central socket.
    Plate(.74f,-.4f,1.38f,-.4f,1.29f,.25f,.87f,.25f,Outline34);
    Plate(.8f,-.32f,1.33f,-.32f,1.245f,.21f,.91f,.21f,0xb74632);
    Plate(.78f,-.29f,1.35f,-.29f,1.42f,-.45f,.71f,-.45f,Brass34);
    Line(.72f,-.44f,1.41f,-.44f,.032f,.032f,Edge34);
    Plate(.9f,.17f,1.25f,.17f,1.53f,.52f,1.06f,.365f,0xfb9037);
    Line(1.06f,.36f,1.53f,.52f,.044f,.002f,Ivory);
    Plate(.83f,0,1.06f,.19f,1.31f,0,1.06f,-.24f,Outline34);
    Plate(.95f,0,1.06f,.11f,1.2f,0,1.06f,-.13f,kick>.3f?Ivory:Gold);
    Line(.71f,-.085f,.71f,.085f,.03f,.03f,Gold);
   }else if(w==4){
    Stroke34(A(1.01f,-.17f),A(1.64f,1.06f),A(.21f,.83f),.177f,.018f,Outline34,10);
    Stroke34(A(1.01f,-.15f),A(1.64f,1.06f),A(.23f,.83f),.144f,.002f,0xa17ade,10);
    Stroke34(A(.93f,-.12f),A(1.51f,.93f),A(.23f,.83f),.045f,.002f,0xffecff,10);
    Line(1.04f,.06f,.68f,.33f,.09f,.002f,0xffba52);
    Line(1.08f,0,1.42f,-.22f,.075f,.002f,Edge34);
    Line(.93f,-.116f,1.09f,.134f,.04f,.057f,Gold);
    Line(-.63f,0,-.9f,-.16f,.063f,.005f,0xcb8fff);
   }else{
    for(int j=-1;j<=1;j+=2){
     V tip=A(.21f-.12f*kick,j*.65f);
     Stroke34(A(.55f),A(.73f,j*.43f),tip,.108f,.037f,Outline34);
     Stroke34(A(.55f),A(.73f,j*.43f),tip,.077f,.012f,Glow34);
     Brush(tip,A(-.23f+.19f*kick),.012f,.012f,Ivory);
     Line(.45f,j*.17f,.31f,j*.44f,.075f,.001f,Gold);
    }
    Line(-.4f,0,.81f,0,.13f,.078f,Outline34);
    Line(-.37f,0,.75f,0,.085f,.05f,0xb5512e);
    Line(-.25f,.067f,.94f,.067f,.019f,.015f,Edge34);
    Line(.76f,.067f,1.02f,.067f,.071f,.003f,Glow34);
    Plate(.02f,-.09f,.29f,-.07f,.24f,-.235f,.05f,-.24f,Brass34);
   }
  }
 }
}
