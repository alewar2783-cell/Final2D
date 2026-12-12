# Diseño: juego 2D por turnos (estilo Darkest Dungeon)

Estado: aprobado. Fecha: 2026-12-12. Proyecto final de Diseño y Animación 2D. Lo marcado con **(propuesta)** lo definió Claude y se puede cambiar.

## Intención

Un juego corto, propio, inspirado en Darkest Dungeon, que luzca sobre todo la animación 2D: un grupo de 2 héroes avanza hacia la derecha por un solo nivel con tres zonas, pelea por turnos y termina contra un jefe.

## Objetivos

- Animaciones muy pulidas, con buena sensación de impacto.
- Un nivel jugable de principio a fin: **Bosque → Bosque Profundo → Cripta**.
- Menú principal, pausa, guardado y tutorial funcionando, con arte provisorio.
- Que el arte definitivo se pueda reemplazar sin tocar código.

## No objetivos

Estrés, inventario, mejoras permanentes, posiciones en la fila, más de 2 héroes, mapas aleatorios, mando.

## Anti-objetivos

Que funcione pero se vea rígido; que haya que editar código para cambiar un número o un dibujo; que se pierda el progreso al cerrar el juego.

## Restricciones

- Unity 6000.3.14f1, URP 2D, Input System nuevo, resolución de referencia 1920×1080.
- Un compañero hace el arte en Photoshop ([lista](../../LISTA_ASSETS.md)). Mientras tanto se usan placeholders.
- Solo `GameManager` cambia `Time.timeScale` (incluye pausas de impacto).
- El combate simulado actual (`FakeCombatController`) se reemplaza.
- Entrega: jueves (la fecha no condiciona el alcance).

## Enfoques considerados

- **A. Una sola escena (elegido).** Las zonas van en fila; la pelea ocurre donde está el grupo. Sin cargas, cumple "un solo nivel", reutiliza escena y menús. Contra: la escena es difícil de fusionar entre dos personas.
- **B. Una escena por zona.** Más ordenado en equipo, pero con cargas y traspaso de estado. Descartado porque el compañero trabaja en Photoshop, no en la escena.

## Recorrido

- El grupo camina junto con A/D o las flechas. La cámara lo sigue.
- A la izquierda se puede volver hasta el inicio del nivel; lo ya resuelto no se repite.
- Los encuentros arrancan al llegar a su punto. Los objetos se usan con E o clic.

| Zona | Contenido (propuesta) |
|---|---|
| Bosque | sin peleas: caminar y cofre |
| Bosque Profundo | pelea de 1 enemigo · altar · pelea de 2 |
| Cripta | fogata · jefe |

- Enemigo común: **uno solo**, aparece únicamente en el Bosque Profundo.
- Jefe: el demonio alado.
- Victoria: derrotar al jefe.

## Combate

- Por **rondas**: cada personaje vivo actúa una vez, en orden de velocidad (empate: héroes primero).
- En el turno de un héroe se elige habilidad (clic o teclas 1 a 6) y luego objetivo. No hay huida.
- Estadísticas **(propuesta, ya se muestran en el HUD)**: vida, velocidad, precisión, crítico, daño (mínimo-máximo), protección.
- Enemigo común: un ataque a un héroe al azar. Jefe: garra (un héroe) y barrido de alas (ambos).

### Habilidades: 6 por héroe, cada una con su animación **(nombres y efectos: propuesta)**

| # | Héroe del arpón | Héroe del mangual |
|---|---|---|
| 1 | Estocada: daño a uno | Golpe: daño a uno |
| 2 | Lanzar arpón: daño alto, menor precisión | Torbellino: daño bajo a todos |
| 3 | Frasco venenoso: daño por ronda | Aplastar: daño y aturde 1 turno |
| 4 | Vendaje: cura a un héroe | Grito de guerra: sube el daño de ambos |
| 5 | Frasco explosivo: daño a todos | Guardia: recibe los ataques y reduce daño |
| 6 | Marcar presa: el objetivo recibe más daño | Segundo aliento: se cura |

Las habilidades más fuertes (2, 3, 5 y 6, según el caso) pueden tener espera de algunas rondas; lo ajusta quien construya.

## Antorcha **(valores: propuesta)**

Empieza en 100 y baja al avanzar hacia terreno nuevo (no al retroceder). Por debajo de 50 los enemigos hacen +15% de daño; por debajo de 25, +30%. La restauran cofres (+25) y fogatas (100).

## Interactuables (un solo uso cada uno)

- **Cofre:** cura 25% a los héroes vivos.
- **Altar:** opcional. 70%: +20% de daño hasta salir de la zona; 30%: ambos pierden 20% de vida (no mata).
- **Fogata:** levanta al héroe caído, cura todo y rellena la antorcha. Hay **una sola**, antes del jefe.

## Derrota y guardado

- Un héroe sin vida queda fuera hasta la próxima fogata.
- Si caen los dos: pantalla de derrota; "Reintentar" vuelve al inicio de la zona con el estado que tenía al entrar.
- **(propuesta)** Guardado automático en un solo espacio: al entrar en una zona y al resolver cada pelea u objeto. Cerrar en medio de una pelea la reinicia. Después de una derrota, "Continuar" carga el inicio de esa zona.

## Pantallas (todo con placeholders)

- **Menú:** Continuar (deshabilitado sin partida guardada) · Nueva Partida (pide confirmación si va a borrar una) · Configuración · Salir.
- **Pausa (Esc):** Volver al Juego · Opciones · Tutorial · Volver al Menú · Salir al Escritorio.
- **Tutorial:** ventana encima del juego con 3 páginas (moverse, combatir, antorcha y objetos). No recarga ni borra nada.
- **Configuración / Opciones:** el mismo panel: volumen de música y efectos, pantalla completa.
- **HUD:** el actual, ampliado a **6** espacios de habilidad, con la antorcha y el mapa del nivel.

## Animación y sensación de impacto

- Héroes: reposo, caminar, 6 habilidades, recibir daño, muerte. Enemigo común: reposo, ataque, daño, muerte. Jefe: reposo, 2 ataques, daño, muerte.
- Al atacar: zoom, fondo oscurecido, desplazamiento hacia el objetivo, pausa de impacto breve, temblor, destello y número flotante.
- Fondos en capas con paralaje.
- Huesos y pesos se ajustan en el Editor por una persona, con guía de Claude. Las secuencias y efectos son por código.

## Datos

Héroes, enemigos, habilidades y encuentros son `ScriptableObject` editables en Unity.

## Orden de construcción

Cada etapa termina en algo que se puede probar y tiene su propio plan.

1. Menú, pausa, opciones y tutorial con placeholders.
2. Una pelea completa en la escena actual de la cripta (rondas, 6 habilidades, HUD).
3. Caminar, tres zonas, encuentros, antorcha e interactuables.
4. Guardado, derrota y victoria.
5. Animaciones, efectos y arte definitivo.

## Queda a criterio de quien construya

Valores numéricos, esperas de habilidades, organización del código, aspecto de los placeholders y textos del tutorial.
