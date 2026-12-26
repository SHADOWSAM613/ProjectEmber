using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class M8MotionTests
    {
        RoomController room;
        EmberMotion motion;
        PlayerCombat pc;
        [UnitySetUp] public IEnumerator Begin(){
            SceneManager.LoadScene("EmberDemo");
            yield return null;yield return null;
            var demo=Object.FindFirstObjectByType<DemoShell>();
            demo.run.clock.manual=true;demo.run.NewRun(802);
            room=demo.run.room;motion=room.GetComponent<EmberMotion>();pc=room.player.Combat;
            yield return null;
        }
        // Force only the terminal state in these PlayMode fixtures. Standalone
        // evidence must still earn the transitions via the normal input path.
        IEnumerator CheckSettlement(RunMode mode,bool attack){
            var view=pc.SwordView;
            var tip=view.Trail;
            if(attack){
                Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
                pc.Advance(.12f);
                Assert.IsTrue(view.IsArcVisible);
            }else{
                Assert.IsTrue(room.player.Dodge.TryStart(Vector3.forward,Vector3.forward));
            }
            tip.emitting=false;
            tip.AddPosition(Vector3.zero);tip.AddPosition(Vector3.right);
            Assert.GreaterOrEqual(tip.positionCount,2);
            tip.emitting=attack;
            int old=motion.Settled;
            typeof(RunDirector).GetProperty("Mode").SetValue(room.Run,mode);
            yield return null;
            Assert.AreEqual(old+1,motion.Settled);
            Assert.AreEqual(0,motion.Leftovers);
            Assert.AreEqual(0,motion.LatePoints);
            Assert.AreEqual(0,tip.positionCount);
            Assert.IsFalse(tip.enabled||tip.emitting||tip.gameObject.activeSelf);
            Assert.IsFalse(view.IsArcVisible||view.IsArcEdgeVisible||motion.Locator);
            Assert.AreEqual(0,motion.LiveLines);
            room.Run.NewRun(811);yield return null;
            Assert.IsTrue(tip.enabled&&tip.gameObject.activeInHierarchy);
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
            pc.Advance(.12f);
            Assert.IsTrue(tip.emitting&&view.IsArcVisible);
        }
        [UnityTest] public IEnumerator M805_WonDuringSwing(){
            yield return CheckSettlement(RunMode.Won,true);
        }
        [UnityTest] public IEnumerator M806_LostDuringDodge(){
            yield return CheckSettlement(RunMode.Lost,false);
        }
        [UnityTest] public IEnumerator M803_IndependentLimbsFreezeAndResume(){
            var root=room.player.transform;
            var left=root.Find("Visual/Joint3");var right=root.Find("Visual/Joint4");
            Assert.NotNull(left);Assert.NotNull(right);
            root.position+=.31f*Vector3.forward;
            var original=root.position;
            room.Step(.10f);yield return null;
            Assert.Greater(Mathf.Abs(motion.Stride),.2f);
            Assert.Greater((left.localPosition-right.localPosition).magnitude,.08f);
            Assert.Less((root.position-original).magnitude,.001f);
            Assert.AreEqual(0,root.Find("Visual").GetComponentsInChildren<Collider>(true).Length);
            room.Run.Pause();var held=left.localPosition;
            yield return null;yield return null;
            Assert.AreEqual(held,left.localPosition);room.Run.Pause();
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));pc.Advance(.12f);
            yield return null;
            Assert.AreEqual(CombatPhase.Active,pc.Phase);
            Assert.Greater(Mathf.Abs(motion.Twist),1);
            Assert.AreEqual(2.2f,pc.SwordView.CurrentArcRadius,.001f);
            Assert.AreEqual(110f,pc.SwordView.CurrentArcAngle,.001f);
        }
        [UnityTest] public IEnumerator M804_DeathDecoupledAndRestart(){
            room.Step(.81f);
            Assert.AreEqual(3,room.Enemies.Count);
            var victim=room.Enemies[0];
            victim.transform.position=Vector3.forward*1.55f;
            Physics.SyncTransforms();
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Heavy,Vector3.forward));
            pc.Advance(.301f);
            Assert.IsFalse(victim.gameObject.activeSelf);Assert.AreEqual(1,room.Run.Kills);
            Assert.AreEqual(1,motion.LiveAsh);
            Assert.AreEqual(0,motion.transform.Find("Ash 0").GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(.07f,pc.HitStop.Remaining,.0001f);
            yield return null;
            room.Run.NewRun(803);yield return null;
            Assert.AreEqual(0,motion.LiveAsh);Assert.IsFalse(motion.Locator);
            Assert.AreEqual(0,room.Run.Kills);Assert.AreEqual(1,room.GetComponents<EmberMotion>().Length);
            Assert.IsFalse(pc.SwordView.IsArcVisible);
        }
    }
}
