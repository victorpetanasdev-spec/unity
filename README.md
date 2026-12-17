# Ecos del Crepúsculo

Juego de plataformas y acción 2D hecho en Unity 6.3 con los packs de pixel art del proyecto.

El Crepúsculo se ha tragado siete mundos. Elige a un guardián, cruza cada mundo, enciende sus faros, reúne gemas y
reliquias escondidas y derrota al Guardián del Crepúsculo en el Corazón de Lava. Al completar algunos mundos
despiertas **ecos**, habilidades nuevas (doble salto y dash) que abren caminos y reliquias de mundos anteriores.

## Abrir y jugar

1. En esta página de GitHub pulsa **Code** y **Download ZIP**, y descomprime el zip.
2. En Unity Hub, con el editor **6000.3**, elige **Add project from disk** y selecciona la carpeta que contiene
   `Assets`, `Packages` y `ProjectSettings`.
3. Abre la escena **`Assets/Scenes/Game.unity`** y pulsa **Play**.

`Game.unity` es la primera escena de la lista de escenas del build, así que también es la que arranca en un build.

## Controles

| Acción | Teclado y ratón | Mando |
| --- | --- | --- |
| Moverse | A / D o flechas | Stick izquierdo |
| Saltar (mantén para saltar más alto) | Espacio | A |
| Doble salto (tras el mundo 1) | Espacio en el aire | A en el aire |
| Atacar | C, J o clic izquierdo | X |
| Dash (tras el mundo 3) | Shift, K, X o clic derecho | RB o B |
| Pausa | Esc o P | Start |
| Menús | Flechas / WASD, Enter o Espacio, Esc para volver | Cruceta o stick, A, B |

## Contenido

- **4 héroes** con estilos distintos: Aldric (espada amplia), Lyra (rápida), Vex (revólver) y Nova (rifle pesado).
- **7 mundos**: Prado del Alba, Bosque Embrujado, Costa Olvidada, Ciudad Nocturna, Mundo Remoto, Distrito Neón y
  Corazón de Lava, con jefe final.
- Faros como puntos de control (curan al encenderse), muelles, pinchos, corazones, 3 reliquias por mundo y un
  rango final (C, B, A o S) según gemas, reliquias y caídas.
- Música y efectos de sonido generados por código, distintos en cada mundo.
- Progreso guardado automáticamente (mundos, reliquias y récords). Se puede borrar desde **Opciones**.

## Cómo está hecho

Todo el juego vive en una sola escena y se construye por código:

| Archivo | Qué hace |
| --- | --- |
| `Assets/Scripts/Game/GameBootstrap.cs` | Arranca los sistemas desde `Game.unity`. |
| `Assets/Scripts/Game/GameFlow.cs` | Flujo: título, héroe, mapa, nivel, resultados y final. |
| `Assets/Scripts/Game/GameUI.cs` | Menús y HUD. |
| `Assets/Scripts/Game/LevelRuntime.cs` | Construye cada nivel a partir de sus trozos y lleva la partida. |
| `Assets/Scripts/Game/LevelData.cs` | Los niveles en texto. Se genera con `Tools/levels.py`. |
| `Assets/Scripts/Game/GameAudio.cs` | Sintetizador de efectos y música. |
| `Assets/Resources/GameDatabase.asset` | Héroes, enemigos, tiles, fondos y efectos. Se genera con `Tools/gen_game_assets.py`. |
| `Assets/Scripts/Gameplay/PlayerController2D.cs` | Control del jugador, ahora con doble salto y dash. |

### Editar niveles

Los niveles están en `Tools/levels.py` como mapas de texto (`#` suelo, `o` gema, `^` pinchos, `S` muelle,
`C` faro, `R` reliquia, `e` / `f` enemigos, `G` portal...). Tras cambiarlos ejecuta:

```bash
python3 Tools/levels.py --all
```

El script simula la física del jugador para comprobar que el portal y las 3 reliquias de cada mundo se pueden
alcanzar con las habilidades disponibles en ese momento, y regenera `LevelData.cs`.

Las escenas anteriores (`MyGame`, `NatureDay`, `Cyberpunk`...) siguen en el proyecto y en la lista del build.
