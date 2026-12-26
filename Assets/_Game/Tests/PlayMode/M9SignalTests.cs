using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class M9SignalTests
    {
        RunDirector run;
        RoomController room;
        RelicDisplay fx;
        [UnitySetUp]public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");
            yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(901);room=run.room;
            fx=run.GetComponent<RelicDisplay>();Assert.NotNull(fx);
            room.Step(.81f);yield return null;
        }
        [UnityTest]public IEnumerator M904_BurnChainAndClear(){
            Assert.IsTrue(run.Build.Take(Relic.Burn));Assert.IsTrue(run.Build.Take(Relic.Blast));
            var a=room.Enemies[0];var b=room.Enemies[1];
            a.transform.position=Vector3.forward;b.transform.position=Vector3.right;
            room.Enemies[2].transform.position=Vector3.back*7;Physics.SyncTransforms();
            Assert.IsTrue(a.life.TryApplyDamage(new DamageInfo(room.player.gameObject,1,"Light1",56,a.transform.position,Vector3.forward)));
            run.ResolveEffects(.5f);yield return null;
            Assert.AreEqual(35,b.life.Current);Assert.AreEqual(1,fx.BurnHits);
            Assert.AreEqual(1,fx.Bursts);Assert.AreEqual(1,fx.BlastHits);
            Assert.AreEqual(13,fx.VisibleMask);
            run.Pause();yield return null;Assert.AreEqual(0,fx.OnScreen);
            run.NewRun(902);yield return null;
            Assert.AreEqual(0,fx.VisibleMask);Assert.AreEqual(0,fx.SettlementLeaks);
            Assert.AreEqual(0,run.Build.Owned.Count);
        }
        [UnityTest]public IEnumerator M905_StormWithoutExtraDamage(){
            run.Build.Take(Relic.Bolt);
            var pc=room.player.Combat;pc.HitStop.Enabled=false;
            for(int i=0;i<3;i++)room.Enemies[i].transform.position=Vector3.forward*(1+i*.55f);
            Physics.SyncTransforms();
            for(int i=0;i<3;i++){
                foreach(var e in room.Enemies)e.life.ResetToFull();
                Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
                pc.Advance(.4f,Vector3.forward);run.ResolveEffects(.01f);
            }
            yield return null;
            Assert.AreEqual(25,room.Enemies[0].life.Current);
            Assert.AreEqual(3,fx.StormHits);Assert.AreEqual(2,fx.VisibleMask);
            Assert.AreEqual(0,fx.ReusedLive);
            room.Step(.25f);yield return null;
            Assert.AreEqual(0,fx.OnScreen);
        }
    }
}
