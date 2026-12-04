# CLAUDE.md — FinalDiseño2D

Instrucciones y contexto para Claude Code en este repositorio.

## Idioma
- Responde al usuario **en español**.
- Comentarios nuevos en código: en español. Los comentarios existentes en inglés se dejan como están, salvo que se pida traducirlos.

## Proyecto
- Proyecto final de la materia **Diseño y Animación 2D**: escena 2D con personajes rigueados (2D Animation + PSD Importer), animaciones de idle/ataque, enemigo con combate simulado, feedback de daño (flash, shake, texto flotante), HUD y menús.
- **Unity 6000.3.14f1**, URP 17.3 (2D Renderer), Input System 1.19, TextMeshPro, Timeline.
- Escena principal: `Assets/Scenes/SampleScene.unity` (única escena por ahora).
- Todo el contenido propio vive en `Assets/_Project/`. No mezcles assets propios con `TextMesh Pro/`, `Settings/` ni `TutorialInfo/`.
- Archivos fuente de arte (Affinity: `.afdesign`, `.afphoto`) en `Arte/`, **fuera de `Assets/`**. Unity no los importa. Los PSD/PSB exportados que usa Unity van en `Assets/_Project/Sprites/`.

## Arquitectura (scripts en `Assets/_Project/Scripts/`)
- `Managers/GameManager.cs`: singleton `DontDestroyOnLoad` con FSM (`MainMenu`, `Playing`, `Pause`, `GameOver`, `Victory`). **Es el único que toca `Time.timeScale`.** El resto de los sistemas se suscriben a `GameManager.OnStateChanged`. No contiene lógica de UI.
- `Managers/AudioManager.cs`, `Managers/UI/UIManager.cs` (menús), `UI_OptionsMenu`, `UI_ScreenFader`.
- `Combat/`: `IDamageable`, `HealthComponent`, `DamageFlasher`, `FloatingDamageText`, `DestroyOnDeath`.
- `Combat/FakeCombatController.cs`: script **mockup** para grabar video: clic sobre el enemigo para atacar o recibir daño. No es un sistema de combate real.
- `UI/MainMenuController.cs` está **deshabilitado** (`#if false`). UIManager maneja los botones. No lo reactives.
- Parte del código se heredó de una plantilla "TopDownShooter" (hay comentarios `[PRISMICA]` y `[MOCKUP]`). Algunas referencias (WaveManager, generación procedural, modo Tutorial) no existen en este proyecto.
- Prefabs de managers: `Assets/_Project/Prefabs/Managers/`.

## Convenciones de código
- C# con `[SerializeField] private` en lugar de campos públicos; agrega `[Header]`/`[Tooltip]` en campos del Inspector.
- Busca componentes en `Awake` y deja la lógica en `Start`/`Update`. No uses `GameObject.Find` en `Update`.
- Comunicación entre sistemas mediante eventos (`static event Action<...>`). Desuscríbete en `OnDisable`/`OnDestroy`.
- Usa el Input System nuevo (no `Input.GetKey`), salvo en scripts mockup existentes.

## Reglas para Claude
- **Nunca edites a mano** `.unity`, `.prefab`, `.anim`, `.controller` ni `.meta`, salvo cambios triviales y seguros. Ante la duda, usa el MCP de Unity o pide al usuario que lo haga en el Editor.
- Si creas un archivo dentro de `Assets/`, Unity genera su `.meta` al volver al Editor. **Súbelo junto con el archivo.** Si borras o mueves un asset, mueve o borra también su `.meta`.
- No toques `Library/`, `Temp/`, `Logs/` ni `UserSettings/`: están ignorados y Unity los regenera.
- Los binarios (PSD, PSB, PNG, audio, fuentes, Affinity) van por **Git LFS** (ver `.gitattributes`). Si aparece un tipo de binario nuevo, agrégalo con `git lfs track "*.ext"`.
- No hagas commit ni push sin que el usuario lo pida. Mensajes de commit cortos, en español.
- Después de cambiar scripts, pide al usuario que revise la consola de Unity (o léela con el MCP) para detectar errores de compilación.

## MCP de Unity
- `.mcp.json` declara el servidor `unity-mcp`, que apunta a `%USERPROFILE%\.unity\relay\relay_win.exe`. Funciona solo si en esa PC está instalado el relay del MCP de Unity y el Editor tiene el proyecto abierto. Configuración: [docs/CONFIGURAR_OTRA_PC.md](docs/CONFIGURAR_OTRA_PC.md).
- Si el MCP no conecta, trabaja sobre los archivos y avisa al usuario.
