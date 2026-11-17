namespace TPSBR.Editor
{
	using UnityEngine;
	using UnityEditor;

	public static class SetupAdvancedMovement
	{
		[MenuItem("TPSBR/Setup Advanced Movement Prefabs")]
		public static void Setup()
		{
			AudioClip slideClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/CombatSlide.wav");
			AudioClip mantleClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/TPSBR/Audio/Combat/LedgeMantle.wav");

			Debug.Log($"[SetupAdvancedMovement] Loaded slide: {slideClip != null}, mantle: {mantleClip != null}");

			string[] prefabPaths = new string[]
			{
				"Assets/TPSBR/Prefabs/Agents/AgentBase.prefab",
				"Assets/TPSBR/Prefabs/Agents/Marine.prefab",
				"Assets/TPSBR/Prefabs/Agents/Soldier.prefab",
				"Assets/TPSBR/Prefabs/Agents/Specter.prefab",
				"Assets/TPSBR/Prefabs/Agents/TheHeretic.prefab",
				"Assets/TPSBR/Prefabs/Agents/Vanguard.prefab"
			};

			foreach (string path in prefabPaths)
			{
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
				if (prefab == null)
				{
					Debug.LogWarning($"[SetupAdvancedMovement] Prefab not found: {path}");
					continue;
				}

				AgentAdvancedMovement adv = prefab.GetComponent<AgentAdvancedMovement>();
				if (adv == null)
				{
					adv = prefab.AddComponent<AgentAdvancedMovement>();
				}

				SerializedObject so = new SerializedObject(adv);
				so.Update();

				SerializedProperty slideProp = so.FindProperty("_slideAudioClip");
				if (slideProp != null)
				{
					slideProp.objectReferenceValue = slideClip;
				}

				SerializedProperty mantleProp = so.FindProperty("_mantleAudioClip");
				if (mantleProp != null)
				{
					mantleProp.objectReferenceValue = mantleClip;
				}

				so.ApplyModifiedProperties();
				EditorUtility.SetDirty(prefab);
				Debug.Log($"[SetupAdvancedMovement] Configured AgentAdvancedMovement on {path}");
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("[SetupAdvancedMovement] All Agent prefabs setup successfully!");
		}
	}
}
