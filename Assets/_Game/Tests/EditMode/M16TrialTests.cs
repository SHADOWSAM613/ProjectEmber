using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests {
    public sealed class M16TrialTests {
        [Test]public void M1601_Routes(){
            Relic[] first={Relic.Burn,Relic.Bolt,Relic.Shade};
            Relic[] second={Relic.Blast,Relic.Haste,Relic.Fury};
            for(int slot=1;slot<=3;slot++){
                var build=new RunBuild();
                var rng=new System.Random(TrialRoutes.Seed(slot));
                CollectionAssert.Contains(build.Roll(rng),first[slot-1]);
                Assert.IsTrue(build.Take(first[slot-1]));
                CollectionAssert.Contains(build.Roll(rng),second[slot-1]);
            }
        }
        [Test]public void M1602_Glyphs(){
            string chars=Resources.Load<TextAsset>("EmberZhChars").text;
            for(int slot=0;slot<4;slot++)
                foreach(char c in TrialRoutes.Name(slot)+TrialRoutes.Hint(slot))
                    if(c>127)Assert.IsTrue(chars.Contains(c.ToString()));
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>TrialRoutes.Seed(0));
        }
    }
}
