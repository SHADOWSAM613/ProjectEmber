using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class RegentSealPlayTests {
        RunDirector run;EnemyBrain boss;Transform hero;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(16023);
            for(int i=0;i<5;i++){
                run.SendMessage("Reward");Assert.IsTrue(run.Choose(0));run.Travel();
            }
            Assert.IsTrue(run.InFinal);
            run.room.Step(.81f);boss=run.room.Enemies[0];hero=run.room.player.transform;
            Assert.AreEqual(Species.Regent,boss.data.kind);
            boss.transform.position=Vector3.forward*2;hero.position=Vector3.zero;
            Physics.SyncTransforms();
            Assert.IsTrue(boss.life.TryApplyDamage(new DamageInfo(hero.gameObject,701,"Fixture",450,boss.Position,Vector3.zero)));
            Assert.IsTrue(boss.Enraged);
            // Cancel any entrance charge with a short harmless fixture action.
            boss.Begin(new Strike(MoveType.Slam,1,.04f,.02f,.02f,.2f,180),Vector3.back);
            boss.Tick(.081f);
            Assert.AreEqual(1,boss.SealBeat);
            Assert.AreEqual(BrainState.Windup,boss.State);
        }
        [Test] public void M2403_Snapshot(){
            int hp=run.room.HP.Current;int serial=boss.Serial;
            hero.position=Vector3.right*3;Physics.SyncTransforms();
            boss.Tick(boss.Left+.001f);
            Assert.AreEqual(Vector3.zero,boss.Origin);
            Assert.AreEqual(Vector3.right*3,boss.EchoPoint);
            hero.position=Vector3.left*3;Physics.SyncTransforms();
            boss.Tick(.43f);
            Assert.AreEqual(2,boss.SealBeat);Assert.AreEqual(serial+1,boss.Serial);
            Assert.AreEqual(Vector3.right*3,boss.Origin);
            boss.Tick(.90f);
            Assert.AreEqual(hp,run.room.HP.Current);
            Assert.AreEqual(BrainState.Recovery,boss.State);
        }
        [Test] public void M2404_SingleContact(){
            int hp=run.room.HP.Current;
            boss.Tick(boss.Left+.11f);
            Assert.AreEqual(hp-18,run.room.HP.Current);
            boss.Tick(1.18f);
            Assert.AreEqual(hp-30,run.room.HP.Current);
            Assert.AreEqual(2,boss.SealBeat);
            boss.Tick(.20f);Assert.AreEqual(hp-30,run.room.HP.Current);
        }
        [UnityTest] public IEnumerator M2405_StopAndReset(){
            boss.Tick(boss.Left+.01f);int serial=boss.Serial;
            run.Pause();float left=boss.Left;yield return null;
            Assert.AreEqual(left,boss.Left);run.Pause();
            boss.Stop();boss.Tick(2f);
            Assert.AreEqual(0,boss.SealBeat);Assert.AreEqual(serial,boss.Serial);
            run.NewRun(16023);run.room.Step(.81f);
            foreach(var e in run.room.Enemies)Assert.AreEqual(0,e.SealBeat);
        }
    }
}
