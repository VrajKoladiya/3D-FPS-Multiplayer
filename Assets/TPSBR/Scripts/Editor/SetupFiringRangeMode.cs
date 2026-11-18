using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TPSBR.UI;

namespace TPSBR.Editor
{
	public static class SetupFiringRangeMode
	{
		[MenuItem("TPSBR/Setup Firing Range Mode and Main Menu Button")]
		public static void Setup()
		{
			Debug.Log("[SetupFiringRange] Starting configuration...");

			SetupMainMenuButton();
			SetupWeaponPickupPrefabs();
			AddWeaponPickupsToGameScene();

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[SetupFiringRange] Firing Range mode successfully configured!");
		}

		private static void SetupMainMenuButton()
		{
			string prefabPath = "Assets/TPSBR/UI/Prefabs/MenuViews/UIMainMenuView.prefab";
			var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
			if (prefabRoot == null)
			{
				Debug.LogError($"[SetupFiringRange] Could not load UIMainMenuView contents at {prefabPath}");
				return;
			}

			try
			{
				var mainMenuView = prefabRoot.GetComponent<UIMainMenuView>();
				if (mainMenuView == null)
				{
					Debug.LogError("[SetupFiringRange] UIMainMenuView component not found on prefab");
					return;
				}

				// Find buttons container
				var buttonsContainer = prefabRoot.transform.Find("Container/Menu/Buttons");
				if (buttonsContainer == null)
				{
					foreach (var t in prefabRoot.GetComponentsInChildren<Transform>(true))
					{
						if (t.name == "ShopButton")
						{
							buttonsContainer = t.parent;
							break;
						}
					}
				}

				if (buttonsContainer == null)
				{
					Debug.LogError("[SetupFiringRange] Buttons container not found");
					return;
				}

				var shopBtnTransform = buttonsContainer.Find("ShopButton");
				if (shopBtnTransform == null)
				{
					Debug.LogError("[SetupFiringRange] ShopButton not found to use as template");
					return;
				}

				// Check if FiringRangeButton already exists
				Transform firingRangeTransform = buttonsContainer.Find("FiringRangeButton");
				if (firingRangeTransform == null)
				{
					var go = Object.Instantiate(shopBtnTransform.gameObject, buttonsContainer);
					go.name = "FiringRangeButton";
					firingRangeTransform = go.transform;
				}

				// Update Text label
				var textComponent = firingRangeTransform.GetComponentInChildren<TextMeshProUGUI>(true);
				if (textComponent != null)
				{
					textComponent.text = "FIRING RANGE";
				}

				var uiButton = firingRangeTransform.GetComponent<UIButton>();

				// Positions
				var playTransform = buttonsContainer.Find("PlayButton");
				if (playTransform != null && playTransform.TryGetComponent(out RectTransform playRt))
				{
					playRt.anchoredPosition = new Vector2(playRt.anchoredPosition.x, 100f);
				}

				if (firingRangeTransform.TryGetComponent(out RectTransform frRt))
				{
					frRt.anchoredPosition = new Vector2(frRt.anchoredPosition.x, 52f);
				}

				if (shopBtnTransform.TryGetComponent(out RectTransform shopRt))
				{
					shopRt.anchoredPosition = new Vector2(shopRt.anchoredPosition.x, 4f);
				}

				var settingsTransform = buttonsContainer.Find("SettingsButton");
				if (settingsTransform != null && settingsTransform.TryGetComponent(out RectTransform setRt))
				{
					setRt.anchoredPosition = new Vector2(setRt.anchoredPosition.x, -44f);
				}

				var creditsTransform = buttonsContainer.Find("CreditsButton");
				if (creditsTransform != null && creditsTransform.TryGetComponent(out RectTransform credRt))
				{
					credRt.anchoredPosition = new Vector2(credRt.anchoredPosition.x, -92f);
				}

				var quitTransform = buttonsContainer.Find("QuitButton");
				if (quitTransform != null && quitTransform.TryGetComponent(out RectTransform quitRt))
				{
					quitRt.anchoredPosition = new Vector2(quitRt.anchoredPosition.x, -140f);
				}

				// Connect to _firingRangeButton serialized field on UIMainMenuView
				SerializedObject so = new SerializedObject(mainMenuView);
				var frProp = so.FindProperty("_firingRangeButton");
				if (frProp != null)
				{
					frProp.objectReferenceValue = uiButton;
				}
				so.ApplyModifiedProperties();

				PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
				Debug.Log("[SetupFiringRange] Configured FiringRangeButton on UIMainMenuView.prefab");
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(prefabRoot);
			}
		}

		private static void SetupWeaponPickupPrefabs()
		{
			string riflePickupPath = "Assets/TPSBR/Prefabs/Pickups/Weapons/RiflePickup.Rifle_02.prefab";
			var riflePickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(riflePickupPath);
			if (riflePickupPrefab == null)
			{
				Debug.LogWarning("[SetupFiringRange] RiflePickup.Rifle_02.prefab not found, skipping pickup prefab creation");
				return;
			}

			var shotgunWeapon = AssetDatabase.LoadAssetAtPath<Weapon>("Assets/TPSBR/Prefabs/Weapons/Shotgun_01.prefab");
			var smgWeapon = AssetDatabase.LoadAssetAtPath<Weapon>("Assets/TPSBR/Prefabs/Weapons/SMG_01.prefab");

			string shotgunPickupPath = "Assets/TPSBR/Prefabs/Pickups/Weapons/ShotgunPickup.Shotgun_01.prefab";
			if (AssetDatabase.LoadAssetAtPath<GameObject>(shotgunPickupPath) == null && shotgunWeapon != null)
			{
				var sgPickupInstance = PrefabUtility.InstantiatePrefab(riflePickupPrefab) as GameObject;
				sgPickupInstance.name = "ShotgunPickup.Shotgun_01";
				var wp = sgPickupInstance.GetComponent<WeaponPickup>();
				if (wp != null)
				{
					SerializedObject so = new SerializedObject(wp);
					var prop = so.FindProperty("_weaponPrefab");
					if (prop != null) prop.objectReferenceValue = shotgunWeapon;
					so.ApplyModifiedProperties();
				}
				PrefabUtility.SaveAsPrefabAsset(sgPickupInstance, shotgunPickupPath);
				Object.DestroyImmediate(sgPickupInstance);
				Debug.Log($"[SetupFiringRange] Created {shotgunPickupPath}");
			}

			string smgPickupPath = "Assets/TPSBR/Prefabs/Pickups/Weapons/SMGPickup.SMG_01.prefab";
			if (AssetDatabase.LoadAssetAtPath<GameObject>(smgPickupPath) == null && smgWeapon != null)
			{
				var smgPickupInstance = PrefabUtility.InstantiatePrefab(riflePickupPrefab) as GameObject;
				smgPickupInstance.name = "SMGPickup.SMG_01";
				var wp = smgPickupInstance.GetComponent<WeaponPickup>();
				if (wp != null)
				{
					SerializedObject so = new SerializedObject(wp);
					var prop = so.FindProperty("_weaponPrefab");
					if (prop != null) prop.objectReferenceValue = smgWeapon;
					so.ApplyModifiedProperties();
				}
				PrefabUtility.SaveAsPrefabAsset(smgPickupInstance, smgPickupPath);
				Object.DestroyImmediate(smgPickupInstance);
				Debug.Log($"[SetupFiringRange] Created {smgPickupPath}");
			}
		}

		private static void AddWeaponPickupsToGameScene()
		{
			string scenePath = "Assets/TPSBR/Scenes/Game.unity";
			var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

			GameObject pickupsParent = GameObject.Find("Pickups");
			if (pickupsParent != null)
			{
				var sgPickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/ShotgunPickup.Shotgun_01.prefab");
				var smgPickupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/SMGPickup.SMG_01.prefab");

				if (sgPickupPrefab != null && pickupsParent.transform.Find("ShotgunPickup_FiringRange") == null)
				{
					var sgInstance = PrefabUtility.InstantiatePrefab(sgPickupPrefab, scene) as GameObject;
					sgInstance.name = "ShotgunPickup_FiringRange";
					sgInstance.transform.parent = pickupsParent.transform;
					sgInstance.transform.position = new Vector3(-3.5f, 0.95f, 0.6f);
					Debug.Log("[SetupFiringRange] Placed Shotgun pickup in Game scene");
				}

				if (smgPickupPrefab != null && pickupsParent.transform.Find("SMGPickup_FiringRange") == null)
				{
					var smgInstance = PrefabUtility.InstantiatePrefab(smgPickupPrefab, scene) as GameObject;
					smgInstance.name = "SMGPickup_FiringRange";
					smgInstance.transform.parent = pickupsParent.transform;
					smgInstance.transform.position = new Vector3(-0.8f, 0.95f, 0.6f);
					Debug.Log("[SetupFiringRange] Placed SMG pickup in Game scene");
				}

				EditorSceneManager.MarkSceneDirty(scene);
				EditorSceneManager.SaveScene(scene);
			}

			EditorSceneManager.CloseScene(scene, true);
		}
	}
}