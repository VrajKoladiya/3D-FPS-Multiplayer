using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace TPSBR.Editor
{
	public static class GenerateTacticalKatana
	{
		private const string TEXTURE_DIR = "Assets/TPSBR/Textures/Weapons/Katana";
		private const string MATERIAL_DIR = "Assets/TPSBR/Materials/Weapons/Katana";
		private const string MESH_DIR = "Assets/TPSBR/Meshes/Weapons/Katana";
		private const string AUDIO_DIR = "Assets/TPSBR/Audio/Combat/Katana";
		private const string PREFAB_DIR = "Assets/TPSBR/Prefabs/Weapons";
		private const string PICKUP_DIR = "Assets/TPSBR/Prefabs/Pickups/Weapons";

		[MenuItem("TPSBR/Generate Tactical Katana Asset")]
		public static void BuildAll()
		{
			EnsureDirectories();
			GenerateAudioClips();
			GeneratePBRTextures();
			GenerateMaterials();
			Mesh katanaMesh = GenerateKatanaMesh();
			Texture2D icon = GenerateHUDIcon();
			GameObject weaponPrefab = BuildWeaponPrefab(katanaMesh, icon);
			GameObject pickupPrefab = BuildPickupPrefab(weaponPrefab, katanaMesh);

			// Link pickup to weapon
			var so = new SerializedObject(weaponPrefab.GetComponent<Weapon>());
			var pickupProp = so.FindProperty("_pickupPrefab");
			if (pickupProp != null)
			{
				var dynPickup = pickupPrefab.GetComponent<DynamicPickup>();
				pickupProp.objectReferenceValue = dynPickup;
				so.ApplyModifiedProperties();
				EditorUtility.SetDirty(weaponPrefab);
			}

			ConfigureKatanaAudioAndCombat(weaponPrefab);
			PlaceKatanaInFiringRange(pickupPrefab);
			AssignKatanaToShop();

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("<color=#00FF88><b>[Tactical Katana]</b> Successfully generated all Hyper-Realistic 3D assets, PBR materials, Audio, and Prefabs!</color>");
		}

		private static void EnsureDirectories()
		{
			string[] dirs = { TEXTURE_DIR, MATERIAL_DIR, MESH_DIR, AUDIO_DIR, PREFAB_DIR, PICKUP_DIR };
			foreach (var d in dirs)
			{
				if (!Directory.Exists(d)) Directory.CreateDirectory(d);
			}
		}

		// =========================================================================
		// 1. PROCEDURAL 3D MESH GENERATION (SHINOGI-ZUKURI BLADE + TACTICAL HILT)
		// =========================================================================

		public static Mesh GenerateKatanaMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "Katana_01_Mesh";

			List<Vector3> vertices = new List<Vector3>();
			List<Vector3> normals = new List<Vector3>();
			List<Vector4> tangents = new List<Vector4>();
			List<Vector2> uvs = new List<Vector2>();

			List<int> bladeTriangles = new List<int>(); // Submesh 0: Blade & Habaki
			List<int> hiltTriangles = new List<int>();  // Submesh 1: Tsuba, Tsuka, Kashira

			// --- A. BLADE (NAGASA) WITH SORI CURVATURE ---
			int bladeSlices = 36;
			float bladeStart = 0.035f;
			float bladeEnd = 0.74f;
			float bladeLength = bladeEnd - bladeStart;

			int[,] sliceVertIndices = new int[bladeSlices, 6];

			for (int i = 0; i < bladeSlices; i++)
			{
				float t = (float)i / (bladeSlices - 1);
				float z = Mathf.Lerp(bladeStart, bladeEnd, t);

				// Sori curvature (traditional quadratic upward curve)
				float curve = t * t * 0.038f;

				// Width and thickness tapering towards Kissaki
				float w = Mathf.Lerp(0.030f, 0.021f, t);
				float th = Mathf.Lerp(0.0070f, 0.0042f, t);

				float ySpine = curve + w * 0.5f;
				float yRidge = curve + w * 0.12f;
				float yEdge = curve - w * 0.5f;

				int baseIdx = vertices.Count;
				sliceVertIndices[i, 0] = baseIdx;     // Spine Top
				sliceVertIndices[i, 1] = baseIdx + 1; // Spine Left
				sliceVertIndices[i, 2] = baseIdx + 2; // Spine Right
				sliceVertIndices[i, 3] = baseIdx + 3; // Ridge Left (Shinogi)
				sliceVertIndices[i, 4] = baseIdx + 4; // Ridge Right (Shinogi)
				sliceVertIndices[i, 5] = baseIdx + 5; // Cutting Edge (Ha)

				vertices.Add(new Vector3(0f, ySpine, z));
				vertices.Add(new Vector3(-th * 0.5f, ySpine - 0.002f, z));
				vertices.Add(new Vector3(th * 0.5f, ySpine - 0.002f, z));
				vertices.Add(new Vector3(-th * 0.55f, yRidge, z));
				vertices.Add(new Vector3(th * 0.55f, yRidge, z));
				vertices.Add(new Vector3(0f, yEdge, z));

				uvs.Add(new Vector2(t, 1.0f));
				uvs.Add(new Vector2(t, 0.9f));
				uvs.Add(new Vector2(t, 0.9f));
				uvs.Add(new Vector2(t, 0.55f));
				uvs.Add(new Vector2(t, 0.55f));
				uvs.Add(new Vector2(t, 0.05f)); // Edge aligns with Hamon wave texture
			}

			// Connect blade longitudinal slices
			for (int i = 0; i < bladeSlices - 1; i++)
			{
				int s0_top = sliceVertIndices[i, 0];
				int s0_sl = sliceVertIndices[i, 1];
				int s0_sr = sliceVertIndices[i, 2];
				int s0_rl = sliceVertIndices[i, 3];
				int s0_rr = sliceVertIndices[i, 4];
				int s0_edge = sliceVertIndices[i, 5];

				int s1_top = sliceVertIndices[i + 1, 0];
				int s1_sl = sliceVertIndices[i + 1, 1];
				int s1_sr = sliceVertIndices[i + 1, 2];
				int s1_rl = sliceVertIndices[i + 1, 3];
				int s1_rr = sliceVertIndices[i + 1, 4];
				int s1_edge = sliceVertIndices[i + 1, 5];

				// Spine Top Quad
				AddQuad(bladeTriangles, s0_sl, s0_sr, s1_sr, s1_sl);
				// Left Upper Flank (Spine to Ridge)
				AddQuad(bladeTriangles, s0_rl, s0_sl, s1_sl, s1_rl);
				// Right Upper Flank (Spine to Ridge)
				AddQuad(bladeTriangles, s0_sr, s0_rr, s1_rr, s1_sr);
				// Left Bevel (Ridge to Razor Edge)
				AddQuad(bladeTriangles, s0_edge, s0_rl, s1_rl, s1_edge);
				// Right Bevel (Ridge to Razor Edge)
				AddQuad(bladeTriangles, s0_rr, s0_edge, s1_edge, s1_rr);
			}

			// --- B. KISSAKI (CHISEL NEEDLE TIP) ---
			int tipBase = vertices.Count;
			float tipCurve = 0.038f + 0.007f;
			Vector3 tipPoint = new Vector3(0f, tipCurve + 0.002f, bladeEnd + 0.048f);

			vertices.Add(tipPoint);
			uvs.Add(new Vector2(1.0f, 0.35f));

			int lastSlice = bladeSlices - 1;
			int ls_sl = sliceVertIndices[lastSlice, 1];
			int ls_sr = sliceVertIndices[lastSlice, 2];
			int ls_rl = sliceVertIndices[lastSlice, 3];
			int ls_rr = sliceVertIndices[lastSlice, 4];
			int ls_edge = sliceVertIndices[lastSlice, 5];

			// Triangles fanning to needle tip point
			AddTriangle(bladeTriangles, ls_sl, ls_sr, tipBase);
			AddTriangle(bladeTriangles, ls_rl, ls_sl, tipBase);
			AddTriangle(bladeTriangles, ls_sr, ls_rr, tipBase);
			AddTriangle(bladeTriangles, ls_edge, ls_rl, tipBase);
			AddTriangle(bladeTriangles, ls_rr, ls_edge, tipBase);

			// --- C. HABAKI (BRASS BLADE COLLAR) ---
			BuildHabakiBox(vertices, uvs, bladeTriangles, 0.007f, bladeStart);

			// --- D. TSUBA (TACTICAL HEXAGONAL GUARD) ---
			BuildTsubaGuard(vertices, uvs, hiltTriangles, -0.002f, 0.007f);

			// --- E. TSUKA (ERGONOMIC CARBON-FIBER HANDLE) ---
			BuildTsukaHandle(vertices, uvs, hiltTriangles, -0.27f, -0.002f);

			// --- F. KASHIRA (POMMEL WITH CARBIDE GLASS BREAKER) ---
			BuildKashiraPommel(vertices, uvs, hiltTriangles, -0.27f);

			mesh.SetVertices(vertices);
			mesh.SetUVs(0, uvs);
			mesh.subMeshCount = 2;
			mesh.SetTriangles(bladeTriangles, 0);
			mesh.SetTriangles(hiltTriangles, 1);

			mesh.RecalculateNormals();
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			string meshPath = $"{MESH_DIR}/Katana_01_Mesh.asset";
			AssetDatabase.CreateAsset(mesh, meshPath);
			return mesh;
		}

		private static void BuildHabakiBox(List<Vector3> verts, List<Vector2> uvs, List<int> tris, float zStart, float zEnd)
		{
			float w = 0.034f;
			float th = 0.010f;
			AddPrism(verts, uvs, tris, new Vector3(-th * 0.5f, -w * 0.5f, zStart), new Vector3(th * 0.5f, w * 0.5f, zEnd), new Vector2(0.01f, 0.01f), new Vector2(0.12f, 0.12f));
		}

		private static void BuildTsubaGuard(List<Vector3> verts, List<Vector2> uvs, List<int> tris, float zStart, float zEnd)
		{
			// Hexagonal tactical guard with beveled thickness
			int segments = 8;
			float rX = 0.042f;
			float rY = 0.046f;

			int frontBase = verts.Count;
			for (int i = 0; i < segments; i++)
			{
				float rad = (i * 360f / segments) * Mathf.Deg2Rad;
				verts.Add(new Vector3(Mathf.Cos(rad) * rX, Mathf.Sin(rad) * rY, zEnd));
				uvs.Add(new Vector2(0.5f + Mathf.Cos(rad) * 0.45f, 0.5f + Mathf.Sin(rad) * 0.45f));
			}

			int backBase = verts.Count;
			for (int i = 0; i < segments; i++)
			{
				float rad = (i * 360f / segments) * Mathf.Deg2Rad;
				verts.Add(new Vector3(Mathf.Cos(rad) * rX, Mathf.Sin(rad) * rY, zStart));
				uvs.Add(new Vector2(0.5f + Mathf.Cos(rad) * 0.45f, 0.5f + Mathf.Sin(rad) * 0.45f));
			}

			// Front face (ring center fan)
			int centerFront = verts.Count;
			verts.Add(new Vector3(0f, 0f, zEnd));
			uvs.Add(new Vector2(0.5f, 0.5f));

			for (int i = 0; i < segments; i++)
			{
				int next = (i + 1) % segments;
				AddTriangle(tris, centerFront, frontBase + i, frontBase + next);
			}

			// Back face
			int centerBack = verts.Count;
			verts.Add(new Vector3(0f, 0f, zStart));
			uvs.Add(new Vector2(0.5f, 0.5f));

			for (int i = 0; i < segments; i++)
			{
				int next = (i + 1) % segments;
				AddTriangle(tris, centerBack, backBase + next, backBase + i);
			}

			// Outer Rim Quad Strip
			for (int i = 0; i < segments; i++)
			{
				int next = (i + 1) % segments;
				AddQuad(tris, backBase + i, backBase + next, frontBase + next, frontBase + i);
			}
		}

		private static void BuildTsukaHandle(List<Vector3> verts, List<Vector2> uvs, List<int> tris, float zStart, float zEnd)
		{
			int slices = 16;
			int radialSegments = 10;
			int[,] grid = new int[slices, radialSegments];

			for (int i = 0; i < slices; i++)
			{
				float t = (float)i / (slices - 1);
				float z = Mathf.Lerp(zEnd, zStart, t);

				// Ergonomic palm swell and gentle curve
				float swell = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
				float rX = 0.011f * swell;
				float rY = 0.017f * swell;

				// Subtle S-curve curve on hilt
				float yOff = Mathf.Sin(t * Mathf.PI * 0.8f) * 0.005f;

				for (int j = 0; j < radialSegments; j++)
				{
					float rad = (j * 360f / radialSegments) * Mathf.Deg2Rad;
					grid[i, j] = verts.Count;

					// Diamond wrap physical ribbing
					float rib = 1f + 0.035f * Mathf.Sin((t * 22f + j * 0.5f) * Mathf.PI);
					verts.Add(new Vector3(Mathf.Cos(rad) * rX * rib, yOff + Mathf.Sin(rad) * rY * rib, z));
					uvs.Add(new Vector2((float)j / radialSegments, t * 5f)); // Tiled for dense carbon fiber weave
				}
			}

			for (int i = 0; i < slices - 1; i++)
			{
				for (int j = 0; j < radialSegments; j++)
				{
					int next = (j + 1) % radialSegments;
					AddQuad(tris, grid[i, j], grid[i, next], grid[i + 1, next], grid[i + 1, j]);
				}
			}
		}

		private static void BuildKashiraPommel(List<Vector3> verts, List<Vector2> uvs, List<int> tris, float zBase)
		{
			// Heavy tactical pommel strike cap
			float th = 0.014f;
			float h = 0.022f;
			float zCap = zBase - 0.016f;

			AddPrism(verts, uvs, tris, new Vector3(-th, -h, zCap), new Vector3(th, h, zBase), new Vector2(0.7f, 0.7f), new Vector2(0.95f, 0.95f));

			// Carbide conical glass breaker spike
			int spikeSegments = 8;
			int spikeBaseIdx = verts.Count;
			for (int i = 0; i < spikeSegments; i++)
			{
				float rad = (i * 360f / spikeSegments) * Mathf.Deg2Rad;
				verts.Add(new Vector3(Mathf.Cos(rad) * 0.006f, Mathf.Sin(rad) * 0.006f, zCap));
				uvs.Add(new Vector2(0.85f, 0.85f));
			}

			int spikeTipIdx = verts.Count;
			verts.Add(new Vector3(0f, 0f, zCap - 0.014f));
			uvs.Add(new Vector2(0.9f, 0.9f));

			for (int i = 0; i < spikeSegments; i++)
			{
				int next = (i + 1) % spikeSegments;
				AddTriangle(tris, spikeTipIdx, spikeBaseIdx + i, spikeBaseIdx + next);
			}
		}

		private static void AddPrism(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 min, Vector3 max, Vector2 uvMin, Vector2 uvMax)
		{
			int baseIdx = verts.Count;
			Vector3[] p = {
				new Vector3(min.x, min.y, min.z), // 0
				new Vector3(max.x, min.y, min.z), // 1
				new Vector3(max.x, max.y, min.z), // 2
				new Vector3(min.x, max.y, min.z), // 3
				new Vector3(min.x, min.y, max.z), // 4
				new Vector3(max.x, min.y, max.z), // 5
				new Vector3(max.x, max.y, max.z), // 6
				new Vector3(min.x, max.y, max.z)  // 7
			};

			foreach (var pt in p)
			{
				verts.Add(pt);
				uvs.Add(new Vector2(Mathf.Lerp(uvMin.x, uvMax.x, Mathf.InverseLerp(min.x, max.x, pt.x)), Mathf.Lerp(uvMin.y, uvMax.y, Mathf.InverseLerp(min.z, max.z, pt.z))));
			}

			AddQuad(tris, baseIdx + 0, baseIdx + 3, baseIdx + 2, baseIdx + 1); // Front
			AddQuad(tris, baseIdx + 5, baseIdx + 6, baseIdx + 7, baseIdx + 4); // Back
			AddQuad(tris, baseIdx + 4, baseIdx + 7, baseIdx + 3, baseIdx + 0); // Left
			AddQuad(tris, baseIdx + 1, baseIdx + 2, baseIdx + 6, baseIdx + 5); // Right
			AddQuad(tris, baseIdx + 3, baseIdx + 7, baseIdx + 6, baseIdx + 2); // Top
			AddQuad(tris, baseIdx + 0, baseIdx + 1, baseIdx + 5, baseIdx + 4); // Bottom
		}

		private static void AddQuad(List<int> tris, int a, int b, int c, int d)
		{
			tris.Add(a); tris.Add(b); tris.Add(c);
			tris.Add(a); tris.Add(c); tris.Add(d);
		}

		private static void AddTriangle(List<int> tris, int a, int b, int c)
		{
			tris.Add(a); tris.Add(b); tris.Add(c);
		}

		// =========================================================================
		// 2. ULTRA-HD 2048x2048 PBR TEXTURE GENERATION (DAMASCUS, HAMON, CARBON FIBER)
		// =========================================================================

		public static void GeneratePBRTextures()
		{
			int size = 2048;

			// --- A. BLADE ALBEDO & HAMON ---
			Texture2D bladeAlbedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
			Texture2D bladeNormal = new Texture2D(size, size, TextureFormat.RGBA32, true);
			Texture2D bladeMask = new Texture2D(size, size, TextureFormat.RGBA32, true); // R: Metallic, G: Occlusion, B: Detail, A: Smoothness

			Color32[] bladeAlbPixels = new Color32[size * size];
			Color32[] bladeNormPixels = new Color32[size * size];
			Color32[] bladeMaskPixels = new Color32[size * size];

			for (int y = 0; y < size; y++)
			{
				float v = (float)y / size; // 0 = cutting edge, 1 = spine

				for (int x = 0; x < size; x++)
				{
					float u = (float)x / size; // 0 = base, 1 = tip
					int idx = y * size + x;

					// Damascus Folded Steel Layering (Multiscale Perlin turbulence)
					float f1 = Mathf.Sin(u * 140f + Mathf.PerlinNoise(u * 15f, v * 15f) * 18f);
					float f2 = Mathf.Cos(u * 70f + v * 30f + Mathf.PerlinNoise(u * 35f, v * 35f) * 8f);
					float damascus = Mathf.Clamp01(0.5f + 0.3f * f1 + 0.2f * f2);

					// Hamon Temper Wave (Choji / Notare wavy crystallization)
					float hamonCenter = 0.22f + 0.045f * Mathf.Sin(u * 45f) + 0.025f * Mathf.Sin(u * 110f + 1.2f) + 0.01f * Mathf.PerlinNoise(u * 80f, 0.5f);
					float distToHamon = v - hamonCenter;

					byte r, g, b;
					byte metallic = 245; // 0.96 High Steel
					byte smoothness = 220; // 0.86 Reflective

					if (distToHamon < 0f)
					{
						// Yakiba (Hardened cutting edge): Pure mirror polished silver-white
						float edgeSharpness = Mathf.Clamp01(-distToHamon / 0.15f);
						byte baseCol = (byte)Mathf.Lerp(210, 248, edgeSharpness);
						r = baseCol; g = baseCol; b = (byte)(baseCol + 4);
						smoothness = 245; // 0.96 Mirror Polish!
					}
					else if (distToHamon < 0.035f)
					{
						// Hamon line crystallization boundary (Nie & Nioi milky white crystals)
						float glow = 1f - (distToHamon / 0.035f);
						byte crys = (byte)Mathf.Lerp(160, 255, glow);
						r = crys; g = (byte)(crys + 2); b = (byte)(crys + 5);
						smoothness = 250;
					}
					else
					{
						// Ji (Blade body): Dark tactical Damascus steel
						float steelTone = Mathf.Lerp(45f, 135f, damascus);
						r = (byte)steelTone;
						g = (byte)(steelTone + 3);
						b = (byte)(steelTone + 8); // Crisp tactical gunmetal blue tint
						smoothness = (byte)Mathf.Lerp(190, 225, damascus);
					}

					// Habaki collar zone (first 3.5% of blade base)
					if (u < 0.035f)
					{
						// Brushed Gold/Brass Habaki
						float brush = 0.85f + 0.15f * Mathf.PerlinNoise(u * 200f, v * 50f);
						r = (byte)(215 * brush);
						g = (byte)(175 * brush);
						b = (byte)(75 * brush);
						metallic = 230; // Brass Metallic
						smoothness = 180;
					}

					bladeAlbPixels[idx] = new Color32(r, g, b, 255);

					// Normal Map (fine horizontal grain + hamon bevel ridge)
					float normDX = (Mathf.PerlinNoise(u * 400f, v * 20f) - 0.5f) * 0.15f;
					float normDY = 0f;
					if (Mathf.Abs(distToHamon) < 0.02f)
					{
						normDY = (distToHamon / 0.02f) * 0.35f;
					}
					byte nR = (byte)Mathf.Clamp(128 + normDX * 127f, 0, 255);
					byte nG = (byte)Mathf.Clamp(128 + normDY * 127f, 0, 255);
					bladeNormPixels[idx] = new Color32(nR, nG, 255, 255);

					// Mask Map: R = Metallic, G = AO, B = 0, A = Smoothness
					bladeMaskPixels[idx] = new Color32(metallic, 255, 0, smoothness);
				}
			}

			bladeAlbedo.SetPixels32(bladeAlbPixels); bladeAlbedo.Apply();
			bladeNormal.SetPixels32(bladeNormPixels); bladeNormal.Apply();
			bladeMask.SetPixels32(bladeMaskPixels); bladeMask.Apply();

			SaveTextureFile(bladeAlbedo, $"{TEXTURE_DIR}/Katana_Blade_Albedo.png", false);
			SaveTextureFile(bladeNormal, $"{TEXTURE_DIR}/Katana_Blade_Normal.png", true);
			SaveTextureFile(bladeMask, $"{TEXTURE_DIR}/Katana_Blade_MaskMap.png", false);

			// --- B. HILT, GUARD & POMMEL (CARBON FIBER TWILL & ANODIZED TITANIUM) ---
			Texture2D hiltAlbedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
			Texture2D hiltNormal = new Texture2D(size, size, TextureFormat.RGBA32, true);
			Texture2D hiltMask = new Texture2D(size, size, TextureFormat.RGBA32, true);

			Color32[] hiltAlbPixels = new Color32[size * size];
			Color32[] hiltNormPixels = new Color32[size * size];
			Color32[] hiltMaskPixels = new Color32[size * size];

			for (int y = 0; y < size; y++)
			{
				for (int x = 0; x < size; x++)
				{
					int idx = y * size + x;
					float u = (float)x / size;
					float v = (float)y / size;

					// 2x2 Twill Carbon Fiber Mathematical Pattern
					float scale = 64f;
					float fx = (x % scale) / scale;
					float fy = (y % scale) / scale;
					bool diag1 = (fx + fy) < 1.0f;
					float fiberShade = diag1 ? 0.22f : 0.08f;
					float strand = Mathf.Sin((fx - fy) * 35f) * 0.04f;
					float cf = Mathf.Clamp01(fiberShade + strand);

					byte alb = (byte)(cf * 255f);
					hiltAlbPixels[idx] = new Color32(alb, alb, (byte)(alb + 2), 255);

					// Carbon Fiber Normal Weave
					float cNormX = (diag1 ? 1f : -1f) * 0.25f;
					float cNormY = (diag1 ? -1f : 1f) * 0.25f;
					byte hNR = (byte)Mathf.Clamp(128 + cNormX * 127f, 0, 255);
					byte hNG = (byte)Mathf.Clamp(128 + cNormY * 127f, 0, 255);
					hiltNormPixels[idx] = new Color32(hNR, hNG, 255, 255);

					// Carbon fiber: low metallic, high glossy clearcoat smoothness
					hiltMaskPixels[idx] = new Color32(35, 255, 0, 195);
				}
			}

			hiltAlbedo.SetPixels32(hiltAlbPixels); hiltAlbedo.Apply();
			hiltNormal.SetPixels32(hiltNormPixels); hiltNormal.Apply();
			hiltMask.SetPixels32(hiltMaskPixels); hiltMask.Apply();

			SaveTextureFile(hiltAlbedo, $"{TEXTURE_DIR}/Katana_Hilt_Albedo.png", false);
			SaveTextureFile(hiltNormal, $"{TEXTURE_DIR}/Katana_Hilt_Normal.png", true);
			SaveTextureFile(hiltMask, $"{TEXTURE_DIR}/Katana_Hilt_MaskMap.png", false);

			AssetDatabase.Refresh();
		}

		private static void SaveTextureFile(Texture2D tex, string path, bool isNormal)
		{
			byte[] bytes = tex.EncodeToPNG();
			File.WriteAllBytes(path, bytes);
			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

			TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
			if (importer != null)
			{
				if (isNormal)
				{
					importer.textureType = TextureImporterType.NormalMap;
				}
				else
				{
					importer.textureType = TextureImporterType.Default;
					importer.sRGBTexture = true;
				}
				importer.SaveAndReimport();
			}
		}

		// =========================================================================
		// 3. URP LIT PBR MATERIALS
		// =========================================================================

		public static void GenerateMaterials()
		{
			Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
			if (urpLit == null) urpLit = Shader.Find("Standard");

			// Blade Material
			Material bladeMat = new Material(urpLit);
			bladeMat.name = "M_Katana_Blade";
			bladeMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Katana_Blade_Albedo.png"));
			bladeMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Katana_Blade_Normal.png"));
			bladeMat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Katana_Blade_MaskMap.png"));
			bladeMat.SetFloat("_BumpScale", 1.0f);
			bladeMat.SetFloat("_Metallic", 1.0f);
			bladeMat.SetFloat("_Smoothness", 1.0f);
			bladeMat.EnableKeyword("_NORMALMAP");
			bladeMat.EnableKeyword("_METALLICSPECGLOSSMAP");

			AssetDatabase.CreateAsset(bladeMat, $"{MATERIAL_DIR}/M_Katana_Blade.mat");

			// Hilt Material
			Material hiltMat = new Material(urpLit);
			hiltMat.name = "M_Katana_Hilt";
			hiltMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Katana_Hilt_Albedo.png"));
			hiltMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Katana_Hilt_Normal.png"));
			hiltMat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Katana_Hilt_MaskMap.png"));
			hiltMat.SetFloat("_BumpScale", 1.0f);
			bladeMat.SetFloat("_Metallic", 1.0f);
			bladeMat.SetFloat("_Smoothness", 1.0f);
			hiltMat.EnableKeyword("_NORMALMAP");
			hiltMat.EnableKeyword("_METALLICSPECGLOSSMAP");

			AssetDatabase.CreateAsset(hiltMat, $"{MATERIAL_DIR}/M_Katana_Hilt.mat");
		}

		// =========================================================================
		// 4. AUTHENTIC COMBAT AUDIO SYNTHESIS (DRAWS, SWISHES, FLESH & METAL SLICES)
		// =========================================================================

		public static void GenerateAudioClips()
		{
			// 1. Blade Draw (Metallic scabbard ring ~2800 Hz shimmer)
			CreateWavFile($"{AUDIO_DIR}/Katana_Draw.wav", 1.35f, (t, dur) => {
				float env = Mathf.Exp(-t * 2.8f);
				float ring1 = Mathf.Sin(2f * Mathf.PI * 2780f * t);
				float ring2 = Mathf.Sin(2f * Mathf.PI * 4120f * t) * 0.4f;
				float scrape = (Mathf.PerlinNoise(t * 8000f, 0.5f) - 0.5f) * Mathf.Exp(-t * 12f) * 0.6f;
				return (ring1 + ring2 + scrape) * env * 0.85f;
			});

			// 2. Air Slice Whoosh 01 (Heavy fast downward cut)
			CreateWavFile($"{AUDIO_DIR}/Katana_Slash_01.wav", 0.42f, (t, dur) => {
				float progress = t / dur;
				float env = Mathf.Sin(progress * Mathf.PI);
				env = Mathf.Pow(env, 2.2f);
				float freq = Mathf.Lerp(1400f, 320f, progress);
				float whoosh = (Mathf.PerlinNoise(t * freq * 4f, 0.2f) - 0.5f);
				float harmonic = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.3f;
				return (whoosh + harmonic) * env * 0.95f;
			});

			// 3. Air Slice Whoosh 02 (High velocity horizontal slice)
			CreateWavFile($"{AUDIO_DIR}/Katana_Slash_02.wav", 0.38f, (t, dur) => {
				float progress = t / dur;
				float env = Mathf.Pow(Mathf.Sin(progress * Mathf.PI), 1.8f);
				float freq = Mathf.Lerp(1850f, 420f, progress);
				float whoosh = (Mathf.PerlinNoise(t * freq * 5f, 0.8f) - 0.5f);
				return whoosh * env * 0.95f;
			});

			// 4. Katana Flesh Hit (Deep visceral cutting impact)
			CreateWavFile($"{AUDIO_DIR}/Katana_Hit_Flesh.wav", 0.48f, (t, dur) => {
				float env = Mathf.Exp(-t * 11f);
				float thud = Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.7f;
				float slice = (Mathf.PerlinNoise(t * 6000f, 0.3f) - 0.5f) * Mathf.Exp(-t * 18f);
				return (thud + slice) * env * 0.95f;
			});

			// 5. Katana Metal Hit (Armor parry / sword clash clink)
			CreateWavFile($"{AUDIO_DIR}/Katana_Hit_Metal.wav", 0.65f, (t, dur) => {
				float env = Mathf.Exp(-t * 5.5f);
				float ping1 = Mathf.Sin(2f * Mathf.PI * 3450f * t);
				float ping2 = Mathf.Sin(2f * Mathf.PI * 5120f * t) * 0.55f;
				float ping3 = Mathf.Sin(2f * Mathf.PI * 1820f * t) * 0.35f;
				return (ping1 + ping2 + ping3) * env * 0.9f;
			});

			AssetDatabase.Refresh();
		}

		private static void CreateWavFile(string filepath, float duration, Func<float, float, float> sampleGen)
		{
			int sampleRate = 44100;
			int numSamples = (int)(sampleRate * duration);
			short[] samples = new short[numSamples];

			for (int i = 0; i < numSamples; i++)
			{
				float t = (float)i / sampleRate;
				float val = Mathf.Clamp(sampleGen(t, duration), -1f, 1f);
				samples[i] = (short)(val * 32767f);
			}

			byte[] wav = new byte[44 + numSamples * 2];
			int byteRate = sampleRate * 2;

			System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
			BitConverter.GetBytes(36 + numSamples * 2).CopyTo(wav, 4);
			System.Text.Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
			System.Text.Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
			BitConverter.GetBytes(16).CopyTo(wav, 16);
			BitConverter.GetBytes((short)1).CopyTo(wav, 20);
			BitConverter.GetBytes((short)1).CopyTo(wav, 22);
			BitConverter.GetBytes(sampleRate).CopyTo(wav, 24);
			BitConverter.GetBytes(byteRate).CopyTo(wav, 28);
			BitConverter.GetBytes((short)2).CopyTo(wav, 32);
			BitConverter.GetBytes((short)16).CopyTo(wav, 34);
			System.Text.Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
			BitConverter.GetBytes(numSamples * 2).CopyTo(wav, 40);

			Buffer.BlockCopy(samples, 0, wav, 44, numSamples * 2);
			File.WriteAllBytes(filepath, wav);
		}

		// =========================================================================
		// 5. WEAPON HUD ICON (256x256)
		// =========================================================================

		public static Texture2D GenerateHUDIcon()
		{
			int s = 256;
			Texture2D icon = new Texture2D(s, s, TextureFormat.RGBA32, false);
			Color32[] px = new Color32[s * s];

			for (int y = 0; y < s; y++)
			{
				for (int x = 0; x < s; x++)
				{
					int idx = y * s + x;
					// Diagonal katana silhouette
					float lineY = x * 0.88f + 16f;
					float dist = Mathf.Abs(y - lineY);

					if (dist < 4.5f && x > 28 && x < 228)
					{
						// Glowing cyan-silver razor blade
						float alpha = 1f - (dist / 4.5f);
						px[idx] = new Color32(180, 245, 255, (byte)(alpha * 255));
					}
					else if (dist < 10f && x > 28 && x < 228)
					{
						// Soft cyan neon glow
						float glow = 1f - (dist / 10f);
						px[idx] = new Color32(0, 190, 255, (byte)(glow * 90));
					}
					else
					{
						px[idx] = new Color32(0, 0, 0, 0);
					}
				}
			}

			icon.SetPixels32(px);
			icon.Apply();

			string iconPath = $"{TEXTURE_DIR}/Katana_Icon.png";
			File.WriteAllBytes(iconPath, icon.EncodeToPNG());
			AssetDatabase.ImportAsset(iconPath, ImportAssetOptions.ForceUpdate);

			TextureImporter ti = AssetImporter.GetAtPath(iconPath) as TextureImporter;
			if (ti != null)
			{
				ti.textureType = TextureImporterType.Sprite;
				ti.SaveAndReimport();
			}

			return AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
		}

		// =========================================================================
		// 6. BUILD WEAPON PREFAB (MELEE WEAPON & NETWORKING)
		// =========================================================================

		public static GameObject BuildWeaponPrefab(Mesh katanaMesh, Texture2D icon)
		{
			string prefabPath = $"{PREFAB_DIR}/Katana_01.prefab";
			GameObject root = new GameObject("Katana_01");

			// Required Fusion Components
			var no = root.AddComponent<Fusion.NetworkObject>();
			root.AddComponent<NetworkAreaOfInterestProxy>();
			var meleeWeapon = root.AddComponent<MeleeWeapon>();

			// Hierarchy: Visuals
			GameObject visuals = new GameObject("Visuals");
			visuals.transform.SetParent(root.transform, false);
			var mf = visuals.AddComponent<MeshFilter>();
			mf.sharedMesh = katanaMesh;
			var mr = visuals.AddComponent<MeshRenderer>();
			mr.sharedMaterials = new Material[] {
				AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Katana_Blade.mat"),
				AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Katana_Hilt.mat")
			};

			// Hand Placement adjustment: Blade points forward (+Z) and slightly tilted for first person grip
			visuals.transform.localPosition = new Vector3(0.04f, -0.06f, 0.12f);
			visuals.transform.localRotation = Quaternion.Euler(15f, -10f, 0f);

			// FireTransform (Tip of blade for slash raycasts)
			GameObject fireTransform = new GameObject("FireTransform");
			fireTransform.transform.SetParent(root.transform, false);
			fireTransform.transform.localPosition = new Vector3(0.04f, 0.05f, 0.85f);

			// Audio Effects
			GameObject audioObj = new GameObject("AudioEffectsTransform");
			audioObj.transform.SetParent(root.transform, false);

			GameObject localAudio = new GameObject("LocalAudio");
			localAudio.transform.SetParent(root.transform, false);
			var aSource = localAudio.AddComponent<AudioSource>();
			aSource.playOnAwake = false;
			aSource.spatialBlend = 0f;
			var aEffect = localAudio.AddComponent<AudioEffect>();

			// LeftHandTarget
			GameObject leftHand = new GameObject("LeftHandTarget");
			leftHand.transform.SetParent(root.transform, false);
			leftHand.transform.localPosition = new Vector3(0.02f, -0.15f, 0.02f);

			// Collider
			GameObject colObj = new GameObject("Collider");
			colObj.transform.SetParent(root.transform, false);
			var boxCol = colObj.AddComponent<BoxCollider>();
			boxCol.size = new Vector3(0.12f, 0.18f, 1.15f);
			boxCol.center = new Vector3(0f, 0f, 0.35f);
			boxCol.isTrigger = true;

			// Add WeaponInspectController for procedural inspect flourish ('F' key)
			root.AddComponent<WeaponInspectController>();

			// Configure MeleeWeapon serialized properties
			var so = new SerializedObject(meleeWeapon);
			so.FindProperty("_weaponID").stringValue = "Weapon.Katana_01";
			so.FindProperty("_weaponSlot").intValue = 3; // Melee/Sidearm Slot
			so.FindProperty("_displayName").stringValue = "Tactical Katana";
			so.FindProperty("_nameShortcut").stringValue = "KTNA";
			so.FindProperty("_leftHandTarget").objectReferenceValue = leftHand.transform;
			so.FindProperty("_pickupCollider").objectReferenceValue = boxCol;
			so.FindProperty("_pickupInterpolationTarget").objectReferenceValue = visuals.transform;

			var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TEXTURE_DIR}/Katana_Icon.png");
			so.FindProperty("_icon").objectReferenceValue = iconSprite;

			so.ApplyModifiedProperties();

			GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
			UnityEngine.Object.DestroyImmediate(root);
			return savedPrefab;
		}

		// =========================================================================
		// 7. BUILD PICKUP PREFAB (FOR FIRING RANGE & MAPS)
		// =========================================================================

		public static GameObject BuildPickupPrefab(GameObject weaponPrefab, Mesh katanaMesh)
		{
			string prefabPath = $"{PICKUP_DIR}/KatanaPickup.Katana_01.prefab";
			GameObject root = new GameObject("KatanaPickup.Katana_01");

			root.AddComponent<Fusion.NetworkObject>();
			root.AddComponent<Fusion.NetworkTransform>();
			var weaponPickup = root.AddComponent<WeaponPickup>();

			// Visuals
			GameObject weaponRoot = new GameObject("WeaponRoot");
			weaponRoot.transform.SetParent(root.transform, false);

			GameObject visuals = new GameObject("Visuals");
			visuals.transform.SetParent(weaponRoot.transform, false);
			var mf = visuals.AddComponent<MeshFilter>();
			mf.sharedMesh = katanaMesh;
			var mr = visuals.AddComponent<MeshRenderer>();
			mr.sharedMaterials = new Material[] {
				AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Katana_Blade.mat"),
				AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Katana_Hilt.mat")
			};

			// Collider
			var col = root.AddComponent<BoxCollider>();
			col.size = new Vector3(0.2f, 0.2f, 1.15f);
			col.center = new Vector3(0f, 0.1f, 0.35f);
			col.isTrigger = true;

			// Configure WeaponPickup properties
			var so = new SerializedObject(weaponPickup);
			so.FindProperty("_weaponPrefab").objectReferenceValue = weaponPrefab.GetComponent<Weapon>();
			so.FindProperty("_visuals").objectReferenceValue = weaponRoot.transform;
			so.FindProperty("_hudPosition").objectReferenceValue = weaponRoot.transform;
			so.ApplyModifiedProperties();

			GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
			UnityEngine.Object.DestroyImmediate(root);
			return savedPrefab;
		}

		private static void ConfigureKatanaAudioAndCombat(GameObject weaponPrefab)
		{
			var meleeWpn = weaponPrefab.GetComponent<MeleeWeapon>();
			if (meleeWpn == null) return;

			var so = new SerializedObject(meleeWpn);
			var slashClip1 = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Katana_Slash_01.wav");
			var slashClip2 = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Katana_Slash_02.wav");
			var fleshClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Katana_Hit_Flesh.wav");
			var metalClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Katana_Hit_Metal.wav");
			var drawClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Katana_Draw.wav");

			SetAudioSetup(so.FindProperty("_slashSound"), new AudioClip[] { slashClip1, slashClip2 }, 0.95f, 0.08f);
			SetAudioSetup(so.FindProperty("_fleshHitSound"), new AudioClip[] { fleshClip }, 1.0f, 0.05f);
			SetAudioSetup(so.FindProperty("_metalHitSound"), new AudioClip[] { metalClip }, 0.95f, 0.05f);
			SetAudioSetup(so.FindProperty("_drawSound"), new AudioClip[] { drawClip }, 0.90f, 0.04f);

			so.FindProperty("_hitType").enumValueIndex = (int)EHitType.Melee;
			so.FindProperty("_weaponSlot").intValue = 3;
			so.FindProperty("_baseDamage").floatValue = 95f;
			so.FindProperty("_criticalDamage").floatValue = 180f;
			so.FindProperty("_attackRate").floatValue = 2.2f;
			so.FindProperty("_attackRange").floatValue = 2.8f;
			so.FindProperty("_aimFOV").floatValue = 55f;

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(weaponPrefab);
		}

		private static void SetAudioSetup(SerializedProperty prop, AudioClip[] clips, float volume, float pitchShift)
		{
			if (prop == null) return;
			var clipsProp = prop.FindPropertyRelative("Clips");
			clipsProp.ClearArray();
			for (int i = 0; i < clips.Length; i++)
			{
				clipsProp.InsertArrayElementAtIndex(i);
				clipsProp.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
			}
			prop.FindPropertyRelative("Volume").floatValue = volume;
			prop.FindPropertyRelative("PitchShift").floatValue = pitchShift;
		}

		public static void PlaceKatanaInFiringRange(GameObject pickupPrefab)
		{
			string scenePath = "Assets/TPSBR/Scenes/Game.unity";
			var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);

			Transform pickupsRoot = null;
			foreach (var go in scene.GetRootGameObjects())
			{
				if (go.name == "Pickups")
				{
					pickupsRoot = go.transform;
					break;
				}
			}

			// Check if KatanaPickup_FiringRange already exists
			GameObject existing = GameObject.Find("KatanaPickup_FiringRange");
			if (existing == null)
			{
				var instance = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab, scene);
				instance.name = "KatanaPickup_FiringRange";
				if (pickupsRoot != null)
				{
					instance.transform.SetParent(pickupsRoot, false);
				}
				instance.transform.localPosition = new Vector3(-2.2f, 0.95f, 0.6f);
				instance.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
				Debug.Log("<color=#00FF88>[Tactical Katana] Placed KatanaPickup_FiringRange in Game.unity weapon rack table!</color>");
			}

			UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
			UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
			UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
		}

		public static void AssignKatanaToShop()
		{
			string shopPrefabPath = "Assets/TPSBR/UI/Prefabs/MenuViews/UIShopView.prefab";
			GameObject root = PrefabUtility.LoadPrefabContents(shopPrefabPath);
			var shopView = root.GetComponent<UI.UIShopView>();
			if (shopView != null)
			{
				var so = new SerializedObject(shopView);
				var katanaProp = so.FindProperty("_katanaIcon");
				if (katanaProp != null)
				{
					var iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TEXTURE_DIR}/Katana_Icon.png");
					katanaProp.objectReferenceValue = iconSprite;
					so.ApplyModifiedProperties();
				}
			}
			PrefabUtility.SaveAsPrefabAsset(root, shopPrefabPath);
			PrefabUtility.UnloadPrefabContents(root);
		}
	}
}
