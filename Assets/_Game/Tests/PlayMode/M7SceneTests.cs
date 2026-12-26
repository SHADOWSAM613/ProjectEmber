using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Ember.Tests
{
    public sealed class M7SceneTests
    {
        RoomController room;
        ForgeView forge;
        [UnitySetUp] public IEnumerator Open(){
            SceneManager.LoadScene("EmberDemo");yield return null;yield return null;
            var demo=Object.FindFirstObjectByType<DemoShell>();
            demo.run.clock.manual=true;demo.run.NewRun(701);
            room=demo.run.room;forge=room.GetComponent<ForgeView>();
        }
        [Test] public void M703_LightAndDebug(){
            var pc=room.player.Combat;
            var view=pc.SwordView;
            Assert.IsTrue(pc.TryBeginAttack(AttackKind.Light1,Vector3.forward));
            pc.Advance(.12f);
            Assert.AreEqual(CombatPhase.Active,pc.Phase);
            Assert.AreSame(forge.Sweep,view.CurrentArcMaterial);
            Assert.AreEqual(2.2f,view.CurrentArcRadius,.001f);
            Assert.AreEqual(110f,view.CurrentArcAngle,.001f);
            view.DebugOverlay=true;pc.Advance(.01f);
            Assert.AreEqual("ArcDebug",view.CurrentArcMaterial.name);
            view.DebugOverlay=false;pc.Advance(.01f);
            Assert.AreSame(forge.Sweep,view.CurrentArcMaterial);
        }
        [Test] public void M704_SkinsAndReset(){
            room.Step(.81f);
            Assert.AreEqual(2,forge.Towers);
            Assert.Greater(room.Enemies.Count,0);
            var first=room.Enemies[0];
            Assert.IsTrue(first.warning.Forge);
            var coat=first.model.Find("Coat").GetComponent<MeshFilter>().sharedMesh;
            Assert.IsTrue(coat.name.StartsWith("Forge_Actor"));
            Assert.AreEqual(0,first.model.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(0,room.player.transform.Find("Visual").GetComponentsInChildren<Collider>(true).Length);
            foreach(var label in new[]{"Pillar_A","Pillar_B"}){
                var p=GameObject.Find(label);
                Assert.IsTrue(p.GetComponent<BoxCollider>().enabled);
                Assert.AreEqual(0,p.transform.Find("Seal").GetComponentsInChildren<Collider>().Length);
            }
            room.Run.NewRun(701);room.Step(.81f);
            Assert.AreSame(coat,room.Enemies[0].model.Find("Coat").GetComponent<MeshFilter>().sharedMesh);
            Assert.AreEqual(1,room.GetComponents<ForgeView>().Length);
        }
    }
}
