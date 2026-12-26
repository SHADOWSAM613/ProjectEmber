using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class RelayTests {
  Road Lab(int w){
   var a=new Road(2600){weapon=w,tickets=1,held=1,hp=99};
   a.mobs.Clear();return a;
  }
  void Put(Road a,float x,float z){
   V v=new V(x,z);a.mobs.Add(new Foe{hp=150,max=150,p=v,home=v,rest=99});
  }
  void Light(Road a){
   a.Step(new Order{light=true,aim=new V(1,0)});
   for(int i=0;i<25;i++)a.Step(default);
  }
  [Test]public void M2901_Budget(){
   var a=Lab(0);Assert.IsFalse(a.Place(0));Assert.IsTrue(a.Place(1));
   Assert.AreEqual(0,a.tickets);Assert.AreEqual(1,a.held);
   a.tickets=1;Assert.IsFalse(a.Place(2));Assert.AreEqual(1,a.tickets);
   Assert.IsTrue(a.Equip(2));Assert.AreEqual(0,a.oldWeapon);
   Light(a);Assert.AreEqual(1,a.used);Assert.AreEqual(0,a.relayDamage);
   Assert.IsFalse(a.OnStage);
  }
  [Test]public void M2902_Source(){
   for(int w=0;w<3;w++){
    var a=Lab(w);Assert.IsTrue(a.Place((w+1)%3));
    Put(a,1,0);Put(a,-1,0);Light(a);
    Assert.AreEqual(w==1?60:w==0?46:38,a.relayDamage);
    Assert.AreEqual(1,a.tickets);Assert.AreEqual(1,a.used);
   }
  }
  [Test]public void M2903_Expiry(){
   var a=Lab(1);a.Place(2);a.stop=.1f;a.Step(default);Assert.AreEqual(3.5f,a.relayLife);
   for(int i=0;i<230;i++)a.Step(default);
   Assert.AreEqual(1,a.faded);Assert.AreEqual(0,a.tickets);Assert.IsFalse(a.Place(0));
  }
  [Test]public void M2904_Cup(){
   var a=Lab(1);a.cache[0]=1;a.cache[1]=2;a.Place(0);Assert.AreEqual(5f,a.relayLife);
   Put(a,0,3.55f);Put(a,0,-3.55f);Light(a);
   Assert.AreEqual(2,a.relayHits);Assert.AreEqual(7,a.relayHeal);Assert.AreEqual(106,a.hp);
  }
  [Test]public void M2905_Wall(){
   var a=Lab(2);a.pos=new V(14,8);a.Place(1);Put(a,18,4);
   a.Step(new Order{light=true,aim=new V(1,-1)});
   for(int i=0;i<20;i++)a.Step(default);
   Assert.AreEqual(0,a.relayDamage);Assert.AreEqual(1,a.used);
  }
  [Test]public void M2908_Queued(){
   var a=Lab(0);a.Step(new Order{light=true});
   int count=0;
   for(int i=0;i<35;i++){
    a.Step(new Order{light=true,equip=2,place=true});
    if(a.slotProcessed){count++;Assert.IsTrue(a.slotAccepted);Assert.AreEqual(4,a.style);break;}
   }
   Assert.AreEqual(1,count);Assert.AreEqual(1,a.paid);
  }
  [Test]public void M2906_Heavy(){
   var a=Lab(0);a.Place(2);a.Step(new Order{heavy=true});
   for(int i=0;i<50;i++)a.Step(default);
   Assert.IsTrue(a.OnStage);Light(a);Assert.AreEqual(1,a.used);
  }
 }
}
