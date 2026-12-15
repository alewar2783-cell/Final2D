# Animaciones y efectos (etapa 5) — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** que cada acción se vea (caminar, 6 habilidades por héroe, golpe recibido, muerte), con efectos, zoom y paralaje, y que el arte definitivo entre sin tocar código.

**Arquitectura:** los clips nuevos los genera un script de editor a partir de poses (grados sobre la pose de reposo) y los agrega a los controllers que ya existen. `CombatantView` sabe caminar, recibir daño y morir según los nombres de estado de `CombatantData`. Los efectos son por código, con casillas para los PNG definitivos.

**Tecnología:** Unity 6000.3.14f1, 2D Animation, `AnimationUtility`, uGUI, Test Framework (EditMode).

**Diseño:** `docs/superpowers/specs/2026-12-12-juego-por-turnos-design.md`, «Animación y sensación de impacto».

## Restricciones globales

- Solo `GameManager` cambia `Time.timeScale`.
- `[SerializeField] private` con `[Header]`/`[Tooltip]`; comentarios en español.
- `.unity`, `.prefab`, `.anim` y `.controller` solo por el MCP de Unity. Cada asset con su `.meta`.
- Commit solo si el usuario lo pide (los pasos «Commit» quedan pendientes hasta entonces).
- **El impacto de todo clip nuevo de habilidad o ataque va en el segundo 0,35** (ahí `CombatFeedback` congela al atacante) y el clip dura como máximo 0,9 s.
- Reposo y caminar se repiten; el resto no (`loopTime = false`).
- El generador **no pisa** un clip que ya existe: los retoques a mano se conservan.

## Foco de revisión

- Personaje o estado sin clip: se comporta como hoy, sin errores ni avisos.
- Héroe caído que la fogata o «Reintentar» levanta: vuelve a la pose de reposo, no queda acostado.
- El que actúa muere por veneno al empezar su turno: se ve la muerte y sigue la pelea.
- Pausar en mitad de un ataque: clip, zoom y efecto se congelan y siguen al volver.
- Cambiar el tamaño de ventana o pantalla completa durante el zoom: barras y clics quedan sobre los personajes.

---

## Huesos disponibles

| Personaje | Animator que anima | Rutas |
|---|---|---|
| Arpón (`Jugador2`, controller `Jugador2 1`) | raíz | `Torso_1`, `Torso_1/Cabeza_1`, `Torso_1/Brazo_Der`, `Torso_1/Brazo_Der/Arma1`, `Torso_1/Brazo_Izq`, `Torso_1/Pierna_Der`, `Torso_1/Pierna_Izq` |
| Mangual (`Jugasdor1.psb`, controller `Torso_1`) | hijo `Torso_1` | `""`, `Cabeza_1`, `Brazo_Der`, `Brazo_Der/Arma1`, `Brazo_Der/Arma1/Arma2`, `Brazo_Izq`, `Pierna_Der`, `Pierna_Izq` |
| Demonio (prefab, controller `EnemigoDJ_psb`) | raíz | `Torso_1`, `Torso_1/Cabeza_1`, `Torso_1/Brazo_Der`, `Torso_1/Brazo_Izq`, `Torso_1/Piernas_1`, `Torso_1/Ala_Der`, `Torso_1/Ala_Izq` |
| Enemigo del bosque (placeholder sin huesos) | raíz (nuevo) | `Cuerpo`, `Cabeza`, `Ojos` |

---

### Tarea 1: estados de caminar, daño y muerte

**Archivos:**
- Modificar: `Assets/_Project/Scripts/Combat/Data/CombatantData.cs`, `Combat/CombatantView.cs`, `Combat/CombatController.cs`, `Combat/CombatFeedback.cs`, `Level/LevelController.cs`
- Test: `Assets/_Project/Tests/EditMode/CombatantViewTests.cs`

**Interfaces — produce:**
- `CombatantData.walkState`, `hurtState`, `deathState` (`string`).
- `CombatantView.SetWalking(bool walking)`, `bool HasWalk { get; }`, `PlayHurt()`; `SetDown(bool)` reproduce `deathState` si existe.

- [ ] **Paso 1: tests** (con un `AnimatorController` creado en el test, en una carpeta temporal de `Assets` que se borra al terminar)
  - `CaidoConClipDeMuerte_ReproduceMuerteYNoSeApaga`: tras `SetDown(true)`, animator habilitado y en `deathState`.
  - `Levantado_VuelveAlReposo`: `SetDown(true)`, `SetDown(false)` → estado `idleState`.
  - `CaidoSinClipDeMuerte_QuedaGrisYQuieto`: animator deshabilitado y color atenuado (lo de hoy).
  - `Caminar_NoReiniciaElClipEnCadaCuadro`: dos `SetWalking(true)` seguidos conservan el `normalizedTime`.
  - `DanioSinEstado_NoCambiaNada`: `PlayHurt()` con `hurtState` vacío no toca el animator.
- [ ] **Paso 2:** correr los tests EditMode. Esperado: no compilan (faltan los miembros).
- [ ] **Paso 3:** implementar.
  - `SetDown(true)` con muerte: reproduce el clip, deja el animator habilitado y no atenúa; `PlayIdle`/`PlayHurt` no hacen nada mientras esté caído.
  - `CombatFeedback.Play`: `PlayHurt()` en cada objetivo con `Damage > 0`, y `PlayIdle()` en los que sigan vivos al terminar. `ShowPoison` también llama `PlayHurt()`.
  - `CombatController.Run`: la espera final pasa de 0,8 a 1,3 s para que se vea la muerte del jefe antes de la pantalla de victoria.
  - `LevelController.Walk`: `SetWalking(moved != 0f)`; el balanceo provisorio solo si `!HasWalk`. Al empezar una pelea, `SetWalking(false)`.
- [ ] **Paso 4:** correr los tests. Esperado: todos pasan (74 anteriores + 5).
- [ ] **Paso 5: Commit** «Estados de caminar, daño y muerte».

### Tarea 2: generador de clips y caminar, daño y muerte

**Archivos:**
- Crear: `Assets/_Project/Scripts/Editor/FinalDiseno2D.Editor.asmdef`, `Editor/PoseClip.cs`, `Editor/PoseClipBuilder.cs`, `Editor/CharacterPoses.cs`
- Modificar: `Tests/EditMode/FinalDiseno2D.Tests.asmdef` (referencia al asmdef de editor)
- Test: `Tests/EditMode/PoseClipBuilderTests.cs`
- Generados: `Assets/_Project/Animaciones/Generadas/*.anim`

**Interfaces — produce:**
- `PoseClip { string name; float length; bool loop; PoseKey[] keys; }`, `PoseKey { string bone; float time; float angle; Vector2 offset; }` (`angle` y `offset` se suman a la pose de reposo).
- `AnimationClip PoseClipBuilder.Build(Transform animatorRoot, PoseClip pose)`.
- Menú `Herramientas/Animaciones/Generar faltantes`: crea los clips que no existan, los agrega como estado (con el mismo nombre) al controller y completa los campos de la tarea 1.

- [ ] **Paso 1: tests**
  - `LaPoseSeSumaAlReposo`: hueso en 30°, clave `angle = 20` → la curva vale 50°.
  - `HuesoInexistente_Falla`: lanza `ArgumentException` con el nombre del hueso.
  - `LosQueNoRepiten_TienenLoopApagado`.
- [ ] **Paso 2:** correr. Esperado: no compilan.
- [ ] **Paso 3:** implementar. Ángulos con interpolación suave; la primera y la última clave de un clip que repite son iguales.
- [ ] **Paso 4:** correr. Esperado: pasan.
- [ ] **Paso 5: definir y generar** en `CharacterPoses.cs`:

| Estado | Duración | Movimiento |
|---|---|---|
| `Arpon_Caminar`, `Mangual_Caminar` | 0,6 s, repite | piernas en oposición ±20°, brazos ±10°, torso sube 2 veces |
| `Arpon_Danio`, `Mangual_Danio`, `Demonio_Danio` | 0,4 s | torso hacia atrás 12°, cabeza 8°, vuelve |
| `Arpon_Muerte`, `Mangual_Muerte` | 0,8 s | rodillas ceden y el esqueleto cae hacia atrás hasta unos 80°, queda |
| `Demonio_Muerte` | 1,2 s | alas se pliegan, cabeza cae, torso baja |

  El enemigo del bosque: agregar un `Animator` al prefab y un controller nuevo con `Bosque_Reposo` (1,5 s, respira), `Bosque_Zarpazo` (0,8 s), `Bosque_Danio` (0,4 s) y `Bosque_Muerte` (0,8 s).

- [ ] **Paso 6: revisar en Unity.** Capturar cada clip en su cuadro más exigente. Esperado: sin partes despegadas, sin huecos en hombros ni cadera, pies cerca del suelo. Ajustar poses; si el defecto es de pesos o huesos, anotarlo para corregirlo a mano.
- [ ] **Paso 7: Commit** «Caminar, daño y muerte».

### Tarea 3: las 6 habilidades de cada héroe y el segundo ataque del jefe

**Archivos:**
- Modificar: `Editor/CharacterPoses.cs`, `Data/Abilities/*.asset` (`animationState`)
- Test: `Tests/EditMode/AnimationDataTests.cs`

- [ ] **Paso 1: tests** sobre los assets reales:
  - `CadaHabilidadTieneSuEstadoEnElController`: para los 4 `CombatantData`, todo `animationState` e `idle/walk/hurt/deathState` (este último par según corresponda; caminar solo héroes) existe en un controller de su rig.
  - `LasHabilidadesDeUnPersonajeNoRepitenClip`.
  - `LosAtaquesGeneradosDuranMenosDe09s` (los tres clips que ya existían quedan como están).
- [ ] **Paso 2:** correr. Esperado: fallan (hoy las 6 usan el mismo clip).
- [ ] **Paso 3:** generar. Estocada, Golpe y Garra conservan sus clips actuales (duran hasta 1,35 s y se cortan al volver al reposo, como hoy).

| Habilidad | Estado | Lectura en pantalla (impacto a 0,35 s) |
|---|---|---|
| Lanzar arpón | `Arpon_Lanzar` | brazo atrás, latigazo hacia adelante |
| Frasco venenoso | `Arpon_Veneno` | mano libre lanza por abajo |
| Vendaje | `Arpon_Vendaje` | se inclina, las dos manos juntas |
| Frasco explosivo | `Arpon_Explosivo` | arco amplio por arriba, se cubre |
| Marcar presa | `Arpon_Marcar` | apunta con el arma extendida |
| Torbellino | `Mangual_Torbellino` | cadena gira dos vueltas |
| Aplastar | `Mangual_Aplastar` | sube sobre la cabeza y baja al suelo |
| Grito de guerra | `Mangual_Grito` | pecho afuera, brazos abiertos |
| Guardia | `Mangual_Guardia` | arma cruzada, se agacha |
| Segundo aliento | `Mangual_Aliento` | cabeza baja y se endereza |
| Barrido de alas (jefe) | `Demonio_Barrido` | alas atrás y barrido hacia adelante |

- [ ] **Paso 4:** correr los tests. Esperado: pasan.
- [ ] **Paso 5:** en Play, usar las 12 habilidades y los ataques enemigos. Esperado: cada una se distingue y ninguna se deforma. Las piezas que falten (mano abierta, frasco) quedan anotadas para el compañero.
- [ ] **Paso 6: Commit** «Animaciones de las habilidades».

### Tarea 4: efectos, zoom e iconos

**Archivos:**
- Crear: `Combat/BattleEffect.cs`
- Modificar: `Combat/Data/AbilityData.cs`, `Combat/CombatFeedback.cs`, `Combat/CombatHUD.cs`
- Test: `Tests/EditMode/BattleEffectTests.cs`, `CombatHUDPausedTests.cs`

**Interfaces — produce:**
- `AbilityData.effectSprite` (`Sprite`), `effectColor` (`Color`).
- `static BattleEffect BattleEffect.Spawn(Vector3 position, Sprite sprite, Color color, int sortingOrder)`: aparece, crece, se desvanece y se destruye en 0,4 s; con `sprite == null` usa una forma provisoria.
- `CombatFeedback.Play(..., AbilityData ability, CombatHUD hud)` reemplaza al parámetro `string animationState`.

- [ ] **Paso 1: tests**
  - `SinSprite_UsaElProvisorio` y `ConSprite_UsaEseSprite`.
  - `LasBarrasSeReubicanSiCambiaElZoom`: `ScreenKey` distinto al cambiar `fieldOfView`.
  - `HabilidadConIcono_LoMuestraElBoton` y `SinIcono_SoloTexto`.
- [ ] **Paso 2:** correr. Esperado: fallan.
- [ ] **Paso 3:** implementar.
  - Zoom: `fieldOfView` baja al 92 % junto con el avance y vuelve al terminar (`[SerializeField] _zoom = 0.92f`).
  - Efecto sobre cada objetivo en el momento del impacto; no en los fallos.
  - `CombatHUD.ShowTurn` toma el icono de `_views[índice].Data.abilities[i].icon`; el `Image` del icono se crea por código dentro del botón.
  - Completar `effectColor` en los 15 assets (rojo daño, verde veneno y cura, naranja explosión, amarillo mejora, celeste guardia y aturdir).
- [ ] **Paso 4:** correr. Esperado: pasan.
- [ ] **Paso 5:** en Play, pausar en mitad de un ataque y alternar pantalla completa durante otro. Esperado: se congela y sigue; barras sobre los personajes.
- [ ] **Paso 6: Commit** «Efectos, zoom e iconos».

### Tarea 5: paralaje

**Archivos:**
- Crear: `Level/ParallaxLayer.cs`
- Modificar: `Assets/Scenes/SampleScene.unity` (agrupar `Escenario` en capas)
- Test: `Tests/EditMode/ParallaxLayerTests.cs`

**Interfaces — produce:** `static float ParallaxLayer.OffsetX(float cameraDelta, float factor)` = `cameraDelta * (1 - factor)`; el componente tiene `_cameraRig` y `_factor` (0–1), toma las posiciones iniciales en `Awake` y mueve en `LateUpdate`.

- [ ] **Paso 1: tests** `FactorUno_NoSeMueve`, `FactorCero_AcompaniaALaCamara`, `AMitad_SeMueveLaMitad`.
- [ ] **Paso 2:** correr. Esperado: no compilan.
- [ ] **Paso 3:** implementar y armar en la escena: `Background` 0,3 · `Fondo` 0,6 · `Capa 18` y `Suelo` 1.
- [ ] **Paso 4:** correr. Esperado: pasan.
- [ ] **Paso 5:** en Play, recorrer de 0 a 140 y volver, y continuar una partida guardada en la mitad. Esperado: sin huecos ni cortes en las capas.
- [ ] **Paso 6: Commit** «Paralaje».

### Tarea 6: verificación completa

- [ ] Suite EditMode completa. Esperado: 0 fallos.
- [ ] Partida de principio a fin, más una derrota con «Reintentar». Esperado: consola sin errores ni avisos nuevos.
- [ ] Restaurar `runInBackground` y cualquier ajuste temporal, y borrar la partida de prueba.
- [ ] Actualizar `docs/LISTA_ASSETS.md`: dónde se coloca cada PNG (tabla de abajo).

---

## Cuando llegue el arte (fuera de este plan, sin código)

| Arte | Dónde se coloca |
|---|---|
| Iconos de habilidad | `AbilityData.icon` |
| Efectos | `AbilityData.effectSprite` |
| Enemigo del Bosque Profundo (`.psb`) | rig a mano en el Editor y nuevo `prefab` en `EnemigoBosque.asset`; sus poses hay que rehacerlas para sus huesos |
| Capas nuevas de los héroes | mismo lienzo y nombres; revisar pesos y los clips |
| Fondos y objetos | reemplazar sprites en la escena |
| Interfaz | reemplazar sprites en `UI_Canvas` |

**Queda fuera:** riggear arte que todavía no existe, sonido y música.
