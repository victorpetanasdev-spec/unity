#if UNITY_EDITOR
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
        new Theme { name = "NightTown", palette = "Gothic", top = "Gothic_c02_r04", fill = "Gothic_c02_r05",
            player = "Player", enemies = new[] { "Ghost", "Crow", "Werewolf", "Death" }, bg = new Color32(4, 12, 12, 255),
            layers = new[] {
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-sky.png", 1.0f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-clouds.png", 0.9f, -55, 0.15f, "Float", 114, 0f, 0f),
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-mountains.png", 0.75f, -50, 0f, "Bottom", 0, 0f, 0f),
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-mountains-lights.png", 0.75f, -49, 0f, "Bottom", 0, 0f, 0f),
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-far-buildings.png", 0.6f, -40, 0f, "Bottom", 0, 0f, 0f),
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-town.png", 0.4f, -30, 0f, "Bottom", 0, 0f, 0f),
                new L("Gothicvania/Environments/night-town-background-files/layers/night-town-background-forest.png", 0.2f, -20, 0f, "Bottom", 0, 0f, 0f) } },
        new Theme { name = "HauntedForest", palette = "Forest", top = "Forest_c27_r05", fill = "Forest_c27_r06",
            player = "Player", enemies = new[] { "Werewolf", "Ghost", "FireSkull", "HellHound" }, bg = new Color32(0, 0, 0, 255),
            layers = new[] {
                new L("Gothicvania/Environments/HauntedForest/Layers/back.png", 0.9f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Gothicvania/Environments/HauntedForest/Layers/middle.png", 0.5f, -40, 0f, "Fill", 0, 0f, 0f) } },
        new Theme { name = "Cyberpunk", palette = "SciFi", top = "SciFi_c12_r01", fill = "SciFi_c12_r02",
            player = "Detective", enemies = new[] { "Bipedal", "Mech", "AlienWalker", "AlienFlyer" }, bg = new Color32(40, 29, 81, 255),
            layers = new[] {
                new L("Warped/Environments/Synth City/city skyline/Layers/back.png", 0.95f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Warped/Environments/Synth City/city skyline/Layers/buildings.png", 0.6f, -40, 0f, "Bottom", 0, 0f, 0f),
                new L("Warped/Environments/Synth City/city skyline/Layers/front.png", 0.3f, -20, 0f, "Bottom", 0, 0f, 0f) } },
        new Theme { name = "Ocean", palette = "Ocean", top = "Ocean_c03_r01", fill = "Ocean_c04_r01",
            player = "Heroine", enemies = new[] { "Bird", "Crow", "Toad", "Meerman" }, bg = new Color32(0, 0, 80, 255),
            layers = new[] {
                new L("Warped/Environments/Ocean View Files/Layers/Day/Back.png", 1.0f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Warped/Environments/Ocean View Files/Layers/Day/Clouds.png", 0.9f, -50, 0.1f, "Float", 138, 0f, 0f),
                new L("Warped/Environments/Ocean View Files/Layers/Day/Middle.png", 0.5f, -30, 0f, "Bottom", 0, 0f, 0f) } },
        new Theme { name = "Space", palette = "AlienEnv", top = "AlienEnv_c08_r06", fill = "AlienEnv_c08_r07",
            player = "Marine", enemies = new[] { "AlienFlyer", "AlienWalker", "Bipedal", "Mech" }, bg = new Color32(0, 4, 24, 255),
            layers = new[] {
                new L("Warped/Environments/space_background_pack/Blue Version/layered/blue-back.png", 1.0f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Warped/Environments/space_background_pack/Blue Version/layered/blue-stars.png", 0.9f, -55, 0.05f, "Float", 3, 0f, 0f),
                new L("Warped/Environments/space_background_pack/Blue Version/layered/prop-planet-big.png", 0.8f, -50, 0f, "Prop", 0, 10f, 5f),
                new L("Warped/Environments/space_background_pack/Blue Version/layered/prop-planet-small.png", 0.85f, -49, 0f, "Prop", 0, -7f, 7f),
                new L("Warped/Environments/space_background_pack/Blue Version/layered/asteroid-1.png", 0.5f, -30, 0f, "Prop", 0, 22f, 3f) } },
        new Theme { name = "AlienWorld", palette = "AnotherWorld", top = "AnotherWorld_c21_r02", fill = "AnotherWorld_c21_r03",
            player = "Marine", enemies = new[] { "AlienWalker", "Lizard", "Snake", "AlienFlyer" }, bg = new Color32(31, 136, 119, 255),
            layers = new[] {
                new L("Warped/Environments/another-world/PNG/layered/sky.png", 1.0f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Warped/Environments/another-world/PNG/layered/back-towers.png", 0.5f, -30, 0f, "Bottom", 0, 0f, 0f) } },
        new Theme { name = "LavaCaves", palette = "Caverns", top = "Caverns_c03_r15", fill = "Caverns_c03_r16",
            player = "Player", enemies = new[] { "HellHound", "FireSkull", "EyeDemon", "Nightmare" }, bg = new Color32(52, 26, 55, 255),
            layers = new[] {
                new L("Gothicvania/Environments/lava-background/PNG/background.png", 0.95f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Gothicvania/Environments/lava-background/PNG/middle-rocks.png", 0.5f, -30, 0f, "Fill", 0, 0f, 0f) } },
        new Theme { name = "NatureDay", palette = "Day", top = "Day_c14_r04", fill = "Day_c14_r05",
            player = "Heroine", enemies = new[] { "Toad", "Wolf", "Bird", "Crow" }, bg = new Color32(112, 227, 206, 255),
            layers = new[] {
                new L("Gothicvania/Environments/Day-Platformer/PNG/sky.png", 1.0f, -60, 0f, "Fill", 0, 0f, 0f),
                new L("Gothicvania/Environments/Day-Platformer/PNG/clouds.png", 0.8f, -50, 0.2f, "Bottom", 0, 0f, 0f),
                new L("Gothicvania/Environments/Day-Platformer/PNG/trees.png", 0.4f, -30, 0f, "Bottom", 0, 0f, 0f) } },
    };
}
#endif
