# Configurar el proyecto en otra PC (con Claude Code)

Pasos para dejar una PC nueva lista para trabajar en **FinalDiseño2D** con Unity y Claude Code.

## 1. Instalar herramientas

1. **Git para Windows**: https://git-scm.com (ya incluye Git LFS).
2. **GitHub CLI** (opcional, recomendado): `winget install GitHub.cli` y luego `gh auth login`.
3. **Unity Hub** y el editor **6000.3.14f1**. Si el Hub no lo ofrece, búscalo en el archivo de versiones de Unity (https://unity.com/releases/editor/archive).
4. **Claude Code**: la app de escritorio de Claude (pestaña *Code*) o el CLI.

## 2. Clonar el repositorio

```powershell
git lfs install
git clone https://github.com/alewar2783-cell/FinalDise-o2D.git FinalDiseño2D
cd FinalDiseño2D
git lfs pull
```

Verificación: `git lfs ls-files` tiene que listar los `.psd`, `.psb` y `.png`. Si un PSD pesa menos de 1 KB, LFS no lo descargó.

> El repositorio es **público**: cualquiera puede clonarlo. Para hacer **push** desde esa PC necesitas iniciar sesión con tu cuenta de GitHub (`gh auth login` o cuando Git lo pida).

## 3. Abrir en Unity

Unity Hub: **Add > Add project from disk** y elige la carpeta. La primera apertura regenera `Library/` y tarda varios minutos.

## 4. (Recomendado) UnityYAMLMerge para merges de escenas y prefabs

Ajusta la ruta del editor si lo instalaste en otro lugar:

```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.3.14f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

## 5. Claude Code

Abre la carpeta del proyecto en Claude Code. Claude lee automáticamente:

- `CLAUDE.md`: contexto del proyecto, arquitectura y reglas.
- `.mcp.json`: servidor MCP de Unity (`unity-mcp`). La primera vez, Claude Code pide aprobar el servidor del proyecto.

Tu configuración personal de Claude para ese proyecto (`.claude/settings.local.json`) no se sube al repo.

## 6. MCP de Unity (para que Claude controle el Editor)

El servidor `unity-mcp` usa el relay `%USERPROFILE%\.unity\relay\relay_win.exe`, que instala el paquete **Unity AI Assistant** (`com.unity.ai.assistant`). El paquete **ya está incluido en el proyecto** (versión `2.21.0-pre.2`, en `Packages/manifest.json`), así que Unity lo descarga solo al abrir el proyecto.

1. Abre el proyecto en Unity. Al ser un paquete preview, puede pedir iniciar sesión con tu cuenta de Unity y aceptar sus términos.
2. Con el proyecto abierto, comprueba que exista `%USERPROFILE%\.unity\relay\relay_win.exe`.
3. En el panel de Unity AI / MCP, habilita la conexión de clientes externos (MCP) si el paquete lo requiere.
4. Abre Claude Code en la carpeta del proyecto y aprueba el servidor `unity-mcp`. Con el CLI puedes comprobarlo con `claude mcp list`.

Si prefieres registrarlo solo para tu usuario en vez de usar `.mcp.json`:

```powershell
claude mcp add unity-mcp --scope user -- "$env:USERPROFILE\.unity\relay\relay_win.exe" --mcp
```

## 7. Archivos de arte (Affinity y Photoshop)

- Los `.af` de `Arte/` **solo se abren con Affinity**; Photoshop no los lee. Affinity (de Canva) es gratuito y se puede instalar en esa PC si quieres editarlos.
- Los `.psd`/`.psb` de `Assets/_Project/Sprites/` se pueden editar **directamente con Photoshop**. Unity los reimporta al guardar y mantiene el rig si conservas los nombres de las capas.

## Rutina diaria

```powershell
git pull
# abrir Unity, trabajar, guardar (Ctrl+S y File > Save Project)
git add -A
git commit -m "Qué cambié"
git push
```

Antes de cambiar de PC, **haz push siempre**. Al llegar a la otra, **haz pull antes de abrir Unity**.
