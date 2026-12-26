using NUnit.Framework;
using System.Collections.Generic;
namespace Ember.Tests {
    public sealed class M13PoolTests {
        [Test] public void M1301_AllRooms(){
            for(int seed=-64;seed<=64;seed++){
                var build=new RunBuild();
                var rng=new System.Random(seed);
                for(int i=1;i<=5;i++){
                    var original=build.Roll(rng);
                    var other=RelicRefresh.Draw(build,original,seed,i);
                    Assert.AreEqual(3,other.Length);
                    Assert.AreEqual(3,new HashSet<Relic>(other).Count);
                    CollectionAssert.AreEqual(other,RelicRefresh.Draw(build,original,seed,i));
                    foreach(var id in other){
                        Assert.IsTrue(build.Eligible(id));
                        CollectionAssert.DoesNotContain(original,id);
                    }
                    Assert.AreEqual(i-1,build.Owned.Count);
                    Assert.IsTrue(build.Take(original[i%3]));
                }
            }
        }
        [Test] public void M1302_MinimumPool(){
            var b=new RunBuild();
            foreach(var id in new[]{Relic.Heart,Relic.Leech,Relic.Wind,Relic.Blade})b.Take(id);
            var next=RelicRefresh.Draw(b,new[]{Relic.Haste,Relic.Bolt,Relic.Burn},int.MinValue,5);
            Assert.AreEqual(3,next.Length);
            CollectionAssert.DoesNotContain(next,Relic.Blast);
            foreach(var id in next)Assert.IsTrue(b.Eligible(id));
        }
    }
}
