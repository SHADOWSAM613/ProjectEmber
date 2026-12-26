using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M11LedgerTests {
        RunDirector run;
        [UnitySetUp]public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;run.clock.manual=true;
            run.NewRun(110);run.room.Step(.81f);
        }
        [Test]public void M1103_InvulnerableAndTaken(){
            var r=run.room;var d=r.player.Dodge;
            var s=new Strike{type=MoveType.Shot,damage=17};
            Assert.IsTrue(d.TryStart(Vector3.forward,Vector3.forward));
            r.StrikePlayer(1,1,s,Vector3.forward);
            Assert.AreEqual(1,run.Record.Avoided);Assert.AreEqual(100,r.HP.Current);
            d.Advance(.18f);r.StrikePlayer(1,2,s,Vector3.forward);
            Assert.AreEqual(17,run.Record.Taken);Assert.AreEqual(83,r.HP.Current);
            Assert.AreEqual(1,run.Record.Hits);Assert.AreEqual("射击",run.Record.Source);
        }
        [Test]public void M1104_CarryAndRestart(){
            var room=run.room;run.Build.Take(Relic.Burn);
            var e=room.Enemies[0];
            Assert.IsTrue(e.life.TryApplyDamage(new DamageInfo(room.player.gameObject,1,"Light1",58,e.transform.position,Vector3.forward)));
            run.ResolveEffects(.5f);
            Assert.AreEqual(58,run.Record.Light);Assert.AreEqual(2,run.Record.Effects);
            run.SendMessage("Reward");Assert.IsTrue(run.Choose(0));run.Travel();
            Assert.AreEqual(2,run.Stage);Assert.AreEqual(58,run.Record.Light);
            run.NewRun(111);Assert.IsTrue(run.Record.Empty);
        }
    }
}
