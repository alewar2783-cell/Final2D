# Arte (archivos fuente)

Esta carpeta guarda los **archivos fuente de Affinity** (`.afdesign`, `.afphoto`, `.afpub`) y cualquier otro material de arte que **no** tiene que importar Unity.

- Está fuera de `Assets/` a propósito para que Unity no la procese.
- Todos los formatos de Affinity se suben con **Git LFS** (configurado en `.gitattributes`).
- Los PSD/PSB que exportas para Unity van en `Assets/_Project/Sprites/`.

Contenido actual. Cada archivo está en dos formatos:

- `.af`: original de Affinity.
- `.psd`: exportado con *PSD (conservar capacidad de edición)*, para editarlo en Photoshop.

```
Arte/
  Parcial Diseño y Animacion 2D.af / .psd   escena y composición general
  Personajes/
    Jugasdor1.af / .psd
    Jugador2.af / .psd
  Enemigos/
    EnemigoDJ.af / .psd
```

### Qué conservan los `.psd` de esta carpeta

- Capas, grupos y modos de fusión.
- **Efectos de capa** (sombras, resplandores, trazos, etc.), editables en Photoshop.
- **Capas de ajuste**, editables.
- Formas vectoriales, como capas de forma.
- **El texto queda rasterizado.** Affinity no exporta texto editable a PSD. Para cambiar un texto, hay que volver a escribirlo en Photoshop.

Estos PSD son los **originales de trabajo**. Los de `Assets/_Project/Sprites/` son exportaciones más simples, sin efectos ni ajustes editables, que usa Unity. Si generas un asset nuevo, edítalo aquí y luego guarda o exporta la versión para Unity en `Assets/_Project/Sprites/`, manteniendo los nombres de las capas del rig.

Si a partir de ahora vas a trabajar con Photoshop, el `.psd` pasa a ser el original. Los `.af` quedan como respaldo histórico.

Si agregas fondos o UI, usa las subcarpetas `Fondos/` y `UI/`.
