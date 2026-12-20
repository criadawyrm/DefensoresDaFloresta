"""
Gera os arquivos do Unity para as spritesheets montadas por montar_spritesheets.py:
  - .meta das folhas já fatiadas (Sprite Mode: Multiple), com nomes fixos
  - Arqueiro_Idle.anim e Arqueiro_Ataque.anim (com o evento OnReleaseArrow)

Os GUIDs e IDs são fixos: rodar de novo não quebra as referências dos prefabs.

Uso (na raiz do projeto, DEPOIS do montar_spritesheets.py):
    python Tools/sprites/gerar_assets_unity.py
"""
import hashlib
import os
from PIL import Image

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
PASTA = os.path.join(RAIZ, "Assets", "Sprites", "Battle")

# --- Configuração das folhas -------------------------------------------------
# guid: fixo para não quebrar referências. ppu: pixels por unidade, escolhido
# para o personagem ficar do mesmo tamanho dos sprites antigos nos prefabs.
FOLHAS = {
    "Arqueiro_Sheet": dict(guid="5d1c6a0e8b7f4a2c9e3b1d0f6a8c2e41", colunas=5, linhas=2,
                           ppu=26, id_base=2130001000),
    "Lenhadores_Sheet": dict(guid="8f2e4b6a1c3d4e5f9a0b7c6d5e4f3a21", colunas=6, linhas=4,
                             ppu=175, id_base=2130002000),
}

# GUIDs que o Visuals.controller já espera para os clipes do arqueiro
GUID_CLIPE_IDLE = "63c6b4152841bf74491466d8eb939d14"
GUID_CLIPE_ATAQUE = "0e95a73f67e79ac4e9f496e16f7858f2"

FPS_ATAQUE = 12
QUADRO_SOLTURA = 9  # índice 0-based: o 10º quadro é quando a flecha sai


def sprite_id(nome):
    return hashlib.md5(nome.encode()).hexdigest()


def id_do_sprite(folha, indice):
    return FOLHAS[folha]["id_base"] + indice


def gerar_meta(nome, cfg):
    largura, altura = Image.open(os.path.join(PASTA, nome + ".png")).size
    cel_w = largura // cfg["colunas"]
    cel_h = altura // cfg["linhas"]

    sprites, tabela = [], []
    for i in range(cfg["colunas"] * cfg["linhas"]):
        col, lin = i % cfg["colunas"], i // cfg["colunas"]
        nome_sprite = f"{nome}_{i}"
        sid = id_do_sprite(nome, i)
        # O Unity mede o "y" a partir da BASE da imagem
        y = altura - (lin + 1) * cel_h
        sprites.append(f"""    - serializedVersion: 2
      name: {nome_sprite}
      rect:
        serializedVersion: 2
        x: {col * cel_w}
        y: {y}
        width: {cel_w}
        height: {cel_h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sprite_id(nome_sprite)}
      internalID: {sid}
      vertices: []
      indices:
      edges: []
      weights: []""")
        tabela.append(f"      {nome_sprite}: {sid}")

    plataformas = ""
    for alvo, compressao in (("DefaultTexturePlatform", 0), ("Standalone", 1), ("Android", 1)):
        plataformas += f"""  - serializedVersion: 3
    buildTarget: {alvo}
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: {compressao}
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
"""

    meta = f"""fileFormatVersion: 2
guid: {cfg["guid"]}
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
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 2
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {cfg["ppu"]}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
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
{plataformas}  spriteSheet:
    serializedVersion: 2
    sprites:
{chr(10).join(sprites)}
    outline: []
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable:
{chr(10).join(tabela)}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""
    with open(os.path.join(PASTA, nome + ".png.meta"), "w", newline="\n") as f:
        f.write(meta)
    print(f"{nome}.png.meta: {len(sprites)} sprites de {cel_w}x{cel_h}, PPU {cfg['ppu']}")


def gerar_clipe(nome, guid, quadros, fps, loop, eventos):
    folha_guid = FOLHAS["Arqueiro_Sheet"]["guid"]
    ref = lambda i: f"{{fileID: {id_do_sprite('Arqueiro_Sheet', i)}, guid: {folha_guid}, type: 3}}"

    chaves = [(n / fps, q) for n, q in enumerate(quadros)]
    # Chave final repetida: mantém o último quadro visível pelo tempo de 1 quadro
    duracao = len(quadros) / fps
    chaves.append((duracao, quadros[-1]))

    curva = "\n".join(f"    - time: {t:.7g}\n      value: {ref(q)}" for t, q in chaves)
    mapeamento = "\n".join(f"    - {ref(q)}" for q in sorted(set(quadros)))
    texto_eventos = "\n".join(f"""  - time: {t:.7g}
    functionName: {funcao}
    data:
    objectReferenceParameter: {{fileID: 0}}
    floatParameter: 0
    intParameter: 0
    messageOptions: 0""" for t, funcao in eventos)

    anim = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!74 &7400000
AnimationClip:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {nome}
  serializedVersion: 7
  m_Legacy: 0
  m_Compressed: 0
  m_UseHighQualityCurve: 1
  m_RotationCurves: []
  m_CompressedRotationCurves: []
  m_EulerCurves: []
  m_PositionCurves: []
  m_ScaleCurves: []
  m_FloatCurves: []
  m_PPtrCurves:
  - serializedVersion: 2
    curve:
{curva}
    attribute: m_Sprite
    path:
    classID: 212
    script: {{fileID: 0}}
    flags: 2
  m_SampleRate: {fps}
  m_WrapMode: 0
  m_Bounds:
    m_Center: {{x: 0, y: 0, z: 0}}
    m_Extent: {{x: 0, y: 0, z: 0}}
  m_ClipBindingConstant:
    genericBindings:
    - serializedVersion: 2
      path: 0
      attribute: 0
      script: {{fileID: 0}}
      typeID: 212
      customType: 23
      isPPtrCurve: 1
      isIntCurve: 0
      isSerializeReferenceCurve: 0
    pptrCurveMapping:
{mapeamento}
  m_AnimationClipSettings:
    serializedVersion: 2
    m_AdditiveReferencePoseClip: {{fileID: 0}}
    m_AdditiveReferencePoseTime: 0
    m_StartTime: 0
    m_StopTime: {duracao:.7g}
    m_OrientationOffsetY: 0
    m_Level: 0
    m_CycleOffset: 0
    m_HasAdditiveReferencePose: 0
    m_LoopTime: {1 if loop else 0}
    m_LoopBlend: 0
    m_LoopBlendOrientation: 0
    m_LoopBlendPositionY: 0
    m_LoopBlendPositionXZ: 0
    m_KeepOriginalOrientation: 0
    m_KeepOriginalPositionY: 1
    m_KeepOriginalPositionXZ: 0
    m_HeightFromFeet: 0
    m_Mirror: 0
  m_EditorCurves: []
  m_EulerEditorCurves: []
  m_HasGenericRootTransform: 0
  m_HasMotionFloatCurves: 0
  m_Events:{" []" if not eventos else chr(10) + texto_eventos}
"""
    caminho = os.path.join(PASTA, nome + ".anim")
    with open(caminho, "w", newline="\n") as f:
        f.write(anim)
    with open(caminho + ".meta", "w", newline="\n") as f:
        f.write(f"""fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 7400000
  userData:
  assetBundleName:
  assetBundleVariant:
""")
    print(f"{nome}.anim: {len(quadros)} quadros, {duracao:.2f}s, eventos: {eventos or 'nenhum'}")


if __name__ == "__main__":
    for nome, cfg in FOLHAS.items():
        gerar_meta(nome, cfg)

    # Parado: primeiro quadro (arco pronto, flecha encaixada)
    gerar_clipe("Arqueiro_Idle", GUID_CLIPE_IDLE, [0], FPS_ATAQUE, loop=True, eventos=[])
    # Ataque: 10 quadros; a flecha nasce no 10º (corda solta)
    gerar_clipe("Arqueiro_Ataque", GUID_CLIPE_ATAQUE, list(range(10)), FPS_ATAQUE, loop=False,
                eventos=[(QUADRO_SOLTURA / FPS_ATAQUE, "OnReleaseArrow")])
