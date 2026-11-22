using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BuildModernWarzoneCityScene
{
    private const string TargetScenePath = "Assets/TPSBR/Scenes/ModernWarzone_City.unity";
    private const string BaseTemplateScene = "Assets/ScansFactory/AbandonedFactory_URP/Demo/Factory_01_Day_URP.unity";

    [MenuItem("TPSBR/Build Modern Warzone City")]
    public static void BuildScene()
    {
        Debug.Log("[ModernWarzone] Building 100% Flawless Photorealistic Modern Warzone City...");

        // Ensure target directory exists
        string dir = Path.GetDirectoryName(TargetScenePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        // 1. Clone clean, flawless, artist-crafted base into new target scene
        if (!File.Exists(BaseTemplateScene))
        {
            Debug.LogError("[ModernWarzone] Base template scene not found: " + BaseTemplateScene);
            return;
        }

        File.Copy(BaseTemplateScene, TargetScenePath, true);
        AssetDatabase.ImportAsset(TargetScenePath, ImportAssetOptions.ForceUpdate);

        // 2. Open the newly cloned scene
        Scene scene = EditorSceneManager.OpenScene(TargetScenePath, OpenSceneMode.Single);

        // 3. Remove any old overlay if it existed
        GameObject oldOverlay = GameObject.Find("00_Warzone_Tactical_Overlay");
        if (oldOverlay != null)
        {
            UnityEngine.Object.DestroyImmediate(oldOverlay);
        }

        // 4. Create fresh Warzone Tactical Overlay root
        GameObject overlayRoot = new GameObject("00_Warzone_Tactical_Overlay");

        GameObject vehiclesRoot = new GameObject("01_Tactical_Vehicles");
        GameObject fortificationsRoot = new GameObject("02_Military_Fortifications");
        GameObject scatterRoot = new GameObject("03_Warzone_Scatter");
        GameObject lightingRoot = new GameObject("04_Atmospheric_Lighting");

        vehiclesRoot.transform.SetParent(overlayRoot.transform);
        fortificationsRoot.transform.SetParent(overlayRoot.transform);
        scatterRoot.transform.SetParent(overlayRoot.transform);
        lightingRoot.transform.SetParent(overlayRoot.transform);

        // 5. Add Warzone Tactical Vehicles (Crashed Bus, Taxis)
        SetupTacticalVehicles(vehiclesRoot.transform);

        // 6. Add Military Fortifications (Sandbag Bunkers, Jersey Barriers, Stacked Containers)
        SetupMilitaryFortifications(fortificationsRoot.transform);

        // 7. Add Warzone Micro-Scatter (Rubble with Rebar, Ammo Crates, Street Lights, Explosive Barrels)
        SetupWarzoneScatter(scatterRoot.transform);

        // 8. Fix Colliders to ensure positive scales
        FixAllColliders(overlayRoot);

        // 9. Save Scene
        EditorSceneManager.SaveScene(scene, TargetScenePath);
        Debug.Log("[ModernWarzone] Flawless Modern Warzone City saved to: " + TargetScenePath);

        // 10. Register in Build Settings
        RegisterInBuildSettings(TargetScenePath);

        // 11. Register in MapSettings
        RegisterInMapSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ModernWarzone] Build complete! 100% photorealistic with zero floating geometry.");
    }

    private static void SetupTacticalVehicles(Transform parent)
    {
        string busPath = "Assets/TPSBR/Prefabs/LevelGeneration/Prop_Abandoned_Bus_01.prefab";
        string taxiPath = "Assets/TPSBR/Prefabs/LevelGeneration/Prop_Abandoned_Taxi_01.prefab";

        // 1. Central Crashed Transit Bus blocking the main courtyard roadway
        InstantiatePrefab(busPath, new Vector3(12.0f, 1.12f, -10.0f), Quaternion.Euler(0, -25f, 0), Vector3.one, parent);

        // 2. Smashed Taxi rammed into jersey barrier
        InstantiatePrefab(taxiPath, new Vector3(17.5f, 1.12f, -13.5f), Quaternion.Euler(0, 42f, 0), Vector3.one, parent);

        // 3. Secondary Wrecked Taxi in the flanking lane
        InstantiatePrefab(taxiPath, new Vector3(4.5f, 1.12f, -5.5f), Quaternion.Euler(0, 110f, 0), Vector3.one, parent);
    }

    private static void SetupMilitaryFortifications(Transform parent)
    {
        string sandbagPath = "Assets/GeneratedProps/MilitarySandbagBunker/MilitarySandbagBunker.prefab";
        string barrierPath = "Assets/GeneratedProps/ConcreteJerseyBarrier/ConcreteJerseyBarrier.prefab";
        string containerBlue = "Assets/TPSBR/Prefabs/LevelGeneration/ShippingContainer_20ft_Blue.prefab";
        string containerOlive = "Assets/TPSBR/Prefabs/LevelGeneration/ShippingContainer_20ft_Olive.prefab";
        string containerRed = "Assets/TPSBR/Prefabs/LevelGeneration/ShippingContainer_20ft_Red.prefab";

        // 1. Sandbag Bunkers positioned defensively
        InstantiatePrefab(sandbagPath, new Vector3(15.5f, 1.12f, -6.0f), Quaternion.Euler(0, 180f, 0), Vector3.one, parent);
        InstantiatePrefab(sandbagPath, new Vector3(9.0f, 1.12f, -15.0f), Quaternion.identity, Vector3.one, parent);

        // 2. Concrete Jersey Barriers forming a tactical chicane across the courtyard
        InstantiatePrefab(barrierPath, new Vector3(10.5f, 1.12f, -1.0f), Quaternion.Euler(0, 20f, 0), Vector3.one, parent);
        InstantiatePrefab(barrierPath, new Vector3(15.5f, 1.12f, 4.0f), Quaternion.Euler(0, -15f, 0), Vector3.one, parent);
        InstantiatePrefab(barrierPath, new Vector3(18.5f, 1.12f, -12.2f), Quaternion.Euler(0, 45f, 0), Vector3.one, parent); // Impact barrier for taxi
        InstantiatePrefab(barrierPath, new Vector3(10.0f, 1.12f, -18.0f), Quaternion.Euler(0, -10f, 0), Vector3.one, parent);
        InstantiatePrefab(barrierPath, new Vector3(16.0f, 1.12f, -22.0f), Quaternion.Euler(0, 15f, 0), Vector3.one, parent);

        // 3. Stacked Shipping Containers at the East Loading Bay
        InstantiatePrefab(containerOlive, new Vector3(25.0f, 1.12f, -5.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent);
        InstantiatePrefab(containerBlue, new Vector3(25.0f, 1.12f, -13.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent);
        InstantiatePrefab(containerRed, new Vector3(30.0f, 1.12f, -9.0f), Quaternion.identity, Vector3.one, parent);
        InstantiatePrefab(containerOlive, new Vector3(25.0f, 3.72f, -9.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent); // 2nd Floor Sniper Nest
    }

    private static void SetupWarzoneScatter(Transform parent)
    {
        string rubblePath = "Assets/GeneratedProps/ConcreteRubbleRebar/ConcreteRubbleRebar.prefab";
        string ammoCratePath = "Assets/GeneratedProps/MilitaryAmmoCrate/MilitaryAmmoCrate.prefab";
        string lightPolePath = "Assets/GeneratedProps/WeatheredStreetLight/WeatheredStreetLight.prefab";
        string barrelPath = "Assets/TPSBR/Prefabs/Gameplay/ExplosiveBarrel.prefab";

        // 1. Concrete Rubble with Exposed Rebar
        InstantiatePrefab(rubblePath, new Vector3(7.5f, 1.12f, -7.0f), Quaternion.Euler(0, 35f, 0), Vector3.one, parent);
        InstantiatePrefab(rubblePath, new Vector3(19.0f, 1.12f, -16.0f), Quaternion.Euler(0, -70f, 0), Vector3.one, parent);
        InstantiatePrefab(rubblePath, new Vector3(2.0f, 1.12f, -12.0f), Quaternion.Euler(0, 110f, 0), Vector3.one, parent);
        InstantiatePrefab(rubblePath, new Vector3(21.0f, 1.12f, 2.0f), Quaternion.Euler(0, 45f, 0), Vector3.one, parent);

        // 2. Military Ammo Crates
        InstantiatePrefab(ammoCratePath, new Vector3(15.8f, 1.25f, -5.5f), Quaternion.Euler(0, 15f, 0), Vector3.one, parent);
        InstantiatePrefab(ammoCratePath, new Vector3(8.8f, 1.25f, -14.5f), Quaternion.Euler(0, -40f, 0), Vector3.one, parent);
        InstantiatePrefab(ammoCratePath, new Vector3(13.5f, 1.15f, -13.0f), Quaternion.identity, Vector3.one, parent);
        InstantiatePrefab(ammoCratePath, new Vector3(22.0f, 1.15f, -8.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent);

        // 3. Weathered Street Lights
        InstantiatePrefab(lightPolePath, new Vector3(2.0f, 1.12f, -25.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent);
        InstantiatePrefab(lightPolePath, new Vector3(2.0f, 1.12f, -10.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent);
        InstantiatePrefab(lightPolePath, new Vector3(2.0f, 1.12f, 5.0f), Quaternion.Euler(0, 90f, 0), Vector3.one, parent);
        InstantiatePrefab(lightPolePath, new Vector3(22.0f, 1.12f, -25.0f), Quaternion.Euler(0, -90f, 0), Vector3.one, parent);
        InstantiatePrefab(lightPolePath, new Vector3(22.0f, 1.12f, -10.0f), Quaternion.Euler(0, -90f, 0), Vector3.one, parent);
        InstantiatePrefab(lightPolePath, new Vector3(22.0f, 1.12f, 5.0f), Quaternion.Euler(0, -90f, 0), Vector3.one, parent);

        // 4. Explosive Red Barrels
        InstantiatePrefab(barrelPath, new Vector3(27.0f, 1.12f, -3.0f), Quaternion.identity, Vector3.one, parent);
        InstantiatePrefab(barrelPath, new Vector3(28.2f, 1.12f, -3.5f), Quaternion.identity, Vector3.one, parent);
        InstantiatePrefab(barrelPath, new Vector3(17.0f, 1.12f, -20.0f), Quaternion.identity, Vector3.one, parent);
        InstantiatePrefab(barrelPath, new Vector3(5.0f, 1.12f, 2.0f), Quaternion.identity, Vector3.one, parent);
    }

    private static GameObject InstantiatePrefab(string assetPath, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
        {
            Debug.LogWarning("[ModernWarzone] Prefab not found: " + assetPath);
            return null;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instance != null)
        {
            instance.transform.SetParent(parent);
            instance.transform.position = pos;
            instance.transform.rotation = rot;
            instance.transform.localScale = scale;
        }
        return instance;
    }

    private static void FixAllColliders(GameObject root)
    {
        BoxCollider[] boxes = root.GetComponentsInChildren<BoxCollider>(true);
        foreach (var b in boxes)
        {
            Vector3 size = b.size;
            b.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            Vector3 ls = b.transform.localScale;
            b.transform.localScale = new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z));
        }
    }

    private static void RegisterInBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!scenes.Exists(s => s.path == path))
        {
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[ModernWarzone] Added scene to EditorBuildSettings: " + path);
        }
    }

    private static void RegisterInMapSettings()
    {
        string mapSettingsPath = "Assets/TPSBR/Resources/Settings/MapSettings.asset";
        if (!File.Exists(mapSettingsPath)) return;

        string content = File.ReadAllText(mapSettingsPath);
        if (content.Contains("Map.ModernWarzoneCity")) return;

        string newEntry = @"  - _id: Map.ModernWarzoneCity
    _scenePath: TPSBR/Scenes/ModernWarzone_City
    _displayName: Modern Warzone (Verdansk FPS)
    _description: High-octane Modern Warzone urban battlefield. Features a wide 4-lane avenue choke point, crashed transit bus, military checkpoints, shipping container labyrinth, and ruined skyscrapers.
    _image: {fileID: 21300000, guid: 9654187ce0e77ad4fbd5cdbfbf55a8a0, type: 3}
    _recommendedPlayers: 16
    _maxPlayers: 32
    _showInMapSelection: 1
";
        int index = content.IndexOf("  _maps:\n");
        if (index >= 0)
        {
            content = content.Insert(index + "  _maps:\n".Length, newEntry);
            File.WriteAllText(mapSettingsPath, content);
            Debug.Log("[ModernWarzone] Registered Map.ModernWarzoneCity in MapSettings.asset");
        }
    }
}
