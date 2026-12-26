using System.Collections.Generic;
using UnityEngine;
using P=UnityEngine.Vector3;
namespace Ember.Roam {
 // One immutable street mesh, one streamed mesh for all articulated figures and telegraphs.
 public sealed partial class Ink {
  readonly List<P> v=new List<P>(20000);
  readonly List<int> tri=new List<int>(40000);
  readonly List<Color32> shade=new List<Color32>(20000);
  public Mesh mesh;
  public static readonly P U=P.up,X=P.right,Z=P.forward;
  public const int Ivory=0xffedc4,Jade=0x47ffeb,Gold=0xffbb51,InkBlue=0x192039,Red=0xff493d,Black=0x0d1021;
  public static P At(V p,float h=0)=>new P(p.x,h,p.z);
  public Ink(Transform owner,Material mat,string name){
   var go=new GameObject(name);go.transform.SetParent(owner,false);
   mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   mesh.MarkDynamic();go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  public void Draw(){
   mesh.Clear();mesh.SetVertices(v);mesh.SetColors(shade);mesh.SetTriangles(tri,0);
   tri.Clear();v.Clear();shade.Clear();
  }
  static Color32 C(int c,float f){return new Color32((byte)((c>>16)*f),(byte)(((c>>8)&255)*f),(byte)((c&255)*f),255);}
  void Quad(P a,P b,P c,P d,int tint,float f=1){
   int k=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
   Color32 col=C(tint,f);for(int i=0;i<4;i++)shade.Add(col);
   tri.Add(k);tri.Add(k+1);tri.Add(k+2);tri.Add(k);tri.Add(k+2);tri.Add(k+3);
  }
  void Strip(P a,P b,float w,int c){
   P s=P.Cross(U,b-a).normalized*w;
   Quad(a-s,a+s,b+s,b-s,c);
  }
  public void Rod(P a,P b,float r,float t,int c){
   P d=(b-a).normalized;P k=P.Cross(d,Mathf.Abs(d.y)>.95f?X:U).normalized;
   P j=P.Cross(k,d);
   Quad(a+k*r,b+k*t,b+j*t,a+j*r,c);
   Quad(a+j*r,b+j*t,b-k*t,a-k*r,c,.81f);
   Quad(a-k*r,b-k*t,b-j*t,a-j*r,c,.59f);
   Quad(a-j*r,b-j*t,b+k*t,a+k*r,c,.91f);
   Quad(b+k*t,b+j*t,b-k*t,b-j*t,c);
   Quad(a+k*r,a+j*r,a-k*r,a-j*r,c,.62f);
  }
  public void Arc(P p,P d,float r,float w,float angle,int c,float offset=0){
   P side=P.Cross(U,d);P prev=p;
   int count=Mathf.CeilToInt(angle*6)+2;
   for(int i=0;i<=count;i++){
    float a=offset+angle*(i/(float)count-.5f);
    P b=p+(d*Mathf.Cos(a)+side*Mathf.Sin(a))*r;
    if(i>0)Strip(prev,b,w,c);prev=b;
   }
  }
  void Lamp(P p,int col){
   Rod(p-U*.8f,p+U*.95f,.21f,.11f,Black);
   Rod(p+U*.72f,p+U*1.16f,.18f,.21f,col);
   Rod(p+U*1.16f,p+U*1.32f,.35f,.04f,InkBlue);
   Rod(p+U*.78f,p+U*.92f,.225f,.225f,Ivory);
  }
  public void Street(Road a){
   District(a);
   for(int x=-4;x<78;x++)for(int z=-36;z<36;z++){
    V m=new V(x+.5f,z+.5f);if(!a.Ground(m,0))continue;
    P p=At(m);int hue=Mathf.Abs(m.z)>20?0x49304c:z>=7?0x1d4149:z<=-7?0x45273b:x>55?0x392a37:0x282e45;
    float gain=.96f;
    Quad(p-X*.5f-Z*.5f,p-X*.5f+Z*.5f,p+X*.5f+Z*.5f,p+X*.5f-Z*.5f,hue,gain);
    Color32 tile=C(hue,gain);tile.a=128;
    for(int q=v.Count-4;q<v.Count;q++)shade[q]=tile;
    for(int i=0;i<4;i++){
     V w=i<2?new V(i==0?1:-1,0):new V(0,i==2?1:-1);
     if(a.Ground(m+w,0))continue;
     P b=p+At(w)*.47f,t=At(w.Side)*.51f;
     Quad(b+t,b-t,b-t-U*2,b+t-U*2,0x161528);
     Strip(b+t+U*.015f,b-t+U*.015f,.045f,z>=7?0x519592:0xab7352);
     if((x+z+60)%5==0)Lamp(b,z>=7?Jade:Gold);
    }
   }
   foreach(V loc in new[]{new V(0,0),new V(14,0),new V(14,14),new V(14,-14),new V(31,14),new V(31,-14),new V(31,0),new V(46,0),new V(64,0)}){
    P c=At(loc,.019f);float r=loc.x>60?6:3.5f;
    for(int n=0;n<8;n++){
     P d=Quaternion.AngleAxis(n*45,U)*X;
     Arc(c,d,r,.021f,.73f,0x917059);Arc(c,d,r-.19f,.015f,.69f,0x81614f);
     P s=P.Cross(U,d);
     Strip(c+d*r*.5f,c+d*r*.83f+s*.23f,.02f,0x826251);
     Strip(c+d*r*.5f,c+d*r*.83f-s*.23f,.02f,0x826251);
    }
   }
   foreach(int x in new[]{5,8,35,38,41,51,54,71}){
    P p=X*x+U*.03f;Strip(p,p-X*.56f+Z*.42f,.038f,Gold);Strip(p,p-X*.56f-Z*.42f,.038f,Gold);
   }
   for(int i=-1;i<=1;i+=2){
    P p=X*74+Z*i*1.85f;Rod(p,p+U*3,.2f,.21f,0xc74937);Lamp(p+U*2.8f,Gold);
   }
   Rod(X*74-Z*2.6f+U*3,X*74+Z*2.6f+U*3,.19f,.19f,Gold);
   Draw();
  }
  void Figure(P p,P d,float scale,int coat,int weapon,float stride,float bend,float sweep,bool hero,float time,int type){
   P s=P.Cross(U,d),up=U*scale;d*=scale;s*=scale;
   int trim=hero?Jade:type==7?Gold:Ivory;
   P hip=p+up*(.74f-.17f*bend),shoulder=hip+up*(.58f-.11f*bend)+d*(.075f+.34f*bend);
   Rod(hip,shoulder,.135f*scale,.26f*scale,coat);
   Rod(hip,hip+up*.115f,.19f*scale,.18f*scale,Gold);
   for(int i=-1;i<=1;i+=2){
    P foot=p+s*.155f*i+d*(stride*.39f*i+.15f*i+.2f*bend*i)+up*(.06f+Mathf.Max(0,stride*i)*.17f);
    P knee=(foot+hip)*.5f+d*(.11f+.22f*bend);
    Rod(hip+s*.08f*i,knee,.132f*scale,.09f*scale,0x11152b);
    Rod(knee,foot,.105f*scale,.054f*scale,coat);Rod(foot-d*.06f,foot+d*.19f,.077f*scale,.053f*scale,Black);
    Rod(hip+s*.11f*i,hip-up*.31f-d*(.21f+.15f*bend)+s*.23f*i,.14f*scale,.032f*scale,coat);
   }
   P head=shoulder+up*.215f;
   Rod(head-up*.17f,head+up*.14f,.152f*scale,.192f*scale,hero?0x14243a:coat);
   Rod(head+d*.163f-up*.07f,head+d*.188f+up*.071f,.111f*scale,.122f*scale,trim);
   Rod(head+d*.22f-s*.108f,head+d*.22f+s*.108f,.025f*scale,.019f*scale,Black);
   if(hero){
    Rod(head+up*.14f,head+up*.31f-d*.055f,.096f,.061f,Black);
    Rod(head+up*.18f,head+up*.215f,.117f,.114f,Gold);
    P last=shoulder+up*.08f;
    for(int i=1;i<=7;i++){
     P next=shoulder-d*(i*(.145f+.065f*bend))+s*Mathf.Sin(i*.81f-time*9)*(.043f*i)+up*(.1f-i*.047f+Mathf.Sin(time*7-i)*.065f);
     Rod(last,next,.084f,.087f-i*.008f,Jade);last=next;
    }
   }else{
    for(int i=-1;i<=1;i+=2)Rod(head+s*.115f*i,head+s*(type==7?.45f:.26f)*i+up*(.21f+type*.038f),.08f,.008f,trim);
    if(type==4||type==7)Arc(head+up*.23f,X,.49f*scale,.045f,6.283f,Gold);
   }
   for(int i=-1;i<=1;i+=2){
    float a=i==1?sweep:weapon==1?-sweep-.34f:-1.7f;
    P blade=d*Mathf.Cos(a)+s*Mathf.Sin(a);
    P root=shoulder+s*.2f*i;
    P hand=root+blade*.49f-up*(.25f-.16f*bend);
    P elbow=(root+hand)*.5f+s*.14f*i-up*.105f;
    Rod(root,elbow,.12f*scale,.077f*scale,coat);Rod(elbow,hand,.092f*scale,.062f*scale,trim);
    if(i<0&&weapon!=1)continue;
    if(!hero&&(type==1||type==6)){Arc(hand,d.normalized,.49f,.052f,2.58f,trim);continue;}
    if(!hero&&type==3){Rod(hand,hand+blade*.77f,.055f,.06f,Black);Rod(hand+blade*.77f-up*.33f,hand+blade*.77f+up*.33f,.22f,.24f,Gold);continue;}
    P tip=hand+blade*(weapon==2?1.98f:weapon==0?1.41f:.78f)+up*.19f;
    Rod(hand-blade*(weapon==2?.85f:.21f),tip,.042f,.024f,Gold);
    Rod(weapon==2?tip-blade*.55f:hand+blade*.19f,tip,weapon==2?.126f:.068f,.004f,hero?Ivory:Red);
   }
  }
  void Warning(Foe f){
   P p=At(f.p,.055f);int k=Road.Pattern(f);float t=Mathf.Clamp01(1-f.wind/f.duration);
   if(k==3||k==4||k==5){
    if(k!=3)p=At(f.mark,.054f);float r=k==3?3.1f:k==4?1.96f:1.32f;
    Arc(p,X,r,.05f,6.284f,Red);Arc(p+U*.01f,X,r*t,.025f,6.284f,Gold);
   }else{
    int n=k==6?1:0;for(int i=-n;i<=n;i++){
     V dir=Road.Ray(f.dir,i);P end=p+At(dir)*Road.Reach(k),s=At(dir.Side)*Road.Width(k);
     Strip(p-s,end-s,.044f,Red);Strip(p+s,end+s,.044f,Red);Strip(end-s,end+s,.04f,Red);
     Strip(p,P.Lerp(p,end,t),.049f,Gold);
    }
   }
  }
  // Layered planes facing the road camera. Offset towards the camera for the depth test.
  void Chest33(P lid){
   P root=lid+rise31*.08f;
   void Band(float x,float y,float w,float h,int color,int layer){
    P m=root+X*x+rise31*y+near31*(layer*.012f);
    P dx=X*(w*.5f),dy=rise31*(h*.5f);
    Quad(m-dx-dy,m+dx-dy,m+dx+dy,m-dx+dy,color);
   }
   Band(0,0,1.28f,.89f,Black,0);
   Band(0,-.18f,1.14f,.39f,0x9b2041,1);
   Band(0,.22f,1.14f,.32f,0xf03842,1);
   Band(0,.32f,1.12f,.056f,0xff9472,2);
   Band(0,-.025f,1.26f,.095f,Gold,3);
   for(int k=-1;k<=1;k+=2){
    Band(.43f*k,0,.096f,.8f,Gold,4);
    Band(.43f*k,-.34f,.28f,.085f,0xffdb87,5);
   }
   Band(0,-.06f,.33f,.34f,Black,6);
   Band(0,-.06f,.235f,.25f,Ivory,7);
   Band(0,-.08f,.078f,.15f,0x851635,8);
  }
  public void Live(Road a,float stride){
   P p=At(a.pos);
   rendered=DancerPose.Read(a);
   Arc(p+U*.04f,X,.45f,.024f,6.284f,Jade);
   int first31=v.Count;Hero34(a);dancerVertices=v.Count-first31;
   if(a.roll>0)for(int j=-1;j<=1;j++)Strip(p+U*.48f+At(a.dash.Side)*j*.28f,p+U*.48f-At(a.dash)*1.8f,.027f,Jade);
   foreach(var f in a.mobs){
    if(f.hp<=0||f.guard!=0&&!a.awakened||(f.p-a.pos).Len>18)continue;
    if(f.wind>0)Warning(f);
    if(f.guard!=0){
     Arc(At(f.p,.076f),X,.8f,.037f,6.284f,Gold);
     P flag=At(f.p,1.52f)-At(f.dir)*.33f;
     Rod(flag-U,flag+U*.59f,.032f,.028f,Gold);
     Quad(flag+U*.56f,flag+U*.1f,flag+X*.52f,flag+U*.49f+X*.56f,0xff4b66);
    }
    int k=f.type;
    int coat=k==1?0xac5cd4:k==2?0xeb8538:k==3?0x785680:k==4?0xed4d94:k==5?0xff6254:k==6?0x839cc7:k==7?0xc13329:0xd2503b;
    Paper31(a,f,f.flash>0?Ivory:coat);
   }
   for(int i=0;i<2;i++)if(a.cache[i]==0){
    P b=At(new V(31,i==0?14:-14),.05f);Arc(b,X,1.46f,.04f,6.284f,Gold);
    P h=b+U*(1+Mathf.Sin(a.time*3)*.15f);Rod(h-U*.57f,h,.34f,.44f,Gold);Rod(h,h+U*.58f,.44f,0,Ivory);
   }
   for(int n=0;n<a.boxes.Length;n++)if((a.opened&(1<<n))==0){
    P lid=At(a.boxes[n],.53f);
    Arc(lid-U*.48f,X,.83f,.022f,5.9f,Gold,a.time*.65f);
    Chest33(lid);
   }
   Arc(X*75+U*.045f,X,1.35f,.08f,6.284f,a.bossDead?Jade:Red);
   if(a.markLeft>0){
    P m=At(a.anchor,.09f);
    Arc(m,X,.68f,.057f,6.284f*a.markLeft/1.75f,Gold);
    Rod(m,m+U*1.44f,.11f,0,Gold);
    if(a.CanRecall)for(int i=1;i<10;i++)Strip(P.Lerp(m,p+U*.09f,i*.1f),P.Lerp(m,p+U*.09f,i*.1f+.051f),.035f,Jade);
   }
   if(a.OnStage){
    P site=At(a.stage,.075f),aim=At(a.RelayRay(a.face));
    P wing=P.Cross(U,aim);
    int tint=a.oldWeapon==0?0x74d2ff:a.oldWeapon==1?0xffc167:0xc2a5ff;
    Arc(site,X,.57f,.045f,6.283f*a.relayLife/(a.Has(1)?5:3.5f),tint);
    P h=site+U*(.75f+.07f*Mathf.Sin(6*a.time));
    if(a.oldWeapon==1||a.oldWeapon==3){
     for(int j=-1;j<=1;j+=2)Rod(h+wing*.31f*j+U*.55f,h-wing*.31f*j-U*.44f,.022f,.088f,tint);
     for(int i=0;i<12;i++)Arc(site,Quaternion.AngleAxis(i*30,U)*X,a.RelayRange(),.029f,.24f,tint);
    }else{
     Rod(h-U*.55f,h+U*.68f,.064f,.017f,tint);
     if(a.oldWeapon==0)Rod(h+wing*.27f+U*.25f,h-wing*.27f+U*.25f,.03f,.03f,Ivory);
     else Rod(h+U*.45f,h+U*.88f,.12f,0,Ivory);
     float len=(a.Walk(a.stage,a.RelayRay(a.face)*a.RelayRange(),false)-a.stage).Len;
     for(float x=0;x<len;x+=.62f)Strip(site+aim*x,site+aim*Mathf.Min(x+.36f,len),.035f,tint);
    }
   }
   foreach(var f in a.fx){
    float t=f.life/f.total;P b=At(f.p,.7f),dir=At(f.d);
    if(f.kind==12){
     for(int j=0;j<4;j++)Arc(b-U*.59f,dir,f.length*(1-.65f*t),.09f*t,1.12f,Gold,j*1.57f);
    }
    if(f.kind==13)Rod(b,b+dir*f.length,.07f*t,.02f,Gold);
    if(f.kind==14){
     for(float z=0;z<f.length;z+=.32f)Strip(b+dir*z,b+dir*Mathf.Min(z+.23f,f.length),.055f*t,0xd8a0ff);
     Rod(b+dir*f.length,b+dir*(f.length-.41f)+P.Cross(dir,U)*.35f,.11f,0,Ivory);
    }
    if(f.kind==15)Rod(b,b+dir*f.length,(f.amount>0?.12f:.052f)*t,.018f,f.amount>0?Gold:Jade);
    if(f.kind==9||f.kind==11){
     int tint=f.kind==9?0x74d2ff:0xc2a5ff;
     P end=b+dir*f.length;
     Rod(b,end,.125f*t,.019f,tint);
     Rod(b+U*.09f,end+U*.09f,.055f*t,.015f,Ivory);
     if(f.kind==11)Rod(end-dir*.64f,end,.17f*t,0,tint);
    }
    if(f.kind==10){
     Arc(b,dir,f.length,.071f*t,6.284f,Gold);Arc(b+U*.2f,dir,f.length*.82f,.04f*t,5.35f,Ivory,t*5);
    }
    if(f.kind==8){
     P across=P.Cross(U,dir);
     for(int i=-1;i<=1;i++){
      P start=b+across*i*.65f;
      Rod(start-dir*.38f,start+dir*f.length+U*.21f,.16f*t,.018f,i==0?Ivory:Gold);
     }
     Arc(b+dir*f.length,dir,1.16f,.085f*t,5.55f,Gold);
    }
    if(f.kind==0&&f.amount>=4&&f.amount<7){
     Arc(b+U*.27f,dir,f.length*.83f,.046f*t,2.6f,Ivory,.26f);
    }
    if(f.kind==0&&f.amount==7){
     // Two opposed scythes with open sight lines. Preserve the full combat radius.
     for(int blade=0;blade<2;blade++){
      float phase=(1f-t)*3.9f+blade*3.141593f;
      Arc(b,dir,f.length,.078f*t,2.12f,Jade,phase);
      Arc(b+U*.05f,dir,f.length-.14f,.032f*t,.88f,Ivory,phase+.61f);
     }
    }else if(f.kind==0){float rad=f.amount%4==2?3.75f:2.59f;
     Arc(b,dir,f.length,.084f*t,rad,Jade);Arc(b+U*.05f,dir,f.length-.22f,.023f*t,rad,Ivory);}
    if(f.kind==1){
     for(int j=1;j<=3;j++){
      P after=b+dir*(f.length*j*.23f)-U*.64f;
      Rod(after+U*.6f-dir*.36f,after+U*1.29f,.115f*t,.22f*t,0x287783);
      Rod(after+U*1.33f,after+U*1.62f,.117f*t,.12f*t,0x69c7c2);
      Rod(after+U*1.24f,after+U*.92f-dir*1.69f,.08f*t,0,Jade);
     }
    }
    if(f.kind==1||f.kind==2){P tip=b+dir*f.length;Rod(b,tip,.122f*t,.045f*t,Jade);Rod(b+U*.09f,tip+U*.09f,.087f*t,.022f*t,Ivory);}
    if(f.kind==3){Rod(b-X*1.45f-U*.82f,b+X*1.45f+U*1.2f,.084f*t,.018f,Gold);}
    if(f.kind==5)for(int chip=0;chip<7;chip++){
     P rayDir=Quaternion.AngleAxis(chip*51+23,U)*X;
     P center=b+rayDir*(1-t)*1.28f+U*(t*(1-t)*4-.43f);
     P corner=(rayDir+U*(chip%2==0?1:-1))*(t*.115f);
     P sideChip=P.Cross(U,rayDir)*(.067f*t);
     Quad(center+corner,center+sideChip,center-corner,center-sideChip,chip%2==0?Gold:Ivory);
    }
    if(f.kind==5||f.kind==4)for(int i=0;i<6;i++){
     P ray=Quaternion.AngleAxis(60*i,U)*X+U*(i%3);
     Rod(b+ray*(1-t),b+ray*(1-t+.38f),t*.068f,0,f.kind==5?Gold:Ivory);
    }
    if(f.kind==6)Arc(b-U*.6f,dir,2.7f,.048f,6.28f*t,Jade);
    if(f.kind==7)Arc(b-U*.55f,X,f.length,.066f*t,6.284f,Red);
   }
   Draw();
  }
 }
}
