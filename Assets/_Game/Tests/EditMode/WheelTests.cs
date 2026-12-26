using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class WheelTests {
  [Test] public void M3101_Direction(){
   Assert.AreEqual(3,Wheel31.Select(0,0,120));Assert.AreEqual(1,Wheel31.Select(2,0,-1));
   Assert.AreEqual(2,Wheel31.Select(0,0,-240));
  }
  [Test] public void M3102_Pending(){
   Assert.AreEqual(3,Wheel31.Select(0,2,-1));Assert.AreEqual(1,Wheel31.Select(0,2,1));
   Assert.AreEqual(2,Wheel31.Select(0,2,0));
  }
  [Test] public void M3103_Ticket(){
   var a=new Road(2600){tickets=1};a.Step(new Order{equip=Wheel31.Select(0,0,-1),place=true});
   Assert.AreEqual(1,a.weapon);Assert.AreEqual(0,a.tickets);Assert.AreEqual(0,a.oldWeapon);
  }
 }
}
