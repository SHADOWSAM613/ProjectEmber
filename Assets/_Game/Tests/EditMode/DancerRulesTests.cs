using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class DancerRulesTests {
  [Test]public void M2801_Draw(){
   var a=new Road(2600);a.mobs.Clear();a.Step(new Order{heavy=true});
   float top=0;
   while(a.Busy){
    var p=DancerPose.Read(a);if(!a.hit)Assert.AreEqual(0f,p.draw);
    top=System.Math.Max(top,p.draw);a.Step(default);
   }
   Assert.IsTrue(top>.9f);Assert.AreEqual(-1,DancerPose.Read(a).style);
  }
  [Test]public void M2802_Freeze(){
   var a=new Road(2600);a.Step(new Order{light=true});a.Step(default);a.stop=.1f;
   var p=DancerPose.Read(a);a.Step(default);
   Assert.AreEqual(p.yaw,DancerPose.Read(a).yaw);Assert.AreEqual(p.drive,DancerPose.Read(a).drive);
  }
  [Test]public void M2803_Evade(){
   var a=new Road(2600);a.Step(new Order{roll=true});
   float top=0;
   for(int i=0;i<21;i++){top=System.Math.Max(top,DancerPose.Read(a).tuck);a.Step(default);}
   Assert.IsTrue(top>.95f);Assert.AreEqual(0f,DancerPose.Read(a).tuck);
  }
 }
}
