using UnityEngine;
using P=UnityEngine.Vector3;
namespace Ember.Roam {
 public sealed partial class Ink {
  // The roofs are below the walking plane. The open rim never blocks a telegraph.
  void District(Road a){
   Quad(new P(-28,-8,-57),new P(106,-8,-57),new P(106,-8,52),new P(-28,-8,52),0x0c1427);
   for(int i=-2;i<12;i++)for(int j=-5;j<=4;j++){
    int n=(i*41+j*13+1024)%7;
    P b=new P(i*8+(j%2)*2,-5.65f+n*.31f,j*9+1);
    int tile=j>=2?0x322442:j<0?0x331f32:0x182842;
    for(int side=-1;side<=1;side+=2){
     P z=Z*side;
     Quad(b-X*3,b+X*3,b+X*3.8f+z*2.45f-U,b-X*3.8f+z*2.45f-U,tile);
     Quad(b-X*3.5f+z*2-U,b+X*3.5f+z*2-U,b+X*3.5f+z*2-U*4,b-X*3.5f+z*2-U*4,0x111427);
     for(int rib=-5;rib<=5;rib++){
      P r=b+X*(rib*.55f);Rod(r,r+z*2.44f+X*(rib*.15f)-U,.034f,.06f,0x394159);
      if((n+rib)%3==0){
       P w=b+X*(rib*.56f)+z*2.03f-U*1.6f;
       Quad(w,w+X*.3f,w+X*.3f-U*.47f,w-U*.47f,j<0?0xbd6439:0x408297);
      }
     }
     Rod(b-X*3.8f+z*2.45f-U,b+X*3.8f+z*2.45f-U,.086f,.086f,0x40425b);
    }
    Rod(b-X*3.35f,b+X*3.35f,.1f,.1f,0x675068);
   }
   P center=new P(23,.038f,a.bridge*a.sign);
   Arc(center,X,4.24f,.037f,6.284f,Gold);
   for(int i=0;i<12;i++){
    P d=Quaternion.AngleAxis(i*30,U)*X;
    Arc(center,d,3.95f,.06f,.39f,0xc78a68);
    Strip(center+d*3.1f,center+d*3.73f,.034f,0xba6854);
   }
   foreach(int gate in new[]{14,31}){
    for(int side=-1;side<=1;side+=2){
     P foot=new P(gate+side*1.96f,.06f,a.sign*21);
     Rod(foot,foot+U*2.6f,.16f,.12f,0xcb4743);
     Rod(foot+U*2.44f-X*.57f,foot+U*2.44f+X*.57f,.08f,.078f,Gold);
     Lamp(foot+U*1.86f,0xff7666);
     P top=foot+X*side*.31f+U*2.36f;
     Quad(top,top+X*side*.55f,top+X*side*.55f-U*1.55f,top-U*1.28f,0xc02d59);
     Rod(top-U*.17f,top-U*.17f+X*side*.52f,.046f,.05f,Gold);
    }
   }
  }
 }
}
