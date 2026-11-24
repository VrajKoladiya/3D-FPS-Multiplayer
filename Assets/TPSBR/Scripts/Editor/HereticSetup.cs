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
	public static class HereticSetup
	{
		private const string SETUP_FLAG = "TPSBR_TheHeretic_Setup_Done_v1";

		static HereticSetup()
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

		[MenuItem("TPSBR/Setup The Heretic Character", false, 103)]
		public static void RunSetupManual()
		{
			ExecuteSetup();
		}

		public static void ExecuteSetup()
		{
			Debug.Log("[HereticSetup] Starting The Heretic (Gawain) Setup...");

			try
			{
				// Step 1: Create URP Materials
				CreateHereticURPMaterials();

				// Step 2: Create Model Prefab
				string genericPath = "Assets/3rdParty/Maksim Bugrimov/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_Generic.prefab";
				GameObject genericPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(genericPath);
				if (genericPrefab == null)
				{
					Debug.LogError($"[HereticSetup] Generic prefab not found at {genericPath}");
					return;
				}

				string hereticModelPath = "Assets/NewCharacters/TheHeretic/TheHeretic_Model.prefab";
				CreateHereticModelPrefab(genericPrefab, hereticModelPath);

				// Step 3: Create Menu Prefab
				string menuHereticPath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuTheHeretic.prefab";
				CreateMenuPrefab("MenuTheHeretic", hereticModelPath, menuHereticPath);

				// Step 4: Create Gameplay Prefab
				string hereticGameplayPath = "Assets/TPSBR/Prefabs/Agents/TheHeretic.prefab";
				CreateHereticGameplayPrefab(genericPrefab, hereticGameplayPath);

				// Step 5: Render & Save Agent Icon
				string hereticIconPath = "Assets/TPSBR/UI/AgentIcons/TheHereticIcon.png";
				RenderAgentIcon(hereticModelPath, hereticIconPath);

				// Step 6: Fix Selection UI Grid to accommodate 5 characters
				FixAgentSelectionUILayout();

				// Step 7: Register Heretic and update Vanguard & Specter in AgentSettings
				RegisterAllAgentsInSettings(hereticGameplayPath, menuHereticPath, hereticIconPath);

				AssetDatabase.SaveAssets();

				Debug.Log("[HereticSetup] Successfully created and registered The Heretic character!");
			}
			catch (Exception ex)
			{
				Debug.LogError($"[HereticSetup] Exception during setup: {ex}");
			}
		}

		private static void CreateHereticURPMaterials()
		{
			string matDir = "Assets/NewCharacters/TheHeretic/Materials/URP";
			if (!Directory.Exists(matDir))
			{
				Directory.CreateDirectory(matDir);
				AssetDatabase.Refresh();
			}

			Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
			if (urpLit == null) urpLit = Shader.Find("Standard");

			string baseMatDir = "Assets/NewCharacters/TheHeretic/Materials/";

			CreateMat(matDir + "/TheHeretic_Shirt.mat", urpLit,
				baseMatDir + "Material_Body/Gawain_Shirt_Albedo_02.jpg",
				baseMatDir + "Material_Body/Gawain_Shirt_Normal_02.jpg", 0.25f);

			CreateMat(matDir + "/TheHeretic_Pants.mat", urpLit,
				baseMatDir + "Material_Body/Gawain_Pants_Albedo.jpg",
				baseMatDir + "Material_Body/Gawain_Pants_Normal.jpg", 0.25f);

			CreateMat(matDir + "/TheHeretic_Shoes.mat", urpLit,
				baseMatDir + "Material_Body/Gawain_Shoes_Albedo.tif",
				baseMatDir + "Material_Body/Gawain_Shoes_Normal.tif", 0.4f);

			CreateMat(matDir + "/TheHeretic_Bag.mat", urpLit,
				baseMatDir + "Material_Body/Gawain_Bag_and_Holster_Albedo.jpg",
				baseMatDir + "Material_Body/Gawain_Bag_and_Holster_Normal.jpg", 0.35f);

			CreateMat(matDir + "/TheHeretic_Gauntlet.mat", urpLit,
				baseMatDir + "Material_Body/Gawain_Gauntlet_Albedo.jpg",
				baseMatDir + "Material_Body/Gawain_Gauntlet_Normal.jpg", 0.5f);

			CreateMat(matDir + "/TheHeretic_Arms.mat", urpLit,
				baseMatDir + "Material_Body/Gawain_Arms_Albedo.tif",
				baseMatDir + "Material_Body/Gawain_Arms_normals.jpg", 0.35f);

			CreateMat(matDir + "/TheHeretic_Face.mat", urpLit,
				baseMatDir + "Material_Skin/Gawain_face_Albedo.tif",
				baseMatDir + "Material_Skin/Gawain_face_Normal.tif", 0.35f);

			CreateMat(matDir + "/TheHeretic_Eyes.mat", urpLit,
				baseMatDir + "Material_Eyes/Gawain_eyes_Albedo.tif",
				baseMatDir + "Material_Eyes/Gawain_eyes_Normal.tif", 0.9f);

			CreateMat(matDir + "/TheHeretic_Teeth.mat", urpLit,
				baseMatDir + "Material_Teeth/Gawain_teeth_Albedo.tif",
				baseMatDir + "Material_Teeth/Gawain_teeth_Normal.tif", 0.7f);

			CreateMat(matDir + "/TheHeretic_Hair.mat", urpLit,
				baseMatDir + "Material_Hair/Gawain_stubble_hair_Albedo.tif",
				baseMatDir + "Material_Hair/Gawain_stubble_hair_Normal.tif", 0.2f);
		}

		private static void CreateMat(string path, Shader shader, string albedoPath, string normalPath, float smoothness)
		{
			Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
			if (mat == null)
			{
				mat = new Material(shader);
				AssetDatabase.CreateAsset(mat, path);
			}

			Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
			Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

			if (albedo != null)
			{
				mat.SetTexture("_BaseMap", albedo);
				mat.SetTexture("_MainTex", albedo);
			}

			if (normal != null)
			{
				mat.SetTexture("_BumpMap", normal);
				mat.EnableKeyword("_NORMALMAP");
			}

			mat.SetFloat("_Smoothness", smoothness);
			EditorUtility.SetDirty(mat);
		}

		private static void CreateHereticModelPrefab(GameObject genericPrefab, string savePath)
		{
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(genericPrefab);
			instance.name = "TheHeretic_Model";

			var oldSMRs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			foreach (var smr in oldSMRs)
			{
				GameObject.DestroyImmediate(smr.gameObject);
			}

			AttachHereticMeshes(instance);
			AttachHereticEyes(instance);

			var anim = instance.GetComponent<Animator>();
			RuntimeAnimatorController menuController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/TPSBR/Animations/Agents/MenuAgentController.controller");
			if (anim != null && menuController != null)
			{
				anim.runtimeAnimatorController = menuController;
			}
			SetLayerRecursively(instance, 8);

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			GameObject.DestroyImmediate(instance);
			Debug.Log($"[HereticSetup] Created model prefab: {savePath}");
		}

		private static Dictionary<string, string> s_BoneMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{"jnt_Hips", "pelvis"},
			{"Character_Ctrl:Hips", "pelvis"},
			{"jnt_Spine", "spine_01"},
			{"jnt_Spine1", "spine_02"},
			{"jnt_Spine2", "spine_03"},
			{"jnt_Neck", "neck_01"},
			{"jnt_Neck1", "neck_01"},
			{"SNAPPERS:HeadRig_jnt_Neck", "neck_01"},
			{"SNAPPERS:HeadRig_jnt_Neck1", "neck_01"},
			{"SNAPPERS:HeadRig_jnt_Head", "head"},
			{"SNAPPERS:HeadRig_jnt_Spine2", "spine_03"},
			{"SNAPPERS:Head", "head"},
			{"SNAPPERS:Headj", "head"},
			{"SNAPPERS:Tongue", "head"},
			{"jnt_LeftShoulder", "clavicle_l"},
			{"jnt_LeftShoulder_fan", "clavicle_l"},
			{"SNAPPERS:HeadRig_jnt_LeftShoulder", "clavicle_l"},
			{"SNAPPERS:HeadRig_jnt_LeftShoulder_fan", "clavicle_l"},
			{"jnt_LeftArm", "upperarm_l"},
			{"jnt_LeftArm_twist1", "upperarm_l"},
			{"jnt_LeftArm_twist2", "upperarm_l"},
			{"jnt_LeftArm_twist3", "upperarm_l"},
			{"jnt_LeftArmpit", "upperarm_l"},
			{"jnt_LeftArmpit_fan", "spine_03"},
			{"jnt_LeftForeArm", "lowerarm_l"},
			{"jnt_LeftForeArm_fan", "lowerarm_l"},
			{"jnt_LeftForeArm_twist1", "lowerarm_l"},
			{"jnt_LeftForeArm_twist2", "lowerarm_l"},
			{"jnt_LeftForeArm_twist3", "lowerarm_l"},
			{"jnt_LeftHand", "hand_l"},
			{"jnt_RightShoulder", "clavicle_r"},
			{"jnt_RightShoulder_fan", "clavicle_r"},
			{"SNAPPERS:HeadRig_jnt_RightShoulder", "clavicle_r"},
			{"SNAPPERS:HeadRig_jnt_RightShoulder_fan", "clavicle_r"},
			{"jnt_RightArm", "upperarm_r"},
			{"jnt_RightArm_twist1", "upperarm_r"},
			{"jnt_RightArm_twist2", "upperarm_r"},
			{"jnt_RightArm_twist3", "upperarm_r"},
			{"jnt_RightArmpit", "upperarm_r"},
			{"jnt_RightArmpit_fan", "spine_03"},
			{"jnt_RightForeArm", "lowerarm_r"},
			{"jnt_RightForeArm_fan", "lowerarm_r"},
			{"jnt_RightForeArm_twist1", "lowerarm_r"},
			{"jnt_RightForeArm_twist2", "lowerarm_r"},
			{"jnt_RightForeArm_twist3", "lowerarm_r"},
			{"jnt_RightHand", "hand_r"},
			{"jnt_LeftUpLeg", "thigh_l"},
			{"jnt_LeftUpLeg_twist1", "thigh_l"},
			{"jnt_LeftUpLeg_twist2", "thigh_l"},
			{"jnt_LeftUpLeg_twist3", "thigh_l"},
			{"jnt_LeftUpLeg_BendFix", "thigh_l"},
			{"jnt_LeftUpLeg_BendFixEnd", "thigh_l"},
			{"jnt_LeftLeg", "calf_l"},
			{"jnt_LeftLeg_twist1", "calf_l"},
			{"jnt_LeftLeg_twist2", "calf_l"},
			{"jnt_LeftFoot", "foot_l"},
			{"jnt_LeftToeBase", "ball_l"},
			{"jnt_RightUpLeg", "thigh_r"},
			{"jnt_RightUpLeg_twist1", "thigh_r"},
			{"jnt_RightUpLeg_twist2", "thigh_r"},
			{"jnt_RightUpLeg_twist3", "thigh_r"},
			{"jnt_RightUpLeg_BendFix", "thigh_r"},
			{"jnt_RightUpLeg_BendFixEnd", "thigh_r"},
			{"jnt_RightLeg", "calf_r"},
			{"jnt_RightLeg_twist1", "calf_r"},
			{"jnt_RightLeg_twist2", "calf_r"},
			{"jnt_RightFoot", "foot_r"},
			{"jnt_RightToeBase", "ball_r"},
			{"jnt_belt01", "pelvis"},
			{"jnt_belt02", "pelvis"},
			{"jnt_belt03", "pelvis"},
			{"jnt_belt04", "pelvis"},
			{"jnt_belt05", "pelvis"},
			{"jnt_LeftHolster1", "pelvis"},
			{"jnt_LeftHolster_PoleVector", "pelvis"},
			{"jnt_LeftHolster_root", "pelvis"},
			{"jnt_RightHolster1", "pelvis"},
			{"jnt_RightHolster_PoleVector", "pelvis"},
			{"jnt_RightHolster_root", "pelvis"},
			// Fingers L
			{"jnt_LeftHandThumb1", "thumb_01_l"},
			{"jnt_LeftHandThumb2", "thumb_02_l"},
			{"jnt_LeftHandThumb3", "thumb_03_l"},
			{"jnt_LeftHandThumb4", "thumb_03_l"},
			{"jnt_LeftHandIndex1", "index_01_l"},
			{"jnt_LeftHandIndex2", "index_02_l"},
			{"jnt_LeftHandIndex3", "index_03_l"},
			{"jnt_LeftHandMiddle1", "middle_01_l"},
			{"jnt_LeftHandMiddle2", "middle_02_l"},
			{"jnt_LeftHandMiddle3", "middle_03_l"},
			{"jnt_LeftHandRing1", "ring_01_l"},
			{"jnt_LeftHandRing2", "ring_02_l"},
			{"jnt_LeftHandRing3", "ring_03_l"},
			{"jnt_LeftHandPinky1", "pinky_01_l"},
			{"jnt_LeftHandPinky2", "pinky_02_l"},
			{"jnt_LeftHandPinky3", "pinky_03_l"},
			// Fingers R
			{"jnt_RightHandThumb1", "thumb_01_r"},
			{"jnt_RightHandThumb2", "thumb_02_r"},
			{"jnt_RightHandThumb3", "thumb_03_r"},
			{"jnt_RightHandThumb4", "thumb_03_r"},
			{"jnt_RightHandIndex1", "index_01_r"},
			{"jnt_RightHandIndex2", "index_02_r"},
			{"jnt_RightHandIndex3", "index_03_r"},
			{"jnt_RightHandMiddle1", "middle_01_r"},
			{"jnt_RightHandMiddle2", "middle_02_r"},
			{"jnt_RightHandMiddle3", "middle_03_r"},
			{"jnt_RightHandMiddle4", "middle_03_r"},
			{"jnt_RightHandRing1", "ring_01_r"},
			{"jnt_RightHandRing2", "ring_02_r"},
			{"jnt_RightHandRing3", "ring_03_r"},
			{"jnt_RightHandPinky1", "pinky_01_r"},
			{"jnt_RightHandPinky2", "pinky_02_r"},
			{"jnt_RightHandPinky3", "pinky_03_r"}
		};

		private static Transform ResolveBone(string origName, Dictionary<string, Transform> targetDict)
		{
			if (string.IsNullOrEmpty(origName)) return targetDict.ContainsKey("pelvis") ? targetDict["pelvis"] : null;
			string lower = origName.ToLowerInvariant();

			if (origName.StartsWith("SNAPPERS:", StringComparison.OrdinalIgnoreCase))
			{
				if (lower.Contains("neck")) return targetDict.ContainsKey("neck_01") ? targetDict["neck_01"] : targetDict["head"];
				if (lower.Contains("spine")) return targetDict.ContainsKey("spine_03") ? targetDict["spine_03"] : targetDict["head"];
				if (lower.Contains("shoulder")) return (lower.Contains("left") || lower.Contains("_l")) ? targetDict["clavicle_l"] : targetDict["clavicle_r"];
				return targetDict.ContainsKey("head") ? targetDict["head"] : targetDict["pelvis"];
			}

			if (s_BoneMap.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out Transform found))
			{
				return found;
			}

			if (lower.Contains("head") || lower.Contains("tongue") || lower.Contains("eye") || lower.Contains("jaw") ||
			    lower.Contains("lip") || lower.Contains("lid") || lower.Contains("brow") || lower.Contains("cheek") ||
			    lower.Contains("chin") || lower.Contains("teeth") || lower.Contains("mouth") || lower.Contains("nose"))
				return targetDict.ContainsKey("head") ? targetDict["head"] : targetDict["pelvis"];

			if (lower.Contains("neck")) return targetDict.ContainsKey("neck_01") ? targetDict["neck_01"] : targetDict["head"];
			if (lower.Contains("spine2")) return targetDict.ContainsKey("spine_03") ? targetDict["spine_03"] : targetDict["pelvis"];
			if (lower.Contains("spine1")) return targetDict.ContainsKey("spine_02") ? targetDict["spine_02"] : targetDict["pelvis"];
			if (lower.Contains("spine")) return targetDict.ContainsKey("spine_01") ? targetDict["spine_01"] : targetDict["pelvis"];
			if (lower.Contains("hip") || lower.Contains("pelvis") || lower.Contains("root")) return targetDict.ContainsKey("pelvis") ? targetDict["pelvis"] : null;
			if (lower.Contains("left") && lower.Contains("shoulder")) return targetDict["clavicle_l"];
			if (lower.Contains("right") && lower.Contains("shoulder")) return targetDict["clavicle_r"];
			if (lower.Contains("left") && (lower.Contains("armpit") || lower.Contains("arm"))) return targetDict["upperarm_l"];
			if (lower.Contains("right") && (lower.Contains("armpit") || lower.Contains("arm"))) return targetDict["upperarm_r"];
			if (lower.Contains("left") && lower.Contains("forearm")) return targetDict["lowerarm_l"];
			if (lower.Contains("right") && lower.Contains("forearm")) return targetDict["lowerarm_r"];
			if (lower.Contains("left") && lower.Contains("hand")) return targetDict["hand_l"];
			if (lower.Contains("right") && lower.Contains("hand")) return targetDict["hand_r"];
			if (lower.Contains("left") && lower.Contains("leg")) return targetDict["calf_l"];
			if (lower.Contains("right") && lower.Contains("leg")) return targetDict["calf_r"];
			if (lower.Contains("left") && lower.Contains("foot")) return targetDict["foot_l"];
			if (lower.Contains("right") && lower.Contains("foot")) return targetDict["foot_r"];

			return targetDict.ContainsKey("pelvis") ? targetDict["pelvis"] : null;
		}

		private static void AttachHereticMeshes(GameObject targetRoot)
		{
			var targetBones = targetRoot.GetComponentsInChildren<Transform>(true);
			var targetDict = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
			foreach (var b in targetBones) targetDict[b.name] = b;

			string fbxPath = "Assets/NewCharacters/TheHeretic/Models/Gawain_RIG.fbx";
			GameObject hereticFBX = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
			if (hereticFBX == null)
			{
				Debug.LogError($"[HereticSetup] FBX not found at {fbxPath}");
				return;
			}

			string matBase = "Assets/NewCharacters/TheHeretic/Materials/URP/";
			Material shirtMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Shirt.mat");
			Material pantsMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Pants.mat");
			Material shoesMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Shoes.mat");
			Material bagMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Bag.mat");
			Material gauntletMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Gauntlet.mat");
			Material armsMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Arms.mat");
			Material faceMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Face.mat");
			Material teethMat = AssetDatabase.LoadAssetAtPath<Material>(matBase + "TheHeretic_Teeth.mat");

			var meshConfigs = new (string meshName, Material[] mats)[]
			{
				("GEO_SHIRT_NEW", new Material[] { shirtMat }),
				("GEO_Pants", new Material[] { pantsMat }),
				("GEO_Shoes", new Material[] { shoesMat }),
				("GEO_Bag", new Material[] { bagMat }),
				("GEO_Belt", new Material[] { pantsMat }),
				("GEO_Gauntlet_NEW", new Material[] { gauntletMat, gauntletMat }),
				("GEO_GAWAIN_ARM_RIGHT", new Material[] { armsMat }),
				("SNAPPERS:Head", new Material[] { faceMat }),
				("SNAPPERS:Tongue", new Material[] { teethMat })
			};

			Transform pelvisBone = targetDict.ContainsKey("pelvis") ? targetDict["pelvis"] : targetRoot.transform;

			var srcSMRs = hereticFBX.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			var srcDict = new Dictionary<string, SkinnedMeshRenderer>(StringComparer.OrdinalIgnoreCase);
			foreach (var s in srcSMRs) srcDict[s.name] = s;

			foreach (var (meshName, mats) in meshConfigs)
			{
				if (!srcDict.TryGetValue(meshName, out var srcSMR)) continue;

				GameObject newObj = new GameObject(meshName);
				newObj.transform.SetParent(targetRoot.transform, false);
				newObj.layer = targetRoot.layer;

				var newSMR = newObj.AddComponent<SkinnedMeshRenderer>();
				string assetPath = $"Assets/NewCharacters/TheHeretic/Meshes/{meshName.Replace(":", "_")}.asset";
				UnityEngine.Mesh customMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(assetPath);
				newSMR.sharedMesh = customMesh != null ? customMesh : srcSMR.sharedMesh;
				newSMR.sharedMaterials = mats;

				Transform[] newBones = new Transform[srcSMR.bones.Length];
				for (int i = 0; i < srcSMR.bones.Length; i++)
				{
					string origName = srcSMR.bones[i] != null ? srcSMR.bones[i].name : "";
					newBones[i] = ResolveBone(origName, targetDict);
				}
				newSMR.bones = newBones;
				newSMR.rootBone = pelvisBone;
			}
		}

		private static void AttachHereticEyes(GameObject root)
		{
			Transform head = null;
			foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
			{
				if (t.name == "head") { head = t; break; }
			}

			if (head == null) return;

			var oldL = head.Find("GEO_Eye_left");
			if (oldL != null) UnityEngine.Object.DestroyImmediate(oldL.gameObject);
			var oldR = head.Find("GEO_Eye_right");
			if (oldR != null) UnityEngine.Object.DestroyImmediate(oldR.gameObject);

			string eyesPath = "Assets/NewCharacters/TheHeretic/Models/Gawain_RIG_replace_eyes.fbx";
			GameObject eyesFBX = AssetDatabase.LoadAssetAtPath<GameObject>(eyesPath);
			Material eyesMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/NewCharacters/TheHeretic/Materials/URP/TheHeretic_Eyes.mat");
			if (eyesFBX == null || eyesMat == null) return;

			MeshFilter mfL = eyesFBX.transform.Find("GEO_Eye_left")?.GetComponent<MeshFilter>();
			MeshFilter mfR = eyesFBX.transform.Find("GEO_Eye_right")?.GetComponent<MeshFilter>();
			if (mfL == null || mfR == null) return;

			Vector3 worldL = new Vector3(-0.0342f, 1.7030f, 0.1110f);
			Vector3 worldR = new Vector3(0.0335f, 1.7030f, 0.1120f);
			Quaternion rotInWorld = Quaternion.identity;

			GameObject eyeL = new GameObject("GEO_Eye_left");
			eyeL.transform.SetParent(head, false);
			eyeL.transform.position = worldL;
			eyeL.transform.rotation = rotInWorld;
			eyeL.AddComponent<MeshFilter>().sharedMesh = mfL.sharedMesh;
			eyeL.AddComponent<MeshRenderer>().sharedMaterial = eyesMat;
			eyeL.layer = root.layer;

			GameObject eyeR = new GameObject("GEO_Eye_right");
			eyeR.transform.SetParent(head, false);
			eyeR.transform.position = worldR;
			eyeR.transform.rotation = rotInWorld;
			eyeR.AddComponent<MeshFilter>().sharedMesh = mfR.sharedMesh;
			eyeR.AddComponent<MeshRenderer>().sharedMaterial = eyesMat;
			eyeR.layer = root.layer;
		}

		private static void CreateMenuPrefab(string rootName, string modelPrefabPath, string savePath)
		{
			string menuBasePrefabPath = "Assets/TPSBR/Prefabs/Agents/Menu/MenuAgentBase.prefab";
			GameObject menuBasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(menuBasePrefabPath);
			if (menuBasePrefab == null)
			{
				Debug.LogError($"[HereticSetup] MenuAgentBase not found at {menuBasePrefabPath}");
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
			Debug.Log($"[HereticSetup] Created menu prefab: {savePath}");
		}

		private static void CreateHereticGameplayPrefab(GameObject genericPrefab, string savePath)
		{
			string marinePath = "Assets/TPSBR/Prefabs/Agents/Marine.prefab";
			GameObject marinePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(marinePath);

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(marinePrefab);
			instance.name = "TheHeretic";

			Transform modelRoot = instance.transform.Find("VisualsRoot/Sci_Fi_Character_08_05");
			if (modelRoot != null)
			{
				modelRoot.name = "TheHeretic_Visuals";
				var oldSMRs = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				foreach (var smr in oldSMRs)
				{
					GameObject.DestroyImmediate(smr.gameObject);
				}

				AttachHereticMeshes(modelRoot.gameObject);
				AttachHereticEyes(modelRoot.gameObject);
			}

			PrefabUtility.SaveAsPrefabAsset(instance, savePath);
			GameObject.DestroyImmediate(instance);

			var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(savePath);
			AssetDatabase.SetLabels(prefabAsset, new string[] { "FusionPrefab" });
			Debug.Log($"[HereticSetup] Created gameplay prefab: {savePath}");
		}

		private static void RenderAgentIcon(string modelPrefabPath, string outputPath)
		{
			GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPrefabPath);
			if (modelPrefab == null)
			{
				Debug.LogError($"[HereticSetup] Cannot load model prefab to render icon: {modelPrefabPath}");
				return;
			}

			Vector3 origin = new Vector3(0, 300f, 0);

			GameObject camObj = new GameObject("IconRenderCam");
			Camera cam = camObj.AddComponent<Camera>();
			cam.clearFlags = CameraClearFlags.SolidColor;
			cam.backgroundColor = new Color(0, 0, 0, 0);
			cam.orthographic = false;
			cam.fieldOfView = 24f;
			cam.nearClipPlane = 0.01f;
			cam.farClipPlane = 10f;
			cam.transform.position = origin + new Vector3(0.02f, 1.62f, 1.35f);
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

			Debug.Log($"[HereticSetup] Rendered agent icon: {outputPath}");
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
				glg.constraintCount = 3; // 3 columns for 5+ characters

				RectTransform rt = agentListTf.GetComponent<RectTransform>();
				if (rt != null)
				{
					rt.sizeDelta = new Vector2(320, 230);
				}
			}

			PrefabUtility.SaveAsPrefabAsset(instance, viewPrefabPath);
			GameObject.DestroyImmediate(instance);
		}

		private static void RegisterAllAgentsInSettings(string hereticGameplayPath, string menuHereticPath, string hereticIconPath)
		{
			string settingsPath = "Assets/TPSBR/Resources/Settings/AgentSettings.asset";
			AgentSettings agentSettings = AssetDatabase.LoadAssetAtPath<AgentSettings>(settingsPath);
			if (agentSettings == null)
			{
				Debug.LogError($"[HereticSetup] AgentSettings not found at {settingsPath}");
				return;
			}

			SerializedObject so = new SerializedObject(agentSettings);
			SerializedProperty agentsProp = so.FindProperty("_agents");

			// 1. Vanguard
			SetupAgentProperty(agentsProp, "Agent.Vanguard", "Vanguard",
				"Commander of the Frontline Tactical Strike Unit. Heavily armored in state-of-the-art ballistic composite plates and equipped with tactical recon optics.",
				"Assets/TPSBR/UI/AgentIcons/VanguardIcon.png",
				"Assets/TPSBR/Prefabs/Agents/Menu/MenuVanguard.prefab",
				"Assets/TPSBR/Prefabs/Agents/Vanguard.prefab");

			// 2. Specter (Exo Gray)
			SetupAgentProperty(agentsProp, "Agent.Specter", "Exo Gray",
				"A next-generation cybernetic operative fused with a high-strength titanium exosuit. Equipped with neural-link battle reflexes and hyper-dense armor weaving.",
				"Assets/TPSBR/UI/AgentIcons/SpecterIcon.png",
				"Assets/TPSBR/Prefabs/Agents/Menu/MenuSpecter.prefab",
				"Assets/TPSBR/Prefabs/Agents/Specter.prefab");

			// 3. The Heretic (Gawain)
			SetupAgentProperty(agentsProp, "Agent.TheHeretic", "The Heretic",
				"Cinematic ultra-realistic digital operative. Battle-hardened survivor equipped with high-tech tactical gear, tactical sidearm holster, and elite combat intuition.",
				hereticIconPath, menuHereticPath, hereticGameplayPath);

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(agentSettings);
			AssetDatabase.SaveAssets();
			Debug.Log("[HereticSetup] Successfully registered all agents in AgentSettings!");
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

			Debug.Log($"[HereticSetup] Set up agent {id}: guid={guid}");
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
