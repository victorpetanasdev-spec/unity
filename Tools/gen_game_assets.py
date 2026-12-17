# -*- coding: utf-8 -*-
"""
Genera los assets de Unity de "Ecos del Crepúsculo" leyendo los GUID reales de los .meta del proyecto:
  - Assets/Resources/GameDatabase.asset   (héroes, enemigos, temas, efectos)
  - Assets/Scenes/Game.unity              (cámara, luz global, plantilla de luz y el objeto Game)
  - .meta de los scripts nuevos y de las carpetas
  - ProjectSettings/EditorBuildSettings.asset (Game.unity como primera escena)

  python3 Tools/gen_game_assets.py
"""
import os, re, uuid, hashlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
A = os.path.join(ROOT, 'Assets')

def stable_guid(name):
    return hashlib.md5(('ecos-del-crepusculo/' + name).encode()).hexdigest()

def read(p):
    with open(p, encoding='utf-8') as f: return f.read()

def write(p, s):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    # Unity escribe los valores vacíos como "clave: " (con espacio); lo imitamos
    s = re.sub(r'^(\s*(?:m_Name|userData|assetBundleName|assetBundleVariant)):$', r'\1: ', s, flags=re.M)
    with open(p, 'w', encoding='utf-8', newline='\n') as f: f.write(s)

def guid_of(path):
    m = re.search(r'^guid: ([0-9a-f]{32})', read(path + '.meta'), re.M)
    assert m, path
    return m.group(1)

# --------------------------------------------------------------------------- metas de scripts y carpetas
SCRIPT_META = """fileFormatVersion: 2
guid: {guid}
MonoImporter:
  externalObjects: {{}}
  serializedVersion: 2
  defaultReferences: []
  executionOrder: 0
  icon: {{instanceID: 0}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""
FOLDER_META = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""
NATIVE_META = """fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData:
  assetBundleName:
  assetBundleVariant:
"""
SCENE_META = """fileFormatVersion: 2
guid: {guid}
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""

def ensure_meta(path, template, key):
    meta = path + '.meta'
    if os.path.exists(meta):
        return guid_of(path)
    g = stable_guid(key)
    write(meta, template.format(guid=g))
    return g

script_guids = {}
game_dir = os.path.join(A, 'Scripts', 'Game')
ensure_meta(game_dir, FOLDER_META, 'folder/Scripts/Game')
for f in sorted(os.listdir(game_dir)):
    if f.endswith('.cs'):
        script_guids[f[:-3]] = ensure_meta(os.path.join(game_dir, f), SCRIPT_META, 'script/' + f)
ensure_meta(os.path.join(A, 'Resources'), FOLDER_META, 'folder/Resources') if os.path.isdir(os.path.join(A, 'Resources')) else None

# --------------------------------------------------------------------------- referencias
def prefab_ref(path):
    s = read(path)
    blocks = re.split(r'(?=^--- !u!)', s, flags=re.M)
    for b in blocks:
        if b.startswith('--- !u!4 ') and 'm_Father: {fileID: 0}' in b:
            go = re.search(r'm_GameObject: \{fileID: (\d+)\}', b).group(1)
            return '{fileID: %s, guid: %s, type: 3}' % (go, guid_of(path))
    raise ValueError('sin raíz: ' + path)

def sprite_ref(path, index=0):
    meta = read(path + '.meta')
    mode = int(re.search(r'spriteMode: (\d)', meta).group(1))
    g = guid_of(path)
    if mode == 1:
        return '{fileID: 21300000, guid: %s, type: 3}' % g
    ids = re.findall(r'internalID: (-?\d+)', meta)
    # en la tabla nameFileIdTable el orden es el de las sprites; usamos la tabla internalIDToNameTable si existe
    table = re.findall(r'- first:\n\s+213: (-?\d+)\n\s+second: (\S+)', meta)
    if table:
        return '{fileID: %s, guid: %s, type: 3}' % (table[index][0], g)
    return '{fileID: %s, guid: %s, type: 3}' % (ids[index], g)

def named_sprite_ref(path, name):
    meta = read(path + '.meta')
    g = guid_of(path)
    table = re.findall(r'- first:\n\s+213: (-?\d+)\n\s+second: (\S+)', meta)
    for fid, n in table:
        if n == name: return '{fileID: %s, guid: %s, type: 3}' % (fid, g)
    raise KeyError(f'{name} en {path}')

def tile_ref(pal, name):
    p = os.path.join(A, 'Tilesets', 'Dusk', 'Tiles', pal, name + '.asset')
    return '{fileID: 11400000, guid: %s, type: 2}' % guid_of(p)

def natural_key(s):
    return [int(t) if t.isdigit() else t for t in re.split(r'(\d+)', s)]

def frames(folder):
    d = os.path.join(A, 'Sprites', folder)
    files = sorted([f for f in os.listdir(d) if f.lower().endswith('.png')], key=natural_key)
    return [sprite_ref(os.path.join(d, f)) for f in files]

# --------------------------------------------------------------------------- datos
HEROES = [
    dict(id='Guardian', name='Aldric', title='El Guardián del Alba',
         desc='Caballero veterano. Su espadazo es amplio y contundente.', prefab='Player/Player.prefab',
         hp=6, speed=6.8, dmg=2, cd=0.45, ranged=0, color=(1, 0.82, 0.45)),
    dict(id='Heroine', name='Lyra', title='La Danzarina del Puente',
         desc='Rápida y ágil. Golpes cortos pero muy veloces.', prefab='Player/Heroine.prefab',
         hp=5, speed=7.8, dmg=1, cd=0.24, ranged=0, color=(1, 0.55, 0.75)),
    dict(id='Detective', name='Vex', title='El Detective de Neón',
         desc='Dispara desde lejos con su revólver. Tiene menos vida.', prefab='Player/Detective.prefab',
         hp=4, speed=7.1, dmg=1, cd=0.4, ranged=1, color=(0.45, 0.9, 1)),
    dict(id='Marine', name='Nova', title='La Marine Estelar',
         desc='Rifle pesado de largo alcance y armadura resistente.', prefab='Player/Marine.prefab',
         hp=6, speed=6.5, dmg=2, cd=0.6, ranged=1, color=(0.55, 1, 0.6)),
]

ENEMIES = ['AlienFlyer', 'AlienWalker', 'Bipedal', 'Bird', 'Crow', 'Death', 'EyeDemon', 'FireSkull', 'Ghost',
           'HellHound', 'Lizard', 'Mech', 'Meerman', 'Nightmare', 'Ogre', 'Snake', 'Toad', 'Werewolf', 'Wolf']
FLYERS = {'AlienFlyer', 'Bird', 'Crow', 'EyeDemon', 'FireSkull', 'Ghost'}

# Capas: (ruta desde Assets/Sprites, factor, orden, auto, modo, pad, x, y). Modos: 0 Fill, 1 Bottom, 2 Float, 3 Prop
G = 'Gothicvania/Environments/'
W = 'Warped/Environments/'
THEMES = [
    dict(id='NatureDay', pal='Day', top=['Day_c15_r04'], fill=['Day_c15_r05', 'Day_c14_r05'],
         deco=['Day_c13_r02', 'Day_c14_r02', 'Day_c16_r02', 'Day_c17_r02'], bg=(112, 227, 206),
         layers=[(G + 'Day-Platformer/PNG/sky.png', 1.0, -60, 0, 0, 0, 0, 0),
                 (G + 'Day-Platformer/PNG/clouds.png', 0.8, -50, 0.2, 1, 0, 0, 0),
                 (G + 'Day-Platformer/PNG/trees.png', 0.4, -30, 0, 1, 0, 0, 0)]),
    dict(id='HauntedForest', pal='Forest', top=['Forest_c27_r05'], fill=['Forest_c27_r06', 'Forest_c25_r06', 'Forest_c29_r06'],
         deco=['Forest_c26_r03', 'Forest_c27_r03'], bg=(0, 0, 0),
         layers=[(G + 'HauntedForest/Layers/back.png', 0.9, -60, 0, 0, 0, 0, 0),
                 (G + 'HauntedForest/Layers/middle.png', 0.5, -40, 0, 0, 0, 0, 0)]),
    dict(id='Ocean', pal='Ocean', top=['Ocean_c03_r01', 'Ocean_c07_r01'], fill=['Ocean_c04_r01', 'Ocean_c06_r01'],
         deco=[], bg=(0, 0, 80),
         layers=[(W + 'Ocean View Files/Layers/Day/Back.png', 1.0, -60, 0, 0, 0, 0, 0),
                 (W + 'Ocean View Files/Layers/Day/Clouds.png', 0.9, -50, 0.1, 2, 138, 0, 0),
                 (W + 'Ocean View Files/Layers/Day/Middle.png', 0.5, -30, 0, 1, 0, 0, 0)]),
    dict(id='NightTown', pal='Gothic', top=['Gothic_c02_r04'], fill=['Gothic_c02_r05', 'Gothic_c04_r05'],
         deco=[], bg=(4, 12, 12),
         layers=[(G + 'night-town-background-files/layers/night-town-background-sky.png', 1.0, -60, 0, 0, 0, 0, 0),
                 (G + 'night-town-background-files/layers/night-town-background-clouds.png', 0.9, -55, 0.15, 2, 114, 0, 0),
                 (G + 'night-town-background-files/layers/night-town-background-mountains.png', 0.75, -50, 0, 1, 0, 0, 0),
                 (G + 'night-town-background-files/layers/night-town-background-mountains-lights.png', 0.75, -49, 0, 1, 0, 0, 0),
                 (G + 'night-town-background-files/layers/night-town-background-far-buildings.png', 0.6, -40, 0, 1, 0, 0, 0),
                 (G + 'night-town-background-files/layers/night-town-background-town.png', 0.4, -30, 0, 1, 0, 0, 0),
                 (G + 'night-town-background-files/layers/night-town-background-forest.png', 0.2, -20, 0, 1, 0, 0, 0)]),
    dict(id='AlienWorld', pal='AnotherWorld', top=['AnotherWorld_c21_r02', 'AnotherWorld_c22_r02', 'AnotherWorld_c24_r02'],
         fill=['AnotherWorld_c22_r03', 'AnotherWorld_c24_r03', 'AnotherWorld_c22_r04'], deco=[], bg=(31, 136, 119),
         layers=[(W + 'another-world/PNG/layered/sky.png', 1.0, -60, 0, 0, 0, 0, 0),
                 (W + 'another-world/PNG/layered/back-towers.png', 0.5, -30, 0, 1, 0, 0, 0)]),
    dict(id='Cyberpunk', pal='SciFi', top=['SciFi_c10_r01', 'SciFi_c11_r01', 'SciFi_c12_r01', 'SciFi_c13_r01'],
         fill=['SciFi_c10_r02', 'SciFi_c11_r02', 'SciFi_c12_r02', 'SciFi_c13_r02'], deco=[], bg=(40, 29, 81),
         layers=[(W + 'Synth City/city skyline/Layers/back.png', 0.95, -60, 0, 0, 0, 0, 0),
                 (W + 'Synth City/city skyline/Layers/buildings.png', 0.6, -40, 0, 1, 0, 0, 0),
                 (W + 'Synth City/city skyline/Layers/front.png', 0.3, -20, 0, 1, 0, 0, 0)]),
    dict(id='LavaCaves', pal='Caverns', top=['Caverns_c00_r15', 'Caverns_c02_r15', 'Caverns_c04_r15', 'Caverns_c06_r15'],
         fill=['Caverns_c00_r16', 'Caverns_c01_r16', 'Caverns_c02_r16', 'Caverns_c03_r16', 'Caverns_c05_r16'], deco=[], bg=(52, 26, 55),
         layers=[(G + 'lava-background/PNG/background.png', 0.95, -60, 0, 0, 0, 0, 0),
                 (G + 'lava-background/PNG/middle-rocks.png', 0.5, -30, 0, 0, 0, 0, 0)]),
]

def color(rgb, scale=1.0):
    r, g, b = [c * scale for c in rgb]
    return '{r: %.4f, g: %.4f, b: %.4f, a: 1}' % (r, g, b)

def sprite_list(refs, indent='  '):
    if not refs: return ' []\n'
    return '\n' + ''.join(f'{indent}- {r}\n' for r in refs)

def build_database():
    db_script = script_guids['GameDatabase']
    out = []
    out.append('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n')
    out.append('  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n')
    out.append('  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n')
    out.append('  m_Script: {fileID: 11500000, guid: %s, type: 3}\n' % db_script)
    out.append('  m_Name: GameDatabase\n  m_EditorClassIdentifier: Assembly-CSharp::GameDatabase\n')
    out.append('  heroes:\n')
    for h in HEROES:
        out.append('  - id: %s\n' % h['id'])
        out.append('    displayName: %s\n' % h['name'])
        out.append('    title: %s\n' % h['title'])
        out.append('    description: %s\n' % h['desc'])
        out.append('    prefab: %s\n' % prefab_ref(os.path.join(A, 'Prefabs', h['prefab'])))
        out.append('    maxHealth: %d\n    moveSpeed: %s\n    damage: %d\n    attackCooldown: %s\n    ranged: %d\n'
                   % (h['hp'], h['speed'], h['dmg'], h['cd'], h['ranged']))
        out.append('    color: %s\n' % color(h['color']))
    out.append('  enemies:\n')
    for e in ENEMIES:
        out.append('  - id: %s\n    prefab: %s\n    flyer: %d\n' % (e, prefab_ref(os.path.join(A, 'Prefabs', 'Enemies', e + '.prefab')), 1 if e in FLYERS else 0))
    out.append('  themes:\n')
    for t in THEMES:
        out.append('  - id: %s\n' % t['id'])
        for key in ('top', 'fill', 'deco'):
            refs = []
            for n in t[key]:
                if os.path.exists(os.path.join(A, 'Tilesets', 'Dusk', 'Tiles', t['pal'], n + '.asset')):
                    refs.append(tile_ref(t['pal'], n))
                else:
                    print('  aviso: no existe el tile', t['pal'], n)
            assert refs or key == 'deco', (t['id'], key)
            out.append('    %s:%s' % (key, sprite_list(refs, '    ')))
        out.append('    background: %s\n' % color(t['bg'], 1 / 255))
        out.append('    layers:\n')
        for (path, factor, order, auto, mode, pad, x, y) in t['layers']:
            out.append('    - sprite: %s\n' % sprite_ref(os.path.join(A, 'Sprites', path)))
            out.append('      factor: %s\n      order: %d\n      autoScroll: %s\n      mode: %d\n      pad: %d\n'
                       % (factor, order, auto, mode, pad))
            out.append('      propPosition: {x: %s, y: %s}\n' % (x, y))
    gems = os.path.join(A, 'Sprites', 'Misc', 'gems', 'spritesheets', 'gems-spritesheet.png')
    out.append('  gemFrames:%s' % sprite_list([named_sprite_ref(gems, 'gems-spritesheet_%d' % i) for i in range(0, 7)]))
    out.append('  blueGemFrames:%s' % sprite_list([named_sprite_ref(gems, 'gems-spritesheet_%d' % i) for i in range(35, 42)]))
    FX = 'Explosions and Magic/'
    out.append('  hitFrames:%s' % sprite_list(frames(FX + 'Hit/Sprites')))
    out.append('  enemyDeathFrames:%s' % sprite_list(frames(FX + 'EnemyDeath/Sprites')))
    out.append('  explosionFrames:%s' % sprite_list(frames(FX + 'Explosions pack/explosion-1-a/Sprites')))
    out.append('  slashFrames:%s' % sprite_list(frames(FX + 'Grotto-escape-2-FX/sprites/slash-horizontal')))
    out.append('  boltFrames:%s' % sprite_list(frames(FX + 'Warped shooting fx/Bolt/sprites')))
    out.append('  energyFieldFrames:%s' % sprite_list(frames(FX + 'Grotto-escape-2-FX/sprites/energy-field')))
    path = os.path.join(A, 'Resources', 'GameDatabase.asset')
    write(path, ''.join(out))
    ensure_meta(os.path.join(A, 'Resources'), FOLDER_META, 'folder/Resources')
    ensure_meta(path, NATIVE_META, 'asset/GameDatabase')
    return guid_of(path)

# --------------------------------------------------------------------------- escena
def build_scene(db_guid):
    nature = read(os.path.join(A, 'Scenes', 'NatureDay.unity'))
    header = nature[:nature.index('--- !u!1 &', nature.index('NavMeshSettings:'))]
    light_go = re.search(r'(--- !u!1 &267031717\n.*?)(?=--- !u!1001|--- !u!1 &(?!267031717))', nature, re.S).group(1)
    # Bloques del objeto "Global Light 2D" (GameObject, Light2D y Transform)
    blocks = re.split(r'(?=^--- !u!)', nature, flags=re.M)
    def block(fid):
        for b in blocks:
            if re.match(r'--- !u!\d+ &%s\n' % fid, b): return b
        raise KeyError(fid)
    gl_go, gl_light, gl_tr = block('267031717'), block('267031718'), block('267031719')

    # IDs propios de la escena
    CAM_GO, CAM_TR, CAM_CAM, CAM_AL, CAM_GC = 100, 101, 102, 103, 104
    GL_GO, GL_LIGHT, GL_TR = 200, 201, 202
    PL_GO, PL_LIGHT, PL_TR = 300, 301, 302
    GM_GO, GM_TR, GM_BOOT = 400, 401, 402

    def renum(text, mapping):
        for old, new in mapping.items():
            text = re.sub(r'&%s\b' % old, '&%d' % new, text)
            text = re.sub(r'\{fileID: %s\}' % old, '{fileID: %d}' % new, text)
        return text

    m_gl = {'267031717': GL_GO, '267031718': GL_LIGHT, '267031719': GL_TR}
    global_light = renum(gl_go + gl_light + gl_tr, m_gl)
    global_light = global_light.replace('m_Intensity: 1\n', 'm_Intensity: 1\n', 1)

    m_pl = {'267031717': PL_GO, '267031718': PL_LIGHT, '267031719': PL_TR}
    point = renum(gl_go + gl_light + gl_tr, m_pl)
    point = point.replace('m_Name: Global Light 2D', 'm_Name: Point Light Template')
    point = point.replace('m_IsActive: 1', 'm_IsActive: 0', 1)
    point = point.replace('m_LightType: 4', 'm_LightType: 3')
    point = point.replace('m_SelectedHashCode: 4', 'm_SelectedHashCode: 3')
    point = point.replace('m_PointLightInnerRadius: 0', 'm_PointLightInnerRadius: 0.5')
    point = point.replace('m_PointLightOuterRadius: 1', 'm_PointLightOuterRadius: 5')
    point = point.replace('m_ShadowsEnabled: 1', 'm_ShadowsEnabled: 0')
    point = point.replace('m_FalloffIntensity: 0.5', 'm_FalloffIntensity: 0.6')

    camera = f"""--- !u!1 &{CAM_GO}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {CAM_TR}}}
  - component: {{fileID: {CAM_CAM}}}
  - component: {{fileID: {CAM_AL}}}
  - component: {{fileID: {CAM_GC}}}
  m_Layer: 0
  m_Name: Main Camera
  m_TagString: MainCamera
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{CAM_TR}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {CAM_GO}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 3, z: -10}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!114 &{CAM_GC}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {CAM_GO}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guids['GameCamera']}, type: 3}}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::GameCamera
  target: {{fileID: 0}}
  smoothX: 0.18
  smoothY: 0.28
  lookAhead: 2.2
  verticalOffset: 1.2
  orthoSize: 5.6
  bounds:
    serializedVersion: 2
    x: 0
    y: 0
    width: 0
    height: 0
--- !u!81 &{CAM_AL}
AudioListener:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {CAM_GO}}}
  m_Enabled: 1
"""
    cam_block = block('1751261384')
    cam_block = renum(cam_block, {'1751261384': CAM_CAM, '1751261380': CAM_GO})
    cam_block = cam_block.replace('orthographic size: 5', 'orthographic size: 5.6')
    cam_block = re.sub(r'm_BackGroundColor: \{[^}]*\}', 'm_BackGroundColor: {r: 0.02, g: 0.02, b: 0.06, a: 1}', cam_block)
    camera += cam_block

    game = f"""--- !u!1 &{GM_GO}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {GM_TR}}}
  - component: {{fileID: {GM_BOOT}}}
  m_Layer: 0
  m_Name: Game
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{GM_TR}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {GM_GO}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!114 &{GM_BOOT}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {GM_GO}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guids['GameBootstrap']}, type: 3}}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::GameBootstrap
  database: {{fileID: 11400000, guid: {db_guid}, type: 2}}
  globalLight: {{fileID: {GL_LIGHT}}}
  pointLightTemplate: {{fileID: {PL_GO}}}
"""
    roots = f"""--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {{fileID: {CAM_TR}}}
  - {{fileID: {GL_TR}}}
  - {{fileID: {PL_TR}}}
  - {{fileID: {GM_TR}}}
"""
    scene = header + camera + global_light + point + game + roots
    path = os.path.join(A, 'Scenes', 'Game.unity')
    write(path, scene)
    return ensure_meta(path, SCENE_META, 'scene/Game')

def update_build_settings(scene_guid):
    p = os.path.join(ROOT, 'ProjectSettings', 'EditorBuildSettings.asset')
    s = read(p)
    entries = re.findall(r'  - enabled: (\d)\n    path: (.*)\n    guid: (\w+)\n', s)
    keep = [(e, pth, g) for (e, pth, g) in entries
            if pth != 'Assets/Scenes/Game.unity' and os.path.exists(os.path.join(ROOT, pth))]
    new = [('1', 'Assets/Scenes/Game.unity', scene_guid)] + keep
    body = ''.join(f'  - enabled: {e}\n    path: {pth}\n    guid: {g}\n' for e, pth, g in new)
    s = re.sub(r'  m_Scenes:\n(?:  - enabled: \d\n    path: .*\n    guid: \w+\n)*', '  m_Scenes:\n' + body, s)
    write(p, s)

if __name__ == '__main__':
    os.makedirs(os.path.join(A, 'Resources'), exist_ok=True)
    db = build_database()
    sc = build_scene(db)
    update_build_settings(sc)
    print('GameDatabase.asset, Game.unity y EditorBuildSettings generados.')
