# Lista de arte para el juego

Juego 2D por turnos al estilo Darkest Dungeon, con tres zonas: **Bosque**, **Bosque Profundo** y **Cripta**.
Mientras el arte no esté, programamos con placeholders; cada asset reemplaza al suyo cuando llegue.

## Cómo exportar desde Photoshop

- **Personajes y enemigos:** `.psb` (Guardar como → *Formato de documento grande*). RGB, 8 bits, fondo transparente.
- **Todo lo demás:** `.png` con transparencia (los fondos lejanos pueden ser opacos).
- **Tamaño real:** el juego es 1920×1080 y 1 píxel del arte es aproximadamente 1 píxel en pantalla.
- **Antes de exportar:** rasterizar efectos de capa y aplicar las capas de ajuste (conservar aparte el original editable en `Arte/`).
- **Capas de personajes:** una parte del cuerpo por capa, con estos nombres: `Cabeza`, `Torso`, `Brazo-Der-Arma`, `Brazo-Izq-Arma`, `Piernas`, `Capa`. Partes extra (alas, cola) en su propia capa.
- **Pintar lo que queda tapado** en hombros, cuello y cadera (unos 20 a 30 px de margen), para que no aparezcan huecos al mover los huesos.
- **Dirección:** los héroes miran a la derecha y los enemigos a la izquierda (o de frente, como el demonio).
- **Cambiar un personaje ya riggeado:** mantener el mismo tamaño de lienzo, los mismos nombres y la misma posición de las capas.
- **Dónde van:** `Assets/_Project/Sprites/` (lo que usa Unity) y `Arte/` (originales). Git LFS ya cubre PSD, PSB y PNG.

## 1. Personajes

Las animaciones se hacen en Unity con huesos: **no hace falta dibujar cuadro por cuadro**. Sí hacen falta las piezas separadas y, donde se indica, una pose o mano alternativa.

| Asset | Lienzo aprox. | Estado |
|---|---|---|
| Héroe del arpón | 600×600 | Ya está (revisar capas) |
| Héroe del mangual | 600×600 | Ya está (revisar capas) |
| Piezas alternativas por héroe para sus 6 habilidades (mano abierta, arma en otra posición, frasco, etc.). **Arponera: que se vea cómo lanza la poción** en *Veneno* y en la explosiva (daño a todos): brazo en pose de lanzamiento y el frasco en la mano | mismo lienzo | Falta |
| La Plañidera (enemigo del Bosque Profundo), rediseño con guadaña y farol: `Arte/Enemigos/Planidera.psd` (capas `Guadana`, `Vestido`, `Capucha`, `Farol`, de atrás hacia adelante; 575×925) exportado a `Sprites/Planidera.psb`, con rig y animaciones nuevas (`PlanideraRig.cs`) | 575×925 | Ya está |
| Jefe: demonio alado | 2000×2200 | Ya está |
| Ciervo Hueco v2 (rediseño por piezas, postura encorvada): PSB de 20 capas, rig y animaciones nuevas. Piezas y armado en `Arte/Enemigos/CiervoHueco_v2/` | 800×880 | Ya está |

Animaciones previstas (referencia, se hacen en Unity): héroes con reposo, caminar, 6 habilidades, recibir daño y muerte; enemigos con reposo, ataque, recibir daño y muerte.

## 2. Fondos (3 zonas)

Cada zona se arma en capas para dar profundidad al caminar. Todas deben **repetirse en horizontal sin que se note el corte**.

| Capa | Tamaño | Bosque | Bosque Profundo | Cripta |
|---|---|---|---|---|
| Cielo / fondo lejano | 1920×1080 | Ya está | Ya está | Ya está (pared) |
| Plano medio (árboles, columnas), transparente | 1920×1080 | Ya está | Ya está | Falta (opcional) |
| Suelo, transparente | 1920×340 | Ya está | Ya está | Ya está |
| Primer plano (ramas, rocas, cadenas), transparente | 1920×1080 | Ya está | Ya está | Falta (opcional) |

Además: 2 transiciones (Bosque → Bosque Profundo y Bosque Profundo → entrada de la Cripta), 1920×1080. Hay una (`Transicion.png`); falta confirmar cuál es y hacer la otra.

**Fondos de las salas de pelea:** en el Bosque y el Bosque Profundo la pelea se ve sobre el collage de la zona; la Cripta tiene su sala propia (`Sprites/Fondos/Sala_Cripta.png`, collage). Las fotos de `Sprites/Salas/` ya no se usan en el juego.

### Referencias para los fondos

Las fotos de referencia están en `Arte/Referencias/Fondos/` (una subcarpeta por zona; cada una con su `CREDITOS.md`).

- **Bosque y Bosque Profundo:** la idea principal son las **zonas con niebla**: troncos y pinos que se pierden en la bruma, con la profundidad marcada por capas más claras y desvaídas hacia el fondo. En el Bosque Profundo la niebla es más espesa y el follaje más oscuro y cerrado.
- **Cripta:** ya está bien encaminada y **no necesita referencia nueva**, pero las fotos de `Cripta/` se conservan por si más adelante hacen falta.
- Los fondos que hoy se ven en el juego (`Assets/_Project/Sprites/Salas/`) son provisorios y salen de estas fotos. Si se usan en la versión final, hay que dar crédito al autor (ver `CREDITOS.md`).

## 3. Objetos interactuables

| Asset | Estados | Tamaño aprox. |
|---|---|---|
| Cofre (curación) | cerrado, abierto (ya está) | 250×250 |
| Altar (mejora con riesgo) | activo, usado (ya está) | 300×400 |
| Fogata antes del jefe | apagada, encendida (ya está) | 300×250 |

## 4. Efectos (PNG sueltos o en tira horizontal)

**Falta todo.** Corte, golpe contundente, estocada o proyectil, veneno, explosión, marca sobre el enemigo, curación, mejora (buff), escudo, aturdimiento, y chispa o sangre de impacto. Entre 256×256 y 512×512 cada uno. Para la arponera, incluir el **frasco volando** de las pociones de veneno y explosiva.

## 5. Interfaz

| Asset | Cantidad | Tamaño aprox. |
|---|---|---|
| Icono de habilidad (6 por héroe) | 12 | 128×128 |
| Retrato de héroe | 2 | 256×256 |
| Retrato o icono de enemigo | 2 | 128×128 |
| Barra de vida: marco y relleno | 2 | 400×40 |
| Botón: normal, encima, presionado, deshabilitado | 4 | 500×110 |
| Panel para menú, pausa, opciones y tutorial (con bordes que se puedan estirar) | 1 | 512×512 |
| Deslizador y casilla para Opciones | 1 juego | 400×40 |
| Fondo del menú principal | 1 | 1920×1080 |
| Logo / título del juego | 1 | 1000×400 |
| Iconos del mapa: pelea, cofre, altar, fogata, jefe, posición actual | 6 | 96×96 |
| Marcadores: turno actual y objetivo seleccionado | 2 | 300×80 |
| Pantallas de victoria y derrota | 2 | 1920×1080 |
| Imágenes para el tutorial (opcional) | 3 | 800×450 |

**Ya está en el proyecto** (falta revisar): iconos de habilidad de los 2 héroes (12), retratos, barra de vida, botones, panel, deslizador y casilla, logo, fondo del menú, iconos del mapa, marcadores, pantallas de victoria y derrota, antorcha y panel de combate.

**Falta:** imágenes del tutorial (opcional) y confirmar que el panel de combate tenga **6 espacios de habilidad**.

## Orden de entrega sugerido

1. Plañidera v2: armar el PSD y exportar el `.psb`.
2. Piezas alternativas de los héroes para sus habilidades (empezando por el lanzamiento de pociones de la arponera).
3. Fondos finales de las salas de pelea (niebla en Bosque y Bosque Profundo).
4. Efectos de habilidad.
5. Segunda transición, retrato de la Plañidera y revisión del panel de combate con 6 espacios.

## Ya hecho por código (antes figuraba como pendiente)

- Animaciones de los dos héroes originales y del jefe final rehechas.
- Enemigos rebalanceados (el segundo y el tercero ahora tienen riesgo de perder) y con habilidades nuevas.
