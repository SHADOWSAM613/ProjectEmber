using Ember.Roam;
using System.Collections;
using UnityEngine.TestTools;
using NUnit.Framework;
namespace Ember.Tests {
 public class RelayJourneyTests {
  [UnityTest]public IEnumerator M2907_BothLanes(){
   int mask=0;
   for(int i=0;i<2;i++){
    var a=new Road(2600);var p=new Pilot(i);
    for(int step=0;step<6000&&!a.lost&&!a.won;step++){
     var o=RelayDriver.Choose(a,p);
     if(i==1&&a.Has(2)&&a.hp==a.max&&a.relayHeal==0)o.roll=false;
     a.Step(o);
     Assert.AreEqual(a.paid,a.used+a.faded+(a.OnStage?1:0));
     if(step%180==0)yield return null;
    }
    Assert.IsTrue(a.won&&a.relayDamage>0);
    Assert.IsTrue(i==0?a.extended>0:a.relayHeal>0);
    mask|=a.relayHitMask;
   }
   Assert.AreEqual(7,mask);
  }
 }
}
