using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ember.Editor
{
    /// <summary>
    /// Exports the effective configuration read from the actual scene objects (not from code defaults).
    /// Used by the M2.1 review to prove the shipped values match the task book.
    /// </summary>
    public static class M2ConfigExport
    {
        private static readonly string[] Scenes =
        {
            "Assets/_Game/Scenes/CombatTest.unity",
            "Assets/_Game/Scenes/CombatLab.unity",
        };

        private static readonly string[] ComponentFields =
        {
            "distance", "duration", "invulnerableDuration", "cooldown", "speed", "groundStick",
            "flashDuration", "recoilDistance", "recoilDuration", "chestHeight", "broadMargin",
            "chestHeightOffset", "targetMask", "blockerMask", "attacks", "detector", "swordView",
            "hitFeedback", "hitStop", "health", "combat", "motor", "dodge", "visual", "actions",
            "followDistance", "height", "pitch", "smoothTime", "offsetX", "offsetY", "offsetZ",
        };

        public static void ExportDefault()
        {
            string root = RunPaths.Root + "/G0";
            ExportTo(root + "/before");
        }

        public static void ExportAfter()
        {
            string root = RunPaths.Root + "/G0";
            ExportTo(root + "/after");
        }

        public static void ExportTo(string outputDir)
        {
            Directory.CreateDirectory(outputDir);
            List<string> rows = new List<string> { "item,field,value,unit,source" };

            foreach (string scenePath in Scenes)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                PlayerController controller = UnityEngine.Object.FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
                if (controller == null)
                {
                    Add(rows, "scene/" + Path.GetFileNameWithoutExtension(scenePath), "player", "MISSING", "", scenePath);
                    continue;
                }
                string scene = "scene/" + Path.GetFileNameWithoutExtension(scenePath);
                string src = scenePath;
                ExportSerialized(rows, scene, controller, src);
                ExportSerialized(rows, scene, controller.GetComponent<PlayerMotor>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<PlayerDodge>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<PlayerCombat>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<Health>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<HitStop>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<HitFeedback>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<MeleeHitDetector>(), src);
                ExportSerialized(rows, scene, controller.GetComponent<SwordView>(), src);
                CharacterController cc = controller.GetComponent<CharacterController>();
                if (cc != null)
                {
                    Add(rows, scene, "CharacterController.radius", F(cc.radius), "m", src);
                    Add(rows, scene, "CharacterController.height", F(cc.height), "m", src);
                    Add(rows, scene, "CharacterController.center.y", F(cc.center.y), "m", src);
                    Add(rows, scene, "CharacterController.stepOffset", F(cc.stepOffset), "m", src);
                    Add(rows, scene, "CharacterController.skinWidth", F(cc.skinWidth), "m", src);
                    Add(rows, scene, "CharacterController.slopeLimit", F(cc.slopeLimit), "deg", src);
                }
            }

            // Combat constants (read from the compiled runtime class; they are not scene-serialized).
            Add(rows, "PlayerCombat", "HeavyCooldown", F(PlayerCombat.HeavyCooldown), "s", "PlayerCombat.cs");
            Add(rows, "PlayerCombat", "LightSpeed", F(PlayerCombat.LightSpeed), "m/s", "PlayerCombat.cs");
            Add(rows, "PlayerCombat", "HeavySpeed", F(PlayerCombat.HeavySpeed), "m/s", "PlayerCombat.cs");
            Add(rows, "PlayerCombat", "RecoverySpeed", F(PlayerCombat.RecoverySpeed), "m/s", "PlayerCombat.cs");
            Add(rows, "PlayerCombat", "ComboWindow", F(PlayerCombat.ComboWindow), "s", "PlayerCombat.cs");
            Add(rows, "PlayerCombat", "BufferWindow", F(PlayerCombat.BufferWindow), "s", "PlayerCombat.cs");

            string[] attackIds = { "Light1", "Light2", "Light3", "Heavy" };
            foreach (string id in attackIds)
            {
                string path = "Assets/_Game/Data/Attacks/" + id + ".asset";
                AttackData a = AssetDatabase.LoadAssetAtPath<AttackData>(path);
                if (a == null)
                {
                    Add(rows, "Attack/" + id, "asset", "MISSING", "", path);
                    continue;
                }
                string item = "Attack/" + a.AttackId;
                Add(rows, item, "Damage", a.Damage.ToString(CultureInfo.InvariantCulture), "hp", path);
                Add(rows, item, "Windup", F(a.Windup), "s", path);
                Add(rows, item, "Active", F(a.Active), "s", path);
                Add(rows, item, "Recovery", F(a.Recovery), "s", path);
                Add(rows, item, "Total", F(a.TotalDuration), "s", path);
                Add(rows, item, "CancelPoint", F(a.CancelPoint), "s", path);
                Add(rows, item, "BufferOpensAt", F(a.TotalDuration - PlayerCombat.BufferWindow), "s", path);
                Add(rows, item, "Radius", F(a.Radius), "m", path);
                Add(rows, item, "AngleDegrees", F(a.AngleDegrees), "deg", path);
                Add(rows, item, "HitStopSeconds", F(a.HitStopSeconds), "s", path);
                Add(rows, item, "Pattern", a.Pattern.ToString(), "", path);
            }

            foreach (string name in new[] { "Arc", "ArcDebug", "ArcEdge", "Sword", "Target", "Player", "Floor", "Wall", "Pillar" })
            {
                string path = "Assets/_Game/Materials/" + name + ".mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    continue;
                }
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                Add(rows, "Material/" + name, "_BaseColor(r,g,b,a)", F(c.r) + "," + F(c.g) + "," + F(c.b) + "," + F(c.a), "", path);
                Add(rows, "Material/" + name, "shader", m.shader != null ? m.shader.name : "null", "", path);
            }

            string output = Path.Combine(outputDir, "runtime_config.csv");
            File.WriteAllLines(output, rows, new UTF8Encoding(false));
            Debug.Log("[M2ConfigExport] Wrote " + output + " rows=" + rows.Count);

            // Also leave the running M2.1 lab scene open for later editor use.
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/CombatLab.unity", OpenSceneMode.Single);
        }

        private static void ExportSerialized(List<string> rows, string scene, Component component, string source)
        {
            if (component == null)
            {
                return;
            }
            SerializedObject so = new SerializedObject(component);
            SerializedProperty iterator = so.GetIterator();
            while (iterator.NextVisible(true))
            {
                if (iterator.propertyType == SerializedPropertyType.Float)
                {
                    Add(rows, scene + "/" + component.GetType().Name, iterator.propertyPath, F(iterator.floatValue), "", source);
                }
                else if (iterator.propertyType == SerializedPropertyType.Integer)
                {
                    Add(rows, scene + "/" + component.GetType().Name, iterator.propertyPath, iterator.intValue.ToString(CultureInfo.InvariantCulture), "", source);
                }
                else if (iterator.propertyType == SerializedPropertyType.Boolean)
                {
                    Add(rows, scene + "/" + component.GetType().Name, iterator.propertyPath, iterator.boolValue ? "true" : "false", "", source);
                }
            }
        }

        private static void Add(List<string> rows, string item, string field, string value, string unit, string source)
        {
            rows.Add(Csv(item) + "," + Csv(field) + "," + Csv(value) + "," + Csv(unit) + "," + Csv(source));
        }

        private static string Csv(string value)
        {
            if (value == null) return "";
            if (value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string F(float value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }
    }
}
