# Hacer la build (otra PC)

Todo el arte y la UI ya están integrados en la escena. No hace falta correr nada antes de compilar.

1. `git pull` y `git lfs pull` (los PNG, PSD y fuentes van por LFS).
2. Abrir el proyecto con **Unity 6000.3.14f1**. La primera vez importa todo y tarda.
3. Abrir `Assets/Scenes/SampleScene.unity`. Es la única escena y ya está en *Build Profiles*.
4. *File → Build Profiles → Windows → Build*. Elegir una carpeta vacía, por ejemplo `Build/`, que queda fuera del repo.
5. Probar el `.exe`: menú, nueva partida, caminar con A/D, pelear con 1–6 y clic sobre el enemigo, y pausa con Esc.

## Si algo se ve roto (sprites en blanco, botones sin arte)

Correr **Herramientas → Integrar arte de Photoshop**. Vuelve a aplicar todo el arte a la escena y es idempotente.
Después guardar la escena.

## Pendiente de decidir (no bloquea la build)

- Nombre del juego: el logo dice "La Cripta del Bosque" y *Product Name* sigue en "FinalDiseño2D".
- Estilo de botones: quedan los de cobre actuales.
