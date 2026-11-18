namespace TPSBR.Editor
{
	using UnityEngine;
	using UnityEditor;
	using System.IO;
	using TPSBR.UI;

	public static class SetupArsenalExpansion
	{
		[MenuItem("TPSBR/Setup Arsenal Expansion and Inspect")]
		public static void Setup()
		{
			Debug.Log("[SetupArsenalExpansion] Starting Arsenal Expansion Setup...");

			// Load Assets
			AudioClip shotgunFire = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/ShotgunFire.wav");
			AudioClip shotgunPump = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/ShotgunPump.wav");
			AudioClip smgFire = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/SMGFire.wav");
			AudioClip inspectSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/WeaponInspect.wav");

			Sprite shotgunIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/TPSBR/UI/WeaponIcons/ShotgunIcon.png");
			Sprite smgIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/TPSBR/UI/WeaponIcons/SMGIcon.png");

			RecoilPattern heavyRecoil = AssetDatabase.LoadAssetAtPath<RecoilPattern>("Assets/TPSBR/Prefabs/Weapons/RecoilPatterns/RecoilPattern-GeneralHeavyRecoil.asset");
			RecoilPattern smgRecoil = AssetDatabase.LoadAssetAtPath<RecoilPattern>("Assets/TPSBR/Prefabs/Weapons/RecoilPatterns/RecoilPattern-SMG_01.asset");

			// 1. Create Shotgun Buckshot Dummy Projectile
			string rifleProjPath = "Assets/TPSBR/Prefabs/Projectiles/Dummy/RifleProjectile_MediumCaliber.prefab";
			string shotgunProjPath = "Assets/TPSBR/Prefabs/Projectiles/Dummy/ShotgunProjectile_Buckshot.prefab";
			GameObject shotgunProjGo = null;

			if (!File.Exists(shotgunProjPath))
			{
				AssetDatabase.CopyAsset(rifleProjPath, shotgunProjPath);
				AssetDatabase.ImportAsset(shotgunProjPath);
			}

			shotgunProjGo = AssetDatabase.LoadAssetAtPath<GameObject>(shotgunProjPath);
			if (shotgunProjGo != null)
			{
				DummyProjectile dummy = shotgunProjGo.GetComponent<DummyProjectile>();
				if (dummy != null)
				{
					SerializedObject soProj = new SerializedObject(dummy);
					soProj.Update();
					SerializedProperty dmgProp = soProj.FindProperty("_damage");
					if (dmgProp != null)
					{
						SerializedProperty d = dmgProp.FindPropertyRelative("Damage");
						SerializedProperty fd = dmgProp.FindPropertyRelative("FullDamageDistance");
						SerializedProperty md = dmgProp.FindPropertyRelative("MaxDistance");
						if (d != null) d.floatValue = 13.5f; // 8 x 13.5 = 108 max point-blank
						if (fd != null) fd.floatValue = 8.0f;
						if (md != null) md.floatValue = 30.0f;
					}
					soProj.ApplyModifiedProperties();
					EditorUtility.SetDirty(shotgunProjGo);
					Debug.Log("[SetupArsenalExpansion] Configured ShotgunProjectile_Buckshot.prefab");
				}
			}

			// 2. Create SMG Small Caliber Dummy Projectile
			string pistolProjPath = "Assets/TPSBR/Prefabs/Projectiles/Dummy/PistolProjectile_SmallCaliber.prefab";
			string smgProjPath = "Assets/TPSBR/Prefabs/Projectiles/Dummy/SMGProjectile_SmallCaliber.prefab";
			GameObject smgProjGo = null;

			if (!File.Exists(smgProjPath))
			{
				AssetDatabase.CopyAsset(pistolProjPath, smgProjPath);
				AssetDatabase.ImportAsset(smgProjPath);
			}

			smgProjGo = AssetDatabase.LoadAssetAtPath<GameObject>(smgProjPath);
			if (smgProjGo != null)
			{
				DummyProjectile dummy = smgProjGo.GetComponent<DummyProjectile>();
				if (dummy != null)
				{
					SerializedObject soProj = new SerializedObject(dummy);
					soProj.Update();
					SerializedProperty dmgProp = soProj.FindProperty("_damage");
					if (dmgProp != null)
					{
						SerializedProperty d = dmgProp.FindPropertyRelative("Damage");
						SerializedProperty fd = dmgProp.FindPropertyRelative("FullDamageDistance");
						SerializedProperty md = dmgProp.FindPropertyRelative("MaxDistance");
						if (d != null) d.floatValue = 17.5f; // 6-shot kill at close range
						if (fd != null) fd.floatValue = 16.0f;
						if (md != null) md.floatValue = 110.0f;
					}
					soProj.ApplyModifiedProperties();
					EditorUtility.SetDirty(smgProjGo);
					Debug.Log("[SetupArsenalExpansion] Configured SMGProjectile_SmallCaliber.prefab");
				}
			}

			// 3. Create Shotgun_01 Weapon Prefab
			string rifleWeaponPath = "Assets/TPSBR/Prefabs/Weapons/Rifle_02.prefab";
			string shotgunWeaponPath = "Assets/TPSBR/Prefabs/Weapons/Shotgun_01.prefab";

			if (!File.Exists(shotgunWeaponPath))
			{
				AssetDatabase.CopyAsset(rifleWeaponPath, shotgunWeaponPath);
				AssetDatabase.ImportAsset(shotgunWeaponPath);
			}

			GameObject shotgunGo = AssetDatabase.LoadAssetAtPath<GameObject>(shotgunWeaponPath);
			if (shotgunGo != null)
			{
				HitscanWeapon hw = shotgunGo.GetComponent<HitscanWeapon>();
				if (hw != null)
				{
					SerializedObject soWpn = new SerializedObject(hw);
					soWpn.Update();

					soWpn.FindProperty("_weaponID").stringValue = "Weapons.Shotgun";
					soWpn.FindProperty("_displayName").stringValue = "Combat Shotgun";
					soWpn.FindProperty("_nameShortcut").stringValue = "SG";
					soWpn.FindProperty("_hitType").enumValueIndex = (int)EHitType.Shotgun;
					soWpn.FindProperty("_icon").objectReferenceValue = shotgunIcon;
					soWpn.FindProperty("_cadence").intValue = 85;
					soWpn.FindProperty("_initialAmmo").intValue = 36;
					soWpn.FindProperty("_maxMagazineAmmo").intValue = 6;
					soWpn.FindProperty("_maxWeaponAmmo").intValue = 36;
					soWpn.FindProperty("_reloadTime").floatValue = 2.4f;
					soWpn.FindProperty("_fireOnKeyDownOnly").boolValue = true;
					soWpn.FindProperty("_projectilesPerShot").intValue = 8;
					soWpn.FindProperty("_minFireDispersion").floatValue = 4.0f;
					soWpn.FindProperty("_maxFireDispersion").floatValue = 7.5f;
					soWpn.FindProperty("_dispersionIncreasePerShot").floatValue = 0.8f;

					if (shotgunProjGo != null)
					{
						soWpn.FindProperty("_projectile").objectReferenceValue = shotgunProjGo.GetComponent<DummyProjectile>();
					}

					if (heavyRecoil != null)
					{
						soWpn.FindProperty("_recoilPattern").objectReferenceValue = heavyRecoil;
					}

					// Set fire sound
					SerializedProperty fireSnd = soWpn.FindProperty("_fireSound");
					if (fireSnd != null && shotgunFire != null)
					{
						SerializedProperty clips = fireSnd.FindPropertyRelative("Clips");
						clips.ClearArray();
						clips.InsertArrayElementAtIndex(0);
						clips.GetArrayElementAtIndex(0).objectReferenceValue = shotgunFire;
						fireSnd.FindPropertyRelative("Volume").floatValue = 0.95f;
					}

					// Set reload / pump sound
					SerializedProperty reloadSnd = soWpn.FindProperty("_reloadSound");
					if (reloadSnd != null && shotgunPump != null)
					{
						SerializedProperty clips = reloadSnd.FindPropertyRelative("Clips");
						clips.ClearArray();
						clips.InsertArrayElementAtIndex(0);
						clips.GetArrayElementAtIndex(0).objectReferenceValue = shotgunPump;
						reloadSnd.FindPropertyRelative("Volume").floatValue = 0.85f;
					}

					soWpn.ApplyModifiedProperties();
					EditorUtility.SetDirty(shotgunGo);
					Debug.Log("[SetupArsenalExpansion] Configured Shotgun_01.prefab");
				}
			}

			// 4. Create SMG_01 Weapon Prefab
			string smgWeaponPath = "Assets/TPSBR/Prefabs/Weapons/SMG_01.prefab";

			if (!File.Exists(smgWeaponPath))
			{
				AssetDatabase.CopyAsset(rifleWeaponPath, smgWeaponPath);
				AssetDatabase.ImportAsset(smgWeaponPath);
			}

			GameObject smgGo = AssetDatabase.LoadAssetAtPath<GameObject>(smgWeaponPath);
			if (smgGo != null)
			{
				HitscanWeapon hw = smgGo.GetComponent<HitscanWeapon>();
				if (hw != null)
				{
					SerializedObject soWpn = new SerializedObject(hw);
					soWpn.Update();

					soWpn.FindProperty("_weaponID").stringValue = "Weapons.SMG";
					soWpn.FindProperty("_displayName").stringValue = "Tactical SMG";
					soWpn.FindProperty("_nameShortcut").stringValue = "SMG";
					soWpn.FindProperty("_hitType").enumValueIndex = (int)EHitType.SMG;
					soWpn.FindProperty("_icon").objectReferenceValue = smgIcon;
					soWpn.FindProperty("_cadence").intValue = 880; // Rapid shredder!
					soWpn.FindProperty("_initialAmmo").intValue = 160;
					soWpn.FindProperty("_maxMagazineAmmo").intValue = 32;
					soWpn.FindProperty("_maxWeaponAmmo").intValue = 160;
					soWpn.FindProperty("_reloadTime").floatValue = 1.4f;
					soWpn.FindProperty("_fireOnKeyDownOnly").boolValue = false;
					soWpn.FindProperty("_projectilesPerShot").intValue = 1;
					soWpn.FindProperty("_minFireDispersion").floatValue = 0.6f;
					soWpn.FindProperty("_maxFireDispersion").floatValue = 3.2f;
					soWpn.FindProperty("_dispersionIncreasePerShot").floatValue = 0.08f;

					if (smgProjGo != null)
					{
						soWpn.FindProperty("_projectile").objectReferenceValue = smgProjGo.GetComponent<DummyProjectile>();
					}

					if (smgRecoil != null)
					{
						soWpn.FindProperty("_recoilPattern").objectReferenceValue = smgRecoil;
					}

					// Set fire sound
					SerializedProperty fireSnd = soWpn.FindProperty("_fireSound");
					if (fireSnd != null && smgFire != null)
					{
						SerializedProperty clips = fireSnd.FindPropertyRelative("Clips");
						clips.ClearArray();
						clips.InsertArrayElementAtIndex(0);
						clips.GetArrayElementAtIndex(0).objectReferenceValue = smgFire;
						fireSnd.FindPropertyRelative("Volume").floatValue = 0.85f;
					}

					soWpn.ApplyModifiedProperties();
					EditorUtility.SetDirty(smgGo);
					Debug.Log("[SetupArsenalExpansion] Configured SMG_01.prefab");
				}
			}

			// 5. Attach WeaponInspectController to all Agent Prefabs
			string[] agentPrefabs = new string[]
			{
				"Assets/TPSBR/Prefabs/Agents/AgentBase.prefab",
				"Assets/TPSBR/Prefabs/Agents/Marine.prefab",
				"Assets/TPSBR/Prefabs/Agents/Soldier.prefab",
				"Assets/TPSBR/Prefabs/Agents/Specter.prefab",
				"Assets/TPSBR/Prefabs/Agents/TheHeretic.prefab",
				"Assets/TPSBR/Prefabs/Agents/Vanguard.prefab"
			};

			foreach (string path in agentPrefabs)
			{
				GameObject agentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
				if (agentPrefab == null) continue;

				WeaponInspectController wic = agentPrefab.GetComponent<WeaponInspectController>();
				if (wic == null)
				{
					wic = agentPrefab.AddComponent<WeaponInspectController>();
				}

				SerializedObject soAgent = new SerializedObject(wic);
				soAgent.Update();
				SerializedProperty clipProp = soAgent.FindProperty("_inspectAudioClip");
				if (clipProp != null && inspectSound != null)
				{
					clipProp.objectReferenceValue = inspectSound;
				}
				soAgent.ApplyModifiedProperties();
				EditorUtility.SetDirty(agentPrefab);
				Debug.Log($"[SetupArsenalExpansion] Configured WeaponInspectController on {path}");
			}

			// 6. Add Shotgun and SMG to Shop Catalog
			UpdateShopCatalog(shotgunIcon, smgIcon);

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[SetupArsenalExpansion] Completed Arsenal Expansion Setup successfully!");
		}

		private static void UpdateShopCatalog(Sprite shotgunIcon, Sprite smgIcon)
		{
			string shopViewPrefabPath = "Assets/TPSBR/UI/Prefabs/MenuViews/UIShopView.prefab";
			GameObject shopViewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(shopViewPrefabPath);
			if (shopViewPrefab != null)
			{
				UIShopView shopView = shopViewPrefab.GetComponent<UIShopView>();
				if (shopView != null)
				{
					SerializedObject soShop = new SerializedObject(shopView);
					soShop.Update();
					SerializedProperty sgProp = soShop.FindProperty("_shotgunIcon");
					if (sgProp != null) sgProp.objectReferenceValue = shotgunIcon;
					SerializedProperty smgProp = soShop.FindProperty("_smgIcon");
					if (smgProp != null) smgProp.objectReferenceValue = smgIcon;
					soShop.ApplyModifiedProperties();
					EditorUtility.SetDirty(shopViewPrefab);
					Debug.Log("[SetupArsenalExpansion] Configured Shotgun and SMG icons on UIShopView.prefab");
				}
			}
		}
	}
}
