using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AbandonedFPSMap.Editor
{
    public static class AbandonedFPSMapBuilder
    {
        private const string RootAssetPath = "Assets/AbandonedFPSMap";
        private const string JsonAssetPath = RootAssetPath + "/Data/unreal_map_export.json";
        private const string MeshesAssetPath = RootAssetPath + "/Meshes";
        private const string TexturesAssetPath = RootAssetPath + "/Textures";
        private const string MaterialsAssetPath = RootAssetPath + "/Materials";
        private const string ShadersAssetPath = RootAssetPath + "/Shaders";
        private const string SettingsAssetPath = RootAssetPath + "/Settings";
        private const string SceneSavePath = "Assets/Scenes/AbandonedFactoryFPS.unity";

        [MenuItem("Tools/Abandoned FPS Map/Build Complete Abandoned Factory Scene")]
        public static void BuildAll()
        {
            if (!File.Exists(JsonAssetPath))
            {
                Debug.LogError("[AbandonedFPSMap] Missing export JSON at: " + JsonAssetPath);
                return;
            }

            Directory.CreateDirectory(MaterialsAssetPath);
            Directory.CreateDirectory(SettingsAssetPath);
            Directory.CreateDirectory("Assets/Scenes");

            JObject exp = JObject.Parse(File.ReadAllText(JsonAssetPath));

            ConfigureTextures();
            ConfigureModels();
            EnsureSSAOOnUltraRenderer();

            Dictionary<string, Material> mats = CreateAllMaterials(exp["materials"] as JObject);
            Material mistMat = CreateMistMaterial();
            Material beamMat = CreateLightBeamMaterial();
            Material particleSmokeMat = CreateParticleSmokeMaterial();
            Material particleSparkMat = CreateParticleGlowMaterial("VFX_SparkParticle", new Color(1.0f, 0.68f, 0.22f, 1.0f), true);
            Material particleDustMat = CreateParticleGlowMaterial("VFX_DustParticle", new Color(0.88f, 0.90f, 0.84f, 0.42f), false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            BuildScene(exp, mats, mistMat, beamMat, particleSmokeMat, particleSparkMat, particleDustMat);
        }

        private static void ConfigureTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesAssetPath });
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
                         file.EndsWith("_Occ.png", StringComparison.OrdinalIgnoreCase))
                {
                    if (ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
                    if (ti.alphaIsTransparency) { ti.alphaIsTransparency = false; changed = true; }
                }
                else if (file.Equals("T_WeedBlades_A.png", StringComparison.OrdinalIgnoreCase) ||
                         file.Equals("T_BushLeaves_A.png", StringComparison.OrdinalIgnoreCase) ||
                         file.Equals("T_AlleySmoke_A.png", StringComparison.OrdinalIgnoreCase))
                {
                    if (!ti.sRGBTexture) { ti.sRGBTexture = true; changed = true; }
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
                    if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
                }

                if (ti.maxTextureSize != 2048)
                {
                    ti.maxTextureSize = 2048;
                    changed = true;
                }

                if (changed)
                {
                    ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureModels()
        {
            string[] objFiles = Directory.GetFiles(MeshesAssetPath, "*.obj");
            foreach (string obj in objFiles)
            {
                string assetPath = obj.Replace('\\', '/');
                ModelImporter mi = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (mi == null) continue;

                bool changed = false;
                if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    changed = true;
                }
                if (mi.importNormals != ModelImporterNormals.Import)
                {
                    mi.importNormals = ModelImporterNormals.Import;
                    changed = true;
                }
                if (mi.importTangents != ModelImporterTangents.CalculateMikk)
                {
                    mi.importTangents = ModelImporterTangents.CalculateMikk;
                    changed = true;
                }
                if (!mi.generateSecondaryUV)
                {
                    mi.generateSecondaryUV = true;
                    changed = true;
                }
                if (Math.Abs(mi.globalScale - 1.0f) > 0.0001f)
                {
                    mi.globalScale = 1.0f;
                    changed = true;
                }

                if (changed)
                {
                    mi.SaveAndReimport();
                }
            }
        }

        private static Texture2D LoadTex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesAssetPath}/{name}.png");
        }

        private static Dictionary<string, Material> CreateAllMaterials(JObject materialsJson)
        {
            var dict = new Dictionary<string, Material>();
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[AbandonedFPSMap] Universal Render Pipeline/Lit shader not found!");
                return dict;
            }

            foreach (var prop in materialsJson.Properties())
            {
                string matName = prop.Name;
                JObject info = prop.Value as JObject;
                JObject texs = info["tex"] as JObject;
                JObject scalars = info["scalar"] as JObject;
                JObject vectors = info["vector"] as JObject;

                string matPath = $"{MaterialsAssetPath}/{matName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = urpLit;
                }

                // Clear emission by default
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");

                if (matName == "MI_AmberBulkheadGlow" || matName == "MI_FluorescentGlow" || matName == "MI_MonitorGlow")
                {
                    string scr = texs["ScreenTex"]?.ToString();
                    Texture2D st = LoadTex(scr);
                    JObject em = vectors["EmissiveColor"] as JObject;
                    Color ec = new Color(
                        em["r"].Value<float>(),
                        em["g"].Value<float>(),
                        em["b"].Value<float>(),
                        1.0f
                    );
                    mat.SetTexture("_BaseMap", st);
                    mat.SetColor("_BaseColor", new Color(0.18f, 0.18f, 0.18f, 1.0f));
                    mat.SetFloat("_Smoothness", 0.35f);
                    mat.SetFloat("_Metallic", 0.1f);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetTexture("_EmissionMap", st);
                    mat.SetColor("_EmissionColor", ec);
                }
                else if (matName == "MI_FoliageBush" || matName == "MI_FoliageVine" || matName == "MI_FoliageWeed")
                {
                    string ft = texs["FoliageTex"]?.ToString();
                    Texture2D ftex = LoadTex(ft);
                    JObject tint = vectors["TintColor"] as JObject;
                    Color c = new Color(tint["r"].Value<float>(), tint["g"].Value<float>(), tint["b"].Value<float>(), 1.0f);

                    mat.SetTexture("_BaseMap", ftex);
                    mat.SetColor("_BaseColor", c);
                    mat.SetFloat("_Surface", 0.0f);
                    mat.SetFloat("_AlphaClip", 1.0f);
                    mat.SetFloat("_Cutoff", 0.35f);
                    mat.SetFloat("_Cull", 0.0f); // Double-sided
                    mat.SetFloat("_Smoothness", 0.14f);
                    mat.SetFloat("_Metallic", 0.0f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                }
                else if (matName == "MI_WindowGlass")
                {
                    Texture2D bt = LoadTex(texs["BaseColorTex"]?.ToString());
                    mat.SetTexture("_BaseMap", bt);
                    mat.SetColor("_BaseColor", new Color(0.28f, 0.34f, 0.40f, 0.42f));
                    mat.SetFloat("_Surface", 1.0f); // Transparent
                    mat.SetFloat("_Blend", 0.0f);   // Alpha
                    mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.SetFloat("_Metallic", 0.25f);
                    mat.SetFloat("_Smoothness", 0.85f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = (int)RenderQueue.Transparent;
                }
                else
                {
                    string bc = texs["BaseColorTex"]?.ToString();
                    string nm = texs["NormalTex"]?.ToString();
                    string orm = texs["ORM_Tex"]?.ToString();

                    Texture2D baseTex = LoadTex(bc);
                    Texture2D normTex = string.IsNullOrEmpty(nm) ? null : LoadTex(nm + "_GL");
                    Texture2D occTex = string.IsNullOrEmpty(orm) ? null : LoadTex(orm + "_Occ");
                    Texture2D msTex = LoadTex(matName + "_MS");

                    float tiling = scalars["UVTiling"] != null ? scalars["UVTiling"].Value<float>() : 1.0f;
                    JObject tint = vectors["TintColor"] as JObject;
                    float tr = tint != null ? tint["r"].Value<float>() : 1.0f;
                    float tg = tint != null ? tint["g"].Value<float>() : 1.0f;
                    float tb = tint != null ? tint["b"].Value<float>() : 1.0f;

                    mat.SetTexture("_BaseMap", baseTex);
                    mat.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));

                    if (matName == "MI_HazardYellow")
                    {
                        mat.SetColor("_BaseColor", new Color(1.0f, 0.72f, 0.08f, 1.0f));
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", new Color(0.22f, 0.14f, 0.01f, 1.0f));
                    }
                    else
                    {
                        mat.SetColor("_BaseColor", new Color(Mathf.Min(1.0f, tr), Mathf.Min(1.0f, tg), Mathf.Min(1.0f, tb), 1.0f));
                    }

                    if (normTex != null)
                    {
                        mat.SetTexture("_BumpMap", normTex);
                        mat.SetTextureScale("_BumpMap", new Vector2(tiling, tiling));
                        mat.SetFloat("_BumpScale", 1.0f);
                        mat.EnableKeyword("_NORMALMAP");
                    }

                    if (msTex != null)
                    {
                        mat.SetTexture("_MetallicGlossMap", msTex);
                        mat.SetTextureScale("_MetallicGlossMap", new Vector2(tiling, tiling));
                        mat.SetFloat("_Metallic", 1.0f);
                        mat.SetFloat("_Smoothness", 1.0f);
                        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    }

                    if (occTex != null)
                    {
                        mat.SetTexture("_OcclusionMap", occTex);
                        mat.SetTextureScale("_OcclusionMap", new Vector2(tiling, tiling));
                        mat.SetFloat("_OcclusionStrength", 0.85f);
                    }

                    mat.SetFloat("_Surface", 0.0f);
                    mat.SetFloat("_Cull", 2.0f);
                    mat.renderQueue = (int)RenderQueue.Geometry;
                }

                EditorUtility.SetDirty(mat);
                dict[matName] = mat;
            }

            return dict;
        }

        private static Material CreateOvercastSkyboxMaterial()
        {
            Shader skyShader = Shader.Find("AbandonedFPSMap/AbandonedCloudSkyURP");
            if (skyShader == null) skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return null;

            string skyPath = $"{MaterialsAssetPath}/AbandonedOvercastSkybox.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, skyPath);
            }
            else mat.shader = skyShader;

            if (skyShader.name == "AbandonedFPSMap/AbandonedCloudSkyURP")
            {
                mat.SetColor("_SkyZenithColor", new Color(0.20f, 0.36f, 0.58f, 1.0f));
                mat.SetColor("_SkyHorizonColor", new Color(0.58f, 0.64f, 0.70f, 1.0f));
                mat.SetColor("_GroundColor", new Color(0.48f, 0.52f, 0.54f, 1.0f));
                mat.SetColor("_CloudLitColor", new Color(0.97f, 0.98f, 1.0f, 1.0f));
                mat.SetColor("_CloudShadowColor", new Color(0.42f, 0.48f, 0.55f, 1.0f));
                mat.SetColor("_SunColor", new Color(1.0f, 0.94f, 0.82f, 1.0f));
                mat.SetFloat("_CloudCoverage", 0.54f);
                mat.SetFloat("_CloudSoftness", 0.22f);
                mat.SetFloat("_CloudScale", 1.15f);
                mat.SetVector("_WindSpeed", new Vector4(0.008f, 0.004f, 0f, 0f));
                mat.SetFloat("_Exposure", 1.18f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateLightBeamMaterial()
        {
            string matPath = $"{MaterialsAssetPath}/M_VolumetricLightBeam.mat";
            Shader sh = Shader.Find("AbandonedFPSMap/AbandonedLightBeamURP");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else mat.shader = sh;

            mat.SetColor("_BaseColor", new Color(1.0f, 0.88f, 0.66f, 0.13f));
            if (mat.HasProperty("_FresnelPower")) mat.SetFloat("_FresnelPower", 2.4f);
            if (mat.HasProperty("_FadeStart")) mat.SetFloat("_FadeStart", 1.0f);
            if (mat.HasProperty("_FadeEnd")) mat.SetFloat("_FadeEnd", 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureSSAOOnUltraRenderer()
        {
            try
            {
                var rData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/TPSBR/Resources/Settings/URP/Renderer_04_Ultra.asset");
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
                AssetDatabase.AddObjectToAsset(ssao, rData);
                rData.rendererFeatures.Add(ssao);
                rData.SetDirty();
                EditorUtility.SetDirty(rData);
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AbandonedFPSMap] SSAO setup skipped: " + ex.Message);
            }
        }

        private static Material CreateMistMaterial()
        {
            string matPath = $"{MaterialsAssetPath}/M_AlleySmoke.mat";
            Shader mistShader = Shader.Find("AbandonedFPSMap/AbandonedMistURP");
            if (mistShader == null)
            {
                mistShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(mistShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = mistShader;
            }

            Texture2D smokeTex = LoadTex("T_AlleySmoke_A");
            mat.SetTexture("_BaseMap", smokeTex);
            mat.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.82f, 0.36f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleSmokeMaterial()
        {
            string matPath = $"{MaterialsAssetPath}/VFX_SmokeParticle.mat";
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else mat.shader = sh;

            mat.SetTexture("_BaseMap", LoadTex("T_AlleySmoke_A"));
            mat.SetColor("_BaseColor", new Color(0.78f, 0.80f, 0.84f, 0.22f));
            mat.SetFloat("_Surface", 1.0f);
            mat.SetFloat("_Blend", 0.0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleGlowMaterial(string name, Color color, bool additive)
        {
            string matPath = $"{MaterialsAssetPath}/{name}.mat";
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else mat.shader = sh;

            mat.SetTexture("_BaseMap", LoadTex("T_AlleySmoke_A"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1.0f);
            mat.SetFloat("_Blend", additive ? 2.0f : 0.0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            if (additive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 2.5f);
            }
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Vector3 UeToUnityPos(JToken loc)
        {
            float x = loc["x"].Value<float>();
            float y = loc["y"].Value<float>();
            float z = loc["z"].Value<float>();
            return new Vector3(y * 0.01f, z * 0.01f, x * 0.01f);
        }

        private static Quaternion UeToUnityRot(JToken rot)
        {
            float pitch = rot["pitch"].Value<float>();
            float yaw = rot["yaw"].Value<float>();
            float roll = rot["roll"].Value<float>();
            return Quaternion.Euler(-pitch, yaw, -roll);
        }

        private static Vector3 UeToUnityScale(JToken sc)
        {
            float sx = sc["x"].Value<float>();
            float sy = sc["y"].Value<float>();
            float sz = sc["z"].Value<float>();
            return new Vector3(sy, sz, sx);
        }

        private static Transform GetOrCreateFolder(Dictionary<string, Transform> cache, Transform root, string folderPath)
        {
            if (cache.TryGetValue(folderPath, out Transform found)) return found;
            string sub = folderPath.Replace("FPSMap/", "").Replace("FPSMap", "");
            if (string.IsNullOrEmpty(sub))
            {
                cache[folderPath] = root;
                return root;
            }
            GameObject go = new GameObject(sub);
            go.transform.SetParent(root, false);
            cache[folderPath] = go.transform;
            return go.transform;
        }

        private static void BuildScene(
            JObject exp,
            Dictionary<string, Material> mats,
            Material mistMat,
            Material beamMat,
            Material smokeParticleMat,
            Material sparkParticleMat,
            Material dustParticleMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject mapRoot = new GameObject("FPSMap");
            var folders = new Dictionary<string, Transform>();

            JObject meshMats = exp["mesh_mats"] as JObject;
            JArray actors = exp["actors"] as JArray;

            // Cache loaded mesh prefabs & Mesh assets
            var meshCache = new Dictionary<string, UnityEngine.Mesh>();

            int spawnedMeshes = 0;
            int spawnedLights = 0;
            int spawnedSpawns = 0;

            foreach (JObject actor in actors)
            {
                string label = actor["label"].ToString();
                string folder = actor["folder"].ToString();
                string cls = actor["class"]?.ToString() ?? "";
                string meshName = actor["mesh"]?.ToString() ?? "";
                string meshRef = actor["mesh_ref"]?.ToString() ?? "";

                Transform parent = GetOrCreateFolder(folders, mapRoot.transform, folder);
                Vector3 pos = UeToUnityPos(actor["loc"]);
                Quaternion rot = UeToUnityRot(actor["rot"]);
                Vector3 scl = UeToUnityScale(actor["scale"]);

                // 1. Atmosphere Mist Plane
                if (meshRef == "/Engine/BasicShapes/Plane.Plane")
                {
                    GameObject mistGo = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    mistGo.name = label;
                    mistGo.transform.SetParent(parent, false);
                    mistGo.transform.localPosition = pos;
                    mistGo.transform.localRotation = rot;
                    mistGo.transform.localScale = scl * 0.1f;

                    var col = mistGo.GetComponent<Collider>();
                    if (col != null) UnityEngine.Object.DestroyImmediate(col);
                    var mr = mistGo.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = mistMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    continue;
                }

                // 2. Lights (Point / Spot)
                if (folder == "FPSMap/Lighting")
                {
                    if (cls.Contains("SphereReflectionCapture")) continue;

                    JObject lp = actor["light"] as JObject;
                    if (lp == null) continue;

                    float ueInt = lp["Intensity"] != null ? lp["Intensity"].Value<float>() : 0f;
                    if (ueInt <= 0.5f) continue; // Keep turned-off abandoned lights off

                    bool isSpot = actor["is_spot"] != null && actor["is_spot"].Value<bool>();
                    float attRadiusCm = lp["AttenuationRadius"] != null ? lp["AttenuationRadius"].Value<float>() : 1500f;
                    JObject lc = lp["LightColor"] as JObject;
                    Color lcol = lc != null
                        ? new Color(lc["r"].Value<float>(), lc["g"].Value<float>(), lc["b"].Value<float>(), 1f)
                        : Color.white;

                    GameObject lgo = new GameObject(label);
                    lgo.transform.SetParent(parent, false);
                    lgo.transform.localPosition = pos;
                    lgo.transform.localRotation = rot;

                    Light ul = lgo.AddComponent<Light>();
                    ul.color = lcol;
                    ul.range = Mathf.Max(2.0f, attRadiusCm * 0.01f);

                    if (isSpot)
                    {
                        ul.type = LightType.Spot;
                        float outer = lp["OuterConeAngle"] != null ? lp["OuterConeAngle"].Value<float>() : 32f;
                        float inner = lp["InnerConeAngle"] != null ? lp["InnerConeAngle"].Value<float>() : 14f;
                        ul.spotAngle = Mathf.Clamp(outer * 2.0f, 10f, 140f);
                        ul.innerSpotAngle = Mathf.Clamp(inner * 2.0f, 5f, ul.spotAngle);
                        ul.intensity = Mathf.Clamp(ueInt * 0.16f, 25f, 1450f);
                        ul.color = new Color(1.0f, 0.94f, 0.80f, 1f);
                        ul.shadows = LightShadows.Soft;
                    }
                    else
                    {
                        ul.type = LightType.Point;
                        if (label.Contains("FrontBay") || label.Contains("FrontDoor"))
                        {
                            ul.intensity = 135f;
                            ul.range = Mathf.Max(18f, ul.range);
                            ul.color = new Color(1.0f, 0.80f, 0.50f, 1f);
                            ul.shadows = LightShadows.Soft;
                        }
                        else
                        {
                            ul.intensity = Mathf.Clamp(ueInt * 0.085f, 8f, 120f);
                            ul.shadows = ueInt >= 800f && spawnedLights < 6 ? LightShadows.Soft : LightShadows.None;
                        }

                        if (label.Contains("RightWh_FrontDoor") || label.Contains("Mid") || label.Contains("Garage"))
                        {
                            var flk = lgo.AddComponent<global::AbandonedFPSMap.AbandonedFlickerLight>();
                            flk.baseIntensity = ul.intensity;
                            flk.randomSeed = spawnedLights * 2.13f + 0.7f;
                        }
                    }

                    spawnedLights++;
                    continue;
                }

                // 3. Spawns
                if (folder == "FPSMap/Spawns" || label.StartsWith("PlayerStart"))
                {
                    GameObject sp = new GameObject(label);
                    sp.transform.SetParent(parent, false);
                    sp.transform.localPosition = pos;
                    sp.transform.localRotation = rot;
                    sp.tag = "Respawn";
                    spawnedSpawns++;
                    continue;
                }

                // 4. StaticMeshActors
                if (string.IsNullOrEmpty(meshName)) continue;

                if (!meshCache.TryGetValue(meshName, out UnityEngine.Mesh uMesh))
                {
                    uMesh = AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>($"{MeshesAssetPath}/{meshName}.obj");
                    meshCache[meshName] = uMesh;
                }
                if (uMesh == null)
                {
                    Debug.LogWarning("[AbandonedFPSMap] Missing Unity mesh for: " + meshName);
                    continue;
                }

                GameObject go = new GameObject(label);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = rot;
                go.transform.localScale = scl;

                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = uMesh;

                MeshRenderer renderer = go.AddComponent<MeshRenderer>();

                // Assign exact slot materials + any per-actor OverrideMaterials
                JArray slotList = meshMats[meshName] as JArray;
                JArray ovrList = actor["ovr"] as JArray;
                Material[] assigned = new Material[uMesh.subMeshCount];
                for (int i = 0; i < uMesh.subMeshCount; i++)
                {
                    string mName = (slotList != null && i < slotList.Count) ? slotList[i]["mat"].ToString() : "MI_Concrete";
                    if (ovrList != null && i < ovrList.Count)
                    {
                        string ovr = ovrList[i]?.ToString();
                        if (!string.IsNullOrEmpty(ovr)) mName = ovr;
                    }
                    if (!mats.TryGetValue(mName, out Material resolved))
                    {
                        mats.TryGetValue("MI_Concrete", out resolved);
                    }
                    assigned[i] = resolved;
                }
                renderer.sharedMaterials = assigned;

                // Colliders: exclude foliage bushes/weeds/vines & mist so FPS movement never snags
                bool isFoliageNoCol = (meshName == "SM_WeedCluster" || meshName == "SM_OvergrownBush" || meshName == "SM_VineClump");
                if (meshName == "SM_IndustrialTree")
                {
                    CapsuleCollider cap = go.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0f, 1.8f, 0f);
                    cap.radius = 0.25f;
                    cap.height = 3.6f;
                }
                else if (!isFoliageNoCol)
                {
                    MeshCollider mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = uMesh;
                }

                // Mark static flags for occlusion/batching
                if (!isFoliageNoCol)
                {
                    GameObjectUtility.SetStaticEditorFlags(
                        go,
                        StaticEditorFlags.BatchingStatic |
                        StaticEditorFlags.OccluderStatic |
                        StaticEditorFlags.OccludeeStatic
                    );
                }

                spawnedMeshes++;
            }

            // 5. Directional Sun Light (Matching Unreal pitch=-36, yaw=-128)
            Transform lightingFolder = GetOrCreateFolder(folders, mapRoot.transform, "FPSMap/Lighting");
            GameObject sunGo = new GameObject("DirectionalSun_OvercastAbandoned");
            sunGo.transform.SetParent(lightingFolder, false);
            sunGo.transform.localRotation = Quaternion.Euler(36f, -128f, 0f);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.96f, 0.91f);
            sun.intensity = 2.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;

            // 6. Overcast Cloud Skybox, Environment Sky, Ambient & Exponential Abandoned Fog
            Material skyMat = CreateOvercastSkyboxMaterial();
            if (skyMat != null) RenderSettings.skybox = skyMat;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.70f, 0.77f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.50f, 0.49f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.24f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.57f, 0.61f, 0.64f);
            RenderSettings.fogDensity = 0.0044f;
            DynamicGI.UpdateEnvironment();

            // 7. Reflection Probes for Wet Puddles & Rusted Industrial Metals
            CreateReflectionProbe(lightingFolder, "ReflectionProbe_CentralAlley", new Vector3(0f, 3.5f, 0f), new Vector3(45f, 18f, 55f));
            CreateReflectionProbe(lightingFolder, "ReflectionProbe_LeftWarehouse", new Vector3(-16f, 4.0f, 0f), new Vector3(22f, 12f, 36f));
            CreateReflectionProbe(lightingFolder, "ReflectionProbe_RightWarehouse", new Vector3(17f, 4.0f, 0f), new Vector3(22f, 12f, 36f));
            CreateReflectionProbe(lightingFolder, "ReflectionProbe_WestRailYard", new Vector3(-61f, 4.5f, -10f), new Vector3(36f, 16f, 90f));
            CreateReflectionProbe(lightingFolder, "ReflectionProbe_EastSiloYard", new Vector3(52f, 5.0f, 0f), new Vector3(30f, 18f, 90f));

            // 8. Volumetric VFX Particle Systems & Light Beams
            Transform vfxFolder = GetOrCreateFolder(folders, mapRoot.transform, "FPSMap/VFX");
            CreateGroundMistVFX(vfxFolder, "VFX_AlleyDriftingFog", new Vector3(2.2f, 0.75f, 12.5f), new Vector3(8f, 0.7f, 14f), smokeParticleMat);
            CreateGroundMistVFX(vfxFolder, "VFX_SouthGateMist", new Vector3(1.5f, 0.75f, -58.0f), new Vector3(14f, 0.7f, 12f), smokeParticleMat);
            CreateGroundMistVFX(vfxFolder, "VFX_WestRailMist", new Vector3(-59.0f, 0.75f, -4.0f), new Vector3(10f, 0.7f, 18f), smokeParticleMat);
            CreateGroundMistVFX(vfxFolder, "VFX_EastSiloMist", new Vector3(51.0f, 0.75f, -6.0f), new Vector3(10f, 0.7f, 16f), smokeParticleMat);
            CreateGroundMistVFX(vfxFolder, "VFX_NorthScrapMist", new Vector3(-3.0f, 0.75f, 63.0f), new Vector3(14f, 0.7f, 12f), smokeParticleMat);

            CreateGeneratorSmokeVFX(vfxFolder, "VFX_SubstationExhaust_1", new Vector3(48.0f, 2.8f, 22.0f), smokeParticleMat);
            CreateGeneratorSmokeVFX(vfxFolder, "VFX_SubstationExhaust_2", new Vector3(54.0f, 2.8f, 28.0f), smokeParticleMat);

            CreateDustMotesVFX(vfxFolder, "VFX_CentralAlleyDust", new Vector3(1.0f, 3.2f, 0f), new Vector3(10f, 4.5f, 26f), dustParticleMat);
            CreateDustMotesVFX(vfxFolder, "VFX_LeftWarehouseDust", new Vector3(-16.0f, 3.2f, 0f), new Vector3(12f, 4.5f, 26f), dustParticleMat);
            CreateDustMotesVFX(vfxFolder, "VFX_RightWarehouseDust", new Vector3(17.0f, 3.2f, 0f), new Vector3(12f, 4.5f, 26f), dustParticleMat);
            CreateSparksVFX(vfxFolder, "VFX_SubstationSparks", new Vector3(52.0f, 2.2f, 25.0f), sparkParticleMat);
            CreateSparksVFX(vfxFolder, "VFX_WatchtowerSparks", new Vector3(8.5f, 12.4f, 16.0f), sparkParticleMat);

            // Volumetric Watchtower Searchlight & Warehouse Skylight Shafts
            CreateVolumetricLightBeam(vfxFolder, "VFX_WatchtowerSearchlightBeam", new Vector3(8.1f, 12.55f, 16.2f), Quaternion.Euler(40f, -158f, 0f), 1.8f, 16f, beamMat);
            CreateVolumetricLightBeam(vfxFolder, "VFX_LeftWhSkylightShaft_1", new Vector3(-16.0f, 7.6f, -6.0f), Quaternion.Euler(36f, -128f, 0f), 2.1f, 9.5f, beamMat);
            CreateVolumetricLightBeam(vfxFolder, "VFX_LeftWhSkylightShaft_2", new Vector3(-16.0f, 7.6f, 6.0f), Quaternion.Euler(36f, -128f, 0f), 2.1f, 9.5f, beamMat);
            CreateVolumetricLightBeam(vfxFolder, "VFX_RightWhSkylightShaft_1", new Vector3(17.0f, 7.6f, 2.0f), Quaternion.Euler(36f, -128f, 0f), 2.0f, 9.5f, beamMat);

            // 9. Post-Processing Global Volume (ACES, Bloom, Cold Abandoned Color Grading, Vignette)
            Transform atmoFolder = GetOrCreateFolder(folders, mapRoot.transform, "FPSMap/Atmosphere");
            CreatePostProcessVolume(atmoFolder);

            // 10. Overview Main Camera (disabled at runtime so TPSBR SceneCamera takes over cleanly)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-5.0f, 52.0f, -105.0f);
            camGo.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.farClipPlane = 1200f;
            cam.allowHDR = true;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // 11. Integrate TPSBR Multiplayer Systems (Gameplay, NetworkGame, StandaloneManager, ShrinkingArea, SpawnPoints, Pickups, NavMesh)
            AbandonedFPSMapIntegration.IntegrateScene(scene);

            EditorSceneManager.SaveScene(scene, SceneSavePath);
            AbandonedFPSMapIntegration.RegisterBuildSettings();
            AbandonedFPSMapIntegration.RegisterMapSettings();
            Debug.Log($"[AbandonedFPSMap] Scene built & integrated cleanly! Meshes={spawnedMeshes}, Lights={spawnedLights}, Spawns={spawnedSpawns}, Saved={SceneSavePath}");
        }

        private static void CreateReflectionProbe(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            ReflectionProbe rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.size = size;
            rp.intensity = 0.75f;
        }

        private static void CreateGroundMistVFX(Transform parent, string name, Vector3 pos, Vector3 boxSize, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 10f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(4.0f, 8.5f);
            main.startColor = new Color(0.76f, 0.80f, 0.84f, 0.24f);
            main.maxParticles = 45;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = 3.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.3f), new GradientAlphaKey(0.65f, 0.7f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = new ParticleSystem.MinMaxGradient(g);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
        }

        private static void CreateDustMotesVFX(Transform parent, string name, Vector3 pos, Vector3 boxSize, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new Color(0.95f, 0.92f, 0.82f, 0.35f);
            main.maxParticles = 80;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = 10f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.4f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
        }

        private static void CreateSparksVFX(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 4.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startColor = new Color(1.0f, 0.72f, 0.22f, 1.0f);
            main.gravityModifier = 1.2f;
            main.maxParticles = 30;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0.2f, 8), new ParticleSystem.Burst(2.4f, 12) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.15f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
        }

        private static void CreateGeneratorSmokeVFX(Transform parent, string name, Vector3 pos, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 4.2f);
            main.startColor = new Color(0.55f, 0.57f, 0.60f, 0.20f);
            main.maxParticles = 40;
            main.prewarm = true;

            var emission = ps.emission;
            emission.rateOverTime = 4.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(1f, 1.4f)));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = mat;
        }

        private static void CreateVolumetricLightBeam(Transform parent, string name, Vector3 origin, Quaternion dirRot, float radius, float length, Material beamMat)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = origin;
            pivot.transform.localRotation = dirRot;

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "BeamMesh";
            var col = beam.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            beam.transform.SetParent(pivot.transform, false);
            beam.transform.localPosition = new Vector3(0f, 0f, length * 0.5f);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beam.transform.localScale = new Vector3(radius, length * 0.5f, radius);

            var mr = beam.GetComponent<MeshRenderer>();
            mr.sharedMaterial = beamMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void CreatePostProcessVolume(Transform parent)
        {
            string profPath = $"{SettingsAssetPath}/AbandonedFactory_VolumeProfile.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profPath);
            }
            profile.components.Clear();

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.52f);
            bloom.scatter.Override(0.70f);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.14f);
            colorAdj.contrast.Override(14f);
            colorAdj.saturation.Override(-6f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject volGo = new GameObject("AbandonedFactory_PostProcessVolume");
            volGo.transform.SetParent(parent, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }
    }
}
