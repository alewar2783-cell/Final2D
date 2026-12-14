# Guardado, derrota y victoria (etapa 4) — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** que el progreso sobreviva a cerrar el juego, «Continuar» cargue la partida y «Reintentar» vuelva al inicio de la zona.

**Arquitectura:** un archivo JSON con dos fotos del recorrido: `current` (último guardado) y `checkpoint` (al entrar en la zona). `LevelController` carga `current` al arrancar la escena, así que continuar y reintentar son lo mismo: recargar la escena. Al perder, `current` pasa a ser `checkpoint`.

**Tecnología:** Unity 6000.3.14f1, `JsonUtility`, Test Framework (EditMode).

**Diseño:** `docs/superpowers/specs/2026-12-12-juego-por-turnos-design.md`, «Derrota y guardado».

## Restricciones globales

- Solo `GameManager` cambia `Time.timeScale` y recarga la escena.
- `[SerializeField] private` con `[Header]`/`[Tooltip]`; comentarios en español.
- Escena solo por el MCP de Unity. Commit solo si el usuario lo pide; cada asset con su `.meta`.
- Un solo espacio de guardado: `Application.persistentDataPath/partida.json`.
- Los tests usan una ruta temporal: nunca tocan la partida real.
- Fuera de esta etapa: arte, animaciones y efectos (etapa 5).

## Reglas de guardado

- **Se guarda:** al empezar una Nueva Partida, al entrar por primera vez en una zona y al resolver cada pelea u objeto.
- **Qué se guarda:** posición, avance máximo, antorcha, puntos resueltos, vida de cada héroe y mejora del altar.
- **Cerrar en medio de una pelea** la reinicia: se vuelve al último guardado.
- **Derrota:** `current = checkpoint`. «Reintentar» y «Continuar» cargan el inicio de la zona con el estado que tenía al entrar; lo usado dentro de esa zona después de entrar vuelve a estar disponible.
- **Victoria:** se borra la partida; «Continuar» queda deshabilitado.
- **Volver al Menú y Continuar** sin cerrar el juego: sigue donde estaba, incluso en medio de una pelea (como hoy).
- **Nueva Partida** pide confirmación si hay partida en curso o guardada, y la borra.

## Foco de revisión

- Archivo dañado o vacío: «Continuar» deshabilitado, sin errores, y Nueva Partida funciona.
- No se puede escribir el archivo: el juego sigue y avisa en la consola.
- Abrir el juego y no jugar: no crea ninguna partida.
- Cerrar justo después de usar el altar: al continuar no se puede volver a tirar.
- Perder, ir al menú y continuar: inicio de zona, no el momento de la derrota.

---

### Tarea 1: Archivo de guardado

**Archivos:**
- Crear: `Assets/_Project/Scripts/Level/SaveSystem.cs`
- Modificar: `Level/LevelProgress.cs`, `Combat/Model/Combatant.cs`
- Test: `Assets/_Project/Tests/EditMode/SaveSystemTests.cs`

**Produce:**
- `[Serializable] class LevelSnapshot { float position, furthest, torch; string[] resolved; int[] heroHp; int damageBonus; }`
- `[Serializable] class SaveFile { LevelSnapshot current, checkpoint; }`
- `static class SaveSystem`: `string FilePath {get; set;}`, `SaveFile Load()` (`null` si falta o está dañado), `void Write(SaveFile)`, `void Delete()`
- `LevelSnapshot LevelProgress.Capture(IReadOnlyList<Combatant> heroes)`, `void LevelProgress.Restore(LevelSnapshot s, IReadOnlyList<Combatant> heroes)`, `int LevelProgress.ZoneAt(float x)`
- `void Combatant.SetHp(int hp)` (limitado a 0..máximo)

- [ ] **Paso 1:** tests: `GuardarYCargarDevuelveLoMismo`; `SinArchivoDevuelveNull`; `ArchivoDanadoDevuelveNull` (texto `"{ roto"`, y archivo vacío); `EscribirEnRutaImposibleNoRompe`; `BorrarSinArchivoNoRompe`; `RestaurarRecuperaPosicionAntorchaPuntosYVida` (incluye héroe con 0 de vida); `UnPuntoDesconocidoSeIgnora`; `RestaurarNoGastaAntorcha`.
- [ ] **Paso 2:** correr los EditMode. Esperado: no compila.
- [ ] **Paso 3:** implementar.
- [ ] **Paso 4:** correr. Esperado: pasan.

### Tarea 2: Menú: continuar y nueva partida

**Archivos:**
- Modificar: `Managers/GameManager.cs`, `Managers/UI/UIManager.cs`
- Test: `Assets/_Project/Tests/EditMode/ContinueTests.cs`

**Consume:** `SaveSystem.Load`, `SaveSystem.Delete`.

**Produce:** `bool GameManager.HasProgress` (sesión activa o partida guardada). `ContinueGame()` reanuda la sesión activa o, si no hay, recarga la escena. `StartNewGame()` borra el guardado antes de recargar.

- [ ] **Paso 1:** tests: `HayProgresoConPartidaGuardada`, `SinNadaNoHayProgreso`, `ArchivoDanadoNoCuentaComoProgreso`. Correr: fallan.
- [ ] **Paso 2:** implementar. `UIManager` usa `HasProgress` para el botón «Continuar» y para la confirmación.
- [ ] **Paso 3:** correr. Esperado: pasan.

### Tarea 3: Cargar y guardar en el nivel

**Archivos:**
- Modificar: `Level/LevelController.cs`

**Consume:** todo lo de las tareas 1 y 2.

- [ ] **Paso 1:** en `Start`, si hay guardado, restaurar `current` y mover cámara y héroes a su posición. Si no hay y el estado es `Playing`, escribir el primero.
- [ ] **Paso 2:** guardar al entrar por primera vez en una zona (`current` y `checkpoint`), y tras cada pelea u objeto (`current`).
- [ ] **Paso 3:** derrota: `current = checkpoint` antes de `GameOver`. Jefe vencido: borrar antes de `Victory`.
- [ ] **Paso 4:** correr los EditMode. Esperado: pasan y consola sin errores.

### Tarea 4: Pantallas finales y prueba completa

**Archivos:**
- Modificar: `SampleScene.unity` (por MCP), `Managers/UI/UIManager.cs`

- [ ] **Paso 1:** revisar los botones de `Panel_GameOver` y `Panel_GameWin`. Derrota: «Reintentar» (llama a `ContinueGame`) y «Volver al Menú». Victoria: «Volver al Menú». Textos provisorios claros.
- [ ] **Paso 2:** en Play, con la partida real respaldada si existe: nueva partida, avanzar, salir de Play, entrar y continuar. Esperado: misma zona, vida, antorcha y objetos usados.
- [ ] **Paso 3:** perder y reintentar; vencer y comprobar «Continuar» deshabilitado.
- [ ] **Paso 4:** comprobar cada punto del «Foco de revisión» y dejar el archivo de guardado como estaba.
