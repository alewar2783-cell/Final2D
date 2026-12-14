# Combate en la cripta (etapa 2) — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** una pelea completa por rondas contra el demonio en la escena actual, con 6 habilidades por héroe, HUD y victoria o derrota.

**Arquitectura:** las reglas viven en clases puras (`Combat`, `Combatant`) con azar inyectado y tests. `CombatController` recorre los turnos; `CombatantView` mueve los sprites y `CombatHUD` muestra y recibe clics. Los valores están en `ScriptableObject`.

**Tecnología:** Unity 6000.3.14f1, uGUI + TextMeshPro, Input System 1.19, Test Framework (EditMode).

**Diseño:** `docs/superpowers/specs/2026-12-12-juego-por-turnos-design.md`

## Restricciones globales

- Solo `GameManager` cambia `Time.timeScale`. La pausa de impacto se hace con `animator.speed = 0` y una espera.
- Input System nuevo. No usar `OnMouseDown`: los objetivos son botones del Canvas.
- `[SerializeField] private` con `[Header]`/`[Tooltip]`; comentarios en español.
- Escena y prefabs se editan solo por el MCP de Unity. Las llamadas al MCP deben ser cortas; si una no responde, revisar el Editor antes de reintentar.
- Commit solo si el usuario lo pide; cada asset va con su `.meta`.
- Fuera de esta etapa: antorcha que afecta el daño, caminar y zonas (etapa 3), guardado y reintento por zona (etapa 4), animaciones y arte definitivos (etapa 5). "Reintentar" sigue siendo Nueva Partida.

## Lo que hay hoy

- El HUD dibujado (objeto `UI`, sprites del PSD) está en el **mundo**, no en el Canvas: la cámara lo sacudiría y, en la etapa 3, quedaría atrás al caminar.
- Cada personaje tiene a lo sumo un clip de reposo y uno de ataque, y sus `AnimatorController` no tienen parámetros.
- En los personajes hay componentes del mockup: `FakeCombatController`, `PlayerDeathHandler` (manda a Game Over al morir **uno**), `PlayerDamageFeedback`, `DamageFlasher`.

## Reglas de combate (valores exactos)

- Ronda: vivos ordenados por velocidad, de mayor a menor; empate, héroes primero. Un aturdido pierde su turno.
- Veneno: daña al empezar el turno del afectado, ignora protección. Puede matar.
- Orden del azar (`Func<float>` en [0,1)): acierto, daño, crítico.
- Acierta si `r < clamp(precisión + modificador, 5, 100) / 100`. Las habilidades sobre aliados no fallan y no consumen azar.
- Daño: `tirada = min + floor(r * (max - min + 1))`; `× multiplicador × (1 + mejora)`; crítico (`r < crit/100`) `× 1,5`; marcado `× 1,25`; en guardia `× 0,5`; `× (1 - protección/100)`; redondear; mínimo 1.
- La marca baja al terminar cada ronda. La mejora se gasta con las acciones de quien la tiene (2 acciones). La guardia dura hasta el próximo turno de quien la puso.
- Espera N: la habilidad no se puede usar en los N turnos siguientes de su dueño.
- Curación: porcentaje de la vida máxima; no revive.
- Guardia (1 ronda): los ataques de un solo objetivo de los enemigos van a quien está en guardia.

| Combatiente | Vida | Vel. | Prec. | Crít. | Daño | Prot. |
|---|---|---|---|---|---|---|
| Héroe del arpón | 40 | 6 | 90 | 10 | 8-12 | 0 |
| Héroe del mangual | 55 | 3 | 85 | 5 | 9-15 | 10 |
| Demonio | 150 | 4 | 85 | 5 | 8-14 | 10 |

| Habilidad | Objetivo | Multiplicador | Efecto | Espera |
|---|---|---|---|---|
| Estocada | un enemigo | 1,0 | — | 0 |
| Lanzar arpón | un enemigo | 1,6 (precisión −15) | — | 1 |
| Frasco venenoso | un enemigo | 0,3 | veneno 4, 3 turnos | 2 |
| Vendaje | un aliado | — | cura 30% | 2 |
| Frasco explosivo | todos los enemigos | 0,7 | — | 3 |
| Marcar presa | un enemigo | — | marca 3 rondas (no falla) | 2 |
| Golpe | un enemigo | 1,0 | — | 0 |
| Torbellino | todos los enemigos | 0,6 | — | 2 |
| Aplastar | un enemigo | 0,8 | aturde 1 turno | 3 |
| Grito de guerra | todos los aliados | — | mejora 25%, 2 acciones | 3 |
| Guardia | uno mismo | — | guardia hasta su próximo turno | 2 |
| Segundo aliento | uno mismo | — | cura 35% | 3 |
| Garra (demonio) | un enemigo | 1,0 | — | 0 |
| Barrido de alas (demonio) | todos los enemigos | 0,6 | — | 2 |

## Foco de revisión

- Pausa o "Volver al Menú" en medio de un turno: el combate no avanza ni acepta teclas; "Continuar" retoma el mismo turno.
- Doble clic o teclas durante una animación: una sola acción por turno.
- Un héroe caído: no se puede elegir como objetivo, curar ni le toca turno.
- El veneno mata a quien iba a actuar: se pasa al siguiente y se evalúa victoria o derrota.
- "Nueva Partida" después de ganar o perder: la pelea arranca desde cero.

---

### Tarea 1: Modelo y rondas

**Archivos:**
- Crear: `Assets/_Project/Scripts/Combat/Model/Stats.cs`, `Ability.cs`, `Combatant.cs`, `Combat.cs`
- Test: `Assets/_Project/Tests/EditMode/CombatRoundTests.cs`

**Produce:**
- `[Serializable] class Stats { int maxHp, speed, accuracy, crit, damageMin, damageMax, protection; }`
- `enum TargetKind { OneEnemy, AllEnemies, OneAlly, Self, AllAllies }`, `enum EffectKind { None, Poison, Stun, Buff, Guard, Mark, Heal }`
- `[Serializable] class Ability { string id, displayName; TargetKind target; float damageMultiplier; int accuracyModifier; EffectKind effect; int amount, duration, cooldown; }`
- `class Combatant(string name, bool isHero, Stats stats, IReadOnlyList<Ability> abilities)` con `int Hp`, `bool IsAlive`
- `enum CombatOutcome { Ongoing, Victory, Defeat }`
- `class Combat(IReadOnlyList<Combatant> heroes, IReadOnlyList<Combatant> enemies, Func<float> random)` con `Combatant NextActor()` (devuelve `null` si terminó), `int Round`, `CombatOutcome Outcome`

- [ ] **Paso 1:** tests: `OrdenaPorVelocidad` (6, 4, 3 → arpón, demonio, mangual), `EmpateVanPrimeroLosHeroes`, `LosMuertosNoActuan`, `AlTerminarLaRondaSubeElNumero` (`Round` pasa de 1 a 2), `SinEnemigosEsVictoria`, `SinHeroesEsDerrota`.
- [ ] **Paso 2:** correr los EditMode. Esperado: no compila (faltan los tipos).
- [ ] **Paso 3:** implementar.
- [ ] **Paso 4:** correr. Esperado: pasan los nuevos y los 12 anteriores.

### Tarea 2: Habilidades, estados e IA

**Archivos:**
- Modificar: `Combat.cs`, `Combatant.cs`
- Crear: `Assets/_Project/Scripts/Combat/Model/EnemyAI.cs`
- Test: `Assets/_Project/Tests/EditMode/CombatAbilityTests.cs`

**Produce:**
- `bool Combat.CanUse(Combatant actor, Ability a)`
- `IReadOnlyList<Combatant> Combat.ValidTargets(Combatant actor, Ability a)`
- `IReadOnlyList<Hit> Combat.Use(Combatant actor, Ability a, Combatant target)` con `readonly struct Hit { Combatant Target; int Damage; int Healed; bool Missed; bool Crit; }`
- `static (Ability ability, Combatant target) EnemyAI.Choose(Combat combat, Combatant actor)`: si el barrido está disponible y `r < 0.5`, lo usa; si no, garra contra un héroe vivo al azar.

- [ ] **Paso 1:** tests con `random` de una cola de valores. Casos (atacante 8-12, sin protección salvo indicación):
  - `r = 0, 0, 0.99` → daño 8; con protección 10 → 7
  - `r = 0, 0.99, 0` → crítico: 12 × 1,5 = 18
  - `r = 0.95, ...` con precisión 90 → `Missed`, sin daño
  - marcado: 8 → 10; en guardia: 8 → 4
  - veneno: 4 de daño en cada uno de los 3 turnos siguientes, después nada
  - aturdido: pierde exactamente un turno
  - `CanUse` es falso durante N turnos propios tras usar una habilidad de espera N
  - Vendaje no revive ni pasa la vida máxima; un caído no aparece en `ValidTargets`
  - con guardia activa, la garra pega al que está en guardia
  - el veneno que mata al único enemigo deja `Outcome == Victory` y `NextActor() == null`
- [ ] **Paso 2:** correr. Esperado: fallan.
- [ ] **Paso 3:** implementar según "Reglas de combate".
- [ ] **Paso 4:** correr. Esperado: todo pasa.

### Tarea 3: Datos

**Archivos:**
- Crear: `Assets/_Project/Scripts/Combat/Data/AbilityData.cs`, `CombatantData.cs`
- Crear (por MCP): `Assets/_Project/Data/Abilities/*.asset` (14), `Assets/_Project/Data/Combatants/*.asset` (3)

**Produce:** `AbilityData : ScriptableObject { Ability ability; Sprite icon; string animationState; }`; `CombatantData : ScriptableObject { string displayName; Stats stats; AbilityData[] abilities; string idleState; }`.

- [ ] **Paso 1:** crear las dos clases y compilar sin errores.
- [ ] **Paso 2:** crear los assets con los valores de las tablas. `animationState` = nombre del estado de ataque existente del personaje; `icon` vacío.
- [ ] **Paso 3:** leerlos y comparar con las tablas: 3 combatientes, con 6, 6 y 2 habilidades.

### Tarea 4: HUD en el Canvas y limpieza del mockup

**Archivos:**
- Modificar (por MCP): `Assets/Scenes/SampleScene.unity`

**Produce:** `UI_Canvas/Panel_Playing/CombatHUD` con `Btn_Skill_1..6`, `Txt_Name`, `Txt_Hp`, `Txt_Stats`, `Bar_Hero1`, `Bar_Hero2`, `Bar_Enemy` (Image de tipo Filled), `Target_Hero1`, `Target_Hero2`, `Target_Enemy` (botones transparentes sobre cada personaje), `Turn_Marker`, `Txt_Round`.

- [ ] **Paso 1:** guardar una captura de la Game View en Play para comparar.
- [ ] **Paso 2:** recrear como `Image` del Canvas cada `SpriteRenderer` de HUD bajo `UI` (todo menos `Fondo`, `Background`, `Suelo Cripta` y `Capa 18`), en la misma posición de pantalla (`Camera.WorldToScreenPoint` de sus bounds, referencia 1920×1080) y en el orden de `sortingOrder`; desactivar los originales.
- [ ] **Paso 3:** reemplazar `Button_Ataque_1..4` y los 4 recuadros dibujados por 6 casillas provisorias de 62×62 con 6 de separación, desde x = 540 hasta 942, centradas en y = 800 (coordenadas desde arriba a la izquierda).
- [ ] **Paso 4:** quitar de los personajes los 4 componentes del mockup y desactivar `Btn_Pause`, los corazones y `PlayerHUD` si tapan el HUD nuevo (se conserva un botón de pausa visible).
- [ ] **Paso 5:** nueva captura en Play. Esperado: igual a la del paso 1 salvo las 6 casillas y las barras; consola sin errores.

### Tarea 5: Controlador y pantalla

**Archivos:**
- Crear: `Assets/_Project/Scripts/Combat/CombatController.cs`, `CombatantView.cs`, `CombatHUD.cs`
- Modificar (por MCP): `SampleScene.unity`
- Test: `Assets/_Project/Tests/EditMode/CombatInputTests.cs`

**Consume:** `Combat`, `EnemyAI`, `CombatantData`, los objetos de la tarea 4.

**Produce:**
- `CombatantView : MonoBehaviour` con `CombatantData Data`, `void PlayAction(string state)`, `void SetDown(bool down)`; si `animator.HasState` es falso, no cambia de clip.
- `CombatHUD : MonoBehaviour` con `void ShowTurn(Combatant actor, Combat combat)`, `void Refresh(Combat combat)`, `event Action<int> SkillChosen`, `event Action<Combatant> TargetChosen`.
- `CombatController : MonoBehaviour` con `static bool AcceptsInput(GameManager.GameState state, bool waitingForPlayer)`.

- [ ] **Paso 1:** tests de `AcceptsInput`: solo es verdadero con `Playing` y esperando al jugador (falso en `Pause`, `MainMenu`, `Victory` y durante una animación).
- [ ] **Paso 2:** correr. Esperado: fallan.
- [ ] **Paso 3:** implementar. La pelea empieza al entrar en `Playing` por primera vez en la escena. Antes de cada turno el bucle espera `CurrentState == Playing`. Teclas 1 a 6 o clic eligen habilidad (deshabilitada si `!CanUse`); después se resaltan `ValidTargets` y un clic confirma. Turno enemigo tras 0,6 s. Al terminar: `ChangeState(Victory)` o `ChangeState(GameOver)`.
- [ ] **Paso 4:** asignar referencias en la escena; correr tests. Esperado: pasan.

### Tarea 6: Impacto y prueba completa

**Archivos:**
- Crear: `Assets/_Project/Scripts/Combat/CombatFeedback.cs`
- Modificar: `CombatController.cs`, `CombatantView.cs`, `SampleScene.unity` (por MCP)

**Produce:** `IEnumerator CombatFeedback.Play(CombatantView actor, IReadOnlyList<CombatantView> targets, IReadOnlyList<Hit> hits, string animationState)`.

- [ ] **Paso 1:** secuencia: oscurecer el fondo (sprite negro al 60% detrás de los personajes), acercar y agrandar al actor un 10%, clip de ataque, pausa de impacto 0,08 s, destello y retroceso de los afectados, `CameraShake`, número flotante en el Canvas (daño, "Fallo" o "+curación"; el crítico más grande), volver.
- [ ] **Paso 2:** en Play, jugar una pelea hasta ganar y otra hasta perder, y comprobar cada punto del "Foco de revisión". Esperado: todo cumple y la consola no tiene errores.
- [ ] **Paso 3:** correr todos los EditMode. Esperado: pasan.
