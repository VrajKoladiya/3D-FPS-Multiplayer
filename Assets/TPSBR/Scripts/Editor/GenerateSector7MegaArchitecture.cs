using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace TPSBR.Editor
{
    public static class GenerateSector7MegaArchitecture
    {
        private static Material _concreteMat;
        private static Material _metalMat;
        private static Material _darkMetalMat;
        private static Material _emissiveCyanMat;
        private static Material _tarmacMat;

        private static void InitMaterials()
        {
            _concreteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TPSBR/Models/Environment/M_Bridge_Concrete.mat");
            _tarmacMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TPSBR/Models/Environment/M_Road_Asphalt.mat");

            // Create or load metal materials
            string matFolder = "Assets/TPSBR/Models/Environment";

            _metalMat = AssetDatabase.LoadAssetAtPath<Material>($"{matFolder}/M_Mega_Steel.mat");
            if (_metalMat == null)
            {
                _metalMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _metalMat.name = "M_Mega_Steel";
                _metalMat.SetColor("_BaseColor", new Color(0.45f, 0.48f, 0.52f));
                _metalMat.SetFloat("_Metallic", 0.85f);
                _metalMat.SetFloat("_Smoothness", 0.55f);
                AssetDatabase.CreateAsset(_metalMat, $"{matFolder}/M_Mega_Steel.mat");
            }

            _darkMetalMat = AssetDatabase.LoadAssetAtPath<Material>($"{matFolder}/M_Mega_DarkSteel.mat");
            if (_darkMetalMat == null)
            {
                _darkMetalMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _darkMetalMat.name = "M_Mega_DarkSteel";
                _darkMetalMat.SetColor("_BaseColor", new Color(0.2f, 0.22f, 0.25f));
                _darkMetalMat.SetFloat("_Metallic", 0.9f);
                _darkMetalMat.SetFloat("_Smoothness", 0.6f);
                AssetDatabase.CreateAsset(_darkMetalMat, $"{matFolder}/M_Mega_DarkSteel.mat");
            }

            _emissiveCyanMat = AssetDatabase.LoadAssetAtPath<Material>($"{matFolder}/M_Mega_EmissiveCyan.mat");
            if (_emissiveCyanMat == null)
            {
                _emissiveCyanMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _emissiveCyanMat.name = "M_Mega_EmissiveCyan";
                _emissiveCyanMat.SetColor("_BaseColor", new Color(0.1f, 0.85f, 1.0f));
                _emissiveCyanMat.SetColor("_EmissionColor", new Color(0.0f, 0.7f, 1.0f) * 2.5f);
                _emissiveCyanMat.EnableKeyword("_EMISSION");
                AssetDatabase.CreateAsset(_emissiveCyanMat, $"{matFolder}/M_Mega_EmissiveCyan.mat");
            }
        }

        // ==========================================
        // 1. GENERATE CENTRAL COMMAND CITADEL
        // ==========================================
        public static GameObject CreateCitadel()
        {
            InitMaterials();
            var root = new GameObject("Sector7_Citadel");

            // Base fortress (Level 1: 44m x 44m x 6m)
            var l1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            l1.name = "Level1_Base";
            l1.transform.SetParent(root.transform);
            l1.transform.localPosition = new Vector3(0f, 3f, 0f);
            l1.transform.localScale = new Vector3(44f, 6f, 44f);
            l1.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            // Level 2 (34m x 34m x 6m)
            var l2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            l2.name = "Level2_Mid";
            l2.transform.SetParent(root.transform);
            l2.transform.localPosition = new Vector3(0f, 9f, 0f);
            l2.transform.localScale = new Vector3(34f, 6f, 34f);
            l2.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            // Level 3 Command Deck (24m x 24m x 5m)
            var l3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            l3.name = "Level3_Deck";
            l3.transform.SetParent(root.transform);
            l3.transform.localPosition = new Vector3(0f, 14.5f, 0f);
            l3.transform.localScale = new Vector3(24f, 5f, 24f);
            l3.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            // Helipad Surface on Roof (20m x 20m x 0.4m)
            var helipad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            helipad.name = "Rooftop_Helipad";
            helipad.transform.SetParent(root.transform);
            helipad.transform.localPosition = new Vector3(0f, 17.2f, 0f);
            helipad.transform.localScale = new Vector3(20f, 0.2f, 20f);
            helipad.GetComponent<MeshRenderer>().sharedMaterial = _tarmacMat;

            // Helipad Edge Lights (Cyan circle ring)
            int numLights = 12;
            for (int i = 0; i < numLights; i++)
            {
                float angle = i * Mathf.PI * 2f / numLights;
                var lightPillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lightPillar.name = $"HeliLight_{i}";
                lightPillar.transform.SetParent(root.transform);
                lightPillar.transform.localPosition = new Vector3(Mathf.Cos(angle) * 9.5f, 17.5f, Mathf.Sin(angle) * 9.5f);
                lightPillar.transform.localScale = new Vector3(0.5f, 0.4f, 0.5f);
                lightPillar.GetComponent<MeshRenderer>().sharedMaterial = _emissiveCyanMat;
            }

            // Radar Tower
            var radarStem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            radarStem.name = "Radar_Stem";
            radarStem.transform.SetParent(root.transform);
            radarStem.transform.localPosition = new Vector3(8f, 19f, 8f);
            radarStem.transform.localScale = new Vector3(0.8f, 2.5f, 0.8f);
            radarStem.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;

            var radarDome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            radarDome.name = "Radar_Dome";
            radarDome.transform.SetParent(root.transform);
            radarDome.transform.localPosition = new Vector3(8f, 22f, 8f);
            radarDome.transform.localScale = new Vector3(4f, 4f, 4f);
            radarDome.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            // 4 Corner Bastions / Fortified Sentry Pillars
            Vector3[] cornerOffsets = new Vector3[] {
                new Vector3(-20f, 4f, -20f),
                new Vector3(20f, 4f, -20f),
                new Vector3(-20f, 4f, 20f),
                new Vector3(20f, 4f, 20f)
            };
            for (int i = 0; i < cornerOffsets.Length; i++)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"Bastion_{i}";
                pillar.transform.SetParent(root.transform);
                pillar.transform.localPosition = cornerOffsets[i];
                pillar.transform.localScale = new Vector3(6f, 8f, 6f);
                pillar.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;
            }

            return root;
        }

        // ==========================================
        // 2. GENERATE AIRFIELD MEGA HANGAR
        // ==========================================
        public static GameObject CreateAirfieldHangar()
        {
            InitMaterials();
            var root = new GameObject("Sector7_AirfieldHangar");

            // Main Hangar Dimensions: 60m length (Z), 36m width (X), 16m height (Y)
            // Left Wall
            var leftWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftWall.name = "Wall_Left";
            leftWall.transform.SetParent(root.transform);
            leftWall.transform.localPosition = new Vector3(-17.5f, 7f, 0f);
            leftWall.transform.localScale = new Vector3(1.5f, 14f, 60f);
            leftWall.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            // Right Wall
            var rightWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightWall.name = "Wall_Right";
            rightWall.transform.SetParent(root.transform);
            rightWall.transform.localPosition = new Vector3(17.5f, 7f, 0f);
            rightWall.transform.localScale = new Vector3(1.5f, 14f, 60f);
            rightWall.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            // Arched Roof Ribs (Steel Trusses)
            int ribCount = 7;
            for (int i = 0; i < ribCount; i++)
            {
                float z = -27f + (i * 9f);
                var rib = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rib.name = $"Roof_Rib_{i}";
                rib.transform.SetParent(root.transform);
                rib.transform.localPosition = new Vector3(0f, 15f, z);
                rib.transform.localScale = new Vector3(36f, 1.8f, 1.8f);
                rib.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;

                // Diagonal support trusses
                var diagL = GameObject.CreatePrimitive(PrimitiveType.Cube);
                diagL.transform.SetParent(root.transform);
                diagL.transform.localPosition = new Vector3(-10f, 14.5f, z);
                diagL.transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
                diagL.transform.localScale = new Vector3(14f, 0.8f, 1.2f);
                diagL.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;

                var diagR = GameObject.CreatePrimitive(PrimitiveType.Cube);
                diagR.transform.SetParent(root.transform);
                diagR.transform.localPosition = new Vector3(10f, 14.5f, z);
                diagR.transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
                diagR.transform.localScale = new Vector3(14f, 0.8f, 1.2f);
                diagR.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;
            }

            // Roof Panels (Left slope & Right slope)
            var roofL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roofL.name = "Roof_Panel_L";
            roofL.transform.SetParent(root.transform);
            roofL.transform.localPosition = new Vector3(-9f, 15.5f, 0f);
            roofL.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            roofL.transform.localScale = new Vector3(19f, 0.6f, 60f);
            roofL.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            var roofR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roofR.name = "Roof_Panel_R";
            roofR.transform.SetParent(root.transform);
            roofR.transform.localPosition = new Vector3(9f, 15.5f, 0f);
            roofR.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            roofR.transform.localScale = new Vector3(19f, 0.6f, 60f);
            roofR.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            // Catwalk along interior left side (Level +6m)
            var catwalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            catwalk.name = "Catwalk_Interior_L";
            catwalk.transform.SetParent(root.transform);
            catwalk.transform.localPosition = new Vector3(-14.5f, 6f, 0f);
            catwalk.transform.localScale = new Vector3(4f, 0.4f, 54f);
            catwalk.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;

            // Interior Concrete Floor
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Hangar_Floor";
            floor.transform.SetParent(root.transform);
            floor.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            floor.transform.localScale = new Vector3(36f, 0.3f, 60f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = _tarmacMat;

            return root;
        }

        // ==========================================
        // 3. GENERATE HYPERBOLIC PLASMA COOLING TOWER
        // ==========================================
        public static GameObject CreateCoolingTower()
        {
            InitMaterials();
            var root = new GameObject("Sector7_PlasmaCoolingTower");

            // Build a segmented hyperbolic tower:
            // 7 vertical tiers from y = 0 to y = 35m
            // Base radius = 16m, waist at y = 22m radius = 11m, rim at y = 35m radius = 14m
            int tiers = 7;
            float totalHeight = 35f;
            float tierHeight = totalHeight / tiers;

            for (int i = 0; i < tiers; i++)
            {
                float yMid = (i + 0.5f) * tierHeight;
                float t = (float)i / (tiers - 1); // 0 to 1

                // Hyperbolic profile
                float u = (t - 0.65f) / 0.65f; // -1 at base, 0 at waist, +0.54 at top
                float radius = 11f + 5f * (u * u);

                var tier = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tier.name = $"Cooling_Tier_{i}";
                tier.transform.SetParent(root.transform);
                tier.transform.localPosition = new Vector3(0f, yMid, 0f);
                tier.transform.localScale = new Vector3(radius * 2f, tierHeight * 0.5f, radius * 2f);
                tier.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;
            }

            // Top rim ring (reinforced metal collar)
            var topRim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            topRim.name = "Rim_Collar";
            topRim.transform.SetParent(root.transform);
            topRim.transform.localPosition = new Vector3(0f, 35.2f, 0f);
            topRim.transform.localScale = new Vector3(29f, 0.4f, 29f);
            topRim.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            // Glowing Plasma Reactor Core inside center base (cyan emissive)
            var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "Plasma_Core_Emitter";
            core.transform.SetParent(root.transform);
            core.transform.localPosition = new Vector3(0f, 4f, 0f);
            core.transform.localScale = new Vector3(8f, 4f, 8f);
            core.GetComponent<MeshRenderer>().sharedMaterial = _emissiveCyanMat;

            // 4 Arch entrances at base so players can walk right inside!
            // (North, South, East, West)
            Vector3[] doorOffsets = new Vector3[] {
                new Vector3(0f, 3f, 15f),
                new Vector3(0f, 3f, -15f),
                new Vector3(15f, 3f, 0f),
                new Vector3(-15f, 3f, 0f)
            };
            for (int i = 0; i < doorOffsets.Length; i++)
            {
                var portal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                portal.name = $"Portal_Arch_{i}";
                portal.transform.SetParent(root.transform);
                portal.transform.localPosition = doorOffsets[i];
                portal.transform.localScale = new Vector3(6f, 6f, 4f);
                portal.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;
            }

            return root;
        }

        // ==========================================
        // 4. GENERATE PERIMETER SNIPER WATCHTOWER
        // ==========================================
        public static GameObject CreateWatchtower()
        {
            InitMaterials();
            var root = new GameObject("Sector7_Watchtower");

            // 4 Steel lattice legs (24m height, tapering from 8m base to 5m top)
            float h = 22f;
            Vector3[] legBases = new Vector3[] {
                new Vector3(-3.5f, h * 0.5f, -3.5f),
                new Vector3(3.5f, h * 0.5f, -3.5f),
                new Vector3(-3.5f, h * 0.5f, 3.5f),
                new Vector3(3.5f, h * 0.5f, 3.5f)
            };
            for (int i = 0; i < legBases.Length; i++)
            {
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                leg.name = $"Tower_Leg_{i}";
                leg.transform.SetParent(root.transform);
                leg.transform.localPosition = legBases[i];
                leg.transform.localScale = new Vector3(0.5f, h * 0.5f, 0.5f);
                leg.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;
            }

            // Horizontal cross struts at intervals
            for (int step = 1; step <= 3; step++)
            {
                float strutY = step * 6f;
                var strutX = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strutX.name = $"Strut_X_{step}";
                strutX.transform.SetParent(root.transform);
                strutX.transform.localPosition = new Vector3(0f, strutY, 0f);
                strutX.transform.localScale = new Vector3(7.2f, 0.4f, 7.2f);
                strutX.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;
            }

            // Sniper Platform Cabin (Floor at Y = 22m)
            var platformFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platformFloor.name = "Platform_Floor";
            platformFloor.transform.SetParent(root.transform);
            platformFloor.transform.localPosition = new Vector3(0f, 22f, 0f);
            platformFloor.transform.localScale = new Vector3(7f, 0.5f, 7f);
            platformFloor.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            // Half-height protective parapet walls
            Vector3[] walls = new Vector3[] {
                new Vector3(0f, 23f, 3.3f),
                new Vector3(0f, 23f, -3.3f),
                new Vector3(3.3f, 23f, 0f),
                new Vector3(-3.3f, 23f, 0f)
            };
            Vector3[] wallScales = new Vector3[] {
                new Vector3(7f, 1.4f, 0.4f),
                new Vector3(7f, 1.4f, 0.4f),
                new Vector3(0.4f, 1.4f, 6.4f),
                new Vector3(0.4f, 1.4f, 6.4f)
            };
            for (int i = 0; i < walls.Length; i++)
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = $"Parapet_{i}";
                wall.transform.SetParent(root.transform);
                wall.transform.localPosition = walls[i];
                wall.transform.localScale = wallScales[i];
                wall.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;
            }

            // Canopy Roof (Y = 25m)
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Tower_Roof";
            roof.transform.SetParent(root.transform);
            roof.transform.localPosition = new Vector3(0f, 25.5f, 0f);
            roof.transform.localScale = new Vector3(8f, 0.4f, 8f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            // Searchlight / Floodlight at front
            var lightMount = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lightMount.name = "Searchlight";
            lightMount.transform.SetParent(root.transform);
            lightMount.transform.localPosition = new Vector3(0f, 23.5f, 3.2f);
            lightMount.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            lightMount.transform.localScale = new Vector3(1.2f, 0.4f, 1.2f);
            lightMount.GetComponent<MeshRenderer>().sharedMaterial = _emissiveCyanMat;

            return root;
        }

        // ==========================================
        // 5. GENERATE FUEL FARM SPHERE
        // ==========================================
        public static GameObject CreateFuelSphere()
        {
            InitMaterials();
            var root = new GameObject("Sector7_FuelSphere");

            // 18m diameter giant spherical tank
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "Sphere_Tank";
            sphere.transform.SetParent(root.transform);
            sphere.transform.localPosition = new Vector3(0f, 11f, 0f);
            sphere.transform.localScale = new Vector3(18f, 18f, 18f);
            sphere.GetComponent<MeshRenderer>().sharedMaterial = _metalMat;

            // Concrete Base Cradle
            var cradle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cradle.name = "Base_Cradle";
            cradle.transform.SetParent(root.transform);
            cradle.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            cradle.transform.localScale = new Vector3(14f, 1.5f, 14f);
            cradle.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            // Pipeline connection
            var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "Fuel_Pipe";
            pipe.transform.SetParent(root.transform);
            pipe.transform.localPosition = new Vector3(9f, 3f, 0f);
            pipe.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            pipe.transform.localScale = new Vector3(1.2f, 3f, 1.2f);
            pipe.GetComponent<MeshRenderer>().sharedMaterial = _darkMetalMat;

            return root;
        }
    }
}
