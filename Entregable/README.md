# La Cripta del Bosque: entrega final

**Materia:** Diseño y Animación 2D (UAI)
**Autor:** Alejo Nicolas Warner
**Motor:** Unity 6000.3.14f1, URP 2D, 2D Animation y PSD Importer

Juego por turnos de exploración y combate. Dos héroes, el Arponero y el Mangual, cruzan el Bosque, el Bosque Profundo y la Cripta hasta enfrentar al Señor de la Cripta. El arte es un collage fotográfico pasado por filtros.

## Qué hay en esta carpeta

| Archivo | Qué es |
|---|---|
| `Juego_WebGL/` | El juego completo para jugar en el navegador (build WebGL). Ver "Jugar en el navegador". |
| `Video_Demo_Gameplay.mp4` | Demo de 1:08, 1920×1080 a 30 fps, grabada desde el juego con Unity Recorder. |
| `Laminas/` | Ocho láminas en 4K con todos los assets 2D, en PNG. |
| `Laminas/PSD/` | Las mismas láminas en PSD: un grupo por asset, con la caja, la imagen y el epígrafe en capas separadas, y las sombras como estilos de capa. |
| `PSD/` | Todos los archivos fuente en PSD, con sus capas, ajustes y estilos. Ver `PSD/LEEME.md`. |
| `Creditos/` | Autores y licencias de las fotos del collage y de las tipografías. |

## El video, paso a paso

1. Menú principal: el cursor pasa por los botones y abre las opciones.
2. Nueva partida en el Bosque. El grupo camina con parallax: cielo, plano medio, suelo y primer plano se mueven a distinta velocidad.
3. Cofre: se abre y entrega el botín.
4. Primera pelea contra el Ciervo Hueco. Se ve la transición a la sala, el turno, la selección de habilidad y objetivo, y la reacción al daño (destello, sacudida y número flotante).
5. Altar en el Bosque Profundo.
6. Segunda pelea, contra el Ciervo Hueco y la Plañidera.
7. Fogata para descansar, y el menú de pausa.
8. Entrada a la Cripta y pelea contra el jefe. Termina en la pantalla de victoria.

Para que entre en un minuto, la demo baja la vida de los enemigos. El resto del juego es el mismo que el de la build.

## Láminas

| Lámina | Contenido |
|---|---|
| 00 Portada | Logo, fondo del menú y equipo. |
| 01 Héroes | Arponero y Mangual con retratos y los 12 iconos de habilidad. |
| 02 Enemigos | Ciervo Hueco, Plañidera y Señor de la Cripta. |
| 03 Escenarios | Las tres zonas armadas y la sala de pelea de la Cripta. |
| 04 Capas del escenario | Las cuatro capas de parallax por separado (Bosque Profundo). |
| 05 Objetos | Cofre, altar y fogata en sus dos estados, iconos del mapa y el fuego animado. |
| 06 Interfaz | Kit de UI: botones en 4 estados, paneles, barras, deslizador, casilla y marcadores. |
| 07 Pantallas | Menú, logo, victoria, derrota y retratos de enemigos. |

## Animación y game feel

- **Parallax**: cada zona tiene cuatro capas que se mueven a distinta velocidad. Cada capa se repite alternando copias en espejo, así no se ve la costura. Al pasar de una zona a la siguiente, los fondos se funden en lugar de cortarse.
- **Menú principal**: entrada con fundido, el fondo respira y sigue un poco al mouse, niebla, brasas que suben y la puerta de la cripta titilando. Un rombo de cobre marca el botón activo. Los botones tienen texto dorado con degradado y, al pasar el mouse, un halo de fuego, un destello que cruza la placa y chispas que suben.
- **Mapa**: el marcador se apaga y aparece en la casilla nueva con un pequeño golpe, y respira mientras el grupo está quieto.
- **Números de daño** en Cinzel, la tipografía del juego, con contorno grueso, degradado, sombra y un brillo del color del golpe. El crítico sale más grande y con el cartel ¡CRÍTICO!.
- **Fondos del bosque**: los recortes tienen los huecos tapados y un contorno de tinta más fino, para que el trazo marque la silueta y no cada agujero.
- **Aros del piso** (turno y objetivo) detrás del panel y de las barras, para que no tapen la interfaz.

- Los personajes son PSB rigueados por partes, con un hueso por pieza (2D Animation). El Ciervo Hueco v2 (postura encorvada) tiene 20 huesos.
- Cada personaje tiene clips de reposo, ataque y daño en el Animator.
- El game feel en combate suma destello blanco, sacudida de cámara, números de daño flotantes, partículas de fuego y transiciones con fundido.

## Controles

| Acción | Tecla |
|---|---|
| Caminar | A / D |
| Usar cofre, altar o fogata | E |
| Habilidades | 1 a 6, después clic sobre el objetivo |
| Pausa | Esc |

## Jugar en el navegador

`Juego_WebGL/` es la build WebGL del juego completo (sin la vida reducida de la demo). Se abre con `index.html`, pero **el navegador no la carga con doble clic** (desde `file://` bloquea los archivos del juego): hay que servirla.

- **En la computadora:** abrir una terminal dentro de `Juego_WebGL/` y correr `python -m http.server 8000`. Después entrar a `http://localhost:8000` en Chrome, Edge o Firefox.
- **En internet:** subir la carpeta entera a itch.io (proyecto HTML, como .zip) o a GitHub Pages. Está comprimida con Gzip y trae descompresión de respaldo, así que funciona sin configurar el servidor.
- Google Drive no sirve para jugarla: solo guarda los archivos.

## Proyecto y build

El repositorio es github.com/alewar2783-cell/Final2D. Los pasos para compilar están en `docs/BUILD.md`. La build WebGL se rehace con **Herramientas → Build WebGL** en el Editor. Los archivos fuente de arte (PSD) están en `Arte/`.

## Licencias

Los fondos y los enemigos son collages con fotos de Wikimedia Commons bajo CC0, CC BY y CC BY-SA. Las obras derivadas de fotos CC BY-SA se comparten bajo la misma licencia. Autores y enlaces en `Creditos/`. Las tipografías son Cinzel y Lora, ambas bajo SIL Open Font License.
