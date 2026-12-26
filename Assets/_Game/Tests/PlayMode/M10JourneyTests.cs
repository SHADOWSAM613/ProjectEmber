using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class M10JourneyTests
    {
        RunDirector run;
        CourtView court;
        [UnitySetUp]public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;run.clock.manual=true;
            court=run.room.GetComponent<CourtView>();run.NewRun(120);
        }
        [Test]public void M1003_ChangeAndRestore(){
            int start=court.Entries;
            var ground=GameObject.Find("Floor");var slab=ground.GetComponent<MeshRenderer>().sharedMaterial;
            var pos=ground.transform.position;
            int[] sizes={7,11,11,13,20,1};
            for(int i=1;i<=6;i++){
                Assert.IsTrue(court.Bound);Assert.AreEqual("Court"+i,court.Plate);
                Assert.AreEqual(sizes[i-1],CourtView.Count(run.room.definition));
                Assert.AreSame(slab,ground.GetComponent<MeshRenderer>().sharedMaterial);
                Assert.AreEqual(pos,ground.transform.position);Assert.IsTrue(ground.GetComponent<BoxCollider>().enabled);
                // Accelerated traversal for this fixture only. Standalone plays each wave.
                run.SendMessage("Reward");
                if(i<6){Assert.IsTrue(run.Choose(0));run.Travel();}
            }
            Assert.AreEqual(RunMode.Won,run.Mode);Assert.AreEqual(63,court.Mask);
            run.NewRun(121);Assert.AreEqual("Court1",court.Plate);Assert.AreEqual(start+6,court.Entries);
            Assert.AreEqual(0,run.Build.Owned.Count);
        }
        [Test]public void M1004_CappedTick(){
            var room=run.room;room.Step(.81f);
            run.Build.Take(Relic.Burn);
            var enemy=room.Enemies[0];
            Assert.IsTrue(enemy.life.TryApplyDamage(new DamageInfo(room.player.gameObject,1,"Light1",58,enemy.transform.position,Vector3.forward)));
            run.ResolveEffects(.5f);
            Assert.AreEqual(0,enemy.life.Current);Assert.AreEqual(2,run.Totals.Burn);
            Assert.AreEqual("留影 2",ZhUI.Effect(run.Pulse));
            run.NewRun(122);Assert.AreEqual(0,run.Totals.Hits);Assert.AreEqual("",run.Pulse);
        }
    }
}
