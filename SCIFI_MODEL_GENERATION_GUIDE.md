# 🚀 Antigravity Autonomous 3D Asset & Unity Prefab Generation Guide
### (સાય-ફાઇ મોડલ, PBR મટિરિયલ્સ, એનિમેશન્સ અને નેટવર્ક્ડ પ્રિફેબ ડેવલપમેન્ટ માર્ગદર્શિકા)

> **ઉદ્દેશ્ય (Purpose):**  
> આ ડોક્યુમેન્ટ કોઈપણ **Antigravity AI Agent** માટે એક સંપૂર્ણ બ્લુપ્રિન્ટ (Blueprint) છે. જ્યારે પણ તમે આ ફાઇલ કોઈપણ નવા Antigravity ચેટ સત્રમાં આપશો, ત્યારે એજન્ટ આ જ સ્ટાન્ડર્ડ અને પાઇપલાઇન મુજબ સંપૂર્ણપણે સ્વાયત્ત (autonomously) રીતે કોઈપણ 3D મિલિટરી/સાય-ફાઇ મોડલ, PBR મટિરિયલ્સ, એનિમેશન અને નેટવર્ક્ડ પ્રિફેબ બનાવી આપશે.

---

## 📋 સેક્શન 1: Antigravity માટે ડાયરેક્ટ કોપી-પેસ્ટ પ્રોમ્પ્ટ (Agent Prompt Template)

કોઈપણ નવા Antigravity ચેટમાં નવું મોડલ બનાવડાવવા માટે નીચેનો પ્રોમ્પ્ટ કોપી કરીને આપો:

```text
Please build a complete, production-ready, interactive 3D asset for our Unity URP Multiplayer project following the exact pipeline specified in SCIFI_MODEL_GENERATION_GUIDE.md.

Asset Target: [તમારા મોડલનું નામ, દા.ત. "Sci-Fi Military Loot Crate" અથવા "Sci-Fi Ammo Station" અથવા "Tactical Turret"]
Requirements:
1. Procedural 3D OBJ & MTL generation with clean modular sub-meshes (Chassis, Moving Parts/Lid, Hydraulics/Pistons, Emissive Lights, Interior Cavities).
2. Double-Sided PBR URP Lit materials with _Cull: 0 so no faces disappear from any camera angle. Include HDR Emissive channels for status lighting.
3. Programmatic legacy animation clips (.anim) with smooth cubic interpolation for mechanical open/close motions.
4. Unity Prefab assembly via Unity_RunCommand tool. Hook into existing gameplay scripts using SerializedObject (never directly reference external Fusion/NetworkTRSP assemblies to avoid CS0012 compilation errors).
5. Studio lighting camera render capturing verification renders (Closed state, Open state, and Interior detail) and compile a showcase composite image.
6. Provide clickable file links (file:///) for all generated assets.
```

---

## 🏗️ સેક્શન 2: પાઇપલાઇનના 5 મુખ્ય તબક્કા (The 5-Phase Pipeline)

```
[Phase 1: Procedural 3D Modeling]
       ↓ (Generates .obj + .mtl with modular sub-meshes)
[Phase 2: Two-Sided PBR Materials]
       ↓ (URP Lit, _Cull: 0, Metallic, Smoothness, HDR Emission)
[Phase 3: Programmatic Animation Clips]
       ↓ (Legacy .anim curves: Lid hinge rotation & Piston translation)
[Phase 4: Unity Prefab Assembly via MCP]
       ↓ (Clones base prefab, swaps visual hierarchy, wires SerializedProperties)
[Phase 5: Studio Render Verification]
       ↓ (Instantiates prefab in studio scene, renders PNGs, compiles showcase)
[Done: Game-Ready Asset]
```

---

## 💻 સેક્શન 3: તબક્કાવાર સ્ક્રિપ્ટ્સ અને કોડ ટેમ્પ્લેટ્સ (Implementation Code)

### તબક્કો 1: Python દ્વારા મોડ્યુલર 3D OBJ મોડલ જનરેશન
મોડલને મોડ્યુલર સબ-મેશમાં વિભાજિત કરવું અનિવાર્ય છે જેથી યુનિટીમાં દરેક ભાગ અલગથી એનિમેટ થઈ શકે.

```python
# build_modular_model.py
import os

def create_scifi_model(output_obj_path, output_mtl_path):
    obj_lines = []
    mtl_lines = []

    mtl_filename = os.path.basename(output_mtl_path)
    obj_lines.append(f"mtllib {mtl_filename}\n")

    # Global vertex & normal counters (1-based indexing for OBJ)
    v_idx = 1
    vn_idx = 1

    def add_box(part_name, material_name, cx, cy, cz, sx, sy, sz):
        nonlocal v_idx, vn_idx
        obj_lines.append(f"\no {part_name}")
        obj_lines.append(f"g {part_name}")
        obj_lines.append(f"usemtl {material_name}")

        hx, hy, hz = sx / 2.0, sy / 2.0, sz / 2.0
        # 8 corners
        corners = [
            (cx - hx, cy - hy, cz - hz),
            (cx + hx, cy - hy, cz - hz),
            (cx + hx, cy + hy, cz - hz),
            (cx - hx, cy + hy, cz - hz),
            (cx - hx, cy - hy, cz + hz),
            (cx + hx, cy - hy, cz + hz),
            (cx + hx, cy + hy, cz + hz),
            (cx - hx, cy + hy, cz + hz),
        ]
        for x, y, z in corners:
            obj_lines.append(f"v {x:.4f} {y:.4f} {z:.4f}")

        # 6 face normals
        normals = [
            (0, 0, -1),  # Front
            (0, 0, 1),   # Back
            (-1, 0, 0),  # Left
            (1, 0, 0),   # Right
            (0, 1, 0),   # Top
            (0, -1, 0),  # Bottom
        ]
        for nx, ny, nz in normals:
            obj_lines.append(f"vn {nx} {ny} {nz}")

        # 6 Quad faces (v/vt/vn)
        faces = [
            ([1, 4, 3, 2], vn_idx + 0), # Front
            ([6, 7, 8, 5], vn_idx + 1), # Back
            ([5, 8, 4, 1], vn_idx + 2), # Left
            ([2, 3, 7, 6], vn_idx + 3), # Right
            ([4, 8, 7, 3], vn_idx + 4), # Top
            ([5, 1, 2, 6], vn_idx + 5), # Bottom
        ]
        for f_verts, n_idx in faces:
            f_str = " ".join([f"{v + v_idx - 1}//{n_idx}" for v in f_verts])
            obj_lines.append(f"f {f_str}")

        v_idx += 8
        vn_idx += 6

    # 1. Base / Armored Chassis
    add_box("Crate_Chassis", "M_Crate_Armor", 0.0, 0.16, 0.0, 1.10, 0.32, 0.65)
    # 2. Interior Tactical Cavity
    add_box("Crate_Interior", "M_Crate_Interior", 0.0, 0.18, 0.0, 0.94, 0.20, 0.52)
    # 3. Articulated Top Lid
    add_box("Crate_Lid", "M_Crate_Armor", 0.0, 0.38, 0.0, 1.12, 0.12, 0.67)
    # 4. Telescopic Hydraulic Pistons (Left & Right)
    add_box("Piston_Left_Base", "M_Crate_DarkSteel", -0.52, 0.24, -0.15, 0.04, 0.18, 0.04)
    add_box("Piston_Left_Rod", "M_Crate_Chrome", -0.52, 0.32, -0.15, 0.024, 0.16, 0.024)
    add_box("Piston_Right_Base", "M_Crate_DarkSteel", 0.52, 0.24, -0.15, 0.04, 0.18, 0.04)
    add_box("Piston_Right_Rod", "M_Crate_Chrome", 0.52, 0.32, -0.15, 0.024, 0.16, 0.024)
    # 5. Dual-State Emissive Status Lights
    add_box("Neon_Locked", "M_Crate_NeonRed", 0.0, 0.35, 0.33, 0.20, 0.03, 0.015)
    add_box("Neon_Unlocked", "M_Crate_NeonCyan", 0.0, 0.22, 0.27, 0.18, 0.02, 0.015)

    with open(output_obj_path, "w", encoding="utf-8") as f:
        f.write("\n".join(obj_lines))
    print(f"OBJ written: {output_obj_path}")
```

---

### તબક્કો 2: ડબલ-સાઇડેડ URP PBR મટિરિયલ્સ (Universal Render Pipeline)

> [!IMPORTANT]
> **_Cull: 0 નો નિયમ (Rule of Two-Sided Rendering):**  
> યુનિટીના ડિફોલ્ટ મટિરિયલમાં બેકફેસ કલિંગ (`_Cull: 2`) હોય છે, જેથી જ્યારે ક્રેટનું ઢાંકણું ખૂલે છે ત્યારે અંદરની બાજુ અદ્રશ્ય (invisibly transparent) થઈ જાય છે. હંમેશા `_Cull: 0` અને `_DoubleSidedGI: 1` સેટ કરો.

મટિરિયલ્સ બનાવવાની C# સ્ક્રિપ્ટ (`Unity_RunCommand`):
```csharp
Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
mat.SetColor("_BaseColor", new Color(0.18f, 0.20f, 0.22f, 1f));
mat.SetFloat("_Metallic", 0.85f);
mat.SetFloat("_Smoothness", 0.65f);
mat.SetFloat("_Cull", 0f); // 0 = Double-Sided (Off), 2 = Back (Default)
mat.SetFloat("_DoubleSidedGI", 1f);

// નિયોન ઇમિશિવ મટિરિયલ માટે:
mat.EnableKeyword("_EMISSION");
mat.SetColor("_EmissionColor", new Color(0.1f, 2.8f, 3.0f) * 1.5f); // HDR Cyan
```

---

### તબક્કો 3: પ્રોગ્રામેટિક લીગસી એનિમેશન ક્લિપ્સ (.anim)

`TPSBR.ItemBox` લીગસી `Animation` કોમ્પોનન્ટ વાપરે છે. હાઇડ્રોલિક પિસ્ટન અને હિન્જ સાથે લિડ ખોલવા માટે નીચે મુજબ એનિમેશન ક્લિપ જનરેટ કરો:

```csharp
AnimationClip openClip = new AnimationClip();
openClip.legacy = true;

// 1. Lid hinge rotation (-75 ડિગ્રી પાછળની તરફ)
AnimationCurve rotX = AnimationCurve.EaseInOut(0f, 0f, 0.8f, -75f);
openClip.SetCurve("Box/LidPivot", typeof(Transform), "localEulerAnglesRaw.x", rotX);

// 2. Hydraulic Rod telescopic extension (પિસ્ટન રોડ લંબાવવો)
AnimationCurve pLeftZ = AnimationCurve.EaseInOut(0f, 0f, 0.8f, -0.09f);
AnimationCurve pLeftY = AnimationCurve.EaseInOut(0f, 0f, 0.8f, 0.05f);
openClip.SetCurve("Box/LidPivot/LidVisuals/Piston_Left_Rod", typeof(Transform), "localPosition.z", pLeftZ);
openClip.SetCurve("Box/LidPivot/LidVisuals/Piston_Left_Rod", typeof(Transform), "localPosition.y", pLeftY);

AssetDatabase.CreateAsset(openClip, "Assets/TPSBR/Animations/Gameplay/SciFiCrate_Open.anim");
```

---

### તબક્કો 4: યુનિટી પ્રિફેબ એસેમ્બલી અને નેટવર્ક બાઇન્ડિંગ (Unity_RunCommand)

> [!CAUTION]
> **ક્રિટિકલ એરર ચેતવણી (CS0012 Prevention):**  
> `Unity_RunCommand` માં ડાયનેમિક C# કમ્પાઇલ કરતી વખતે `TPSBR.ItemBox` કે `Fusion.NetworkTRSP` ટાઇપને ક્યારેય સીધી (direct type cast) ન વાપરો! અન્યથા કમ્પાઇલર `CS0012: The type 'NetworkTRSP' is defined in an assembly that is not referenced` એરર આપશે.  
> **સોલ્યુશન:** હંમેશા `MonoBehaviour` રિફ્લેક્શન અને `SerializedObject` વાપરો.

```csharp
using UnityEngine;
using UnityEditor;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        string basePrefabPath = "Assets/TPSBR/Prefabs/Gameplay/ItemBox.prefab";
        string targetPrefabPath = "Assets/TPSBR/Prefabs/Gameplay/SciFiLootCrate.prefab";

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(basePrefabPath));
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        inst.name = "SciFiLootCrate";

        Transform box = inst.transform.Find("Box");
        // જૂની વિઝ્યુઅલ મેશ હટાવીને નવી મોડ્યુલર મેશ ગોઠવવી
        Transform oldBase = box.Find("Base");
        if (oldBase != null) Object.DestroyImmediate(oldBase.gameObject);
        Transform oldLid = box.Find("Lid");
        if (oldLid != null) Object.DestroyImmediate(oldLid.gameObject);

        // LidPivot પાછળના હિન્જ પોઈન્ટ (0, 0.38, -0.34) પર બનાવવો
        Vector3 hingePivot = new Vector3(0f, 0.38f, -0.34f);
        GameObject lidPivot = new GameObject("LidPivot");
        lidPivot.transform.SetParent(box, false);
        lidPivot.transform.localPosition = hingePivot;

        GameObject lidVisuals = new GameObject("LidVisuals");
        lidVisuals.transform.SetParent(lidPivot.transform, false);
        lidVisuals.transform.localPosition = -hingePivot; // Compensate center

        // ItemBox કમ્પોનન્ટ પ્રોપર્ટીઝને SerializedObject દ્વારા અપડેટ કરવી
        foreach (var mb in inst.GetComponents<MonoBehaviour>())
        {
            if (mb.GetType().Name == "ItemBox")
            {
                SerializedObject so = new SerializedObject(mb);
                so.FindProperty("_openAnimation").objectReferenceValue = openClip;
                so.FindProperty("_closeAnimation").objectReferenceValue = closeClip;
                so.FindProperty("_lockedState").objectReferenceValue = neonLocked.transform;
                so.FindProperty("_unlockedState").objectReferenceValue = neonUnlocked.transform;
                so.FindProperty("_interactionName").stringValue = "Sci-Fi Military Loot Crate";
                so.FindProperty("_interactionDescription").stringValue = "Press [E] to Unlock & Open";
                so.ApplyModifiedProperties();
                result.Log("ItemBox properties wired safely via SerializedObject.");
            }
        }

        PrefabUtility.SaveAsPrefabAsset(inst, targetPrefabPath);
        Object.DestroyImmediate(inst);
        result.Log("Prefab saved successfully!");
    }
}
```

---

### તબક્કો 5: સ્ટુડિયો લાઇટિંગ અને ઓટોમેટેડ રેન્ડર વેરિફિકેશન
એજન્ટ માનવ ઇનપુટ વગર પરિણામ જાતે ચકાસી શકે તે માટે યુનિટીમાંથી સીધું રેન્ડર કરે છે:

```csharp
// Studio Stage Setup
GameObject stage = new GameObject("StudioStage");
Camera cam = stage.AddComponent<Camera>();
cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 1f);
cam.transform.position = new Vector3(1.3f, 1.1f, -1.5f);
cam.transform.LookAt(new Vector3(0f, 0.28f, -0.05f));

// 3-Point Studio Lighting (Key, Fill, Rim)
// Render Closed State -> Render Open State -> Render Interior Tray
// Save to PNG via Texture2D.EncodeToPNG()
```

---

## 🛡️ સામાન્ય ભૂલો અને તેના ઉકેલો (Troubleshooting & Best Practices)

| સમસ્યા / ભૂલ (Issue) | કારણ (Root Cause) | ઉકેલ (Solution) |
|---|---|---|
| **CS0012 Compilation Error** | `Unity_RunCommand` માં Fusion અથવા Assembly-CSharp ટાઇપ્સ સીધી વાપરવાથી એસેમ્બલી મિસિંગ ગણાય છે. | ક્યારેય સીધી ટાઇપ ન વાપરો; `mb.GetType().Name == "ItemBox"` અને `SerializedObject` વાપરો. |
| **CS1022 / CS1519 Syntax Error** | `Execute()` મેથડની અંદર ઇનર ક્લાસ કે સ્ટ્રક્ટ ઘોષિત કરવાથી. | હેલ્પર ક્લાસ કે સ્ટ્રક્ટ્સને `internal class CommandScript` ના મેમ્બર લેવલ પર અથવા ફંક્શન્સને લેમ્બડા (`System.Func / System.Action`) તરીકે લખો. |
| **અંદરથી મોડલ પારદર્શક (Hollow) દેખાવું** | યુનિટીનું બેકફેસ કલિંગ ડિફોલ્ટ ઓન હોય છે. | તમામ મટિરિયલ્સમાં `_Cull: 0` (Two-Sided) અને `_DoubleSidedGI: 1` સેટ કરો. |
| **એનિમેશન વખતે ઢાંકણું ખોટી જગ્યાએથી ફરવું** | મોડલનું પિવટ સેન્ટર (0,0,0) પર હોય. | `LidPivot` નામનો ખાલી પેરન્ટ ઑબ્જેક્ટ બનાવી તેને હિન્જના એક્ઝેક્ટ કોઓર્ડિનેટ્સ પર મૂકો, અને મેશને ચાઇલ્ડ બનાવી પિવટ ઓફસેટ સેટ કરો. |

---

## 📌 પરિણામી એસેટ્સ સંદર્ભ (Deliverables Reference):
- 📦 **Prefab**: [SciFiLootCrate.prefab](file:///d:/GitHub/3D%20FPS%20Multiplayer/Assets/TPSBR/Prefabs/Gameplay/SciFiLootCrate.prefab)
- 🧊 **3D Model**: [SciFi_LootCrate.obj](file:///d:/GitHub/3D%20FPS%20Multiplayer/Assets/TPSBR/Models/SciFiLootCrate/SciFi_LootCrate.obj)
- 🎬 **Animations**: [SciFiCrate_Open.anim](file:///d:/GitHub/3D%20FPS%20Multiplayer/Assets/TPSBR/Animations/Gameplay/SciFiCrate_Open.anim) | [SciFiCrate_Close.anim](file:///d:/GitHub/3D%20FPS%20Multiplayer/Assets/TPSBR/Animations/Gameplay/SciFiCrate_Close.anim)
- 🖼️ **Showcase Image**: [scifi_crate_showcase.png](file:///C:/Users/hp/.gemini/antigravity/brain/62757336-c0ad-488e-94eb-ea37673f0e99/scifi_crate_showcase.png)
