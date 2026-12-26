using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class RegentTests
    {
        RunDirector run;
        RoomController r;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberFinal");yield return null;yield return null;
            run=Object.FindFirstObjectByType<RunDirector>();r=run.room;
            run.clock.manual=true;run.NewRun(501);
        }
        void Hit(Health h,int amount,string key="isolated"){
            Assert.IsTrue(h.TryApplyDamage(new DamageInfo(r.player.gameObject,1,key,amount,h.transform.position,Vector3.forward)));
        }
        void Complete(){
            for(int i=0;i<r.definition.waves.Length;i++){
                r.Step(.81f);Assert.AreEqual(ArenaState.Fighting,r.State);
                foreach(var e in r.Enemies)Hit(e.life,999);
                r.Step(.01f);
                if(i<r.definition.waves.Length-1)r.Step(2.01f);
            }
            Assert.AreEqual(RunMode.Pick,run.Mode);
        }
        EnemyBrain Arrive(){
            for(int i=0;i<5;i++){
                Complete();Assert.IsTrue(run.Choose(0));
                if(i==4)Hit(r.HP,57);
                int before=r.HP.Current;
                run.Travel();
                Assert.AreEqual(before+(i==4?40:0),r.HP.Current);
            }
            Assert.IsTrue(run.InFinal);Assert.AreEqual(62,run.Kills);
            Assert.AreEqual(5,run.Build.Owned.Count);
            r.Step(.81f);
            return r.Enemies.Single();
        }
        [Test] public void E02_WinAndReset(){
            var boss=Arrive();
            Hit(boss.life,900);r.Step(.02f);
            Assert.AreEqual(RunMode.Won,run.Mode);
            Assert.AreEqual(63,run.Kills);
            Assert.AreEqual(0,run.Offers.Length);
            Assert.IsFalse(run.Choose(0));
            run.NewRun(31);Assert.AreEqual(1,run.Stage);Assert.AreEqual(0,run.Kills);
            Assert.AreEqual(100,r.HP.Current);Assert.AreEqual(0,run.Build.Owned.Count);
        }
        [Test] public void E03_HalfHealthAndLock(){
            var b=Arrive();
            Hit(b.life,449);Assert.IsFalse(b.Enraged);Hit(b.life,1);Assert.IsTrue(b.Enraged);
            b.transform.position=Vector3.forward*2;Physics.SyncTransforms();
            b.Tick(.01f);
            Assert.AreEqual(MoveType.Eruption,b.Skill.type);
            Assert.Less(b.Origin.magnitude,.01f);
            r.player.ResetForLab(Vector3.right*4,Quaternion.identity);Physics.SyncTransforms();
            int hp=r.HP.Current;b.Tick(1.02f);
            Assert.AreEqual(hp,r.HP.Current);Assert.Less(b.Origin.magnitude,.01f);
        }
        [Test] public void E04_OneHitAndDefeat(){
            var b=Arrive();
            b.transform.position=Vector3.forward*2;Physics.SyncTransforms();
            Hit(b.life,450);b.Tick(.01f);
            int hp=r.HP.Current;
            b.Tick(.84f);Assert.AreEqual(hp,r.HP.Current);
            b.Tick(.20f);Assert.AreEqual(hp-18,r.HP.Current);
            Hit(r.HP,999);r.Step(.01f);
            Assert.AreEqual(RunMode.Lost,run.Mode);Assert.AreEqual(BrainState.Stopped,b.State);
            run.NewRun(21);Assert.IsFalse(run.InFinal);Assert.AreEqual(0,r.Enemies.Count);
        }
    }
}
