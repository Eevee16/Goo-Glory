using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GooGlory.EditorTools
{
    /// <summary>
    /// One-click placeholder sandbox: GooGlory > Build Iso Sandbox Scene.
    /// Creates the tuning asset and slimes (first run only), the Player and enemy prefabs, materials, and
    /// Assets/_Project/Scenes/IsoSandbox.unity. Safe to re-run: prefabs and the scene are overwritten, but
    /// existing PlayerTuning and Slime assets are kept so your tuned values are never lost.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        const string InputPath = "Assets/_Project/Input/GooGloryControls.inputactions";
        const string PrefabDir = "Assets/_Project/Prefabs";
        const string PrefabPath = PrefabDir + "/Player.prefab";
        const string SceneDir = "Assets/_Project/Scenes";
        const string ScenePath = SceneDir + "/IsoSandbox.unity";
        const string MatDir = "Assets/_Project/Materials";
        const string TuningDir = "Assets/_Project/Tuning";
        const string TuningPath = TuningDir + "/PlayerTuning.asset";
        const string SlimeDir = "Assets/_Project/Slimes";

        const float ArenaHalf = 30f;   // sandbox floor is 60 x 60

        [MenuItem("GooGlory/Build Iso Sandbox Scene")]
        public static void Build()
        {
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (actions == null)
            {
                Debug.LogError($"Input actions not found at {InputPath}. " +
                               "Check that the Input System package is installed and the folder was copied intact.");
                return;
            }

            // NewScene(Single) would silently discard unsaved changes, so ask first.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (var dir in new[] { PrefabDir, SceneDir, MatDir, TuningDir, SlimeDir })
                Directory.CreateDirectory(dir);

            if (GraphicsSettings.currentRenderPipeline == null)
                Debug.LogWarning("No render pipeline asset is active, so the Standard shader is used for the placeholders. " +
                                 "Use a Universal 3D (URP) project to match the proposal.");

            var tuning = GetOrCreateTuning();
            var slimes = CreateSlimes();
            var prefab = BuildPlayerPrefab(actions, tuning, slimes);
            var chaser = BuildEnemyPrefab<ChaserEnemy>("Chaser", "Enemy_Chaser", new Color(0.8f, 0.3f, 0.3f), 0.9f);
            var spitter = BuildEnemyPrefab<SpitterEnemy>("Spitter", "Enemy_Spitter", new Color(0.6f, 0.35f, 0.8f), 0.8f);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

            BuildEnvironment();
            var spawner = BuildWaveSpawner(chaser, spitter);
            BuildBoss(spawner);
            BuildTestObjects();

            // Camera rig (rig > camera)
            var rigGo = new GameObject("CameraRig");
            var rig = rigGo.AddComponent<IsometricCameraRig>();
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(rigGo.transform, false);
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            rig.ApplyRigPose();
            rig.SetArenaBounds(new Vector2(-ArenaHalf, -ArenaHalf), new Vector2(ArenaHalf, ArenaHalf));

            // Spawn points + player spawner
            var sp1 = new GameObject("SpawnPoint_P1").transform;
            sp1.position = new Vector3(-1.5f, 0, 0);
            var sp2 = new GameObject("SpawnPoint_P2").transform;
            sp2.position = new Vector3(1.5f, 0, 0);

            var playerSpawner = new GameObject("LocalPlayerSpawner").AddComponent<LocalPlayerSpawner>();
            playerSpawner.playerPrefab = prefab;
            playerSpawner.spawnPoints = new[] { sp1, sp2 };

            // Encounter logic + debug tools
            new GameObject("EncounterManager").AddComponent<EncounterManager>();
            new GameObject("WorldHUD").AddComponent<WorldHUD>();
            new GameObject("DebugHUD").AddComponent<DebugHUD>();
            new GameObject("TuningPanel").AddComponent<TuningPanel>().tuning = tuning;

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {ScenePath}. Press Play, then join with Space/Enter or A/Start. F2 opens the tuning panel.");
        }

        // ------------------------------------------------------------------ scene content

        static void BuildEnvironment()
        {
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Ground: one collider for the base, thin visual tiles on top.
            var matA = GetMat("Ground_A", new Color(0.42f, 0.55f, 0.38f));
            var matB = GetMat("Ground_B", new Color(0.36f, 0.48f, 0.33f));
            var matBase = GetMat("Ground_Base", new Color(0.30f, 0.38f, 0.28f));
            float size = ArenaHalf * 2f;
            Cube("Ground", new Vector3(0, -0.5f, 0), new Vector3(size, 1, size), matBase, null, true);
            var tiles = new GameObject("GroundTiles").transform;
            int n = (int)(size / 4f);
            float start = -ArenaHalf + 2f;
            for (int x = 0; x < n; x++)
                for (int z = 0; z < n; z++)
                    Cube($"Tile_{x}_{z}", new Vector3(start + x * 4f, 0.01f, start + z * 4f),
                        new Vector3(3.9f, 0.02f, 3.9f), (x + z) % 2 == 0 ? matA : matB, tiles, false);

            var wallMat = GetMat("Stone", new Color(0.55f, 0.55f, 0.58f));
            var walls = new GameObject("Obstacles").transform;
            float w = ArenaHalf - 0.5f;
            Cube("Wall_N", new Vector3(0, 1.5f, w), new Vector3(size, 3, 1), wallMat, walls, true);
            Cube("Wall_S", new Vector3(0, 1.5f, -w), new Vector3(size, 3, 1), wallMat, walls, true);
            Cube("Wall_E", new Vector3(w, 1.5f, 0), new Vector3(1, 3, size), wallMat, walls, true);
            Cube("Wall_W", new Vector3(-w, 1.5f, 0), new Vector3(1, 3, size), wallMat, walls, true);
            Cube("Pillar_1", new Vector3(-4, 1.5f, 6), new Vector3(2, 3, 2), wallMat, walls, true);
            Cube("Pillar_2", new Vector3(5, 1.5f, -6), new Vector3(2, 3, 2), wallMat, walls, true);
            Cube("Pillar_3", new Vector3(14, 1.5f, 12), new Vector3(2, 3, 2), wallMat, walls, true);
            Cube("Pillar_4", new Vector3(-16, 1.5f, -14), new Vector3(2, 3, 2), wallMat, walls, true);
            Cube("Block_1", new Vector3(-9, 0.75f, -3), new Vector3(5, 1.5f, 2), wallMat, walls, true);
            Cube("Block_2", new Vector3(18, 0.75f, -10), new Vector3(2, 1.5f, 6), wallMat, walls, true);
        }

        /// <summary>Floor hazards for the i-frame test and the stationary dummy.</summary>
        static void BuildTestObjects()
        {
            var zoneMat = GetMat("StrikeZone", new Color(0.35f, 0.35f, 0.4f));
            Cube("StrikeZone_1", new Vector3(6, 0.05f, 4), new Vector3(5, 0.1f, 5), zoneMat, null, false)
                .AddComponent<TestStrikeZone>();
            Cube("StrikeZone_2", new Vector3(-6, 0.05f, -2), new Vector3(5, 0.1f, 5), zoneMat, null, false)
                .AddComponent<TestStrikeZone>();

            var dummyRoot = new GameObject("TrainingDummy");
            dummyRoot.transform.position = new Vector3(-12f, 0f, 8f);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.SetParent(dummyRoot.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
            body.GetComponent<Renderer>().sharedMaterial = GetMat("Dummy", new Color(0.75f, 0.55f, 0.3f));
            body.AddComponent<Hurtbox>();
            dummyRoot.AddComponent<TrainingDummy>();
        }

        static WaveSpawner BuildWaveSpawner(ChaserEnemy chaser, SpitterEnemy spitter)
        {
            var go = new GameObject("WaveSpawner");
            var spawner = go.AddComponent<WaveSpawner>();
            spawner.chaserPrefab = chaser;
            spawner.spitterPrefab = spitter;

            var points = new[]
            {
                new Vector3(-16f, 0f, -14f), new Vector3(16f, 0f, -14f),
                new Vector3(-16f, 0f, 14f), new Vector3(16f, 0f, 14f)
            };
            spawner.spawnPoints = points.Select((p, i) =>
            {
                var t = new GameObject($"WaveSpawnPoint_{i + 1}").transform;
                t.SetParent(go.transform, false);
                t.position = p;
                return t;
            }).ToArray();
            return spawner;
        }

        static void BuildBoss(WaveSpawner gate)
        {
            var root = new GameObject("Boss");
            root.transform.position = new Vector3(0f, 0f, 24f);
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());   // the CharacterController is the collider
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            body.transform.localScale = new Vector3(3.2f, 1.8f, 3.2f);
            body.GetComponent<Renderer>().sharedMaterial = GetMat("Boss", new Color(0.45f, 0.3f, 0.25f));

            var cc = root.AddComponent<CharacterController>();
            cc.height = 3.6f;
            cc.radius = 1.6f;
            cc.center = new Vector3(0f, 1.8f, 0f);
            root.AddComponent<Hurtbox>();

            var boss = root.AddComponent<BossController>();
            AssignReference(boss, "gate", gate);
        }

        // ------------------------------------------------------------------ assets

        static PlayerTuning GetOrCreateTuning()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PlayerTuning>(TuningPath);
            if (existing != null) return existing;

            var asset = ScriptableObject.CreateInstance<PlayerTuning>();
            AssetDatabase.CreateAsset(asset, TuningPath);
            return asset;
        }

        /// <summary>The four starter slimes. Existing slime assets are left alone so tuned values are kept.</summary>
        static SlimeData[] CreateSlimes()
        {
            var ember = GetOrCreateSlime("Ember", s =>
            {
                s.displayName = "Ember"; s.color = new Color(1f, 0.5f, 0.15f);
                s.description = "Fast bolt. Bursts on impact.";
                s.travel = SlimeTravel.Bolt; s.projectileSpeed = 18f; s.range = 15f; s.projectileRadius = 0.3f; s.directDamage = 10f;
                s.impact = SlimeImpact.Burst; s.impactRadius = 2.8f; s.impactDamage = 14f; s.defianceDrain = 0f;
            });
            var mire = GetOrCreateSlime("Mire", s =>
            {
                s.displayName = "Mire"; s.color = new Color(0.35f, 0.85f, 0.35f);
                s.description = "Lobbed glob. Slows everything in the puddle.";
                s.travel = SlimeTravel.Lob; s.projectileSpeed = 11f; s.range = 12f; s.projectileRadius = 0.4f; s.directDamage = 4f; s.lobHeight = 3f;
                s.impact = SlimeImpact.Mire; s.impactRadius = 3.2f; s.impactDamage = 4f; s.effectDuration = 3f; s.slowFactor = 0.4f; s.defianceDrain = 15f;
            });
            var volt = GetOrCreateSlime("Volt", s =>
            {
                s.displayName = "Volt"; s.color = new Color(1f, 0.9f, 0.2f);
                s.description = "Piercing streak. Shocks and stuns on impact.";
                s.travel = SlimeTravel.Pierce; s.projectileSpeed = 28f; s.range = 17f; s.projectileRadius = 0.35f; s.directDamage = 7f;
                s.impact = SlimeImpact.Shock; s.impactRadius = 2.2f; s.impactDamage = 6f; s.effectDuration = 1.2f; s.defianceDrain = 35f;
            });
            var tide = GetOrCreateSlime("Tide", s =>
            {
                s.displayName = "Tide"; s.color = new Color(0.3f, 0.6f, 1f);
                s.description = "Fan of pellets. Pulls enemies into a whirlpool.";
                s.travel = SlimeTravel.Scatter; s.projectileSpeed = 17f; s.range = 10f; s.projectileRadius = 0.25f;
                s.projectileCount = 3; s.spreadDegrees = 28f; s.directDamage = 12f;
                s.impact = SlimeImpact.Vortex; s.impactRadius = 3.2f; s.impactDamage = 4f; s.pullStrength = 12f; s.defianceDrain = 25f;
            });
            return new[] { ember, mire, volt, tide };
        }

        static SlimeData GetOrCreateSlime(string fileName, Action<SlimeData> setup)
        {
            string path = $"{SlimeDir}/{fileName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<SlimeData>(path);
            if (existing != null) return existing;

            var slime = ScriptableObject.CreateInstance<SlimeData>();
            setup(slime);
            AssetDatabase.CreateAsset(slime, path);
            return slime;
        }

        static GameObject BuildPlayerPrefab(InputActionAsset actions, PlayerTuning tuning, SlimeData[] slimes)
        {
            var root = new GameObject("Player");

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());   // the CharacterController is the collider
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0, 1f, 0);
            body.GetComponent<Renderer>().sharedMaterial = GetMat("Player", Color.white);

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "FacingMarker";
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(body.transform, false);
            marker.transform.localPosition = new Vector3(0, 0.3f, 0.55f);
            marker.transform.localScale = new Vector3(0.35f, 0.25f, 0.5f);
            marker.GetComponent<Renderer>().sharedMaterial = GetMat("Marker", new Color(0.15f, 0.15f, 0.15f));

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.45f;
            cc.center = new Vector3(0, 1f, 0);
            root.AddComponent<Hurtbox>();   // the CharacterController is the hurt collider

            var pi = root.AddComponent<PlayerInput>();
            pi.actions = actions;
            pi.defaultActionMap = "Player";
            pi.notificationBehavior = PlayerNotifications.InvokeCSharpEvents;
            pi.neverAutoSwitchControlSchemes = true;

            // Order matters: the others require PlayerController, so add the controller first.
            var controller = root.AddComponent<PlayerController>();
            root.AddComponent<PlayerHealth>();
            var feedback = root.AddComponent<PlayerFeedback>();
            var launcher = root.AddComponent<SlimeLauncher>();

            AssignReference(controller, "tuning", tuning);
            AssignReference(feedback, "effectMaterial", GetFxMat());
            ConfigureLauncher(launcher, slimes);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>P1 gets Ember + Volt (damage + stun), P2 gets Mire + Tide (slow + pull). Swap them in play with 1/2 or the D-pad.</summary>
        static void ConfigureLauncher(SlimeLauncher launcher, SlimeData[] slimes)
        {
            var so = new SerializedObject(launcher);

            var roster = so.FindProperty("roster");
            roster.arraySize = slimes.Length;
            for (int i = 0; i < slimes.Length; i++)
                roster.GetArrayElementAtIndex(i).objectReferenceValue = slimes[i];

            // slimes order: Ember, Mire, Volt, Tide
            var pairs = new[] { (slimes[0], slimes[2]), (slimes[1], slimes[3]) };
            var loadouts = so.FindProperty("defaultLoadouts");
            loadouts.arraySize = pairs.Length;
            for (int i = 0; i < pairs.Length; i++)
            {
                var element = loadouts.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("slot1").objectReferenceValue = pairs[i].Item1;
                element.FindPropertyRelative("slot2").objectReferenceValue = pairs[i].Item2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static T BuildEnemyPrefab<T>(string prefabName, string materialName, Color color, float bodyScale) where T : EnemyBase
        {
            var root = new GameObject(prefabName);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, bodyScale, 0f);
            body.transform.localScale = Vector3.one * bodyScale;
            body.GetComponent<Renderer>().sharedMaterial = GetMat(materialName, color);

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2f * bodyScale;
            cc.radius = 0.45f * bodyScale;
            cc.center = new Vector3(0f, bodyScale, 0f);
            root.AddComponent<Hurtbox>();
            root.AddComponent<T>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{prefabName}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<T>();
        }

        static void AssignReference(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"Field '{field}' not found on {target.GetType().Name}.");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Material GetMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = GraphicsSettings.currentRenderPipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            var mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>Unlit material for the dodge trail and dust (works in URP and built-in).</summary>
        static Material GetFxMat()
        {
            string path = $"{MatDir}/FX_Sprite.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var mat = new Material(Shader.Find("Sprites/Default")) { color = Color.white };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void AddSceneToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Any(s => s.path == ScenePath)) return;
            EditorBuildSettings.scenes = scenes.Concat(new[] { new EditorBuildSettingsScene(ScenePath, true) }).ToArray();
        }
    }
}
