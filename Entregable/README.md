# La Cripta del Bosque: entrega final

**Materia:** Diseño y Animación 2D (UAI)
**Grupo:** Tamara D'Angelo y Alejo Warner
**Motor:** Unity 6000.3.14f1, URP 2D, 2D Animation y PSD Importer

Juego por turnos de exploración y combate. Dos héroes, el Arponero y el Mangual, cruzan el Bosque, el Bosque Profundo y la Cripta hasta enfrentar al Señor de la Cripta. El arte es un collage fotográfico pasado por filtros.

## Qué hay en esta carpeta

| Archivo | Qué es |
|---|---|
| `Video_Demo_Gameplay.mp4` | Demo de 1:15, 1920×1080 a 30 fps, grabada desde el juego con Unity Recorder. |
| `Laminas/` | Nueve láminas en 4K con todos los assets 2D. |
| `Creditos/` | Autores y licencias de las fotos del collage y de las tipografías. |

## El video, paso a paso

1. Menú principal: el cursor pasa por los botones y abre las opciones.
2. Nueva partida en el Bosque. El grupo camina con parallax de cuatro capas.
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
| 03 Bocetos | Conceptos de enemigos explorados antes del diseño final. |
| 04 Escenarios | Las tres zonas armadas y la sala de pelea de la Cripta. |
| 05 Capas del escenario | Las cuatro capas de parallax por separado (Bosque Profundo). |
| 06 Objetos | Cofre, altar y fogata en sus dos estados, iconos del mapa y el fuego animado. |
| 07 Interfaz | Kit de UI: botones en 4 estados, paneles, barras, deslizador, casilla y marcadores. |
| 08 Pantallas | Menú, logo, victoria, derrota y retratos de enemigos. |

## Animación

- Los personajes son PSB rigueados por partes, con un hueso por pieza (2D Animation).
- Cada personaje tiene clips de reposo, ataque y daño en el Animator.
- El game feel en combate suma destello blanco, sacudida de cámara, números de daño flotantes, partículas de fuego y transiciones con fundido.

## Controles

| Acción | Tecla |
|---|---|
| Caminar | A / D |
| Usar cofre, altar o fogata | E |
| Habilidades | 1 a 6, después clic sobre el objetivo |
| Pausa | Esc |

## Proyecto y build

El repositorio es github.com/alewar2783-cell/Final2D. Los pasos para compilar están en `docs/BUILD.md`. Los archivos fuente de arte (PSD) están en `Arte/`.

## Licencias

Los fondos y los enemigos son collages con fotos de Wikimedia Commons bajo CC0, CC BY y CC BY-SA. Las obras derivadas de fotos CC BY-SA se comparten bajo la misma licencia. Autores y enlaces en `Creditos/`. Las tipografías son Cinzel y Lora, ambas bajo SIL Open Font License.
