using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class PackRulesTests {
        [Test] public void M2301_Beat(){
            Assert.IsTrue(PackTactics.Hold(BrainState.Windup,Species.Acolyte,.359f));
            Assert.IsTrue(PackTactics.Hold(BrainState.Windup,Species.Guardian,0));
            Assert.IsFalse(PackTactics.Hold(BrainState.Windup,Species.Acolyte,.36f));
            Assert.IsFalse(PackTactics.Hold(BrainState.Active,Species.Guardian,0));
            Assert.IsFalse(PackTactics.Hold(BrainState.Windup,Species.Archer,0));
            Assert.IsFalse(PackTactics.Hold(BrainState.Windup,Species.Regent,0));
        }
        [Test] public void M2302_Wings(){
            var a=PackTactics.Approach(Vector3.forward,1,false);
            var b=PackTactics.Approach(Vector3.forward,-1,false);
            var c=PackTactics.Approach(Vector3.forward,1,true);
            Assert.Greater(a.x,0);Assert.AreEqual(-a.x,b.x,.001f);
            Assert.Greater(c.x,a.x);Assert.Greater(c.z,.7f);
            Assert.AreEqual(1,c.magnitude,.001f);
        }
    }
}
