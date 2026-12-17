"""`install` helpers: copy a chosen cutout into the game with the right TextureImporter settings.

Writes the .meta (keeping an existing GUID) BEFORE the PNG so Unity imports it with the right
settings even if the editor is closed; when the editor is open it then enforces + verifies the
settings via `unity command asset set_import_settings / get_import_settings`.
"""
from __future__ import annotations

import json
import re
import shutil
import subprocess
import uuid
from pathlib import Path

# Matches Asra_01.png.meta (hand-made reference) except spriteMode 1 (Single) instead of a
# one-sprite Multiple sheet. {max} = 2048 for heroes, 1024 for enemy_* (PlaceholderIconImporter
# forces 1024 + Single + uncompressed for enemy_* in Cards/Characters anyway).
META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: {max}
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 0
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: {max}
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: {spriteid}
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""

IMPORT_SETTINGS = {
    "textureType": "Sprite", "spriteImportMode": "Single", "alphaIsTransparency": True,
    "alphaSource": "FromInput", "sRGBTexture": True, "mipmapEnabled": False, "isReadable": False,
    "filterMode": "Bilinear", "wrapMode": "Clamp", "npotScale": "None",
    "spritePixelsPerUnit": 100, "maxTextureSize": 2048, "textureCompression": "Uncompressed",
}
VERIFY_KEYS = ["textureType", "spriteImportMode", "alphaIsTransparency", "mipmapEnabled",
               "filterMode", "spritePixelsPerUnit", "maxTextureSize", "npotScale", "wrapMode"]


def existing_guid(meta: Path) -> str | None:
    if not meta.exists():
        return None
    m = re.search(r"^guid:\s*([0-9a-f]{32})", meta.read_text(encoding="utf-8", errors="replace"), re.M)
    return m.group(1) if m else None


def meta_text(guid: str | None, max_size: int) -> str:
    return META_TEMPLATE.format(guid=guid or uuid.uuid4().hex, max=max_size, spriteid=uuid.uuid4().hex)


def backup(files: list[Path], backup_dir: Path) -> list[str]:
    out = []
    backup_dir.mkdir(parents=True, exist_ok=True)
    for f in files:
        if f.exists():
            shutil.copy2(f, backup_dir / f.name)
            out.append(str(backup_dir / f.name))
    return out


def parse_infotext(info: str) -> dict:
    def g(pat):
        m = re.search(pat, info or "")
        return m.group(1).strip() if m else ""
    return {
        "model": g(r"Model: ([^,]+)"), "modelHash": g(r"Model hash: ([^,]+)"),
        "vae": g(r"VAE: ([^,]+)"), "lora": g(r'Lora hashes: "([^"]+)"'),
        "controlnet": g(r'ControlNet 0: "[^"]*Model: ([^,"]+)'), "size": g(r"Size: ([^,]+)"),
        "sampler": g(r"Sampler: ([^,]+)"), "steps": g(r"Steps: (\d+)"), "cfg": g(r"CFG scale: ([^,]+)"),
    }


def unity_ready(project: Path) -> bool:
    try:
        r = subprocess.run(["unity", "status", "--project-path", str(project), "--json"],
                           capture_output=True, text=True, encoding="utf-8", timeout=60)
    except (OSError, subprocess.TimeoutExpired):
        return False
    return r.returncode == 0 and '"ready"' in r.stdout


def unity_cmd(project: Path, *args: str, timeout: int = 180) -> tuple[int, str]:
    r = subprocess.run(["unity", "command", *args, "--project-path", str(project), "--json"],
                       capture_output=True, text=True, encoding="utf-8", timeout=timeout)
    return r.returncode, (r.stdout or "") + (r.stderr or "")


def _same(a, b) -> bool:
    try:
        return float(a) == float(b)
    except (TypeError, ValueError):
        return str(a).lower() == str(b).lower()


def get_settings(project: Path, asset: str) -> dict | None:
    rc, out = unity_cmd(project, "asset", "get_import_settings", "--asset", asset)
    if rc != 0 or "{" not in out:
        return None
    try:
        return json.loads(out[out.index("{"):])["settings"]
    except (ValueError, KeyError):
        return None


def apply_and_verify(project: Path, asset: str, max_size: int, log=print) -> dict:
    """Refresh the open editor (it imports with the .meta we wrote), read the importer back,
    and only if something differs enforce it with set_import_settings."""
    import time
    want = dict(IMPORT_SETTINGS, maxTextureSize=max_size)
    unity_cmd(project, "editor", "invoke_menu", "--path", "Assets/Refresh")
    got = None
    for _ in range(10):
        got = get_settings(project, asset)
        if got:
            break
        time.sleep(2)
    if not got:
        return {"ok": False, "error": f"编辑器里找不到 {asset}（刷新后仍未导入）"}
    diff = {k: (want[k], got.get(k)) for k in VERIFY_KEYS if not _same(got.get(k), want[k])}
    enforced = False
    if diff:
        rc, out = unity_cmd(project, "asset", "set_import_settings", "--asset", asset, "--settings", json.dumps(want))
        log(f"[install] 导入设置不一致 {diff} -> set_import_settings rc={rc}")
        enforced = True
        got = get_settings(project, asset) or {}
        diff = {k: (want[k], got.get(k)) for k in VERIFY_KEYS if not _same(got.get(k), want[k])}
    return {"ok": not diff, "enforced": enforced, "settings": {k: got.get(k) for k in VERIFY_KEYS}, "diff": diff}
