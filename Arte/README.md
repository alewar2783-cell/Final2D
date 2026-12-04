# Arte (archivos fuente)

Esta carpeta guarda los **archivos fuente de Affinity** (`.afdesign`, `.afphoto`, `.afpub`) y cualquier otro material de arte que **no** tiene que importar Unity.

- Está fuera de `Assets/` a propósito para que Unity no la procese.
- Todos los formatos de Affinity se suben con **Git LFS** (configurado en `.gitattributes`).
- Los PSD/PSB que exportas para Unity van en `Assets/_Project/Sprites/`.

Contenido actual (cada `.af` es el archivo fuente del PSD/PSB del mismo nombre en `Assets/_Project/Sprites/`):

```
Arte/
  Parcial Diseño y Animacion 2D.af   escena/composición general
  Personajes/
    Jugasdor1.af
    Jugador2.af
  Enemigos/
    EnemigoDJ.af
```

Si agregas fondos o UI, usa las subcarpetas `Fondos/` y `UI/`.
