using NUnit.Framework;
using System.Linq;
using UnityEditor;
namespace Ember.Tests
{
    public sealed class RunRulesTests
    {
        [Test] public void D01_Catalog(){
            foreach(Relic key in System.Enum.GetValues(typeof(Relic))){
                var d=AssetDatabase.LoadAssetAtPath<RelicDefinition>("Assets/_Game/Settings/Run/"+key+".asset");
                Assert.IsNotNull(d);Assert.AreEqual(key,d.id);Assert.IsNotEmpty(d.description);
            }
        }
        [Test] public void D02_Offers(){
            for(int seed=0;seed<128;seed++){
                var build=new RunBuild();var rng=new System.Random(seed);
                for(int room=0;room<5;room++){
                    var a=build.Roll(rng);
                    Assert.AreEqual(3,a.Distinct().Count());Assert.That(a.All(build.Eligible));
                    if(!build.Has(Relic.Burn))CollectionAssert.DoesNotContain(a,Relic.Blast);
                    Assert.IsTrue(build.Take(a[0]));Assert.IsFalse(build.Take(a[0]));
                }
            }
        }
        [Test] public void D03_Stats(){
            var b=new RunBuild();
            foreach(var key in new[]{Relic.Blade,Relic.Crush,Relic.Echo,Relic.Haste,Relic.Fury,Relic.Shade,Relic.Wind,Relic.Bolt})b.Take(key);
            Assert.AreEqual(4.8f,b.HeavySeconds);Assert.AreEqual(1.12f,b.MoveFactor);
            Assert.AreEqual(1.15f,b.Rate(40,100),.0001);Assert.AreEqual(1.45f,b.Rate(39,100),.0001);
            b.ArmDodge();Assert.AreEqual(36,b.Swing(20,false,out bool lightning));Assert.IsFalse(lightning);
            Assert.AreEqual(101,b.Swing(60,true,out lightning));Assert.IsFalse(lightning);
            Assert.AreEqual(24,b.Swing(20,false,out lightning));Assert.IsFalse(lightning);
            b.Swing(20,false,out lightning);Assert.IsTrue(lightning);
        }
    }
}
