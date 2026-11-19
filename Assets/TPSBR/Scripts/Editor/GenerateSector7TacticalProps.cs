using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace TPSBR.Editor
{
    public static class GenerateSector7TacticalProps
    {
        private static Material _steelMat;
        private static Material _concreteMat;
        private static Material _containerMatRed;
        private static Material _containerMatBlue;
        private static Material _containerMatOlive;

        private static void InitMaterials()
        {
            _concreteMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TPSBR/Models/Environment/M_Bridge_Concrete.mat");
            _steelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/TPSBR/Models/Environment/M_Mega_Steel.mat");

            string matFolder = "Assets/TPSBR/Models/Environment";

            _containerMatRed = AssetDatabase.LoadAssetAtPath<Material>($"{matFolder}/M_Container_Red.mat");
            if (_containerMatRed == null)
            {
                _containerMatRed = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _containerMatRed.name = "M_Container_Red";
                _containerMatRed.SetColor("_BaseColor", new Color(0.68f, 0.18f, 0.14f));
                _containerMatRed.SetFloat("_Metallic", 0.6f);
                _containerMatRed.SetFloat("_Smoothness", 0.4f);
                AssetDatabase.CreateAsset(_containerMatRed, $"{matFolder}/M_Container_Red.mat");
            }

            _containerMatBlue = AssetDatabase.LoadAssetAtPath<Material>($"{matFolder}/M_Container_Blue.mat");
            if (_containerMatBlue == null)
            {
                _containerMatBlue = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _containerMatBlue.name = "M_Container_Blue";
                _containerMatBlue.SetColor("_BaseColor", new Color(0.12f, 0.32f, 0.58f));
                _containerMatBlue.SetFloat("_Metallic", 0.6f);
                _containerMatBlue.SetFloat("_Smoothness", 0.4f);
                AssetDatabase.CreateAsset(_containerMatBlue, $"{matFolder}/M_Container_Blue.mat");
            }

            _containerMatOlive = AssetDatabase.LoadAssetAtPath<Material>($"{matFolder}/M_Container_Olive.mat");
            if (_containerMatOlive == null)
            {
                _containerMatOlive = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                _containerMatOlive.name = "M_Container_Olive";
                _containerMatOlive.SetColor("_BaseColor", new Color(0.28f, 0.35f, 0.22f));
                _containerMatOlive.SetFloat("_Metallic", 0.5f);
                _containerMatOlive.SetFloat("_Smoothness", 0.35f);
                AssetDatabase.CreateAsset(_containerMatOlive, $"{matFolder}/M_Container_Olive.mat");
            }
        }

        // 1. Standard 20ft Shipping Container (6m L x 2.4m W x 2.6m H)
        public static GameObject CreateShippingContainer(string colorVariant)
        {
            InitMaterials();
            var root = new GameObject($"ShippingContainer_20ft_{colorVariant}");

            Material mat = _containerMatOlive;
            if (colorVariant == "Red") mat = _containerMatRed;
            else if (colorVariant == "Blue") mat = _containerMatBlue;

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Container_Body";
            body.transform.SetParent(root.transform);
            body.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            body.transform.localScale = new Vector3(2.44f, 2.59f, 6.06f);
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Corner Casting blocks
            Vector3[] corners = new Vector3[] {
                new Vector3(-1.22f, 0.15f, -3.03f), new Vector3(1.22f, 0.15f, -3.03f),
                new Vector3(-1.22f, 0.15f, 3.03f), new Vector3(1.22f, 0.15f, 3.03f),
                new Vector3(-1.22f, 2.45f, -3.03f), new Vector3(1.22f, 2.45f, -3.03f),
                new Vector3(-1.22f, 2.45f, 3.03f), new Vector3(1.22f, 2.45f, 3.03f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var corner = GameObject.CreatePrimitive(PrimitiveType.Cube);
                corner.name = $"Corner_{i}";
                corner.transform.SetParent(root.transform);
                corner.transform.localPosition = corners[i];
                corner.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
                corner.GetComponent<MeshRenderer>().sharedMaterial = _steelMat;
            }

            return root;
        }

        // 2. Concrete Jersey Barricade (3m L x 0.6m W x 1m H)
        public static GameObject CreateJerseyBarricade()
        {
            InitMaterials();
            var root = new GameObject("Sector7_JerseyBarricade");

            var baseBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseBlock.name = "Barricade_Base";
            baseBlock.transform.SetParent(root.transform);
            baseBlock.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            baseBlock.transform.localScale = new Vector3(0.6f, 0.5f, 3.0f);
            baseBlock.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            var topStem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            topStem.name = "Barricade_Top";
            topStem.transform.SetParent(root.transform);
            topStem.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            topStem.transform.localScale = new Vector3(0.3f, 0.5f, 3.0f);
            topStem.GetComponent<MeshRenderer>().sharedMaterial = _concreteMat;

            return root;
        }

        // 3. Overhead Pipe Rack (10m L x 4m H)
        public static GameObject CreatePipeRack()
        {
            InitMaterials();
            var root = new GameObject("Sector7_PipeRack");

            // 2 Vertical support A-frames
            Vector3[] pBases = new Vector3[] { new Vector3(-4.5f, 2f, 0f), new Vector3(4.5f, 2f, 0f) };
            for (int i = 0; i < pBases.Length; i++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = $"Post_{i}";
                post.transform.SetParent(root.transform);
                post.transform.localPosition = pBases[i];
                post.transform.localScale = new Vector3(0.3f, 2f, 0.3f);
                post.GetComponent<MeshRenderer>().sharedMaterial = _steelMat;
            }

            // Cross beam
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "Cross_Beam";
            beam.transform.SetParent(root.transform);
            beam.transform.localPosition = new Vector3(0f, 4f, 0f);
            beam.transform.localScale = new Vector3(10f, 0.3f, 0.6f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = _steelMat;

            // 2 Horizontal Heavy Pipes
            var pipe1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe1.name = "Pipe_Steam";
            pipe1.transform.SetParent(root.transform);
            pipe1.transform.localPosition = new Vector3(0f, 4.4f, -0.2f);
            pipe1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            pipe1.transform.localScale = new Vector3(0.6f, 5f, 0.6f);
            pipe1.GetComponent<MeshRenderer>().sharedMaterial = _steelMat;

            var pipe2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe2.name = "Pipe_Fuel";
            pipe2.transform.SetParent(root.transform);
            pipe2.transform.localPosition = new Vector3(0f, 4.4f, 0.2f);
            pipe2.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            pipe2.transform.localScale = new Vector3(0.4f, 5f, 0.4f);
            pipe2.GetComponent<MeshRenderer>().sharedMaterial = _steelMat;

            return root;
        }
    }
}
