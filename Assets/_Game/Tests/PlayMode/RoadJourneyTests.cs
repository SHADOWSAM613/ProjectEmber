using NUnit.Framework;
using System.Collections;
using UnityEngine.TestTools;
using Ember.Roam;
namespace Ember.Tests {
 public class RoadJourneyTests {
  static IEnumerator Run(int i){
   var a=new Road(2600);var b=new Pilot(i%2);
   for(int n=0;n<6000&&!a.won&&!a.lost;n++){
    var o=b.Decide(a);if(i==2)o.roll=false;a.Step(o);Assert.IsTrue(a.Ground(a.pos));
    if(n%120==0)yield return null;
   }
   if(i==2){Assert.IsTrue(a.lost);Assert.GreaterOrEqual(a.received,120);}
   else{Assert.AreEqual("OK",Pilot.Check(a));Assert.AreEqual(i+1,a.cache[i]);Assert.AreEqual(i+1,a.route);}
  }
  [UnityTest]public IEnumerator M2606_Upper(){yield return Run(0);}
  [UnityTest]public IEnumerator M2607_Lower(){yield return Run(1);}
  [UnityTest]public IEnumerator M2608_Risk(){yield return Run(2);}
 }
}
