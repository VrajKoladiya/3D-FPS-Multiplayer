using UnityEngine;
using UnityEditor;
using TPSBR;
using Fusion;

namespace TPSBR.Editor
{
    public static class ExplosiveBarrelBuilder
    {
        [MenuItem("TPSBR/Build Explosive Barrel Prefab")]
        public static void BuildPrefab()
        {
            // 1. Create mat_barrel_explosive.mat
            string origMatPath = "Assets/Viking Village/Models/Props/Materials/mat_barrel_01.mat";
            string newMatPath = "Assets/TPSBR/Materials/mat_barrel_explosive.mat";

            Material newMat = AssetDatabase.LoadAssetAtPath<Material>(newMatPath);
            if (newMat == null)
            {
                var origMat = AssetDatabase.LoadAssetAtPath<Material>(origMatPath);
                if (origMat != null)
                {
                    newMat = new Material(origMat);
                }
                else
                {
                    newMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                }
                newMat.name = "mat_barrel_explosive";
                newMat.color = new Color(0.92f, 0.15f, 0.12f, 1f); // Vibrant Hazard Red
                if (newMat.HasProperty("_BaseColor"))
                {
                    newMat.SetColor("_BaseColor", new Color(0.92f, 0.15f, 0.12f, 1f));
                }
                AssetDatabase.CreateAsset(newMat, newMatPath);
                Debug.Log("Created mat_barrel_explosive.mat!");
            }

            // 2. Base references
            var baseBarrelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Viking Village/Prefabs/Props/pf_barrel_01.prefab");
            var explosionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Explosions/GrenadeExplosion.prefab");
            var hovlExplosion = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/3rdParty/Hovl Studio/3D Fire and Explosions/Prefabs/Explosion1.prefab");

            var barrelObj = Object.Instantiate(baseBarrelPrefab);
            barrelObj.name = "ExplosiveBarrel";
            int targetLayer = LayerMask.NameToLayer("Target");
            barrelObj.layer = targetLayer;

            // Ensure Capsule Collider for physical presence & bullets
            var col = barrelObj.GetComponent<CapsuleCollider>();
            if (col == null) col = barrelObj.AddComponent<CapsuleCollider>();
            col.radius = 0.45f;
            col.height = 1.15f;
            col.center = new Vector3(0, 0.575f, 0);

            // Assign Red Explosive Material to renderer
            var mr = barrelObj.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                mr.gameObject.layer = targetLayer;
                mr.sharedMaterial = newMat;
            }

            // NetworkObject
            var netObj = barrelObj.GetComponent<NetworkObject>();
            if (netObj == null) netObj = barrelObj.AddComponent<NetworkObject>();

            // HitboxRoot
            var hitboxRoot = barrelObj.GetComponent<HitboxRoot>();
            if (hitboxRoot == null) hitboxRoot = barrelObj.AddComponent<HitboxRoot>();

            // Hitbox on child
            if (mr != null)
            {
                var hitbox = mr.GetComponent<Hitbox>();
                if (hitbox == null) hitbox = mr.gameObject.AddComponent<Hitbox>();
                hitbox.Type = HitboxTypes.Box;
                hitbox.BoxExtents = new Vector3(0.45f, 0.58f, 0.45f);
                hitbox.Offset = new Vector3(0, 0.575f, 0);
            }

            // ExplosiveBarrel component
            var barrelScript = barrelObj.GetComponent<ExplosiveBarrel>();
            if (barrelScript == null) barrelScript = barrelObj.AddComponent<ExplosiveBarrel>();

            var so = new SerializedObject(barrelScript);
            so.FindProperty("_maxHealth").floatValue = 45f;
            if (explosionPrefab != null)
            {
                so.FindProperty("_explosionPrefab").objectReferenceValue = explosionPrefab.GetComponent<NetworkObject>();
            }
            so.FindProperty("_localExplosionEffect").objectReferenceValue = hovlExplosion;
            so.FindProperty("_renderer").objectReferenceValue = mr;
            so.FindProperty("_collider").objectReferenceValue = col;
            so.FindProperty("_hitPivot").objectReferenceValue = barrelObj.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Save Prefab
            string savePrefabPath = "Assets/TPSBR/Prefabs/Gameplay/ExplosiveBarrel.prefab";
            PrefabUtility.SaveAsPrefabAsset(barrelObj, savePrefabPath);
            Object.DestroyImmediate(barrelObj);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"ExplosiveBarrel.prefab created successfully at: {savePrefabPath}");
        }
    }
}
