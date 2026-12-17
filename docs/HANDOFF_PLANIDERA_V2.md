# Handoff: rediseño de La Plañidera (v2)

Estado: **arte entregado, falta armar el PSB e integrarlo en Unity.** Nada del juego cambió todavía: la Plañidera sigue usando el rig viejo (`Assets/_Project/Sprites/Planidera.psb`).

## Qué cambió en el diseño

Antes: espectro con capucha en punta, mano huesuda en el pecho y un farol. Ahora: figura encapuchada de rostro vacío (ojos y boca azulados apenas visibles) que lleva **una guadaña en una mano y un farol en la otra**. Vestido largo con soga a la cintura y la falda deshecha en raíces.

Piezas entregadas, en `Arte/Enemigos/Planidera_v2/` (PNG con transparencia, **1500×2000 px, todas sobre el mismo lienzo**: si se apilan tal cual quedan ensambladas, no hay que reubicarlas):

| Archivo | Contenido |
|---|---|
| `01_Vestido.png` | Cuerpo sin cabeza: capa de hombros, torso, soga y falda de raíces (una sola pieza) |
| `02_Capucha.png` | Capucha con el rostro vacío y la capa del cuello |
| `03_Guadana_y_brazo.png` | Guadaña completa con la mano que la sostiene y la manga |
| `04_Farol_y_brazo.png` | Farol con la mano que lo sostiene y la manga |
| `Planidera_v2_ensamblada_prueba.png` | Las cuatro apiladas, solo para ver el resultado. No va al juego |

Orden de apilado de la imagen de prueba (de atrás hacia adelante): vestido, capucha, guadaña, farol. Se ve bien, pero falta confirmar con Tamara si la guadaña va delante o detrás del vestido.

## Qué hay que hacer

### 1. Arte (Tamara o quien arme el PSD)
1. Armar `Arte/Enemigos/Planidera.psd` nuevo con una capa por pieza, **nombres sin acentos y exactos**: `Vestido`, `Capucha`, `Guadana`, `Farol`. (Si las nombra distinto hay que cambiar el script del paso 3.)
2. Revisar los bordes donde se encuentran las piezas (cuello/capucha, hombro/manga, mano/guadaña) por si se ve un corte al rotar.
3. Los píxeles vacíos del lienzo son muchos: **recortar el lienzo** a un tamaño razonable (el personaje ocupa unos 1150×1900 px; con 1500×2000 pesa de más). Si se recorta, recortar las cuatro capas igual.
4. Exportar a `Assets/_Project/Sprites/Planidera.psb` (reemplaza al actual; mismo nombre para no perder las referencias). Git LFS lo toma solo.
5. Opcional pero recomendado: un retrato 128×128 para la ficha del enemigo.

### 2. Unity: reemplazar el PSB
Al sobrescribir el `.psb`, **conservar el `.meta`** (misma GUID) para que el prefab no pierda el vínculo. Después de importar, el prefab viejo va a quedar con huesos y sprites que ya no existen: se rehace con el script del paso 3.

### 3. Unity: rehacer el rig (`Assets/_Project/Editor/PlanideraRig.cs`)
El script actual arma 6 huesos para las capas viejas (`Piernas`, `Torso`, `Cabeza`, `Brazo-Der`, `Farol`, `Brazo-Izq`). Con el diseño nuevo las partes son 4, así que hay que reescribirlo:

- Huesos propuestos: `H_Vestido` (raíz, flota), `H_Capucha` (hija del vestido, pivote en el cuello), `H_Guadana` (hija del vestido, pivote en la mano que la sostiene), `H_Farol` (hija del vestido, pivote en la mano del farol; que el farol cuelgue y se balancee).
- Cambiar `Doc` (alto del lienzo del PSB: hoy 800) y las coordenadas de cada hueso al tamaño final del lienzo; las posiciones de los pivotes se leen de las imágenes (la guadaña la agarra una mano en la mitad izquierda del lienzo; el farol cuelga en el centro-derecha).
- Rehacer los clips `Idle`, `Ataque`, `Danio` (hoy mueven `H_Torso`, `H_Brazo_Der`, etc.). Ideas: **Idle** flota y el farol se balancea a contratiempo; **Ataque** la guadaña se levanta y baja en tajo (es un arma, cambia mucho respecto al farol que se descargaba); **Daño** se encoge y la capucha se echa atrás.
- Ejecutar `Herramientas → Rig de La Plañidera`. Eso también deja la ficha (`Planidera.asset`) y la segunda pelea del Bosque Profundo como están: **no cambian stats ni habilidades**.
- Actualizar `AnimacionesPorPoses.cs`, el bloque `Planidera` (clips `Planidera_Lamento` y `Planidera_Mirada`): usa los huesos viejos (`H_Torso`, `H_Cabeza`, `H_Brazo_Der`, `H_Brazo_Izq`, `H_Farol`). Hay que pasar cada curva a los huesos nuevos y regenerar con `Herramientas → Animaciones → Generar las que faltan`.
- Revisar `IntegrarArte.cs` líneas ~148 y ~741 (referencias al prefab; deberían seguir andando).

### 4. Verificación
- Tests EditMode (`AnimationDataTests` comprueba que cada clip del combatiente existe y que los estados del Animator tienen su clip). Deben seguir en 102 verdes.
- Probar en Play la pelea 2 del Bosque Profundo: tamaño en pantalla (la escala hoy es 0,8 y posición `(6, -0.45, 4)`), que mire a la izquierda como el resto de los enemigos, y que `Lamento`, `Mirada`, ataque y daño se vean bien. La guadaña es larga: ojo con que no se salga del encuadre ni tape el panel del enemigo.
- Capturar una imagen y compararla con `Planidera_v2_ensamblada_prueba.png`.

### 5. Documentación
- Cuando esté integrado, actualizar `docs/LISTA_ASSETS.md` (enemigo del Bosque Profundo ya no falta, hoy figura como "Falta") y `Arte/README.md` (agregar `Planidera_v2/` al árbol).
- Borrar `Arte/Enemigos/Planidera_v2/Planidera_v2_ensamblada_prueba.png` si el PSD final la reemplaza.

## Pendiente de decidir
- ¿Guadaña delante o detrás del vestido? (afecta el orden de capas del rig).
- ¿Se aprovecha la guadaña para una habilidad nueva de la Plañidera o se mantienen `Lamento` y `Mirada Vacía`? Por ahora **no se cambia nada del combate**.
