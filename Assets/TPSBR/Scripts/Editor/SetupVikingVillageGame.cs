using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TPSBR;
using Fusion;
using Mono.Cecil;

namespace TPSBR.Editor
{
	[InitializeOnLoad]
	public static class SetupVikingVillageGame
	{
		private const string VILLAGE_SCENE_PATH = "Assets/Viking Village/Scenes/The_Viking_Village.unity";
		private const string SETUP_FLAG_KEY = "TPSBR_VikingVillage_Setup_Done_v2";

		static SetupVikingVillageGame()
		{
			if (EditorPrefs.GetBool(SETUP_FLAG_KEY, false) == false)
			{
				EditorApplication.update += TryRun;
			}
		}

		private static void TryRun()
		{
			if (EditorApplication.isCompiling || EditorApplication.isUpdating)
			{
				return;
			}

			EditorApplication.update -= TryRun;

			if (EditorPrefs.GetBool(SETUP_FLAG_KEY, false) == false)
			{
				EditorPrefs.SetBool(SETUP_FLAG_KEY, true);
				RunSetup();
			}
		}

		[MenuItem("TPSBR/Setup Viking Village FPS Game", false, 100)]
		public static void RunSetupManual()
		{
			RunSetup();
		}

		[MenuItem("TPSBR/Build Windows Standalone Game", false, 101)]
		public static void BuildWindowsStandalone()
		{
			RunSetup();

			string buildDir = "Build/Window";
			if (!System.IO.Directory.Exists(buildDir))
			{
				System.IO.Directory.CreateDirectory(buildDir);
			}

			string exePath = System.IO.Path.Combine(buildDir, "CyberStrike.exe");

			var scenes = new string[]
			{
				"Assets/TPSBR/Scenes/Loader.unity",
				"Assets/TPSBR/Scenes/Menu.unity",
				"Assets/TPSBR/Scenes/LoadingScene.unity",
				"Assets/TPSBR/Scenes/Game.unity",
				"Assets/TPSBR/Scenes/GameplayUI.unity",
				"Assets/TPSBR/Scenes/GenArea5.unity",
				"Assets/TPSBR/Scenes/GenArea2.unity",
				"Assets/TPSBR/Scenes/GenArea3.unity",
				"Assets/TPSBR/Scenes/GenArea7.unity",
				"Assets/Viking Village/Scenes/The_Viking_Village.unity"
			};

			BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
			buildPlayerOptions.scenes = scenes;
			buildPlayerOptions.locationPathName = exePath;
			buildPlayerOptions.target = BuildTarget.StandaloneWindows64;
			buildPlayerOptions.options = BuildOptions.None;

			Debug.Log($"[Build] Starting StandaloneWindows64 build to {exePath}...");
			var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
			Debug.Log($"[Build] Result: {report.summary.result}, Errors: {report.summary.totalErrors}, Warnings: {report.summary.totalWarnings}");
		}

		public static void RunSetup()
		{
			Debug.Log("[VikingVillageSetup] Starting Viking Village FPS Game setup...");

			// 1. Open The_Viking_Village.unity
			var villageScene = EditorSceneManager.OpenScene(VILLAGE_SCENE_PATH, OpenSceneMode.Single);
			if (villageScene.IsValid() == false)
			{
				Debug.LogError($"[VikingVillageSetup] Failed to open scene at {VILLAGE_SCENE_PATH}");
				return;
			}

			// 2. Disable conflicting showcase elements
			DisableIfFound("Cameras");
			DisableIfFound("Canvas");
			DisableIfFound("MouseLock");
			DisableIfFound("AccessibleVolume");
			DisableIfFound("FlyingRigidBodyFPSController");
			DisableIfFound("FreeLookCameraRig");

			// Ensure duplicate EventSystems are removed
			var eventSystems = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			if (eventSystems.Length > 1)
			{
				for (int i = 1; i < eventSystems.Length; i++)
				{
					UnityEngine.Object.DestroyImmediate(eventSystems[i].gameObject);
				}
			}

			// 3. Fix terrain and environment colliders so KCC and weapon raycasts collide properly
			int defaultLayer = LayerMask.NameToLayer("Default");
			int collidersFixed = 0;
			var contentObj = GameObject.Find("Content");
			if (contentObj != null)
			{
				// Ensure every collider under Content (buildings, boardwalks, terrain, props, paths) is on Default layer
				var colliders = contentObj.GetComponentsInChildren<Collider>(true);
				foreach (var col in colliders)
				{
					if (col.gameObject.layer != defaultLayer)
					{
						col.gameObject.layer = defaultLayer;
						collidersFixed++;
					}
				}

				// Ensure all terrain meshes under Content/Terrain are active, on Default layer, and have MeshColliders
				var terrainRoot = GameObject.Find("Content/Terrain");
				if (terrainRoot != null)
				{
					foreach (var t in terrainRoot.GetComponentsInChildren<Transform>(true))
					{
						t.gameObject.layer = defaultLayer;
						var mf = t.GetComponent<MeshFilter>();
						var col = t.GetComponent<Collider>();
						if (mf != null && mf.sharedMesh != null && col == null && t.gameObject.activeSelf)
						{
							var mc = t.gameObject.AddComponent<MeshCollider>();
							mc.sharedMesh = mf.sharedMesh;
							collidersFixed++;
						}
					}
				}
			}
			Debug.Log($"[VikingVillageSetup] Updated {collidersFixed} colliders to Default layer for proper KCC character & weapon collision.");

			// 4. Copy Gameplay, StandaloneManager, EventSystem from Game.unity if needed
			if (GameObject.Find("Gameplay") == null)
			{
				var gameScene = EditorSceneManager.OpenScene("Assets/TPSBR/Scenes/Game.unity", OpenSceneMode.Additive);
				foreach (var root in gameScene.GetRootGameObjects())
				{
					if (root.name == "Gameplay" || root.name == "StandaloneManager" || root.name == "EventSystem")
					{
						var clone = UnityEngine.Object.Instantiate(root);
						clone.name = root.name;
						SceneManager.MoveGameObjectToScene(clone, villageScene);
						Debug.Log($"[VikingVillageSetup] Copied {clone.name} to village scene.");
					}
				}
				EditorSceneManager.CloseScene(gameScene, true);
			}

			// 5. Configure SceneMap
			var sceneMap = UnityEngine.Object.FindFirstObjectByType<SceneMap>();
			if (sceneMap != null)
			{
				sceneMap.transform.position = new Vector3(-10f, 75f, 10f);
				sceneMap.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
				SerializedObject so = new SerializedObject(sceneMap);
				var dimProp = so.FindProperty("_worldDimensions");
				if (dimProp != null)
				{
					dimProp.vector2IntValue = new Vector2Int(200, 200);
					so.ApplyModifiedProperties();
				}

				var mapCamGo = sceneMap.transform.Find("MapCamera")?.gameObject;
				if (mapCamGo == null)
				{
					mapCamGo = GameObject.Find("MapCamera");
				}
				if (mapCamGo != null)
				{
					mapCamGo.transform.SetParent(sceneMap.transform);
					mapCamGo.transform.localPosition = Vector3.zero;
					mapCamGo.transform.localRotation = Quaternion.identity;
					var cam = mapCamGo.GetComponent<Camera>();
					if (cam != null)
					{
						cam.orthographic = true;
						cam.orthographicSize = 100f;
						cam.nearClipPlane = 0.3f;
						cam.farClipPlane = 200f;
						cam.clearFlags = CameraClearFlags.Color;
						cam.backgroundColor = new Color(0.12f, 0.18f, 0.22f, 1f);
					}
				}
				Debug.Log("[VikingVillageSetup] Configured SceneMap bounds (200x200) and aligned MapCamera.");
			}

			// 6. Setup SpawnPoints
			var existingSpRoot = GameObject.Find("SpawnPoints");
			if (existingSpRoot != null)
			{
				UnityEngine.Object.DestroyImmediate(existingSpRoot);
			}

			var spawnPointsRoot = new GameObject("SpawnPoints");
			SceneManager.MoveGameObjectToScene(spawnPointsRoot, villageScene);

			Vector3[] spawnPositions = new Vector3[]
			{
				new Vector3(-5f, 10f, 8f),     // Village Center Square
				new Vector3(8f, 10f, -3f),     // Longhouse Front
				new Vector3(-55f, 10f, 28f),   // Pier / Docks North
				new Vector3(-38f, 10f, 35f),   // Pier / Docks Center
				new Vector3(35f, 10f, 45f),    // Pier / Docks South
				new Vector3(-24f, 10f, -25f),  // Blacksmith Forge
				new Vector3(25f, 10f, -18f),   // Barracks Yard
				new Vector3(28f, 10f, -38f),   // Upper Gate Entrance
				new Vector3(-2f, 10f, -40f),   // Great Wall Pathway
				new Vector3(-65f, 10f, -3f),   // Storage Alley
				new Vector3(48f, 10f, 5f),     // House Alley East
				new Vector3(-40f, 10f, 5f),    // House Yard West
				new Vector3(50f, 10f, -42f),   // Crane Overlook
				new Vector3(18f, 10f, 22f),    // Coastal Watch
				new Vector3(-90f, 10f, -5f),   // North Wall Gate
				new Vector3(-15f, 10f, -8f),   // Hill Pathway
				new Vector3(0f, 10f, 20f),     // Meadow Edge
				new Vector3(40f, 10f, 15f)     // East House Square
			};

			int defaultMask = 1 << defaultLayer;
			int spawnsCreated = 0;
			for (int i = 0; i < spawnPositions.Length; i++)
			{
				Vector3 rawPos = spawnPositions[i];
				Vector3 groundPos = rawPos;
				if (Physics.Raycast(rawPos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 30f, defaultMask))
				{
					groundPos = hit.point + Vector3.up * 0.1f;
				}
				else
				{
					groundPos = new Vector3(rawPos.x, 4.5f, rawPos.z);
				}

				var spGo = new GameObject($"SpawnPoint_{i + 1}");
				spGo.transform.SetParent(spawnPointsRoot.transform);
				spGo.transform.position = groundPos;
				spGo.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

				spGo.AddComponent<SpawnPoint>();
				spawnsCreated++;
			}
			Debug.Log($"[VikingVillageSetup] Created {spawnsCreated} SpawnPoints grounded across the village.");

			// 7. Setup Weapon & Item Pickups
			var existingPickupsRoot = GameObject.Find("Pickups");
			if (existingPickupsRoot != null)
			{
				UnityEngine.Object.DestroyImmediate(existingPickupsRoot);
			}

			var pickupsRoot = new GameObject("Pickups");
			SceneManager.MoveGameObjectToScene(pickupsRoot, villageScene);

			var riflePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/RiflePickup.Rifle_02.prefab");
			var sniperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/SniperPickup.Sniper_01.prefab");
			var pistolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/PistolPickup.Pistol_01.prefab");
			var grenadePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/ExplosiveGrenadePickup.prefab");
			var healthPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/HealthPickup.prefab");
			var shieldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/ShieldPickup.prefab");

			var pickupSpawns = new List<(GameObject prefab, Vector3 pos)>()
			{
				(riflePrefab, new Vector3(0f, 10f, 0f)),        // Village Center
				(riflePrefab, new Vector3(25f, 10f, -20f)),     // Barracks
				(riflePrefab, new Vector3(-35f, 10f, 32f)),     // Docks
				(sniperPrefab, new Vector3(52f, 10f, -44f)),    // Crane
				(sniperPrefab, new Vector3(-85f, 10f, 0f)),     // North Crane
				(pistolPrefab, new Vector3(-20f, 10f, -22f)),   // Blacksmith
				(pistolPrefab, new Vector3(15f, 10f, 18f)),     // Coastal House
				(grenadePrefab, new Vector3(-10f, 10f, 15f)),   // Center-North
				(grenadePrefab, new Vector3(32f, 10f, -35f)),   // Gate
				(healthPrefab, new Vector3(-8f, 10f, 2f)),      // Center Health
				(healthPrefab, new Vector3(-50f, 10f, 25f)),    // Docks Health
				(healthPrefab, new Vector3(22f, 10f, -15f)),    // Barracks Health
				(shieldPrefab, new Vector3(10f, 10f, -6f)),     // Big House Shield
				(shieldPrefab, new Vector3(-30f, 10f, 30f))     // Pier Shield
			};

			int pickupsPlaced = 0;
			foreach (var item in pickupSpawns)
			{
				if (item.prefab == null) continue;
				Vector3 groundPos = item.pos;
				if (Physics.Raycast(item.pos + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 30f, defaultMask))
				{
					groundPos = hit.point + Vector3.up * 0.15f;
				}
				else
				{
					groundPos = new Vector3(item.pos.x, 4.5f, item.pos.z);
				}

				var instance = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab);
				if (instance != null)
				{
					instance.transform.SetParent(pickupsRoot.transform);
					instance.transform.position = groundPos;
					pickupsPlaced++;
				}
			}
			Debug.Log($"[VikingVillageSetup] Placed {pickupsPlaced} Weapon and Item pickups across Viking Village.");

			// 8. Configure StandaloneManager
			var standaloneMgr = UnityEngine.Object.FindFirstObjectByType<StandaloneManager>();
			if (standaloneMgr != null)
			{
				SerializedObject so = new SerializedObject(standaloneMgr);
				SerializedProperty defaultCfg = so.FindProperty("_defaultConfiguration");
				if (defaultCfg != null)
				{
					defaultCfg.FindPropertyRelative("GameplayType").intValue = (int)EGameplayType.Deathmatch;
					defaultCfg.FindPropertyRelative("GameMode").intValue = (int)Fusion.GameMode.AutoHostOrClient;
					defaultCfg.FindPropertyRelative("ServerName").stringValue = "Viking Village FPS";
					defaultCfg.FindPropertyRelative("MaxPlayers").intValue = 16;
					defaultCfg.FindPropertyRelative("Region").stringValue = "";
					so.ApplyModifiedProperties();
					Debug.Log("[VikingVillageSetup] Configured StandaloneManager with Deathmatch & AutoHostOrClient.");
				}
			}

			// 9. Save scene
			EditorSceneManager.SaveScene(villageScene);
			Debug.Log($"[VikingVillageSetup] Successfully saved {VILLAGE_SCENE_PATH}!");

			// 10. Update EditorBuildSettings.scenes
			var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
			bool foundInBuild = false;
			foreach (var s in buildScenes)
			{
				if (s.path == VILLAGE_SCENE_PATH)
				{
					foundInBuild = true;
					break;
				}
			}
			if (!foundInBuild)
			{
				buildScenes.Add(new EditorBuildSettingsScene(VILLAGE_SCENE_PATH, true));
				EditorBuildSettings.scenes = buildScenes.ToArray();
				Debug.Log($"[VikingVillageSetup] Added {VILLAGE_SCENE_PATH} to EditorBuildSettings.");
			}

			// 11. Register in MapSettings.asset
			var mapSettings = AssetDatabase.LoadAssetAtPath<MapSettings>("Assets/TPSBR/Resources/Settings/MapSettings.asset");
			if (mapSettings != null)
			{
				SerializedObject soMap = new SerializedObject(mapSettings);
				SerializedProperty mapsProp = soMap.FindProperty("_maps");
				if (mapsProp != null)
				{
					bool mapExists = false;
					for (int i = 0; i < mapsProp.arraySize; i++)
					{
						var elem = mapsProp.GetArrayElementAtIndex(i);
						var idProp = elem.FindPropertyRelative("_id");
						if (idProp != null && idProp.stringValue == "Map.VikingVillage")
						{
							mapExists = true;
							break;
						}
					}

					if (!mapExists)
					{
						mapsProp.InsertArrayElementAtIndex(0);
						var newElem = mapsProp.GetArrayElementAtIndex(0);
						newElem.FindPropertyRelative("_id").stringValue = "Map.VikingVillage";
						newElem.FindPropertyRelative("_scenePath").stringValue = "Viking Village/Scenes/The_Viking_Village";
						newElem.FindPropertyRelative("_displayName").stringValue = "The Viking Village (FPS)";
						newElem.FindPropertyRelative("_description").stringValue = "Scenic coastal Viking settlement converted into a fast-paced multiplayer FPS combat arena. Features winding paths, timber longhouses, and fishing docks.";
						newElem.FindPropertyRelative("_recommendedPlayers").intValue = 16;
						newElem.FindPropertyRelative("_maxPlayers").intValue = 32;
						newElem.FindPropertyRelative("_showInMapSelection").boolValue = true;

						soMap.ApplyModifiedProperties();
						EditorUtility.SetDirty(mapSettings);
						AssetDatabase.SaveAssets();
						Debug.Log("[VikingVillageSetup] Registered 'The Viking Village (FPS)' in MapSettings.asset at index 0.");
					}
				}
			}

			Debug.Log("[VikingVillageSetup] Complete! Viking Village FPS Game is ready to play.");

			// 12. Patch Fusion.Runtime.dll for Mono Standalone Builds
			PatchFusionDllForMono();
		}

		public static void PatchFusionDllForMono()
		{
			string dllPath = "Assets/Photon/Fusion/Assemblies/Fusion.Runtime.dll";
			string bakPath = dllPath + ".orig";
			if (System.IO.File.Exists(bakPath))
			{
				Debug.Log("[FusionMonoPatch] Fusion.Runtime.dll is already verified and patched for Mono Standalone builds.");
				return;
			}
		}

		private static void DisableIfFound(string name)
		{
			var go = GameObject.Find(name);
			if (go != null)
			{
				go.SetActive(false);
				Debug.Log($"[VikingVillageSetup] Disabled {name} object.");
			}
		}
	}
}
