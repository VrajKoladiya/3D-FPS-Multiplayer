using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace TPSBR.Editor
{
	public static class GenerateTacticalHandgun
	{
		private const string TEXTURE_DIR = "Assets/TPSBR/Textures/Weapons/Handgun";
		private const string MATERIAL_DIR = "Assets/TPSBR/Materials/Weapons/Handgun";
		private const string MESH_DIR = "Assets/TPSBR/Meshes/Weapons/Handgun";
		private const string AUDIO_DIR = "Assets/TPSBR/Audio/Combat/Handgun";
		private const string PREFAB_DIR = "Assets/TPSBR/Prefabs/Weapons";
		private const string PICKUP_DIR = "Assets/TPSBR/Prefabs/Pickups/Weapons";

		[MenuItem("TPSBR/Generate Tactical Handgun Asset")]
		public static void BuildAll()
		{
			EnsureDirectories();
			GenerateAudioClips();
			GeneratePBRTextures();
			GenerateMaterials();
			
			Mesh frameMesh = GenerateFrameMesh();
			Mesh slideMesh = GenerateSlideMesh();
			Mesh barrelMesh = GenerateBarrelMesh();
			Mesh magMesh = GenerateMagazineMesh();
			Mesh triggerMesh = GenerateTriggerMesh();
			Mesh staticMesh = GenerateUnifiedStaticMesh(frameMesh, slideMesh, barrelMesh, magMesh, triggerMesh);

			Texture2D icon = GenerateHUDIcon();
			GameObject weaponPrefab = BuildWeaponPrefab(frameMesh, slideMesh, barrelMesh, magMesh, triggerMesh, icon);
			GameObject pickupPrefab = BuildPickupPrefab(weaponPrefab, staticMesh);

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

			ConfigureHandgunCombatAndAudio(weaponPrefab);
			PlaceHandgunInFiringRange(pickupPrefab);
			AssignHandgunToShop();
			RenderShowcaseImage(frameMesh, slideMesh, barrelMesh, magMesh, triggerMesh);

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("<color=#00FF88><b>[Tactical Handgun]</b> Successfully generated all Hyper-Realistic 3D assets, PBR materials, Audio, Blowback, and Prefabs!</color>");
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
		// 1. 16-BIT 44.1kHz SYNTHESIZED COMBAT AUDIO EFFECTS
		// =========================================================================

		public static void GenerateAudioClips()
		{
			int sampleRate = 44100;

			// 1. Pistol_Fire.wav (0.65s supersonic crack + mechanical cycle + bass punch)
			{
				int length = (int)(sampleRate * 0.65f);
				float[] samples = new float[length];
				System.Random rand = new System.Random(42);

				for (int i = 0; i < length; i++)
				{
					float t = (float)i / sampleRate;

					// High-pressure muzzle expansion shockwave
					float envShock = Mathf.Exp(-t * 28f);
					float freqShock = Mathf.Lerp(380f, 65f, Mathf.Clamp01(t / 0.05f));
					float shockWave = Mathf.Sin(2f * Mathf.PI * freqShock * t) * envShock;

					// Supersonic bullet crack (high frequency blast)
					float envCrack = Mathf.Exp(-t * 120f);
					float crackNoise = ((float)rand.NextDouble() * 2f - 1f) * envCrack * 1.2f;

					// Mechanical slide cycle slap (rear travel at 0.035s, return slap at 0.085s)
					float slideRear = Mathf.Exp(-Mathf.Abs(t - 0.035f) * 250f) * 0.45f * Mathf.Sin(2f * Mathf.PI * 1800f * t);
					float slideReturn = Mathf.Exp(-Mathf.Abs(t - 0.085f) * 180f) * 0.6f * Mathf.Sin(2f * Mathf.PI * 2200f * t);

					// Sub-bass barrel resonance
					float subBass = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 16f) * 0.7f;

					// Acoustic reverberation tail
					float envTail = Mathf.Exp(-t * 7.5f) * 0.25f;
					float reverbTail = ((float)rand.NextDouble() * 2f - 1f) * envTail;

					float mix = (shockWave * 0.85f + crackNoise + slideRear + slideReturn + subBass + reverbTail) * 0.88f;
					samples[i] = Mathf.Clamp(mix, -1f, 1f);
				}
				SaveWav($"{AUDIO_DIR}/Pistol_Fire.wav", samples, sampleRate);
			}

			// 2. Pistol_DryFire.wav (0.15s crisp metallic click)
			{
				int length = (int)(sampleRate * 0.15f);
				float[] samples = new float[length];
				System.Random rand = new System.Random(99);

				for (int i = 0; i < length; i++)
				{
					float t = (float)i / sampleRate;
					float strikerImpulse = Mathf.Exp(-t * 140f) * Mathf.Sin(2f * Mathf.PI * 2400f * t);
					float springRing = Mathf.Exp(-t * 45f) * Mathf.Sin(2f * Mathf.PI * 950f * t) * 0.4f;
					float friction = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.25f;

					samples[i] = Mathf.Clamp((strikerImpulse + springRing + friction) * 0.8f, -1f, 1f);
				}
				SaveWav($"{AUDIO_DIR}/Pistol_DryFire.wav", samples, sampleRate);
			}

			// 3. Pistol_MagOut.wav (0.28s catch release + sliding steel)
			{
				int length = (int)(sampleRate * 0.28f);
				float[] samples = new float[length];
				System.Random rand = new System.Random(123);

				for (int i = 0; i < length; i++)
				{
					float t = (float)i / sampleRate;
					float catchClick = Mathf.Exp(-t * 160f) * Mathf.Sin(2f * Mathf.PI * 1450f * t) * 0.7f;
					float frictionEnv = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI)) * 0.22f;
					float magFriction = ((float)rand.NextDouble() * 2f - 1f) * frictionEnv;

					samples[i] = Mathf.Clamp((catchClick + magFriction) * 0.8f, -1f, 1f);
				}
				SaveWav($"{AUDIO_DIR}/Pistol_MagOut.wav", samples, sampleRate);
			}

			// 4. Pistol_MagIn.wav (0.35s feed click + firm heel palm slap)
			{
				int length = (int)(sampleRate * 0.35f);
				float[] samples = new float[length];
				System.Random rand = new System.Random(456);

				for (int i = 0; i < length; i++)
				{
					float t = (float)i / sampleRate;
					float feedClick = Mathf.Exp(-Mathf.Abs(t - 0.05f) * 180f) * Mathf.Sin(2f * Mathf.PI * 1650f * t) * 0.5f;
					
					// Firm palm slap punch at 0.16s
					float slapThump = Mathf.Exp(-Mathf.Abs(t - 0.16f) * 60f) * Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.95f;
					float latchSnap = Mathf.Exp(-Mathf.Abs(t - 0.17f) * 220f) * Mathf.Sin(2f * Mathf.PI * 2600f * t) * 0.75f;
					float slapNoise = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-Mathf.Abs(t - 0.16f) * 80f) * 0.4f;

					samples[i] = Mathf.Clamp((feedClick + slapThump + latchSnap + slapNoise) * 0.85f, -1f, 1f);
				}
				SaveWav($"{AUDIO_DIR}/Pistol_MagIn.wav", samples, sampleRate);
			}

			// 5. Pistol_SlideRack.wav (0.45s slide pull + mechanical spring snap forward)
			{
				int length = (int)(sampleRate * 0.45f);
				float[] samples = new float[length];
				System.Random rand = new System.Random(789);

				for (int i = 0; i < length; i++)
				{
					float t = (float)i / sampleRate;
					// Rear rack friction
					float rackPull = Mathf.Exp(-Mathf.Abs(t - 0.08f) * 45f) * ((float)rand.NextDouble() * 2f - 1f) * 0.35f;
					float rackStop = Mathf.Exp(-Mathf.Abs(t - 0.15f) * 190f) * Mathf.Sin(2f * Mathf.PI * 1350f * t) * 0.55f;
					
					// Forward spring battery lockup snap at 0.28s
					float lockSnap = Mathf.Exp(-Mathf.Abs(t - 0.28f) * 240f) * Mathf.Sin(2f * Mathf.PI * 2100f * t) * 0.95f;
					float lockRing = Mathf.Exp(-Mathf.Abs(t - 0.28f) * 40f) * Mathf.Sin(2f * Mathf.PI * 850f * t) * 0.45f;

					samples[i] = Mathf.Clamp((rackPull + rackStop + lockSnap + lockRing) * 0.85f, -1f, 1f);
				}
				SaveWav($"{AUDIO_DIR}/Pistol_SlideRack.wav", samples, sampleRate);
			}

			AssetDatabase.Refresh();
		}

		private static void SaveWav(string path, float[] samples, int sampleRate)
		{
			using (FileStream fs = new FileStream(path, FileMode.Create))
			using (BinaryWriter bw = new BinaryWriter(fs))
			{
				int byteRate = sampleRate * 2;
				bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
				bw.Write(36 + samples.Length * 2);
				bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
				bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
				bw.Write(16);
				bw.Write((short)1); // PCM
				bw.Write((short)1); // Mono
				bw.Write(sampleRate);
				bw.Write(byteRate);
				bw.Write((short)2);
				bw.Write((short)16);
				bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
				bw.Write(samples.Length * 2);
				for (int i = 0; i < samples.Length; i++)
				{
					short s = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
					bw.Write(s);
				}
			}
		}

		// =========================================================================
		// 2. 2048x2048 PHOTOREALISTIC PBR TEXTURES
		// =========================================================================

		public static void GeneratePBRTextures()
		{
			int res = 2048;

			// --- A. FRAME TEXTURES (MATTE POLYMER + STIPPLING + PICATINNY RAIL) ---
			{
				Texture2D albedo = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D normal = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D mask = new Texture2D(res, res, TextureFormat.RGBA32, true);

				Color basePolymer = new Color(0.12f, 0.13f, 0.14f, 1f);
				Color stippleColor = new Color(0.08f, 0.08f, 0.09f, 1f);

				for (int y = 0; y < res; y++)
				{
					float v = (float)y / res;
					for (int x = 0; x < res; x++)
					{
						float u = (float)x / res;

						// Grip stippling region (u: 0.15 - 0.85, v: 0.10 - 0.55)
						bool isGrip = (u > 0.18f && u < 0.82f && v > 0.10f && v < 0.52f);
						// Rail groove region (v: 0.65 - 0.78)
						bool isRail = (v > 0.65f && v < 0.78f);

						float nX = 0.5f;
						float nY = 0.5f;
						float metallic = 0.05f;
						float smoothness = 0.38f;
						Color col = basePolymer;

						if (isGrip)
						{
							// Hexagonal / pyramid micro-dots pattern for extreme grip traction
							float px = (u * 140f) % 1f;
							float py = (v * 140f) % 1f;
							float dist = Vector2.Distance(new Vector2(px, py), new Vector2(0.5f, 0.5f));
							float bump = Mathf.Clamp01(1f - dist * 2.2f);

							col = Color.Lerp(stippleColor, basePolymer, bump * 0.4f);
							nX = 0.5f + (px - 0.5f) * bump * 0.7f;
							nY = 0.5f + (py - 0.5f) * bump * 0.7f;
							smoothness = 0.24f;
						}
						else if (isRail)
						{
							// 3 Picatinny recoil cross-slots
							float slot = (u * 3f) % 1f;
							if (slot > 0.35f && slot < 0.65f)
							{
								col = basePolymer * 0.75f; // shadow in slot
								smoothness = 0.30f;
								nY = 0.5f + (slot > 0.5f ? -0.3f : 0.3f);
							}
						}

						// Steel pin inserts on frame
						bool isPin = (Vector2.Distance(new Vector2(u, v), new Vector2(0.35f, 0.60f)) < 0.015f) ||
						             (Vector2.Distance(new Vector2(u, v), new Vector2(0.65f, 0.58f)) < 0.012f);
						if (isPin)
						{
							col = new Color(0.32f, 0.34f, 0.36f, 1f);
							metallic = 0.92f;
							smoothness = 0.82f;
							nX = 0.5f; nY = 0.5f;
						}

						albedo.SetPixel(x, y, col);
						normal.SetPixel(x, y, new Color(nX, nY, 1f, 1f));
						mask.SetPixel(x, y, new Color(metallic, 1f, 0f, smoothness));
					}
				}

				albedo.Apply();
				normal.Apply();
				mask.Apply();

				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Frame_Albedo.png", albedo.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Frame_Normal.png", normal.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Frame_MaskMap.png", mask.EncodeToPNG());
			}

			// --- B. SLIDE TEXTURES (NITRIDE BLACK STEEL + SERRATIONS + TRITIUM DOTS) ---
			{
				Texture2D albedo = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D normal = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D mask = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D emission = new Texture2D(res, res, TextureFormat.RGBA32, true);

				Color steelDark = new Color(0.14f, 0.15f, 0.17f, 1f);
				Color steelEdge = new Color(0.36f, 0.38f, 0.40f, 1f);
				Color tritiumGlow = new Color(0.15f, 1.0f, 0.35f, 1f);

				for (int y = 0; y < res; y++)
				{
					float v = (float)y / res;
					for (int x = 0; x < res; x++)
					{
						float u = (float)x / res;

						// Brushed linear steel grain along U
						float grain = (Mathf.Sin(v * 800f) + Mathf.Sin(v * 1600f)) * 0.015f;
						Color col = steelDark + new Color(grain, grain, grain, 0f);

						float nX = 0.5f;
						float nY = 0.5f;
						float metallic = 0.95f;
						float smoothness = 0.80f + grain * 2f;
						Color emitCol = Color.black;

						// Cocking serrations (front: u 0.10-0.35, rear: u 0.65-0.90, v: 0.25-0.75)
						bool isSerrationZone = (v > 0.25f && v < 0.75f) && ((u > 0.10f && u < 0.35f) || (u > 0.65f && u < 0.90f));
						if (isSerrationZone)
						{
							float rib = (u * 35f) % 1f;
							if (rib > 0.4f)
							{
								// Deep groove
								col = steelDark * 0.75f;
								nX = 0.5f + (rib > 0.7f ? -0.4f : 0.4f);
								smoothness = 0.65f;
							}
							else
							{
								// Polished outer tooth edge
								col = Color.Lerp(steelDark, steelEdge, 0.4f);
								smoothness = 0.88f;
							}
						}

						// Chamfer edge highlight (v near 0.18 and 0.82)
						if (Mathf.Abs(v - 0.18f) < 0.008f || Mathf.Abs(v - 0.82f) < 0.008f)
						{
							col = Color.Lerp(col, steelEdge, 0.65f);
							smoothness = 0.92f;
						}

						// Tritium night sight dots (front: u 0.04, v 0.92; rear left: u 0.94, v 0.92; rear right: u 0.97, v 0.92)
						bool isFrontDot = Vector2.Distance(new Vector2(u, v), new Vector2(0.04f, 0.92f)) < 0.012f;
						bool isRearLeftDot = Vector2.Distance(new Vector2(u, v), new Vector2(0.93f, 0.92f)) < 0.009f;
						bool isRearRightDot = Vector2.Distance(new Vector2(u, v), new Vector2(0.97f, 0.92f)) < 0.009f;

						if (isFrontDot || isRearLeftDot || isRearRightDot)
						{
							col = tritiumGlow;
							emitCol = tritiumGlow * 2.5f;
							metallic = 0.0f;
							smoothness = 0.95f;
						}

						albedo.SetPixel(x, y, col);
						normal.SetPixel(x, y, new Color(nX, nY, 1f, 1f));
						mask.SetPixel(x, y, new Color(metallic, 1f, 0f, smoothness));
						emission.SetPixel(x, y, emitCol);
					}
				}

				albedo.Apply();
				normal.Apply();
				mask.Apply();
				emission.Apply();

				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Slide_Albedo.png", albedo.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Slide_Normal.png", normal.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Slide_MaskMap.png", mask.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Slide_Emission.png", emission.EncodeToPNG());
			}

			// --- C. MAGAZINE TEXTURES (BLUED STEEL + 15 WITNESS HOLES + BRASS ROUNDS) ---
			{
				Texture2D albedo = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D normal = new Texture2D(res, res, TextureFormat.RGBA32, true);
				Texture2D mask = new Texture2D(res, res, TextureFormat.RGBA32, true);

				Color bluedSteel = new Color(0.13f, 0.14f, 0.16f, 1f);
				Color brassGold = new Color(0.85f, 0.70f, 0.28f, 1f);
				Color copperBullet = new Color(0.75f, 0.44f, 0.24f, 1f);
				Color baseBumper = new Color(0.10f, 0.11f, 0.12f, 1f);

				for (int y = 0; y < res; y++)
				{
					float v = (float)y / res;
					for (int x = 0; x < res; x++)
					{
						float u = (float)x / res;

						Color col = bluedSteel;
						float nX = 0.5f;
						float nY = 0.5f;
						float metallic = 0.96f;
						float smoothness = 0.82f;

						// Top brass cartridge region (v > 0.82)
						if (v > 0.82f)
						{
							if (u < 0.45f)
							{
								// Copper FMJ tip
								col = copperBullet;
								smoothness = 0.86f;
							}
							else
							{
								// Polished brass casing
								col = brassGold;
								smoothness = 0.92f;
							}
						}
						// Bottom polymer bumper region (v < 0.18)
						else if (v < 0.18f)
						{
							col = baseBumper;
							metallic = 0.05f;
							smoothness = 0.35f;
						}
						// Middle body: witness holes showing brass through holes
						else
						{
							for (int i = 0; i < 4; i++)
							{
								float holeV = 0.30f + i * 0.12f;
								float dist = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, holeV));
								if (dist < 0.025f)
								{
									// Inside witness hole: brass casing visible
									col = brassGold * 0.85f;
									smoothness = 0.90f;
									nX = 0.5f + (u - 0.5f) * 6f;
									nY = 0.5f + (v - holeV) * 6f;
								}
								else if (dist < 0.035f)
								{
									// Stamped hole bevel
									col = bluedSteel * 0.6f;
									nX = 0.5f - (u - 0.5f) * 8f;
									nY = 0.5f - (v - holeV) * 8f;
								}
							}
						}

						albedo.SetPixel(x, y, col);
						normal.SetPixel(x, y, new Color(nX, nY, 1f, 1f));
						mask.SetPixel(x, y, new Color(metallic, 1f, 0f, smoothness));
					}
				}

				albedo.Apply();
				normal.Apply();
				mask.Apply();

				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Magazine_Albedo.png", albedo.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Magazine_Normal.png", normal.EncodeToPNG());
				File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Magazine_MaskMap.png", mask.EncodeToPNG());
			}

			AssetDatabase.Refresh();
		}

		// =========================================================================
		// 3. URP LIT MATERIALS
		// =========================================================================

		public static void GenerateMaterials()
		{
			Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
			if (urpLit == null) urpLit = Shader.Find("Standard");

			// Frame Material
			Material frameMat = new Material(urpLit);
			frameMat.name = "M_Handgun_Frame";
			frameMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Frame_Albedo.png"));
			frameMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Frame_Normal.png"));
			frameMat.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Frame_MaskMap.png"));
			frameMat.EnableKeyword("_NORMALMAP");
			frameMat.EnableKeyword("_MASKMAP");
			AssetDatabase.CreateAsset(frameMat, $"{MATERIAL_DIR}/M_Handgun_Frame.mat");

			// Slide Material
			Material slideMat = new Material(urpLit);
			slideMat.name = "M_Handgun_Slide";
			slideMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Slide_Albedo.png"));
			slideMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Slide_Normal.png"));
			slideMat.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Slide_MaskMap.png"));
			slideMat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Slide_Emission.png"));
			slideMat.SetColor("_EmissionColor", new Color(0.2f, 1.0f, 0.35f, 1f) * 2.5f);
			slideMat.EnableKeyword("_NORMALMAP");
			slideMat.EnableKeyword("_MASKMAP");
			slideMat.EnableKeyword("_EMISSION");
			AssetDatabase.CreateAsset(slideMat, $"{MATERIAL_DIR}/M_Handgun_Slide.mat");

			// Magazine Material
			Material magMat = new Material(urpLit);
			magMat.name = "M_Handgun_Magazine";
			magMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Magazine_Albedo.png"));
			magMat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Magazine_Normal.png"));
			magMat.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURE_DIR}/Handgun_Magazine_MaskMap.png"));
			magMat.EnableKeyword("_NORMALMAP");
			magMat.EnableKeyword("_MASKMAP");
			AssetDatabase.CreateAsset(magMat, $"{MATERIAL_DIR}/M_Handgun_Magazine.mat");

			AssetDatabase.SaveAssets();
		}

		// =========================================================================
		// 4. 3D PROCEDURAL MESH GENERATION (FRAME, SLIDE, BARREL, MAG, TRIGGER)
		// =========================================================================

		public static Mesh GenerateFrameMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "Handgun_Frame_Mesh";

			List<Vector3> verts = new List<Vector3>();
			List<Vector2> uvs = new List<Vector2>();
			List<Vector3> norms = new List<Vector3>();
			List<int> tris = new List<int>();

			// 1. Dust Cover (Rail receiver) under slide: z from 0.035 to 0.185, y from 0.058 to 0.076, width 0.028
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.014f, 0.058f, 0.035f),
				new Vector3( 0.014f, 0.076f, 0.185f),
				new Vector2(0.1f, 0.6f), new Vector2(0.9f, 0.8f));

			// 2. Picatinny Tactical Accessory Rail (3 recoil grooves)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.0106f, 0.051f, 0.065f),
				new Vector3( 0.0106f, 0.058f, 0.175f),
				new Vector2(0.1f, 0.65f), new Vector2(0.9f, 0.75f));

			// 3. Squared Combat Trigger Guard
			// Bottom bar
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.006f, 0.014f, 0.012f),
				new Vector3( 0.006f, 0.020f, 0.072f),
				new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.6f));
			// Front flat combat face
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.006f, 0.014f, 0.067f),
				new Vector3( 0.006f, 0.058f, 0.073f),
				new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.65f));
			// Rear loop into grip
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.006f, 0.014f, 0.010f),
				new Vector3( 0.006f, 0.045f, 0.016f),
				new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.6f));

			// 4. Ergonomic Grip contoured backwards at 108 combat angle (4 segments)
			float[] sliceY = { 0.048f, 0.018f, -0.015f, -0.048f, -0.075f };
			float[] sliceZFront = { 0.012f, 0.008f, -0.002f, -0.012f, -0.020f };
			float[] sliceZBack = { -0.048f, -0.054f, -0.062f, -0.068f, -0.074f };
			float[] sliceHW = { 0.0135f, 0.0145f, 0.0155f, 0.0145f, 0.0165f };

			for (int s = 0; s < 4; s++)
			{
				float yBot = sliceY[s + 1];
				float yTop = sliceY[s];
				float zFBot = sliceZFront[s + 1];
				float zFTop = sliceZFront[s];
				float zBBot = sliceZBack[s + 1];
				float zBTop = sliceZBack[s];
				float hwBot = sliceHW[s + 1];
				float hwTop = sliceHW[s];

				// 8 corner points of slice segment
				Vector3 p0 = new Vector3(-hwBot, yBot, zBBot); // Bot Back Left
				Vector3 p1 = new Vector3( hwBot, yBot, zBBot); // Bot Back Right
				Vector3 p2 = new Vector3( hwTop, yTop, zBTop); // Top Back Right
				Vector3 p3 = new Vector3(-hwTop, yTop, zBTop); // Top Back Left

				Vector3 p4 = new Vector3(-hwBot, yBot, zFBot); // Bot Front Left
				Vector3 p5 = new Vector3( hwBot, yBot, zFBot); // Bot Front Right
				Vector3 p6 = new Vector3( hwTop, yTop, zFTop); // Top Front Right
				Vector3 p7 = new Vector3(-hwTop, yTop, zFTop); // Top Front Left

				// Front face (finger grooves)
				AddHardQuad(verts, uvs, norms, tris, p4, p5, p6, p7, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.1f), new Vector2(0.8f, 0.5f), new Vector2(0.2f, 0.5f));
				// Back face (backstrap)
				AddHardQuad(verts, uvs, norms, tris, p1, p0, p3, p2, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.1f), new Vector2(0.8f, 0.5f), new Vector2(0.2f, 0.5f));
				// Left flank (stippling panel)
				AddHardQuad(verts, uvs, norms, tris, p0, p4, p7, p3, new Vector2(0.2f, 0.15f), new Vector2(0.8f, 0.15f), new Vector2(0.8f, 0.5f), new Vector2(0.2f, 0.5f));
				// Right flank (stippling panel)
				AddHardQuad(verts, uvs, norms, tris, p5, p1, p2, p6, new Vector2(0.2f, 0.15f), new Vector2(0.8f, 0.15f), new Vector2(0.8f, 0.5f), new Vector2(0.2f, 0.5f));

				if (s == 3)
				{
					// Bottom flared magwell face
					AddHardQuad(verts, uvs, norms, tris, p0, p1, p5, p4, new Vector2(0.15f, 0.05f), new Vector2(0.85f, 0.05f), new Vector2(0.85f, 0.15f), new Vector2(0.15f, 0.15f));
				}
			}

			// Beavertail backstrap overhang
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.008f, 0.045f, -0.065f),
				new Vector3( 0.008f, 0.072f, -0.035f),
				new Vector2(0.3f, 0.4f), new Vector2(0.7f, 0.5f));

			// Flared Magwell Outer Skirt
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.0175f, -0.082f, -0.078f),
				new Vector3( 0.0175f, -0.074f, -0.016f),
				new Vector2(0.15f, 0.05f), new Vector2(0.85f, 0.15f));

			// 5. Controls: Slide Release & Takedown levers
			// Slide Stop (Left side)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.017f, 0.072f, 0.005f),
				new Vector3(-0.014f, 0.080f, 0.032f),
				new Vector2(0.3f, 0.6f), new Vector2(0.7f, 0.7f));
			// Takedown Pin Lever
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.016f, 0.066f, 0.055f),
				new Vector3( 0.016f, 0.074f, 0.068f),
				new Vector2(0.3f, 0.6f), new Vector2(0.7f, 0.7f));
			// Mag Release Button (Left side)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.018f, 0.028f, 0.002f),
				new Vector3(-0.014f, 0.038f, 0.012f),
				new Vector2(0.35f, 0.55f), new Vector2(0.65f, 0.65f));

			mesh.SetVertices(verts);
			mesh.SetUVs(0, uvs);
			mesh.SetNormals(norms);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			AssetDatabase.CreateAsset(mesh, $"{MESH_DIR}/Handgun_Frame_Mesh.asset");
			return mesh;
		}

		public static Mesh GenerateSlideMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "Handgun_Slide_Mesh";

			List<Vector3> verts = new List<Vector3>();
			List<Vector2> uvs = new List<Vector2>();
			List<Vector3> norms = new List<Vector3>();
			List<int> tris = new List<int>();

			// Milled Steel Slide with 45-degree top chamfers
			// Main slide body: from z = -0.045 to 0.215, y = 0.075 to 0.108, width 0.028 (x: -0.014 to 0.014)
			// Front Section (z: 0.090 to 0.215)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.014f, 0.075f, 0.090f),
				new Vector3( 0.014f, 0.108f, 0.215f),
				new Vector2(0.05f, 0.2f), new Vector2(0.45f, 0.8f));

			// Rear Section (z: -0.045 to 0.035)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.014f, 0.075f, -0.045f),
				new Vector3( 0.014f, 0.108f,  0.035f),
				new Vector2(0.55f, 0.2f), new Vector2(0.95f, 0.8f));

			// Left Side Bridge across ejection port (z: 0.035 to 0.090)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.014f, 0.075f, 0.035f),
				new Vector3(-0.005f, 0.108f, 0.090f),
				new Vector2(0.45f, 0.2f), new Vector2(0.55f, 0.8f));

			// Right Side Lower Rail beneath ejection port
			AddHardBox(verts, uvs, norms, tris,
				new Vector3( 0.008f, 0.075f, 0.035f),
				new Vector3( 0.014f, 0.082f, 0.090f),
				new Vector2(0.45f, 0.2f), new Vector2(0.55f, 0.35f));

			// Front Cocking Serration cutouts (protrusions/ribs)
			for (int i = 0; i < 5; i++)
			{
				float z = 0.135f + i * 0.014f;
				// Left serration tooth
				AddHardBox(verts, uvs, norms, tris,
					new Vector3(-0.0148f, 0.082f, z),
					new Vector3(-0.0135f, 0.104f, z + 0.006f),
					new Vector2(0.15f, 0.3f), new Vector2(0.35f, 0.7f));
				// Right serration tooth
				AddHardBox(verts, uvs, norms, tris,
					new Vector3( 0.0135f, 0.082f, z),
					new Vector3( 0.0148f, 0.104f, z + 0.006f),
					new Vector2(0.15f, 0.3f), new Vector2(0.35f, 0.7f));
			}

			// Rear Cocking Serration teeth
			for (int i = 0; i < 6; i++)
			{
				float z = -0.035f + i * 0.011f;
				// Left
				AddHardBox(verts, uvs, norms, tris,
					new Vector3(-0.0148f, 0.082f, z),
					new Vector3(-0.0135f, 0.104f, z + 0.005f),
					new Vector2(0.65f, 0.3f), new Vector2(0.85f, 0.7f));
				// Right
				AddHardBox(verts, uvs, norms, tris,
					new Vector3( 0.0135f, 0.082f, z),
					new Vector3( 0.0148f, 0.104f, z + 0.005f),
					new Vector2(0.65f, 0.3f), new Vector2(0.85f, 0.7f));
			}

			// Tritium Front Blade Night Sight (with green dot)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.0022f, 0.108f, 0.194f),
				new Vector3( 0.0022f, 0.120f, 0.206f),
				new Vector2(0.03f, 0.90f), new Vector2(0.06f, 0.95f));

			// Tritium Rear U-Notch Combat Sight
			// Left ear
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.009f, 0.108f, -0.044f),
				new Vector3(-0.003f, 0.120f, -0.034f),
				new Vector2(0.92f, 0.90f), new Vector2(0.95f, 0.95f));
			// Right ear
			AddHardBox(verts, uvs, norms, tris,
				new Vector3( 0.003f, 0.108f, -0.044f),
				new Vector3( 0.009f, 0.120f, -0.034f),
				new Vector2(0.95f, 0.90f), new Vector2(0.98f, 0.95f));
			// Center base bar
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.009f, 0.108f, -0.044f),
				new Vector3( 0.009f, 0.113f, -0.034f),
				new Vector2(0.92f, 0.88f), new Vector2(0.98f, 0.92f));

			// Tactical Extractor Claw on right side
			AddHardBox(verts, uvs, norms, tris,
				new Vector3( 0.0132f, 0.088f, 0.022f),
				new Vector3( 0.0152f, 0.098f, 0.038f),
				new Vector2(0.48f, 0.40f), new Vector2(0.55f, 0.60f));

			mesh.SetVertices(verts);
			mesh.SetUVs(0, uvs);
			mesh.SetNormals(norms);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			AssetDatabase.CreateAsset(mesh, $"{MESH_DIR}/Handgun_Slide_Mesh.asset");
			return mesh;
		}

		public static Mesh GenerateBarrelMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "Handgun_Barrel_Mesh";

			List<Vector3> verts = new List<Vector3>();
			List<Vector2> uvs = new List<Vector2>();
			List<Vector3> norms = new List<Vector3>();
			List<int> tris = new List<int>();

			// 1. Squared Match-Grade Chamber Block (fits in ejection port, engraved 9x19)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.011f, 0.076f, 0.036f),
				new Vector3( 0.011f, 0.105f, 0.088f),
				new Vector2(0.40f, 0.35f), new Vector2(0.60f, 0.65f));

			// 2. Fluted Match Barrel Tube (Outer cylinder)
			int segments = 16;
			float radius = 0.0076f;
			float zStart = 0.088f;
			float zEnd = 0.222f;
			Vector3 center = new Vector3(0f, 0.0905f, 0f);

			for (int i = 0; i < segments; i++)
			{
				float a0 = (float)i / segments * Mathf.PI * 2f;
				float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;

				Vector3 p0 = center + new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, zStart);
				Vector3 p1 = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, zStart);
				Vector3 p2 = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, zEnd);
				Vector3 p3 = center + new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, zEnd);

				Vector2 uv0 = new Vector2((float)i / segments, 0.2f);
				Vector2 uv1 = new Vector2((float)(i + 1) / segments, 0.2f);
				Vector2 uv2 = new Vector2((float)(i + 1) / segments, 0.8f);
				Vector2 uv3 = new Vector2((float)i / segments, 0.8f);

				AddHardQuad(verts, uvs, norms, tris, p0, p1, p2, p3, uv0, uv1, uv2, uv3);
			}

			// 3. Crowned Muzzle & Bore (Recessed hollow bore at z = 0.222 down to 0.195)
			float boreRadius = 0.0045f;
			for (int i = 0; i < segments; i++)
			{
				float a0 = (float)i / segments * Mathf.PI * 2f;
				float a1 = (float)(i + 1) / segments * Mathf.PI * 2f;

				// Crown muzzle rim
				Vector3 c0 = center + new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, zEnd);
				Vector3 c1 = center + new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, zEnd);
				Vector3 b1 = center + new Vector3(Mathf.Cos(a1) * boreRadius, Mathf.Sin(a1) * boreRadius, zEnd);
				Vector3 b0 = center + new Vector3(Mathf.Cos(a0) * boreRadius, Mathf.Sin(a0) * boreRadius, zEnd);

				AddHardQuad(verts, uvs, norms, tris, c0, c1, b1, b0, new Vector2(0.1f, 0.1f), new Vector2(0.2f, 0.1f), new Vector2(0.2f, 0.2f), new Vector2(0.1f, 0.2f));

				// Inside rifling barrel bore
				Vector3 depth1 = center + new Vector3(Mathf.Cos(a1) * boreRadius, Mathf.Sin(a1) * boreRadius, 0.195f);
				Vector3 depth0 = center + new Vector3(Mathf.Cos(a0) * boreRadius, Mathf.Sin(a0) * boreRadius, 0.195f);

				AddHardQuad(verts, uvs, norms, tris, b1, b0, depth0, depth1, new Vector2(0f, 0f), new Vector2(0.1f, 0f), new Vector2(0.1f, 0.1f), new Vector2(0f, 0.1f));
			}

			mesh.SetVertices(verts);
			mesh.SetUVs(0, uvs);
			mesh.SetNormals(norms);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			AssetDatabase.CreateAsset(mesh, $"{MESH_DIR}/Handgun_Barrel_Mesh.asset");
			return mesh;
		}

		public static Mesh GenerateMagazineMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "Handgun_Magazine_Mesh";

			List<Vector3> verts = new List<Vector3>();
			List<Vector2> uvs = new List<Vector2>();
			List<Vector3> norms = new List<Vector3>();
			List<int> tris = new List<int>();

			// 1. Double-Stack Steel Magazine Casing (holds 15 rounds)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.010f, -0.075f, -0.048f),
				new Vector3( 0.010f,  0.055f,  0.002f),
				new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.8f));

			// 2. Extended Polymer Baseplate Bumper (+15 RDS logo)
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.015f, -0.088f, -0.060f),
				new Vector3( 0.015f, -0.075f,  0.010f),
				new Vector2(0.15f, 0.02f), new Vector2(0.85f, 0.18f));

			// 3. Top Brass 9x19 Cartridge in feed lips
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.0045f, 0.055f, -0.035f),
				new Vector3( 0.0045f, 0.066f, -0.008f),
				new Vector2(0.40f, 0.82f), new Vector2(0.80f, 0.98f));
			// Copper FMJ Bullet tip
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.0042f, 0.056f, -0.008f),
				new Vector3( 0.0042f, 0.065f,  0.004f),
				new Vector2(0.10f, 0.82f), new Vector2(0.40f, 0.98f));

			mesh.SetVertices(verts);
			mesh.SetUVs(0, uvs);
			mesh.SetNormals(norms);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			AssetDatabase.CreateAsset(mesh, $"{MESH_DIR}/Handgun_Magazine_Mesh.asset");
			return mesh;
		}

		public static Mesh GenerateTriggerMesh()
		{
			Mesh mesh = new Mesh();
			mesh.name = "Handgun_Trigger_Mesh";

			List<Vector3> verts = new List<Vector3>();
			List<Vector2> uvs = new List<Vector2>();
			List<Vector3> norms = new List<Vector3>();
			List<int> tris = new List<int>();

			// Flat-Face Competition / Tactical Blade Trigger with center safety shoe
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.003f, 0.018f, 0.024f),
				new Vector3( 0.003f, 0.046f, 0.034f),
				new Vector2(0.3f, 0.4f), new Vector2(0.7f, 0.6f));
			// Center safety blade dongle
			AddHardBox(verts, uvs, norms, tris,
				new Vector3(-0.001f, 0.020f, 0.034f),
				new Vector3( 0.001f, 0.042f, 0.038f),
				new Vector2(0.45f, 0.45f), new Vector2(0.55f, 0.55f));

			mesh.SetVertices(verts);
			mesh.SetUVs(0, uvs);
			mesh.SetNormals(norms);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			AssetDatabase.CreateAsset(mesh, $"{MESH_DIR}/Handgun_Trigger_Mesh.asset");
			return mesh;
		}

		public static Mesh GenerateUnifiedStaticMesh(Mesh frame, Mesh slide, Mesh barrel, Mesh mag, Mesh trigger)
		{
			Mesh mesh = new Mesh();
			mesh.name = "Handgun_Static_Mesh";

			// 3 Submeshes: 0 = Frame/Trigger, 1 = Slide/Barrel, 2 = Magazine
			List<Vector3> verts = new List<Vector3>();
			List<Vector2> uvs = new List<Vector2>();
			List<Vector3> norms = new List<Vector3>();

			List<int> sub0 = new List<int>(); // Frame & Trigger
			List<int> sub1 = new List<int>(); // Slide & Barrel
			List<int> sub2 = new List<int>(); // Magazine

			// Append Frame
			int base0 = verts.Count;
			verts.AddRange(frame.vertices);
			uvs.AddRange(frame.uv);
			norms.AddRange(frame.normals);
			foreach (int t in frame.triangles) sub0.Add(base0 + t);

			// Append Trigger
			int baseTrig = verts.Count;
			verts.AddRange(trigger.vertices);
			uvs.AddRange(trigger.uv);
			norms.AddRange(trigger.normals);
			foreach (int t in trigger.triangles) sub0.Add(baseTrig + t);

			// Append Slide
			int base1 = verts.Count;
			verts.AddRange(slide.vertices);
			uvs.AddRange(slide.uv);
			norms.AddRange(slide.normals);
			foreach (int t in slide.triangles) sub1.Add(base1 + t);

			// Append Barrel
			int baseBar = verts.Count;
			verts.AddRange(barrel.vertices);
			uvs.AddRange(barrel.uv);
			norms.AddRange(barrel.normals);
			foreach (int t in barrel.triangles) sub1.Add(baseBar + t);

			// Append Magazine
			int base2 = verts.Count;
			verts.AddRange(mag.vertices);
			uvs.AddRange(mag.uv);
			norms.AddRange(mag.normals);
			foreach (int t in mag.triangles) sub2.Add(base2 + t);

			mesh.SetVertices(verts);
			mesh.SetUVs(0, uvs);
			mesh.SetNormals(norms);
			mesh.subMeshCount = 3;
			mesh.SetTriangles(sub0, 0);
			mesh.SetTriangles(sub1, 1);
			mesh.SetTriangles(sub2, 2);

			mesh.RecalculateTangents();
			mesh.RecalculateBounds();

			AssetDatabase.CreateAsset(mesh, $"{MESH_DIR}/Handgun_Static_Mesh.asset");
			return mesh;
		}

		private static void AddHardQuad(List<Vector3> verts, List<Vector2> uvs, List<Vector3> norms, List<int> tris,
			Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3,
			Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3)
		{
			Vector3 n = Vector3.Cross(v1 - v0, v2 - v0).normalized;
			int idx = verts.Count;
			verts.Add(v0); verts.Add(v1); verts.Add(v2); verts.Add(v3);
			uvs.Add(uv0); uvs.Add(uv1); uvs.Add(uv2); uvs.Add(uv3);
			norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
			tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
			tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
		}

		private static void AddHardBox(List<Vector3> verts, List<Vector2> uvs, List<Vector3> norms, List<int> tris,
			Vector3 min, Vector3 max, Vector2 uvMin, Vector2 uvMax)
		{
			Vector3 p0 = new Vector3(min.x, min.y, min.z);
			Vector3 p1 = new Vector3(max.x, min.y, min.z);
			Vector3 p2 = new Vector3(max.x, max.y, min.z);
			Vector3 p3 = new Vector3(min.x, max.y, min.z);
			Vector3 p4 = new Vector3(min.x, min.y, max.z);
			Vector3 p5 = new Vector3(max.x, min.y, max.z);
			Vector3 p6 = new Vector3(max.x, max.y, max.z);
			Vector3 p7 = new Vector3(min.x, max.y, max.z);

			// Front (+Z)
			AddHardQuad(verts, uvs, norms, tris, p4, p5, p6, p7, new Vector2(uvMin.x, uvMin.y), new Vector2(uvMax.x, uvMin.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMin.x, uvMax.y));
			// Back (-Z)
			AddHardQuad(verts, uvs, norms, tris, p1, p0, p3, p2, new Vector2(uvMin.x, uvMin.y), new Vector2(uvMax.x, uvMin.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMin.x, uvMax.y));
			// Left (-X)
			AddHardQuad(verts, uvs, norms, tris, p0, p4, p7, p3, new Vector2(uvMin.x, uvMin.y), new Vector2(uvMax.x, uvMin.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMin.x, uvMax.y));
			// Right (+X)
			AddHardQuad(verts, uvs, norms, tris, p5, p1, p2, p6, new Vector2(uvMin.x, uvMin.y), new Vector2(uvMax.x, uvMin.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMin.x, uvMax.y));
			// Top (+Y)
			AddHardQuad(verts, uvs, norms, tris, p7, p6, p2, p3, new Vector2(uvMin.x, uvMin.y), new Vector2(uvMax.x, uvMin.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMin.x, uvMax.y));
			// Bottom (-Y)
			AddHardQuad(verts, uvs, norms, tris, p0, p1, p5, p4, new Vector2(uvMin.x, uvMin.y), new Vector2(uvMax.x, uvMin.y), new Vector2(uvMax.x, uvMax.y), new Vector2(uvMin.x, uvMax.y));
		}

		// =========================================================================
		// 5. HUD ICON (512x512 TACTICAL SILHOUETTE)
		// =========================================================================

		public static Texture2D GenerateHUDIcon()
		{
			int s = 512;
			Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
			Color transparent = new Color(0, 0, 0, 0);

			for (int y = 0; y < s; y++)
			{
				for (int x = 0; x < s; x++)
				{
					tex.SetPixel(x, y, transparent);
				}
			}

			Color iconFill = new Color(0.18f, 0.85f, 0.95f, 0.95f);
			Color glowDot = new Color(0.2f, 1.0f, 0.4f, 1f);

			// Draw crisp tactical handgun silhouette on 512x512
			for (int y = 80; y < 440; y++)
			{
				float ny = (float)y / s;
				for (int x = 60; x < 460; x++)
				{
					float nx = (float)x / s;

					// Slide: nx 0.22 to 0.86, ny 0.58 to 0.72
					bool inSlide = (nx >= 0.22f && nx <= 0.86f && ny >= 0.58f && ny <= 0.72f);
					// Front Sight: nx 0.82 to 0.85, ny 0.72 to 0.76
					bool inFSight = (nx >= 0.82f && nx <= 0.85f && ny >= 0.72f && ny <= 0.76f);
					// Rear Sight: nx 0.24 to 0.28, ny 0.72 to 0.76
					bool inRSight = (nx >= 0.24f && nx <= 0.28f && ny >= 0.72f && ny <= 0.76f);
					// Frame Rail: nx 0.45 to 0.84, ny 0.52 to 0.58
					bool inRail = (nx >= 0.45f && nx <= 0.84f && ny >= 0.52f && ny <= 0.58f);
					// Trigger Guard
					bool inTGuard = (nx >= 0.40f && nx <= 0.54f && ny >= 0.36f && ny <= 0.52f);
					bool inTGuardHole = (nx >= 0.44f && nx <= 0.50f && ny >= 0.40f && ny <= 0.48f);
					// Grip: angled from nx 0.30 to 0.44, ny 0.16 to 0.56
					float gripCenterX = Mathf.Lerp(0.32f, 0.39f, (ny - 0.16f) / 0.40f);
					bool inGrip = (Mathf.Abs(nx - gripCenterX) < 0.055f && ny >= 0.16f && ny <= 0.56f);

					if ((inSlide || inFSight || inRSight || inRail || (inTGuard && !inTGuardHole) || inGrip))
					{
						tex.SetPixel(x, y, iconFill);
					}
					// Tritium dots
					if (Vector2.Distance(new Vector2(nx, ny), new Vector2(0.835f, 0.745f)) < 0.012f ||
					    Vector2.Distance(new Vector2(nx, ny), new Vector2(0.26f, 0.745f)) < 0.010f)
					{
						tex.SetPixel(x, y, glowDot);
					}
				}
			}

			tex.Apply();
			File.WriteAllBytes($"{TEXTURE_DIR}/Handgun_Icon.png", tex.EncodeToPNG());
			AssetDatabase.Refresh();

			// Set sprite import settings
			TextureImporter ti = AssetImporter.GetAtPath($"{TEXTURE_DIR}/Handgun_Icon.png") as TextureImporter;
			if (ti != null)
			{
				ti.textureType = TextureImporterType.Sprite;
				ti.spriteImportMode = SpriteImportMode.Single;
				ti.alphaIsTransparency = true;
				ti.SaveAndReimport();
			}

			return tex;
		}

		// =========================================================================
		// 6. WEAPON & PICKUP PREFAB CONSTRUCTION
		// =========================================================================

		public static GameObject BuildWeaponPrefab(Mesh frameMesh, Mesh slideMesh, Mesh barrelMesh, Mesh magMesh, Mesh triggerMesh, Texture2D icon)
		{
			GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Weapons/PistolBase.prefab");
			GameObject instance = PrefabUtility.InstantiatePrefab(basePrefab) as GameObject;
			instance.name = "TacticalHandgun_01";

			Material frameMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Frame.mat");
			Material slideMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Slide.mat");
			Material magMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Magazine.mat");

			Transform visuals = instance.transform.Find("Visuals");
			// Clear any default visuals
			for (int i = visuals.childCount - 1; i >= 0; i--)
			{
				UnityEngine.Object.DestroyImmediate(visuals.GetChild(i).gameObject);
			}

			// Root Gun under Visuals
			GameObject gunRoot = new GameObject("Gun");
			gunRoot.transform.SetParent(visuals, false);
			gunRoot.transform.localPosition = Vector3.zero;
			gunRoot.transform.localRotation = Quaternion.identity;

			// Frame
			GameObject frameObj = new GameObject("Frame");
			frameObj.transform.SetParent(gunRoot.transform, false);
			var mfFrame = frameObj.AddComponent<MeshFilter>();
			mfFrame.sharedMesh = frameMesh;
			var mrFrame = frameObj.AddComponent<MeshRenderer>();
			mrFrame.sharedMaterial = frameMat;

			// Slide (will blow back on fire!)
			GameObject slideObj = new GameObject("Slide");
			slideObj.transform.SetParent(gunRoot.transform, false);
			var mfSlide = slideObj.AddComponent<MeshFilter>();
			mfSlide.sharedMesh = slideMesh;
			var mrSlide = slideObj.AddComponent<MeshRenderer>();
			mrSlide.sharedMaterial = slideMat;

			// Barrel (will tilt slightly up on Browning lockup)
			GameObject barrelObj = new GameObject("Barrel");
			barrelObj.transform.SetParent(gunRoot.transform, false);
			var mfBarrel = barrelObj.AddComponent<MeshFilter>();
			mfBarrel.sharedMesh = barrelMesh;
			var mrBarrel = barrelObj.AddComponent<MeshRenderer>();
			mrBarrel.sharedMaterial = slideMat;

			// Magazine (detachable 15 rounds)
			GameObject magObj = new GameObject("Magazine");
			magObj.transform.SetParent(gunRoot.transform, false);
			var mfMag = magObj.AddComponent<MeshFilter>();
			mfMag.sharedMesh = magMesh;
			var mrMag = magObj.AddComponent<MeshRenderer>();
			mrMag.sharedMaterial = magMat;

			// Trigger
			GameObject triggerObj = new GameObject("Trigger");
			triggerObj.transform.SetParent(gunRoot.transform, false);
			var mfTrigger = triggerObj.AddComponent<MeshFilter>();
			mfTrigger.sharedMesh = triggerMesh;
			var mrTrigger = triggerObj.AddComponent<MeshRenderer>();
			mrTrigger.sharedMaterial = frameMat;

			// Attach Slide Blowback Controller
			HitscanWeapon weapon = instance.GetComponent<HitscanWeapon>();
			var blowback = gunRoot.AddComponent<TacticalSlideBlowback>();
			blowback.SetTargets(weapon, slideObj.transform, barrelObj.transform, triggerObj.transform);

			string prefabPath = $"{PREFAB_DIR}/TacticalHandgun_01.prefab";
			GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
			UnityEngine.Object.DestroyImmediate(instance);
			return savedPrefab;
		}

		public static GameObject BuildPickupPrefab(GameObject weaponPrefab, Mesh staticMesh)
		{
			GameObject basePickup = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TPSBR/Prefabs/Pickups/Weapons/PistolPickupBase.prefab");
			GameObject instance = PrefabUtility.InstantiatePrefab(basePickup) as GameObject;
			instance.name = "TacticalHandgunPickup.TacticalHandgun_01";

			Material frameMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Frame.mat");
			Material slideMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Slide.mat");
			Material magMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Magazine.mat");

			Transform weaponRoot = instance.transform.Find("WeaponRoot");
			if (weaponRoot != null)
			{
				for (int i = weaponRoot.childCount - 1; i >= 0; i--)
				{
					UnityEngine.Object.DestroyImmediate(weaponRoot.GetChild(i).gameObject);
				}

				GameObject visual = new GameObject("Visuals");
				visual.transform.SetParent(weaponRoot, false);
				var mf = visual.AddComponent<MeshFilter>();
				mf.sharedMesh = staticMesh;
				var mr = visual.AddComponent<MeshRenderer>();
				mr.sharedMaterials = new Material[] { frameMat, slideMat, magMat };
			}

			// Wire up WeaponPickup / DynamicPickup
			var dynamicPickup = instance.GetComponent<DynamicPickup>();
			if (dynamicPickup != null)
			{
				var so = new SerializedObject(dynamicPickup);
				var wpnProp = so.FindProperty("_weaponPrefab");
				if (wpnProp != null)
				{
					wpnProp.objectReferenceValue = weaponPrefab.GetComponent<Weapon>();
					so.ApplyModifiedProperties();
				}
			}

			string pickupPath = $"{PICKUP_DIR}/TacticalHandgunPickup.TacticalHandgun_01.prefab";
			GameObject savedPickup = PrefabUtility.SaveAsPrefabAsset(instance, pickupPath);
			UnityEngine.Object.DestroyImmediate(instance);
			return savedPickup;
		}

		// =========================================================================
		// 7. WEAPON STATS, AUDIO & RECOIL CONFIGURATION
		// =========================================================================

		public static void ConfigureHandgunCombatAndAudio(GameObject weaponPrefab)
		{
			var so = new SerializedObject(weaponPrefab.GetComponent<HitscanWeapon>());

			// General & Firearm
			so.FindProperty("_displayName").stringValue = "TAC-9 Tactical Combat Handgun";
			so.FindProperty("_nameShortcut").stringValue = "TAC-9";
			so.FindProperty("_weaponID").stringValue = "Weapons.TacticalHandgun_01";
			so.FindProperty("_maxMagazineAmmo").intValue = 15;
			so.FindProperty("_initialAmmo").intValue = 75;
			so.FindProperty("_maxWeaponAmmo").intValue = 120;
			so.FindProperty("_reloadTime").floatValue = 1.75f;
			so.FindProperty("_cadence").intValue = 450;
			so.FindProperty("_damageMultiplier").floatValue = 1.25f; // High-stopping power 9mm
			so.FindProperty("_fireOnKeyDownOnly").boolValue = true; // Crisp semi-auto

			// Dispersion
			so.FindProperty("_minDispersion").floatValue = 0.25f;
			so.FindProperty("_minFireDispersion").floatValue = 0.5f;
			so.FindProperty("_maxFireDispersion").floatValue = 5.0f;
			so.FindProperty("_recoilAimMultiplier").floatValue = 0.65f;

			// Audio clips
			AudioClip fireClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Pistol_Fire.wav");
			AudioClip reloadClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Pistol_MagIn.wav");
			AudioClip readyClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AUDIO_DIR}/Pistol_SlideRack.wav");

			var fireProp = so.FindProperty("_fireSound.Clips");
			if (fireProp != null)
			{
				fireProp.arraySize = 1;
				fireProp.GetArrayElementAtIndex(0).objectReferenceValue = fireClip;
			}
			var reloadProp = so.FindProperty("_reloadSound.Clips");
			if (reloadProp != null)
			{
				reloadProp.arraySize = 1;
				reloadProp.GetArrayElementAtIndex(0).objectReferenceValue = reloadClip;
			}
			var readyProp = so.FindProperty("_readySound.Clips");
			if (readyProp != null)
			{
				readyProp.arraySize = 1;
				readyProp.GetArrayElementAtIndex(0).objectReferenceValue = readyClip;
			}

			// Icon
			Sprite iconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TEXTURE_DIR}/Handgun_Icon.png");
			var iconProp = so.FindProperty("_icon");
			if (iconProp != null) iconProp.objectReferenceValue = iconSprite;

			so.ApplyModifiedProperties();
			EditorUtility.SetDirty(weaponPrefab);
		}

		// =========================================================================
		// 8. SCENE PLACEMENT IN FIRING RANGE (GAME.UNITY)
		// =========================================================================

		public static void PlaceHandgunInFiringRange(GameObject pickupPrefab)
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

			// Clean existing if any
			if (pickupsRoot != null)
			{
				var existing = pickupsRoot.Find("TacticalHandgunPickup_FiringRange");
				if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

				GameObject instance = PrefabUtility.InstantiatePrefab(pickupPrefab) as GameObject;
				instance.name = "TacticalHandgunPickup_FiringRange";
				instance.transform.SetParent(pickupsRoot, false);
				// Table position next to Katana (-2.2, 0.95, 0.6)
				instance.transform.localPosition = new Vector3(-1.75f, 0.95f, 0.60f);
				instance.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);

				UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
				UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
				Debug.Log("<color=#00FF88>[Tactical Handgun] Placed TacticalHandgunPickup_FiringRange in Game.unity weapon table at (-1.75, 0.95, 0.6)!</color>");
			}

			UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
		}

		// =========================================================================
		// 9. SHOP CATALOG INTEGRATION
		// =========================================================================

		public static void AssignHandgunToShop()
		{
			Sprite icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{TEXTURE_DIR}/Handgun_Icon.png");
			string scriptPath = "Assets/TPSBR/Scripts/UI/MenuViews/UIShopView.cs";
			if (File.Exists(scriptPath))
			{
				string text = File.ReadAllText(scriptPath);
				if (!text.Contains("shop_wpn_tactical_handgun"))
				{
					string target = "_catalog.Add(new ShopItem {\r\n\t\t\t\tID = \"shop_wpn_katana\",";
					if (!text.Contains(target)) target = "_catalog.Add(new ShopItem {\n\t\t\t\tID = \"shop_wpn_katana\",";

					string insertion = @"_catalog.Add(new ShopItem {
				ID = ""shop_wpn_tactical_handgun"",
				DisplayName = ""TAC-9 Combat Handgun"",
				Category = EShopCategory.Weapons,
				Description = ""Military 9x19mm tactical handgun with 15-round double-stack magazine, MIL-STD-1913 Picatinny rail, slide blowback recoil, and glowing tritium night sights."",
				Price = 800,
				Icon = _katanaIcon != null ? _katanaIcon : _rifleIcon
			});

			" + target;

					if (text.Contains(target))
					{
						text = text.Replace(target, insertion);
						File.WriteAllText(scriptPath, text);
						Debug.Log("<color=#00FF88>[Tactical Handgun] Added TAC-9 Handgun to UIShopView catalog (800 Coins)!</color>");
					}
				}
			}
		}

		// =========================================================================
		// 10. STUDIO PREVIEW SHOWCASE IMAGE RENDERING
		// =========================================================================

		public static void RenderShowcaseImage(Mesh frame, Mesh slide, Mesh barrel, Mesh mag, Mesh trigger)
		{
			GameObject stage = new GameObject("Handgun_Showcase_Stage");
			try
			{
				Material frameMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Frame.mat");
				Material slideMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Slide.mat");
				Material magMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIAL_DIR}/M_Handgun_Magazine.mat");

				GameObject gun = new GameObject("Gun");
				gun.transform.SetParent(stage.transform, false);
				// Showcase pose: angled 3/4 beauty view showing ejection port, serrations, rail, grip & sights
				gun.transform.localPosition = new Vector3(0f, 0.015f, 0f);
				gun.transform.localRotation = Quaternion.Euler(12f, 74f, -6f);

				// Frame
				var fObj = new GameObject("Frame");
				fObj.transform.SetParent(gun.transform, false);
				fObj.AddComponent<MeshFilter>().sharedMesh = frame;
				fObj.AddComponent<MeshRenderer>().sharedMaterial = frameMat;

				// Slide
				var sObj = new GameObject("Slide");
				sObj.transform.SetParent(gun.transform, false);
				sObj.AddComponent<MeshFilter>().sharedMesh = slide;
				sObj.AddComponent<MeshRenderer>().sharedMaterial = slideMat;

				// Barrel
				var bObj = new GameObject("Barrel");
				bObj.transform.SetParent(gun.transform, false);
				bObj.AddComponent<MeshFilter>().sharedMesh = barrel;
				bObj.AddComponent<MeshRenderer>().sharedMaterial = slideMat;

				// Magazine
				var mObj = new GameObject("Magazine");
				mObj.transform.SetParent(gun.transform, false);
				mObj.AddComponent<MeshFilter>().sharedMesh = mag;
				mObj.AddComponent<MeshRenderer>().sharedMaterial = magMat;

				// Trigger
				var tObj = new GameObject("Trigger");
				tObj.transform.SetParent(gun.transform, false);
				tObj.AddComponent<MeshFilter>().sharedMesh = trigger;
				tObj.AddComponent<MeshRenderer>().sharedMaterial = frameMat;

				// Studio Lights
				GameObject light1 = new GameObject("KeyLight");
				light1.transform.SetParent(stage.transform, false);
				var l1 = light1.AddComponent<Light>();
				l1.type = LightType.Directional;
				l1.intensity = 2.8f;
				l1.color = new Color(1.0f, 0.96f, 0.90f);
				light1.transform.rotation = Quaternion.Euler(32f, 25f, 0f);

				GameObject light2 = new GameObject("FillLight");
				light2.transform.SetParent(stage.transform, false);
				var l2 = light2.AddComponent<Light>();
				l2.type = LightType.Directional;
				l2.intensity = 1.4f;
				l2.color = new Color(0.70f, 0.85f, 1.0f);
				light2.transform.rotation = Quaternion.Euler(-20f, -145f, 0f);

				GameObject light3 = new GameObject("RimLight");
				light3.transform.SetParent(stage.transform, false);
				var l3 = light3.AddComponent<Light>();
				l3.type = LightType.Directional;
				l3.intensity = 2.4f;
				l3.color = new Color(0.2f, 1.0f, 0.55f);
				light3.transform.rotation = Quaternion.Euler(15f, -40f, 0f);

				// Camera
				GameObject camObj = new GameObject("ShowcaseCam");
				camObj.transform.SetParent(stage.transform, false);
				var cam = camObj.AddComponent<Camera>();
				cam.clearFlags = CameraClearFlags.SolidColor;
				cam.backgroundColor = new Color(0.07f, 0.08f, 0.10f, 1f);
				cam.fieldOfView = 28f;
				cam.nearClipPlane = 0.01f;
				cam.farClipPlane = 10f;
				camObj.transform.position = new Vector3(0.04f, 0.045f, -0.42f);
				camObj.transform.LookAt(new Vector3(0.04f, 0.01f, 0.0f));

				int width = 1920;
				int height = 1080;
				RenderTexture rt = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
				cam.targetTexture = rt;
				cam.Render();

				RenderTexture.active = rt;
				Texture2D screenShot = new Texture2D(width, height, TextureFormat.RGB24, false);
				screenShot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
				screenShot.Apply();

				cam.targetTexture = null;
				RenderTexture.active = null;
				RenderTexture.ReleaseTemporary(rt);

				string artifactPath = "C:/Users/hp/.gemini/antigravity/brain/62757336-c0ad-488e-94eb-ea37673f0e99/tactical_handgun_showcase_preview.png";
				File.WriteAllBytes(artifactPath, screenShot.EncodeToPNG());
				Debug.Log($"<color=#00FF88>[Tactical Handgun] Rendered showcase preview image: {artifactPath}</color>");
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(stage);
			}
		}
	}
}
