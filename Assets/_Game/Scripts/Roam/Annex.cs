using System;
namespace Ember.Roam {
 public partial class Road {
  public int bridge,down,signals,recalls,returnHits,returnDamage;
  public bool awakened,hasSeal;
  public float markLeft,returnCd;
  float pairReady;
  public V anchor;
  public bool CanRecall=>hasSeal&&markLeft>0&&returnCd<=0&&!Busy&&stop<=0&&!won&&!lost
   &&(anchor-pos).Len>.4f&&(anchor-pos).Len<=8&&Sight(pos,anchor);
  void Annex(){
   bridge=28+2*((seed>>1)&1);
   Patch(14,(14+bridge)*.5f*sign,2,(bridge-14)*.5f+1);
   Patch(31,(14+bridge)*.5f*sign,2,(bridge-14)*.5f+1);
   Patch(22.5f,bridge*sign,10.5f,2.5f);
   Patch(23,bridge*sign,6,5);
   if(bridge==30)Patch(23,23*sign,1.8f,8);
   Add(2,20,bridge-1);Add(6,25,bridge+1);
   for(int i=1;i<=2;i++){
    Foe f=mobs[mobs.Count-3+i];f.guard=i;f.hp=f.max=i==1?156:133;f.rest=i==1?.14f:.26f;
   }
  }
  bool PartnerAlive(Foe f){
   foreach(var b in mobs)if(b.guard>0&&b!=f&&b.hp>0)return true;return false;
  }
  void GuardDown(){
   if(++down!=2)return;
   hasSeal=true;Heal(22);Event("seal");
  }
  bool Recall(){
   if(!CanRecall)return false;
   V start=pos;V back=anchor-start;V ray=back.Unit;
   markLeft=0;returnCd=4;recalls++;pos=anchor;immune=Math.Max(immune,.12f);
   chain=0;shake=.095f;
   Fx(8,start,ray,.27f,back.Len);Event("recall");
   foreach(var f in mobs){
    if(f.hp<=0||!Strip(start,ray,back.Len,1.2f,f.p)||!Sight(start,f.p))continue;
    int pre=f.hp;Hurt(f,48*Power/100);returnDamage+=pre-f.hp;returnHits++;Event("returnHit");
   }
   return true;
  }
 }
}
