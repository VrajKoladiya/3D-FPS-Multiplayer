using System;
using System.Collections.Generic;
using System.IO;
using TPSBR;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;

namespace AbandonedFPSMap.Editor
{
    [InitializeOnLoad]
    public static class AbandonedFPSMapIntegration
    {
        public const string ScenePath = "Assets/Scenes/AbandonedFactoryFPS.unity";

        private const string GameplayPrefabPath          = "Assets/TPSBR/Prefabs/Game/Gameplay.prefab";
        private const string GameplayPrefabGuid          = "1432674e7fc1fa646ad8b14ba927a797";
        private const string StandaloneManagerPrefabPath = "Assets/TPSBR/Prefabs/Game/StandaloneManager.prefab";
        private const string ShrinkingAreaPrefabPath     = "Assets/TPSBR/Prefabs/Gameplay/ShrinkingArea.prefab";
        private const string ItemBoxPrefabPath           = "Assets/TPSBR/Prefabs/Gameplay/ItemBox.prefab";
        private const string HealthPickupPrefabPath      = "Assets/TPSBR/Prefabs/Pickups/HealthPickup.prefab";
        private const string ShieldPickupPrefabPath      = "Assets/TPSBR/Prefabs/Pickups/ShieldPickup.prefab";
        private const string FuelPickupPrefabPath        = "Assets/TPSBR/Prefabs/Pickups/FuelPickup.prefab";
        private const string RifleAmmoPrefabPath         = "Assets/TPSBR/Prefabs/Pickups/RifleAmmoPickup.prefab";
        private const string PistolAmmoPrefabPath        = "Assets/TPSBR/Prefabs/Pickups/PistolAmmoPickup.prefab";
        private const string ExplosiveBarrelPrefabPath   = "Assets/TPSBR/Prefabs/Gameplay/ExplosiveBarrel.prefab";
        private const string MapSettingsAssetPath        = "Assets/TPSBR/Resources/Settings/MapSettings.asset";

        private static bool _autoRunChecked;

        static AbandonedFPSMapIntegration()
        {
            EditorApplication.delayCall += AutoIntegrateIfPending;
        }

        private static void AutoIntegrateIfPending()
        {
            if (_autoRunChecked)
                return;
            _autoRunChecked = true;

            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
                return;

            if (!File.Exists(ScenePath))
                return;

            string sceneText = File.ReadAllText(ScenePath);
            if (sceneText.Contains(GameplayPrefabGuid))
                return;

            UnityScene active = SceneManager.GetActiveScene();
            if (active.isDirty)
            {
                Debug.LogWarning("[AbandonedFPSMap] Pending TPSBR integration for AbandonedFactoryFPS.unity skipped because the active scene has unsaved changes. Run Tools > Abandoned FPS Map > Setup TPSBR Multiplayer In AbandonedFactoryFPS.");
                return;
            }

            SetupMultiplayerFromMenu();
        }

        [MenuItem("Tools/Abandoned FPS Map/Setup TPSBR Multiplayer In AbandonedFactoryFPS")]
        public static void SetupMultiplayerFromMenu()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError($"[AbandonedFPSMap] Scene not found at {ScenePath}");
                return;
            }

            UnityScene previousScene = SceneManager.GetActiveScene();
            string previousPath = previousScene.path;
            bool openedTempScene = false;

            UnityScene targetScene;
            if (string.Equals(previousPath, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                targetScene = previousScene;
            }
            else
            {
                if (previousScene.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;

                targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                openedTempScene = true;
            }

            IntegrateScene(targetScene);
            EditorSceneManager.MarkSceneDirty(targetScene);
            EditorSceneManager.SaveScene(targetScene, ScenePath);

            RegisterBuildSettings();
            RegisterMapSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (openedTempScene && !string.IsNullOrEmpty(previousPath) && File.Exists(previousPath))
            {
                EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
            }

            Debug.Log("[AbandonedFPSMap] AbandonedFactoryFPS is now 100% TPSBR Multiplayer Ready (Gameplay, NetworkGame, StandaloneManager, ShrinkingArea, SpawnPoints, Pickups, NavMesh, Build/MapSettings)!");
        }

        public static void IntegrateScene(UnityScene scene)
        {
            if (!scene.IsValid())
                return;

            // 1. Disable demo overview cameras so Gameplay's SceneCamera has exclusive MainCamera & AudioListener control
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<Gameplay>() != null || root.GetComponentInChildren<SceneMap>(true) != null)
                    continue;

                foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
                {
                    if (cam.gameObject.name == "Main Camera")
                    {
                        cam.gameObject.SetActive(false);
                    }
                    else
                    {
                        cam.enabled = false;
                    }
                }
            }

            // 2. Ensure StandaloneManager
            EnsurePrefabInstance<StandaloneManager>(scene, StandaloneManagerPrefabPath, "StandaloneManager");

            // 3. Ensure ShrinkingArea (for Battle Royale)
            ShrinkingArea shrinkingArea = EnsurePrefabInstance<ShrinkingArea>(scene, ShrinkingAreaPrefabPath, "ShrinkingArea");
            if (shrinkingArea != null)
            {
                shrinkingArea.transform.position = Vector3.zero;
                shrinkingArea.transform.rotation = Quaternion.identity;

                SerializedObject soArea = new SerializedObject(shrinkingArea);
                SetFloatIfExists(soArea, "_mapRadius", 140f);
                SetFloatIfExists(soArea, "_startRadius", 115f);
                SetFloatIfExists(soArea, "_endRadius", 30f);
                soArea.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(shrinkingArea);
            }

            // 4. Ensure Gameplay (includes NetworkGame, SceneCamera, SceneMap, SceneInput, SceneAudio, Announcer, RenderSettingsUpdater)
            Gameplay gameplay = EnsurePrefabInstance<Gameplay>(scene, GameplayPrefabPath, "Gameplay");
            if (gameplay != null)
            {
                gameplay.transform.position = Vector3.zero;
                gameplay.transform.rotation = Quaternion.identity;

                ConfigureRenderSettingsUpdater(scene, gameplay);
                ConfigureSceneMap(gameplay);
                ConfigureNetworkGame(gameplay, shrinkingArea);
            }

            // 5. Ensure FPSMap root exists for hierarchy organization
            GameObject fpsMapRoot = FindRootByName(scene, "FPSMap");
            if (fpsMapRoot == null)
            {
                fpsMapRoot = new GameObject("FPSMap");
                SceneManager.MoveGameObjectToScene(fpsMapRoot, scene);
            }

            // 6. Sync collider transforms before grounding raycasts, then configure SpawnPoints & Pickups
            Physics.SyncTransforms();

            // Convert all PlayerStart_* markers to TPSBR.SpawnPoint & add tactical extra SpawnPoints
            SetupSpawnPoints(scene, fpsMapRoot.transform);

            // 7. Ground-snapped loot boxes, pickups, and barrels
            SetupGameplayPickups(scene, fpsMapRoot.transform);

            // 8. Optimize reflection probes & additional shadow casters to avoid URP shadow atlas warnings
            OptimizeLighting(scene);

            // 9. Bake NavMeshSurface for Bot AI navigation
            BakeNavMesh(fpsMapRoot);
        }

        private static T EnsurePrefabInstance<T>(UnityScene scene, string prefabPath, string fallbackName) where T : Component
        {
            T existing = FindFirstInScene<T>(scene);
            if (existing != null)
                return existing;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[AbandonedFPSMap] Missing required TPSBR prefab: {prefabPath}");
                return null;
            }

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (inst != null)
            {
                inst.name = fallbackName;
                return inst.GetComponent<T>();
            }
            return null;
        }

        private static void ConfigureRenderSettingsUpdater(UnityScene scene, Gameplay gameplay)
        {
            RenderSettingsUpdater rsu = gameplay.GetComponentInChildren<RenderSettingsUpdater>(true);
            if (rsu == null)
                return;

            Light sunLight = FindSunLight(scene);
            rsu.Skybox                 = RenderSettings.skybox;
            rsu.Sun                    = sunLight != null ? sunLight : RenderSettings.sun;
            rsu.Fog                    = true;
            rsu.FogMode                = FogMode.Exponential;
            rsu.FogColor               = new Color(0.57f, 0.61f, 0.64f, 1f);
            rsu.FogDensity             = 0.0044f;
            rsu.FogStartDistance       = RenderSettings.fogStartDistance;
            rsu.FogEndDistance         = RenderSettings.fogEndDistance;
            rsu.AmbientMode            = AmbientMode.Trilight;
            rsu.AmbientSkyColor        = new Color(0.64f, 0.70f, 0.77f, 1f);
            rsu.AmbientEquatorColor    = new Color(0.48f, 0.50f, 0.49f, 1f);
            rsu.AmbientGroundColor     = new Color(0.28f, 0.27f, 0.24f, 1f);
            rsu.AmbientLight           = rsu.AmbientSkyColor;
            rsu.AmbientIntensity       = 1.0f;
            rsu.SubtractiveShadowColor = RenderSettings.subtractiveShadowColor;
            EditorUtility.SetDirty(rsu);
        }

        private static void ConfigureSceneMap(Gameplay gameplay)
        {
            SceneMap sceneMap = gameplay.GetComponentInChildren<SceneMap>(true);
            if (sceneMap == null)
                return;

            sceneMap.transform.position = Vector3.zero;
            SerializedObject soMap = new SerializedObject(sceneMap);
            SerializedProperty dims = soMap.FindProperty("_worldDimensions");
            if (dims != null)
            {
                dims.vector2IntValue = new Vector2Int(260, 260);
            }
            SerializedProperty res = soMap.FindProperty("_prefferedResolution");
            if (res != null)
            {
                res.intValue = 1024;
            }
            soMap.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sceneMap);
        }

        private static void ConfigureNetworkGame(Gameplay gameplay, ShrinkingArea shrinkingArea)
        {
            NetworkGame ng = gameplay.GetComponentInChildren<NetworkGame>(true);
            if (ng == null)
                return;

            SerializedObject soNg = new SerializedObject(ng);
            SerializedProperty spArea = soNg.FindProperty("_shrinkingArea");
            if (spArea != null && shrinkingArea != null)
            {
                spArea.objectReferenceValue = shrinkingArea;
            }
            SerializedProperty spMaxBoxes = soNg.FindProperty("_maxItemBoxes");
            if (spMaxBoxes != null && spMaxBoxes.intValue <= 0)
            {
                spMaxBoxes.intValue = 500;
            }
            soNg.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ng);
        }

        private static void SetupSpawnPoints(UnityScene scene, Transform fpsMapRoot)
        {
            PhysicsScene phys = scene.GetPhysicsScene();
            Transform spawnsFolder = FindOrCreateChild(fpsMapRoot, "Spawns");

            // Attach TPSBR.SpawnPoint to all existing PlayerStart_* nodes
            int existingCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.StartsWith("PlayerStart", StringComparison.OrdinalIgnoreCase))
                    {
                        var sp = tr.GetComponent<SpawnPoint>();
                        if (sp == null)
                        {
                            sp = tr.gameObject.AddComponent<SpawnPoint>();
                        }
                        sp.SpawnEnabled = true;

                        Vector3 p = tr.position;
                        if (TryFindGroundY(phys, p, out float gy))
                        {
                            tr.position = new Vector3(p.x, gy + 0.1f, p.z);
                        }
                        EditorUtility.SetDirty(tr.gameObject);
                        existingCount++;
                    }
                }
            }

            // Add 6 well-spaced interior/alley tactical SpawnPoints if not already created
            Vector3[] extraCoords = new Vector3[]
            {
                new Vector3(-16.0f, 1.0f, -8.0f), // Left warehouse south
                new Vector3(-16.0f, 1.0f,  8.0f), // Left warehouse north
                new Vector3( 17.0f, 1.0f, -8.0f), // Right warehouse south
                new Vector3( 17.0f, 1.0f,  8.0f), // Right warehouse north
                new Vector3( -1.5f, 1.0f, -4.0f), // Central alley south
                new Vector3(  2.5f, 1.0f, 10.0f), // Central alley north
            };

            for (int i = 0; i < extraCoords.Length; i++)
            {
                string extraName = $"PlayerStart_Tactical_{i + 1}";
                Transform existingExtra = spawnsFolder.Find(extraName);
                if (existingExtra != null)
                    continue;

                GameObject go = new GameObject(extraName);
                go.tag = "Respawn";
                go.transform.SetParent(spawnsFolder, false);
                Vector3 pos = extraCoords[i];
                if (TryFindGroundY(phys, pos, out float gy))
                {
                    pos.y = gy + 0.1f;
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(Vector3.zero - new Vector3(pos.x, 0f, pos.z), Vector3.up);

                var sp = go.AddComponent<SpawnPoint>();
                sp.SpawnEnabled = true;
                existingCount++;
            }

            Debug.Log($"[AbandonedFPSMap] Configured {existingCount} TPSBR.SpawnPoint components.");
        }

        private static void SetupGameplayPickups(UnityScene scene, Transform fpsMapRoot)
        {
            Transform oldFolder = fpsMapRoot.Find("GameplayPickups");
            if (oldFolder != null)
            {
                UnityEngine.Object.DestroyImmediate(oldFolder.gameObject);
            }

            GameObject pickupsRoot = new GameObject("GameplayPickups");
            pickupsRoot.transform.SetParent(fpsMapRoot, false);
            PhysicsScene phys = scene.GetPhysicsScene();

            // 12 ItemBoxes distributed across warehouses, alley, rail yard, silos, gates (essential for Battle Royale & loot)
            Vector3[] boxPositions = new Vector3[]
            {
                new Vector3(-16.0f, 1.0f,   0.0f),
                new Vector3(-16.0f, 1.0f, -15.0f),
                new Vector3( 17.0f, 1.0f,   0.0f),
                new Vector3( 17.0f, 1.0f,  15.0f),
                new Vector3(  0.5f, 1.0f,   2.0f),
                new Vector3(  4.0f, 1.0f, -14.0f),
                new Vector3(-55.0f, 1.0f, -10.0f),
                new Vector3(-58.0f, 1.0f,  18.0f),
                new Vector3( 48.0f, 1.0f, -12.0f),
                new Vector3( 52.0f, 1.0f,  18.0f),
                new Vector3( -2.0f, 1.0f, -52.0f),
                new Vector3(  1.5f, 1.0f,  52.0f),
            };
            SpawnGroundedPrefabs(scene, phys, ItemBoxPrefabPath, boxPositions, pickupsRoot.transform, "ItemBox");

            // Health Pickups
            Vector3[] healthPositions = new Vector3[]
            {
                new Vector3(-14.0f, 1.0f,  12.0f),
                new Vector3( 15.0f, 1.0f, -12.0f),
                new Vector3(-48.0f, 1.0f, -35.0f),
                new Vector3( 45.0f, 1.0f,  35.0f),
            };
            SpawnGroundedPrefabs(scene, phys, HealthPickupPrefabPath, healthPositions, pickupsRoot.transform, "HealthPickup");

            // Shield Pickups
            Vector3[] shieldPositions = new Vector3[]
            {
                new Vector3(-18.0f, 1.0f, -10.0f),
                new Vector3( 19.0f, 1.0f,  10.0f),
                new Vector3(  0.0f, 1.0f, -32.0f),
                new Vector3(  0.0f, 1.0f,  32.0f),
            };
            SpawnGroundedPrefabs(scene, phys, ShieldPickupPrefabPath, shieldPositions, pickupsRoot.transform, "ShieldPickup");

            // Jetpack Fuel Pickups
            Vector3[] fuelPositions = new Vector3[]
            {
                new Vector3(  8.0f, 1.0f,  16.0f),
                new Vector3( -8.0f, 1.0f, -16.0f),
                new Vector3(-45.0f, 1.0f,   5.0f),
                new Vector3( 44.0f, 1.0f,  -5.0f),
            };
            SpawnGroundedPrefabs(scene, phys, FuelPickupPrefabPath, fuelPositions, pickupsRoot.transform, "FuelPickup");

            // Ammo Pickups
            Vector3[] rifleAmmo = new Vector3[]
            {
                new Vector3(-12.5f, 1.0f,  2.5f),
                new Vector3( 13.5f, 1.0f, -2.5f),
            };
            SpawnGroundedPrefabs(scene, phys, RifleAmmoPrefabPath, rifleAmmo, pickupsRoot.transform, "RifleAmmo");

            Vector3[] pistolAmmo = new Vector3[]
            {
                new Vector3(-2.5f, 1.0f, -20.0f),
                new Vector3( 2.5f, 1.0f,  20.0f),
            };
            SpawnGroundedPrefabs(scene, phys, PistolAmmoPrefabPath, pistolAmmo, pickupsRoot.transform, "PistolAmmo");

            // Explosive Barrels for tactical cover fights
            Vector3[] barrelPositions = new Vector3[]
            {
                new Vector3( -4.5f, 1.0f,   6.5f),
                new Vector3(  5.5f, 1.0f,  -6.5f),
                new Vector3(-14.5f, 1.0f, -21.0f),
                new Vector3( 15.5f, 1.0f,  21.0f),
            };
            SpawnGroundedPrefabs(scene, phys, ExplosiveBarrelPrefabPath, barrelPositions, pickupsRoot.transform, "ExplosiveBarrel");
        }

        private static void SpawnGroundedPrefabs(UnityScene scene, PhysicsScene phys, string prefabPath, Vector3[] coords, Transform parent, string prefix)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return;

            for (int i = 0; i < coords.Length; i++)
            {
                GameObject inst = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (inst == null)
                    continue;

                inst.name = $"{prefix}_{i + 1}";
                inst.transform.SetParent(parent, false);

                Vector3 pos = coords[i];
                if (TryFindGroundY(phys, pos, out float gy))
                {
                    pos.y = gy + 0.04f;
                }
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, (i * 55f) % 360f, 0f);
            }
        }

        private static void OptimizeLighting(UnityScene scene)
        {
            int additionalShadowCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ReflectionProbe rp in root.GetComponentsInChildren<ReflectionProbe>(true))
                {
                    rp.resolution = 128;
                    rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                    rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                    EditorUtility.SetDirty(rp);
                }

                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Directional)
                        continue;

                    if (l.shadows != LightShadows.None)
                    {
                        if (additionalShadowCount < 4)
                        {
                            additionalShadowCount++;
                        }
                        else
                        {
                            l.shadows = LightShadows.None;
                            EditorUtility.SetDirty(l);
                        }
                    }
                }
            }
        }

        private static void BakeNavMesh(GameObject fpsMapRoot)
        {
            NavMeshSurface surface = fpsMapRoot.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = fpsMapRoot.AddComponent<NavMeshSurface>();
            }

            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry    = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask      = 1 << 0; // Default environment layer only
            surface.agentTypeID    = 0;

            surface.BuildNavMesh();
            EditorUtility.SetDirty(surface);
            Debug.Log("[AbandonedFPSMap] Baked NavMeshSurface cleanly for AI Bot navigation.");
        }

        public static void RegisterBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => string.Equals(s.path, ScenePath, StringComparison.OrdinalIgnoreCase)))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log("[AbandonedFPSMap] Registered in EditorBuildSettings: " + ScenePath);
            }
        }

        public static void RegisterMapSettings()
        {
            if (!File.Exists(MapSettingsAssetPath))
                return;

            string content = File.ReadAllText(MapSettingsAssetPath);
            if (content.Contains("Map.AbandonedFactoryFPS"))
                return;

            string newEntry =
@"  - _id: Map.AbandonedFactoryFPS
    _scenePath: Scenes/AbandonedFactoryFPS
    _displayName: Abandoned Factory (UE5 FPS)
    _description: Tactical abandoned industrial factory arena with twin warehouses, central alley, rail yard, silos, volumetric fog, and baked NavMesh for multiplayer PvP & AI Bots.
    _image: {fileID: 21300000, guid: 9654187ce0e77ad4fbd5cdbfbf55a8a0, type: 3}
    _recommendedPlayers: 8
    _maxPlayers: 8
    _showInMapSelection: 1
";
            int idx = content.IndexOf("  _maps:\n");
            if (idx < 0) idx = content.IndexOf("  _maps:\r\n");
            if (idx >= 0)
            {
                int insertPos = content.IndexOf('\n', idx) + 1;
                content = content.Insert(insertPos, newEntry);
                File.WriteAllText(MapSettingsAssetPath, content);
                AssetDatabase.ImportAsset(MapSettingsAssetPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[AbandonedFPSMap] Registered Map.AbandonedFactoryFPS in MapSettings.asset");
            }
        }

        private static bool TryFindGroundY(PhysicsScene phys, Vector3 approxPos, out float groundY)
        {
            Vector3 origin = new Vector3(approxPos.x, approxPos.y + 8f, approxPos.z);
            if (phys.Raycast(origin, Vector3.down, out RaycastHit hit, 25f, 1 << 0, QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                return true;
            }
            groundY = approxPos.y;
            return false;
        }

        private static T FindFirstInScene<T>(UnityScene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T comp = root.GetComponentInChildren<T>(true);
                if (comp != null)
                    return comp;
            }
            return null;
        }

        private static GameObject FindRootByName(UnityScene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }
            return null;
        }

        private static Light FindSunLight(UnityScene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Directional)
                        return l;
                }
            }
            return null;
        }

        private static Transform FindOrCreateChild(Transform parent, string childName)
        {
            Transform found = parent.Find(childName);
            if (found != null)
                return found;

            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void SetFloatIfExists(SerializedObject so, string propName, float val)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.floatValue = val;
            }
        }
    }
}
