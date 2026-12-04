# FinalDiseño2D

Proyecto final de **Diseño y Animación 2D** hecho en Unity 6. Incluye personajes con rig 2D importados desde PSD/PSB, animaciones de idle y ataque, un enemigo con combate simulado, feedback de daño, HUD y menús.

## Requisitos

| Herramienta | Versión |
|---|---|
| Unity Editor | **6000.3.14f1** (Unity 6.3), instalar desde Unity Hub |
| Render pipeline | URP 17.3 (2D Renderer) |
| Git | 2.40 o superior |
| **Git LFS** | Obligatorio: los PSD, PNG, audio y fuentes están en LFS |
| Affinity (opcional) | Para editar los archivos fuente de `Arte/` |

Paquetes principales: 2D Animation, 2D PSD Importer, Input System, TextMeshPro, Timeline.

## Clonar el proyecto

```powershell
git lfs install
git clone https://github.com/alewar2783-cell/FinalDise-o2D.git FinalDiseño2D
```

Después, en Unity Hub: **Add > Add project from disk** y elige la carpeta. La primera apertura tarda porque Unity regenera `Library/`.

> Si los sprites aparecen rosados o los PSD pesan unos pocos bytes, LFS no descargó los archivos. Ejecuta `git lfs pull` dentro de la carpeta.

Guía completa para preparar otra PC, incluido Claude Code y el MCP de Unity: [docs/CONFIGURAR_OTRA_PC.md](docs/CONFIGURAR_OTRA_PC.md)

## Estructura

```
Assets/
  _Project/            ← todo el contenido propio del juego
    Animaciones/       clips .anim y Animator Controllers
    Audio/             AudioMixer
    Prefabs/Managers/  GameManager, AudioManager, UI_Canvas
    Scripts/
      Combat/          vida, daño, combate simulado, texto flotante
      Managers/        GameManager (FSM), AudioManager, DebugManager, UI/
      Player/          HUD y feedback de daño del jugador
      UI/              barras de vida, animación de botones
    Sprites/           PSD/PSB de personajes (rig 2D) y sprite sheets
  Scenes/SampleScene.unity   ← escena principal
  Settings/            assets de URP
  TextMesh Pro/        recursos de TMP (no editar)
  TutorialInfo/        plantilla de Unity (se puede borrar)
Arte/                  archivos fuente de Affinity (fuera de Assets/, Unity no los importa)
docs/                  documentación del proyecto
Packages/, ProjectSettings/   configuración de Unity (sí se versiona)
```

## Flujo de trabajo con Git

```powershell
git pull                       # antes de abrir Unity
# ...trabajar...
git add -A
git commit -m "Descripción del cambio"
git push
```

- **Guarda la escena y el proyecto en Unity** (Ctrl+S y *File > Save Project*) antes de hacer commit.
- **No trabajes en la misma escena desde dos PCs al mismo tiempo.** Los merges de `.unity` y `.prefab` son difíciles.
- Los archivos `.meta` **siempre** se suben junto con su archivo.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/` y los `.csproj`/`.sln` se ignoran porque Unity los regenera.

## Trabajar con Claude Code

El archivo [CLAUDE.md](CLAUDE.md) contiene el contexto del proyecto y las convenciones para Claude. Claude lo lee automáticamente al abrir la carpeta. [.mcp.json](.mcp.json) declara el servidor MCP de Unity.
