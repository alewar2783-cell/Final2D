# Archivos PSD

Todos los PSD de la entrega, con sus capas, grupos, ajustes y estilos tal como se trabajaron. Se abren en Photoshop o Affinity.

| Carpeta | Archivos | Qué tienen |
|---|---|---|
| `0_Parcial/` | Parcial Diseño y Animacion 2D.psd | La escena del parcial (385 capas), base de la cripta y de varios recortes. |
| `1_Personajes/` | Arponero.psd, Mangual.psd | Los héroes separados por partes para el rig: cabeza, torso, capa, brazos con el arma y piernas. |
| `2_Enemigos/` | CiervoHueco.psd, Planidera.psd, SenorDeLaCripta.psd, CiervoHueco_v2_piezas/ | Enemigos. El Ciervo Hueco tiene 107 capas en 16 grupos, con ajustes de color por pieza y trazo de tinta como estilo de capa. La segunda versión del Ciervo (postura encorvada, la que usa el juego) está en `CiervoHueco_v2_piezas/`: las 20 piezas recortadas, la hoja original, el ensamblado de prueba y las poses en Unity. Su PSB rigueado está en `6_Rigs_Unity/CiervoHueco.psb`. |
| `2_Enemigos/Bocetos/` | 6 conceptos | Las variantes que se exploraron antes de elegir los enemigos. |
| `3_Fondos/` | Bosque, BosqueProfundo, Cripta, SalaCripta | Collages de 52 a 66 capas, armados en los grupos Cielo, Plano medio, Suelo y Primer plano, que son las capas del parallax en el juego. |
| `4_Objetos/` | Cofre, Altar, Fogata | Cada objeto con sus dos estados (sin usar y usado) en grupos, y de 86 a 131 capas por material: madera, hierro, latón, piedra, fuego. |
| `5_Interfaz/` | Kit_UI, HUD_Combate, Menu_Principal, Pausa_Opciones | Toda la interfaz: botones en sus cuatro estados, paneles, barras, iconos, retratos y pantallas. Kit_UI tiene 522 capas. |
| `6_Rigs_Unity/` | PSB importados en Unity | Los mismos personajes como PSB, con huesos y pesos de 2D Animation. |

## Qué se puede ver y tocar en las capas

- **Capas de ajuste editables**: Tono/Saturación y Curvas, recortadas a cada foto o grupo. Están nombradas con lo que corrigen, por ejemplo "Tono/Saturación (metal del escudo)" o "Curvas (contraste)".
- **Estilos de capa**: el trazo grueso de tinta alrededor de cada pieza, sombras y resplandores (fuego, runas del altar, botones iluminados).
- **Modos de fusión**: Multiplicar para sombras y manchas, Trama para luces, Superponer y Luz suave para texturas.
- **Nombres de capa y grupos** en español, por pieza y por material. Las fotos se llaman "Foto: …" e indican de dónde salen; los créditos están en `../Creditos/`.

Sobre los filtros: el posterizado de las fotos (filtro *Recortes*) se aplicó sobre cada capa "Foto: …", así que queda en los píxeles y no como filtro inteligente. Lo que se puede editar es lo que va encima: los ajustes de color, los estilos y las máscaras.
