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
		private const string VANGUARD_SETUP_FLAG = "TPSBR_NewCharacters_Setup_Done_v10";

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

			// Remove old meshes
			var oldSMRs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			foreach (var smr in oldSMRs)
			{
				GameObject.DestroyImmediate(smr.gameObject);
			}

			// Add Mixamo Vanguard meshes and materials
			AttachVanguardMeshes(instance);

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

		private static void AttachVanguardMeshes(GameObject targetRoot)
		{
			var map = new Dictionary<string, string>()
			{
				{"mixamorig:Hips", "pelvis"},
				{"mixamorig:Spine", "spine_01"},
				{"mixamorig:Spine1", "spine_02"},
				{"mixamorig:Spine2", "spine_03"},
				{"mixamorig:Neck", "neck_01"},
				{"mixamorig:Head", "head"},
				{"mixamorig:LeftShoulder", "clavicle_l"},
				{"mixamorig:LeftArm", "upperarm_l"},
				{"mixamorig:LeftForeArm", "lowerarm_l"},
				{"mixamorig:LeftHand", "hand_l"},
				{"mixamorig:RightShoulder", "clavicle_r"},
				{"mixamorig:RightArm", "upperarm_r"},
				{"mixamorig:RightForeArm", "lowerarm_r"},
				{"mixamorig:RightHand", "hand_r"},
				{"mixamorig:LeftUpLeg", "thigh_l"},
				{"mixamorig:LeftLeg", "calf_l"},
				{"mixamorig:LeftFoot", "foot_l"},
				{"mixamorig:LeftToeBase", "ball_l"},
				{"mixamorig:LeftToe_End", "ball_l"},
				{"mixamorig:RightUpLeg", "thigh_r"},
				{"mixamorig:RightLeg", "calf_r"},
				{"mixamorig:RightFoot", "foot_r"},
				{"mixamorig:RightToeBase", "ball_r"},
				{"mixamorig:RightToe_End", "ball_r"},
				{"mixamorig:LeftHandThumb1", "thumb_01_l"},
				{"mixamorig:LeftHandThumb2", "thumb_02_l"},
				{"mixamorig:LeftHandThumb3", "thumb_03_l"},
				{"mixamorig:LeftHandThumb4", "thumb_03_l"},
				{"mixamorig:LeftHandIndex1", "index_01_l"},
				{"mixamorig:LeftHandIndex2", "index_02_l"},
				{"mixamorig:LeftHandIndex3", "index_03_l"},
				{"mixamorig:LeftHandIndex4", "index_03_l"},
				{"mixamorig:LeftHandMiddle1", "middle_01_l"},
				{"mixamorig:LeftHandMiddle2", "middle_02_l"},
				{"mixamorig:LeftHandMiddle3", "middle_03_l"},
				{"mixamorig:LeftHandMiddle4", "middle_03_l"},
				{"mixamorig:LeftHandRing1", "ring_01_l"},
				{"mixamorig:LeftHandRing2", "ring_02_l"},
				{"mixamorig:LeftHandRing3", "ring_03_l"},
				{"mixamorig:LeftHandRing4", "ring_03_l"},
				{"mixamorig:LeftHandPinky1", "pinky_01_l"},
				{"mixamorig:LeftHandPinky2", "pinky_02_l"},
				{"mixamorig:LeftHandPinky3", "pinky_03_l"},
				{"mixamorig:LeftHandPinky4", "pinky_03_l"},
				{"mixamorig:RightHandThumb1", "thumb_01_r"},
				{"mixamorig:RightHandThumb2", "thumb_02_r"},
				{"mixamorig:RightHandThumb3", "thumb_03_r"},
				{"mixamorig:RightHandThumb4", "thumb_03_r"},
				{"mixamorig:RightHandIndex1", "index_01_r"},
				{"mixamorig:RightHandIndex2", "index_02_r"},
				{"mixamorig:RightHandIndex3", "index_03_r"},
				{"mixamorig:RightHandIndex4", "index_03_r"},
				{"mixamorig:RightHandMiddle1", "middle_01_r"},
				{"mixamorig:RightHandMiddle2", "middle_02_r"},
				{"mixamorig:RightHandMiddle3", "middle_03_r"},
				{"mixamorig:RightHandMiddle4", "middle_03_r"},
				{"mixamorig:RightHandRing1", "ring_01_r"},
				{"mixamorig:RightHandRing2", "ring_02_r"},
				{"mixamorig:RightHandRing3", "ring_03_r"},
				{"mixamorig:RightHandRing4", "ring_03_r"},
				{"mixamorig:RightHandPinky1", "pinky_01_r"},
				{"mixamorig:RightHandPinky2", "pinky_02_r"},
				{"mixamorig:RightHandPinky3", "pinky_03_r"},
				{"mixamorig:RightHandPinky4", "pinky_03_r"}
			};

			// Map all facial bones to head
			string[] facialBones = new string[]
			{
				"mixamorig:HeadTop_End", "mixamorig:L_Ear", "mixamorig:Jaw", "mixamorig:TongueBack",
				"mixamorig:TongueMid", "mixamorig:TongueTip", "mixamorig:Chin", "mixamorig:LowerChin",
				"mixamorig:L_Temple", "mixamorig:L_IOuterBrow", "mixamorig:L_MidBrow", "mixamorig:L_InnerBrow",
				"mixamorig:L_Eye", "mixamorig:L_EyelidLower", "mixamorig:L_EyelidUpper", "mixamorig:L_InnerCheek",
				"mixamorig:L_LowerCheek", "mixamorig:L_LipCorner", "mixamorig:L_LipCornerLowTweak",
				"mixamorig:L_LipCornerUpTweak", "mixamorig:L_LipLower", "mixamorig:L_LipUpper", "mixamorig:LipMidLower",
				"mixamorig:LipMidUpper", "mixamorig:L_CheekFold", "mixamorig:L_Nostril", "mixamorig:Scalp",
				"mixamorig:L_OuterCheek", "mixamorig:R_LipLower", "mixamorig:RightNostril", "mixamorig:R_CheekFold",
				"mixamorig:R_LowerCheek", "mixamorig:R_gLipCorner", "mixamorig:R_gLipCornerLowTweak",
				"mixamorig:R_gLipCornerUpTweak", "mixamorig:R_LipUpper", "mixamorig:R_OuterCheek", "mixamorig:MidBrows",
				"mixamorig:R_InnerBrow", "mixamorig:R_MidBrow", "mixamorig:R_IOuterBrow", "mixamorig:R_Eye",
				"mixamorig:R_EyelidLower", "mixamorig:R_EyelidUpper", "mixamorig:R_Temple", "mixamorig:R_Ear",
				"mixamorig:R_InnerCheek", "mixamorig:Throat"
			};
			foreach (var fb in facialBones)
			{
				map[fb] = "head";
			}

			var targetBones = targetRoot.GetComponentsInChildren<Transform>(true);
			var targetDict = new Dictionary<string, Transform>();
			foreach (var b in targetBones) targetDict[b.name] = b;

			string fbxPath = "Assets/NewCharacters/Vanguard/Vanguard_Model.fbx";
			GameObject vanguardFBX = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
			var srcMeshSMR = vanguardFBX.transform.Find("vanguard_Mesh").GetComponent<SkinnedMeshRenderer>();
			var srcVisorSMR = vanguardFBX.transform.Find("vanguard_visor").GetComponent<SkinnedMeshRenderer>();

			// Body
			GameObject bodyObj = new GameObject("vanguard_Mesh");
			bodyObj.transform.SetParent(targetRoot.transform, false);
			bodyObj.layer = targetRoot.layer;
			var bodySMR = bodyObj.AddComponent<SkinnedMeshRenderer>();
			bodySMR.sharedMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/NewCharacters/Vanguard/Vanguard_Mesh.asset");
			bodySMR.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/NewCharacters/Vanguard/Vanguard_Material.mat");

			Transform[] bodyBones = new Transform[srcMeshSMR.bones.Length];
			for (int i = 0; i < srcMeshSMR.bones.Length; i++)
			{
				string origName = srcMeshSMR.bones[i].name;
				if (map.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out Transform foundBone))
				{
					bodyBones[i] = foundBone;
				}
				else
				{
					bodyBones[i] = targetDict["pelvis"];
				}
			}
			bodySMR.bones = bodyBones;
			bodySMR.rootBone = targetDict["pelvis"];

			// Visor
			GameObject visorObj = new GameObject("vanguard_visor");
			visorObj.transform.SetParent(targetRoot.transform, false);
			visorObj.layer = targetRoot.layer;
			var visorSMR = visorObj.AddComponent<SkinnedMeshRenderer>();
			visorSMR.sharedMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>("Assets/NewCharacters/Vanguard/Vanguard_Visor.asset");
			visorSMR.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/NewCharacters/Vanguard/Vanguard_Visor_Material.mat");

			Transform[] visorBones = new Transform[srcVisorSMR.bones.Length];
			for (int i = 0; i < srcVisorSMR.bones.Length; i++)
			{
				string origName = srcVisorSMR.bones[i].name;
				if (map.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out Transform foundBone))
				{
					visorBones[i] = foundBone;
				}
				else
				{
					visorBones[i] = targetDict["head"];
				}
			}
			visorSMR.bones = visorBones;
			visorSMR.rootBone = targetDict["head"];
		}

		private static void CreateSpecterModelPrefab(GameObject genericPrefab, string savePath)
		{
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(genericPrefab);
			instance.name = "Sci_Fi_Character_08_Specter";

			// Remove old meshes
			var oldSMRs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			foreach (var smr in oldSMRs)
			{
				GameObject.DestroyImmediate(smr.gameObject);
			}

			// Add Exo Gray meshes and materials
			AttachExoGrayMeshes(instance);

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

		private static void AttachExoGrayMeshes(GameObject targetRoot)
		{
			var map = new Dictionary<string, string>()
			{
				{"mixamorig:Hips", "pelvis"},
				{"mixamorig:Spine", "spine_01"},
				{"mixamorig:Spine1", "spine_02"},
				{"mixamorig:Spine2", "spine_03"},
				{"mixamorig:Neck", "neck_01"},
				{"mixamorig:Head", "head"},
				{"mixamorig:LeftShoulder", "clavicle_l"},
				{"mixamorig:LeftArm", "upperarm_l"},
				{"mixamorig:LeftForeArm", "lowerarm_l"},
				{"mixamorig:LeftHand", "hand_l"},
				{"mixamorig:RightShoulder", "clavicle_r"},
				{"mixamorig:RightArm", "upperarm_r"},
				{"mixamorig:RightForeArm", "lowerarm_r"},
				{"mixamorig:RightHand", "hand_r"},
				{"mixamorig:LeftUpLeg", "thigh_l"},
				{"mixamorig:LeftLeg", "calf_l"},
				{"mixamorig:LeftFoot", "foot_l"},
				{"mixamorig:LeftToeBase", "ball_l"},
				{"mixamorig:LeftToe_End", "ball_l"},
				{"mixamorig:RightUpLeg", "thigh_r"},
				{"mixamorig:RightLeg", "calf_r"},
				{"mixamorig:RightFoot", "foot_r"},
				{"mixamorig:RightToeBase", "ball_r"},
				{"mixamorig:RightToe_End", "ball_r"},
				{"mixamorig:LeftHandThumb1", "thumb_01_l"},
				{"mixamorig:LeftHandThumb2", "thumb_02_l"},
				{"mixamorig:LeftHandThumb3", "thumb_03_l"},
				{"mixamorig:LeftHandThumb4", "thumb_03_l"},
				{"mixamorig:LeftHandIndex1", "index_01_l"},
				{"mixamorig:LeftHandIndex2", "index_02_l"},
				{"mixamorig:LeftHandIndex3", "index_03_l"},
				{"mixamorig:LeftHandIndex4", "index_03_l"},
				{"mixamorig:LeftHandMiddle1", "middle_01_l"},
				{"mixamorig:LeftHandMiddle2", "middle_02_l"},
				{"mixamorig:LeftHandMiddle3", "middle_03_l"},
				{"mixamorig:LeftHandMiddle4", "middle_03_l"},
				{"mixamorig:LeftHandRing1", "ring_01_l"},
				{"mixamorig:LeftHandRing2", "ring_02_l"},
				{"mixamorig:LeftHandRing3", "ring_03_l"},
				{"mixamorig:LeftHandRing4", "ring_03_l"},
				{"mixamorig:LeftHandPinky1", "pinky_01_l"},
				{"mixamorig:LeftHandPinky2", "pinky_02_l"},
				{"mixamorig:LeftHandPinky3", "pinky_03_l"},
				{"mixamorig:LeftHandPinky4", "pinky_03_l"},
				{"mixamorig:RightHandThumb1", "thumb_01_r"},
				{"mixamorig:RightHandThumb2", "thumb_02_r"},
				{"mixamorig:RightHandThumb3", "thumb_03_r"},
				{"mixamorig:RightHandThumb4", "thumb_03_r"},
				{"mixamorig:RightHandIndex1", "index_01_r"},
				{"mixamorig:RightHandIndex2", "index_02_r"},
				{"mixamorig:RightHandIndex3", "index_03_r"},
				{"mixamorig:RightHandIndex4", "index_03_r"},
				{"mixamorig:RightHandMiddle1", "middle_01_r"},
				{"mixamorig:RightHandMiddle2", "middle_02_r"},
				{"mixamorig:RightHandMiddle3", "middle_03_r"},
				{"mixamorig:RightHandMiddle4", "middle_03_r"},
				{"mixamorig:RightHandRing1", "ring_01_r"},
				{"mixamorig:RightHandRing2", "ring_02_r"},
				{"mixamorig:RightHandRing3", "ring_03_r"},
				{"mixamorig:RightHandRing4", "ring_03_r"},
				{"mixamorig:RightHandPinky1", "pinky_01_r"},
				{"mixamorig:RightHandPinky2", "pinky_02_r"},
				{"mixamorig:RightHandPinky3", "pinky_03_r"},
				{"mixamorig:RightHandPinky4", "pinky_03_r"}
			};

			// Map all facial bones to head
			string[] facialBones = new string[]
			{
				"mixamorig:HeadTop_End", "mixamorig:L_Ear", "mixamorig:Jaw", "mixamorig:TongueBack",
				"mixamorig:TongueMid", "mixamorig:TongueTip", "mixamorig:Chin", "mixamorig:LowerChin",
				"mixamorig:L_Temple", "mixamorig:L_IOuterBrow", "mixamorig:L_MidBrow", "mixamorig:L_InnerBrow",
				"mixamorig:L_Eye", "mixamorig:L_EyelidLower", "mixamorig:L_EyelidUpper", "mixamorig:L_InnerCheek",
				"mixamorig:L_LowerCheek", "mixamorig:L_LipCorner", "mixamorig:L_LipCornerLowTweak",
				"mixamorig:L_LipCornerUpTweak", "mixamorig:L_LipLower", "mixamorig:L_LipUpper", "mixamorig:LipMidLower",
				"mixamorig:LipMidUpper", "mixamorig:L_CheekFold", "mixamorig:L_Nostril", "mixamorig:Scalp",
				"mixamorig:L_OuterCheek", "mixamorig:R_LipLower", "mixamorig:RightNostril", "mixamorig:R_CheekFold",
				"mixamorig:R_LowerCheek", "mixamorig:R_gLipCorner", "mixamorig:R_gLipCornerLowTweak",
				"mixamorig:R_gLipCornerUpTweak", "mixamorig:R_LipUpper", "mixamorig:R_OuterCheek", "mixamorig:MidBrows",
				"mixamorig:R_InnerBrow", "mixamorig:R_MidBrow", "mixamorig:R_IOuterBrow", "mixamorig:R_Eye",
				"mixamorig:R_EyelidLower", "mixamorig:R_EyelidUpper", "mixamorig:R_Temple", "mixamorig:R_Ear",
				"mixamorig:R_InnerCheek", "mixamorig:Throat"
			};
			foreach (var fb in facialBones)
			{
				map[fb] = "head";
			}

			var targetBones = targetRoot.GetComponentsInChildren<Transform>(true);
			var targetDict = new Dictionary<string, Transform>();
			foreach (var b in targetBones) targetDict[b.name] = b;

			string fbxPath = "Assets/NewCharacters/ExoGray/ExoGray_Model.fbx";
			GameObject exoFBX = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
			string baseDir = "Assets/NewCharacters/ExoGray/";

			Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>(baseDir + "ExoGray_Body.mat");
			Material suitMat = AssetDatabase.LoadAssetAtPath<Material>(baseDir + "ExoGray_Suit.mat");
			Material browMat = AssetDatabase.LoadAssetAtPath<Material>(baseDir + "ExoGray_Brows.mat");
			Material eyesMat = AssetDatabase.LoadAssetAtPath<Material>(baseDir + "ExoGray_Eyes.mat");

			var meshConfigs = new (string meshName, Material mat)[]
			{
				("EXO_BrowsLashes", suitMat),
				("Exo_Suit", bodyMat),
				("EXO_Caruncula", bodyMat),
				("EXO_Eyes", eyesMat),
				("EXO_EyesSpec", browMat),
				("EXO_HeadMask", browMat),
				("EXO_Teeth", eyesMat),
				("EXO_Body", bodyMat)
			};

			foreach (var (meshName, mat) in meshConfigs)
			{
				var srcTf = exoFBX.transform.Find(meshName);
				if (srcTf == null) continue;
				var srcSMR = srcTf.GetComponent<SkinnedMeshRenderer>();
				if (srcSMR == null) continue;

				GameObject newObj = new GameObject(meshName);
				newObj.transform.SetParent(targetRoot.transform, false);
				newObj.layer = targetRoot.layer;

				var newSMR = newObj.AddComponent<SkinnedMeshRenderer>();
				newSMR.sharedMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(baseDir + meshName + ".asset");
				newSMR.sharedMaterial = mat;

				Transform[] newBones = new Transform[srcSMR.bones.Length];
				for (int i = 0; i < srcSMR.bones.Length; i++)
				{
					string origName = srcSMR.bones[i] != null ? srcSMR.bones[i].name : "";
					if (map.TryGetValue(origName, out string mappedName) && targetDict.TryGetValue(mappedName, out Transform foundBone))
					{
						newBones[i] = foundBone;
					}
					else if (origName.ToLower().Contains("head") || origName.ToLower().Contains("eye") || origName.ToLower().Contains("jaw") || origName.ToLower().Contains("lip") || origName.ToLower().Contains("cheek") || origName.ToLower().Contains("chin") || origName.ToLower().Contains("brow") || origName.ToLower().Contains("teeth") || origName.ToLower().Contains("tongue") || origName.ToLower().Contains("nostril"))
					{
						newBones[i] = targetDict["head"];
					}
					else
					{
						newBones[i] = targetDict["pelvis"];
					}
				}
				newSMR.bones = newBones;
				newSMR.rootBone = targetDict["pelvis"];
			}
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
				var oldSMRs = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				foreach (var smr in oldSMRs)
				{
					GameObject.DestroyImmediate(smr.gameObject);
				}

				AttachVanguardMeshes(modelRoot.gameObject);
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
				var oldSMRs = modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
				foreach (var smr in oldSMRs)
				{
					GameObject.DestroyImmediate(smr.gameObject);
				}

				AttachExoGrayMeshes(modelRoot.gameObject);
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

			Vector3 origin = new Vector3(0, 200f, 0);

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

			SetupAgentProperty(agentsProp, "Agent.Specter", "Exo Gray",
				"A next-generation cybernetic operative fused with a high-strength titanium exosuit. Equipped with neural-link battle reflexes and hyper-dense armor weaving, Exo Gray dominates close-quarters and tactical engagements with lethal efficiency.",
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

			// _agentPrefab is serialized as NetworkPrefabRef (RawGuidValue) in YAML, ensure target has valid guid
			string guid = AssetDatabase.AssetPathToGUID(gameplayPrefabPath);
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
