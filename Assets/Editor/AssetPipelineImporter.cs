#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public static class AssetPipelineImporter
{
    [MenuItem("Tools/Pipeline/Setup Selected Prop")]
    public static void SetupSelectedProp()
    {
        // Can be called directly or via script
    }

    public static string SetupPrefab(string assetName, string folderPath)
    {
        string fbxPath = Path.Combine(folderPath, assetName + ".fbx").Replace("\\", "/");
        string glbPath = Path.Combine(folderPath, assetName + ".glb").Replace("\\", "/");
        string albedoPath = Path.Combine(folderPath, assetName + "_Albedo.png").Replace("\\", "/");
        string normalPath = Path.Combine(folderPath, assetName + "_Normal.png").Replace("\\", "/");
        string metallicPath = Path.Combine(folderPath, assetName + "_MetallicRoughness.png").Replace("\\", "/");

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. Configure Normal Map texture type
        if (File.Exists(normalPath))
        {
            TextureImporter normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normalImporter != null)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }
        }

        // Configure Albedo / Metallic textures
        if (File.Exists(albedoPath))
        {
            TextureImporter albedoImporter = AssetImporter.GetAtPath(albedoPath) as TextureImporter;
            if (albedoImporter != null)
            {
                albedoImporter.sRGBTexture = true;
                albedoImporter.SaveAndReimport();
            }
        }

        if (File.Exists(metallicPath))
        {
            TextureImporter metallicImporter = AssetImporter.GetAtPath(metallicPath) as TextureImporter;
            if (metallicImporter != null)
            {
                metallicImporter.sRGBTexture = false;
                metallicImporter.SaveAndReimport();
            }
        }

        // 2. Create Universal Render Pipeline/Lit material
        Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLitShader == null)
        {
            urpLitShader = Shader.Find("Standard");
        }
        Material mat = new Material(urpLitShader);
        mat.name = assetName + "_Material";

        if (File.Exists(albedoPath))
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_MainTex", albedo);
        }

        if (File.Exists(normalPath))
        {
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            mat.SetTexture("_BumpMap", normal);
            mat.EnableKeyword("_NORMALMAP");
        }

        if (File.Exists(metallicPath))
        {
            Texture2D metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(metallicPath);
            mat.SetTexture("_MetallicGlossMap", metallic);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        }

        string matPath = Path.Combine(folderPath, assetName + "_Material.mat").Replace("\\", "/");
        AssetDatabase.CreateAsset(mat, matPath);

        // 3. Load 3D model (FBX or GLB)
        GameObject modelAsset = null;
        if (File.Exists(fbxPath))
        {
            modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        }
        else if (File.Exists(glbPath))
        {
            modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        }

        if (modelAsset == null)
        {
            Debug.LogError($"[AssetPipelineImporter] 3D Model file not found at {fbxPath} or {glbPath}");
            return null;
        }

        GameObject instance = Object.Instantiate(modelAsset);
        instance.name = assetName;

        // Apply material to all MeshRenderers
        MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
        foreach (var r in renderers)
        {
            r.sharedMaterial = mat;
        }

        // Add Mesh Collider (convex = false for environment props)
        MeshFilter[] filters = instance.GetComponentsInChildren<MeshFilter>();
        foreach (var f in filters)
        {
            if (f.gameObject.GetComponent<Collider>() == null && f.sharedMesh != null)
            {
                MeshCollider col = f.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = f.sharedMesh;
                col.convex = false;
            }
        }

        // 4. Save ready-to-place Prefab
        string prefabPath = Path.Combine(folderPath, assetName + ".prefab").Replace("\\", "/");
        PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
        Object.DestroyImmediate(instance);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Debug.Log($"[AssetPipelineImporter] Prefab saved successfully: {prefabPath}");
        return prefabPath;
    }
}
#endif
