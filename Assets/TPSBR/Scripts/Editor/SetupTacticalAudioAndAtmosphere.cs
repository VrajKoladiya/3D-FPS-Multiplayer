using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TPSBR.UI;

namespace TPSBR.Editor
{
	public static class SetupTacticalAudioAndAtmosphere
	{
		[MenuItem("TPSBR/Setup Tactical Audio and Low Health Atmosphere")]
		public static void Setup()
		{
			Debug.Log("[SetupTacticalAudio] Starting configuration...");

			// 1. Setup Footstep ScriptableObject
			SetupFootstepAsset();

			// 2. Setup UIGameplayView Prefab (Low-Health Atmosphere)
			SetupUIGameplayViewPrefab();

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[SetupTacticalAudio] Completed configuration successfully!");
		}

		private static void SetupFootstepAsset()
		{
			string assetPath = "Assets/TPSBR/Resources/Settings/Gameplay/BasicFootstepSetup.asset";
			var setup = AssetDatabase.LoadAssetAtPath<FootstepSetup>(assetPath);
			if (setup == null)
			{
				Debug.LogError($"[SetupTacticalAudio] Could not load FootstepSetup at {assetPath}");
				return;
			}

			// Load Audio Clips
			var woodClips = new List<AudioClip>();
			for (int i = 1; i <= 4; i++)
			{
				var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/TPSBR/Audio/Footsteps/Wood/Footstep_Wood_0{i}.wav");
				if (clip != null) woodClips.Add(clip);
			}

			var metalClips = new List<AudioClip>();
			for (int i = 1; i <= 4; i++)
			{
				var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/TPSBR/Audio/Footsteps/Metal/Footstep_Metal_0{i}.wav");
				if (clip != null) metalClips.Add(clip);
			}

			var dirtClips = new List<AudioClip>();
			for (int i = 1; i <= 4; i++)
			{
				var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/TPSBR/Audio/Footsteps/Dirt/Footstep_Dirt_0{i}.wav");
				if (clip != null) dirtClips.Add(clip);
			}

			var concreteClips = new List<AudioClip>();
			for (int i = 1; i <= 6; i++)
			{
				var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/3rdParty/HappySoulCC0/Footsteps/Concrete/Footstep Concrete Walking 1_0{i}.wav");
				if (clip != null) concreteClips.Add(clip);
			}

			var waterClips = new List<AudioClip>();
			for (int i = 1; i <= 6; i++)
			{
				var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/3rdParty/HappySoulCC0/Footsteps/Water/Water Walking 1_0{i}.wav");
				if (clip != null) waterClips.Add(clip);
			}

			SerializedObject so = new SerializedObject(setup);

			// Upgrade fallback volumes for tactical presence
			var fallbackWalk = so.FindProperty("_fallbackWalkSound");
			if (fallbackWalk != null)
			{
				fallbackWalk.FindPropertyRelative("Volume").floatValue = 0.28f;
				fallbackWalk.FindPropertyRelative("MaxPitchChange").floatValue = 0.08f;
			}

			var fallbackRun = so.FindProperty("_fallbackRunSound");
			if (fallbackRun != null)
			{
				fallbackRun.FindPropertyRelative("Volume").floatValue = 0.65f;
				fallbackRun.FindPropertyRelative("MaxPitchChange").floatValue = 0.08f;
			}

			// Configure _footsteps array
			var footstepsProp = so.FindProperty("_footsteps");
			footstepsProp.arraySize = 5;

			ConfigureFootstepEntry(footstepsProp.GetArrayElementAtIndex(0), "Water", waterClips, 0.35f, 0.75f);
			ConfigureFootstepEntry(footstepsProp.GetArrayElementAtIndex(1), "Wood", woodClips, 0.35f, 0.75f);
			ConfigureFootstepEntry(footstepsProp.GetArrayElementAtIndex(2), "Metal", metalClips, 0.30f, 0.70f);
			ConfigureFootstepEntry(footstepsProp.GetArrayElementAtIndex(3), "Dirt", dirtClips, 0.35f, 0.75f);
			ConfigureFootstepEntry(footstepsProp.GetArrayElementAtIndex(4), "Concrete", concreteClips, 0.30f, 0.68f);

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(setup);
			Debug.Log($"[SetupTacticalAudio] Configured 5 surface categories on {assetPath}");
		}

		private static void ConfigureFootstepEntry(SerializedProperty entryProp, string tag, List<AudioClip> clips, float walkVol, float runVol)
		{
			entryProp.FindPropertyRelative("Tag").stringValue = tag;

			// SoundWalk
			var walkProp = entryProp.FindPropertyRelative("SoundWalk");
			walkProp.FindPropertyRelative("Volume").floatValue = walkVol;
			walkProp.FindPropertyRelative("PitchShift").floatValue = 0f;
			walkProp.FindPropertyRelative("MaxPitchChange").floatValue = 0.08f;
			var walkClipsProp = walkProp.FindPropertyRelative("Clips");
			walkClipsProp.arraySize = clips.Count;
			for (int i = 0; i < clips.Count; i++)
			{
				walkClipsProp.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
			}

			// SoundRun
			var runProp = entryProp.FindPropertyRelative("SoundRun");
			runProp.FindPropertyRelative("Volume").floatValue = runVol;
			runProp.FindPropertyRelative("PitchShift").floatValue = 0f;
			runProp.FindPropertyRelative("MaxPitchChange").floatValue = 0.08f;
			var runClipsProp = runProp.FindPropertyRelative("Clips");
			runClipsProp.arraySize = clips.Count;
			for (int i = 0; i < clips.Count; i++)
			{
				runClipsProp.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
			}
		}

		private static void SetupUIGameplayViewPrefab()
		{
			string prefabPath = "Assets/TPSBR/UI/Prefabs/GameplayViews/UIGameplayView.prefab";
			var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
			if (prefab == null)
			{
				Debug.LogError($"[SetupTacticalAudio] Could not load UIGameplayView prefab at {prefabPath}");
				return;
			}

			var effects = prefab.GetComponentInChildren<UIAgentEffects>(true);
			if (effects == null)
			{
				Debug.LogError("[SetupTacticalAudio] Could not find UIAgentEffects in UIGameplayView");
				return;
			}

			var heartbeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/Heartbeat_LowHealth.wav");
			var gaspClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/LowHealth_Gasp.wav");

			SerializedObject so = new SerializedObject(effects);
			so.FindProperty("_lowHealthTreshold").floatValue = 25f;
			so.FindProperty("_heartbeatClip").objectReferenceValue = heartbeatClip;
			so.FindProperty("_gaspClip").objectReferenceValue = gaspClip;
			so.FindProperty("_bloodColorNormal").colorValue = new Color(0.78f, 0.05f, 0.05f, 1f);
			so.FindProperty("_bloodColorCritical").colorValue = new Color(0.95f, 0.02f, 0.02f, 1f);

			// Locate LowHealth child object
			var lowHealthTransform = prefab.transform.Find("AgentEffects/LowHealth");
			if (lowHealthTransform == null)
			{
				// Search anywhere in hierarchy
				foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
				{
					if (t.name == "LowHealth")
					{
						lowHealthTransform = t;
						break;
					}
				}
			}

			if (lowHealthTransform != null)
			{
				var img = lowHealthTransform.GetComponent<Image>();
				if (img != null)
				{
					img.color = new Color(0.82f, 0.06f, 0.06f, 0.65f);
					so.FindProperty("_lowHealthVignetteImage").objectReferenceValue = img;
				}

				var cg = lowHealthTransform.GetComponent<CanvasGroup>();
				if (cg != null)
				{
					so.FindProperty("_lowHealthCanvasGroup").objectReferenceValue = cg;
				}

				var audioSrc = lowHealthTransform.GetComponentInChildren<AudioSource>(true);
				if (audioSrc != null)
				{
					audioSrc.clip = heartbeatClip;
					audioSrc.loop = true;
					audioSrc.playOnAwake = false;
					so.FindProperty("_heartbeatAudioSource").objectReferenceValue = audioSrc;
				}
			}

			so.ApplyModifiedProperties();
			PrefabUtility.SavePrefabAsset(prefab);
			Debug.Log($"[SetupTacticalAudio] Configured Low-Health Atmosphere on {prefabPath}");
		}
	}
}