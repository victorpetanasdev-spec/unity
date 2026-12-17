# -*- coding: utf-8 -*-
"""
Niveles de "Ecos del Crepúsculo".

  python3 Tools/levels.py            -> valida todos los niveles con un simulador de la física del jugador
                                         y genera Assets/Scripts/Game/LevelData.cs
  python3 Tools/levels.py --quick    -> solo genera el C# (sin simular)

Cada nivel es una lista de TROZOS (chunks) de 14 filas. Leyenda:
  #  suelo / pared            ^  pinchos              S  muelle (rebote)
  o  gema                     H  corazón (cura)       R  reliquia (3 por nivel, algunas escondidas)
  C  faro (punto de control)  P  inicio del jugador   G  portal de salida
  e  enemigo de tierra        f  enemigo volador      b  jefe final
  1..9  consejo en pantalla (texto definido en el nivel)
"""
import math, os, re, sys

H = 14
CELL = 16 * 0.051113          # tamaño de una celda en unidades de mundo

# --------------------------------------------------------------------------- trozos
CH = {}

def chunk(name, *rows):
    rows = list(rows)
    assert len(rows) == H, f"{name}: {len(rows)} filas (deben ser {H})"
    w = max(len(r) for r in rows)
    CH[name] = [r.ljust(w, '.') for r in rows]

E = ''  # fila vacía (se rellena con '.')
FLOOR = '#' * 40

chunk('start',
    E, E, E, E, E, E, E, E, E, E,
    '.P....1......o.o.o...',
    '#####################',
    '#####################',
    '#####################')

chunk('hop',
    E, E, E, E, E,
    '...........ooo........',
    E,
    E,
    '..........#####.......',
    '..2.......#####.......',
    '..........#####.......',
    '######################',
    '######################',
    '######################')

chunk('gap3',
    E, E, E, E, E, E,
    '.........o..........',
    '.......o...o........',
    E,
    E,
    '....................',
    '#######...##########',
    '#######...##########',
    '#######...##########')

chunk('attack_lesson',
    E, E, E, E, E, E, E, E, E, E,
    '..3.........e.....o.o.',
    '######################',
    '######################',
    '######################')

chunk('steps_up',
    E, E, E, E,
    '..................o.o.o.',
    E,
    '...............#########',
    '...........o...#########',
    '..........##############',
    '......o...##############',
    '.....###################',
    '########################',
    '########################',
    '########################')

chunk('steps_down',
    E, E, E, E,
    '.o.o....................',
    E,
    '#######.................',
    '#######...o.............',
    '############............',
    '############...o........',
    '#################.......',
    '########################',
    '########################',
    '########################')

chunk('high_flat_enemy',
    E, E, E, E, E, E,
    '..........o.o.o.........',
    '########################',
    '########################',
    '########################',
    '########################',
    '########################',
    '########################',
    '########################')

chunk('checkpoint',
    E, E, E, E, E, E, E, E, E, E,
    '.......C.......',
    '###############',
    '###############',
    '###############')

chunk('checkpoint_high',
    E, E, E, E, E, E,
    '.......C.......',
    '###############',
    '###############',
    '###############',
    '###############',
    '###############',
    '###############',
    '###############')

chunk('platforms_pit',
    E, E, E, E,
    '.............o..........',
    E,
    '.........o.......o......',
    '............####........',
    '.......####.......####..',
    E,
    '........................',
    '#####..............#####',
    '#####..............#####',
    '#####..............#####')

chunk('spikes',
    E, E, E, E, E, E,
    '..........ooo.........',
    E, E, E,
    '...4.....^^^^.........',
    '######################',
    '######################',
    '######################')

chunk('spikes_plat',
    E, E, E, E, E,
    '..........o.o..........',
    E,
    '.........#####.........',
    E, E,
    '.....^^^^^^^^^^^^^.....',
    '#######################',
    '#######################',
    '#######################')

chunk('enemy_ground',
    E, E, E, E, E, E, E, E, E, E,
    '....o.....e.......o....',
    '#######################',
    '#######################',
    '#######################')

chunk('enemy_plat',
    E, E, E, E, E,
    '.........o.o.o.........',
    E,
    '.......#########.......',
    E, E,
    '..e................e...',
    '#######################',
    '#######################',
    '#######################')

chunk('flyers',
    E, E, E,
    '.........f.............',
    E, E, E,
    '.....o.......o.....o...',
    E, E,
    '.........e.............',
    '#######################',
    '#######################',
    '#######################')

chunk('heart_alcove',
    E, E, E, E, E, E,
    '..........H...........',
    '.........###..........',
    E, E,
    '....o.o.........o.o...',
    '######################',
    '######################',
    '######################')

chunk('spring_relic',
    E, E,
    '..........R.........',
    '.......#######......',
    E, E, E,
    E, E, E,
    '..5.S...............',
    '####################',
    '####################',
    '####################')

chunk('spring_climb',
    E,
    '...............o.o.o....',
    '..............##########',
    '..............##########',
    E, E, E, E, E, E,
    '.........S..............',
    '##############..........',
    '##############..........',
    '##############..........')

chunk('drop_down',
    E, E, E, E, E,
    '.o.o....................',
    '########................',
    '########................',
    '########.......o.o......',
    '########................',
    '########................',
    '########################',
    '########################',
    '########################')

chunk('tower',
    E,
    '..................o.o.....',
    '..............#########...',
    E, E,
    '...o.o....#####...........',
    E, E,
    '.....######...............',
    E,
    '..........................',
    '##########################',
    '##########################',
    '##########################')

chunk('tower_relic',
    '...................R......',
    '..................o.o.....',
    '..............#########...',
    E, E,
    '...o.o....#####...........',
    E, E,
    '.....######...............',
    E,
    '..........................',
    '##########################',
    '##########################',
    '##########################')

chunk('relic_low_tunnel',
    E, E, E, E,
    '.....o.o.o.o.o.o.....',
    '...###############...',
    '...###############...',
    E, E, E,
    '.....o.o.o..R..o.o...',
    '#####################',
    '#####################',
    '#####################')

chunk('arena',
    E, E, E,
    '..............f..............',
    E, E, E, E,
    '..........o.o.o.o............',
    E,
    '....e.........e.........e....',
    '#############################',
    '#############################',
    '#############################')

# ---- trozos que necesitan doble salto
chunk('dj_wall',
    E, E, E, E, E,
    '...........o.o.o.......',
    '.........##############',
    '.........##############',
    '.........##############',
    '.........##############',
    '..6......##############',
    '#######################',
    '#######################',
    '#######################')

chunk('dj_gap',
    E, E, E, E, E,
    '.........o.o.o..........',
    E,
    '.......o.......o........',
    E, E,
    '........................',
    '#####.........##########',
    '#####.........##########',
    '#####.........##########')

chunk('dj_relic_high',
    '.........R..............',
    '........###.............',
    E, E, E, E, E,
    '......####......####....',
    E, E,
    '....................e...',
    '########################',
    '########################',
    '########################')

chunk('dj_pillars',
    E, E, E,
    '..........o.......o.......',
    E,
    '.........###.....###......',
    '.........###.....###......',
    '.........###.....###......',
    '.........###.....###......',
    '.........###.....###......',
    '...^^^^^^###^^^^^###^^^^^.',
    '##########################',
    '##########################',
    '##########################')

# ---- trozos que necesitan dash
chunk('dash_gap',
    E, E, E, E, E, E,
    '.......o..o..o..o..o..o.....',
    E, E, E,
    '..7.........................',
    '######..............########',
    '######..............########',
    '######..............########')

chunk('dash_tunnel',
    '.......########################.......',
    '.......########################.......',
    '.......########################.......',
    '.......########################.......',
    '.......########################.......',
    '.......########################.......',
    E,
    E,
    '..............o.o.o.o..................',
    E,
    '......o............^^^^..........o.....',
    '#######################################',
    '#######################################',
    '#######################################')

chunk('dash_relic',
    E, E, E, E,
    '.................R.......',
    '...............#####.....',
    E,
    '..........o..o..o........',
    E, E,
    '.........................',
    '#######...........#######',
    '#######...........#######',
    '#######...........#######')

chunk('landing',
    E, E, E, E, E, E, E, E, E, E,
    '.....o.o.o.....',
    '###############',
    '###############',
    '###############')

chunk('goal',
    E, E, E, E, E, E, E, E, E,
    E,
    '......o.o.....G....',
    '###################',
    '###################',
    '###################')

chunk('boss_arena',
    '......................................###',
    '......................................###',
    '......................................###',
    '......................................###',
    '......................................###',
    '......................................###',
    '........#####...............#####.....###',
    '###...................................###',
    '###...................................###',
    '###...................................###',
    '###......H.........b..........G.......###',
    '#########################################',
    '#########################################',
    '#########################################')

chunk('boss_entry',
    E, E, E, E, E, E, E, E, E, E,
    '..o.C...o.o.',
    '############',
    '############',
    '############')

# --------------------------------------------------------------------------- niveles
# abilities: 'dj' doble salto, 'dash'. Lo que se GANA al completar el nivel va en 'reward'.
LEVELS = [
    dict(id='NatureDay', theme='NatureDay', name='Prado del Alba',
         subtitle='Donde la última luz aún resiste', music='NatureDay', light=1.0,
         ground=['Toad', 'Wolf'], flyers=['Bird', 'Crow'], abilities=[], reward='dj',
         tips={'1': 'Muévete con A / D o las flechas', '2': 'Salta con ESPACIO (mantén para saltar más alto)',
               '3': 'Ataca con C o clic izquierdo', '4': '¡Cuidado con los pinchos!',
               '5': 'Los muelles te lanzan muy alto: busca la reliquia'},
         chunks=['start', 'hop', 'gap3', 'attack_lesson', 'steps_up', 'high_flat_enemy', 'steps_down',
                 'checkpoint', 'spikes', 'spring_relic', 'enemy_ground', 'platforms_pit', 'heart_alcove',
                 'checkpoint', 'relic_low_tunnel', 'flyers', 'tower_relic', 'landing', 'goal']),
    dict(id='HauntedForest', theme='HauntedForest', name='Bosque Embrujado',
         subtitle='Las sombras susurran entre los árboles', music='HauntedForest', light=0.45,
         ground=['Werewolf', 'HellHound'], flyers=['Ghost', 'FireSkull'], abilities=['dj'], reward=None,
         tips={'6': 'Pulsa SALTAR otra vez en el aire: ¡doble salto!'},
         chunks=['start', 'dj_wall', 'high_flat_enemy', 'steps_down', 'enemy_plat', 'checkpoint', 'dj_gap',
                 'spikes_plat', 'flyers', 'dj_relic_high', 'checkpoint', 'spring_climb', 'drop_down',
                 'relic_low_tunnel', 'heart_alcove', 'dj_pillars', 'spring_relic', 'arena', 'goal']),
    dict(id='Ocean', theme='Ocean', name='Costa Olvidada',
         subtitle='El mar guarda los ecos perdidos', music='Ocean', light=0.95,
         ground=['Meerman', 'Toad'], flyers=['Bird', 'Crow'], abilities=['dj'], reward='dash',
         tips={},
         chunks=['start', 'gap3', 'enemy_ground', 'platforms_pit', 'dj_gap', 'checkpoint', 'spring_relic',
                 'tower', 'enemy_plat', 'dj_pillars', 'checkpoint', 'heart_alcove', 'dj_relic_high',
                 'spikes_plat', 'flyers', 'relic_low_tunnel', 'arena', 'goal']),
    dict(id='NightTown', theme='NightTown', name='Ciudad Nocturna',
         subtitle='Nadie duerme bajo esta luna', music='NightTown', light=0.55,
         ground=['Werewolf', 'Death'], flyers=['Ghost', 'Crow'], abilities=['dj', 'dash'], reward=None,
         tips={'7': 'Pulsa SHIFT o K para hacer un dash en el aire'},
         chunks=['start', 'dash_gap', 'enemy_ground', 'steps_up', 'high_flat_enemy', 'steps_down', 'checkpoint',
                 'dash_tunnel', 'flyers', 'dj_wall', 'dash_relic', 'checkpoint', 'enemy_plat', 'dj_pillars',
                 'heart_alcove', 'dj_relic_high', 'spring_relic', 'arena', 'goal']),
    dict(id='AlienWorld', theme='AlienWorld', name='Mundo Remoto',
         subtitle='Un cielo que nunca has visto', music='AlienWorld', light=0.9,
         ground=['AlienWalker', 'Lizard', 'Snake'], flyers=['AlienFlyer'], abilities=['dj', 'dash'], reward=None,
         tips={},
         chunks=['start', 'platforms_pit', 'enemy_ground', 'dash_gap', 'checkpoint', 'tower', 'dash_tunnel',
                 'dj_gap', 'dash_relic', 'checkpoint', 'arena', 'spring_climb', 'drop_down', 'dj_relic_high',
                 'heart_alcove', 'dj_pillars', 'relic_low_tunnel', 'flyers', 'goal']),
    dict(id='Cyberpunk', theme='Cyberpunk', name='Distrito Neón',
         subtitle='Las máquinas también sueñan', music='Cyberpunk', light=0.85,
         ground=['Bipedal', 'AlienWalker', 'Mech'], flyers=['AlienFlyer'], abilities=['dj', 'dash'], reward=None,
         tips={},
         chunks=['start', 'enemy_plat', 'dash_gap', 'dj_wall', 'checkpoint', 'dash_tunnel', 'arena',
                 'dj_pillars', 'checkpoint', 'spring_relic', 'tower', 'dash_relic', 'heart_alcove', 'spikes_plat',
                 'dj_relic_high', 'dj_gap', 'flyers', 'goal']),
    dict(id='LavaCaves', theme='LavaCaves', name='Corazón de Lava',
         subtitle='Donde nació el Crepúsculo', music='LavaCaves', light=0.65,
         ground=['HellHound', 'Nightmare'], flyers=['FireSkull', 'EyeDemon'], abilities=['dj', 'dash'], reward=None,
         boss='Ogre', boss_minions=['FireSkull', 'EyeDemon'],
         tips={},
         chunks=['start', 'dash_gap', 'enemy_ground', 'dj_pillars', 'checkpoint', 'dash_tunnel', 'dj_relic_high',
                 'tower', 'checkpoint', 'spring_relic', 'dash_relic', 'heart_alcove', 'flyers', 'boss_entry',
                 'boss_arena']),
]

# --------------------------------------------------------------------------- composición
def compose(level):
    cols = []
    for name in level['chunks']:
        rows = CH[name]
        for x in range(len(rows[0])):
            cols.append(''.join(rows[y][x] for y in range(H)))
    W = len(cols)
    grid = [''.join(cols[x][y] for x in range(W)) for y in range(H)]
    return grid

def check_level_markers(level, grid):
    txt = ''.join(grid)
    errs = []
    if txt.count('P') != 1: errs.append(f"P={txt.count('P')}")
    if txt.count('G') != 1: errs.append(f"G={txt.count('G')}")
    if txt.count('R') != 3: errs.append(f"reliquias={txt.count('R')} (deben ser 3)")
    if level.get('boss') and txt.count('b') != 1: errs.append('falta el jefe')
    return errs

# --------------------------------------------------------------------------- simulador
G = 9.81 * 3.0
SPEED = 6.5            # el héroe más lento
ACCEL = 70.0
JUMP = 3.2
DJUMP = 2.4
DASH_SPEED, DASH_TIME = 17.0, 0.16
SPRING = 8.0
MAX_FALL = 22.0
PW, PH = 1.5, 2.15     # caja del héroe más grande
DT = 1 / 50

class Level:
    def __init__(self, grid):
        self.grid = grid
        self.W = len(grid[0])
        self.kill_y = -4.0

    def cell(self, cx, cy):
        # cy: 0 = fila de abajo (fila 13). Debajo del nivel: sólido si la fila 13 lo es (relleno decorativo)
        if cx < 0 or cx >= self.W: return '#'
        if cy >= H: return '.'
        if cy < 0:
            return '#' if self.grid[H - 1][cx] == '#' and cy >= -6 else '.'
        return self.grid[H - 1 - cy][cx]

    def solid(self, cx, cy): return self.cell(cx, cy) == '#'

    def overlaps(self, x, y, ch, shrink=0.0):
        """¿La caja del jugador (pies en x,y) toca alguna celda con el carácter ch?"""
        x0, x1 = x - PW / 2 + shrink, x + PW / 2 - shrink
        y0, y1 = y + shrink, y + PH - shrink
        for cx in range(int(math.floor(x0 / CELL)), int(math.floor(x1 / CELL)) + 1):
            for cy in range(int(math.floor(y0 / CELL)), int(math.floor(y1 / CELL)) + 1):
                if self.cell(cx, cy) == ch: return True
        return False

    def collide(self, x, y):
        return self.overlaps(x, y, '#', 0.001)

def sim(L, x, y, d, jump, release=None, dj=None, dash=None, dash_dir=None, maxt=3.0, touched=None):
    """Simula desde (x,y) de pie. Devuelve (x,y) de aterrizaje o None si muere/no aterriza."""
    vx, vy = 0.0, 0.0
    if jump: vy = math.sqrt(2 * G * JUMP)
    t = 0.0
    dash_until = -1
    dj_used = dash_used = False
    airborne = jump
    ground_t = 0.0
    while t < maxt:
        # entrada
        if dash is not None and not dash_used and t >= dash:
            dash_used = True
            dash_until = t + DASH_TIME
        if dj is not None and not dj_used and t >= dj and airborne:
            dj_used = True
            vy = math.sqrt(2 * G * DJUMP)
        if release is not None and t >= release and vy > 0 and not getattr(sim, '_cut', False):
            pass
        if t < dash_until:
            vx, vy = (dash_dir or d or 1) * DASH_SPEED, 0.0
        else:
            target = d * SPEED
            acc = ACCEL * (0.6 if abs(vx) > SPEED + 0.5 else 1.0)
            vx = target if abs(target - vx) <= acc * DT else vx + math.copysign(acc * DT, target - vx)
            vy -= G * DT
            if release is not None and abs(t - release) < DT / 2 and vy > 0: vy *= 0.5
            vy = max(vy, -MAX_FALL)
        # mover X
        nx = x + vx * DT
        if L.collide(nx, y):
            vx = 0.0
        else:
            x = nx
        # mover Y
        ny = y + vy * DT
        landed = False
        if L.collide(x, ny):
            if vy < 0:
                landed = True
                # ajustar a la cara superior de la celda
                y = math.floor(ny / CELL + 1) * CELL
                if L.collide(x, y): y = ny  # caso raro
            vy = 0.0
        else:
            y = ny
        t += DT
        if touched is not None:
            for ch in 'GR':
                if L.overlaps(x, y, ch): touched.add((ch, int(x / CELL)))
        if L.overlaps(x, y, '^', 0.12): return None
        if y < L.kill_y: return None
        # muelle
        if vy <= 0 and L.overlaps(x, y - 0.05, 'S', 0.0) and not L.collide(x, y - 0.05) is False:
            pass
        if L.overlaps(x, y, 'S') and vy <= 0.1:
            vy = math.sqrt(2 * G * SPRING); airborne = True; dj_used = False; dash_used = False
            continue
        if landed:
            if airborne or t > 0.05:
                if not jump and not airborne:
                    pass
                return (x, y)
        else:
            if vy < -0.5: airborne = True
    return None

def walk(L, x, y, d, touched):
    """Camina en una dirección; devuelve las posiciones de pie que va pisando y el aterrizaje si cae."""
    out = []
    vx = 0.0
    t = 0.0
    while t < 4.0:
        vx = min(SPEED, vx + ACCEL * DT)
        nx = x + d * vx * DT
        if L.collide(nx, y): break
        x = nx
        t += DT
        if L.overlaps(x, y, '^', 0.12): return out
        if touched is not None:
            for ch in 'GR':
                if L.overlaps(x, y, ch): touched.add((ch, int(x / CELL)))
        if L.overlaps(x, y, 'S'):
            r = sim_from_vy(L, x, y, d, math.sqrt(2 * G * SPRING), touched)
            if r: out.append(r)
            return out
        if not L.collide(x, y - 0.05):
            # cae
            r = sim(L, x, y, d, False, touched=touched)
            if r: out.append(r)
            r = sim(L, x, y, 0, False, touched=touched)
            if r: out.append(r)
            return out
        if len(out) == 0 or abs(out[-1][0] - x) > 0.6: out.append((x, y))
    return out

def sim_from_vy(L, x, y, d, vy0, touched):
    # rebote de muelle: aproximado como un salto más alto
    global JUMP
    old = JUMP
    JUMP = SPRING
    try:
        best = []
        for dd in (d, 0, -d):
            r = sim(L, x, y + 0.01, dd, True, touched=touched, maxt=4.0)
            if r: best.append(r)
        return best[0] if best else None
    finally:
        JUMP = old

def validate(level, grid):
    L = Level(grid)
    ab = set(level['abilities'])
    allab = {'dj', 'dash'}
    def find(ch):
        for r in range(H):
            c = grid[r].find(ch)
            if c >= 0: return c, H - 1 - r
        return None
    px, py = find('P')
    start = ((px + 0.5) * CELL, (py) * CELL)
    def explore(abilities):
        touched = set()
        seen = set()
        frontier = [start]
        actions = []
        for d in (-1, 0, 1):
            for r in (None, 0.15, 0.3):
                actions.append((d, r, None, None))
            if 'dj' in abilities:
                for j in (0.2, 0.4, 0.6):
                    actions.append((d, None, j, None))
            if 'dash' in abilities and d != 0:
                for sdash in (0.08, 0.3, 0.5):
                    actions.append((d, None, None, sdash))
                    if 'dj' in abilities:
                        actions.append((d, None, 0.4, sdash + 0.15))
        while frontier:
            x, y = frontier.pop()
            key = (round(x / 0.45), round(y / CELL))
            if key in seen: continue
            seen.add(key)
            nxt = []
            for d in (-1, 1):
                nxt += walk(L, x, y, d, touched)
            for (d, r, j, s) in actions:
                res = sim(L, x, y + 0.001, d, True, release=r, dj=j, dash=s, dash_dir=d, touched=touched)
                if res: nxt.append(res)
            if 'dash' in abilities:
                for d in (-1, 1):
                    res = sim(L, x, y + 0.001, d, False, dash=0.0, dash_dir=d, touched=touched)
                    if res: nxt.append(res)
            for p in nxt:
                k = (round(p[0] / 0.45), round(p[1] / CELL))
                if k not in seen: frontier.append(p)
        explore.maxx = max((k[0] for k in seen), default=0) * 0.45 / CELL
        return touched
    t1 = explore(ab)
    maxcol = explore.maxx
    goal_ok = any(ch == 'G' for ch, _ in t1)
    relics_total = sum(row.count('R') for row in grid)
    relic_cols = sorted({c for r in grid for c, ch in enumerate(r) if ch == 'R'})
    def relics_in(touched):
        got = set()
        for ch, cx in touched:
            if ch == 'R':
                for rc in relic_cols:
                    if abs(rc - cx) <= 2: got.add(rc)
        return got
    r_now = relics_in(t1)
    t2 = explore(allab) if ab != allab else t1
    r_all = relics_in(t2)
    return goal_ok, len(r_now), len(r_all), relics_total, round(maxcol)

# --------------------------------------------------------------------------- C#
def cs_string(s):
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'

def gen_cs(path):
    out = []
    out.append('// GENERADO por Tools/levels.py. No lo edites a mano: cambia Tools/levels.py y vuelve a ejecutarlo.')
    out.append('using System.Collections.Generic;')
    out.append('')
    out.append('public static class LevelData')
    out.append('{')
    out.append('    public const int Height = %d;' % H)
    out.append('')
    out.append('    public static readonly Dictionary<string, string[]> Chunks = new Dictionary<string, string[]>')
    out.append('    {')
    for name, rows in CH.items():
        out.append('        [%s] = new[]' % cs_string(name))
        out.append('        {')
        for r in rows: out.append('            %s,' % cs_string(r))
        out.append('        },')
    out.append('    };')
    out.append('')
    out.append('    public static readonly LevelDef[] Levels =')
    out.append('    {')
    for lv in LEVELS:
        tips = ', '.join('{ \'%s\', %s }' % (k, cs_string(v)) for k, v in lv['tips'].items())
        def arr(a): return 'new string[] { ' + ', '.join(cs_string(x) for x in a) + ' }'
        out.append('        new LevelDef')
        out.append('        {')
        out.append('            id = %s, theme = %s, name = %s,' % (cs_string(lv['id']), cs_string(lv['theme']), cs_string(lv['name'])))
        out.append('            subtitle = %s, music = %s, light = %sf,' % (cs_string(lv['subtitle']), cs_string(lv['music']), lv['light']))
        out.append('            groundEnemies = %s, flyingEnemies = %s,' % (arr(lv['ground']), arr(lv['flyers'])))
        out.append('            reward = %s, boss = %s, bossMinions = %s,' % (
            cs_string(lv['reward'] or ''), cs_string(lv.get('boss') or ''), arr(lv.get('boss_minions', []))))
        out.append('            tips = new Dictionary<char, string> { %s },' % tips)
        out.append('            chunks = %s,' % arr(lv['chunks']))
        out.append('        },')
    out.append('    };')
    out.append('}')
    out.append('')
    out.append('public class LevelDef')
    out.append('{')
    out.append('    public string id, theme, name, subtitle, music, reward, boss;')
    out.append('    public float light = 1f;')
    out.append('    public string[] groundEnemies, flyingEnemies, bossMinions, chunks;')
    out.append('    public Dictionary<char, string> tips;')
    out.append('}')
    with open(path, 'w', encoding='utf-8') as f:
        f.write('\n'.join(out) + '\n')

if __name__ == '__main__':
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    ok = True
    for lv in LEVELS:
        grid = compose(lv)
        errs = check_level_markers(lv, grid)
        if errs:
            ok = False
            print(f"[{lv['id']}] ERRORES: {errs}")
        if '--quick' not in sys.argv and not errs:
            if len(sys.argv) > 1 and sys.argv[-1] not in (lv['id'], '--all'): continue
            g, rn, ra, rt, mx = validate(lv, grid)
            status = 'OK' if g and ra == rt else 'FALLO'
            if status != 'OK': ok = False
            print(f"[{lv['id']}] ancho {len(grid[0])}  portal alcanzable: {g}  reliquias ahora {rn}/{rt}, con todo {ra}/{rt}  columna más lejana {mx}  -> {status}")
    gen_cs(os.path.join(root, 'Assets', 'Scripts', 'Game', 'LevelData.cs'))
    print('LevelData.cs generado.' if ok else 'LevelData.cs generado (hay fallos arriba).')
    sys.exit(0 if ok else 1)
