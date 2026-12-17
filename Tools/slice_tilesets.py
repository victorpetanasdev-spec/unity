# Corta tilesets en tiles de 16x16 y añade sus entradas a DuskTilesetData.cs
import os, re, sys
from PIL import Image
A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets")
S = A + "/Sprites/"
SHEETS = {
 "Gothic":      "Gothicvania/Environments/Gothic-Horror-Files/PNG/layers/tiles.png",
 "Forest":      "Gothicvania/Environments/HauntedForest/Layers/tileset.png",
 "SciFi":       "Warped/Environments/sci-fi-interior-platform/PNG/tile-set-sci-fi-interior-platform.png",
 "Ocean":       "Warped/Environments/Ocean View Files/Layers/Day/Tile.png",
 "AlienEnv":    "Warped/Environments/alien-environment/PNG/layers/tileset.png",
 "AnotherWorld":"Warped/Environments/another-world/PNG/another-world-tileset.png",
 "Caverns":     "Gothicvania/Environments/caverns-files-web/layers/tiles.png",
 "Day":         "Gothicvania/Environments/Day-Platformer/PNG/tileset.png",
 "Castle":      "Gothicvania/Environments/Gothic-Castle-Files/PNG/layers/gothic-castle-tileset.png",
 "CastleInterior":"Gothicvania/Environments/Old-dark-Castle-tileset-Files/PNG/old-dark-castle-interior-tileset.png",
 "Junk":        "Gothicvania/Environments/Junk Wastelands Files/layers/tileset.png",
 "Flesh":       "Gothicvania/Environments/Living-Tissue-Platform-Files/PNG/layers/tileset.png",
 "RockyBeach":  "Gothicvania/Environments/Rocky Beach environment/layers/tileset.png",
 "RockyPass":   "Gothicvania/Environments/Rocky Pass Files/PNG/tileset.png",
 "Rocky1":      "Gothicvania/Environments/Rocky-Tileset/PNG/layers/rocky-tileset.png",
 "Rocky2":      "Gothicvania/Environments/Rocky-Tileset/PNG/layers/rocky-tileset-2.png",
 "Country":     "Gothicvania/Environments/country-platform-files/layers/country-platform-tileset.png",
 "MistForest":  "Gothicvania/Environments/mist-forest-background/layers/mist-forest-background-tiles.png",
 "Treasure":    "Gothicvania/Environments/treasure-hoard-platform/PNG/ground.png",
 "SciFiEnv":    "Warped/Environments/sci-fi-environment-background-files/PNG/sci-fi-environment-tileset.png",
 "WarpedZone":  "Warped/Environments/Warped Zone 202/tileset.png",
}
def find(rel):
    p = S + rel
    if os.path.exists(p): return p
    base = os.path.basename(rel); d = S + os.path.dirname(rel).split("/")[0]
    for root,_,fs in os.walk(S + "/".join(rel.split("/")[:3])):
        if base in fs: return os.path.join(root, base)
    return None
def is_checker(c):
    px = c.getdata(); cols = set(px)
    return all(p[3]==255 for p in px) and len(cols)<=2 and all(abs(p[0]-p[1])<8 and abs(p[1]-p[2])<8 for p in cols)
lines = []
for pal, rel in SHEETS.items():
    p = find(rel)
    if not p: print("NO ENCONTRADO", pal, rel); continue
    im = Image.open(p).convert("RGBA")
    out = f"{A}/Tilesets/Dusk/Textures/{pal}"; os.makedirs(out, exist_ok=True)
    for f in os.listdir(out):
        if f.endswith(".png"): os.remove(os.path.join(out,f)) if False else None
    n = 0
    cols, rows = im.width//16, im.height//16
    def solid(c, r):
        cell = im.crop((c*16, r*16, c*16+16, r*16+16)); px = list(cell.getdata())
        return px[0] if px[0][3] == 255 and all(q == px[0] for q in px) else None
    sol = {(c, r): solid(c, r) for r in range(rows) for c in range(cols)}
    keep = set()
    for r in range(rows):
        for c in range(cols):
            cell = im.crop((c*16, r*16, c*16+16, r*16+16))
            if cell.getchannel("A").getbbox() is None or is_checker(cell): continue
            if sol[(c, r)] is not None and any(sol.get(k) not in (None, sol[(c, r)]) for k in ((c+1, r), (c-1, r), (c, r+1), (c, r-1))): continue   # cabecera de ajedrez
            name = f"{pal}_c{c:02d}_r{r:02d}"
            cell.save(f"{out}/{name}.png"); keep.add(name + ".png")
            lines.append(f'        ("{pal}", "{name}", {c}, {-r}, "tile"),')
            n += 1
    # PNG sobrantes de ejecuciones anteriores -> carpeta _to_delete (el borrado está desactivado en el equipo)
    for f in os.listdir(out):
        if f.endswith(".png") and f not in keep:
            dst = f"{A}/../_to_delete/stale_tiles/{pal}"; os.makedirs(dst, exist_ok=True)
            for ext in ("", ".meta"):
                if os.path.exists(f"{out}/{f}{ext}"): os.replace(f"{out}/{f}{ext}", f"{dst}/{f}{ext}")
    print(pal, p.replace(S,""), im.size, n, "tiles")
f = A + "/Scripts/Editor/DuskTilesetData.cs"
s = open(f).read()
s = re.sub(r"\n        // --- hojas completas.*?// --- fin hojas ---\n", "\n", s, flags=re.S)
block = "\n        // --- hojas completas (generado por Tools/slice_tilesets.py) ---\n" + "\n".join(lines) + "\n        // --- fin hojas ---\n"
i = s.rindex("    };")
s = s[:i] + block + s[i:]
open(f,"w").write(s); print("total", len(lines))
