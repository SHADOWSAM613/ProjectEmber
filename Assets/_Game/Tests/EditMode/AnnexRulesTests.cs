using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class AnnexRulesTests {
  [Test]public void M2701_Loop(){
   for(int i=2600;i<2604;i++){
    var a=new Road(i);int s=a.sign;int z=s*a.bridge;
    Assert.IsTrue(a.Sight(new V(14,14*s),new V(14,z)));
    Assert.IsTrue(a.Sight(new V(14,z),new V(31,z)));
    Assert.IsTrue(a.Sight(new V(31,z),new V(31,14*s)));
    Assert.AreEqual(i>=2602,a.Ground(new V(23,22*s)));
   }
  }
  [Test]public void M2702_RecallLimits(){
   var a=new Road(2600){anchor=new V(0,0),pos=new V(3,0),markLeft=1};
   a.mobs.Clear();Assert.IsFalse(a.CanRecall);
   a.hasSeal=true;a.Step(new Order{recall=true});
   Assert.Less(a.pos.Len,.001f);Assert.AreEqual(1,a.recalls);Assert.IsFalse(a.CanRecall);
   a.returnCd=0;a.markLeft=1;a.pos=new V(14,0);Assert.IsFalse(a.CanRecall);
   a.pos=new V(14,8);a.anchor=new V(18,4);
   Assert.IsTrue(a.Ground(a.anchor));Assert.IsFalse(a.CanRecall);
   a.anchor=new V(14,5);a.markLeft=.01f;a.Step(default);Assert.IsFalse(a.CanRecall);
  }
  [Test]public void M2703_HitOnce(){
   var a=new Road(2600){hasSeal=true,anchor=new V(0,0),pos=new V(4,0),markLeft=1,held=2,cool=2};
   a.mobs.Clear();
   a.mobs.Add(new Foe{hp=90,p=new V(2,0),home=new V(2,0),rest=8});
   a.mobs.Add(new Foe{hp=90,p=new V(2,2),home=new V(2,2),rest=8});
   a.Step(new Order{recall=true});a.Step(new Order{recall=true});
   Assert.AreEqual(1,a.returnHits);Assert.AreEqual(48,a.returnDamage);Assert.AreEqual(2,a.held);
   Assert.IsTrue(a.cool>1.9f);Assert.IsTrue(a.Equip(2));Assert.IsTrue(a.hasSeal&&a.returnCd>3.9f);
  }
  [Test]public void M2704_Pair(){
   var a=new Road(2600){pos=new V(23,28)};
   a.Step(default);
   int winds=0,prior=-100;
   for(int n=0;n<180;n++){
    a.immune=1;
    int before=a.signals;
    a.Step(default);
    if(a.signals>before){Assert.AreEqual(1,a.signals-before);Assert.IsTrue(n-prior>=22);prior=n;winds++;}
   }
   Assert.IsTrue(winds>=2);
  }
 }
}
