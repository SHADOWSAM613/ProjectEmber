using System;
using System.IO;
using System.Text;
namespace Ember.Roam {
 public sealed partial class NightRoad {
  bool armLab;
  int tick33,round33,seen33;
  readonly StringBuilder log33=new StringBuilder("w,tick,slot,id,age,hp,damage,ammo,bolts,charge,collisions,pulls,vaults,pierced,shatters,relay,mask,audio,focus\n");
  void Check33(bool ok,string what){
   if(!ok)throw new Exception("M33 "+round33+"/"+tick33+" "+what);
  }
  void Lab33(){
   if(round33==3){
    if(++tick33<18)return;
    Check33(voices33==511&&seen33==4095,"coverage");
    File.WriteAllText(Path.Combine(folder,"Weapons.csv"),log33.ToString());
    ResetRoad();Check33(a.opened==0&&a.AtSlot(0)==0&&a.ammo==5&&a.bolts==0,"restart");
    round33=4;bot=new Pilot(0);return;
   }
   if(round33==4){Run33();return;}
   int w=round33+3,t=tick33++;
   if(t==0){
    ResetRoad();a.mobs.Clear();a.pos=new V(1,0);a.rank=2;a.xp=2;a.tickets=2;a.held=1;a.cache[1]=2;
    a.max=150;a.hp=107;a.cool=.21f;a.rollCd=.22f;
    for(int i=0;i<2;i++)a.mobs.Add(new Foe{type=0,hp=4000,max=4000,id=i,rest=99,p=new V(3+i*1.6f,0)});
    Check33(Open33(),"open");choice33=round33;
   }
   if(t==5)Shot("Chest"+w);
   if(t==12){
    string bank0=a.Bank;
    Check33(Claim33(round33)&&a.weapon==w&&a.Bank==bank0&&a.cool==.21f&&a.rollCd==.22f&&!Open33(),"replace");
   }
   if(t>=12){
    var o=new Order{aim=new V(1,0),light=t==20||t==54||t==90||t==285,heavy=t==140,hold33=t>=140&&t<210,roll=t==241,move=t==241?new V(-1,0):default};
    if(t==275){o.equip=Wheel31.Select(a.Slot,0,-1);o.place=true;}
    // Keep training targets on their marks until contact. No synthetic damage.
    if(t<215||t==284){
     for(int j=0;j<2;j++){
      var f=a.mobs[j];f.p=f.home=new V(3+j*1.6f,0);
      if(t==135&&w==3&&j==0)f.type=3;
     }
    }
    if(t==265)a.pos=new V(1,0);
    a.Step(o);Release31();notice-=Road.Dt;
    if(t==257&&w==5)Check33(a.ammo==5,"reload");
    if(t==277)Check33(a.oldWeapon==w&&a.Slot==(round33+1)%3,"wheel relay");
    if(a.hit&&a.lockTime>0&&a.style>=12){
     seen33|=1<<(a.style-12);Shot("Cut"+a.style);
    }
    if(t==187&&w==3)Shot("Charge");
    if(t==280)Shot("Shadow"+w);
   }
   Follow();live.Live(a,0);
   Record34();
   log33.AppendLine($"{w},{t},{a.Slot},{a.weapon},{a.age},{a.hp},{a.damage},{a.ammo},{a.bolts},{a.charge:F3},{a.collisions},{a.pulls},{a.vaults},{a.pierced},{a.shatters},{a.relayDamage},{seen33},{voices33},{UnityEngine.Application.isFocused}");
   if(t==331){
    Check33(a.relayDamage>0&&a.used==1&&a.paid==1,"shadow");
    Check33(w==3?a.collisions>0&&a.shatters>0:w==4?a.pulls>0:a.pierced>=2,"mechanic");
    round33++;tick33=0;
   }
  }

  int fieldHits33;
  int boxesTaken33,settle33;
  readonly StringBuilder trip33=new StringBuilder("age,x,z,weapon,boxes,level,xp,tickets,hp,kills,damage,won,focus\n");
  void Run33(){
   if(a.won){
    if(settle33++<12)return;
    File.WriteAllText(Path.Combine(folder,"Trip.csv"),trip33.ToString());
    Check33(fieldHits33==7,"missing weapon contact "+fieldHits33);
    Check33(a.bossDead&&boxesTaken33==3&&a.AtSlot(0)==3&&a.AtSlot(1)==4&&a.AtSlot(2)==5,"route box "+a.opened);
    Finish("PASS");return;
   }
   Check33(!a.lost&&a.age<4500,"route "+a.age+" "+a.opened+" "+a.pos.x+" "+a.pos.z+" "+a.hp);
   var cmd=bot.Decide(a);
   if(boxesTaken33<3){
    int box=boxesTaken33==2?3:boxesTaken33;
    if((a.pos-a.boxes[box]).Len<2.12f){
     cmd=default;
     if(Open33()){
      int next=3+boxesTaken33;
      while(choice33<3&&a.Offer(choice33)!=next)choice33++;
      Check33(choice33<3&&Claim33(boxesTaken33),"field equip");
      boxesTaken33++;Shot("Field"+next);
     }
    }
   }
   if(boxesTaken33==2&&(fieldHits33&2)==0&&cmd.equip>0){
    cmd.equip=2;
    if(cmd.light||cmd.heavy){
     if(a.cool<=0){cmd.heavy=true;cmd.light=false;}
     else {cmd.move=cmd.aim;cmd.light=true;}
    }
   }
   if(cmd.equip==3&&a.AtSlot(2)==5&&a.ammo==0){
    if(a.Slot==2&&a.rollCd<=0){cmd.roll=true;cmd.move=cmd.aim;}
    else cmd.equip=1;
   }
   a.Step(cmd);Release31();notice-=Road.Dt;Follow();live.Live(a,0);
   Record34();
   trip33.AppendLine($"{a.age},{a.pos.x:F3},{a.pos.z:F3},{a.weapon},{a.opened},{a.Level},{a.xp},{a.tickets},{a.hp},{a.kills},{a.damage},{a.won},{UnityEngine.Application.isFocused}");
   if(a.knocks==1&&live.recoil34>.05f)Shot("Hurt"+a.age);
   if(a.won)Shot("Finish33");
  }
 }
}
