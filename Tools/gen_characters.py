# Genera Assets/Scripts/Editor/DuskCharacterBuilder.Extra.cs midiendo los sprites con PIL
import os, re
from PIL import Image
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","Assets")
S=A+"/Sprites/"
W="Warped/Characters/"; G="Gothicvania/Characters/"
def num(f):
    m=re.findall(r"\d+",os.path.splitext(f)[0]); return int(m[-1]) if m else 0
def frames(d):
    fs=[f for f in os.listdir(d) if f.lower().endswith(".png")]
    return [os.path.join(d,f) for f in sorted(fs,key=lambda f:(num(f),f))]
# (state, folder, fps, loop, maxFrames)
def an(*a): return a
PLAYER_PARAMS='new[] { ("Speed", F), ("VelY", F), ("Grounded", B), ("Dead", B), ("Attack", T), ("Hurt", T) }'
GROUND_T='''Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f))'''
RUN_T='''Go("Idle", "Run", Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f))'''
def player_t(has_air, has_dead, has_hurt):
    t=['Go("Idle", "Run", Gt("Speed", 0.1f))','Go("Run", "Idle", Lt("Speed", 0.1f))',
       'Go("Idle", "Jump", Not("Grounded"))','Go("Run", "Jump", Not("Grounded"))',
       'Go("Jump", "Idle", Is("Grounded"), Lt("Speed", 0.1f))','Go("Jump", "Run", Is("Grounded"), Gt("Speed", 0.1f))',
       'Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Is("Grounded"))',
       'Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Not("Grounded"))',
       'Done("Attack", "Idle")']
    if has_hurt: t+=['Go("Any", "Hurt", new Cond("Hurt", AnimatorConditionMode.If))','Done("Hurt", "Idle")']
    if has_dead: t+=['Go("Any", "Dead", Is("Dead"))','Go("Dead", "Idle", Not("Dead"))']
    return t
GROUND_P='GroundParams()'
LEAP_T='''Go("Idle", "Jump", Not("Grounded")), Go("Jump", "Idle", Is("Grounded"))'''
FLY_T='''Go("Idle", "Fly", Is("Flying")), Go("Fly", "Idle", Not("Flying"))'''
CH=[
 # name, root, faces_right, center, role, hp, sort, colW, colH, anims, transitions, params, reach
 dict(n="Detective",r=W+"cyberpunk-detective/sprites/",fr=True,role="player",hp=5,sort=20,cw=.7,ch=.97,reach=100,
   a=[("Idle","walk",6,True,1),("Run","walk",12,True,0),("Jump","walk",8,False,1),("Attack","shot",14,False,0),("Dead","death",8,False,0)],
   t=player_t(False,True,False),p=PLAYER_PARAMS),
 dict(n="Marine",r=W+"space-marine-lite/Sprites/",fr=True,role="player",hp=5,sort=20,cw=.6,ch=.97,reach=110,
   a=[("Idle","Idle/sprites",6,True,0),("Run","Run with Gun/sprites",14,True,0),("Jump","Jump with Gun/sprites",10,False,0),("Attack","Shoot/sprites",12,False,0),("Dead","Die/sprites",6,False,0)],
   t=player_t(False,True,False),p=PLAYER_PARAMS),
 dict(n="Heroine",r=G+"Bridge Heroine/Heroine base/Sprites/",fr=True,role="player",hp=5,sort=20,cw=.6,ch=.97,reach=40,
   a=[("Idle","idle",6,True,0),("Run","run",14,True,0),("Jump","jump",8,False,0),("Attack","player-attack",16,False,0)],
   t=player_t(False,False,False),p=PLAYER_PARAMS),
 dict(n="AlienWalker",r=W+"alien-walking-enemy/Sprites/",fr=False,role="ground",hp=2,sort=10,cw=.8,ch=.95,
   a=[("Idle","Idle",6,True,0),("Walk","walk",10,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="AlienFlyer",r=W+"alien-flying-enemy/",fr=True,center=True,role="flyer",hp=2,sort=12,cw=.7,ch=.7,
   a=[("Idle","sprites",8,True,0),("Fly","sprites",12,True,0)],t=[FLY_T],p='new[] { ("Flying", B) }'),
 dict(n="Bipedal",r=W+"bipedal-Unit/",fr=True,role="heavy",hp=4,sort=10,cw=.6,ch=.97,
   a=[("Idle","sprites",6,True,1),("Walk","sprites",8,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="Mech",r=W+"mech-unit/",fr=True,role="heavy",hp=6,sort=10,cw=.6,ch=.97,
   a=[("Idle","sprites",6,True,1),("Walk","sprites",8,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="Lizard",r=W+"Grotto-escape-2-lizzard/sprites/",fr=True,role="fast",hp=2,sort=10,cw=.85,ch=.95,
   a=[("Idle","idle",6,True,0),("Walk","walk",10,True,0),("Run","run",14,True,0)],
   t=['Go("Idle", "Walk", Gt("Speed", 0.1f), Not("Chasing")), Go("Idle", "Run", Gt("Speed", 0.1f), Is("Chasing")), Go("Walk", "Idle", Lt("Speed", 0.1f)), Go("Walk", "Run", Is("Chasing")), Go("Run", "Walk", Not("Chasing"), Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f))'],p=GROUND_P),
 dict(n="Snake",r=W+"Grotto-escape-2-snake/sprites/",fr=True,role="ground",hp=1,sort=10,cw=.85,ch=.9,
   a=[("Idle","idle",6,True,0),("Walk","walk",8,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="Toad",r=G+"mutant-toad/Sprites/",fr=True,role="leaper",hp=3,sort=10,cw=.8,ch=.95,
   a=[("Idle","idle",6,True,0),("Jump","jump",10,False,0)],t=[LEAP_T],p=GROUND_P),
 dict(n="Bird",r=G+"flying-bird/Sprites/",fr=True,center=True,role="flyer",hp=1,sort=12,cw=.8,ch=.7,
   a=[("Idle","Colored",8,True,0),("Fly","Colored",12,True,0)],t=[FLY_T],p='new[] { ("Flying", B) }'),
 dict(n="EyeDemon",r=G+"flying-eye-demon/",fr=False,center=True,role="flyer",hp=2,sort=12,cw=.7,ch=.7,
   a=[("Idle","Sprites",8,True,0),("Fly","Sprites",12,True,0)],t=[FLY_T],p='new[] { ("Flying", B) }'),
 dict(n="FireSkull",r=G+"Fire-Skull-Files/Sprites/",fr=False,center=True,role="flyer",hp=2,sort=12,cw=.6,ch=.6,
   a=[("Idle","NoFire",8,True,0),("Fly","Fire",12,True,0)],t=[FLY_T],p='new[] { ("Flying", B) }'),
 dict(n="Wolf",r=G+"wolf-runing-cycle/",fr=True,role="fast",hp=2,sort=10,cw=.9,ch=.95,
   a=[("Idle","Sprites",6,True,1),("Walk","Sprites",12,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="Meerman",r=G+"meerman/",fr=True,role="ground",hp=2,sort=10,cw=.7,ch=.95,
   a=[("Idle","Sprites",4,True,1),("Walk","Sprites",5,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="Death",r=G+"death/Sprites/",fr=False,role="heavy",hp=4,sort=10,cw=.5,ch=.97,
   a=[("Idle","walk",6,True,1),("Walk","walk",8,True,0)],t=[GROUND_T],p=GROUND_P),
 dict(n="Nightmare",r=G+"Nightmare-Files/Sprites/",fr=False,role="fast",hp=3,sort=10,cw=.6,ch=.95,
   a=[("Idle","Idle",6,True,0),("Walk","Run",10,True,0)],t=[GROUND_T],p=GROUND_P),
]
out=[]
for c in CH:
    d=S+c["r"]+c["a"][0][1]
    fs=frames(d)
    if c["a"][0][4]: fs=fs[:c["a"][0][4]]
    ims=[Image.open(f).convert("RGBA") for f in fs]
    cw,chh=ims[0].size
    bb=[im.getchannel("A").getbbox() for im in ims]
    x0=min(b[0] for b in bb); y0=min(b[1] for b in bb); x1=max(b[2] for b in bb); y1=max(b[3] for b in bb)
    print(c["n"],(cw,chh),(x0,y0,x1,y1),len(fs))
    anims=", ".join(f'new Anim("{s}", "{f}", {fps}f, {"true" if l else "false"}, {m})' for s,f,fps,l,m in c["a"])
    trans=", ".join(c["t"])
    out.append(f'''            new CharDef {{
                name = "{c["n"]}", spriteRoot = "{c["r"]}", facesRight = {"true" if c["fr"] else "false"},{" originAtCenter = true," if c.get("center") else ""}
                canvasW = {cw}, canvasH = {chh}, bx0 = {x0}, by0 = {y0}, bx1 = {x1}, by1 = {y1}, colW = {c["cw"]}f, colH = {c["ch"]}f, sortingOrder = {c["sort"]},
                role = "{c["role"]}", hp = {c["hp"]},{(" reachPx = %sf," % c["reach"]) if "reach" in c else ""}
                anims = new[] {{ {anims} }},
                parameters = {c["p"]},
                transitions = new[] {{ {trans} }} }},
''')
src='''#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.Animations;

// GENERADO por Tools/gen_characters.py (midiendo los sprites). Personajes nuevos para las escenas temáticas.
public static partial class DuskCharacterBuilder
{
    static List<CharDef> ExtraDefinitions()
    {
        return new List<CharDef>
        {
'''+"".join(out)+'''        };
    }
}
#endif
'''
open(A+"/Scripts/Editor/DuskCharacterBuilder.Extra.cs","w").write(src)
