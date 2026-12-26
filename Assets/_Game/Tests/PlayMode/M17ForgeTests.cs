using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M17ForgeTests {
        RunDirector run;
        RoomController room;
        EnemyBrain a,b;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            room=run.room;
        }
        void StartRoom(){
            run.clock.manual=true;run.NewRun(16023);room.Step(.81f);
            a=room.Enemies[0];b=room.Enemies[1];
            a.transform.position=Vector3.forward;b.transform.position=Vector3.right;
            room.Enemies[2].transform.position=Vector3.back*7;
            Physics.SyncTransforms();
            run.Build.Take(Relic.Burn);
        }
        void Hit(string key,int n){
            Assert.IsTrue(a.life.TryApplyDamage(new DamageInfo(room.player.gameObject,1,key,n,a.Position,Vector3.forward)));
        }
        [UnityTest] public IEnumerator M1703_FixedPrint(){
            StartRoom();a.life.ConfigureMaxHp(180,null);
            Hit("Light1",20);run.ResolveEffects(.4f);
            var marks=run.GetComponent<ContactMarks>();
            yield return null;
            Assert.AreEqual(1,marks.Branded);
            Assert.IsTrue(a.life.TryApplyDamage(new DamageInfo(room.player.gameObject,2,"Light2",25,a.Position,Vector3.forward)));
            run.ResolveEffects(.101f);Assert.AreEqual(111,a.life.Current);
            Assert.AreEqual(24,run.Benefits.Burn);Assert.AreEqual(0,run.MarkCount);
            run.ResolveEffects(4);Assert.AreEqual(111,a.life.Current);
            run.NewRun(7);Assert.AreEqual(0,marks.Branded);Assert.AreEqual(0,marks.Visible);
        }
        [UnityTest] public IEnumerator M1704_TwinAtPlayer(){
            StartRoom();run.Build.Take(Relic.Blast);
            a.life.ConfigureMaxHp(180,null);
            Hit("Light1",20);Hit("Heavy",60);run.ResolveEffects(.49f);
            Assert.AreEqual(100,a.life.Current);Assert.AreEqual(60,b.life.Current);
            run.ResolveEffects(.011f);
            Assert.AreEqual(51,a.life.Current);Assert.AreEqual(35,b.life.Current);
            Assert.AreEqual(50,run.Benefits.Blast);Assert.AreEqual(24,run.Benefits.Burn);
            run.ResolveEffects(3f);Assert.AreEqual(35,b.life.Current);
            yield return null;
        }
        [UnityTest] public IEnumerator M1705_Challenge(){
            var kb=InputSystem.AddDevice<Keyboard>("ChallengeKeys");
            try{
                Assert.IsFalse(run.Challenge);
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.F2));yield return null;
                Assert.IsTrue(run.Challenge);StartRoom();
                room.StrikePlayer(a.Id,1,new Strike{damage=10,type=MoveType.Slash},Vector3.forward);
                Assert.AreEqual(87,room.HP.Current);
                InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;
                InputSystem.QueueStateEvent(kb,new KeyboardState(Key.F2));yield return null;
                Assert.IsFalse(run.Challenge);
                room.StrikePlayer(a.Id,2,new Strike{damage=10,type=MoveType.Slash},Vector3.forward);
                Assert.AreEqual(77,room.HP.Current);
            }finally{InputSystem.RemoveDevice(kb);}
        }
        [UnityTest] public IEnumerator M1706_CappedAndReset(){
            StartRoom();run.Build.Take(Relic.Blast);
            Hit("Light1",20);Hit("Heavy",38);run.ResolveEffects(.5f);
            Assert.AreEqual(2,run.Benefits.Burn);Assert.AreEqual(25,run.Benefits.Blast);
            Assert.AreEqual(1,run.Kills);
            StartRoom();Hit("Light1",20);Hit("Heavy",1);
            run.NewRun(81);run.ResolveEffects(1);
            Assert.IsTrue(run.Benefits.Empty);Assert.AreEqual(0,run.MarkCount);
            yield return null;
        }
    }
}
