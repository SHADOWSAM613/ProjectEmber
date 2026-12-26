using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class M6ImpactTests
    {
        DemoShell demo;
        PlayerCombat pc;
        ImpactRig rig;
        RoomController room;
        [UnitySetUp] public IEnumerator Load(){
            SceneManager.LoadScene("EmberDemo");
            yield return null;yield return null;
            demo=Object.FindFirstObjectByType<DemoShell>();
            demo.run.clock.manual=true;demo.run.NewRun(501);
            rig=demo.Rig;room=demo.run.room;pc=room.player.Combat;
        }
        [Test] public void M603_WhiffNoImpact(){
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Heavy,Vector3.forward));
            Assert.IsFalse(pc.TryBeginAttack(AttackKind.Heavy,Vector3.forward));
            pc.Advance(.50f);
            Assert.AreEqual(1,rig.HeavyReleases);
            Assert.AreEqual(0,rig.HeavyHits);
            Assert.AreEqual(0,rig.Contacts);
            Assert.AreEqual(0,rig.Kicks);
            Assert.IsFalse(pc.HitStop.IsActive);
        }
        [Test] public void M604_OneImpactThreeKills(){
            room.Step(.81f);
            Assert.AreEqual(3,room.Enemies.Count);
            for(int i=0;i<3;i++)room.Enemies[i].transform.position=Quaternion.Euler(0,i*120,0)*Vector3.forward*1.65f;
            Physics.SyncTransforms();
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Heavy,Vector3.forward));
            pc.Advance(.299f);Assert.AreEqual(0,rig.HeavyHits);
            pc.Advance(.002f);
            Assert.AreEqual(1,rig.HeavyReleases);
            Assert.AreEqual(1,rig.HeavyHits);
            Assert.AreEqual(3,rig.Contacts);
            Assert.AreEqual(3,demo.run.Kills);
            Assert.AreEqual(.070f,pc.HitStop.Remaining,.0001f);
            Assert.IsFalse(pc.CanCancelWithDodge);
            pc.HitStop.Advance(.07f);pc.Advance(.15f);
            Assert.IsTrue(pc.CanCancelWithDodge);
            Assert.AreEqual(1,rig.HeavyHits);
            pc.CancelAttack();
            Assert.IsFalse(pc.TryBeginAttack(AttackKind.Heavy,Vector3.forward));
            demo.run.NewRun(502);
            Assert.Greater(rig.Age,.3f);
        }
        [Test] public void M605_MuteAndLight(){
            rig.SetMute(true);
            int count=demo.Sounds;
            room.Step(.81f);
            room.Enemies[0].transform.position=Vector3.forward*1.5f;
            Physics.SyncTransforms();
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
            pc.Advance(.12f);
            Assert.AreEqual(1,rig.LightHits);Assert.AreEqual(0,rig.HeavyHits);
            Assert.AreEqual(40,room.Enemies[0].life.Current);
            Assert.AreEqual(count,demo.Sounds);
            rig.SetMute(false);rig.Cue("choice");
            Assert.AreEqual(count+1,demo.Sounds);
        }
    }
}
