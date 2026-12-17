# Genera Assets/Scripts/Editor/DuskSceneData.cs midiendo las capas de parallax (modo Fill / Bottom / Float)
import os
from PIL import Image
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","Assets")
S=A+"/Sprites/"
NT="Gothicvania/Environments/night-town-background-files/layers/night-town-background-"
HF="Gothicvania/Environments/HauntedForest/Layers/"
CP="Warped/Environments/Synth City/city skyline/Layers/"
OC="Warped/Environments/Ocean View Files/Layers/Day/"
SP="Warped/Environments/space_background_pack/Blue Version/layered/"
AW="Warped/Environments/another-world/PNG/layered/"
LV="Gothicvania/Environments/lava-background/PNG/"
DY="Gothicvania/Environments/Day-Platformer/PNG/"
# capa: (ruta, factor, orden, autoscroll) ; prop: ("prop", ruta, factor, orden, x, y)
THEMES=[
 dict(n="NightTown",pal="Gothic",top="c02_r04",fill="c02_r05",player="Player",en=["Ghost","Crow","Werewolf","Death"],
  L=[(NT+"sky",1.0,-60,0),(NT+"clouds",.9,-55,.15),(NT+"mountains",.75,-50,0),(NT+"mountains-lights",.75,-49,0),(NT+"far-buildings",.6,-40,0),(NT+"town",.4,-30,0),(NT+"forest",.2,-20,0)]),
 dict(n="HauntedForest",pal="Forest",top="c27_r05",fill="c27_r06",player="Player",en=["Werewolf","Ghost","FireSkull","HellHound"],
  L=[(HF+"back",.9,-60,0),(HF+"middle",.5,-40,0)]),
 dict(n="Cyberpunk",pal="SciFi",top="c12_r01",fill="c12_r02",player="Detective",en=["Bipedal","Mech","AlienWalker","AlienFlyer"],
  L=[(CP+"back",.95,-60,0),(CP+"buildings",.6,-40,0),(CP+"front",.3,-20,0)]),
 dict(n="Ocean",pal="Ocean",top="c03_r01",fill="c04_r01",player="Heroine",en=["Bird","Crow","Toad","Meerman"],
  L=[(OC+"Back",1.0,-60,0),(OC+"Clouds",.9,-50,.1),(OC+"Middle",.5,-30,0)]),
 dict(n="Space",pal="AlienEnv",top="c08_r06",fill="c08_r07",player="Marine",en=["AlienFlyer","AlienWalker","Bipedal","Mech"],
  L=[(SP+"blue-back",1.0,-60,0),(SP+"blue-stars",.9,-55,.05),("prop",SP+"prop-planet-big",.8,-50,10,5),("prop",SP+"prop-planet-small",.85,-49,-7,7),("prop",SP+"asteroid-1",.5,-30,22,3)]),
 dict(n="AlienWorld",pal="AnotherWorld",top="c21_r02",fill="c21_r03",player="Marine",en=["AlienWalker","Lizard","Snake","AlienFlyer"],
  L=[(AW+"sky",1.0,-60,0),(AW+"back-towers",.5,-30,0)]),
 dict(n="LavaCaves",pal="Caverns",top="c03_r15",fill="c03_r16",player="Player",en=["HellHound","FireSkull","EyeDemon","Nightmare"],
  L=[(LV+"background",.95,-60,0),(LV+"middle-rocks",.5,-30,0)]),
 dict(n="NatureDay",pal="Day",top="c14_r04",fill="c14_r05",player="Heroine",en=["Toad","Wolf","Bird","Crow"],
  L=[(DY+"sky",1.0,-60,0),(DY+"clouds",.8,-50,.2),(DY+"trees",.4,-30,0)]),
]
def measure(rel):
    im=Image.open(S+rel+".png").convert("RGBA"); a=im.getchannel("A"); w,h=im.size
    top=sum(1 for x in range(w) if a.getpixel((x,0))>200)/w
    bot=sum(1 for x in range(w) if a.getpixel((x,h-1))>200)/w
    bb=a.getbbox(); mode="Fill" if top>=.5 else ("Bottom" if (h-bb[3])<=2 else "Float")
    return im,mode,(h-bb[3])
o=[]
for t in THEMES:
    im0=Image.open(S+(t["L"][0][0] if t["L"][0][0]!="prop" else t["L"][0][1])+".png").convert("RGBA")
    r,g,b,_=im0.getpixel((0,0))
    ls=[]
    for l in t["L"]:
        if l[0]=="prop":
            _,rel,f,order,x,y=l; ls.append(f'new L("{rel}.png", {f}f, {order}, 0f, "Prop", 0, {x}f, {y}f)')
        else:
            rel,f,order,auto=l; im,mode,pad=measure(rel)
            print(t["n"],rel.split("/")[-1],mode,pad)
            ls.append(f'new L("{rel}.png", {f}f, {order}, {auto}f, "{mode}", {pad}, 0f, 0f)')
    en=", ".join(f'"{e}"' for e in t["en"])
    o.append(f'''        new Theme {{ name = "{t["n"]}", palette = "{t["pal"]}", top = "{t["pal"]}_{t["top"]}", fill = "{t["pal"]}_{t["fill"]}",
            player = "{t["player"]}", enemies = new[] {{ {en} }}, bg = new Color32({r}, {g}, {b}, 255),
            layers = new[] {{
                {(","+chr(10)+"                ").join(ls)} }} }},''')
src='''#if UNITY_EDITOR
using UnityEngine;

// GENERADO por Tools/gen_scene_data.py. Datos de cada escena temática (capas de parallax medidas con PIL).
public static class DuskSceneData
{
    // path: ruta del sprite desde Assets/Sprites. mode: Fill (cubre la pantalla), Bottom (apoyada en el suelo),
    // Float (flotante, p. ej. nubes) o Prop (sprite suelto en x,y). pad: píxeles transparentes bajo el contenido.
    public class L
    {
        public string path, mode; public float factor, auto, x, y; public int order, pad;
        public L(string path, float factor, int order, float auto, string mode, int pad, float x, float y)
        { this.path = path; this.factor = factor; this.order = order; this.auto = auto; this.mode = mode; this.pad = pad; this.x = x; this.y = y; }
    }

    public class Theme
    {
        public string name, palette, top, fill, player;
        public string[] enemies;
        public Color32 bg;
        public L[] layers;
    }

    public static readonly Theme[] Themes =
    {
'''+"\n".join(o)+'''
    };
}
#endif
'''
open(A+"/Scripts/Editor/DuskSceneData.cs","w").write(src)
