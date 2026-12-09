# Sendero del Pudú

Prototipo de **plataformero 2D** desarrollado en **Unity 6 (6000.6.12f1)** con C# para la
**Actividad Sumativa – Semana 7** del módulo **ISI501 – Taller de Desarrollo de Juegos** (AIEP).

Un pequeño pudú se separó de su manada al caer la tarde y debe recorrer un sendero del bosque
nativo del sur de Chile desde el claro inicial (**Punto A**) hasta su refugio (**Punto B**),
esquivando zarzamoras, quebradas y enemigos, y encendiendo fogatas que sirven de puntos de control.

![Vista general del nivel](Docs/vista_general_anotada.png)

## Controles

| Acción | Teclado | Gamepad |
|---|---|---|
| Mover | `A` / `D` o `←` / `→` | Stick izquierdo / cruceta |
| Saltar (mantener = más alto) | `Espacio`, `W` o `↑` | Botón Sur (A / ✕) |
| Pausa | `Esc` | — |
| Reaparecer en Game Over | `Enter` o `R` | — |

## Cómo abrirlo

1. En **Unity Hub** → *Add* → *Add project from disk* → seleccionar esta carpeta.
2. Abrir con la versión **6000.6.12f1**.
3. Abrir `Assets/Scenes/MainMenu.unity` y presionar **Play** (o `Level1_Bosque.unity` para ir directo al nivel).

## Cumplimiento de la pauta de evaluación

| Indicador | Implementación | Dónde |
|---|---|---|
| Movimientos | Caminar con aceleración, salto variable, *coyote time*, *jump buffer*, GroundCheck y giro del sprite | `Scripts/Player/PlayerController.cs` |
| Escenario | Tilemap propio de bosque húmedo valdiviano (pasto musgoso y tierra oscura) + fondo panorámico con parallax (atardecer, sol único, volcán austral, cordillera y bosque nativo) | `Scenes/Level1_Bosque`, `Scripts/Level/ParallaxLayer.cs` |
| Diseño de niveles | Nivel A → B de ~200 tiles con relieve orgánico en 3 zonas, ruta alta en el dosel con pasarelas de madera nativa, ruta baja, arcos de maqui y plataforma móvil sobre la quebrada | `Editor/LevelLayout.cs` |
| Colisiones | `TilemapCollider2D` + `CompositeCollider2D`, puentes de un solo sentido (`PlatformEffector2D`), `CapsuleCollider2D` con material sin fricción, Triggers | Prefab `Pudu`, Tilemaps `Suelo` / `Plataformas` |
| Cámara inteligente | Cinemachine 3: `CinemachinePositionComposer` (damping, zona muerta, *lookahead*) + `CinemachineConfiner2D` | `CM Camara Inteligente` |
| Interfaz gráfica | HUD en esquinas (corazones, frutos), avisos breves, paneles de Game Over, Victoria y Pausa, menú principal | `Scripts/Managers/UIManager.cs`, `MainMenu.cs` |
| Sistema de salud | 3 corazones, invulnerabilidad con parpadeo, retroceso; salud 0 → Game Over | `Scripts/Player/PlayerHealth.cs` |
| Reaparición | Tras la muerte vuelve al último checkpoint con salud completa y la cámara reubicada | `PlayerHealth.Respawn()` |
| Elementos visuales | Pudú, zorro travieso y puercoespín animados, zarzamoras, árboles orgánicos (coigües, araucarias, cipreses), arbustos, fogatas con luz 2D, pasarelas rústicas y refugio con manada | `Art/` |
| Checkpoints | 2 fogatas (Fogata del Sendero y Tótem del Puente) que se encienden con luz cálida 2D y guardan la reaparición | `Scripts/Level/Checkpoint.cs`, `CheckpointManager.cs` |
| Elementos auditivos | Música ambiental en bucle + 10 efectos (salto, daño, checkpoint, fruto, pisotón, caída, Game Over, reaparición, victoria, clic) | `Scripts/Managers/AudioManager.cs`, `Audio/` |

## Estructura del proyecto

```text
Assets/
├── Art/          Sprites propios (Pudu, Props, Backgrounds), Kenney (CC0), Tiles, Palettes, Physics
├── Audio/        Music (bucle propio) y SFX (Kenney CC0)
├── Editor/       SenderoBuilder (construye escenas y prefabs), LevelLayout (diseño del nivel), capturas
├── Prefabs/      Pudu, Enemigo_Patrulla, Enemigo_Guardian, Checkpoint_Fogata, Fruto_Maqui, Plataforma_Movil, Meta_Refugio
├── Scenes/       MainMenu, Level1_Bosque
├── Scripts/      Player, Enemies, Level, Managers
└── Tests/        Pruebas automáticas en Play Mode (17 pruebas)
```

## Herramientas de editor

Menú **Tools → Sendero del Pudú**:

- **2. Construir todo**: vuelve a generar tiles, prefabs, el nivel, el menú y la configuración de Build a partir de `LevelLayout.cs`.
- **3. Capturas del nivel**: exporta imágenes del nivel a `../_capturas`.

Las escenas generadas se pueden seguir editando a mano (Tile Palette `Art/Palettes/Paleta_Bosque`).

## Pruebas automáticas

`Window → General → Test Runner → PlayMode → Run All`. Las 17 pruebas verifican en el nivel real
el movimiento, las colisiones, la cámara, el HUD, la salud y el Game Over, la reaparición, los checkpoints,
los obstáculos, los enemigos, la plataforma móvil, la meta, el audio y el menú.

## Créditos y licencias

- **Programación, diseño de nivel, sprites propios (pudú, zorro travieso, puercoespín, zarzamora, fogata, maqui, terreno húmedo valdiviano, pasarelas de madera, árboles/arbustos orgánicos y fondos panorámicos) y música ambiental**: creación propia para esta actividad.
- **Kenney** (www.kenney.nl) – licencia **CC0 1.0** (dominio público):
  - *Pixel Platformer* y *Pixel Platformer Farm Expansion*: agua, corazones, cercas, letreros, cabaña del refugio y acentos de sotobosque.
  - *Digital Audio*, *Impact Sounds* y *Music Jingles*: efectos de sonido.
- Fuente **Liberation Sans** (TextMeshPro), licencia SIL OFL.
