using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class ScissorPlayTests {
        RunDirector run;
        EnemyBrain a,b,c;
        readonly Vector3 origin=new Vector3(0,0,-2);
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(16023);
            var room=run.room;room.Step(.81f);
            a=room.Enemies[0];b=room.Enemies[1];c=room.Enemies[2];
            a.transform.position=origin;
            b.transform.position=Vector3.zero;
            c.transform.position=new Vector3(0,0,1.5f);
            room.player.transform.position=Vector3.forward*3;
            Physics.SyncTransforms();
            run.Build.Take(Relic.Burn);run.Build.Take(Relic.Blast);
            Assert.IsTrue(run.Stagecraft.SetPrint(origin));
        }
        [Test] public void M2203_SplitAndOverlap(){
            run.ResolveEffects(.499f);Assert.AreEqual(60,b.life.Current);
            run.ResolveEffects(.002f);
            Assert.AreEqual(11,a.life.Current);
            Assert.AreEqual(35,b.life.Current);
            Assert.AreEqual(35,c.life.Current);
            Assert.AreEqual(75,run.Benefits.Blast);
            Assert.AreEqual(24,run.Benefits.Burn);
            run.ResolveEffects(1);Assert.AreEqual(75,run.Benefits.Blast);
            Assert.AreEqual(0,run.Stagecraft.Tickets);
        }
        [Test] public void M2204_WallPreservesFeet(){
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{
                wall.transform.position=new Vector3(0,1,-1);
                wall.transform.localScale=new Vector3(2,3,.2f);Physics.SyncTransforms();
                Assert.IsFalse(ScissorLine.Open(origin,Vector3.forward*3));
                run.ResolveEffects(.51f);
                Assert.AreEqual(36,a.life.Current);Assert.AreEqual(60,b.life.Current);
                Assert.AreEqual(35,c.life.Current);Assert.AreEqual(25,run.Benefits.Blast);
            }finally{Object.DestroyImmediate(wall);}
        }
        [UnityTest] public IEnumerator M2205_ViewAndReset(){
            var cues=run.GetComponent<StageCues>();
            yield return null;Assert.AreEqual(384,cues.Bits&384);
            run.Pause();yield return null;Assert.AreEqual(0,cues.Bits);
            run.Pause();run.Stagecraft.ClearBoard();yield return null;
            Assert.AreEqual(0,cues.Bits);run.ResolveEffects(.6f);
            Assert.AreEqual(0,run.Benefits.Blast);
            run.NewRun(16008);yield return null;Assert.AreEqual(0,cues.Bits);
            foreach(var item in run.library)if(item.id==Relic.Blast)StringAssert.Contains("连线",item.description);
        }
    }
}
