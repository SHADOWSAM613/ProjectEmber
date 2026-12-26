using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ember.Editor
{
    /// <summary>
    /// Generates or reuses the M1 assets (materials, prefab, scene) and validates the project wiring.
    /// Idempotent: running twice must not create duplicate objects or lose GUIDs.
    /// Also callable from the command line:
    ///   Unity.exe -batchmode -quit -projectPath E:\ProjectEmber -executeMethod Ember.Editor.M1Setup.Build -logFile setup.log
    /// </summary>
    public static class M1Setup
    {
        private const string GameRoot = "Assets/_Game";
        private const string ScenePath = GameRoot + "/Scenes/CombatTest.unity";
        private const string PrefabPath = GameRoot + "/Prefabs/Player.prefab";
        private const string InputPath = GameRoot + "/Input/GameInput.inputactions";
        private const string UrpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string UrpRendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string FloorMatPath = GameRoot + "/Materials/Floor.mat";
        private const string WallMatPath = GameRoot + "/Materials/Wall.mat";
        private const string BodyMatPath = GameRoot + "/Materials/Body.mat";
        private const string FacingMatPath = GameRoot + "/Materials/Facing.mat";

        private static readonly Color FloorColor = new Color(0.30f, 0.33f, 0.38f, 1f);
        private static readonly Color WallColor = new Color(0.16f, 0.17f, 0.20f, 1f);
        private static readonly Color BodyColor = new Color(0.86f, 0.84f, 0.80f, 1f);
        private static readonly Color FacingColor = new Color(1.0f, 0.42f, 0.08f, 1f);
        private static readonly Color BackgroundColor = new Color(0.10f, 0.12f, 0.16f, 1f);

        private static readonly Vector3 CameraRotationEuler = new Vector3(55f, 0f, 0f);
        private const float CameraDistance = 18f;
        private const float CameraSmoothTime = 0.10f;

        [MenuItem("Ember/M1 Setup/Build CombatTest")]
        public static void Build()
        {
            try
            {
                BuildInternal();
                Debug.Log("[M1Setup] BUILD PASS");
            }
            catch (Exception exception)
            {
                Debug.LogError("[M1Setup] BUILD FAIL: " + exception);
                throw;
            }
        }

        private static void BuildInternal()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ValidateProjectSettingsBeforeBuild();

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (inputAsset == null)
            {
                throw new InvalidOperationException("[M1Setup] Input action asset not found or not imported: " + InputPath);
            }

            Material floorMat = EnsureMaterial(FloorMatPath, FloorColor, false);
            Material wallMat = EnsureMaterial(WallMatPath, WallColor, false);
            Material bodyMat = EnsureMaterial(BodyMatPath, BodyColor, false);
            Material facingMat = EnsureMaterial(FacingMatPath, FacingColor, true);

            GameObject prefab = BuildPlayerPrefab(inputAsset, bodyMat, facingMat);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildEnvironment(floorMat, wallMat);

            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (playerInstance == null)
            {
                throw new InvalidOperationException("[M1Setup] Failed to instantiate the Player prefab.");
            }
            playerInstance.name = "Player";
            playerInstance.transform.position = Vector3.zero;
            playerInstance.transform.rotation = Quaternion.identity;

            Camera camera = BuildCamera(playerInstance.transform);
            BuildLight();

            CameraFollow follow = camera.GetComponent<CameraFollow>();
            SetObjectReference(follow, "target", playerInstance.transform);

            Scene scene = SceneManager.GetActiveScene();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException("[M1Setup] Failed to save scene: " + ScenePath);
            }

            EnsureCombatTestInBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Re-open from disk so validation runs against what a user / test would load.
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateEverything(inputAsset, floorMat, wallMat, bodyMat, facingMat);

            Debug.Log("[M1Setup] Validated assets: Scene=" + ScenePath + " Prefab=" + PrefabPath + " Input=" + InputPath);
        }

        // ------------------------------------------------------------------ project settings

        private static void ValidateProjectSettingsBeforeBuild()
        {
            UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                throw new InvalidOperationException("[M1Setup] URP asset missing: " + UrpAssetPath);
            }
            ScriptableObject rendererData = AssetDatabase.LoadAssetAtPath<ScriptableObject>(UrpRendererPath);
            if (rendererData == null)
            {
                throw new InvalidOperationException("[M1Setup] URP renderer data missing: " + UrpRendererPath);
            }

            // Default pipeline of GraphicsSettings.
            UnityEngine.Object graphicsSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0];
            SerializedObject graphicsObject = new SerializedObject(graphicsSettingsAsset);
            SerializedProperty customRenderPipeline = graphicsObject.FindProperty("m_CustomRenderPipeline");
            if (customRenderPipeline == null)
            {
                throw new InvalidOperationException("[M1Setup] GraphicsSettings.m_CustomRenderPipeline property not found.");
            }
            if (customRenderPipeline.objectReferenceValue != urp)
            {
                customRenderPipeline.objectReferenceValue = urp;
                graphicsObject.ApplyModifiedPropertiesWithoutUndo();
            }

            // Every quality level uses the same URP asset.
            UnityEngine.Object qualitySettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            SerializedObject qualityObject = new SerializedObject(qualitySettingsAsset);
            SerializedProperty qualityArray = qualityObject.FindProperty("m_QualitySettings");
            if (qualityArray == null || !qualityArray.isArray || qualityArray.arraySize == 0)
            {
                throw new InvalidOperationException("[M1Setup] QualitySettings.m_QualitySettings not found or empty.");
            }
            for (int i = 0; i < qualityArray.arraySize; i++)
            {
                SerializedProperty entry = qualityArray.GetArrayElementAtIndex(i);
                SerializedProperty pipeline = entry.FindPropertyRelative("customRenderPipeline");
                if (pipeline == null)
                {
                    throw new InvalidOperationException("[M1Setup] customRenderPipeline property missing at quality index " + i);
                }
                if (pipeline.objectReferenceValue != urp)
                {
                    pipeline.objectReferenceValue = urp;
                }
            }
            qualityObject.ApplyModifiedPropertiesWithoutUndo();

            // URP asset must point at the renderer asset.
            SerializedObject urpObject = new SerializedObject(urp);
            SerializedProperty rendererList = urpObject.FindProperty("m_RendererDataList");
            if (rendererList == null || !rendererList.isArray || rendererList.arraySize == 0 ||
                rendererList.GetArrayElementAtIndex(0).objectReferenceValue != rendererData)
            {
                throw new InvalidOperationException("[M1Setup] " + UrpAssetPath + " does not reference " + UrpRendererPath + " as its renderer.");
            }

            // Input System event handling: Dynamic Update.
            if (InputSystem.settings.updateMode != InputSettings.UpdateMode.ProcessEventsInDynamicUpdate)
            {
                InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
                EditorUtility.SetDirty(InputSystem.settings);
            }
            if (InputSystem.settings.updateMode != InputSettings.UpdateMode.ProcessEventsInDynamicUpdate)
            {
                throw new InvalidOperationException("[M1Setup] Input System update mode is not ProcessEventsInDynamicUpdate.");
            }

            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                throw new InvalidOperationException("[M1Setup] Color space must be Linear.");
            }

            UnityEngine.Object projectSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            SerializedObject projectObject = new SerializedObject(projectSettingsAsset);
            SerializedProperty activeInputHandler = projectObject.FindProperty("activeInputHandler");
            if (activeInputHandler == null || activeInputHandler.intValue != 1)
            {
                throw new InvalidOperationException("[M1Setup] Active Input Handling must be Input System Package (New) (activeInputHandler == 1).");
            }

            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ assets

        private static Material EnsureMaterial(string path, Color color, bool emissive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                UniversalRenderPipelineAsset urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
                shader = urp != null ? urp.defaultShader : null;
            }
            if (shader == null)
            {
                throw new InvalidOperationException("[M1Setup] URP/Lit shader not available.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Metallic", 0f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.2f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject BuildPlayerPrefab(InputActionAsset inputAsset, Material bodyMat, Material facingMat)
        {
            GameObject player = new GameObject("Player");
            player.transform.position = Vector3.zero;
            player.transform.rotation = Quaternion.identity;

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.skinWidth = 0.04f;
            controller.stepOffset = 0.2f;
            controller.slopeLimit = 45f;
            controller.minMoveDistance = 0f;

            PlayerMotor motor = player.AddComponent<PlayerMotor>();
            PlayerDodge dodge = player.AddComponent<PlayerDodge>();

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);

            GameObject body = CreateVisualPrimitive(PrimitiveType.Capsule, "Body", visual.transform, bodyMat);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);

            GameObject facing = new GameObject("Facing");
            facing.transform.SetParent(visual.transform, false);

            GameObject bar = CreateVisualPrimitive(PrimitiveType.Cube, "FacingBar", facing.transform, facingMat);
            bar.transform.localPosition = new Vector3(0f, 1.35f, 0.525f);
            bar.transform.localScale = new Vector3(0.10f, 0.06f, 0.65f);

            GameObject tip = CreateVisualPrimitive(PrimitiveType.Cube, "FacingTip", facing.transform, facingMat);
            tip.transform.localPosition = new Vector3(0f, 1.35f, 0.765f);
            tip.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            tip.transform.localScale = new Vector3(0.12f, 0.06f, 0.12f);

            PlayerController playerController = player.AddComponent<PlayerController>();

            SetObjectReference(motor, "characterController", controller);
            SetFloat(motor, "speed", 6f);
            SetFloat(motor, "groundStick", 2f);
            SetFloat(dodge, "distance", 4f);
            SetFloat(dodge, "duration", 0.25f);
            SetFloat(dodge, "invulnerableDuration", 0.18f);
            SetFloat(dodge, "cooldown", 0.80f);
            SetObjectReference(playerController, "actions", inputAsset);
            SetObjectReference(playerController, "motor", motor);
            SetObjectReference(playerController, "dodge", dodge);
            SetObjectReference(playerController, "visual", visual.transform);

            bool success;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(player, PrefabPath, out success);
            UnityEngine.Object.DestroyImmediate(player);
            if (!success || prefab == null)
            {
                throw new InvalidOperationException("[M1Setup] Failed to save Player prefab: " + PrefabPath);
            }
            return prefab;
        }

        private static GameObject CreateVisualPrimitive(PrimitiveType type, string name, Transform parent, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return go;
        }

        private static void BuildEnvironment(Material floorMat, Material wallMat)
        {
            GameObject arena = new GameObject("Arena");

            CreateArenaBox(arena.transform, "Floor", new Vector3(0f, -0.25f, 0f), new Vector3(30f, 0.5f, 30f), floorMat);
            CreateArenaBox(arena.transform, "North", new Vector3(0f, 1f, 15.25f), new Vector3(31f, 2f, 0.5f), wallMat);
            CreateArenaBox(arena.transform, "South", new Vector3(0f, 1f, -15.25f), new Vector3(31f, 2f, 0.5f), wallMat);
            CreateArenaBox(arena.transform, "East", new Vector3(15.25f, 1f, 0f), new Vector3(0.5f, 2f, 30f), wallMat);
            CreateArenaBox(arena.transform, "West", new Vector3(-15.25f, 1f, 0f), new Vector3(0.5f, 2f, 30f), wallMat);

            GameObject pillars = new GameObject("Pillars");
            pillars.transform.SetParent(arena.transform, false);
            CreateArenaBox(pillars.transform, "Pillar_A", new Vector3(5f, 1f, 3f), new Vector3(2f, 2f, 2f), wallMat);
            CreateArenaBox(pillars.transform, "Pillar_B", new Vector3(-5f, 1f, -3f), new Vector3(2f, 2f, 2f), wallMat);
        }

        private static void CreateArenaBox(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;

            BoxCollider collider = go.GetComponent<BoxCollider>();
            collider.isTrigger = false;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        }

        private static Camera BuildCamera(Transform target)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";

            Quaternion rotation = Quaternion.Euler(CameraRotationEuler);
            cameraObject.transform.rotation = rotation;
            cameraObject.transform.position = target.position - rotation * Vector3.forward * CameraDistance;

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            cameraObject.AddComponent<AudioListener>();

            CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
            SetFloat(follow, "distance", CameraDistance);
            SetFloat(follow, "smoothTime", CameraSmoothTime);
            SetVector3(follow, "fixedRotation", CameraRotationEuler);
            SetBool(follow, "autoFollow", true);
            return camera;
        }

        private static void BuildLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
        }

        // ------------------------------------------------------------------ validation

        private static void EnsureCombatTestInBuildSettings()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i] != null && scenes[i].path == ScenePath)
                {
                    scenes[i] = new EditorBuildSettingsScene(ScenePath, true);
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ValidateEverything(InputActionAsset inputAsset, Material floorMat, Material wallMat, Material bodyMat, Material facingMat)
        {
            // Reload from disk: AssetDatabase.Refresh can invalidate previously loaded instances.
            inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            floorMat = AssetDatabase.LoadAssetAtPath<Material>(FloorMatPath);
            wallMat = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
            bodyMat = AssetDatabase.LoadAssetAtPath<Material>(BodyMatPath);
            facingMat = AssetDatabase.LoadAssetAtPath<Material>(FacingMatPath);
            List<string> errors = new List<string>();
            void Check(bool condition, string message)
            {
                if (!condition)
                {
                    errors.Add(message);
                }
            }

            // ---- project
            Check(PlayerSettings.colorSpace == ColorSpace.Linear, "Color space is not Linear.");
            Check(InputSystem.settings.updateMode == InputSettings.UpdateMode.ProcessEventsInDynamicUpdate, "Input System update mode is not Dynamic Update.");
            Check(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset, "GraphicsSettings default render pipeline is not a UniversalRenderPipelineAsset.");
            Check(QualitySettings.renderPipeline is UniversalRenderPipelineAsset, "Current quality render pipeline is not a UniversalRenderPipelineAsset.");

            UnityEngine.Object projectSettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            SerializedObject projectObject = new SerializedObject(projectSettingsAsset);
            SerializedProperty activeInputHandler = projectObject.FindProperty("activeInputHandler");
            Check(activeInputHandler != null && activeInputHandler.intValue == 1, "activeInputHandler is not 1 (Input System Package New).");

            UnityEngine.Object qualitySettingsAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            SerializedObject qualityObject = new SerializedObject(qualitySettingsAsset);
            SerializedProperty qualityArray = qualityObject.FindProperty("m_QualitySettings");
            for (int i = 0; qualityArray != null && i < qualityArray.arraySize; i++)
            {
                SerializedProperty pipeline = qualityArray.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline");
                Check(pipeline != null && pipeline.objectReferenceValue is UniversalRenderPipelineAsset,
                    "Quality level " + i + " does not use a UniversalRenderPipelineAsset.");
            }

            // ---- assets
            Check(inputAsset != null, "InputActionAsset missing.");
            if (inputAsset != null)
            {
                InputActionMap map = inputAsset.FindActionMap("Gameplay", false);
                Check(map != null, "GameInput is missing the Gameplay map.");
                InputAction move = inputAsset.FindAction("Move", false);
                InputAction point = inputAsset.FindAction("Point", false);
                InputAction dodge = inputAsset.FindAction("Dodge", false);
                Check(move != null && move.type == InputActionType.Value && move.expectedControlType == "Vector2", "Move action is not Value/Vector2.");
                Check(point != null && point.type == InputActionType.PassThrough && point.expectedControlType == "Vector2", "Point action is not PassThrough/Vector2.");
                Check(dodge != null && dodge.type == InputActionType.Button, "Dodge action is not Button.");
                if (move != null)
                {
                    List<string> movePaths = move.bindings.Select(b => b.path).ToList();
                    Check(movePaths.Contains("<Keyboard>/w") && movePaths.Contains("<Keyboard>/a") &&
                          movePaths.Contains("<Keyboard>/s") && movePaths.Contains("<Keyboard>/d") &&
                          movePaths.Contains("2DVector"),
                        "Move action is missing the WASD 2DVector composite.");
                }
                if (point != null)
                {
                    Check(point.bindings.Any(b => b.path == "<Mouse>/position"), "Point action is not bound to <Mouse>/position.");
                }
                if (dodge != null)
                {
                    Check(dodge.bindings.Any(b => b.path == "<Keyboard>/space"), "Dodge action is not bound to <Keyboard>/space.");
                }
            }

            Check(floorMat != null && floorMat.shader != null && floorMat.shader.name == "Universal Render Pipeline/Lit", "Floor material invalid.");
            Check(wallMat != null && wallMat.shader != null && wallMat.shader.name == "Universal Render Pipeline/Lit", "Wall material invalid.");
            Check(bodyMat != null && bodyMat.shader != null && bodyMat.shader.name == "Universal Render Pipeline/Lit", "Body material invalid.");
            Check(facingMat != null && facingMat.shader != null && facingMat.shader.name == "Universal Render Pipeline/Lit", "Facing material invalid.");

            // ---- prefab
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Check(prefab != null, "Player prefab missing.");
            if (prefab != null)
            {
                ValidatePlayerObject(prefab, prefab, inputAsset, bodyMat, facingMat, "Prefab", Check);
            }

            // ---- scene
            Scene scene = SceneManager.GetActiveScene();
            Check(scene.path == ScenePath, "Active scene is not CombatTest.");
            bool combatTestInBuild = false;
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (buildScene != null && buildScene.path == ScenePath && buildScene.enabled)
                {
                    combatTestInBuild = true;
                    break;
                }
            }
            Check(combatTestInBuild, "Build settings must contain CombatTest as an enabled scene.");

            Check(GameObject.Find("Arena") != null, "Arena root missing.");
            Check(GameObject.Find("Player") != null, "Player root missing.");
            Check(GameObject.Find("Directional Light") != null, "Directional Light missing.");

            GameObject[] roots = scene.GetRootGameObjects();
            int cameraCount = 0;
            int audioListenerCount = 0;
            int playerControllerCount = 0;
            foreach (GameObject root in roots)
            {
                Camera[] cameras = root.GetComponentsInChildren<Camera>(true);
                cameraCount += cameras.Length;
                audioListenerCount += root.GetComponentsInChildren<AudioListener>(true).Length;
                playerControllerCount += root.GetComponentsInChildren<PlayerController>(true).Length;
            }
            Check(cameraCount == 1, "Expected exactly one Camera in the scene, found " + cameraCount + ".");
            Check(audioListenerCount == 1, "Expected exactly one AudioListener in the scene, found " + audioListenerCount + ".");
            Check(playerControllerCount == 1, "Expected exactly one PlayerController in the scene, found " + playerControllerCount + ".");

            // Missing scripts / null references anywhere in the scene.
            foreach (GameObject root in roots)
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    Component[] components = transform.GetComponents<Component>();
                    if (components.Any(c => c == null))
                    {
                        errors.Add("Missing script on " + transform.name + ".");
                    }
                }
            }

            // ---- arena geometry
            ValidateBox("Floor", roots, new Vector3(0f, -0.25f, 0f), new Vector3(30f, 0.5f, 30f), floorMat, Check, true);
            ValidateBox("North", roots, new Vector3(0f, 1f, 15.25f), new Vector3(31f, 2f, 0.5f), wallMat, Check, true);
            ValidateBox("South", roots, new Vector3(0f, 1f, -15.25f), new Vector3(31f, 2f, 0.5f), wallMat, Check, true);
            ValidateBox("East", roots, new Vector3(15.25f, 1f, 0f), new Vector3(0.5f, 2f, 30f), wallMat, Check, true);
            ValidateBox("West", roots, new Vector3(-15.25f, 1f, 0f), new Vector3(0.5f, 2f, 30f), wallMat, Check, true);
            ValidateBox("Pillar_A", roots, new Vector3(5f, 1f, 3f), new Vector3(2f, 2f, 2f), wallMat, Check, false);
            ValidateBox("Pillar_B", roots, new Vector3(-5f, 1f, -3f), new Vector3(2f, 2f, 2f), wallMat, Check, false);

            // ---- player instance
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                Check(PrefabUtility.GetPrefabInstanceStatus(player) == PrefabInstanceStatus.Connected, "Scene Player is not a connected prefab instance.");
                Check(PrefabUtility.GetCorrespondingObjectFromSource(player) == prefab, "Scene Player instance does not reference Player.prefab.");
                Check(Vector3.Distance(player.transform.position, Vector3.zero) < 0.0001f, "Player is not at the origin.");
                Check(Quaternion.Angle(player.transform.rotation, Quaternion.identity) < 0.01f, "Player root rotation is not identity.");
                Check(Vector3.Distance(player.transform.localScale, Vector3.one) < 0.0001f, "Player root scale is not one.");
                ValidatePlayerObject(player, prefab, inputAsset, bodyMat, facingMat, "ScenePlayer", Check);
            }

            // ---- camera
            Camera camera = Camera.main;
            Check(camera != null, "Camera.main is null.");
            if (camera != null)
            {
                Check(camera.orthographic && Mathf.Abs(camera.orthographicSize - 8f) < 0.0001f, "Camera is not orthographic Size 8.");
                Check(Mathf.Abs(camera.nearClipPlane - 0.1f) < 0.0001f && Mathf.Abs(camera.farClipPlane - 80f) < 0.0001f, "Camera clip planes incorrect.");
                Check(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(CameraRotationEuler)) < 0.01f, "Camera rotation is not (55,0,0).");
                CameraFollow follow = camera.GetComponent<CameraFollow>();
                Check(follow != null, "CameraFollow missing on Main Camera.");
                if (follow != null && player != null)
                {
                    Check(GetObjectReference(follow, "target") == player.transform, "CameraFollow target is not the scene Player.");
                    Check(Mathf.Abs(GetFloat(follow, "distance") - CameraDistance) < 0.0001f, "CameraFollow distance is not 18.");
                    Check(Mathf.Abs(GetFloat(follow, "smoothTime") - CameraSmoothTime) < 0.0001f, "CameraFollow smoothTime is not 0.10.");
                    Vector3 fixedRotation = GetVector3(follow, "fixedRotation");
                    Check(Vector3.Distance(fixedRotation, CameraRotationEuler) < 0.001f, "CameraFollow fixedRotation is not (55,0,0).");
                    Vector3 expected = player.transform.position - Quaternion.Euler(CameraRotationEuler) * Vector3.forward * CameraDistance;
                    Check(Vector3.Distance(camera.transform.position, expected) < 0.01f, "Camera initial position is not the ideal position.");
                    Check(player.transform.Find("Main Camera") == null, "Main Camera must not be a child of Player.");
                }
            }

            // ---- light
            Light light = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).FirstOrDefault();
            Check(light != null, "Directional Light missing.");
            if (light != null)
            {
                Check(light.type == LightType.Directional && light.shadows == LightShadows.Soft, "Light type/shadows incorrect.");
                Check(Mathf.Abs(light.intensity - 1.2f) < 0.0001f, "Light intensity is not 1.2.");
                Check(Quaternion.Angle(light.transform.rotation, Quaternion.Euler(50f, -30f, 0f)) < 0.01f, "Light rotation is not (50,-30,0).");
            }

            // ---- physics layer matrix
            Check(!Physics.GetIgnoreLayerCollision(0, 0), "Default physics layer collision is disabled.");

            if (errors.Count > 0)
            {
                throw new InvalidOperationException("[M1Setup] Validation failed:\n - " + string.Join("\n - ", errors));
            }
        }

        private static void ValidatePlayerObject(GameObject player, GameObject prefab, InputActionAsset inputAsset,
            Material bodyMat, Material facingMat, string label, Action<bool, string> check)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            PlayerMotor motor = player.GetComponent<PlayerMotor>();
            PlayerDodge dodge = player.GetComponent<PlayerDodge>();
            PlayerController playerController = player.GetComponent<PlayerController>();

            check(player.GetComponents<PlayerController>().Length == 1, label + ": PlayerController count != 1.");
            check(player.GetComponents<PlayerMotor>().Length == 1, label + ": PlayerMotor count != 1.");
            check(player.GetComponents<PlayerDodge>().Length == 1, label + ": PlayerDodge count != 1.");
            check(controller != null, label + ": CharacterController missing.");
            check(motor != null, label + ": PlayerMotor missing.");
            check(dodge != null, label + ": PlayerDodge missing.");
            check(playerController != null, label + ": PlayerController missing.");

            if (controller != null)
            {
                check(Mathf.Abs(controller.height - 1.8f) < 0.0001f, label + ": CC height != 1.8.");
                check(Mathf.Abs(controller.radius - 0.35f) < 0.0001f, label + ": CC radius != 0.35.");
                check(Vector3.Distance(controller.center, new Vector3(0f, 0.9f, 0f)) < 0.0001f, label + ": CC center != (0,0.9,0).");
                check(Mathf.Abs(controller.skinWidth - 0.04f) < 0.0001f, label + ": CC skinWidth != 0.04.");
                check(Mathf.Abs(controller.stepOffset - 0.2f) < 0.0001f, label + ": CC stepOffset != 0.2.");
                check(Mathf.Abs(controller.slopeLimit - 45f) < 0.0001f, label + ": CC slopeLimit != 45.");
                check(controller.minMoveDistance == 0f, label + ": CC minMoveDistance != 0.");
            }

            if (motor != null)
            {
                check(GetObjectReference(motor, "characterController") == controller, label + ": PlayerMotor.characterController not linked.");
                check(Mathf.Abs(GetFloat(motor, "speed") - 6f) < 0.0001f, label + ": PlayerMotor.speed != 6.");
                check(Mathf.Abs(GetFloat(motor, "groundStick") - 2f) < 0.0001f, label + ": PlayerMotor.groundStick != 2.");
            }

            if (dodge != null)
            {
                check(Mathf.Abs(GetFloat(dodge, "distance") - 4f) < 0.0001f, label + ": PlayerDodge.distance != 4.");
                check(Mathf.Abs(GetFloat(dodge, "duration") - 0.25f) < 0.0001f, label + ": PlayerDodge.duration != 0.25.");
                check(Mathf.Abs(GetFloat(dodge, "invulnerableDuration") - 0.18f) < 0.0001f, label + ": PlayerDodge.invulnerableDuration != 0.18.");
                check(Mathf.Abs(GetFloat(dodge, "cooldown") - 0.80f) < 0.0001f, label + ": PlayerDodge.cooldown != 0.80.");
            }

            Transform visual = player.transform.Find("Visual");
            check(visual != null, label + ": Visual child missing.");
            if (playerController != null)
            {
                check(GetObjectReference(playerController, "actions") == inputAsset, label + ": PlayerController.actions is not GameInput.");
                check(GetObjectReference(playerController, "motor") == motor, label + ": PlayerController.motor not linked.");
                check(GetObjectReference(playerController, "dodge") == dodge, label + ": PlayerController.dodge not linked.");
                check(GetObjectReference(playerController, "visual") == visual, label + ": PlayerController.visual not linked.");
            }

            if (visual != null)
            {
                check(visual.localPosition == Vector3.zero && Quaternion.Angle(visual.localRotation, Quaternion.identity) < 0.01f, label + ": Visual root transform is not identity.");
                Transform body = visual.Find("Body");
                Transform facing = visual.Find("Facing");
                check(body != null, label + ": Visual/Body missing.");
                check(facing != null, label + ": Visual/Facing missing.");
                if (body != null)
                {
                    check(body.GetComponent<CapsuleCollider>() == null && body.GetComponent<Collider>() == null, label + ": Body still has a collider.");
                    MeshRenderer renderer = body.GetComponent<MeshRenderer>();
                    check(renderer != null && renderer.sharedMaterial == bodyMat, label + ": Body material is not Body.mat.");
                    check(Vector3.Distance(body.localPosition, new Vector3(0f, 0.9f, 0f)) < 0.0001f, label + ": Body local position wrong.");
                    check(Vector3.Distance(body.localScale, new Vector3(0.7f, 0.9f, 0.7f)) < 0.0001f, label + ": Body local scale wrong.");
                }
                if (facing != null)
                {
                    Transform bar = facing.Find("FacingBar");
                    Transform tip = facing.Find("FacingTip");
                    check(bar != null && tip != null, label + ": FacingBar / FacingTip missing.");
                    if (bar != null && tip != null)
                    {
                        float maxZ = Mathf.Max(
                            bar.localPosition.z + bar.localScale.z * 0.5f,
                            tip.localPosition.z + (tip.localScale.z * 0.5f * Mathf.Sqrt(2f)));
                        check(Mathf.Abs(maxZ - 0.85f) < 0.01f, label + ": Facing indicator does not reach 0.85m (maxZ=" + maxZ + ").");
                        MeshRenderer barRenderer = bar.GetComponent<MeshRenderer>();
                        MeshRenderer tipRenderer = tip.GetComponent<MeshRenderer>();
                        check(barRenderer != null && barRenderer.sharedMaterial == facingMat, label + ": FacingBar material is not Facing.mat.");
                        check(tipRenderer != null && tipRenderer.sharedMaterial == facingMat, label + ": FacingTip material is not Facing.mat.");
                        check(bar.GetComponent<Collider>() == null && tip.GetComponent<Collider>() == null, label + ": Facing indicator still has a collider.");
                    }
                }
            }
        }

        private static void ValidateBox(string name, GameObject[] roots, Vector3 expectedPosition, Vector3 expectedScale,
            Material expectedMaterial, Action<bool, string> check, bool directChildOfArena)
        {
            GameObject box = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name == name)
                .Select(t => t.gameObject)
                .FirstOrDefault();
            check(box != null, "Arena box missing: " + name);
            if (box == null)
            {
                return;
            }
            Vector3 worldPosition = box.transform.position;
            Vector3 worldScale = box.transform.lossyScale;
            check(Vector3.Distance(worldPosition, expectedPosition) < 0.0001f, name + ": position wrong (" + worldPosition + ").");
            check(Vector3.Distance(worldScale, expectedScale) < 0.0001f, name + ": scale wrong (" + worldScale + ").");
            BoxCollider collider = box.GetComponent<BoxCollider>();
            check(collider != null && !collider.isTrigger, name + ": BoxCollider missing or is a trigger.");
            check(box.GetComponent<Rigidbody>() == null, name + ": must not have a Rigidbody.");
            check(box.GetComponent<CharacterController>() == null, name + ": must not have a CharacterController.");
            MeshRenderer renderer = box.GetComponent<MeshRenderer>();
            check(renderer != null && renderer.sharedMaterial == expectedMaterial, name + ": material wrong.");
            check(GameObjectUtility.GetStaticEditorFlags(box) != 0, name + ": not marked static.");
            if (directChildOfArena)
            {
                check(box.transform.parent != null && box.transform.parent.name == "Arena", name + ": not a direct child of Arena.");
            }
            else
            {
                check(box.transform.parent != null && box.transform.parent.name == "Pillars", name + ": not a child of Pillars.");
            }
        }

        // ------------------------------------------------------------------ serialized helpers

        private static void SetObjectReference(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            if (serializedProperty == null)
            {
                throw new InvalidOperationException("[M1Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            serializedProperty.objectReferenceValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(UnityEngine.Object target, string property, float value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            if (serializedProperty == null)
            {
                throw new InvalidOperationException("[M1Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            serializedProperty.floatValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(UnityEngine.Object target, string property, bool value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            if (serializedProperty == null)
            {
                throw new InvalidOperationException("[M1Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            serializedProperty.boolValue = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector3(UnityEngine.Object target, string property, Vector3 value)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            if (serializedProperty == null)
            {
                throw new InvalidOperationException("[M1Setup] Property not found: " + target.GetType().Name + "." + property);
            }
            serializedProperty.vector3Value = value;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UnityEngine.Object GetObjectReference(UnityEngine.Object target, string property)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            return serializedProperty != null ? serializedProperty.objectReferenceValue : null;
        }

        private static float GetFloat(UnityEngine.Object target, string property)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            return serializedProperty != null ? serializedProperty.floatValue : float.NaN;
        }

        private static Vector3 GetVector3(UnityEngine.Object target, string property)
        {
            SerializedObject serializedObject = new SerializedObject(target);
            SerializedProperty serializedProperty = serializedObject.FindProperty(property);
            return serializedProperty != null ? serializedProperty.vector3Value : Vector3.zero;
        }
    }
}
