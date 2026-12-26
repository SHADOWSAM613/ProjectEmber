using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests {
    public sealed class M19StageTests {
        RunDirector run;RoomController room;EnemyBrain a,b;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            run=Object.FindFirstObjectByType<DemoShell>().run;
            run.clock.manual=true;run.NewRun(16023);room=run.room;room.Step(.81f);
            a=room.Enemies[0];b=room.Enemies[1];
            a.transform.position=Vector3.forward;b.transform.position=Vector3.right*3;
            room.Enemies[2].transform.position=Vector3.back*7;Physics.SyncTransforms();
        }
        void Hit(EnemyBrain e,int id){
            Assert.IsTrue(e.life.TryApplyDamage(new DamageInfo(room.player.gameObject,id,"Light1",1,e.Position,Vector3.forward)));
        }
        [Test] public void M1903_RecastNotHoming(){
            run.Build.Take(Relic.Burn);run.Build.Take(Relic.Blast);Hit(a,1);
            a.transform.position=Vector3.forward*4;
            room.player.transform.position=Vector3.right*2.8f;Physics.SyncTransforms();
            run.ResolveEffects(.51f);
            Assert.AreEqual(59,a.life.Current);Assert.AreEqual(35,b.life.Current);
            Assert.AreEqual(0,run.Benefits.Burn);Assert.AreEqual(25,run.Benefits.Blast);
            Assert.AreEqual(1,run.Stagecraft.Tickets);
        }
        [Test] public void M1904_PaidSwing(){
            Hit(a,1);Hit(b,1);Assert.AreEqual(1,run.Stagecraft.Tickets);
            Hit(a,2);Hit(a,3);run.Pause();Assert.IsFalse(run.Pledge());run.Pause();
            Assert.IsTrue(run.Pledge());var raw=room.player.Combat.Attacks[3];
            var paid=run.Prepare(raw,3);
            Assert.AreEqual(84,paid.Damage);Assert.AreEqual(5f,paid.Radius,.001f);
            Assert.AreEqual(raw.TotalDuration,paid.TotalDuration,.001f);
            Assert.AreEqual(60,run.Prepare(raw,3).Damage);
            Assert.AreEqual(3.5f,raw.Radius,.001f);Assert.AreEqual(0,run.Stagecraft.Pledged);
            Hit(a,4);run.Pledge();run.NewRun(9);Assert.AreEqual(0,run.Stagecraft.Pledged);
        }
        [Test] public void M1906_DodgeOnce(){
            run.Build.Take(Relic.Shade);
            Assert.IsTrue(room.player.Dodge.TryStart(Vector3.forward,Vector3.forward));
            run.Build.ArmDodge();
            var hit=new Strike{type=MoveType.Shot,damage=10};
            room.StrikePlayer(1,1,hit,Vector3.forward);
            room.StrikePlayer(1,2,hit,Vector3.forward);
            Assert.AreEqual(100,room.HP.Current);Assert.AreEqual(1,run.Stagecraft.Tickets);
            run.NewRun(7);Assert.AreEqual(0,run.Stagecraft.Tickets);
        }
        [Test] public void M1907_Pillar(){
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try{
                wall.transform.position=new Vector3(0,1,.5f);
                wall.transform.localScale=new Vector3(.4f,3,.2f);
                Physics.SyncTransforms();
                run.Build.Take(Relic.Bolt);var raw=room.player.Combat.Attacks[0];
                for(int i=0;i<3;i++)run.Prepare(raw,0);
                Hit(a,11);run.ResolveEffects(.01f);
                Assert.AreEqual(0,run.Benefits.Storm);Assert.AreEqual(59,a.life.Current);
            }finally{Object.DestroyImmediate(wall);}
        }
        [Test] public void M1908_WhiffSpends(){
            var pc=room.player.Combat;pc.HitStop.Enabled=false;
            run.Stagecraft.Contact(999);
            Assert.IsTrue(run.Pledge());
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.back));
            Assert.AreEqual(28,pc.CurrentAttack.Damage);Assert.AreEqual(2.7f,pc.CurrentAttack.Radius,.001f);
            pc.Advance(.4f,Vector3.back);
            Assert.AreEqual(0,run.Stagecraft.Tickets);Assert.AreEqual(0,run.Stagecraft.Pledged);
            Assert.AreEqual(60,a.life.Current);
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
            Assert.AreEqual(20,pc.CurrentAttack.Damage);
        }
        [Test] public void M1905_CrossingOnly(){
            run.Build.Take(Relic.Bolt);var raw=room.player.Combat.Attacks[0];
            a.transform.position=Vector3.right*2;
            b.transform.position=Vector3.forward*2;
            room.Enemies[2].transform.position=Vector3.left;
            room.player.transform.position=Vector3.left*2;run.Build.ArmDodge();
            room.player.transform.position=Vector3.zero;Physics.SyncTransforms();
            for(int i=0;i<3;i++)run.Prepare(raw,0);
            Hit(a,5);run.ResolveEffects(.01f);
            Assert.AreEqual(44,a.life.Current);Assert.AreEqual(60,b.life.Current);
            Assert.AreEqual(45,room.Enemies[2].life.Current);
            Assert.AreEqual(30,run.Benefits.Storm);Assert.AreEqual(1,run.Stagecraft.Tickets);
        }
    }
}
