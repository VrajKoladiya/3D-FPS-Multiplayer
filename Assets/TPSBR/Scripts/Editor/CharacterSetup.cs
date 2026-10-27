using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TPSBR;
using Fusion;

namespace TPSBR.Editor
{
	[InitializeOnLoad]
	public static class CharacterSetup
	{
		private const string VANGUARD_SETUP_FLAG = "TPSBR_NewCharacters_Setup_Done_v4";

		static CharacterSetup()
		{
			if (EditorPrefs.GetBool(VANGUARD_SETUP_FLAG, false) == false)
			{
				EditorApplication.update += TryRunSetup;
			}
		}

		private static void TryRunSetup()
		{
			if (EditorApplication.isCompiling || EditorApplication.isUpdating)
			{
				return;
			}

			EditorApplication.update -= TryRunSetup;

			if (EditorPrefs.GetBool(VANGUARD_SETUP_FLAG, false) == false)
			{
				EditorPrefs.SetBool(VANGUARD_SETUP_FLAG, true);
				ExecuteSetup();
			}
		}

		[MenuItem("TPSBR/Setup New Characters (Vanguard & Specter)", false, 102)]
		public static void RunSetupManual()
		{
			ExecuteSetup();
		}

		public static void ExecuteSetup()
		{
			Debug.Log("[CharacterSetup] Starting New Characters Setup (Vanguard & Specter)...");

			try
			{
				// Step 1: Create Model Prefabs
				string genericPath = "Assets/3rdParty/Maksim Bugrimov/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_Generic.prefab";
				GameObject genericPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(genericPath);
				if (genericPrefab == null)
				{
					Debug.LogError($"[CharacterSetup] Generic prefab not found at {genericPath}");
					return;
				}

				string vanguardModelPath = "Assets/3rdParty/Maksim Bugrimov/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_Vanguard.prefab";
				string specterModelPath = "Assets/3rdParty/Maksim Bugrimov/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_Specter.prefab";

				CreateVanguardModelPrefab(genericPrefab, vanguardModelPath);
				CreateSpecterModelPrefab(genericPrefab, specterModelPath);

				// Step 2: Create Menu Prefabs
				string menuVanguardPath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuVanguard.prefab";
				string menuSpecterPath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuSpecter.prefab";

				CreateMenuPrefab("MenuVanguard", vanguardModelPath, menuVanguardPath);
				CreateMenuPrefab("MenuSpecter", specterModelPath, menuSpecterPath);

				// Step 3: Create Gameplay Prefabs
				string vanguardGameplayPath = "Assets/TPSBR/Prefabs/Agents/Vanguard.prefab";
				string specterGameplayPath = "Assets/TPSBR/Prefabs/Agents/Specter.prefab";

				CreateVanguardGameplayPrefab(genericPrefab, vanguardGameplayPath);
				CreateSpecterGameplayPrefab(genericPrefab, specterGameplayPath);

				// Step 4: Render & Save Agent Icons
				string vanguardIconPath = "Assets/TPSBR/UI/AgentIcons/VanguardIcon.png";
				string specterIconPath = "Assets/TPSBR/UI/AgentIcons/SpecterIcon.png";

				RenderAgentIcon(vanguardModelPath, vanguardIconPath);
				RenderAgentIcon(specterModelPath, specterIconPath);

				// Step 5: Fix Agent Selection UI Layout to 2x2 Grid
				FixAgentSelectionUILayout();

				// Step 6: Register New Characters in AgentSettings
				RegisterAgentsInSettings(vanguardGameplayPath, menuVanguardPath, vanguardIconPath, specterGameplayPath, menuSpecterPath, specterIconPath);

				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();

				Debug.Log("[CharacterSetup] Successfully created and registered Vanguard & Specter characters!");
			}
			catch (Exception ex)
			{
				Debug.LogError($"[CharacterSetup] Exception during setup: {ex}");
			}
		}

		private static void CreateVanguardModelPrefab(GameObject genericPrefab, string savePath)
		{
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(genericPrefab);
			instance.name = "Sci_Fi_Character_08_Vanguard";

			SetChildActive(instance, "Sci_Fi_Character_08_Head_01", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Hat_02", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_04", false);

			SetChildActive(instance, "Sci_Fi_Character_08_Head_02", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Head_02_Details", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Hat_01", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Body", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Bags_Belts", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_01", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_02", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_03", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Shoes_Details_01", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Shoes_Details_02", true);

			var anim = instance.GetComponent<Animator>();
			RuntimeAnimatorController menuController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/TPSBR/Animations/Agents/MenuAgentController.controller");
			if (anim != null && menuController != null)
			{
				anim.runtimeAnimatorController = menuController;
			}
			SetLayerRecursively(instance, 8);

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			GameObject.DestroyImmediate(instance);
			Debug.Log($"[CharacterSetup] Created model prefab: {savePath}");
		}

		private static void CreateSpecterModelPrefab(GameObject genericPrefab, string savePath)
		{
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(genericPrefab);
			instance.name = "Sci_Fi_Character_08_Specter";

			SetChildActive(instance, "Sci_Fi_Character_08_Head_02", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Head_02_Details", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Hat_01", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Hat_02", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_01", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_02", false);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_03", false);

			SetChildActive(instance, "Sci_Fi_Character_08_Head_01", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Body", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Bags_Belts", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Bag_04", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Shoes_Details_01", true);
			SetChildActive(instance, "Sci_Fi_Character_08_Shoes_Details_02", true);

			var anim = instance.GetComponent<Animator>();
			RuntimeAnimatorController menuController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/TPSBR/Animations/Agents/MenuAgentController.controller");
			if (anim != null && menuController != null)
			{
				anim.runtimeAnimatorController = menuController;
			}
			SetLayerRecursively(instance, 8);

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			GameObject.DestroyImmediate(instance);
			Debug.Log($"[CharacterSetup] Created model prefab: {savePath}");
		}

		private static void CreateMenuPrefab(string rootName, string modelPrefabPath, string savePath)
		{
			string menuBasePrefabPath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuAgentBase.prefab";
			GameObject menuBasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(menuBasePrefabPath);
			if (menuBasePrefab == null)
			{
				Debug.LogError($"[CharacterSetup] MenuAgentBase not found at {menuBasePrefabPath}");
				return;
			}

			RuntimeAnimatorController menuController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/TPSBR/Animations/Agents/MenuAgentController.controller");

			GameObject menuRoot = (GameObject)PrefabUtility.InstantiatePrefab(menuBasePrefab);
			menuRoot.name = rootName;

			GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPrefabPath);
			GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, menuRoot.transform);
			modelInstance.transform.localPosition = Vector3.zero;
			modelInstance.transform.localRotation = Quaternion.identity;
			modelInstance.transform.localScale = Vector3.one;

			var animator = modelInstance.GetComponent<Animator>();
			if (animator != null && menuController != null)
			{
				animator.runtimeAnimatorController = menuController;
			}

			SetLayerRecursively(menuRoot, 8); // Layer 8 is Player

			PrefabUtility.SaveAsPrefabAsset(menuRoot, savePath);
			GameObject.DestroyImmediate(menuRoot);
			Debug.Log($"[CharacterSetup] Created menu prefab: {savePath}");
		}

		private static void CreateVanguardGameplayPrefab(GameObject genericPrefab, string savePath)
		{
			string marinePath = "Assets/TPSBR/Prefabs/Agents/Marine.prefab";
			GameObject marinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(marinePath);

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(marinePrefab);
			instance.name = "Vanguard";

			Transform modelRoot = instance.transform.Find("VisualsRoot/Sci_Fi_Character_08_05");
			if (modelRoot != null)
			{
				SetChildActive(modelRoot.gameObject, "Sci_Fi_Character_08_Hat_02", false);

				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Hat_01", modelRoot.gameObject);
				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Bags_Belts", modelRoot.gameObject);
				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Bag_01", modelRoot.gameObject);
				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Bag_02", modelRoot.gameObject);
				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Bag_03", modelRoot.gameObject);
			}

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			GameObject.DestroyImmediate(instance);

			var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(savePath);
			AssetDatabase.SetLabels(prefabAsset, new string[] { "FusionPrefab" });
			Debug.Log($"[CharacterSetup] Created gameplay prefab: {savePath}");
		}

		private static void CreateSpecterGameplayPrefab(GameObject genericPrefab, string savePath)
		{
			string soldierPath = "Assets/TPSBR/Prefabs/Agents/Soldier.prefab";
			GameObject soldierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(soldierPath);

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(soldierPrefab);
			instance.name = "Specter";

			Transform modelRoot = instance.transform.Find("VisualsRoot/Sci_Fi_Character_08_03");
			if (modelRoot != null)
			{
				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Bags_Belts", modelRoot.gameObject);
				CopyMeshPart(genericPrefab, "Sci_Fi_Character_08_Bag_04", modelRoot.gameObject);
			}

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			GameObject.DestroyImmediate(instance);

			var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(savePath);
			AssetDatabase.SetLabels(prefabAsset, new string[] { "FusionPrefab" });
			Debug.Log($"[CharacterSetup] Created gameplay prefab: {savePath}");
		}

		private static void CopyMeshPart(GameObject sourceGeneric, string partName, GameObject targetRoot)
		{
			Transform sourcePart = null;
			foreach (var t in sourceGeneric.GetComponentsInChildren<Transform>(true))
			{
				if (t.name == partName)
				{
					sourcePart = t;
					break;
				}
			}

			if (sourcePart == null) return;

			var sourceSMR = sourcePart.GetComponent<SkinnedMeshRenderer>();
			if (sourceSMR == null) return;

			GameObject newPartObj = new GameObject(partName);
			newPartObj.transform.SetParent(targetRoot.transform, false);
			newPartObj.layer = targetRoot.layer;

			var targetSMR = newPartObj.AddComponent<SkinnedMeshRenderer>();
			targetSMR.sharedMesh = sourceSMR.sharedMesh;
			targetSMR.sharedMaterials = sourceSMR.sharedMaterials;
			targetSMR.rootBone = targetRoot.transform;

			var targetBones = targetRoot.GetComponentsInChildren<Transform>(true);
			var boneDict = new Dictionary<string, Transform>();
			foreach (var b in targetBones)
			{
				if (!boneDict.ContainsKey(b.name))
					boneDict[b.name] = b;
			}

			var newBones = new Transform[sourceSMR.bones.Length];
			for (int i = 0; i < sourceSMR.bones.Length; i++)
			{
				var srcBone = sourceSMR.bones[i];
				if (srcBone != null && boneDict.TryGetValue(srcBone.name, out var matchingBone))
				{
					newBones[i] = matchingBone;
				}
				else
				{
					newBones[i] = targetRoot.transform;
				}
			}
			targetSMR.bones = newBones;

			if (sourceSMR.rootBone != null && boneDict.TryGetValue(sourceSMR.rootBone.name, out var newRootBone))
			{
				targetSMR.rootBone = newRootBone;
			}
		}

		private static void RenderAgentIcon(string modelPrefabPath, string outputPath)
		{
			GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPrefabPath);
			if (modelPrefab == null)
			{
				Debug.LogError($"[CharacterSetup] Cannot load model prefab to render icon: {modelPrefabPath}");
				return;
			}

			GameObject camObj = new GameObject("IconRenderCam");
			Camera cam = camObj.AddComponent<Camera>();
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = new Color(0, 0, 0, 0);
			cam.orthographic = false;
			cam.fieldOfView = 28f;
			cam.nearClipPlane = 0.01f;
			cam.farClipPlane = 10f;
			cam.transform.position = new Vector3(0.04f, 1.55f, 1.25f);
			cam.transform.LookAt(new Vector3(0f, 1.45f, 0f));

			GameObject lightObj1 = new GameObject("KeyLight");
			Light keyLight = lightObj1.AddComponent<Light>();
			keyLight.type = LightType.Directional;
			keyLight.color = new Color(0.95f, 0.95f, 1.0f);
			keyLight.intensity = 1.3f;
			lightObj1.transform.rotation = Quaternion.Euler(20f, 30f, 0f);

			GameObject lightObj2 = new GameObject("FillLight");
			Light fillLight = lightObj2.AddComponent<Light>();
			fillLight.type = LightType.Directional;
			fillLight.color = new Color(0.2f, 0.6f, 0.9f);
			fillLight.intensity = 0.8f;
			lightObj2.transform.rotation = Quaternion.Euler(-20f, -60f, 0f);

			GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
			modelInstance.transform.position = Vector3.zero;
			modelInstance.transform.rotation = Quaternion.Euler(0, 195f, 0);

			RenderTexture rt = new RenderTexture(1080, 1080, 24, RenderTextureFormat.ARGB32);
			cam.targetTexture = rt;
			cam.Render();

			RenderTexture.active = rt;
			Texture2D tex = new Texture2D(1080, 1080, TextureFormat.RGBA32, false);
			tex.ReadPixels(new Rect(0, 0, 1080, 1080), 0, 0);
			tex.Apply();

			byte[] bytes = tex.EncodeToPNG();
			File.WriteAllBytes(outputPath, bytes);

			RenderTexture.active = null;
			cam.targetTexture = null;
			rt.Release();

			GameObject.DestroyImmediate(tex);
			GameObject.DestroyImmediate(modelInstance);
			GameObject.DestroyImmediate(camObj);
			GameObject.DestroyImmediate(lightObj1);
			GameObject.DestroyImmediate(lightObj2);

			AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);

			TextureImporter importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
			if (importer != null)
			{
				importer.textureType = TextureImporterType.Sprite;
				importer.spriteImportMode = SpriteImportMode.Single;
				importer.alphaIsTransparency = true;
				importer.mipmapEnabled = false;
				importer.maxTextureSize = 1024;
				importer.SaveAndReimport();
			}

			Debug.Log($"[CharacterSetup] Rendered agent icon: {outputPath}");
		}

		public static void FixAgentSelectionUILayout()
		{
			string viewPrefabPath = "Assets/TPSBR/UI/Prefabs/MenuViews/UIAgentSelectionView.prefab";
			GameObject viewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(viewPrefabPath);
			if (viewPrefab == null)
			{
				Debug.LogError($"[CharacterSetup] View prefab not found at {viewPrefabPath}");
				return;
			}

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(viewPrefab);
			Transform agentListTf = instance.transform.Find("RightPanel/AgentList");
			if (agentListTf != null)
			{
				var hlg = agentListTf.GetComponent<HorizontalLayoutGroup>();
				if (hlg != null)
				{
					UnityEngine.Object.DestroyImmediate(hlg, true);
				}

				var glg = agentListTf.GetComponent<GridLayoutGroup>();
				if (glg == null)
				{
					glg = agentListTf.gameObject.AddComponent<GridLayoutGroup>();
				}

				glg.cellSize = new Vector2(100, 100);
				glg.spacing = new Vector2(15, 15);
				glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
				glg.startAxis = GridLayoutGroup.Axis.Horizontal;
				glg.childAlignment = TextAnchor.UpperLeft;
				glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				glg.constraintCount = 2;

				RectTransform rt = agentListTf.GetComponent<RectTransform>();
				if (rt != null)
				{
					rt.anchorMin = new Vector2(0, 1);
					rt.anchorMax = new Vector2(0, 1);
					rt.pivot = new Vector2(0, 1);
					rt.anchoredPosition = new Vector2(50, -40);
					rt.sizeDelta = new Vector2(230, 220);
				}

				Debug.Log("[CharacterSetup] Updated UIAgentSelectionView AgentList to 2x2 GridLayoutGroup (230x220)!");
			}

			PrefabUtility.SaveAsPrefabAsset(instance, viewPrefabPath);
			GameObject.DestroyImmediate(instance);
		}

		private static void RegisterAgentsInSettings(
			string vanguardGameplayPath, string menuVanguardPath, string vanguardIconPath,
			string specterGameplayPath, string menuSpecterPath, string specterIconPath)
		{
			string settingsPath = "Assets/TPSBR/Resources/Settings/AgentSettings.asset";
			AgentSettings agentSettings = AssetDatabase.LoadAssetAtPath<AgentSettings>(settingsPath);
			if (agentSettings == null)
			{
				Debug.LogError($"[CharacterSetup] AgentSettings not found at {settingsPath}");
				return;
			}

			SerializedObject so = new SerializedObject(agentSettings);
			SerializedProperty agentsProp = so.FindProperty("_agents");

			SetupAgentProperty(agentsProp, "Agent.Vanguard", "Vanguard",
				"Commander of the Frontline Tactical Strike Unit. Heavily armored in state-of-the-art ballistic composite plates and equipped with tactical recon optics, Vanguard excels in breaching enemy fortifications and holding the line under relentless fire.",
				vanguardIconPath, menuVanguardPath, vanguardGameplayPath);

			SetupAgentProperty(agentsProp, "Agent.Specter", "Specter",
				"An enigmatic black-ops cyber operative specialized in long-range elimination and silent reconnaissance. Integrated with full-spectrum synthetic neuro-implants, Specter moves like a phantom across the combat zone.",
				specterIconPath, menuSpecterPath, specterGameplayPath);

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(agentSettings);
			AssetDatabase.SaveAssets();
			Debug.Log("[CharacterSetup] Successfully registered all agents in AgentSettings!");
		}

		private static void SetupAgentProperty(SerializedProperty agentsProp, string id, string displayName, string description, string iconPath, string menuPrefabPath, string gameplayPrefabPath)
		{
			SerializedProperty targetElem = null;
			for (int i = 0; i < agentsProp.arraySize; i++)
			{
				var elem = agentsProp.GetArrayElementAtIndex(i);
				var idProp = elem.FindPropertyRelative("_id");
				if (idProp != null && idProp.stringValue == id)
				{
					targetElem = elem;
					break;
				}
			}

			if (targetElem == null)
			{
				int idx = agentsProp.arraySize;
				agentsProp.InsertArrayElementAtIndex(idx);
				targetElem = agentsProp.GetArrayElementAtIndex(idx);
			}

			targetElem.FindPropertyRelative("_id").stringValue = id;
			targetElem.FindPropertyRelative("_displayName").stringValue = displayName;
			targetElem.FindPropertyRelative("_description").stringValue = description;

			var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
			targetElem.FindPropertyRelative("_icon").objectReferenceValue = iconSprite;

			var menuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(menuPrefabPath);
			targetElem.FindPropertyRelative("_menuAgentPrefab").objectReferenceValue = menuPrefab;

			string guid = AssetDatabase.AssetPathToGUID(gameplayPrefabPath);
			var rawGuidProp = targetElem.FindPropertyRelative("_agentPrefab")?.FindPropertyRelative("RawGuidValue");
			if (rawGuidProp != null)
			{
				rawGuidProp.stringValue = guid;
			}

			Debug.Log($"[CharacterSetup] Set up agent {id}: icon={iconSprite != null}, menuPrefab={menuPrefab != null}, gameplayGuid={guid}");
		}

		private static void SetChildActive(GameObject root, string childName, bool active)
		{
			var transforms = root.GetComponentsInChildren<Transform>(true);
			foreach (var t in transforms)
			{
				if (t.name == childName)
				{
					t.gameObject.SetActive(active);
					return;
				}
			}
		}

		private static void SetLayerRecursively(GameObject obj, int layer)
		{
			obj.layer = layer;
			foreach (Transform child in obj.transform)
			{
				SetLayerRecursively(child.gameObject, layer);
			}
		}
	}
}
