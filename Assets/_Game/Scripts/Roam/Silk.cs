using UnityEngine;
using P=UnityEngine.Vector3;
namespace Ember.Roam {
 public sealed partial class Ink {
  const int Silk=0x087e89, Snow=0xf4ffff, Shade=0x111a32, Marine=0x154258;
  static P Joint(P a,P b,P pole,float limb){
   P axis=b-a;
   P outDir=Vector3.ProjectOnPlane(pole,axis).normalized;
   return (a+b)*.5f+outDir*Mathf.Sqrt(Mathf.Max(.002f,limb*limb-axis.sqrMagnitude*.25f));
  }
  void Stream(P root,P axis,P side,float clock,float len,float width,int tint,float offset){
   P prev=root;float radius=width;
   for(int k=1;k<=8;k++){
    float t=k*.125f;
    P next=root-axis*(len*t)+side*(t*(offset+.21f*Mathf.Sin(5*t-8*clock)))-
     U*(.34f*t-.12f*Mathf.Sin(6*t-7*clock)*t);
    float w=width*(1-.84f*t);
    P edge=side+U*.38f;
    Quad(prev-edge*radius,prev+edge*radius,next+edge*w,next-edge*w,tint);
    Rod(prev+edge*radius,next+edge*w,.013f,.008f,Gold);
    radius=w;prev=next;
   }
  }
  void Edge(P grip,P axis,float length,float curve,int alloy){
   P lateral=P.Cross(U,axis).normalized;
   Rod(grip-axis*.32f,grip+axis*.16f,.045f,.054f,Shade);
   Rod(grip-axis*.34f,grip-axis*.27f,.064f,.05f,Gold);
   P start=grip+axis*.14f;
   Rod(start-lateral*.14f,start+lateral*.14f,.042f,.046f,Gold);
   P spine=start;
   for(int k=1;k<=6;k++){
    float u=k/6f;
    P next=start+axis*(u*length)+(lateral+U*.32f)*(curve*u*u);
    Rod(spine,next,.052f,k==6?.002f:.05f,alloy);
    Rod(spine-lateral*.043f,next-lateral*(k==6?0:.043f),.023f,.015f,Snow);
    spine=next;
   }
  }
  public int dancerVertices;
  public DancerPose rendered;
  void Dancer(Road a,float stride){
   int startCount=v.Count;var q=DancerPose.Read(a);rendered=q;
   P p=At(a.pos),d=At(a.roll>0?a.dash:a.face),side=P.Cross(U,d);
   P chest=Quaternion.AngleAxis(q.turn,U)*d,across=P.Cross(U,chest);
   float lunge=q.drive;
   P pelvis=p+U*(.86f-q.dip+.025f*Mathf.Abs(stride))-d*.08f;
   P neck=pelvis+U*(.6f-q.tuck*.29f)+d*(.055f+.27f*lunge+.45f*q.tuck);
   int coat=a.immune>0?Ivory:Silk;
   Arc(p+U*.04f,X,.45f,.024f,6.284f,Jade);
   for(int j=-1;j<=1;j+=2){
    P foot=p+side*(j*(.136f+.12f*lunge))+d*(j*(stride*.33f+.14f+.31f*lunge))+
     U*(.08f+Mathf.Max(0,stride*j)*.17f);
    P thigh=pelvis+side*(j*.106f);
    P knee=Joint(thigh,foot,d+side*(.38f*j),.46f);
    Rod(thigh,knee,.134f,.094f,Shade);Rod(knee,foot,.105f,.06f,Marine);
    Rod(knee,P.Lerp(knee,foot,.21f),.11f,.096f,Gold);
    Rod(foot-d*.081f,foot+d*.2f,.078f,.044f,Black);
    P hem=pelvis+side*(j*.135f);
    P tip=hem+side*(j*.18f)-U*.35f-d*(.24f+q.tuck*.31f+.08f*Mathf.Sin(a.time*8+j));
    Quad(hem-d*.16f,hem+d*.13f,tip+d*.22f,tip-d*.22f,Marine);
    Rod(hem+d*.13f,tip+d*.22f,.021f,.013f,Jade);
   }
   Rod(pelvis,neck,.148f,.254f,coat);
   Rod(pelvis,pelvis+U*.114f,.197f,.182f,Shade);
   Rod(pelvis+U*.088f,pelvis+U*.123f,.196f,.196f,Gold);
   P sash=pelvis+d*.14f+U*.13f;
   Rod(neck+across*.17f+chest*.08f,sash,.051f,.046f,Ivory);
   Rod(neck-across*.18f+chest*.08f,sash,.046f,.037f,Shade);
   P head=neck+U*.22f+d*.064f;
   Rod(head-U*.168f,head+U*.13f,.139f,.187f,Shade);
   Rod(head+d*.147f-U*.116f,head+d*.172f+U*.058f,.07f,.142f,Ivory);
   Rod(head+d*.228f-side*.095f,head+d*.228f+side*.095f,.025f,.021f,Black);
   Rod(head+U*.103f,head+U*.23f-d*.107f,.184f,.06f,Black);
   P knot=head+U*.22f-d*.11f;
   Rod(knot,knot+U*.12f,.083f,.057f,Gold);
   Rod(knot-side*.175f,knot+side*.18f,.022f,.016f,Ivory);
   Stream(knot,-U*.016f+d*.75f,side,a.time,.75f,.082f,Shade,-.1f);
   Stream(neck,d,side,a.time,1.23f+.51f*lunge,.091f,Jade,-.2f);
   Stream(neck,d,side,a.time+.35f,.91f+.37f*lunge,.058f,0x21a4bb,.4f);
   P axis=(Quaternion.AngleAxis(q.yaw,U)*d+U*q.lift).normalized;
   P hand=neck+across*.21f+axis*(.37f+lunge*.21f)-U*.21f;
   P left=neck-across*.27f-chest*.25f-U*.35f;
   if(a.weapon==0){
    P mouth=pelvis-side*.21f+d*.17f;
    Rod(mouth,mouth-d*1.02f+U*.12f,.053f,.037f,Shade);
    Rod(mouth,mouth-d*.115f,.073f,.067f,Gold);
    hand=P.Lerp(hand,mouth+d*.17f,q.draw);left=P.Lerp(left,mouth,q.draw);
    Edge(hand,axis,1.4f*(1-.94f*q.draw),.19f,Jade);
    if(q.draw>.8f)Rod(mouth-U*.145f,mouth+U*.21f,.027f,.008f,Ivory);
   }else if(a.weapon==1){
    P second=(Quaternion.AngleAxis(-q.yaw-21,U)*d-U*q.lift).normalized;
    left=neck-across*.21f+second*.425f-U*.17f;
    Edge(hand,axis,.91f,.23f,Jade);Edge(left,second,.81f,-.26f,Gold);
   }else{
    P middle=neck+chest*(.16f+.26f*lunge)-U*.23f;
    hand=middle-axis*.32f;left=middle+axis*.29f;
    P tip=middle+axis*1.67f;
    Rod(middle-axis*.97f,tip,.043f,.038f,0xb24f33);
    Rod(tip-axis*.18f,tip,.067f,.058f,Gold);
    Rod(tip,tip+axis*.49f,.117f,.002f,Ivory);
    Rod(tip-U*.077f,tip+axis*.44f,.047f,.002f,Jade);
    Stream(tip,axis,P.Cross(U,axis).normalized,a.time,.44f,.067f,0xe24f44,.14f);
   }
   for(int j=-1;j<=1;j+=2){
    P shoulder=neck+across*j*.206f;
    P wrist=j==1?hand:left;
    P elbow=Joint(shoulder,wrist,across*j-U*.53f-chest*.46f,.361f);
    Rod(shoulder,elbow,.138f,.082f,coat);
    Rod(shoulder,P.Lerp(shoulder,elbow,.22f),.149f,.132f,Ivory);
    Rod(elbow,wrist,.094f,.061f,Shade);Rod(P.Lerp(elbow,wrist,.73f),wrist,.086f,.067f,Gold);
   }
   dancerVertices=v.Count-startCount;
  }
 }
}
