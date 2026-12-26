using NUnit.Framework;
namespace Ember.Tests {
    public sealed class M14ReportTests {
        [Test]public void M1401_AppliedOnly(){
            var r=new RelicReport();
            Assert.IsTrue(r.Empty);
            r.Add("Ignition",1);r.Add("Storm",0);r.Leech(100,100);
            Assert.IsTrue(r.Empty);
            r.Add("Storm",15);r.Add("Storm",5);r.Add("Burn",2);r.Add("Blast",21);
            r.Leech(99,100);
            Assert.AreEqual(43,r.Total);Assert.AreEqual(2,r.StormHits);
            Assert.AreEqual(1,r.BurnHits);Assert.AreEqual(1,r.BlastHits);Assert.AreEqual(1,r.Healing);
        }
        [Test]public void M1402_PreviewDoesNotConsume(){
            var b=new RunBuild();b.Take(Relic.Blade);b.Take(Relic.Shade);b.Take(Relic.Bolt);
            b.Swing(20,false,out _);b.Swing(20,false,out _);b.ArmDodge();
            Assert.AreEqual(24,RelicReport.Preview(b,20,false,false));
            Assert.AreEqual(108,RelicReport.Preview(b,60,true,true));
            Assert.AreEqual(36,b.Swing(20,false,out bool lightning));
            Assert.IsTrue(lightning);
        }
    }
}
