using System;
namespace Ember.Roam {
 public partial class Road {
  public int oldWeapon=-1,paid,used,faded,relayDamage,relayHeal,relayHits,relayMask,relayHitMask,extended;
  public float relayLife;
  public V stage;
  public bool OnStage=>oldWeapon>=0;
  public bool Place(int next){
   if(tickets<=0||OnStage||Slot==next||Busy||stop>0||won||lost)return false;
   int prev=weapon;
   if(!Equip(next))return false;
   oldWeapon=prev;stage=pos;relayLife=Has(1)?5:3.5f;
   tickets--;paid++;Event("place"+prev);return true;
  }
  void Fade(){
   if(OnStage&&(relayLife-=Dt)<=0){
    oldWeapon=-1;relayLife=0;faded++;Event("fade");
   }
  }
  public V RelayRay(V aim){
   if(oldWeapon==0&&(pos-stage).Len>.35f)return (pos-stage).Unit;
   return aim;
  }
  public float RelayRange(){
   if(oldWeapon==3)return Has(1)?4.1f:3.2f;
   if(oldWeapon>=4)return Has(1)?10:8;
   if(oldWeapon==1)return Has(1)?4:3;
   return oldWeapon==2?(Has(1)?10:8):Math.Min(Has(1)?11:8,(pos-stage).Len+3.1f);
  }
  void Duet(){
   int w=oldWeapon;if(w<0)return;
   var dir=RelayRay(face);
   float len=RelayRange();bool circle=w==1||w==3;
   if(!circle)len=(Walk(stage,dir*len,false)-stage).Len;
   int force=(w==0?46:w==1?30:38)*Power/100;
   used++;relayMask|=1<<w;
   int before=damage;
   Event("play"+w);
   if(Has(1)){extended++;Event("paper");}
   if(w<3)Fx(9+w,stage,dir,.26f,len);
   oldWeapon=-1;relayLife=0;
   if(w>=3)Shadow33(w,dir,len,force);else foreach(var f in mobs){
    if(f.hp<=0||f.guard!=0&&!awakened||!Sight(stage,f.p))continue;
    if(circle?(stage-f.p).Len>len:!Strip(stage,dir,len,w==0?1.12f:.86f,f.p))continue;
    Hurt(f,force);relayHits++;
   }
   int value=damage-before;
   relayDamage+=value;
   if(value>0){
    relayHitMask|=1<<w;
    if(Has(2)){
     int hp0=hp;Heal(7);relayHeal+=hp-hp0;Event("cup"+(hp-hp0));
    }
    shake=Math.Max(shake,.055f);
   }
   Event("deal"+value);
  }
 }
 public static class RelayDriver {
  public static Order Choose(Road a,Pilot pilot){
   var o=pilot.Decide(a);
   o.pledge=false;
   if(!a.OnStage&&a.tickets>0&&!a.Busy&&a.stop<=0&&o.light&&!o.roll){
    o.equip=1+(a.Slot+1)%3;o.place=true;
    o.light=false;
   }else if(a.OnStage){
    o.equip=0;
    if(!o.roll){o.light=true;o.heavy=false;}
    if(a.oldWeapon==0&&a.rollCd<=0&&!a.Busy&&(a.pos-a.stage).Len<.4f){o.roll=true;o.move=o.aim;}
   }
   return o;
  }
 }
}
