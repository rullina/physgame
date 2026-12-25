#!/usr/bin/env python3
"""Write the .meta files and the material for Assets/Art/World.

GUIDs come from the path, so they never change between runs. An existing .meta is kept, because
Unity rewrites it with its own import settings.
"""

import hashlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORLD = ROOT / "Assets" / "Art" / "World"


def guid(path):
    return hashlib.md5(f"physgame:{path.relative_to(ROOT).as_posix()}".encode()).hexdigest()


def material():
    shader = guid(WORLD / "Shaders" / "WorldKit.shader")
    detail = guid(WORLD / "Textures" / "WorldDetail.png")
    return f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &2100000
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: WorldKit
  m_Shader: {{fileID: 4800000, guid: {shader}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 1
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _Detail:
        m_Texture: {{fileID: 2800000, guid: {detail}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
    - _Bump: 0.014
    m_Colors: []
  m_BuildTextureStacks: []
  m_AllowLocking: 1
"""


def write(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(text.encode())


def main():
    write(WORLD / "Materials" / "WorldKit.mat", material())
    for path in [ROOT / "Assets" / "Art", WORLD, *sorted(WORLD.rglob("*"))]:
        if path.suffix == ".meta":
            continue
        meta = path.with_name(path.name + ".meta")
        if meta.exists():
            continue
        folder = "folderAsset: yes\n" if path.is_dir() else ""
        # Assets/Art is shared with the character work, which writes this exact GUID.
        identity = "6c8ef24fb7da23c32a58323b2e8f70b8" if path == ROOT / "Assets" / "Art" else guid(path)
        write(meta, f"fileFormatVersion: 2\nguid: {identity}\n{folder}")


if __name__ == "__main__":
    main()
