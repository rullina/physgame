"""The URP/Lit materials and the .meta files for Assets/Art/Vehicle.

GUIDs come from the path (same rule as ArtSource/World/unity_meta.py), so they never change between
runs. These files are rewritten on every build; put lasting import changes here, not in the Editor.
"""

import hashlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
VEHICLE = ROOT / "Assets" / "Art" / "Vehicle"
MATERIALS = VEHICLE / "Materials"
TEXTURES = VEHICLE / "Textures"
FBX = VEHICLE / "Resources" / "Truck.fbx"
COLOUR = TEXTURES / "TruckAtlas.png"
NORMAL = TEXTURES / "TruckAtlas_Normal.png"

# Universal Render Pipeline/Lit and its material version marker, from the URP package's own .meta files.
LIT = "933532a4fcc9baf4fa0491de14d08ed7"
ASSET_VERSION_SCRIPT = "d0353a89b1f911e48b9e16bdc9f2e058"


def guid(path):
    return hashlib.md5(f"physgame:{path.relative_to(ROOT).as_posix()}".encode()).hexdigest()


# name: textured, base sRGB rgba, smoothness, metallic, emission (linear HDR)
MATS = {
    "Truck_Paint": (True, (1, 1, 1, 1), 1.0, 0.05, None),
    "Truck_Cream": (True, (1, 1, 1, 1), 1.0, 0.03, None),
    "Truck_Wood": (True, (1, 1, 1, 1), 1.0, 0.0, None),
    "Truck_Rubber": (True, (1, 1, 1, 1), 1.0, 0.0, None),
    "Truck_Rust": (True, (1, 1, 1, 1), 1.0, 0.35, None),
    "Truck_Chrome": (True, (1, 1, 1, 1), 1.0, 0.75, None),
    "Truck_DarkMetal": (True, (1, 1, 1, 1), 1.0, 0.35, None),
    "Truck_Leather": (True, (1, 1, 1, 1), 1.0, 0.0, None),
    "Truck_Snow": (True, (1, 1, 1, 1), 1.0, 0.0, None),
    "Truck_Glass": (False, (0.22, 0.46, 0.62, 0.34), 0.93, 0.0, None),
    "Truck_Lamp": (False, (1.0, 0.80, 0.42, 1), 0.75, 0.0, (2.4, 1.15, 0.24)),
    "Truck_BrakeLamp": (False, (0.80, 0.07, 0.05, 1), 0.75, 0.0, (0.55, 0.012, 0.006)),
    "Truck_Amber": (False, (1.0, 0.55, 0.08, 1), 0.75, 0.0, (0.55, 0.20, 0.01)),
}


def texture(name, path):
    ref = f"{{fileID: 2800000, guid: {guid(path)}, type: 3}}" if path else "{fileID: 0}"
    return (f"    - {name}:\n        m_Texture: {ref}\n        m_Scale: {{x: 1, y: 1}}\n"
            f"        m_Offset: {{x: 0, y: 0}}\n")


def material(name):
    textured, (r, g, b, a), smoothness, metallic, emission = MATS[name]
    glass = a < 1
    keywords = []
    if textured:
        keywords += ["_NORMALMAP", "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"]
    if emission:
        keywords.append("_EMISSION")
    if glass:
        keywords += ["_ALPHAPREMULTIPLY_ON", "_SURFACE_TYPE_TRANSPARENT"]
    words = "".join(f"\n  - {k}" for k in sorted(keywords)) if keywords else " []"
    tags = "\n    RenderType: Transparent" if glass else " {}"
    passes = "\n  - DepthOnly\n  - SHADOWCASTER" if glass else " []"
    er, eg, eb = emission or (0, 0, 0)
    floats = {
        "_AlphaClip": 0, "_AlphaToMask": 0, "_Blend": 0, "_BlendModePreserveSpecular": 1, "_BumpScale": 1,
        "_Cull": 0 if glass else 2, "_DstBlend": 10 if glass else 0, "_DstBlendAlpha": 10 if glass else 0,
        "_EnvironmentReflections": 1, "_Metallic": metallic, "_OcclusionStrength": 1, "_QueueOffset": 0,
        "_ReceiveShadows": 1, "_Smoothness": smoothness, "_SmoothnessTextureChannel": 1 if textured else 0,
        "_SpecularHighlights": 1, "_SrcBlend": 1, "_SrcBlendAlpha": 1, "_Surface": 1 if glass else 0,
        "_WorkflowMode": 1, "_ZWrite": 0 if glass else 1,
    }
    return (
        "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
        "--- !u!114 &-4911112452139221211\nMonoBehaviour:\n  m_ObjectHideFlags: 11\n"
        "  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n"
        "  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n"
        f"  m_Script: {{fileID: 11500000, guid: {ASSET_VERSION_SCRIPT}, type: 3}}\n"
        "  m_Name: \n  m_EditorClassIdentifier: \n  version: 10\n"
        "--- !u!21 &2100000\nMaterial:\n  serializedVersion: 8\n  m_ObjectHideFlags: 0\n"
        "  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n"
        f"  m_PrefabAsset: {{fileID: 0}}\n  m_Name: {name}\n"
        f"  m_Shader: {{fileID: 4800000, guid: {LIT}, type: 3}}\n  m_Parent: {{fileID: 0}}\n"
        f"  m_ModifiedSerializedProperties: 0\n  m_ValidKeywords:{words}\n  m_InvalidKeywords: []\n"
        f"  m_LightmapFlags: {2 if emission else 4}\n  m_EnableInstancingVariants: 1\n  m_DoubleSidedGI: 0\n"
        f"  m_CustomRenderQueue: {3000 if glass else -1}\n  stringTagMap:{tags}\n"
        f"  disabledShaderPasses:{passes}\n  m_LockedProperties: \n  m_SavedProperties:\n"
        "    serializedVersion: 3\n    m_TexEnvs:\n"
        + texture("_BaseMap", COLOUR if textured else None)
        + texture("_BumpMap", NORMAL if textured else None)
        + texture("_MainTex", COLOUR if textured else None)
        + "    m_Ints: []\n    m_Floats:\n"
        + "".join(f"    - {k}: {v}\n" for k, v in floats.items())
        + "    m_Colors:\n"
        f"    - _BaseColor: {{r: {r}, g: {g}, b: {b}, a: {a}}}\n"
        f"    - _Color: {{r: {r}, g: {g}, b: {b}, a: {a}}}\n"
        f"    - _EmissionColor: {{r: {er}, g: {eg}, b: {eb}, a: 1}}\n"
        "  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n")


def texture_meta(normal):
    return f"""TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {0 if normal else 1}
    linearTexture: 0
  isReadable: 0
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 8
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 1
  textureType: {1 if normal else 0}
  textureShape: 1
  alphaUsage: {0 if normal else 1}
  alphaIsTransparency: 0
  textureCompression: 2
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def model_meta():
    remap = "".join(
        f"  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n"
        f"      name: {name}\n    second: {{fileID: 2100000, guid: {guid(MATERIALS / (name + '.mat'))}, type: 2}}\n"
        for name in MATS)
    return f"""ModelImporter:
  serializedVersion: 22200
  internalIDToNameTable: []
  externalObjects:
{remap}  materials:
    materialImportMode: 2
    materialName: 0
    materialSearch: 1
    materialLocation: 1
  animations:
    importConstraints: 0
    importAnimatedCustomProperties: 0
  meshes:
    lODScreenPercentages: []
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    useSRGBMaterialColor: 1
    sortHierarchyByName: 1
    importPhysicalCameras: 0
    importVisibility: 1
    importBlendShapes: 0
    importCameras: 0
    importLights: 0
    swapUVChannels: 0
    generateSecondaryUV: 0
    useFileUnits: 1
    keepQuads: 0
    weldVertices: 1
    bakeAxisConversion: 0
    preserveHierarchy: 0
    useFileScale: 1
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 3
    normalCalculationMode: 4
  importAnimation: 0
  animationType: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def meta(path, body=""):
    folder = "folderAsset: yes\n" if path.is_dir() else ""
    path.with_name(path.name + ".meta").write_bytes(
        f"fileFormatVersion: 2\nguid: {guid(path)}\n{folder}{body}".encode())


def write_all():
    MATERIALS.mkdir(parents=True, exist_ok=True)
    for name in MATS:
        path = MATERIALS / (name + ".mat")
        path.write_bytes(material(name).encode())
        meta(path, "NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 2100000\n  userData: \n"
                   "  assetBundleName: \n  assetBundleVariant: \n")
    for folder in (VEHICLE, MATERIALS, TEXTURES, FBX.parent):
        meta(folder, "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n"
                     "  assetBundleVariant: \n")
    meta(COLOUR, texture_meta(False))
    meta(NORMAL, texture_meta(True))
    meta(FBX, model_meta())
