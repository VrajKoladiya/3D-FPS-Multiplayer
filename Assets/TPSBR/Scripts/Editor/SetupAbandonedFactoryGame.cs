using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TPSBR;

namespace TPSBR.Editor
{
	public static class SetupAbandonedFactoryGame
	{
		private const string FACTORY_URP_SCENE_PATH = "Assets/ScansFactory/AbandonedFactory_URP/Demo/Factory_01_Day_URP.unity";
		private const string FACTORY_BUILTIN_SCENE_PATH = "Assets/ScansFactory/AbandonedFactory_BuiltIn/Demo/Factory_01_BuiltIn_Day.unity";

		[MenuItem("TPSBR/Setup Abandoned Factory FPS Game", false, 102)]
		public static void RunSetupManual()
		{
			SetupFactoryScene(FACTORY_URP_SCENE_PATH, "ScansFactory/AbandonedFactory_URP/Demo/Factory_01_Day_URP", "Map.AbandonedFactory", "Abandoned Factory (FPS)");
		}

		[MenuItem("TPSBR/Setup Abandoned Factory (BuiltIn) FPS Game", false, 103)]
		public static void RunSetupBuiltInManual()
		{
			SetupFactoryScene(FACTORY_BUILTIN_SCENE_PATH, "ScansFactory/AbandonedFactory_BuiltIn/Demo/Factory_01_BuiltIn_Day", "Map.AbandonedFactoryBuiltIn", "Abandoned Factory (BuiltIn)");
		}

		public static void SetupFactoryScene(string scenePath, string relativeScenePath, string mapId = "Map.AbandonedFactory", string mapDisplayName = "Abandoned Factory (FPS)")
		{
			Debug.Log($"[AbandonedFactorySetup] Starting setup for {scenePath}...");

			int defaultLayer = LayerMask.NameToLayer("Default");

			var factoryScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
			if (!factoryScene.IsValid())
			{
				Debug.LogError($"[AbandonedFactorySetup] Failed to open scene at {scenePath}");
				return;
			}

			// 1. Disable / Remove FPSPlayer showcase controller
			var fpsPlayer = GameObject.Find("FPSPlayer");
			if (fpsPlayer != null)
			{
				fpsPlayer.SetActive(false);
				Debug.Log("[AbandonedFactorySetup] Disabled FPSPlayer showcase controller.");
			}

			// Remove duplicate EventSystems
			var eventSystems = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			if (eventSystems.Length > 1)
			{
				for (int i = 1; i < eventSystems.Length; i++)
				{
					UnityEngine.Object.DestroyImmediate(eventSystems[i].gameObject);
				}
			}

			// 2. Comprehensive Collider Fix for KCC Character & Bullet Physics
			FixSceneColliders(factoryScene);

			// 3. Copy Gameplay, StandaloneManager, EventSystem from Game.unity if needed
			if (GameObject.Find("Gameplay") == null)
			{
				var gameScene = EditorSceneManager.OpenScene("Assets/TPSBR/Scenes/Game.unity", OpenSceneMode.Additive);
				foreach (var root in gameScene.GetRootGameObjects())
				{
					if (root.name == "Gameplay" || root.name == "StandaloneManager" || root.name == "EventSystem")
					{
						var clone = UnityEngine.Object.Instantiate(root);
						clone.name = root.name;
						SceneManager.MoveGameObjectToScene(clone, factoryScene);
						Debug.Log($"[AbandonedFactorySetup] Copied {clone.name} to factory scene.");
					}
				}
				EditorSceneManager.CloseScene(gameScene, true);
			}

			// 4. Configure SceneMap & MapCamera
			var sceneMap = UnityEngine.Object.FindFirstObjectByType<SceneMap>();
			if (sceneMap != null)
			{
				sceneMap.transform.position = new Vector3(45f, 60f, -5f);
				sceneMap.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
				SerializedObject so = new SerializedObject(sceneMap);
				var dimProp = so.FindProperty("_worldDimensions");
				if (dimProp != null)
				{
					dimProp.vector2IntValue = new Vector2Int(200, 160);
					so.ApplyModifiedProperties();
				}

				var mapCamGo = sceneMap.transform.Find("MapCamera")?.gameObject ?? GameObject.Find("MapCamera");
				if (mapCamGo != null)
				{
					mapCamGo.transform.SetParent(sceneMap.transform);
					mapCamGo.transform.localPosition = Vector3.zero;
					mapCamGo.transform.localRotation = Quaternion.identity;
					var cam = mapCamGo.GetComponent<Camera>();
					if (cam != null)
					{
						cam.orthographic = true;
						cam.orthographicSize = 90f;
						cam.nearClipPlane = 0.3f;
						cam.farClipPlane = 150f;
						cam.clearFlags = CameraClearFlags.Color;
						cam.backgroundColor = new Color(0.12f, 0.14f, 0.16f, 1f);
					}
				}
				Debug.Log("[AbandonedFactorySetup] Configured SceneMap (200x160) and MapCamera.");
			}

			// 5. Setup SpawnPoints
			var existingSp = GameObject.Find("SpawnPoints");
			if (existingSp != null) UnityEngine.Object.DestroyImmediate(existingSp);

			var spawnPointsRoot = new GameObject("SpawnPoints");
			SceneManager.MoveGameObjectToScene(spawnPointsRoot, factoryScene);

			Vector3[] spawnLocations = new Vector3[] {
				new Vector3(-7.76f, 1.12f, -29.15f), // Courtyard Entrance
				new Vector3(8.00f, 1.12f, -28.00f),  // South Front Alley Ground (CLEAR)
				new Vector3(-25.00f, 1.10f, -15.00f), // West Warehouse Dock Ground
				new Vector3(-15.00f, 1.15f, 0.00f),  // Train Tracks South
				new Vector3(5.00f, 1.10f, -10.00f),  // Courtyard Pallets Center Ground
				new Vector3(25.00f, 1.10f, -10.00f), // Courtyard Pipes East Ground
				new Vector3(45.00f, 1.11f, -10.00f), // East Gas Storage Area
				new Vector3(40.00f, 1.10f, 15.00f),  // Factory Interior Ground
				new Vector3(15.00f, 1.10f, 15.00f),  // Main Hall Ground
				new Vector3(-10.00f, 1.10f, 20.00f), // North Tracks / Gate Ground
				new Vector3(60.00f, 1.10f, -5.00f),  // East Chemical Ground
				new Vector3(75.00f, 1.50f, -15.00f), // East Perimeter Alley Ground
				new Vector3(80.00f, 1.50f, -10.00f), // Industrial Backlot Ground
				new Vector3(30.00f, 1.10f, -25.00f), // South Courtyard Ground
				new Vector3(-5.00f, 1.11f, -45.00f), // South Gate Ground
				new Vector3(20.00f, 1.10f, 25.00f),  // Factory North Yard Ground
				new Vector3(50.00f, 1.10f, 30.00f),  // Factory North East Loading Ground
				new Vector3(0.00f, 1.21f, 5.00f)     // Warehouse Loading Bay Mid Ground
			};

			int defaultMask = 1 << defaultLayer;
			int spawnsCreated = 0;
			for (int i = 0; i < spawnLocations.Length; i++)
			{
				Vector3 raw = spawnLocations[i];
				Vector3 groundPos = raw;
				if (Physics.Raycast(new Vector3(raw.x, 4.0f, raw.z), Vector3.down, out RaycastHit hit, 10f, defaultMask))
				{
					groundPos = hit.point + Vector3.up * 0.1f;
				}
				else
				{
					groundPos = raw;
				}

				var spGo = new GameObject("SpawnPoint_" + (i + 1));
				spGo.transform.SetParent(spawnPointsRoot.transform);
				spGo.transform.position = groundPos;
				spGo.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
				spGo.AddComponent<SpawnPoint>();
				spawnsCreated++;
			}
			Debug.Log($"[AbandonedFactorySetup] Created {spawnsCreated} grounded SpawnPoints.");

			// 6. Setup Pickups
			var existingPickups = GameObject.Find("Pickups");
			if (existingPickups != null) UnityEngine.Object.DestroyImmediate(existingPickups);

			var pickupsRoot = new GameObject("Pickups");
			SceneManager.MoveGameObjectToScene(pickupsRoot, factoryScene);

			var riflePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/RiflePickup.Rifle_02.prefab");
			var sniperPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/SniperPickup.Sniper_01.prefab");
			var pistolPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/PistolPickup.Pistol_01.prefab");
			var grenadePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/ExplosiveGrenadePickup.prefab");
			var healthPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/HealthPickup.prefab");
			var shieldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/ShieldPickup.prefab");

			var pickupSpawns = new List<(GameObject prefab, Vector3 pos)>()
			{
				(riflePrefab, new Vector3(5f, 1.10f, -10f)),        // Center Pallets
				(riflePrefab, new Vector3(40f, 1.10f, 15f)),       // Interior Ground
				(riflePrefab, new Vector3(-25f, 1.10f, -15f)),     // West Dock
				(sniperPrefab, new Vector3(20f, 1.10f, 25f)),      // North Yard Ground
				(sniperPrefab, new Vector3(75f, 1.50f, -15f)),     // East Perimeter
				(pistolPrefab, new Vector3(-7.76f, 1.12f, -29.15f)),// Courtyard Gate
				(pistolPrefab, new Vector3(15f, 1.10f, 15f)),      // Main Hall
				(grenadePrefab, new Vector3(25f, 1.10f, -10f)),    // Pipes Area
				(grenadePrefab, new Vector3(-10f, 1.10f, 20f)),    // North Tracks
				(healthPrefab, new Vector3(0f, 1.10f, -15f)),      // Center Health
				(healthPrefab, new Vector3(45f, 1.11f, -10f)),     // East Gas Health
				(healthPrefab, new Vector3(-20f, 1.10f, 0f)),      // Tracks Health
				(shieldPrefab, new Vector3(30f, 1.10f, -25f)),     // South Ground Shield
				(shieldPrefab, new Vector3(50f, 1.10f, 30f))       // North Loading Shield
			};

			int pickupsPlaced = 0;
			foreach (var item in pickupSpawns)
			{
				if (item.prefab == null) continue;
				Vector3 groundPos = item.pos;
				if (Physics.Raycast(new Vector3(item.pos.x, 4.0f, item.pos.z), Vector3.down, out RaycastHit hit, 10f, defaultMask))
				{
					groundPos = hit.point + Vector3.up * 0.15f;
				}
				else
				{
					groundPos = item.pos;
				}

				var instance = (GameObject)PrefabUtility.InstantiatePrefab(item.prefab);
				if (instance != null)
				{
					instance.transform.SetParent(pickupsRoot.transform);
					instance.transform.position = groundPos;
					pickupsPlaced++;
				}
			}
			Debug.Log($"[AbandonedFactorySetup] Placed {pickupsPlaced} Weapon & Item pickups.");

			// 7. Configure StandaloneManager
			var standaloneMgr = UnityEngine.Object.FindFirstObjectByType<StandaloneManager>();
			if (standaloneMgr != null)
			{
				SerializedObject so = new SerializedObject(standaloneMgr);
				SerializedProperty defaultCfg = so.FindProperty("_defaultConfiguration");
				if (defaultCfg != null)
				{
					defaultCfg.FindPropertyRelative("GameplayType").intValue = (int)EGameplayType.Deathmatch;
					defaultCfg.FindPropertyRelative("GameMode").intValue = 6; // AutoHostOrClient
					defaultCfg.FindPropertyRelative("ServerName").stringValue = "Abandoned Factory FPS";
					defaultCfg.FindPropertyRelative("MaxPlayers").intValue = 16;
					defaultCfg.FindPropertyRelative("Region").stringValue = "";
					so.ApplyModifiedProperties();
					Debug.Log("[AbandonedFactorySetup] Configured StandaloneManager with Deathmatch & AutoHostOrClient.");
				}
			}

			// 8. Capture & Configure Preview Image
			string previewPath = "Assets/TPSBR/Resources/MapImages/AbandonedFactoryPreview.png";
			if (!System.IO.File.Exists(previewPath))
			{
				var camGo = new GameObject("ThumbnailCam");
				var thumbCam = camGo.AddComponent<Camera>();
				thumbCam.transform.position = new Vector3(-12f, 7f, -42f);
				thumbCam.transform.rotation = Quaternion.Euler(14f, 42f, 0f);
				thumbCam.fieldOfView = 65f;

				var rt = new RenderTexture(1024, 576, 24);
				thumbCam.targetTexture = rt;
				thumbCam.Render();
				RenderTexture.active = rt;
				var tex = new Texture2D(1024, 576, TextureFormat.RGB24, false);
				tex.ReadPixels(new Rect(0, 0, 1024, 576), 0, 0);
				tex.Apply();
				RenderTexture.active = null;
				thumbCam.targetTexture = null;
				System.IO.File.WriteAllBytes(previewPath, tex.EncodeToPNG());
				UnityEngine.Object.DestroyImmediate(tex);
				UnityEngine.Object.DestroyImmediate(rt);
				UnityEngine.Object.DestroyImmediate(camGo);

				AssetDatabase.ImportAsset(previewPath, ImportAssetOptions.ForceUpdate);
				var importer = AssetImporter.GetAtPath(previewPath) as TextureImporter;
				if (importer != null)
				{
					importer.textureType = TextureImporterType.Sprite;
					importer.spriteImportMode = SpriteImportMode.Single;
					importer.SaveAndReimport();
				}
			}

			// 9. Save Scene
			EditorSceneManager.SaveScene(factoryScene);
			Debug.Log($"[AbandonedFactorySetup] Saved scene: {scenePath}");

			// 10. Register in EditorBuildSettings
			var buildScenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
			bool found = false;
			foreach (var s in buildScenes)
			{
				if (s.path == scenePath) { found = true; break; }
			}
			if (!found)
			{
				buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
				EditorBuildSettings.scenes = buildScenes.ToArray();
				Debug.Log($"[AbandonedFactorySetup] Added {scenePath} to EditorBuildSettings.");
			}

			// 11. Register in MapSettings.asset
			var mapSettings = AssetDatabase.LoadAssetAtPath<MapSettings>("Assets/TPSBR/Resources/Settings/MapSettings.asset");
			if (mapSettings != null)
			{
				var mapSprite = AssetDatabase.LoadAssetAtPath<Sprite>(previewPath);
				SerializedObject soMap = new SerializedObject(mapSettings);
				SerializedProperty mapsProp = soMap.FindProperty("_maps");
				if (mapsProp != null)
				{
					bool exists = false;
					for (int i = 0; i < mapsProp.arraySize; i++)
					{
						var elem = mapsProp.GetArrayElementAtIndex(i);
						var idProp = elem.FindPropertyRelative("_id");
						if (idProp != null && idProp.stringValue == mapId)
						{
							exists = true;
							elem.FindPropertyRelative("_scenePath").stringValue = relativeScenePath;
							elem.FindPropertyRelative("_displayName").stringValue = mapDisplayName;
							elem.FindPropertyRelative("_description").stringValue = "Atmospheric industrial factory complex converted into a tactical multiplayer FPS arena. Features warehouse corridors, train tracks, loading ramps, and pipe networks.";
							if (mapSprite != null) elem.FindPropertyRelative("_image").objectReferenceValue = mapSprite;
							elem.FindPropertyRelative("_recommendedPlayers").intValue = 16;
							elem.FindPropertyRelative("_maxPlayers").intValue = 32;
							elem.FindPropertyRelative("_showInMapSelection").boolValue = true;
							break;
						}
					}

					if (!exists)
					{
						mapsProp.InsertArrayElementAtIndex(0);
						var newElem = mapsProp.GetArrayElementAtIndex(0);
						newElem.FindPropertyRelative("_id").stringValue = mapId;
						newElem.FindPropertyRelative("_scenePath").stringValue = relativeScenePath;
						newElem.FindPropertyRelative("_displayName").stringValue = mapDisplayName;
						newElem.FindPropertyRelative("_description").stringValue = "Atmospheric industrial factory complex converted into a tactical multiplayer FPS arena. Features warehouse corridors, train tracks, loading ramps, and pipe networks.";
						if (mapSprite != null) newElem.FindPropertyRelative("_image").objectReferenceValue = mapSprite;
						newElem.FindPropertyRelative("_recommendedPlayers").intValue = 16;
						newElem.FindPropertyRelative("_maxPlayers").intValue = 32;
						newElem.FindPropertyRelative("_showInMapSelection").boolValue = true;
					}

					soMap.ApplyModifiedProperties();
					EditorUtility.SetDirty(mapSettings);
					AssetDatabase.SaveAssets();
					Debug.Log("[AbandonedFactorySetup] Registered 'Abandoned Factory (FPS)' in MapSettings.asset!");
				}
			}

			Debug.Log($"[AbandonedFactorySetup] Setup complete! {scenePath} is ready for multiplayer FPS.");
		}

		public static void FixSceneColliders(UnityEngine.SceneManagement.Scene targetScene)
		{
			int defaultLayer = LayerMask.NameToLayer("Default");
			int interactionLayer = LayerMask.NameToLayer("Interaction");

			// 1. Assign meshes & remove convex distortion on all MeshColliders
			var allMeshColliders = GameObject.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			int meshAssignedCount = 0;
			int convexDisabledCount = 0;

			foreach (var mc in allMeshColliders)
			{
				if (mc.convex)
				{
					mc.convex = false;
					convexDisabledCount++;
				}

				if (mc.sharedMesh == null)
				{
					var mf = mc.GetComponent<MeshFilter>() ?? mc.GetComponentInChildren<MeshFilter>() ?? mc.GetComponentInParent<MeshFilter>();
					if (mf != null && mf.sharedMesh != null)
					{
						mc.sharedMesh = mf.sharedMesh;
						meshAssignedCount++;
					}
					else
					{
						string goName = mc.gameObject.name;
						int lodIdx = goName.IndexOf("_LOD");
						string baseMeshName = lodIdx > 0 ? goName.Substring(0, lodIdx) : goName;
						string[] guids = AssetDatabase.FindAssets(baseMeshName + " t:Mesh");
						if (guids.Length > 0)
						{
							string path = AssetDatabase.GUIDToAssetPath(guids[0]);
							var assets = AssetDatabase.LoadAllAssetsAtPath(path);
							foreach (var a in assets)
							{
								if (a is UnityEngine.Mesh m && m.name == goName)
								{
									mc.sharedMesh = m;
									if (mf != null && mf.sharedMesh == null) mf.sharedMesh = m;
									meshAssignedCount++;
									break;
								}
							}
						}
					}
				}

				if (mc.gameObject.layer != interactionLayer && mc.gameObject.layer != defaultLayer && !mc.name.Contains("Player"))
				{
					mc.gameObject.layer = defaultLayer;
				}
			}
			Debug.Log($"[AbandonedFactorySetup] Assigned meshes to {meshAssignedCount} MeshColliders, disabled convex on {convexDisabledCount} colliders.");

			// 2. Add missing MeshColliders for MetalSupports and Trails
			string[] missingPrefabNames = new string[] {
				"P_en_MetalSupport_01_04", "P_en_MetalSupport_01_05", "P_en_MetalSupport_01_06",
				"P_en_Trail_01_01", "P_en_Trail_01_02"
			};

			int addedColliders = 0;
			foreach (var prefName in missingPrefabNames)
			{
				var allMatching = GameObject.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
				foreach (var t in allMatching)
				{
					if (t.name.StartsWith(prefName))
					{
						var cols = t.GetComponentsInChildren<Collider>(true);
						if (cols.Length == 0)
						{
							var mfs = t.GetComponentsInChildren<MeshFilter>(true);
							MeshFilter targetMf = null;
							foreach (var mf in mfs)
							{
								if (mf.gameObject.name.Contains("LOD0") || targetMf == null)
								{
									targetMf = mf;
									if (mf.gameObject.name.Contains("LOD0")) break;
								}
							}

							if (targetMf != null && targetMf.sharedMesh != null)
							{
								var mc = targetMf.gameObject.AddComponent<MeshCollider>();
								mc.convex = false;
								mc.sharedMesh = targetMf.sharedMesh;
								targetMf.gameObject.layer = defaultLayer;
								addedColliders++;
							}
						}
					}
				}
			}
			Debug.Log($"[AbandonedFactorySetup] Added {addedColliders} missing MeshColliders to MetalSupports & Trails.");

			// 3. Ensure Perimeter Boundaries
			var existingPerimeter = GameObject.Find("PerimeterBoundaries");
			if (existingPerimeter != null)
			{
				UnityEngine.Object.DestroyImmediate(existingPerimeter);
			}

			var perimeterRoot = new GameObject("PerimeterBoundaries");
			perimeterRoot.layer = defaultLayer;
			SceneManager.MoveGameObjectToScene(perimeterRoot, targetScene);

			(string name, Vector3 center, Vector3 size)[] barriers = new (string, Vector3, Vector3)[] {
				("Boundary_North", new Vector3(76.33f, 15f, 68f), new Vector3(280f, 40f, 4f)),
				("Boundary_South", new Vector3(76.33f, 15f, -93f), new Vector3(280f, 40f, 4f)),
				("Boundary_West", new Vector3(-55f, 15f, -12f), new Vector3(4f, 40f, 175f)),
				("Boundary_East", new Vector3(208f, 15f, -12f), new Vector3(4f, 40f, 175f)),
				("Boundary_KillFloor", new Vector3(76.33f, -8f, -12f), new Vector3(320f, 4f, 220f))
			};

			foreach (var b in barriers)
			{
				var bGo = new GameObject(b.name);
				bGo.transform.SetParent(perimeterRoot.transform);
				bGo.transform.position = b.center;
				bGo.layer = defaultLayer;
				var box = bGo.AddComponent<BoxCollider>();
				box.size = b.size;
				box.isTrigger = false;
			}
			Debug.Log("[AbandonedFactorySetup] Created PerimeterBoundaries (5 protective barrier BoxColliders).");

			// 4. Seal Rooftop Gaps and Add Rooftop Safety Boundaries
			FixRoofGaps(targetScene);
		}

		private static void FixRoofGaps(UnityEngine.SceneManagement.Scene targetScene)
		{
			string prefabPath = targetScene.path.Contains("URP")
				? "Assets/ScansFactory/AbandonedFactory_URP/Prefabs/FactoryChunks/P_en_Roof_01_06.prefab"
				: "Assets/ScansFactory/AbandonedFactory_BuiltIn/Prefabs/FactoryChunks/P_en_Roof_01_06.prefab";

			var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			if (prefab == null) return;

			Transform roofsParent = GameObject.Find("Roofs")?.transform;
			GameObject fixGroup = GameObject.Find("RoofGapFixes");
			if (fixGroup != null) UnityEngine.Object.DestroyImmediate(fixGroup);

			fixGroup = new GameObject("RoofGapFixes");
			if (roofsParent != null) fixGroup.transform.SetParent(roofsParent, false);

			float[] xCoords = new float[] { 17.70f, 21.30f, 24.90f, 28.50f, 32.10f };
			for (int i = 0; i < xCoords.Length; i++)
			{
				GameObject roofPiece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fixGroup.transform);
				roofPiece.name = string.Format("Fixed_Roof_01_06_{0}", i);
				roofPiece.transform.position = new Vector3(xCoords[i], 4.53f, -37.14f);
				roofPiece.transform.eulerAngles = new Vector3(0f, 90f, 0f);

				var mf = roofPiece.GetComponentInChildren<MeshFilter>();
				var mc = roofPiece.GetComponentInChildren<MeshCollider>();
				if (mc != null && mf != null && mf.sharedMesh != null)
				{
					mc.sharedMesh = mf.sharedMesh;
					mc.convex = false;
				}
			}

			// Add Fall/Void Blockers along Roof Perimeters
			GameObject blockers = GameObject.Find("RoofSafetyBlockers");
			if (blockers != null) UnityEngine.Object.DestroyImmediate(blockers);
			blockers = new GameObject("RoofSafetyBlockers");
			if (roofsParent != null) blockers.transform.SetParent(roofsParent, false);

			var b1 = blockers.AddComponent<BoxCollider>();
			b1.center = new Vector3(26.5f, 6.0f, -41.2f);
			b1.size = new Vector3(20f, 4.0f, 0.5f);

			var b2 = blockers.AddComponent<BoxCollider>();
			b2.center = new Vector3(35.5f, 6.0f, -37.5f);
			b2.size = new Vector3(0.5f, 4.0f, 8f);

			var b3 = blockers.AddComponent<BoxCollider>();
			b3.center = new Vector3(17.5f, 6.0f, -39.0f);
			b3.size = new Vector3(0.5f, 4.0f, 4f);

			Debug.Log("[AbandonedFactorySetup] Sealed rooftop gap with 5 modular roof slabs and added safety perimeter blockers.");
		}
	}
}
