using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Ember.Tests
{
    /// <summary>
    /// M2.1 task book section 3: executable assertions for the approved combat numbers.
    /// These intentionally load the real project assets and the CombatPlayer prefab.
    /// </summary>
    public sealed class CombatRulesTests
    {
        private const float Eps = 0.0001f;

        private static AttackData LoadAttack(string id)
        {
            AttackData data = AssetDatabase.LoadAssetAtPath<AttackData>("Assets/_Game/Data/Attacks/" + id + ".asset");
            Assert.IsNotNull(data, "Missing attack asset " + id);
            return data;
        }

        private static void AssertAttack(string id, int damage, float windup, float active, float recovery, float radius, float angle, float hitStop)
        {
            AttackData a = LoadAttack(id);
            Assert.AreEqual(id, a.AttackId);
            Assert.AreEqual(damage, a.Damage, id + " damage");
            Assert.AreEqual(windup, a.Windup, Eps, id + " windup");
            Assert.AreEqual(active, a.Active, Eps, id + " active");
            Assert.AreEqual(recovery, a.Recovery, Eps, id + " recovery");
            Assert.AreEqual(radius, a.Radius, Eps, id + " radius");
            Assert.AreEqual(angle, a.AngleDegrees, Eps, id + " angle");
            Assert.AreEqual(hitStop, a.HitStopSeconds, Eps, id + " hitStop");
        }

        [Test]
        public void AttackAssets_MatchApprovedNumbers()
        {
            AssertAttack("Light1", 20, 0.10f, 0.10f, 0.18f, 2.2f, 110f, 0.035f);
            AssertAttack("Light2", 25, 0.12f, 0.10f, 0.20f, 2.4f, 130f, 0.035f);
            AssertAttack("Light3", 40, 0.18f, 0.14f, 0.28f, 2.8f, 160f, 0.055f);
            AssertAttack("Heavy", 60, 0.30f, 0.15f, 0.30f, 3.5f, 360f, 0.070f);
        }

        [Test]
        public void CombatConstants_MatchApprovedNumbers()
        {
            Assert.AreEqual(6f, PlayerCombat.HeavyCooldown, Eps, "heavy cooldown");
            Assert.AreEqual(2.4f, PlayerCombat.LightSpeed, Eps, "light speed");
            Assert.AreEqual(0f, PlayerCombat.HeavySpeed, Eps, "heavy speed");
            Assert.AreEqual(3.6f, PlayerCombat.RecoverySpeed, Eps, "recovery speed");
            Assert.AreEqual(0.25f, PlayerCombat.ComboWindow, Eps, "combo window");
            Assert.AreEqual(0.15f, PlayerCombat.BufferWindow, Eps, "buffer window");
        }

        [Test]
        public void AttackWindows_AreDerivedFromWindupActiveRecovery()
        {
            foreach (string id in new[] { "Light1", "Light2", "Light3", "Heavy" })
            {
                AttackData a = LoadAttack(id);
                Assert.AreEqual(a.Windup, a.HitWindowStart, Eps, id);
                Assert.AreEqual(a.Windup + a.Active, a.HitWindowEnd, Eps, id);
                Assert.AreEqual(a.Windup + a.Active, a.CancelPoint, Eps, id);
                Assert.AreEqual(a.Windup + a.Active + a.Recovery, a.TotalDuration, Eps, id);
                Assert.AreEqual(a.TotalDuration - PlayerCombat.BufferWindow, a.TotalDuration - 0.15f, Eps, id + " buffer opens");
            }
            // Cancel points are recovery-only: windup+active, not windup+active+recovery.
            Assert.AreEqual(0.20f, LoadAttack("Light1").CancelPoint, Eps);
            Assert.AreEqual(0.22f, LoadAttack("Light2").CancelPoint, Eps);
            Assert.AreEqual(0.32f, LoadAttack("Light3").CancelPoint, Eps);
            Assert.AreEqual(0.45f, LoadAttack("Heavy").CancelPoint, Eps);
        }

        [Test]
        public void PlayerPrefab_MovementAndColliderMatchM1Contract()
        {
            GameObject player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player.prefab");
            Assert.IsNotNull(player);
            CharacterController cc = player.GetComponent<CharacterController>();
            Assert.IsNotNull(cc);
            Assert.AreEqual(0.35f, cc.radius, Eps, "player collider radius");
            Assert.AreEqual(0.90f, cc.center.y, Eps, "player collider center.y");
            Assert.AreEqual(1.8f, cc.height, Eps, "player collider height");
            Assert.AreEqual(6f, player.GetComponent<PlayerMotor>().Speed, Eps, "move speed");
            PlayerDodge dodge = player.GetComponent<PlayerDodge>();
            Assert.AreEqual(4f, dodge.Distance, Eps);
            Assert.AreEqual(0.25f, dodge.Duration, Eps);
            Assert.AreEqual(0.18f, dodge.InvulnerableDuration, Eps);
            Assert.AreEqual(0.80f, dodge.Cooldown, Eps);
        }

        [Test]
        public void CombatPlayerPrefab_MatchesRunConfiguration()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/CombatPlayer.prefab");
            Assert.IsNotNull(prefab, "CombatPlayer.prefab missing");
            CharacterController cc = prefab.GetComponent<CharacterController>();
            Assert.IsNotNull(cc);
            Assert.AreEqual(0.35f, cc.radius, Eps, "combat player collider radius");
            Assert.AreEqual(0.90f, cc.center.y, Eps, "combat player collider center.y");

            PlayerCombat combat = prefab.GetComponent<PlayerCombat>();
            Assert.IsNotNull(combat);
            Assert.AreEqual("Light1", combat.Attacks[0].AttackId);
            Assert.AreEqual("Light2", combat.Attacks[1].AttackId);
            Assert.AreEqual("Light3", combat.Attacks[2].AttackId);
            Assert.AreEqual("Heavy", combat.Attacks[3].AttackId);
            Assert.IsNotNull(combat.Detector);
            Assert.IsNotNull(combat.SwordView);
            Assert.AreEqual(100, prefab.GetComponent<Health>().Max, "player HP");

            SerializedObject feedback = new SerializedObject(prefab.GetComponent<HitFeedback>());
            Assert.AreEqual(0.08f, feedback.FindProperty("flashDuration").floatValue, Eps, "flash");
            Assert.AreEqual(0.12f, feedback.FindProperty("recoilDistance").floatValue, Eps, "recoil distance");
            Assert.AreEqual(0.16f, feedback.FindProperty("recoilDuration").floatValue, Eps, "recoil duration");

            SwordView view = prefab.GetComponent<SwordView>();
            Assert.IsNotNull(view.ArcFillNormal, "arc normal fill material missing");
            Assert.IsNotNull(view.ArcFillDebug, "arc debug fill material missing");
            Assert.IsNotNull(view.ArcEdge, "arc edge renderer missing");
            Assert.AreEqual(0.28f, view.ArcFillNormal.GetColor("_BaseColor").a, 0.01f, "normal arc alpha");
            Assert.AreEqual(0.55f, view.ArcFillDebug.GetColor("_BaseColor").a, 0.01f, "debug arc alpha");
            Assert.IsNotNull(view.ArcEdge.sharedMaterial, "arc edge material missing");
            Assert.AreEqual(1f, view.ArcEdge.sharedMaterial.GetColor("_BaseColor").a, 0.01f, "edge alpha");
            Assert.AreSame(view.ArcFillNormal, view.ArcRenderer.sharedMaterial, "default arc material should be normal fill");
        }

        [Test]
        public void TrainingDummyPrefab_MatchesContract()
        {
            GameObject dummy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/TrainingDummy.prefab");
            Assert.IsNotNull(dummy);
            Assert.AreEqual(200, dummy.GetComponent<Health>().Max, "dummy HP");
            Collider dummyCollider = dummy.GetComponentInChildren<Collider>();
            Assert.IsNotNull(dummyCollider, "dummy collider missing");
            Assert.IsTrue(dummyCollider.isTrigger, "dummy collider trigger");
            Assert.AreEqual(8, dummyCollider.gameObject.layer, "dummy layer");
        }
    }
}
