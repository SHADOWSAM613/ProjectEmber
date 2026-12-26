using NUnit.Framework;
using Ember.Roam;
namespace Ember.Tests {
 public class HuntTests {
  [Test] public void M3001_Guard(){Assert.IsTrue(TrialProbe.Check().Length>0);}
  [Test] public void M3002_Lock(){Assert.AreEqual(23,TrialProbe.Chase(true,false));Assert.AreEqual(0,TrialProbe.Chase(true,true));}
  [Test] public void M3003_Reset(){Assert.IsFalse(new Road(2600).hunt);Assert.IsFalse(new Road(2600){hunt=true}.Armored(new Foe{type=3,guard=1,wind=.4f}));}
 }
}
