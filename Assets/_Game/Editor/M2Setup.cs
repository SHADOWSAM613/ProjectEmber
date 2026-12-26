using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ember.Editor
{
    /// <summary>
    /// Idempotent builder for the M2 combat lab: attack data, materials, combat player variant, dummy prefab,
    /// CombatLab scene and build settings. Existing assets are kept; only missing pieces are created.
    /// </summary>
    public static class M2Setup
    {
        public const string PrefabsRoot = "Assets/_Game/Prefabs";
        public const string ScenesRoot = "Assets/_Game/Scenes";
        public const string MaterialsRoot = "Assets/_Game/Materials";
        public const string DataRoot = "Assets/_Game/Data/Attacks";

        public const string CombatTestScenePath = ScenesRoot + "/CombatTest.unity";
        public const string CombatLabScenePath = ScenesRoot + "/CombatLab.unity";
        public const string PlayerPrefabPath = PrefabsRoot + "/Player.prefab";
        public const string CombatPlayerPrefabPath = PrefabsRoot + "/CombatPlayer.prefab";
        public const string DummyPrefabPath = PrefabsRoot + "/TrainingDummy.prefab";

        public const int TrainingTargetLayer = 8;
        public const string TrainingTargetLayerName = "TrainingTarget";

        private static readonly string[] AttackIds = { "Light1", "Light2", "Light3", "Heavy" };

        [Serializable]
        private sealed class AttackSpec
        {
            public string id;
            public int damage;
            public float windup;
            public float active;
            public float recovery;
            public float radius;
            public float angle;
            public float hitStop;
            public AttackData.SwingPattern pattern;
        }

        private static readonly AttackSpec[] Specs =
        {
            new AttackSpec { id = "Light1", damage = 20, windup = 0.10f, active = 0.10f, recovery = 0.18f, radius = 2.2f, angle = 110f, hitStop = 0.035f, pattern = AttackData.SwingPattern.LeftToRight },
            new AttackSpec { id = "Light2", damage = 25, windup = 0.12f, active = 0.10f, recovery = 0.20f, radius = 2.4f, angle = 130f, hitStop = 0.035f, pattern = AttackData.SwingPattern.RightToLeft },
            new AttackSpec { id = "Light3", damage = 40, windup = 0.18f, active = 0.14f, recovery = 0.28f, radius = 2.8f, angle = 160f, hitStop = 0.055f, pattern = AttackData.SwingPattern.Wide },
            new AttackSpec { id = "Heavy", damage = 60, windup = 0.30f, active = 0.15f, recovery = 0.30f, radius = 3.5f, angle = 360f, hitStop = 0.070f, pattern = AttackData.SwingPattern.FullCircle },
        };

        public static void Build()
        {
            try
            {
                AssetDatabase.Refresh();
                EnsureFolder(DataRoot);
                EnsureLayer();
                AttackData[] attacks = EnsureAttacks();
                Material swordMat = EnsureMaterial(MaterialsRoot + "/Sword.mat", new Color(0.78f, 0.82f, 0.90f, 1f), true, false);
                Material targetMat = EnsureMaterial(MaterialsRoot + "/Target.mat", new Color(0.72f, 0.24f, 0.20f, 1f), false, false);
                Material arcMat = EnsureMaterial(MaterialsRoot + "/Arc.mat", new Color(0.30f, 0.80f, 1.0f, 0.28f), true, true);
                Material arcDebugMat = EnsureMaterial(MaterialsRoot + "/ArcDebug.mat", new Color(0.30f, 0.80f, 1.0f, 0.55f), true, true);
                Material arcEdgeMat = EnsureMaterial(MaterialsRoot + "/ArcEdge.mat", new Color(0.78f, 0.95f, 1.0f, 1f), true, false);

                GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
                if (basePrefab == null)
                {
                    throw new InvalidOperationException("[M2Setup] " + PlayerPrefabPath + " is missing. Run M1Setup.Build first.");
                }

                GameObject combatPlayerPrefab = EnsureCombatPlayerPrefab(basePrefab, attacks, swordMat, arcMat, arcDebugMat, arcEdgeMat);
                GameObject dummyPrefab = EnsureDummyPrefab(targetMat);
                EnsureCombatLabScene(combatPlayerPrefab, dummyPrefab);
                EnsureBuildSettings();

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                AttackData[] reloadedAttacks = new AttackData[AttackIds.Length];
                for (int i = 0; i < AttackIds.Length; i++)
                {
                    reloadedAttacks[i] = AssetDatabase.LoadAssetAtPath<AttackData>(DataRoot + "/" + AttackIds[i] + ".asset");
                }
                GameObject reloadedPlayer = AssetDatabase.LoadAssetAtPath<GameObject>(CombatPlayerPrefabPath);
                GameObject reloadedDummy = AssetDatabase.LoadAssetAtPath<GameObject>(DummyPrefabPath);
                Validate(reloadedPlayer, reloadedDummy, reloadedAttacks);
                Debug.Log("[M2Setup] Build complete.");
            }
            catch (Exception exception)
            {
                Debug.LogError("[M2Setup] Build failed: " + exception);
                EditorApplication.Exit(1);
                throw;
            }
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void EnsureLayer()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                throw new InvalidOperationException("[M2Setup] TagManager.asset not found.");
            }
            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null || layers.arraySize <= TrainingTargetLayer)
            {
                throw new InvalidOperationException("[M2Setup] TagManager layers array too small.");
            }
            SerializedProperty slot = layers.GetArrayElementAtIndex(TrainingTargetLayer);
            if (string.IsNullOrEmpty(slot.stringValue))
            {
                slot.stringValue = TrainingTargetLayerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            else if (slot.stringValue != TrainingTargetLayerName)
            {
                throw new InvalidOperationException("[M2Setup] Layer " + TrainingTargetLayer + " is already used by '" + slot.stringValue + "'.");
            }
        }

        private static AttackData[] EnsureAttacks()
        {
            AttackData[] result = new AttackData[Specs.Length];
            for (int i = 0; i < Specs.Length; i++)
            {
                AttackSpec spec = Specs[i];
                string path = DataRoot + "/" + spec.id + ".asset";
                AttackData data = AssetDatabase.LoadAssetAtPath<AttackData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<AttackData>();
                    data.Configure(spec.id, spec.damage, spec.windup, spec.active, spec.recovery, spec.radius, spec.angle, spec.hitStop, spec.pattern);
                    AssetDatabase.CreateAsset(data, path);
                    Debug.Log("[M2Setup] Created " + path);
                }
                else if (!Matches(data, spec))
                {
                    Debug.LogWarning("[M2Setup] Existing " + path + " differs from the M2 spec; keeping existing asset untouched.");
                }
                result[i] = data;
            }
            return result;
        }

        private static bool Matches(AttackData data, AttackSpec spec)
        {
            return data.AttackId == spec.id && data.Damage == spec.damage &&
                   Mathf.Abs(data.Windup - spec.windup) < 1e-5f && Mathf.Abs(data.Active - spec.active) < 1e-5f &&
                   Mathf.Abs(data.Recovery - spec.recovery) < 1e-5f && Mathf.Abs(data.Radius - spec.radius) < 1e-5f &&
                   Mathf.Abs(data.AngleDegrees - spec.angle) < 1e-4f && Mathf.Abs(data.HitStopSeconds - spec.hitStop) < 1e-5f &&
                   data.Pattern == spec.pattern;
        }

        private static Material EnsureMaterial(string path, Color color, bool emissive, bool doubleSided)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }
            if (shader == null)
            {
                throw new InvalidOperationException("[M2Setup] URP shader not available for " + path);
            }
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Smoothness", 0.3f);
            material.SetFloat("_Metallic", 0f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(color.r, color.g, color.b, 1f) * 1.4f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (doubleSided)
            {
                material.SetFloat("_Cull", 0f);
            }
            if (color.a < 0.999f)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject EnsureCombatPlayerPrefab(GameObject basePrefab, AttackData[] attacks, Material swordMat, Material arcMat, Material arcDebugMat, Material arcEdgeMat)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(CombatPlayerPrefabPath);
            if (existing != null)
            {
                return MigrateCombatPlayerPrefab(arcMat, arcDebugMat, arcEdgeMat);
            }

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            root.name = "CombatPlayer";
            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                throw new InvalidOperationException("[M2Setup] Base Player prefab has no Visual child.");
            }

            PlayerDodge dodge = root.GetComponent<PlayerDodge>();
            PlayerController controller = root.GetComponent<PlayerController>();
            Health health = root.AddComponent<Health>();
            health.ConfigureMaxHp(100, dodge);
            HitFeedback feedback = root.AddComponent<HitFeedback>();
            MeleeHitDetector detector = root.AddComponent<MeleeHitDetector>();
            HitStop hitStop = root.AddComponent<HitStop>();
            SwordView swordView = root.AddComponent<SwordView>();
            PlayerCombat combat = root.AddComponent<PlayerCombat>();

            // ---- sword pivot / blade / tip trail
            Transform pivot = new GameObject("SwordPivot").transform;
            pivot.SetParent(visual, false);
            pivot.localPosition = new Vector3(0f, 1.0f, 0.15f);
            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Sword";
            UnityEngine.Object.DestroyImmediate(blade.GetComponent<Collider>());
            blade.transform.SetParent(pivot, false);
            blade.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            blade.transform.localScale = new Vector3(0.12f, 0.10f, 0.90f);
            Renderer bladeRenderer = blade.GetComponent<Renderer>();
            bladeRenderer.sharedMaterial = swordMat;
            bladeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject tip = new GameObject("SwordTip");
            tip.transform.SetParent(pivot, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.90f);
            TrailRenderer trail = tip.AddComponent<TrailRenderer>();
            trail.time = 0.08f;
            trail.startWidth = 0.20f;
            trail.endWidth = 0.02f;
            trail.material = arcMat;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.alignment = LineAlignment.View;

            // ---- arc sector
            GameObject arc = new GameObject("Arc");
            arc.transform.SetParent(visual, false);
            arc.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            MeshFilter arcFilter = arc.AddComponent<MeshFilter>();
            MeshRenderer arcRenderer = arc.AddComponent<MeshRenderer>();
            arcRenderer.sharedMaterial = arcMat;
            arcRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arcRenderer.receiveShadows = false;
            arcRenderer.enabled = false;

            GameObject arcEdgeGo = new GameObject("ArcEdge");
            arcEdgeGo.transform.SetParent(arc.transform, false);
            LineRenderer arcEdge = arcEdgeGo.AddComponent<LineRenderer>();
            arcEdge.sharedMaterial = arcEdgeMat;
            arcEdge.useWorldSpace = false;
            arcEdge.positionCount = 0;
            arcEdge.startWidth = 0.035f;
            arcEdge.endWidth = 0.035f;
            arcEdge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arcEdge.receiveShadows = false;
            arcEdge.enabled = false;

            // ---- serialized links
            SetObjectReference(swordView, "visual", visual);
            SetObjectReference(swordView, "swordPivot", pivot);
            SetObjectReference(swordView, "sword", blade.transform);
            SetObjectReference(swordView, "arc", arc.transform);
            SetObjectReference(swordView, "arcMeshFilter", arcFilter);
            SetObjectReference(swordView, "arcRenderer", arcRenderer);
            SetObjectReference(swordView, "trail", trail);
            SetObjectReference(swordView, "arcEdge", arcEdge);
            SetObjectReference(swordView, "arcFillNormal", arcMat);
            SetObjectReference(swordView, "arcFillDebug", arcDebugMat);

            SetObjectReference(detector, "ownerRoot", root.transform);
            SetLayerMask(detector, "targetMask", 1 << TrainingTargetLayer);
            SetLayerMask(detector, "blockerMask", 1);
            SetFloat(detector, "chestHeight", 1.2f);
            SetFloat(detector, "broadMargin", 1.5f);

            Renderer[] feedbackRenderers = visual.GetComponentsInChildren<Renderer>(false);
            SetObjectReference(feedback, "visual", visual);
            SetObjectArray(feedback, "renderers", feedbackRenderers);
            SetObjectReference(feedback, "health", health);
            SetFloat(feedback, "flashDuration", 0.08f);
            SetFloat(feedback, "recoilDistance", 0.12f);
            SetFloat(feedback, "recoilDuration", 0.16f);

            SetObjectArray(combat, "attacks", attacks);
            SetObjectReference(combat, "detector", detector);
            SetObjectReference(combat, "swordView", swordView);
            SetObjectReference(combat, "hitFeedback", feedback);
            SetObjectReference(combat, "health", health);
            SetObjectReference(combat, "hitStop", hitStop);

            SetObjectReference(controller, "combat", combat);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CombatPlayerPrefabPath, out bool success);
            UnityEngine.Object.DestroyImmediate(root);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("[M2Setup] Failed to save " + CombatPlayerPrefabPath);
            }
            Debug.Log("[M2Setup] Created " + CombatPlayerPrefabPath);
            return prefab;
        }

        private static GameObject MigrateCombatPlayerPrefab(Material arcMat, Material arcDebugMat, Material arcEdgeMat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CombatPlayerPrefabPath);
            try
            {
                SwordView view = root.GetComponentInChildren<SwordView>(true);
                if (view == null || view.Arc == null)
                {
                    throw new InvalidOperationException("[M2Setup] Existing CombatPlayer prefab has no SwordView/Arc.");
                }
                LineRenderer edge = view.ArcEdge;
                if (edge == null)
                {
                    GameObject edgeGo = new GameObject("ArcEdge");
                    edgeGo.transform.SetParent(view.Arc, false);
                    edge = edgeGo.AddComponent<LineRenderer>();
                    edge.useWorldSpace = false;
                    edge.positionCount = 0;
                    edge.startWidth = 0.035f;
                    edge.endWidth = 0.035f;
                    edge.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    edge.receiveShadows = false;
                    edge.enabled = false;
                }
                if (edge.sharedMaterial == null)
                {
                    edge.sharedMaterial = arcEdgeMat;
                }
                if (view.ArcRenderer != null)
                {
                    view.ArcRenderer.sharedMaterial = arcMat;
                }
                SetObjectReference(view, "arcEdge", edge);
                SetObjectReference(view, "arcFillNormal", arcMat);
                SetObjectReference(view, "arcFillDebug", arcDebugMat);
                PrefabUtility.SaveAsPrefabAsset(root, CombatPlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            Debug.Log("[M2Setup] Migrated " + CombatPlayerPrefabPath + " with arc edge and fill materials.");
            return AssetDatabase.LoadAssetAtPath<GameObject>(CombatPlayerPrefabPath);
        }

        private static GameObject EnsureDummyPrefab(Material targetMat)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(DummyPrefabPath);
            if (existing != null)
            {
                return existing;
            }

            GameObject root = new GameObject("TrainingDummy");
            root.layer = TrainingTargetLayer;
            Health health = root.AddComponent<Health>();
            health.ConfigureMaxHp(200, null);
            HitFeedback feedback = root.AddComponent<HitFeedback>();
            TrainingDummy dummy = root.AddComponent<TrainingDummy>();

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            Renderer bodyRenderer = body.GetComponent<Renderer>();
            bodyRenderer.sharedMaterial = targetMat;

            GameObject torso = new GameObject("TorsoHit");
            torso.layer = TrainingTargetLayer;
            torso.transform.SetParent(root.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            CapsuleCollider torsoCollider = torso.AddComponent<CapsuleCollider>();
            torsoCollider.radius = 0.3f;
            torsoCollider.height = 1.8f;
            torsoCollider.direction = 1;
            torsoCollider.isTrigger = true;

            GameObject head = new GameObject("HeadHit");
            head.layer = TrainingTargetLayer;
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            SphereCollider headCollider = head.AddComponent<SphereCollider>();
            headCollider.radius = 0.22f;
            headCollider.isTrigger = true;

            SetObjectReference(feedback, "visual", visual);
            SetObjectArray(feedback, "renderers", new Renderer[] { bodyRenderer });
            SetObjectReference(feedback, "health", health);
            SetFloat(feedback, "flashDuration", 0.08f);
            SetFloat(feedback, "recoilDistance", 0.12f);
            SetFloat(feedback, "recoilDuration", 0.16f);

            SetObjectReference(dummy, "health", health);
            SetObjectReference(dummy, "feedback", feedback);
            SetObjectReference(dummy, "visual", visual);
            SetObjectArray(dummy, "targetColliders", new Collider[] { torsoCollider, headCollider });

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DummyPrefabPath, out bool success);
            UnityEngine.Object.DestroyImmediate(root);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("[M2Setup] Failed to save " + DummyPrefabPath);
            }
            Debug.Log("[M2Setup] Created " + DummyPrefabPath);
            return prefab;
        }

        private static void EnsureCombatLabScene(GameObject combatPlayerPrefab, GameObject dummyPrefab)
        {
            if (File.Exists(CombatLabScenePath))
            {
                return;
            }
            if (!File.Exists(CombatTestScenePath))
            {
                throw new InvalidOperationException("[M2Setup] " + CombatTestScenePath + " is missing. Run M1Setup.Build first.");
            }

            Scene source = EditorSceneManager.OpenScene(CombatTestScenePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, CombatLabScenePath))
            {
                throw new InvalidOperationException("[M2Setup] Failed to copy CombatTest scene to CombatLab.");
            }
            Scene scene = EditorSceneManager.OpenScene(CombatLabScenePath, OpenSceneMode.Single);

            // Remove the M1 player instance and put the combat variant in its place.
            foreach (PlayerController old in UnityEngine.Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(combatPlayerPrefab);
            player.name = "CombatPlayer";
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            CameraFollow cameraFollow = UnityEngine.Object.FindFirstObjectByType<CameraFollow>();
            if (cameraFollow == null)
            {
                throw new InvalidOperationException("[M2Setup] CombatTest has no CameraFollow.");
            }
            SetObjectReference(cameraFollow, "target", player.transform);

            Vector3[] positions =
            {
                new Vector3(0f, 0f, 1.6f),
                new Vector3(1f, 0f, 1.5f),
                new Vector3(0f, 0f, -2.8f),
                new Vector3(0f, 0f, 4.0f),
            };
            string[] names = { "Dummy_A", "Dummy_B", "Dummy_C", "Dummy_D" };
            TrainingDummy[] dummies = new TrainingDummy[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject dummy = (GameObject)PrefabUtility.InstantiatePrefab(dummyPrefab);
                dummy.name = names[i];
                dummy.transform.SetPositionAndRotation(positions[i], Quaternion.identity);
                dummies[i] = dummy.GetComponent<TrainingDummy>();
            }

            PlayerController controller = player.GetComponent<PlayerController>();
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            Health health = player.GetComponent<Health>();
            HitFeedback feedback = player.GetComponent<HitFeedback>();
            HitStop hitStop = player.GetComponent<HitStop>();
            if (controller == null || combat == null || health == null || feedback == null || hitStop == null)
            {
                throw new InvalidOperationException("[M2Setup] CombatPlayer prefab is missing required components.");
            }

            GameObject labObject = new GameObject("CombatLab");
            CombatLab lab = labObject.AddComponent<CombatLab>();
            SetObjectReference(lab, "player", controller);
            SetObjectReference(lab, "combat", combat);
            SetObjectReference(lab, "playerHealth", health);
            SetObjectReference(lab, "cameraFollow", cameraFollow);
            SetObjectArray(lab, "dummies", dummies);
            SetObjectReference(lab, "hitStop", hitStop);
            SetObjectReference(lab, "playerFeedback", feedback);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException("[M2Setup] Failed to save CombatLab scene.");
            }
            Debug.Log("[M2Setup] Created " + CombatLabScenePath);
        }

        private static void EnsureBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool hasTest = false;
            bool hasLab = false;
            foreach (EditorBuildSettingsScene scene in scenes)
            {
                if (scene.path == CombatTestScenePath) hasTest = true;
                if (scene.path == CombatLabScenePath) hasLab = true;
            }
            if (!hasTest)
            {
                scenes.Add(new EditorBuildSettingsScene(CombatTestScenePath, true));
            }
            if (!hasLab)
            {
                scenes.Add(new EditorBuildSettingsScene(CombatLabScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void Validate(GameObject combatPlayerPrefab, GameObject dummyPrefab, AttackData[] attacks)
        {
            List<string> errors = new List<string>();
            void Check(bool condition, string message)
            {
                if (!condition) errors.Add(message);
            }

            Check(PlayerPrefabUtilityIsVariant(combatPlayerPrefab), "CombatPlayer is not a prefab variant.");
            PlayerCombat combat = combatPlayerPrefab.GetComponent<PlayerCombat>();
            Check(combat != null, "CombatPlayer has no PlayerCombat.");
            if (combat != null)
            {
                Check(combat.Attacks != null && combat.Attacks.Length == 4, "PlayerCombat attacks length != 4.");
                Check(combat.Detector != null, "PlayerCombat.detector missing.");
                Check(combat.SwordView != null, "PlayerCombat.swordView missing.");
                Check(combat.Health != null && combat.Health.Max == 100, "Player health max != 100.");
                Check(combat.HitStop != null, "PlayerCombat.hitStop missing.");
                Check(combat.HitFeedback != null, "PlayerCombat.hitFeedback missing.");
                if (combat.SwordView != null)
                {
                    SwordView sv = combat.SwordView;
                    Check(sv.ArcEdge != null, "SwordView.arcEdge missing.");
                    Check(sv.ArcFillNormal != null && Mathf.Abs(sv.ArcFillNormal.GetColor("_BaseColor").a - 0.28f) <= 0.01f, "Arc normal fill alpha != 0.28.");
                    Check(sv.ArcFillDebug != null && Mathf.Abs(sv.ArcFillDebug.GetColor("_BaseColor").a - 0.55f) <= 0.01f, "Arc debug fill alpha != 0.55.");
                    Check(sv.ArcEdge != null && sv.ArcEdge.sharedMaterial != null && Mathf.Abs(sv.ArcEdge.sharedMaterial.GetColor("_BaseColor").a - 1f) <= 0.01f, "Arc edge material missing or not opaque.");
                    Check(sv.ArcRenderer != null && sv.ArcRenderer.sharedMaterial != null && Mathf.Abs(sv.ArcRenderer.sharedMaterial.GetColor("_BaseColor").a - 0.28f) <= 0.01f, "Arc renderer default material is not normal fill.");
                }
                if (combat.Detector != null)
                {
                    Check(combat.Detector.TargetMask.value == (1 << TrainingTargetLayer), "Detector targetMask is not TrainingTarget.");
                }
            }
            PlayerController controller = combatPlayerPrefab.GetComponent<PlayerController>();
            Check(controller != null && controller.Combat == combat, "PlayerController.combat is not linked.");
            Health dummyHealth = dummyPrefab.GetComponent<Health>();
            Check(dummyHealth != null && dummyHealth.Max == 200, "Dummy health max != 200.");
            foreach (Collider collider in dummyPrefab.GetComponentsInChildren<Collider>(true))
            {
                Check(collider.isTrigger, "Dummy collider " + collider.name + " is not a trigger.");
                Check(collider.gameObject.layer == TrainingTargetLayer, "Dummy collider " + collider.name + " is not on TrainingTarget.");
            }
            Check(AssetDatabase.LoadAssetAtPath<SceneAsset>(CombatLabScenePath) != null, "CombatLab scene missing.");
            for (int i = 0; i < Specs.Length; i++)
            {
                AttackData a = attacks[i];
                AttackSpec s = Specs[i];
                bool ok = a != null && Matches(a, s);
                if (!ok)
                {
                    string actual = a == null ? "null" : a.AttackId + "/dmg=" + a.Damage + "/w=" + a.Windup + "/a=" + a.Active + "/r=" + a.Recovery +
                                                  "/rad=" + a.Radius + "/ang=" + a.AngleDegrees + "/hs=" + a.HitStopSeconds + "/pat=" + a.Pattern;
                    errors.Add("Attack " + AttackIds[i] + " does not match spec: " + actual + " expected ang=" + s.angle + " hs=" + s.hitStop + " pat=" + s.pattern);
                }
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException("[M2Setup] Validation failed:\n - " + string.Join("\n - ", errors));
            }
        }

        private static bool PlayerPrefabUtilityIsVariant(GameObject asset)
        {
            PrefabAssetType type = PrefabUtility.GetPrefabAssetType(asset);
            return type == PrefabAssetType.Variant || type == PrefabAssetType.Model;
        }

        private static void SetObjectReference(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                throw new InvalidOperationException("[M2Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetObjectArray(UnityEngine.Object target, string property, UnityEngine.Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null || !prop.isArray)
            {
                throw new InvalidOperationException("[M2Setup] Array property not found: " + target.GetType().Name + "." + property);
            }
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerMask(UnityEngine.Object target, string property, int value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                throw new InvalidOperationException("[M2Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(UnityEngine.Object target, string property, float value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(property);
            if (prop == null)
            {
                throw new InvalidOperationException("[M2Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            prop.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
