#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.Animations;

// GENERADO por Tools/gen_characters.py (midiendo los sprites). Personajes nuevos para las escenas temáticas.
public static partial class DuskCharacterBuilder
{
    static List<CharDef> ExtraDefinitions()
    {
        return new List<CharDef>
        {
            new CharDef {
                name = "Detective", spriteRoot = "Warped/Characters/cyberpunk-detective/sprites/", facesRight = true,
                canvasW = 32, canvasH = 32, bx0 = 9, by0 = 7, bx1 = 23, by1 = 32, colW = 0.7f, colH = 0.97f, sortingOrder = 20,
                role = "player", hp = 5, reachPx = 100f,
                anims = new[] { new Anim("Idle", "walk", 6f, true, 1), new Anim("Run", "walk", 12f, true, 0), new Anim("Jump", "walk", 8f, false, 1), new Anim("Attack", "shot", 14f, false, 0), new Anim("Dead", "death", 8f, false, 0) },
                parameters = new[] { ("Speed", F), ("VelY", F), ("Grounded", B), ("Dead", B), ("Attack", T), ("Hurt", T) },
                transitions = new[] { Go("Idle", "Run", Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)), Go("Idle", "Jump", Not("Grounded")), Go("Run", "Jump", Not("Grounded")), Go("Jump", "Idle", Is("Grounded"), Lt("Speed", 0.1f)), Go("Jump", "Run", Is("Grounded"), Gt("Speed", 0.1f)), Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Is("Grounded")), Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Not("Grounded")), Done("Attack", "Idle"), Go("Any", "Dead", Is("Dead")), Go("Dead", "Idle", Not("Dead")) } },
            new CharDef {
                name = "Marine", spriteRoot = "Warped/Characters/space-marine-lite/Sprites/", facesRight = true,
                canvasW = 75, canvasH = 48, bx0 = 25, by0 = 11, bx1 = 48, by1 = 48, colW = 0.6f, colH = 0.97f, sortingOrder = 20,
                role = "player", hp = 5, reachPx = 110f,
                anims = new[] { new Anim("Idle", "Idle/sprites", 6f, true, 0), new Anim("Run", "Run with Gun/sprites", 14f, true, 0), new Anim("Jump", "Jump with Gun/sprites", 10f, false, 0), new Anim("Attack", "Shoot/sprites", 12f, false, 0), new Anim("Dead", "Die/sprites", 6f, false, 0) },
                parameters = new[] { ("Speed", F), ("VelY", F), ("Grounded", B), ("Dead", B), ("Attack", T), ("Hurt", T) },
                transitions = new[] { Go("Idle", "Run", Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)), Go("Idle", "Jump", Not("Grounded")), Go("Run", "Jump", Not("Grounded")), Go("Jump", "Idle", Is("Grounded"), Lt("Speed", 0.1f)), Go("Jump", "Run", Is("Grounded"), Gt("Speed", 0.1f)), Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Is("Grounded")), Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Not("Grounded")), Done("Attack", "Idle"), Go("Any", "Dead", Is("Dead")), Go("Dead", "Idle", Not("Dead")) } },
            new CharDef {
                name = "Heroine", spriteRoot = "Gothicvania/Characters/Bridge Heroine/Heroine base/Sprites/", facesRight = true,
                canvasW = 128, canvasH = 64, bx0 = 54, by0 = 23, bx1 = 74, by1 = 64, colW = 0.6f, colH = 0.97f, sortingOrder = 20,
                role = "player", hp = 5, reachPx = 40f,
                anims = new[] { new Anim("Idle", "idle", 6f, true, 0), new Anim("Run", "run", 14f, true, 0), new Anim("Jump", "jump", 8f, false, 0), new Anim("Attack", "player-attack", 16f, false, 0) },
                parameters = new[] { ("Speed", F), ("VelY", F), ("Grounded", B), ("Dead", B), ("Attack", T), ("Hurt", T) },
                transitions = new[] { Go("Idle", "Run", Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)), Go("Idle", "Jump", Not("Grounded")), Go("Run", "Jump", Not("Grounded")), Go("Jump", "Idle", Is("Grounded"), Lt("Speed", 0.1f)), Go("Jump", "Run", Is("Grounded"), Gt("Speed", 0.1f)), Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Is("Grounded")), Go("Any", "Attack", new Cond("Attack", AnimatorConditionMode.If), Not("Grounded")), Done("Attack", "Idle") } },
            new CharDef {
                name = "AlienWalker", spriteRoot = "Warped/Characters/alien-walking-enemy/Sprites/", facesRight = false,
                canvasW = 48, canvasH = 48, bx0 = 4, by0 = 15, bx1 = 46, by1 = 45, colW = 0.8f, colH = 0.95f, sortingOrder = 10,
                role = "ground", hp = 2,
                anims = new[] { new Anim("Idle", "Idle", 6f, true, 0), new Anim("Walk", "walk", 10f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "AlienFlyer", spriteRoot = "Warped/Characters/alien-flying-enemy/", facesRight = true, originAtCenter = true,
                canvasW = 83, canvasH = 64, bx0 = 24, by0 = 1, bx1 = 78, by1 = 58, colW = 0.7f, colH = 0.7f, sortingOrder = 12,
                role = "flyer", hp = 2,
                anims = new[] { new Anim("Idle", "sprites", 8f, true, 0), new Anim("Fly", "sprites", 12f, true, 0) },
                parameters = new[] { ("Flying", B) },
                transitions = new[] { Go("Idle", "Fly", Is("Flying")), Go("Fly", "Idle", Not("Flying")) } },
            new CharDef {
                name = "Bipedal", spriteRoot = "Warped/Characters/bipedal-Unit/", facesRight = true,
                canvasW = 80, canvasH = 64, bx0 = 13, by0 = 9, bx1 = 62, by1 = 64, colW = 0.6f, colH = 0.97f, sortingOrder = 10,
                role = "heavy", hp = 4,
                anims = new[] { new Anim("Idle", "sprites", 6f, true, 1), new Anim("Walk", "sprites", 8f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Mech", spriteRoot = "Warped/Characters/mech-unit/", facesRight = true,
                canvasW = 96, canvasH = 80, bx0 = 20, by0 = 16, bx1 = 67, by1 = 80, colW = 0.6f, colH = 0.97f, sortingOrder = 10,
                role = "heavy", hp = 6,
                anims = new[] { new Anim("Idle", "sprites", 6f, true, 1), new Anim("Walk", "sprites", 8f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Lizard", spriteRoot = "Warped/Characters/Grotto-escape-2-lizzard/sprites/", facesRight = true,
                canvasW = 64, canvasH = 32, bx0 = 3, by0 = 20, bx1 = 26, by1 = 32, colW = 0.85f, colH = 0.95f, sortingOrder = 10,
                role = "fast", hp = 2,
                anims = new[] { new Anim("Idle", "idle", 6f, true, 0), new Anim("Walk", "walk", 10f, true, 0), new Anim("Run", "run", 14f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f), Not("Chasing")), Go("Idle", "Run", Gt("Speed", 0.1f), Is("Chasing")), Go("Walk", "Idle", Lt("Speed", 0.1f)), Go("Walk", "Run", Is("Chasing")), Go("Run", "Walk", Not("Chasing"), Gt("Speed", 0.1f)), Go("Run", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Snake", spriteRoot = "Warped/Characters/Grotto-escape-2-snake/sprites/", facesRight = true,
                canvasW = 20, canvasH = 20, bx0 = 2, by0 = 3, bx1 = 18, by1 = 20, colW = 0.85f, colH = 0.9f, sortingOrder = 10,
                role = "ground", hp = 1,
                anims = new[] { new Anim("Idle", "idle", 6f, true, 0), new Anim("Walk", "walk", 8f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Toad", spriteRoot = "Gothicvania/Characters/mutant-toad/Sprites/", facesRight = true,
                canvasW = 80, canvasH = 64, bx0 = 15, by0 = 28, bx1 = 63, by1 = 64, colW = 0.8f, colH = 0.95f, sortingOrder = 10,
                role = "leaper", hp = 3,
                anims = new[] { new Anim("Idle", "idle", 6f, true, 0), new Anim("Jump", "jump", 10f, false, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Jump", Not("Grounded")), Go("Jump", "Idle", Is("Grounded")) } },
            new CharDef {
                name = "Bird", spriteRoot = "Gothicvania/Characters/flying-bird/Sprites/", facesRight = true, originAtCenter = true,
                canvasW = 32, canvasH = 32, bx0 = 2, by0 = 5, bx1 = 27, by1 = 30, colW = 0.8f, colH = 0.7f, sortingOrder = 12,
                role = "flyer", hp = 1,
                anims = new[] { new Anim("Idle", "Colored", 8f, true, 0), new Anim("Fly", "Colored", 12f, true, 0) },
                parameters = new[] { ("Flying", B) },
                transitions = new[] { Go("Idle", "Fly", Is("Flying")), Go("Fly", "Idle", Not("Flying")) } },
            new CharDef {
                name = "EyeDemon", spriteRoot = "Gothicvania/Characters/flying-eye-demon/", facesRight = false, originAtCenter = true,
                canvasW = 48, canvasH = 48, bx0 = 11, by0 = 9, bx1 = 39, by1 = 39, colW = 0.7f, colH = 0.7f, sortingOrder = 12,
                role = "flyer", hp = 2,
                anims = new[] { new Anim("Idle", "Sprites", 8f, true, 0), new Anim("Fly", "Sprites", 12f, true, 0) },
                parameters = new[] { ("Flying", B) },
                transitions = new[] { Go("Idle", "Fly", Is("Flying")), Go("Fly", "Idle", Not("Flying")) } },
            new CharDef {
                name = "FireSkull", spriteRoot = "Gothicvania/Characters/Fire-Skull-Files/Sprites/", facesRight = false, originAtCenter = true,
                canvasW = 54, canvasH = 70, bx0 = 7, by0 = 11, bx1 = 48, by1 = 67, colW = 0.6f, colH = 0.6f, sortingOrder = 12,
                role = "flyer", hp = 2,
                anims = new[] { new Anim("Idle", "NoFire", 8f, true, 0), new Anim("Fly", "Fire", 12f, true, 0) },
                parameters = new[] { ("Flying", B) },
                transitions = new[] { Go("Idle", "Fly", Is("Flying")), Go("Fly", "Idle", Not("Flying")) } },
            new CharDef {
                name = "Wolf", spriteRoot = "Gothicvania/Characters/wolf-runing-cycle/", facesRight = true,
                canvasW = 56, canvasH = 32, bx0 = 7, by0 = 13, bx1 = 49, by1 = 31, colW = 0.9f, colH = 0.95f, sortingOrder = 10,
                role = "fast", hp = 2,
                anims = new[] { new Anim("Idle", "Sprites", 6f, true, 1), new Anim("Walk", "Sprites", 12f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Meerman", spriteRoot = "Gothicvania/Characters/meerman/", facesRight = true,
                canvasW = 27, canvasH = 32, bx0 = 4, by0 = 3, bx1 = 23, by1 = 32, colW = 0.7f, colH = 0.95f, sortingOrder = 10,
                role = "ground", hp = 2,
                anims = new[] { new Anim("Idle", "Sprites", 4f, true, 1), new Anim("Walk", "Sprites", 5f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Death", spriteRoot = "Gothicvania/Characters/death/Sprites/", facesRight = false,
                canvasW = 32, canvasH = 48, bx0 = 3, by0 = 18, bx1 = 27, by1 = 48, colW = 0.5f, colH = 0.97f, sortingOrder = 10,
                role = "heavy", hp = 4,
                anims = new[] { new Anim("Idle", "walk", 6f, true, 1), new Anim("Walk", "walk", 8f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
            new CharDef {
                name = "Nightmare", spriteRoot = "Gothicvania/Characters/Nightmare-Files/Sprites/", facesRight = false,
                canvasW = 160, canvasH = 96, bx0 = 30, by0 = 7, bx1 = 130, by1 = 96, colW = 0.6f, colH = 0.95f, sortingOrder = 10,
                role = "fast", hp = 3,
                anims = new[] { new Anim("Idle", "Idle", 6f, true, 0), new Anim("Walk", "Run", 10f, true, 0) },
                parameters = GroundParams(),
                transitions = new[] { Go("Idle", "Walk", Gt("Speed", 0.1f)), Go("Walk", "Idle", Lt("Speed", 0.1f)) } },
        };
    }
}
#endif
