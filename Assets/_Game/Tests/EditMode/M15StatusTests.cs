using NUnit.Framework;
namespace Ember.Tests {
    public sealed class M15StatusTests {
        [Test]public void M1501_NextLight(){
            var b=new RunBuild();
            Assert.AreEqual(-1,RelicStatus.Bolt(b));
            b.Take(Relic.Bolt);Assert.AreEqual(0,RelicStatus.Bolt(b));
            b.Swing(20,false,out _);b.Swing(60,true,out _);
            Assert.AreEqual(1,RelicStatus.Bolt(b));
            b.Swing(20,false,out _);Assert.AreEqual(2,RelicStatus.Bolt(b));
            b.Swing(60,true,out bool heavy);Assert.IsFalse(heavy);
            Assert.AreEqual(2,RelicStatus.Bolt(b));
            b.Swing(20,false,out bool light);Assert.IsTrue(light);
            Assert.AreEqual(0,RelicStatus.Bolt(b));
            b.Swing(20,false,out _);b.EnterRoom();Assert.AreEqual(0,RelicStatus.Bolt(b));
        }
        [Test]public void M1502_ArmedAndThreshold(){
            var b=new RunBuild();b.Take(Relic.Haste);
            Assert.AreEqual(-1,RelicStatus.Fury(b,1,100));
            Assert.AreEqual(-1,RelicStatus.Shade(b));
            b.Take(Relic.Fury);b.Take(Relic.Shade);
            Assert.AreEqual(0,RelicStatus.Fury(b,50,125));
            Assert.AreEqual(1,RelicStatus.Fury(b,49,125));
            Assert.AreEqual(0,RelicStatus.Fury(b,0,125));
            b.ArmDodge();Assert.AreEqual(1,RelicStatus.Shade(b));
            Assert.AreEqual(90,b.Swing(60,true,out _));Assert.AreEqual(0,RelicStatus.Shade(b));
            b.ArmDodge();b.EnterRoom();Assert.AreEqual(0,RelicStatus.Shade(b));
        }
    }
}
