using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M15HudTests {
        RunDirector run;
        [UnitySetUp]public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(15);
        }
        [Test]public void M1503_AccurateAndReadOnly(){
            var b=run.Build;b.Take(Relic.Bolt);b.Take(Relic.Shade);
            var data=run.room.player.Combat.Attacks;
            run.Prepare(data[0],0);run.Prepare(data[1],1);b.ArmDodge();
            for(int i=0;i<24;i++){
                Assert.AreEqual("轻击→提线",RelicStatus.Label(Relic.Bolt,RelicStatus.Bolt(b)));
                Assert.AreEqual("替身 +50%",RelicStatus.Label(Relic.Shade,RelicStatus.Shade(b)));
            }
            Assert.AreEqual(30,run.Prepare(data[0],0).Damage);
            Assert.AreEqual(0,RelicStatus.Shade(b));Assert.AreEqual(0,RelicStatus.Bolt(b));
            run.NewRun(16);Assert.AreEqual(-1,RelicStatus.Bolt(run.Build));
        }
        [Test]public void M1504_DamageRecovery(){
            run.Build.Take(Relic.Fury);var r=run.room;r.Step(.81f);
            r.StrikePlayer(1,1,new Strike{type=MoveType.Shot,damage=61},Vector3.forward);
            Assert.AreEqual(1,RelicStatus.Fury(run.Build,r.HP.Current,r.HP.Max));
            r.HP.Heal(1);Assert.AreEqual(0,RelicStatus.Fury(run.Build,r.HP.Current,r.HP.Max));
            string glyphs=Resources.Load<TextAsset>("EmberZhChars").text;
            foreach(var key in new[]{Relic.Bolt,Relic.Shade,Relic.Fury})
                for(int i=0;i<=2;i++)foreach(char ch in RelicStatus.Label(key,i))
                    if(ch>127)Assert.IsTrue(glyphs.Contains(ch.ToString()));
        }
    }
}
