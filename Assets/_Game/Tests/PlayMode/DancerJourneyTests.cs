using NUnit.Framework;
using System.Collections;
using UnityEngine.TestTools;
using Ember.Roam;
namespace Ember.Tests {
 public class DancerJourneyTests {
  [UnityTest]public IEnumerator M2804_Parity(){
   int mask=0;
   for(int b=0;b<2;b++){
    var a=new Road(2600);var driver=new Pilot(b);
    var shadow=new Road(2600);
    for(int i=0;i<6000&&!a.won&&!a.lost;i++){
     var o=driver.Decide(a);a.Step(o);shadow.Step(o);var p=DancerPose.Read(a);
     if(p.style>=0){mask|=1<<p.style;Assert.AreEqual(a.weapon,p.style/4);}
     Assert.IsTrue(!float.IsNaN(p.yaw)&&!float.IsInfinity(p.turn));
     Assert.AreEqual(shadow.damage,a.damage);Assert.AreEqual(shadow.hp,a.hp);
     Assert.AreEqual(shadow.pos.x,a.pos.x);Assert.AreEqual(shadow.pos.z,a.pos.z);
     if(i%200==0)yield return null;
    }
    Assert.IsTrue(a.won&&shadow.won);
   }
   Assert.AreEqual(4095,mask);
  }
 }
}
