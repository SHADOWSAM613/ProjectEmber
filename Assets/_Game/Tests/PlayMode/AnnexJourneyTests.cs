using NUnit.Framework;
using System.Collections;
using UnityEngine.TestTools;
using Ember.Roam;
namespace Ember.Tests {
 public class AnnexJourneyTests {
  [UnityTest]public IEnumerator M2705_RoundTrip(){
   var a=new Road(2600);var p=new Pilot(2);
   for(int i=0;i<6000&&!a.won&&!a.lost;i++){
    a.Step(p.Decide(a));Assert.IsTrue(a.Ground(a.pos));if(i%120==0)yield return null;
   }
   Assert.IsTrue(a.won&&a.hasSeal&&a.returnDamage>0&&a.down==2);
   Assert.IsFalse(new Road(2600).hasSeal);
  }
 }
}
