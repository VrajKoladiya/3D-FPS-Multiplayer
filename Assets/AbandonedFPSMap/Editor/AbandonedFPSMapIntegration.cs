using System;
using System.Collections.Generic;
using System.IO;
using TPSBR;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityScene = UnityEngine.SceneManagement.Scene;

namespace AbandonedFPSMap.Editor
{
    [InitializeOnLoad]
    public static class AbandonedFPSMapIntegration
    {
        public const string ScenePath = "Assets/Scenes/AbandonedFactoryFPS.unity";

        private const string GameplayPrefabPath          = "Assets/TPSBR/Prefabs/Game/Gameplay.prefab";
        private const string GameplayPrefabGuid          = "1432674e7fc1fa646ad8b14ba927a797";
        private const string StandaloneManagerPrefabPath = "Assets/TPSBR/Prefabs/Game/StandaloneManager.prefab";
        private const string ShrinkingAreaPrefabPath     = "Assets/TPSBR/Prefabs/Gameplay/ShrinkingArea.prefab";
        private const string ItemBoxPrefabPath           = "Assets/TPSBR/Prefabs/Gameplay/ItemBox.prefab";
        private const string HealthPickupPrefabPath      = "Assets/TPSBR/Prefabs/Pickups/HealthPickup.prefab";
        private const string ShieldPickupPrefabPath      = "Assets/TPSBR/Prefabs/Pickups/ShieldPickup.prefab";
        private const string FuelPickupPrefabPath        = "Assets/TPSBR/Prefabs/Pickups/FuelPickup.prefab";
        private const string RifleAmmoPrefabPath         = "Assets/TPSBR/Prefabs/Pickups/RifleAmmoPickup.prefab";
        private const string PistolAmmoPrefabPath        = "Assets/TPSBR/Prefabs/Pickups/PistolAmmoPickup.prefab";
        private const string ExplosiveBarrelPrefabPath   = "Assets/TPSBR/Prefabs/Gameplay/ExplosiveBarrel.prefab";
        private const string MapSettingsAssetPath        = "Assets/TPSBR/Resources/Settings/MapSettings.asset";

        private static bool _autoRunChecked;

        static AbandonedFPSMapIntegration()
        {
            EditorApplication.delayCall += AutoIntegrateIfPending;
        }

        private static void AutoIntegrateIfPending()
        {
            if (_autoRunChecked)
                return;
            _autoRunChecked = true;

            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer)
                return;

            if (!File.Exists(ScenePath))
                return;

            string sceneText = File.ReadAllText(ScenePath);
            if (sceneText.Contains(GameplayPrefabGuid))
                return;

            UnityScene active = SceneManager.GetActiveScene();
            if (active.isDirty)
            {
                Debug.LogWarning("[AbandonedFPSMap] Pending TPSBR integration for AbandonedFactoryFPS.unity skipped because the active scene has unsaved changes. Run Tools > Abandoned FPS Map > Setup TPSBR Multiplayer In AbandonedFactoryFPS.");
                return;
            }

            SetupMultiplayerFromMenu();
        }

        [MenuItem("Tools/Abandoned FPS Map/Setup TPSBR Multiplayer In AbandonedFactoryFPS")]
        public static void SetupMultiplayerFromMenu()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError($"[AbandonedFPSMap] Scene not found at {ScenePath}");
                return;
            }

            UnityScene previousScene = SceneManager.GetActiveScene();
            string previousPath = previousScene.path;
            bool openedTempScene = false;

            UnityScene targetScene;
            if (string.Equals(previousPath, ScenePath, StringComparison.OrdinalIgnoreCase))
            {
                targetScene = previousScene;
            }
            else
            {
                if (previousScene.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;

                targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                openedTempScene = true;
            }

            IntegrateScene(targetScene);
            EditorSceneManager.MarkSceneDirty(targetScene);
            EditorSceneManager.SaveScene(targetScene, ScenePath);

            RegisterBuildSettings();
            RegisterMapSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (openedTempScene && !string.IsNullOrEmpty(previousPath) && File.Exists(previousPath))
            {
                EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
            }

            Debug.Log("[AbandonedFPSMap] AbandonedFactoryFPS is now 100% TPSBR Multiplayer Ready (Gameplay, NetworkGame, StandaloneManager, ShrinkingArea, SpawnPoints, Pickups, NavMesh, Build/MapSettings)!");
        }

        public static void IntegrateScene(UnityScene scene)
        {
            if (!scene.IsValid())
                return;

            // 1. Disable demo overview cameras so Gameplay's SceneCamera has exclusive MainCamera & AudioListener control
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<Gameplay>() != null || root.GetComponentInChildren<SceneMap>(true) != null)
                    continue;

                foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
                {
                    if (cam.gameObject.name == "Main Camera")
                    {
                        cam.gameObject.SetActive(false);
                    }
                    else
                    {
                        cam.enabled = false;
                    }
                }
            }

            // 2. Ensure StandaloneManager
            EnsurePrefabInstance<StandaloneManager>(scene, StandaloneManagerPrefabPath, "StandaloneManager");

            // 3. Ensure ShrinkingArea (for Battle Royale) - keep visual cylinders hidden until Battle Royale activates
            ShrinkingArea shrinkingArea = EnsurePrefabInstance<ShrinkingArea>(scene, ShrinkingAreaPrefabPath, "ShrinkingArea");
            if (shrinkingArea != null)
            {
                shrinkingArea.transform.position = Vector3.zero;
                shrinkingArea.transform.rotation = Quaternion.identity;

                SerializedObject soArea = new SerializedObject(shrinkingArea);
                SetFloatIfExists(soArea, "_mapRadius", 140f);
                SetFloatIfExists(soArea, "_startRadius", 115f);
                SetFloatIfExists(soArea, "_endRadius", 30f);
                soArea.ApplyModifiedPropertiesWithoutUndo();

                foreach (Transform child in shrinkingArea.transform)
                {
                    child.gameObject.SetActive(false);
                }
                EditorUtility.SetDirty(shrinkingArea);
            }

            // 4. Ensure Gameplay (includes NetworkGame, SceneCamera, SceneMap, SceneInput, SceneAudio, Announcer, RenderSettingsUpdater)
            Gameplay gameplay = EnsurePrefabInstance<Gameplay>(scene, GameplayPrefabPath, "Gameplay");
            if (gameplay != null)
            {
                gameplay.transform.position = Vector3.zero;
                gameplay.transform.rotation = Quaternion.identity;

                ConfigureRenderSettingsUpdater(scene, gameplay);
                ConfigureSceneMap(gameplay);
                ConfigureNetworkGame(gameplay, shrinkingArea);
            }

            // 5. Ensure FPSMap root exists for hierarchy organization
            GameObject fpsMapRoot = FindRootByName(scene, "FPSMap");
            if (fpsMapRoot == null)
            {
                fpsMapRoot = new GameObject("FPSMap");
                SceneManager.MoveGameObjectToScene(fpsMapRoot, scene);
            }

            // 5b. Eliminate coplanar Z-fighting floor overlaps (CompoundFloor_* overlaps ExpandedFloor_* at Y=0) & fix material dullness/wet-plastic look
            FixFloorOverlapsAndMaterials(scene, fpsMapRoot);
            if (gameplay != null)
            {
                ConfigureRenderSettingsUpdater(scene, gameplay);
            }

            // 6. Sync collider transforms before grounding raycasts, then configure SpawnPoints & Pickups
            Physics.SyncTransforms();

            // Convert all PlayerStart_* markers to TPSBR.SpawnPoint & add tactical extra SpawnPoints
            SetupSpawnPoints(scene, fpsMapRoot.transform);

            // 7. Ground-snapped loot boxes, pickups, and barrels
            SetupGameplayPickups(scene, fpsMapRoot.transform);

            // 8. Optimize reflection probes & additional shadow casters to avoid URP shadow atlas warnings
            OptimizeLighting(scene);

            // 9. Bake NavMeshSurface for Bot AI navigation
            BakeNavMesh(fpsMapRoot);
        }

        private static T EnsurePrefabInstance<T>(UnityScene scene, string prefabPath, string fallbackName) where T : Component
        {
            T existing = FindFirstInScene<T>(scene);
            if (existing != null)
                return existing;

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[AbandonedFPSMap] Missing required TPSBR prefab: {prefabPath}");
                return null;
            }

            GameObject inst = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (inst != null)
            {
                inst.name = fallbackName;
                return inst.GetComponent<T>();
            }
            return null;
        }

        private static void ConfigureRenderSettingsUpdater(UnityScene scene, Gameplay gameplay)
        {
            RenderSettingsUpdater rsu = gameplay.GetComponentInChildren<RenderSettingsUpdater>(true);
            if (rsu == null)
                return;

            Light sunLight = FindSunLight(scene);
            rsu.Skybox                 = RenderSettings.skybox;
            rsu.Sun                    = sunLight != null ? sunLight : RenderSettings.sun;
            rsu.Fog                    = true;
            rsu.FogMode                = FogMode.Exponential;
            rsu.FogColor               = new Color(0.63f, 0.68f, 0.74f, 1f);
            rsu.FogDensity             = 0.0018f;
            rsu.FogStartDistance       = RenderSettings.fogStartDistance;
            rsu.FogEndDistance         = RenderSettings.fogEndDistance;
            rsu.AmbientMode            = AmbientMode.Trilight;
            rsu.AmbientSkyColor        = new Color(0.75f, 0.82f, 0.90f, 1f);
            rsu.AmbientEquatorColor    = new Color(0.62f, 0.63f, 0.62f, 1f);
            rsu.AmbientGroundColor     = new Color(0.40f, 0.37f, 0.34f, 1f);
            rsu.AmbientLight           = rsu.AmbientSkyColor;
            rsu.AmbientIntensity       = 1.48f;
            rsu.SubtractiveShadowColor = RenderSettings.subtractiveShadowColor;
            rsu.Process();
            EditorUtility.SetDirty(rsu);
        }

        private static void FixFloorOverlapsAndMaterials(UnityScene scene, GameObject fpsMapRoot)
        {
            // 1. Disable redundant CompoundFloor_* tiles that overlap ExpandedFloor_* at Y = 0 (fixes Z-fighting & center floor seam)
            int disabledFloors = 0;
            foreach (Transform tr in fpsMapRoot.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.StartsWith("CompoundFloor_", StringComparison.OrdinalIgnoreCase))
                {
                    if (tr.gameObject.activeSelf)
                    {
                        tr.gameObject.SetActive(false);
                        EditorUtility.SetDirty(tr.gameObject);
                    }
                    disabledFloors++;
                }
            }

            // 2. Ensure upgraded 2048x2048 photogrammetry PBR textures, heightmaps & Poly Haven HDRI cubemap import cleanly
            ConfigureUpgradedTextureImporters();
            Texture2D detailAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AbandonedFPSMap/Textures/T_DetailMicro_D.png");
            Texture2D detailNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AbandonedFPSMap/Textures/T_DetailMicro_N_GL.png");
            Texture2D asphaltH     = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AbandonedFPSMap/Textures/T_AbandonedAsphalt_H.png");
            Texture2D concreteH    = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AbandonedFPSMap/Textures/T_AbandonedConcrete_H.png");
            Texture2D brickH       = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AbandonedFPSMap/Textures/T_OpsWallWainscot_H.png");

            // 3. Calibrate all URP Lit materials for photorealistic PBR shading (accurate _Smoothness, _BumpScale, _OcclusionStrength, Detail Maps, and world-space UV scale)
            string matDir = "Assets/AbandonedFPSMap/Materials";
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { matDir });
            foreach (string g in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null || !mat.shader.name.Contains("Universal Render Pipeline/Lit"))
                    continue;

                if (mat.name == "MI_AmberBulkheadGlow" || mat.name == "MI_FluorescentGlow" || mat.name == "MI_MonitorGlow" ||
                    mat.name == "MI_WindowGlass" || mat.name == "MI_FoliageBush" || mat.name == "MI_FoliageVine" || mat.name == "MI_FoliageWeed")
                {
                    if (mat.name == "MI_FoliageBush" || mat.name == "MI_FoliageVine" || mat.name == "MI_FoliageWeed")
                    {
                        string foliageAlbedoPath = mat.name == "MI_FoliageWeed"
                            ? "Assets/ScansFactory/AbandonedFactory_Common/Textures/t_DryPlants_01_01_bc.TGA"
                            : "Assets/Viking Village/Book of the Dead/Vegetation/GreenBush/Materials/GreenBush_Albedo_Opacity.tif";
                        string foliageNormalPath = mat.name == "MI_FoliageWeed"
                            ? "Assets/ScansFactory/AbandonedFactory_Common/Textures/t_DryPlants_01_01_n.TGA"
                            : "Assets/Viking Village/Book of the Dead/Vegetation/GreenBush/Materials/GreenBush_Normal.tif";

                        Texture2D fTex = AssetDatabase.LoadAssetAtPath<Texture2D>(foliageAlbedoPath);
                        Texture2D fNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(foliageNormalPath);
                        if (fTex != null) mat.SetTexture("_BaseMap", fTex);
                        if (fNorm != null)
                        {
                            mat.SetTexture("_BumpMap", fNorm);
                            mat.EnableKeyword("_NORMALMAP");
                            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
                        }
                        if (mat.HasProperty("_BaseColor"))
                        {
                            Color fc = mat.name == "MI_FoliageWeed" ? new Color(0.92f, 0.94f, 0.88f, 1f) : new Color(0.84f, 0.90f, 0.78f, 1f);
                            mat.SetColor("_BaseColor", fc);
                        }
                        mat.SetFloat("_AlphaClip", 1.0f);
                        mat.EnableKeyword("_ALPHATEST_ON");
                        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", mat.name == "MI_FoliageWeed" ? 0.35f : 0.48f);
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
                        EditorUtility.SetDirty(mat);
                    }
                    continue;
                }

                // Use calibrated PBR channels baked directly into 2048x2048 _MS textures (avoid flattening roughness)
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1.0f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 1.0f);
                if (mat.HasProperty("_OcclusionStrength")) mat.SetFloat("_OcclusionStrength", 0.85f);

                if (mat.name == "MI_AsphaltFloor")
                {
                    SetAllTexScale(mat, new Vector2(0.42f, 0.42f));
                    mat.SetColor("_BaseColor", new Color(0.88f, 0.90f, 0.88f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.90f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.2f, 3.2f), 0.40f, 0.35f);
                    ApplyParallaxHeightMap(mat, asphaltH, 0.018f);
                }
                else if (mat.name == "MI_Concrete" || mat.name == "MI_InteriorFloor")
                {
                    SetAllTexScale(mat, new Vector2(0.42f, 0.42f));
                    mat.SetColor("_BaseColor", mat.name == "MI_InteriorFloor" ? new Color(0.84f, 0.85f, 0.83f, 1f) : new Color(0.86f, 0.87f, 0.85f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.0f, 3.0f), 0.38f, 0.35f);
                    if (mat.name == "MI_Concrete") ApplyParallaxHeightMap(mat, concreteH, 0.016f);
                }
                else if (mat.name == "MI_ConcreteTrim")
                {
                    // Darken recessed floor slab expansion seams so there is no bright stripe down the corridor
                    SetAllTexScale(mat, new Vector2(0.45f, 0.45f));
                    mat.SetColor("_BaseColor", new Color(0.42f, 0.43f, 0.42f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.85f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.0f, 3.0f), 0.35f, 0.30f);
                }
                else if (mat.name == "MI_JerseyBarrier")
                {
                    SetAllTexScale(mat, new Vector2(0.55f, 0.55f));
                    mat.SetColor("_BaseColor", new Color(0.88f, 0.89f, 0.86f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.95f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.5f, 3.5f), 0.40f, 0.35f);
                    ApplyParallaxHeightMap(mat, concreteH, 0.015f);
                }
                else if (mat.name == "MI_OpsWallWainscot")
                {
                    SetAllTexScale(mat, new Vector2(0.38f, 0.38f));
                    mat.SetColor("_BaseColor", new Color(0.95f, 0.94f, 0.92f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.0f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.5f, 3.5f), 0.35f, 0.35f);
                    ApplyParallaxHeightMap(mat, brickH, 0.025f);
                }
                else if (mat.name == "MI_CorrugatedRust" || mat.name == "MI_RustedWreck")
                {
                    SetAllTexScale(mat, new Vector2(0.42f, 0.42f));
                    mat.SetColor("_BaseColor", new Color(0.96f, 0.94f, 0.92f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.95f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.5f, 3.5f), 0.35f, 0.30f);
                }
                else if (mat.name == "MI_ContainerRed" || mat.name == "MI_ContainerBlue" || mat.name == "MI_ContainerOlive" || mat.name == "MI_ToolRed")
                {
                    SetAllTexScale(mat, new Vector2(0.45f, 0.45f));
                    if (mat.name == "MI_ContainerRed")   mat.SetColor("_BaseColor", new Color(0.68f, 0.21f, 0.16f, 1f));
                    if (mat.name == "MI_ContainerBlue")  mat.SetColor("_BaseColor", new Color(0.19f, 0.38f, 0.58f, 1f));
                    if (mat.name == "MI_ContainerOlive") mat.SetColor("_BaseColor", new Color(0.44f, 0.47f, 0.38f, 1f));
                    if (mat.name == "MI_ToolRed")        mat.SetColor("_BaseColor", new Color(0.74f, 0.14f, 0.10f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.90f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.5f, 3.5f), 0.38f, 0.35f);
                }
                else if (mat.name == "MI_WoodCrate" || mat.name == "MI_WoodFrame")
                {
                    SetAllTexScale(mat, new Vector2(0.78f, 0.78f));
                    mat.SetColor("_BaseColor", mat.name == "MI_WoodFrame" ? new Color(0.84f, 0.80f, 0.74f, 1f) : new Color(0.95f, 0.92f, 0.88f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.0f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.0f, 3.0f), 0.32f, 0.25f);
                }
                else if (mat.name == "MI_MilitaryCargo")
                {
                    SetAllTexScale(mat, new Vector2(0.55f, 0.55f));
                    mat.SetColor("_BaseColor", new Color(0.62f, 0.66f, 0.54f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.90f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.2f, 3.2f), 0.35f, 0.30f);
                }
                else if (mat.name == "MI_RoofMetal" || mat.name == "MI_MetalDeck" || mat.name == "MI_CeilingDeck" || mat.name == "MI_SteelFrame")
                {
                    float s = mat.name == "MI_MetalDeck" ? 0.85f : 0.55f;
                    SetAllTexScale(mat, new Vector2(s, s));
                    mat.SetColor("_BaseColor", mat.name == "MI_SteelFrame" ? new Color(0.78f, 0.80f, 0.82f, 1f) : new Color(0.90f, 0.91f, 0.92f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.95f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(3.5f, 3.5f), 0.35f, 0.30f);
                }
                else if (mat.name == "MI_OuterTerrain")
                {
                    SetAllTexScale(mat, new Vector2(0.14f, 0.14f));
                    mat.SetColor("_BaseColor", new Color(0.94f, 0.94f, 0.92f, 1f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.95f);
                    ApplyMicroDetailMaps(mat, detailAlbedo, detailNormal, new Vector2(4.5f, 4.5f), 0.40f, 0.35f);
                }
                else if (mat.name == "MI_TreeBark" || mat.name == "MI_VanWhite" || mat.name == "MI_DarkRubber")
                {
                    SetAllTexScale(mat, new Vector2(0.55f, 0.55f));
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 0.90f);
                }

                EditorUtility.SetDirty(mat);
            }

            // 4. Populate & calibrate VolumeProfile with ACES Tonemapping, ColorAdjustments, Bloom, ShadowsMidtonesHighlights & Vignette
            ConfigurePostProcessingProfile();

            // 5. Ensure SSAO is active on High & Ultra URP renderers for crisp contact shadows around cover & crates
            EnsureSSAOFeature("Assets/TPSBR/Resources/Settings/URP/Renderer_03_High.asset", 1.6f, 0.25f);
            EnsureSSAOFeature("Assets/TPSBR/Resources/Settings/URP/Renderer_04_Ultra.asset", 2.2f, 0.18f);

            // 6. Upgrade Skybox to real Poly Haven 2K HDRI Cubemap & configure Mixed Directional Sun + Static GI Flags
            SetupHDRISkybox(scene);

            Light sun = FindSunLight(scene);
            if (sun != null)
            {
                sun.intensity = 3.15f;
                sun.color = new Color(1.0f, 0.96f, 0.89f);
                sun.shadows = LightShadows.Soft;
                sun.shadowNormalBias = 0.015f;
                sun.lightmapBakeType = LightmapBakeType.Mixed;
                EditorUtility.SetDirty(sun);
            }

            SetupStaticGIAndLightingSettings(scene, fpsMapRoot);

            Debug.Log($"[AbandonedFPSMap] Disabled {disabledFloors} overlapping CompoundFloor tiles and upgraded materials, HDRI skybox, parallax heights, ACES post-processing & GI.");
        }

        private static void ConfigureUpgradedTextureImporters()
        {
            // Configure Poly Haven HDRI as Cubemap
            string hdrPath = "Assets/AbandonedFPSMap/Textures/PolyHaven_PartlyCloudy_2k.hdr";
            TextureImporter hdrTi = AssetImporter.GetAtPath(hdrPath) as TextureImporter;
            if (hdrTi != null)
            {
                bool hdrChanged = false;
                if (hdrTi.textureShape != TextureImporterShape.TextureCube)
                {
                    hdrTi.textureShape = TextureImporterShape.TextureCube;
                    hdrChanged = true;
                }
                if (hdrTi.maxTextureSize < 2048)
                {
                    hdrTi.maxTextureSize = 2048;
                    hdrChanged = true;
                }
                if (hdrChanged) hdrTi.SaveAndReimport();
            }

            string texDir = "Assets/AbandonedFPSMap/Textures";
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { texDir });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                string file = Path.GetFileName(path);
                bool changed = false;
                if (file.EndsWith("_N_GL.png", StringComparison.OrdinalIgnoreCase))
                {
                    if (ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else if (file.EndsWith("_MS.png", StringComparison.OrdinalIgnoreCase) ||
                         file.EndsWith("_Occ.png", StringComparison.OrdinalIgnoreCase) ||
                         file.EndsWith("_H.png", StringComparison.OrdinalIgnoreCase))
                {
                    if (ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
                    if (ti.alphaIsTransparency) { ti.alphaIsTransparency = false; changed = true; }
                }

                if (ti.maxTextureSize < 2048)
                {
                    ti.maxTextureSize = 2048;
                    changed = true;
                }

                if (changed) ti.SaveAndReimport();
            }
        }

        private static void ApplyParallaxHeightMap(Material mat, Texture2D heightTex, float parallaxScale)
        {
            if (heightTex == null || !mat.HasProperty("_ParallaxMap")) return;
            mat.EnableKeyword("_PARALLAXMAP");
            mat.SetTexture("_ParallaxMap", heightTex);
            mat.SetTextureScale("_ParallaxMap", mat.GetTextureScale("_BaseMap"));
            if (mat.HasProperty("_Parallax")) mat.SetFloat("_Parallax", parallaxScale);
        }

        private static void SetupHDRISkybox(UnityScene scene)
        {
            Cubemap cube = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/AbandonedFPSMap/Textures/PolyHaven_PartlyCloudy_2k.hdr");
            if (cube == null)
            {
                Material fallbackSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/AbandonedFPSMap/Materials/AbandonedOvercastSkybox.mat");
                if (fallbackSky != null) RenderSettings.skybox = fallbackSky;
                return;
            }

            string skyMatPath = "Assets/AbandonedFPSMap/Materials/AbandonedHDRISkybox.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyMatPath);
            Shader cubeShader = Shader.Find("Skybox/Cubemap");
            if (cubeShader == null) return;

            if (skyMat == null)
            {
                skyMat = new Material(cubeShader);
                AssetDatabase.CreateAsset(skyMat, skyMatPath);
            }
            else if (skyMat.shader != cubeShader)
            {
                skyMat.shader = cubeShader;
            }

            skyMat.SetTexture("_Tex", cube);
            skyMat.SetFloat("_Exposure", 1.28f);
            skyMat.SetFloat("_Rotation", 215f);
            skyMat.SetColor("_Tint", new Color(0.68f, 0.70f, 0.72f, 1f));
            EditorUtility.SetDirty(skyMat);

            RenderSettings.skybox = skyMat;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        private static void SetupStaticGIAndLightingSettings(UnityScene scene, GameObject fpsMapRoot)
        {
            string lsPath = "Assets/AbandonedFPSMap/Settings/AbandonedFactory_Lighting.lighting";
            LightingSettings ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null)
            {
                ls = new LightingSettings();
                AssetDatabase.CreateAsset(ls, lsPath);
            }

            ls.bakedGI = true;
            ls.realtimeGI = false;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 4.0f;
            ls.lightmapMaxSize = 1024;
            ls.maxBounces = 2;
            ls.directSampleCount = 16;
            ls.indirectSampleCount = 128;
            ls.ao = true;
            ls.aoMaxDistance = 2.4f;
            ls.aoExponentIndirect = 1.15f;
            ls.aoExponentDirect = 0.55f;
            ls.lightmapCompression = LightmapCompression.NormalQuality;
            EditorUtility.SetDirty(ls);
            Lightmapping.lightingSettings = ls;

            StaticEditorFlags staticFlags = StaticEditorFlags.ContributeGI |
                                            StaticEditorFlags.OccluderStatic |
                                            StaticEditorFlags.OccludeeStatic |
                                            StaticEditorFlags.ReflectionProbeStatic;

            foreach (MeshRenderer mr in fpsMapRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform tr = mr.transform;
                bool skip = false;
                for (Transform cur = tr; cur != null && cur != fpsMapRoot.transform; cur = cur.parent)
                {
                    if (cur.name == "GameplayPickups" || cur.name == "Spawns" || cur.name == "Lights" ||
                        cur.name.IndexOf("VFX", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        cur.name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        cur.name.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        skip = true;
                        break;
                    }
                }
                if (skip) continue;

                GameObjectUtility.SetStaticEditorFlags(mr.gameObject, staticFlags);
                EditorUtility.SetDirty(mr.gameObject);
            }
        }

        private static void ApplyMicroDetailMaps(Material mat, Texture2D detailAlbedo, Texture2D detailNormal, Vector2 scale, float albedoScale, float normalScale)
        {
            if (detailAlbedo == null && detailNormal == null) return;
            mat.EnableKeyword("_DETAIL_MULX2");
            if (detailAlbedo != null && mat.HasProperty("_DetailAlbedoMap"))
            {
                mat.SetTexture("_DetailAlbedoMap", detailAlbedo);
                mat.SetTextureScale("_DetailAlbedoMap", scale);
            }
            if (detailNormal != null && mat.HasProperty("_DetailNormalMap"))
            {
                mat.SetTexture("_DetailNormalMap", detailNormal);
                mat.SetTextureScale("_DetailNormalMap", scale);
            }
            if (mat.HasProperty("_DetailAlbedoMapScale")) mat.SetFloat("_DetailAlbedoMapScale", albedoScale);
            if (mat.HasProperty("_DetailNormalMapScale")) mat.SetFloat("_DetailNormalMapScale", normalScale);
        }

        private static void ConfigurePostProcessingProfile()
        {
            string profilePath = "Assets/AbandonedFPSMap/Settings/AbandonedFactory_VolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            var tonemap = GetOrAddVolumeComp<Tonemapping>(profile);
            tonemap.mode.Override(TonemappingMode.ACES);

            var colorAdj = GetOrAddVolumeComp<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(0.52f);
            colorAdj.contrast.Override(12f);
            colorAdj.saturation.Override(12f);
            colorAdj.colorFilter.Override(Color.white);

            var bloom = GetOrAddVolumeComp<Bloom>(profile);
            bloom.threshold.Override(1.08f);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.65f);
            bloom.highQualityFiltering.Override(true);

            var smh = GetOrAddVolumeComp<ShadowsMidtonesHighlights>(profile);
            smh.shadows.Override(new Vector4(0.96f, 0.98f, 1.0f, 0.05f));
            smh.midtones.Override(new Vector4(1.0f, 0.99f, 0.98f, 0.01f));
            smh.highlights.Override(new Vector4(1.02f, 1.0f, 0.96f, 0.01f));

            var vignette = GetOrAddVolumeComp<Vignette>(profile);
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.38f);

            EditorUtility.SetDirty(profile);
        }

        private static T GetOrAddVolumeComp<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
                return existing;

            T comp = profile.Add<T>(true);
            comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
            EditorUtility.SetDirty(profile);
            return comp;
        }

        private static void EnsureSSAOFeature(string rendererPath, float intensity, float radius)
        {
            var rData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rData == null) return;

            foreach (var feat in rData.rendererFeatures)
            {
                if (feat != null && feat.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                {
                    if (!feat.isActive)
                    {
                        feat.SetActive(true);
                        EditorUtility.SetDirty(feat);
                        EditorUtility.SetDirty(rData);
                    }
                    return;
                }
            }

            Type ssaoType = Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
            if (ssaoType == null) return;

            var ssao = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
            if (ssao == null) return;

            ssao.name = "ScreenSpaceAmbientOcclusion";
            ssao.SetActive(true);
            SerializedObject soSsao = new SerializedObject(ssao);
            SerializedProperty settings = soSsao.FindProperty("m_Settings");
            if (settings != null)
            {
                var pInt = settings.FindPropertyRelative("Intensity");
                if (pInt != null) pInt.floatValue = intensity;
                var pRad = settings.FindPropertyRelative("Radius");
                if (pRad != null) pRad.floatValue = radius;
                var pDown = settings.FindPropertyRelative("Downsample");
                if (pDown != null) pDown.boolValue = true;
                soSsao.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.AddObjectToAsset(ssao, rData);
            rData.rendererFeatures.Add(ssao);
            EditorUtility.SetDirty(rData);
        }

        private static void SetAllTexScale(Material mat, Vector2 scale)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", scale);
            if (mat.HasProperty("_BumpMap")) mat.SetTextureScale("_BumpMap", scale);
            if (mat.HasProperty("_MetallicGlossMap")) mat.SetTextureScale("_MetallicGlossMap", scale);
            if (mat.HasProperty("_OcclusionMap")) mat.SetTextureScale("_OcclusionMap", scale);
        }

        private static void ConfigureSceneMap(Gameplay gameplay)
        {
            SceneMap sceneMap = gameplay.GetComponentInChildren<SceneMap>(true);
            if (sceneMap == null)
                return;

            sceneMap.transform.position = Vector3.zero;
            SerializedObject soMap = new SerializedObject(sceneMap);
            SerializedProperty dims = soMap.FindProperty("_worldDimensions");
            if (dims != null)
            {
                dims.vector2IntValue = new Vector2Int(260, 260);
            }
            SerializedProperty res = soMap.FindProperty("_prefferedResolution");
            if (res != null)
            {
                res.intValue = 1024;
            }
            soMap.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sceneMap);
        }

        private static void ConfigureNetworkGame(Gameplay gameplay, ShrinkingArea shrinkingArea)
        {
            NetworkGame ng = gameplay.GetComponentInChildren<NetworkGame>(true);
            if (ng == null)
                return;

            SerializedObject soNg = new SerializedObject(ng);
            SerializedProperty spArea = soNg.FindProperty("_shrinkingArea");
            if (spArea != null && shrinkingArea != null)
            {
                spArea.objectReferenceValue = shrinkingArea;
            }
            SerializedProperty spMaxBoxes = soNg.FindProperty("_maxItemBoxes");
            if (spMaxBoxes != null && spMaxBoxes.intValue <= 0)
            {
                spMaxBoxes.intValue = 500;
            }
            soNg.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(ng);
        }

        private static void SetupSpawnPoints(UnityScene scene, Transform fpsMapRoot)
        {
            PhysicsScene phys = scene.GetPhysicsScene();
            Transform spawnsFolder = FindOrCreateChild(fpsMapRoot, "Spawns");

            // Attach TPSBR.SpawnPoint to all existing PlayerStart_* nodes
            int existingCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name.StartsWith("PlayerStart", StringComparison.OrdinalIgnoreCase))
                    {
                        var sp = tr.GetComponent<SpawnPoint>();
                        if (sp == null)
                        {
                            sp = tr.gameObject.AddComponent<SpawnPoint>();
                        }
                        sp.SpawnEnabled = true;

                        Vector3 p = tr.position;
                        if (TryFindGroundY(phys, p, out float gy))
                        {
                            tr.position = new Vector3(p.x, gy + 0.1f, p.z);
                        }
                        EditorUtility.SetDirty(tr.gameObject);
                        existingCount++;
                    }
                }
            }

            // Add 6 well-spaced interior/alley tactical SpawnPoints if not already created
            Vector3[] extraCoords = new Vector3[]
            {
                new Vector3(-16.0f, 1.0f, -8.0f), // Left warehouse south
                new Vector3(-16.0f, 1.0f,  8.0f), // Left warehouse north
                new Vector3( 17.0f, 1.0f, -8.0f), // Right warehouse south
                new Vector3( 17.0f, 1.0f,  8.0f), // Right warehouse north
                new Vector3( -1.5f, 1.0f, -4.0f), // Central alley south
                new Vector3(  2.5f, 1.0f, 10.0f), // Central alley north
            };

            for (int i = 0; i < extraCoords.Length; i++)
            {
                string extraName = $"PlayerStart_Tactical_{i + 1}";
                Transform existingExtra = spawnsFolder.Find(extraName);
                if (existingExtra != null)
                    continue;

                GameObject go = new GameObject(extraName);
                go.tag = "Respawn";
                go.transform.SetParent(spawnsFolder, false);
                Vector3 pos = extraCoords[i];
                if (TryFindGroundY(phys, pos, out float gy))
                {
                    pos.y = gy + 0.1f;
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(Vector3.zero - new Vector3(pos.x, 0f, pos.z), Vector3.up);

                var sp = go.AddComponent<SpawnPoint>();
                sp.SpawnEnabled = true;
                existingCount++;
            }

            Debug.Log($"[AbandonedFPSMap] Configured {existingCount} TPSBR.SpawnPoint components.");
        }

        private static void SetupGameplayPickups(UnityScene scene, Transform fpsMapRoot)
        {
            Transform oldFolder = fpsMapRoot.Find("GameplayPickups");
            if (oldFolder != null)
            {
                UnityEngine.Object.DestroyImmediate(oldFolder.gameObject);
            }

            GameObject pickupsRoot = new GameObject("GameplayPickups");
            pickupsRoot.transform.SetParent(fpsMapRoot, false);
            PhysicsScene phys = scene.GetPhysicsScene();

            // 12 ItemBoxes distributed across warehouses, alley, rail yard, silos, gates (essential for Battle Royale & loot)
            Vector3[] boxPositions = new Vector3[]
            {
                new Vector3(-16.0f, 1.0f,   0.0f),
                new Vector3(-16.0f, 1.0f, -15.0f),
                new Vector3( 17.0f, 1.0f,   0.0f),
                new Vector3( 17.0f, 1.0f,  15.0f),
                new Vector3(  0.5f, 1.0f,   2.0f),
                new Vector3(  4.0f, 1.0f, -14.0f),
                new Vector3(-55.0f, 1.0f, -10.0f),
                new Vector3(-58.0f, 1.0f,  18.0f),
                new Vector3( 48.0f, 1.0f, -12.0f),
                new Vector3( 52.0f, 1.0f,  18.0f),
                new Vector3( -2.0f, 1.0f, -52.0f),
                new Vector3(  1.5f, 1.0f,  52.0f),
            };
            SpawnGroundedPrefabs(scene, phys, ItemBoxPrefabPath, boxPositions, pickupsRoot.transform, "ItemBox");

            // Health Pickups
            Vector3[] healthPositions = new Vector3[]
            {
                new Vector3(-14.0f, 1.0f,  12.0f),
                new Vector3( 15.0f, 1.0f, -12.0f),
                new Vector3(-48.0f, 1.0f, -35.0f),
                new Vector3( 45.0f, 1.0f,  35.0f),
            };
            SpawnGroundedPrefabs(scene, phys, HealthPickupPrefabPath, healthPositions, pickupsRoot.transform, "HealthPickup");

            // Shield Pickups
            Vector3[] shieldPositions = new Vector3[]
            {
                new Vector3(-18.0f, 1.0f, -10.0f),
                new Vector3( 19.0f, 1.0f,  10.0f),
                new Vector3(  0.0f, 1.0f, -32.0f),
                new Vector3(  0.0f, 1.0f,  32.0f),
            };
            SpawnGroundedPrefabs(scene, phys, ShieldPickupPrefabPath, shieldPositions, pickupsRoot.transform, "ShieldPickup");

            // Jetpack Fuel Pickups
            Vector3[] fuelPositions = new Vector3[]
            {
                new Vector3(  8.0f, 1.0f,  16.0f),
                new Vector3( -8.0f, 1.0f, -16.0f),
                new Vector3(-45.0f, 1.0f,   5.0f),
                new Vector3( 44.0f, 1.0f,  -5.0f),
            };
            SpawnGroundedPrefabs(scene, phys, FuelPickupPrefabPath, fuelPositions, pickupsRoot.transform, "FuelPickup");

            // Ammo Pickups
            Vector3[] rifleAmmo = new Vector3[]
            {
                new Vector3(-12.5f, 1.0f,  2.5f),
                new Vector3( 13.5f, 1.0f, -2.5f),
            };
            SpawnGroundedPrefabs(scene, phys, RifleAmmoPrefabPath, rifleAmmo, pickupsRoot.transform, "RifleAmmo");

            Vector3[] pistolAmmo = new Vector3[]
            {
                new Vector3(-2.5f, 1.0f, -20.0f),
                new Vector3( 2.5f, 1.0f,  20.0f),
            };
            SpawnGroundedPrefabs(scene, phys, PistolAmmoPrefabPath, pistolAmmo, pickupsRoot.transform, "PistolAmmo");

            // Explosive Barrels for tactical cover fights
            Vector3[] barrelPositions = new Vector3[]
            {
                new Vector3( -4.5f, 1.0f,   6.5f),
                new Vector3(  3.2f, 1.0f,  -6.5f),
                new Vector3(-14.5f, 1.0f, -21.0f),
                new Vector3( 15.5f, 1.0f,  21.0f),
            };
            SpawnGroundedPrefabs(scene, phys, ExplosiveBarrelPrefabPath, barrelPositions, pickupsRoot.transform, "ExplosiveBarrel");
        }

        private static void SpawnGroundedPrefabs(UnityScene scene, PhysicsScene phys, string prefabPath, Vector3[] coords, Transform parent, string prefix)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
                return;

            for (int i = 0; i < coords.Length; i++)
            {
                GameObject inst = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
                if (inst == null)
                    continue;

                inst.name = $"{prefix}_{i + 1}";
                inst.transform.SetParent(parent, false);

                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.Euler(0f, (i * 55f) % 360f, 0f);

                float minOffsetY = 0f;
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.bounds.min.y < minOffsetY)
                        minOffsetY = r.bounds.min.y;
                }

                Vector3 pos = coords[i];
                if (TryFindGroundY(phys, pos, out float gy))
                {
                    pos.y = gy + Mathf.Max(0.02f, -minOffsetY + 0.01f);
                }
                inst.transform.position = pos;
            }
        }

        private static void OptimizeLighting(UnityScene scene)
        {
            int additionalShadowCount = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ReflectionProbe rp in root.GetComponentsInChildren<ReflectionProbe>(true))
                {
                    rp.resolution = 256;
                    rp.intensity = 0.55f;
                    rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                    rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
                    EditorUtility.SetDirty(rp);
                }

                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Directional)
                        continue;

                    if (l.shadows != LightShadows.None)
                    {
                        if (additionalShadowCount < 4)
                        {
                            additionalShadowCount++;
                        }
                        else
                        {
                            l.shadows = LightShadows.None;
                            EditorUtility.SetDirty(l);
                        }
                    }
                }
            }
        }

        private static void BakeNavMesh(GameObject fpsMapRoot)
        {
            NavMeshSurface surface = fpsMapRoot.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = fpsMapRoot.AddComponent<NavMeshSurface>();
            }

            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry    = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask      = 1 << 0; // Default environment layer only
            surface.agentTypeID    = 0;

            surface.BuildNavMesh();
            EditorUtility.SetDirty(surface);
            Debug.Log("[AbandonedFPSMap] Baked NavMeshSurface cleanly for AI Bot navigation.");
        }

        public static void RegisterBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => string.Equals(s.path, ScenePath, StringComparison.OrdinalIgnoreCase)))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log("[AbandonedFPSMap] Registered in EditorBuildSettings: " + ScenePath);
            }
        }

        public static void RegisterMapSettings()
        {
            if (!File.Exists(MapSettingsAssetPath))
                return;

            string content = File.ReadAllText(MapSettingsAssetPath);
            if (content.Contains("Map.AbandonedFactoryFPS"))
                return;

            string newEntry =
@"  - _id: Map.AbandonedFactoryFPS
    _scenePath: Scenes/AbandonedFactoryFPS
    _displayName: Abandoned Factory (UE5 FPS)
    _description: Tactical abandoned industrial factory arena with twin warehouses, central alley, rail yard, silos, volumetric fog, and baked NavMesh for multiplayer PvP & AI Bots.
    _image: {fileID: 21300000, guid: 9654187ce0e77ad4fbd5cdbfbf55a8a0, type: 3}
    _recommendedPlayers: 8
    _maxPlayers: 8
    _showInMapSelection: 1
";
            int idx = content.IndexOf("  _maps:\n");
            if (idx < 0) idx = content.IndexOf("  _maps:\r\n");
            if (idx >= 0)
            {
                int insertPos = content.IndexOf('\n', idx) + 1;
                content = content.Insert(insertPos, newEntry);
                File.WriteAllText(MapSettingsAssetPath, content);
                AssetDatabase.ImportAsset(MapSettingsAssetPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[AbandonedFPSMap] Registered Map.AbandonedFactoryFPS in MapSettings.asset");
            }
        }

        private static bool TryFindGroundY(PhysicsScene phys, Vector3 approxPos, out float groundY)
        {
            // Raycast from inside ground/warehouse interior height first (2.6m) so roofs & skybridges aren't hit
            Vector3 lowOrigin = new Vector3(approxPos.x, 2.6f, approxPos.z);
            if (phys.Raycast(lowOrigin, Vector3.down, out RaycastHit hit, 6f, 1 << 0, QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                return true;
            }
            Vector3 highOrigin = new Vector3(approxPos.x, approxPos.y + 8f, approxPos.z);
            if (phys.Raycast(highOrigin, Vector3.down, out RaycastHit highHit, 25f, 1 << 0, QueryTriggerInteraction.Ignore))
            {
                groundY = highHit.point.y;
                return true;
            }
            groundY = 0.05f;
            return false;
        }

        private static T FindFirstInScene<T>(UnityScene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T comp = root.GetComponentInChildren<T>(true);
                if (comp != null)
                    return comp;
            }
            return null;
        }

        private static GameObject FindRootByName(UnityScene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }
            return null;
        }

        private static Light FindSunLight(UnityScene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light l in root.GetComponentsInChildren<Light>(true))
                {
                    if (l.type == LightType.Directional)
                        return l;
                }
            }
            return null;
        }

        private static Transform FindOrCreateChild(Transform parent, string childName)
        {
            Transform found = parent.Find(childName);
            if (found != null)
                return found;

            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void SetFloatIfExists(SerializedObject so, string propName, float val)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.floatValue = val;
            }
        }
    }
}
