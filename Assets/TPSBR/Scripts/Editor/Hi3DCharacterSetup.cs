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
	public static class Hi3DCharacterSetup
	{
		private const string SETUP_FLAG = "TPSBR_Hi3DCharacter_Setup_Done_v1";

		static Hi3DCharacterSetup()
		{
			if (EditorPrefs.GetBool(SETUP_FLAG, false) == false)
			{
				EditorApplication.update += TryRunSetup;
			}
		}

		private static void TryRunSetup()
		{
			if (EditorApplication.isCompiling || EditorApplication.isUpdating)
				return;

			EditorApplication.update -= TryRunSetup;

			if (EditorPrefs.GetBool(SETUP_FLAG, false) == false)
			{
				EditorPrefs.SetBool(SETUP_FLAG, true);
				ExecuteSetup();
			}
		}

		[MenuItem("TPSBR/Setup Hi-3D Character", false, 105)]
		public static void RunSetupManual()
		{
			ExecuteSetup();
		}

		public static void ExecuteSetup()
		{
			Debug.Log("[Hi3DCharacterSetup] Starting Hi-3D Character Setup...");

			try
			{
				string genericPath = "Assets/3rdParty/Maksim Bugrimov/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_Generic.prefab";
				GameObject genericPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(genericPath);
				if (genericPrefab == null)
				{
					Debug.LogError($"[Hi3DCharacterSetup] Generic prefab not found at {genericPath}");
					return;
				}

				string fbxPath = "Assets/NewCharacters/Hi3DCharacter/Models/Hi3D_Character.fbx";
				GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
				if (fbx == null)
				{
					Debug.LogError($"[Hi3DCharacterSetup] FBX not found at {fbxPath}");
					return;
				}

				// 1. Ensure ModelImporter settings
				ConfigureModelImporter(fbxPath);

				// 2. Create Material
				string matPath = "Assets/NewCharacters/Hi3DCharacter/Materials/M_Hi3DCharacter.mat";
				CreateURPMaterial(matPath);

				// 3. Create Mesh Asset with Recalculated Bindposes
				string meshDir = "Assets/NewCharacters/Hi3DCharacter/Meshes";
				if (!Directory.Exists(meshDir)) Directory.CreateDirectory(meshDir);
				string meshAssetPath = meshDir + "/Hi3D_Character_Mesh.asset";
				CreateMeshAsset(fbx, genericPrefab, meshAssetPath);

				// 4. Create Model Prefab
				string modelPrefabPath = "Assets/NewCharacters/Hi3DCharacter/Hi3DCharacter_Model.prefab";
				CreateModelPrefab(genericPrefab, fbx, meshAssetPath, matPath, modelPrefabPath);

				// 5. Create Menu Prefab
				string menuSavePath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuHi3DCharacter.prefab";
				CreateMenuPrefab("MenuHi3DCharacter", modelPrefabPath, menuSavePath);

				// 6. Create Gameplay Prefab
				string gameplaySavePath = "Assets/TPSBR/Prefabs/Agents/Hi3DCharacter.prefab";
				CreateGameplayPrefab(gameplaySavePath, fbx, meshAssetPath, matPath);

				// 7. Render Icon
				string iconPath = "Assets/TPSBR/UI/AgentIcons/Hi3DCharacterIcon.png";
				RenderAgentIcon(modelPrefabPath, iconPath);

				// 8. Fix UI Layout
				FixAgentSelectionUILayout();

				// 9. Register in AgentSettings
				RegisterAgentInSettings(gameplaySavePath, menuSavePath, iconPath);

				// 10. Rebuild Fusion Prefab Table
				Fusion.Editor.NetworkProjectConfigUtilities.RebuildPrefabTable();

				AssetDatabase.SaveAssets();
				Debug.Log("[Hi3DCharacterSetup] Successfully created and registered Hi-3D Character!");
			}
			catch (Exception ex)
			{
				Debug.LogError($"[Hi3DCharacterSetup] Exception during setup: {ex}");
			}
		}

		private static void ConfigureModelImporter(string fbxPath)
		{
			ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
			if (importer == null) return;

			bool changed = false;
			if (importer.animationType != ModelImporterAnimationType.Generic)
			{
				importer.animationType = ModelImporterAnimationType.Generic;
				changed = true;
			}

			if (Mathf.Abs(importer.globalScale - 24.5f) > 0.01f)
			{
				importer.globalScale = 24.5f;
				changed = true;
			}

			if (changed)
			{
				AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceUpdate);
			}
		}

		private static void CreateURPMaterial(string matPath)
		{
			Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
			if (urpLit == null) urpLit = Shader.Find("Standard");

			Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
			if (mat == null)
			{
				mat = new Material(urpLit);
				AssetDatabase.CreateAsset(mat, matPath);
			}
			else
			{
				mat.shader = urpLit;
			}

			string albedoPath = "Assets/NewCharacters/Hi3DCharacter/Textures/diffuse_0.jpg";
			Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
			if (albedo != null)
			{
				mat.SetTexture("_BaseMap", albedo);
				mat.SetTexture("_MainTex", albedo);
			}

			mat.SetColor("_BaseColor", Color.white);
			mat.SetColor("_Color", Color.white);
			mat.SetFloat("_Metallic", 0.0f);
			mat.SetFloat("_Smoothness", 0.3f);
			mat.SetTexture("_MetallicSpecGlossMap", null);
			mat.DisableKeyword("_METALLICSPECGLOSSMAP");

			EditorUtility.SetDirty(mat);
		}

		private static Dictionary<string, string> s_BoneMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{"bone_0", "pelvis"},
			{"bone_1", "spine_01"},
			{"bone_2", "spine_02"},
			{"bone_3", "spine_03"},
			{"bone_4", "neck_01"},
			{"bone_5", "head"},
			{"bone_6", "clavicle_l"},
			{"bone_7", "upperarm_l"},
			{"bone_8", "lowerarm_l"},
			{"bone_9", "hand_l"},
			{"bone_10", "thumb_01_l"},
			{"bone_11", "thumb_02_l"},
			{"bone_12", "thumb_03_l"},
			{"bone_13", "index_01_l"},
			{"bone_14", "index_02_l"},
			{"bone_15", "index_03_l"},
			{"bone_16", "middle_01_l"},
			{"bone_17", "middle_02_l"},
			{"bone_18", "middle_03_l"},
			{"bone_19", "ring_01_l"},
			{"bone_20", "ring_02_l"},
			{"bone_21", "ring_03_l"},
			{"bone_22", "pinky_01_l"},
			{"bone_23", "pinky_02_l"},
			{"bone_24", "pinky_03_l"},
			{"bone_25", "clavicle_r"},
			{"bone_26", "upperarm_r"},
			{"bone_27", "lowerarm_r"},
			{"bone_28", "hand_r"},
			{"bone_29", "thumb_01_r"},
			{"bone_30", "thumb_02_r"},
			{"bone_31", "thumb_03_r"},
			{"bone_32", "index_01_r"},
			{"bone_33", "index_02_r"},
			{"bone_34", "index_03_r"},
			{"bone_35", "middle_01_r"},
			{"bone_36", "middle_02_r"},
			{"bone_37", "middle_03_r"},
			{"bone_38", "ring_01_r"},
			{"bone_39", "ring_02_r"},
			{"bone_40", "ring_03_r"},
			{"bone_41", "pinky_01_r"},
			{"bone_42", "pinky_02_r"},
			{"bone_43", "pinky_03_r"},
			{"bone_44", "thigh_l"},
			{"bone_45", "calf_l"},
			{"bone_46", "foot_l"},
			{"bone_47", "ball_l"},
			{"bone_48", "thigh_r"},
			{"bone_49", "calf_r"},
			{"bone_50", "foot_r"},
			{"bone_51", "ball_r"}
		};

		private static void CreateMeshAsset(GameObject fbx, GameObject genericPrefab, string savePath)
		{
			var srcSMR = fbx.GetComponentInChildren<SkinnedMeshRenderer>(true);
			if (srcSMR == null) return;

			GameObject skelInst = UnityEngine.Object.Instantiate(genericPrefab);
			skelInst.transform.position = Vector3.zero;
			skelInst.transform.rotation = Quaternion.identity;

			var targetBones = skelInst.GetComponentsInChildren<Transform>(true);
			var targetDict = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
			foreach (var b in targetBones) targetDict[b.name] = b;

			UnityEngine.Mesh meshAsset = UnityEngine.Object.Instantiate(srcSMR.sharedMesh);
			meshAsset.name = "Hi3D_Character_Mesh";

			float scale = 1.087f;
			Vector3 offset = new Vector3(0.003f, 0.936f, 0.019f);

			Vector3[] v = meshAsset.vertices;
			for (int i = 0; i < v.Length; i++)
			{
				v[i] = v[i] * scale + offset;
			}
			meshAsset.vertices = v;
			meshAsset.RecalculateBounds();

			Matrix4x4[] newBindPoses = new Matrix4x4[srcSMR.bones.Length];
			for (int i = 0; i < srcSMR.bones.Length; i++)
			{
				string origName = srcSMR.bones[i] != null ? srcSMR.bones[i].name : "";
				Transform foundBone = null;
				if (s_BoneMap.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out foundBone))
				{
				}
				else
				{
					foundBone = targetDict["pelvis"];
				}
				newBindPoses[i] = foundBone.worldToLocalMatrix * skelInst.transform.localToWorldMatrix;
			}

			meshAsset.bindposes = newBindPoses;

			AssetDatabase.CreateAsset(meshAsset, savePath);
			UnityEngine.Object.DestroyImmediate(skelInst);
		}

		private static void CreateModelPrefab(GameObject genericPrefab, GameObject fbx, string meshPath, string matPath, string savePath)
		{
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(genericPrefab);
			instance.name = "Hi3DCharacter_Model";

			var oldSMRs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			foreach (var smr in oldSMRs)
			{
				UnityEngine.Object.DestroyImmediate(smr.gameObject);
			}

			UnityEngine.Mesh customMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
			Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
			var srcSMR = fbx.GetComponentInChildren<SkinnedMeshRenderer>(true);

			var targetBones = instance.GetComponentsInChildren<Transform>(true);
			var targetDict = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
			foreach (var b in targetBones) targetDict[b.name] = b;

			GameObject meshObj = new GameObject("Hi3DCharacter_Mesh");
			meshObj.transform.SetParent(instance.transform, false);
			meshObj.layer = 8; // Player layer

			var newSMR = meshObj.AddComponent<SkinnedMeshRenderer>();
			newSMR.sharedMesh = customMesh;
			newSMR.sharedMaterial = mat;

			Transform[] newBones = new Transform[srcSMR.bones.Length];
			for (int i = 0; i < srcSMR.bones.Length; i++)
			{
				string origName = srcSMR.bones[i] != null ? srcSMR.bones[i].name : "";
				if (s_BoneMap.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out Transform found))
				{
					newBones[i] = found;
				}
				else
				{
					newBones[i] = targetDict["pelvis"];
				}
			}
			newSMR.bones = newBones;
			newSMR.rootBone = targetDict["pelvis"];

			var anim = instance.GetComponent<Animator>();
			RuntimeAnimatorController menuController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/TPSBR/Animations/Agents/MenuAgentController.controller");
			if (anim != null && menuController != null)
			{
				anim.runtimeAnimatorController = menuController;
			}

			SetLayerRecursively(instance, 8);

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			UnityEngine.Object.DestroyImmediate(instance);
		}

		private static void CreateMenuPrefab(string rootName, string modelPrefabPath, string savePath)
		{
			string menuBasePrefabPath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuAgentBase.prefab";
			GameObject menuBasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(menuBasePrefabPath);
			if (menuBasePrefab == null) return;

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

			SetLayerRecursively(menuRoot, 8);

			PrefabUtility.SaveAsPrefabAsset(menuRoot, savePath);
			UnityEngine.Object.DestroyImmediate(menuRoot);
		}

		private static void CreateGameplayPrefab(string savePath, GameObject fbx, string meshPath, string matPath)
		{
			string marinePath = "Assets/TPSBR/Prefabs/Agents/Marine.prefab";
			GameObject marinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(marinePath);
			if (marinePrefab == null) return;

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(marinePrefab);
			instance.name = "Hi3DCharacter";

			Transform modelRoot = instance.transform.Find("VisualsRoot/Sci_Fi_Character_08_05");
			if (modelRoot != null)
			{
				modelRoot.name = "Hi3DCharacter_Visuals";
				var oldSMRs = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				foreach (var smr in oldSMRs)
				{
					UnityEngine.Object.DestroyImmediate(smr.gameObject);
				}

				UnityEngine.Mesh customMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(meshPath);
				Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
				var srcSMR = fbx.GetComponentInChildren<SkinnedMeshRenderer>(true);

				var targetBones = modelRoot.GetComponentsInChildren<Transform>(true);
				var targetDict = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
				foreach (var b in targetBones) targetDict[b.name] = b;

				GameObject meshObj = new GameObject("Hi3DCharacter_Mesh");
				meshObj.transform.SetParent(modelRoot, false);
				meshObj.layer = 8;

				var newSMR = meshObj.AddComponent<SkinnedMeshRenderer>();
				newSMR.sharedMesh = customMesh;
				newSMR.sharedMaterial = mat;

				Transform[] newBones = new Transform[srcSMR.bones.Length];
				for (int i = 0; i < srcSMR.bones.Length; i++)
				{
					string origName = srcSMR.bones[i] != null ? srcSMR.bones[i].name : "";
					if (s_BoneMap.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out Transform found))
					{
						newBones[i] = found;
					}
					else
					{
						newBones[i] = targetDict["pelvis"];
					}
				}

				newSMR.bones = newBones;
				newSMR.rootBone = targetDict["pelvis"];
			}

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			UnityEngine.Object.DestroyImmediate(instance);

			var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(savePath);
			AssetDatabase.SetLabels(prefabAsset, new string[] { "FusionPrefab" });
		}

		private static void RenderAgentIcon(string modelPrefabPath, string outputPath)
		{
			GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPrefabPath);
			if (modelPrefab == null) return;

			Vector3 origin = new Vector3(0, 300f, 0);

			GameObject camObj = new GameObject("IconRenderCam");
			Camera cam = camObj.AddComponent<Camera>();
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = new Color(0, 0, 0, 0);
			cam.orthographic = false;
			cam.fieldOfView = 24f;
			cam.nearClipPlane = 0.01f;
			cam.farClipPlane = 10f;
			cam.transform.position = origin + new Vector3(0.02f, 1.65f, 1.35f);
			cam.transform.LookAt(origin + new Vector3(0f, 1.55f, 0f));

			GameObject lightObj1 = new GameObject("KeyLight");
			Light keyLight = lightObj1.AddComponent<Light>();
			keyLight.type = LightType.Directional;
			keyLight.color = new Color(1.0f, 0.98f, 0.95f);
			keyLight.intensity = 1.7f;
			lightObj1.transform.rotation = Quaternion.Euler(20f, 200f, 0f);

			GameObject lightObj2 = new GameObject("FillLight");
			Light fillLight = lightObj2.AddComponent<Light>();
			fillLight.type = LightType.Directional;
			fillLight.color = new Color(0.3f, 0.7f, 1.0f);
			fillLight.intensity = 1.3f;
			lightObj2.transform.rotation = Quaternion.Euler(-15f, 30f, 0f);

			GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
			modelInstance.transform.position = origin;
			modelInstance.transform.rotation = Quaternion.Euler(0, 10f, 0);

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

			UnityEngine.Object.DestroyImmediate(tex);
			UnityEngine.Object.DestroyImmediate(modelInstance);
			UnityEngine.Object.DestroyImmediate(camObj);
			UnityEngine.Object.DestroyImmediate(lightObj1);
			UnityEngine.Object.DestroyImmediate(lightObj2);

			AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);

			TextureImporter importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
			if (importer != null)
			{
				importer.textureType = TextureImporterType.Sprite;
				importer.spriteImportMode = SpriteImportMode.Single;
				importer.alphaIsTransparency = true;
				importer.mipmapEnabled = false;
				AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
			}
		}

		public static void FixAgentSelectionUILayout()
		{
			string viewPrefabPath = "Assets/TPSBR/UI/Prefabs/MenuViews/UIAgentSelectionView.prefab";
			GameObject viewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(viewPrefabPath);
			if (viewPrefab == null) return;

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(viewPrefab);
			Transform agentListTf = instance.transform.Find("RightPanel/AgentList");
			if (agentListTf != null)
			{
				var glg = agentListTf.GetComponent<GridLayoutGroup>();
				if (glg == null)
				{
					var hlg = agentListTf.GetComponent<HorizontalLayoutGroup>();
					if (hlg != null) UnityEngine.Object.DestroyImmediate(hlg, true);
					glg = agentListTf.gameObject.AddComponent<GridLayoutGroup>();
				}

				glg.cellSize = new Vector2(95, 95);
				glg.spacing = new Vector2(10, 10);
				glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
				glg.startAxis = GridLayoutGroup.Axis.Horizontal;
				glg.childAlignment = TextAnchor.UpperLeft;
				glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				glg.constraintCount = 3; // 3 columns for 6 characters (3x2 grid)

				RectTransform rt = agentListTf.GetComponent<RectTransform>();
				if (rt != null)
				{
					rt.sizeDelta = new Vector2(320, 230);
				}
			}

			PrefabUtility.SaveAsPrefabAsset(instance, viewPrefabPath);
			UnityEngine.Object.DestroyImmediate(instance);
		}

		private static void RegisterAgentInSettings(string gameplayPrefabPath, string menuPrefabPath, string iconPath)
		{
			string settingsPath = "Assets/TPSBR/Resources/Settings/AgentSettings.asset";
			AgentSettings agentSettings = AssetDatabase.LoadAssetAtPath<AgentSettings>(settingsPath);
			if (agentSettings == null)
			{
				Debug.LogError($"[Hi3DCharacterSetup] AgentSettings not found at {settingsPath}");
				return;
			}

			// If already registered, ensure fields are valid
			foreach (var agent in agentSettings.Agents)
			{
				if (agent != null && agent.ID == "Agent.Hi3D")
				{
					Debug.Log("[Hi3DCharacterSetup] Agent.Hi3D already registered in AgentSettings.");
					return;
				}
			}

			SerializedObject so = new SerializedObject(agentSettings);
			SerializedProperty agentsProp = so.FindProperty("_agents");

			SetupAgentProperty(agentsProp, "Agent.Hi3D", "Hi-3D Striker",
				"Elite cybernetic frontline agent equipped with high-density mesh armor and next-generation tactical combat systems.",
				iconPath, menuPrefabPath, gameplayPrefabPath);

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(agentSettings);
			AssetDatabase.SaveAssets();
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
			var agentPrefabProp = targetElem.FindPropertyRelative("_agentPrefab");
			if (agentPrefabProp != null)
			{
				var guidProp = agentPrefabProp.FindPropertyRelative("RawGuidValue");
				if (guidProp != null && guidProp.propertyType == SerializedPropertyType.String)
				{
					guidProp.stringValue = guid;
				}
			}

			Debug.Log($"[Hi3DCharacterSetup] Set up agent {id}: guid={guid}");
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
