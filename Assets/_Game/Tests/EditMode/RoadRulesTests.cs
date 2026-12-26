using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class RoadRulesTests {
  [Test]public void M2601_Wall(){
   var a=new Road(2600);V p=new V(14,0);V end=a.Walk(p,new V(14,0),false);
   Assert.Less(end.x,19);Assert.IsFalse(a.Sight(p,new V(31,0)));
   Assert.IsTrue(a.Sight(p,new V(14,14)));
  }
  [Test]public void M2602_KeepAll(){
   var a=new Road(2600){xp=2,rank=2,tickets=2,held=1,hp=43,cool=2,rollCd=.34f};
   a.cache[0]=1;a.cache[1]=2;
   string bank=a.Bank;
   foreach(int i in new[]{1,2,0}){Assert.IsTrue(a.Equip(i));Assert.AreEqual(bank,a.Bank);Assert.AreEqual(2f,a.cool);Assert.AreEqual(.34f,a.rollCd);}
  }
  [Test]public void M2603_Delayed(){
   var a=new Road(2600);a.mobs.Clear();
   for(int i=1;i<=3;i++)a.mobs.Add(new Foe{hp=80,max=80,p=new V(i*2,0),home=new V(i*2,0),rest=9});
   a.Step(new Order{heavy=true});for(int j=0;j<21;j++)a.Step(default);
   Assert.AreEqual(3,a.pending);Assert.AreEqual(0,a.kills);Assert.IsFalse(a.Equip(1));
   for(int j=0;j<15;j++)a.Step(default);
   Assert.AreEqual(3,a.executed);Assert.AreEqual(3,a.kills);Assert.AreEqual(1,a.tickets);
  }
  [Test]public void M2604_Kit(){
   var a=new Road(2600);a.mobs.Clear();
   for(int i=0;i<3;i++){
    a.Equip(i);for(int n=0;n<3;n++){a.Step(new Order{light=true});while(a.Busy)a.Step(default);}
    while(a.cool>0)a.Step(default);
    a.Step(new Order{heavy=true});while(a.Busy)a.Step(default);
   }
   Assert.AreEqual(4095,a.attackMask);
  }
  [Test]public void M2609_ReturnBoth(){
   var a=new Road(2600);a.mobs.Clear();
   foreach(var dest in new[]{new V(14,0),new V(14,14),new V(31,14),new V(31,-14),new V(31,14)}){
    for(int i=0;i<400&&(a.pos-dest).Len>.12f;i++)a.Step(new Order{move=dest-a.pos});
    Assert.Less((a.pos-dest).Len,.15f);
   }
   Assert.IsTrue(a.Has(1)&&a.Has(2));Assert.AreEqual(150,a.max);Assert.AreEqual(132,a.Power);
   Assert.AreEqual(3,a.xp);string saved=a.Bank;Assert.IsTrue(a.Equip(2));Assert.AreEqual(saved,a.Bank);
  }
  [Test]public void M2605_ClosedPath(){
   var a=new Road(2600);a.mobs.Clear();a.pos=new V(18,0);
   a.mobs.Add(new Foe{p=new V(27,0),home=new V(27,0),hp=90,rest=20});
   a.Step(new Order{heavy=true});for(int i=0;i<50;i++)a.Step(default);
   Assert.Less(a.pos.x,19);Assert.AreEqual(0,a.damage);
  }
 }
}
