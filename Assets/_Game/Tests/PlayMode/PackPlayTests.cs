using UnityEngine;
using System.Collections;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class PackPlayTests {
        RunDirector run;EnemyBrain a,b,c;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(16023);run.room.Step(.81f);
            var units=run.room.Enemies;a=units[0];b=units[1];c=units[2];
            var p=run.room.player.transform.position;p.y=0;
            a.transform.position=p+Vector3.forward;b.transform.position=p+Vector3.right;
            c.transform.position=p+Vector3.left;Physics.SyncTransforms();
        }
        [Test] public void M2303_Normal(){
            run.Challenge=false;
            a.Begin(a.data.primary,Vector3.back);b.Tick(.01f);
            Assert.AreEqual(BrainState.Windup,b.State);Assert.AreEqual(0,b.WaitSteps);
        }
        [Test] public void M2304_Challenge(){
            run.Challenge=true;
            a.Begin(a.data.primary,Vector3.back);b.Tick(.01f);
            Assert.Greater(b.WaitSteps,0);Assert.AreEqual(0,b.Serial);
            a.Tick(.37f);b.Tick(.01f);
            Assert.AreEqual(BrainState.Windup,b.State);
            Assert.AreEqual(b.data.primary.windup,b.Left,.011f);
            Assert.AreEqual(1,b.Serial);
        }
        [Test] public void M2305_Ranks(){
            var units=new[]{a,b,c};System.Array.Sort(units,(x,y)=>x.Id.CompareTo(y.Id));
            var r=run.room;var p=r.player.transform.position;p.y=0;
            Assert.AreEqual(0,PackTactics.Wing(units[0],r,p,out _));
            Assert.AreEqual(1,PackTactics.Wing(units[1],r,p,out _));
            Assert.AreEqual(-1,PackTactics.Wing(units[2],r,p,out _));
            units[0].transform.position=p+Vector3.forward*11;
            Assert.AreEqual(0,PackTactics.Wing(units[1],r,p,out _));
        }
    }
}
