using NUnit.Framework;
namespace Ember.Tests {
    public sealed class RegentSealRulesTests {
        [Test] public void M2401_Envelope(){
            var a=RegentSeal.Opening();var b=RegentSeal.Reprise();
            Assert.AreEqual(MoveType.Eruption,a.type);Assert.AreEqual(a.type,b.type);
            Assert.AreEqual(2.65f,a.range,.001f);Assert.AreEqual(2.15f,b.range,.001f);
            Assert.AreEqual(180f,b.halfWidth,.001f);
        }
        [Test] public void M2402_CounterWindow(){
            var a=RegentSeal.Opening();var b=RegentSeal.Reprise();
            Assert.AreEqual(.86f,a.windup,.001f);Assert.AreEqual(.78f,b.windup,.001f);
            Assert.AreEqual(1.20f,a.active+a.recovery+b.windup,.001f);
            Assert.AreEqual(1.12f,b.recovery,.001f);
        }
    }
}
