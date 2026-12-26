using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public sealed class Read32CTests {
  [Test] public void M32C01_TopEdge(){
   var q=new Labels32();q.Begin();q.Reserve(577,12,46,80);
   Assert.IsTrue(q.Put(600,6,100,28,out float x,out float y));
   Assert.That(y,Is.GreaterThanOrEqualTo(5f));
   Assert.IsTrue(x+102<=577||x>=625);
   Assert.That(q.skipped,Is.Zero);
  }
  [Test] public void M32C02_NoOverflow(){
   var q=new Labels32();q.Begin();
   for(int i=0;i<128;i++)q.Reserve(0,0,1,1);
   Assert.IsFalse(q.Put(600,300,54,28,out _,out _));
   Assert.AreEqual(1,q.skipped);
   q.Begin();Assert.IsFalse(q.Put(640,2,1300,24,out _,out _));
   Assert.AreEqual(1,q.skipped);
  }
 }
}
