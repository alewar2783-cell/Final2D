# Menú y pausa (etapa 1) — Plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Objetivo:** menú principal, pausa, opciones, tutorial y confirmación de partida nueva funcionando con placeholders.

**Arquitectura:** se reutiliza `GameManager` (estados) y `UIManager` (paneles). La decisión de qué hace Esc va en una clase pura con tests. Los paneles se arman sobre la instancia de `UI_Canvas` de `SampleScene` con el MCP de Unity.

**Tecnología:** Unity 6000.3.14f1, uGUI + TextMeshPro, Input System 1.19, Unity Test Framework 1.6 (EditMode).

**Diseño:** `docs/superpowers/specs/2026-12-12-juego-por-turnos-design.md`

## Restricciones globales

- Menú, en este orden: `CONTINUAR` · `NUEVA PARTIDA` · `CONFIGURACIÓN` · `SALIR`.
- Pausa, en este orden: `VOLVER AL JUEGO` · `OPCIONES` · `TUTORIAL` · `VOLVER AL MENÚ` · `SALIR AL ESCRITORIO`.
- El tutorial es una ventana encima del juego: no recarga ni borra nada.
- Solo `GameManager` cambia `Time.timeScale`. Input System nuevo.
- `[SerializeField] private` con `[Header]`/`[Tooltip]`; comentarios nuevos en español.
- No editar a mano `.unity`, `.prefab` ni `.meta`.
- Commit solo si el usuario lo pide; cada asset va con su `.meta`.
- El guardado en disco es la etapa 4. En esta etapa, "Continuar" y la confirmación usan `GameManager.HasActiveSession`.

## Foco de revisión

- Esc con Opciones o Tutorial abiertos desde la pausa: cierra la ventana y sigue en pausa.
- Esc en menú, derrota o victoria: nunca pausa.
- Nueva Partida con partida en curso y "Cancelar": la partida sigue intacta.
- Después de recargar la escena (Nueva Partida), Esc y los botones siguen andando.
- Cambiar de estado con una ventana abierta: no queda ninguna ventana colgada.

---

### Tarea 1: Ensamblados y navegación con Esc

**Archivos:**
- Crear: `Assets/_Project/Scripts/FinalDiseno2D.asmdef` (referencias: `Unity.TextMeshPro`, `Unity.InputSystem`, `UnityEngine.UI`, `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Universal.2D.Runtime`)
- Crear: `Assets/_Project/Tests/EditMode/FinalDiseno2D.Tests.asmdef` (solo Editor; referencia `FinalDiseno2D` y los TestRunner; `nunit.framework.dll`)
- Crear: `Assets/_Project/Scripts/Managers/UI/MenuNavigation.cs`
- Test: `Assets/_Project/Tests/EditMode/MenuNavigationTests.cs`

**Produce:** `public enum EscAction { None, CloseOverlay, Pause, Resume }` y `public static EscAction MenuNavigation.Resolve(GameManager.GameState state, bool overlayOpen)`.

- [ ] **Paso 1:** crear los dos `.asmdef` y confirmar con `Unity_GetConsoleLogs` que no hay errores de compilación.
- [ ] **Paso 2:** escribir los tests.

```csharp
[TestCase(GameManager.GameState.Playing,  false, EscAction.Pause)]
[TestCase(GameManager.GameState.Pause,    false, EscAction.Resume)]
[TestCase(GameManager.GameState.Pause,    true,  EscAction.CloseOverlay)]
[TestCase(GameManager.GameState.MainMenu, true,  EscAction.CloseOverlay)]
[TestCase(GameManager.GameState.MainMenu, false, EscAction.None)]
[TestCase(GameManager.GameState.GameOver, false, EscAction.None)]
[TestCase(GameManager.GameState.Victory,  false, EscAction.None)]
public void Resolve_DevuelveLaAccion(GameManager.GameState state, bool overlay, EscAction expected)
    => Assert.AreEqual(expected, MenuNavigation.Resolve(state, overlay));
```

- [ ] **Paso 3:** correr los EditMode (`TestRunnerApi` con `runSynchronously` por `Unity_RunCommand`, o Window → General → Test Runner). Esperado: falla porque `MenuNavigation` no existe.
- [ ] **Paso 4:** implementar `Resolve`.
- [ ] **Paso 5:** correr de nuevo. Esperado: 7/7 pasan.

### Tarea 2: Tutorial

**Archivos:**
- Crear: `Assets/_Project/Scripts/Managers/UI/UI_Tutorial.cs`
- Test: `Assets/_Project/Tests/EditMode/UITutorialTests.cs`

**Produce:** componente `UI_Tutorial` con `public static int ClampPage(int page, int count)`, `public void Next()`, `public void Previous()`. Campos: `TMP_Text _body`, `TMP_Text _pageLabel` ("1/3"), `Button _previous`, `Button _next`, `string[] _pages`. Al activarse vuelve a la página 0.

Textos por defecto de `_pages`:
1. "Movete con A y D o con las flechas. Usá E o clic para interactuar."
2. "El combate es por rondas. Elegí una habilidad (1 a 6) y después un objetivo."
3. "La antorcha baja al avanzar: con poca luz los enemigos pegan más. Los cofres y la fogata la recargan."

- [ ] **Paso 1:** tests `ClampPage(-1,3)==0`, `ClampPage(1,3)==1`, `ClampPage(3,3)==2`, `ClampPage(0,0)==0`.
- [ ] **Paso 2:** correrlos. Esperado: fallan.
- [ ] **Paso 3:** implementar el componente; los botones se desactivan en la primera y la última página.
- [ ] **Paso 4:** correrlos. Esperado: pasan.

### Tarea 3: UIManager y pantalla completa

**Archivos:**
- Modificar: `Assets/_Project/Scripts/Managers/UI/UIManager.cs`
- Modificar: `Assets/_Project/Scripts/Managers/UI/UI_OptionsMenu.cs`

**Consume:** `MenuNavigation.Resolve`, `UI_Tutorial`.

**Produce** (para enlazar botones en la tarea 4): campos `tutorialPanel`, `confirmNewGamePanel`; métodos `OnTutorialClicked()`, `OnCloseTutorialClicked()`, `OnNewGameClicked()`, `OnConfirmNewGameClicked()`, `OnCancelNewGameClicked()`. En `UI_OptionsMenu`: `Toggle _fullscreenToggle`, clave `PlayerPrefs` `"Fullscreen"`.

- [ ] **Paso 1:** en `Update`, si `Keyboard.current.escapeKey.wasPressedThisFrame`, aplicar `Resolve` (ventana abierta = opciones, tutorial o confirmación).
- [ ] **Paso 2:** `OnNewGameClicked` abre la confirmación si `HasActiveSession`; si no, llama a `StartNewGame()`. `OnPlayClicked` se reemplaza por este método.
- [ ] **Paso 3:** en `HandleStateChanged`, cerrar las tres ventanas.
- [ ] **Paso 4:** toggle de pantalla completa: aplica `Screen.fullScreen` y guarda la preferencia.
- [ ] **Paso 5:** revisar la consola (sin errores) y correr los EditMode (todos pasan).

### Tarea 4: Paneles en la escena y prueba en Play

**Archivos:**
- Modificar (con `Unity_RunCommand`, enlaces con `UnityEventTools.AddPersistentListener`): `Assets/Scenes/SampleScene.unity`, instancia `UI_Canvas`

**Consume:** los métodos y campos de las tareas 2 y 3.

Estado actual a corregir: `Btn_Opciones` de la pausa dice "CONTINUAR"; `Btn_Tutorial` del menú llama a `StartTutorial` con la referencia rota; `Btn_Play` dice "JUGAR".

- [ ] **Paso 1:** `Panel_MainMenu`: quitar `Btn_Tutorial`, ordenar y renombrar los 4 botones; `Btn_Play` → `OnNewGameClicked`.
- [ ] **Paso 2:** `Panel_Pause`: ordenar y renombrar; agregar `Btn_Tutorial` → `OnTutorialClicked` y `Btn_Exit` → `OnQuitClicked`.
- [ ] **Paso 3:** crear `Panel_Tutorial` (con `UI_Tutorial`, anterior, siguiente, cerrar) y `Panel_ConfirmNewGame` ("Se va a perder la partida actual." · `EMPEZAR` · `CANCELAR`), desactivados, por encima de la pausa y el menú.
- [ ] **Paso 4:** `Panel_Options`: agregar el toggle "Pantalla completa"; asignar todos los campos nuevos; guardar la escena.
- [ ] **Paso 5:** en Play, comprobar cada punto del "Foco de revisión", cada botón de ambos menús y que "Continuar" esté gris al arrancar. Esperado: todo cumple y la consola no tiene errores.
