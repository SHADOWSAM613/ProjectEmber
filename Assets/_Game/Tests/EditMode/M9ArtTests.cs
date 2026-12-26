using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
namespace Ember.Tests
{
    public sealed class M9ArtTests
    {
        [Test] public void M901_TwelveDistinctMarks(){
            var hashes=new HashSet<int>();
            var glyphs=Resources.Load<TextAsset>("EmberZhChars").text;
            var build=new RunBuild();
            for(int i=0;i<12;i++){
                var key=(Relic)i;
                foreach(char ch in RelicArt.Preview(key,build,100))Assert.IsTrue(glyphs.Contains(ch.ToString()),ch.ToString());
                var icon=RelicArt.Make(key);
                try{
                    int sum=0,hash=17;
                    foreach(var c in icon.GetPixels32()){
                        if(c.a>128)sum++;
                        hash=unchecked(hash*31+c.a);
                    }
                    Assert.Greater(sum,400);
                    Assert.IsTrue(hashes.Add(hash));
                }finally{Object.DestroyImmediate(icon);}
            }
        }
        [Test] public void M902_NoPreviewSideEffects(){
            var build=new RunBuild();
            build.Take(Relic.Blade);build.Take(Relic.Bolt);build.Take(Relic.Shade);
            build.Swing(20,false,out _);build.Swing(20,false,out _);build.ArmDodge();
            StringAssert.Contains("72 → 101",RelicArt.Preview(Relic.Crush,build,100));
            StringAssert.Contains("72 → 108",RelicArt.Preview(Relic.Shade,build,100));
            Assert.AreEqual(36,build.Swing(20,false,out bool storm));
            Assert.IsTrue(storm);Assert.AreEqual(3,build.Owned.Count);
            Assert.IsFalse(build.Eligible(Relic.Blast));
        }
        [Test] public void M903_AuditSeed(){
            var b=new RunBuild();var rng=new System.Random(35420856);
            CollectionAssert.Contains(b.Roll(rng),Relic.Burn);Assert.IsTrue(b.Take(Relic.Burn));
            CollectionAssert.Contains(b.Roll(rng),Relic.Blast);
        }
    }
}
