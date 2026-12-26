using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M14BenefitsTests {
        RunDirector run;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(141);run.room.Step(.81f);
        }
        [Test]public void M1403_HealAndLastTick(){
            var r=run.room;
            run.Build.Take(Relic.Burn);run.Build.Take(Relic.Leech);
            r.StrikePlayer(1,1,new Strike{type=MoveType.Shot,damage=1},Vector3.forward);
            Assert.AreEqual(99,r.HP.Current);
            var e=r.Enemies[0];
            Assert.IsTrue(e.life.TryApplyDamage(new DamageInfo(r.player.gameObject,1,"Light1",58,e.transform.position,Vector3.forward)));
            run.ResolveEffects(.5f);
            Assert.AreEqual(2,run.Benefits.Burn);Assert.AreEqual(1,run.Benefits.Healing);
            Assert.AreEqual(100,r.HP.Current);Assert.AreEqual(run.Record.Effects,run.Benefits.Total);
            run.SendMessage("Reward");Assert.IsTrue(run.Choose(0));run.Travel();
            Assert.AreEqual(1,run.Benefits.Healing);Assert.AreEqual(2,run.Benefits.Burn);
            run.NewRun(142);Assert.IsTrue(run.Benefits.Empty);
        }
        [Test]public void M1404_AllDetails(){
            string chars=Resources.Load<TextAsset>("EmberZhChars").text;
            foreach(Relic id in System.Enum.GetValues(typeof(Relic)))Assert.IsTrue(run.Build.Take(id));
            foreach(Relic id in run.Build.Owned){
                string line=run.Benefits.Detail(id,run);
                Assert.IsNotEmpty(line);
                foreach(char c in line)if(c>127)Assert.IsTrue(chars.Contains(c.ToString()));
            }
            Assert.AreEqual("轻击一段 24   ·   重击 101",run.Benefits.Detail(Relic.Blade,run));
        }
    }
}
