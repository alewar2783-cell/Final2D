# Caminar, zonas y antorcha (etapa 3) — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** recorrer el nivel de punta a punta: Bosque, Bosque Profundo y Cripta, con peleas, cofre, altar, fogata, antorcha y jefe.

**Arquitectura:** el recorrido (posición, puntos resueltos, antorcha, zona) es una clase pura con tests. `LevelController` mueve al grupo y la cámara y, al llegar a una pelea, le pide a `CombatController` que la resuelva. Los héroes son los mismos `Combatant` durante todo el nivel.

**Tecnología:** Unity 6000.3.14f1, uGUI + TextMeshPro, Input System 1.19, Test Framework (EditMode).

**Diseño:** `docs/superpowers/specs/2026-12-12-juego-por-turnos-design.md`

## Restricciones globales

- Solo `GameManager` cambia `Time.timeScale`. Input System nuevo. Sin `OnMouseDown`.
- `[SerializeField] private` con `[Header]`/`[Tooltip]`; comentarios en español.
- Escena y prefabs solo por el MCP de Unity, con llamadas cortas.
- Al probar en Play: restaurar `PlayerSettings.runInBackground = false` al terminar, y si el juego queda pausado revisar "Error Pause".
- Commit solo si el usuario lo pide; cada asset va con su `.meta`.
- Fuera de esta etapa: guardado y "Reintentar" desde la zona (etapa 4); arte y animaciones definitivas (etapa 5). "Reintentar" sigue siendo Nueva Partida.

## Lo que hay que cambiar de la etapa 2

- `CombatController` arranca solo al entrar en `Playing`: pasa a ejecutarse cuando se lo piden.
- `CameraShake` guarda la posición inicial de la cámara y la restauraría al temblar: la cámara va dentro de un objeto `CameraRig`, que es el que avanza.
- `CombatFeedback` deja el fondo oscuro fijo en el mundo: tiene que seguir a la cámara.
- El HUD admite 3 combatientes: pasa a 4 (2 héroes y 2 enemigos).

## Valores

Posiciones en unidades de mundo sobre el eje X de la cámara. Velocidad de caminata: 6 por segundo.

| Zona | Tramo | Puntos (posición) | Fondo provisorio |
|---|---|---|---|
| Bosque | 0 a 40 | cofre (25) | escenario actual teñido de verde |
| Bosque Profundo | 40 a 100 | pelea de 1 (55), altar (70), pelea de 2 (85) | teñido de verde azulado oscuro |
| Cripta | 100 a 140 | fogata (112), jefe (130) | sin teñir |

- El grupo se mueve entre 0 y 140. Las peleas frenan el avance y empiezan solas; los objetos son opcionales y se usan con E o clic a menos de 3 unidades.
- **Antorcha:** empieza en 100 y baja 0,5 por unidad de terreno nuevo. Daño enemigo: ×1,15 con menos de 50; ×1,30 con menos de 25. Cofre +25 (máximo 100); fogata la deja en 100.
- **Cofre:** cura 25% de la vida máxima a los héroes vivos.
- **Altar:** 70% de las veces +20% de daño de los héroes hasta salir de la zona; 30%, ambos pierden 20% de su vida máxima sin bajar de 1.
- **Fogata:** revive, cura todo y recarga la antorcha.
- Cada objeto se usa una sola vez. Lo resuelto no se repite al volver.
- Entre peleas se conservan vida y caídos; se borran veneno, aturdimiento, marca, mejora, guardia y esperas.
- **Enemigo común** (provisorio, silueta de color): vida 45, velocidad 5, precisión 80, crítico 5, daño 5-9, protección 0; habilidad "Zarpazo", un héroe, ×1,0.

## Foco de revisión

- Ir y volver sobre el mismo tramo: la antorcha no sigue bajando y no se repiten peleas ni objetos.
- Pausa o menú mientras se camina o al disparar una pelea: nada avanza.
- Un héroe caído: no camina en escena, no recibe turnos ni cofre; vuelve en la fogata.
- E o clic repetido sobre un objeto: se usa una vez.
- Nueva Partida desde cualquier punto: antorcha, objetos, posición y héroes vuelven al inicio.

---

### Tarea 1: Recorrido

**Archivos:**
- Crear: `Assets/_Project/Scripts/Level/LevelPoint.cs`, `LevelProgress.cs`
- Test: `Assets/_Project/Tests/EditMode/LevelProgressTests.cs`

**Produce:**
- `enum PointKind { Fight, Chest, Altar, Bonfire, Boss }`
- `[Serializable] class LevelPoint { string id; PointKind kind; float x; CombatantData[] enemies; }`
- `class LevelProgress(IReadOnlyList<LevelPoint> points, float length, float[] zoneStarts)` con `float Position`, `float Furthest`, `float Torch`, `int Zone`, `LevelPoint Move(float delta)` (devuelve la pelea que frena el paso, o `null`), `LevelPoint Usable(float range)`, `void Resolve(LevelPoint p)`, `float EnemyDamageMultiplier`, `void AddTorch(float amount)`

- [ ] **Paso 1:** tests: `NoPasaDelInicioNiDelFinal`; `LaPeleaFrenaEnSuPunto` (mover 60 desde 0 con pelea en 55 deja `Position == 55`); `ResueltaYaNoFrena`; `LaAntorchaSoloBajaEnTerrenoNuevo` (avanzar 20 → 90; volver 20 y avanzar 20 → 90); `MultiplicadorPorAntorcha` (60 → 1; 49 → 1,15; 24 → 1,30); `ZonaSegunPosicion` (39 → 0, 40 → 1, 100 → 2); `UsableSoloCercaYSinResolver`.
- [ ] **Paso 2:** correr los EditMode. Esperado: no compila.
- [ ] **Paso 3:** implementar.
- [ ] **Paso 4:** correr. Esperado: pasan.

### Tarea 2: Grupo, objetos y antorcha en la pelea

**Archivos:**
- Modificar: `Combat/Model/Combat.cs`, `CombatActions.cs`, `Combatant.cs`
- Crear: `Assets/_Project/Scripts/Level/PartyEffects.cs`
- Test: `Assets/_Project/Tests/EditMode/PartyEffectsTests.cs`

**Produce:**
- `Combat(heroes, enemies, random, float enemyDamageMultiplier = 1f)`
- `void Combatant.EndBattle()`, `void Combatant.Restore()` (revive y cura todo), `int Combatant.DamageBonusPercent`
- `static void PartyEffects.Chest(IEnumerable<Combatant>)`, `static bool PartyEffects.Altar(IEnumerable<Combatant>, float roll)` (`true` si bendice: `roll < 0.7`), `static void PartyEffects.Bonfire(IEnumerable<Combatant>)`, `static void PartyEffects.LeaveZone(IEnumerable<Combatant>)`

- [ ] **Paso 1:** tests: cofre cura 25% y no revive; altar con `0.1` sube el daño 20% (8 → 10) y `LeaveZone` lo quita; altar con `0.9` resta 20% sin bajar de 1; fogata revive y llena; `EndBattle` borra estados y esperas pero no la vida; antorcha baja: daño enemigo 8 → 10 con `1.30f`, daño del héroe sin cambios.
- [ ] **Paso 2:** correr. Esperado: fallan.
- [ ] **Paso 3:** implementar.
- [ ] **Paso 4:** correr. Esperado: todo pasa.

### Tarea 3: Caminar y pelear a pedido

**Archivos:**
- Crear: `Assets/_Project/Scripts/Level/LevelController.cs`
- Modificar: `Combat/CombatController.cs`, `CombatFeedback.cs`, `CombatHUD.cs`; `SampleScene.unity` (por MCP: `CameraRig`, objeto `Nivel`)
- Test: `Assets/_Project/Tests/EditMode/LevelInputTests.cs`

**Consume:** `LevelProgress`, `PartyEffects`.

**Produce:**
- `IEnumerator CombatController.Fight(IReadOnlyList<Combatant> heroes, IReadOnlyList<CombatantView> heroViews, IReadOnlyList<CombatantView> enemyViews, float enemyDamageMultiplier)` y `CombatOutcome CombatController.LastOutcome`. Ya no cambia el estado del juego.
- `static bool LevelController.CanWalk(GameManager.GameState state, bool fighting)`

- [ ] **Paso 1:** tests de `CanWalk`: verdadero solo en `Playing` sin pelea. Correr: fallan.
- [ ] **Paso 2:** implementar. `LevelController` crea los dos héroes una vez, lee A/D y flechas, mueve `CameraRig` y la `Position` de los héroes con un balanceo provisorio, y al recibir una pelea instancia los enemigos, llama a `Fight`, marca el punto resuelto y pasa a `Victory` (jefe) o `GameOver` (derrota).
- [ ] **Paso 3:** `CombatHUD` con 4 barras y 4 zonas de clic; habilidades y turno ocultos fuera de la pelea.
- [ ] **Paso 4:** correr tests; en Play, caminar ida y vuelta. Esperado: la cámara sigue al grupo, el HUD no se mueve y no hay errores.

### Tarea 4: Escenario, objetos e interfaz de recorrido

**Archivos:**
- Crear: `Assets/_Project/Scripts/Level/ExplorationHUD.cs`
- Modificar: `SampleScene.unity` (por MCP)

**Produce:** `ExplorationHUD : MonoBehaviour` con `void Show(LevelProgress progress, LevelPoint usable)`, `void Announce(string text)`, `event Action Interact`.

- [ ] **Paso 1:** repetir los sprites de fondo y suelo a lo largo del nivel con el tinte de cada zona, sin huecos visibles (medir su profundidad y ancho antes).
- [ ] **Paso 2:** cofre, altar y fogata como figuras provisorias en su posición; apagados o abiertos una vez usados.
- [ ] **Paso 3:** interfaz: botón "E · Abrir cofre / Usar altar / Encender fogata", nombre de la zona, antorcha (la barra dibujada se acorta y muestra el número), marcador sobre el mapa dibujado (una casilla por zona) y mensaje del resultado de cada objeto.
- [ ] **Paso 4:** capturas en Play de las tres zonas. Esperado: sin cortes ni objetos encima del HUD.

### Tarea 5: Enemigo común y encuentros

**Archivos:**
- Crear (por MCP): `Assets/_Project/Data/Abilities/zarpazo.asset`, `Data/Combatants/EnemigoBosque.asset`, `Prefabs/Enemies/EnemigoBosque.prefab`, `Prefabs/Enemies/Demonio.prefab`

**Produce:** `CombatantData.prefab` (`CombatantView`), usado por `LevelController` para instanciar enemigos.

- [ ] **Paso 1:** crear ficha y silueta provisoria; pasar el demonio a prefab y quitarlo de la escena.
- [ ] **Paso 2:** cargar en `Nivel` los puntos de la tabla "Valores".
- [ ] **Paso 3:** en Play, comprobar la pelea de 2: dos barras, dos objetivos y habilidades de área sobre ambos.

### Tarea 6: Recorrido completo

- [ ] **Paso 1:** jugar desde Nueva Partida hasta vencer al jefe, y otra vez hasta perder.
- [ ] **Paso 2:** comprobar cada punto del "Foco de revisión".
- [ ] **Paso 3:** correr todos los EditMode. Esperado: pasan, consola sin errores.
