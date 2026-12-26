using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class ArmTests33 {
  Road Lab(int w,int type=0){
   var a=new Road(2600){pos=new V(1,0)};
   a.mobs.Clear();Assert.IsTrue(a.Take(0,w,0));
   for(int i=0;i<2;i++)a.mobs.Add(new Foe{type=i==0?type:0,p=new V(3+i*1.5f,0),home=new V(3+i*1.5f,0),hp=500,max=500,rest=99});
   return a;
  }
  void Run(Road a,int n,bool hold=false){
   for(int i=0;i<n;i++){
    foreach(var f in a.mobs)if(!a.hit)f.p=f.home;
    a.Step(new Order{heavy=i==0,hold33=hold,aim=new V(1,0)});
   }
  }
  [Test]public void M3301_Exchange(){
   var a=Lab(4);a.xp=2;a.rank=1;a.held=2;a.tickets=1;a.cache[0]=1;a.cool=2;a.rollCd=.2f;
   Assert.IsFalse(a.Take(0,3,1));Assert.IsFalse(a.Take(2,3,1));
   a.pos=a.boxes[2];string before=a.Bank;Assert.IsFalse(a.Take(2,4,1));
   Assert.AreEqual(0,a.Offer(0));Assert.IsTrue(a.Take(2,0,1));
   Assert.AreEqual(before,a.Bank);Assert.AreEqual(2f,a.cool);Assert.AreEqual(.2f,a.rollCd);
   Assert.AreEqual(1,a.Slot);Assert.IsTrue(a.Equip(0));Assert.AreEqual(4,a.weapon);
  }
  [Test]public void M3302_Hammer(){
   var a=Lab(3,3);var b=Lab(3,3);Run(a,26);Run(b,26,true);
   Assert.AreEqual(0,b.damage);Run(b,40,true);
   Assert.Greater(b.damage,a.damage);Assert.AreEqual(1,b.collisions);Assert.AreEqual(1,b.shatters);
  }
  [Test]public void M3303_Hook(){
   var a=Lab(4);Run(a,16);Assert.AreEqual(1,a.pulls);Assert.Less(a.mobs[0].p.x,2.4f);
   var b=Lab(4,7);Run(b,16);Assert.AreEqual(1,b.vaults);Assert.Greater(b.pos.x,1.5f);
  }
  [Test]public void M3304_Bow(){
   var a=Lab(5);a.ammo=0;a.held=2;a.Step(new Order{heavy=true});Assert.AreEqual(2,a.held);Assert.IsFalse(a.Busy);
   a.Step(new Order{roll=true});Assert.AreEqual(5,a.ammo);
   var b=Lab(5);b.bolts=3;b.Step(new Order{light=true});
   for(int i=0;i<7;i++)b.Step(default);
   Assert.AreEqual(2,b.pierced);Assert.AreEqual(0,b.bolts);Assert.AreEqual(4,b.ammo);
   Assert.IsTrue(b.mobs[1].hp<500);
  }
  [Test]public void M3305_Wall(){
   var a=Lab(4);a.pos=new V(7,0);a.face=new V(0,1);
   foreach(var f in a.mobs)f.home=f.p=new V(7,6);
   a.Step(new Order{heavy=true,aim=a.face});
   for(int i=0;i<20;i++)a.Step(default);Assert.AreEqual(0,a.damage);Assert.AreEqual(0,a.pulls);
  }
  [Test]public void M3306_ThreeSlots(){
   var a=Lab(3);a.pos=a.boxes[1];Assert.IsTrue(a.Take(1,4,1));
   a.pos=a.boxes[3];Assert.IsTrue(a.Take(3,5,2));
   for(int i=0;i<3;i++){
    int n=Wheel31.Select(a.Slot,0,-1);Assert.IsTrue(a.Equip(n-1));Assert.AreEqual(i+3,a.weapon);
   }
   Assert.AreEqual(0,a.Offer(0));Assert.AreEqual(2,a.Offer(2));
   Assert.AreEqual(-1,a.Offer(3));
  }
 }
}
