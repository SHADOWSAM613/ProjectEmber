using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class LabelTests {
  [Test] public void M3201_Separate(){
   var z=new Labels32();z.Begin();
   Assert.IsTrue(z.Put(600,300,100,30,out float x,out float y));
   Assert.IsTrue(z.Put(600,300,100,30,out float u,out float v));
   Assert.IsTrue(System.Math.Abs(x-u)>=102||System.Math.Abs(y-v)>=32);
  }
  [Test] public void M3202_Reserve(){
   var z=new Labels32();z.Begin();z.Reserve(0,0,1280,720);
   Assert.IsFalse(z.Put(400,300,100,20,out _,out _));
   z.Begin();Assert.IsTrue(z.Put(400,300,100,20,out _,out _));
   Assert.AreEqual(0,z.skipped);
  }
 }
}
