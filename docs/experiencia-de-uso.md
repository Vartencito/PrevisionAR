# Experiencia de uso: reglas y límites medibles

Pedido del responsable (14/12/2026): el haber caja obliga a subir y bajar por toda la página para ver un detalle, y es
una tarea que el previsionalista **repite con cada cliente**. Este documento fija cómo tienen que ser las pantallas y
los PDF del programa, con límites que se **miden**, para que el diseño no dependa del gusto de cada cambio.

Lo aplican el comando `/revisar-experiencia` (mide y propone) y el agente `disenador-ux-ui` (diseña). Las reglas
generales de estilo (paleta, letra, accesibilidad, sin paquetes externos) siguen en ese agente.

## Para quién y para qué

- **Usuario:** abogado previsionalista, en la PC del estudio (notebook de 1366 × 768 o monitor de 1920 × 1080),
  muchas veces con el PRPA impreso al lado.
- **Tarea típica:** cargar el PRPA → ver si lo que liquidó ANSES está bien (haber caja) → reajustar → imprimir.
  Lo hace decenas de veces por semana: cada desplazamiento o clic de más se paga muchas veces.
- **Lo que busca en la pantalla:** primero "¿coincide con ANSES o no?", después "¿dónde está la diferencia?" y recién
  al final el mes por mes.

## Principios

1. **El resultado primero.** Apenas se calcula, el resultado principal (cada valor del PRPA contra el del programa,
   con "Coincide" o la diferencia) se ve sin desplazarse y queda a mano mientras se mira el detalle.
2. **Las diferencias, arriba y destacadas.** Lo que no coincide aparece antes y más marcado que lo que coincide
   (con texto o ícono, no solo color). Lo que coincide se puede resumir en una línea.
3. **Detalle a pedido.** Las tablas largas (120 remuneraciones, haber mes a mes, criterios a validar) van cerradas o
   en pestañas, con un resumen de una línea ("120 meses · 74 con tope · coincide con ANSES"). Se abren con un clic.
4. **Cualquier detalle a un clic.** Un índice fijo ("Ir a: Resultado · Promedio · PC y PAP · Haber al pago ·
   Reajuste") lleva a cada parte. Al volver, el resultado sigue donde estaba.
5. **Entrada y resultado lado a lado** en pantallas anchas (desde 1280 px): los datos a la izquierda, el resultado a
   la derecha y fijo. En pantallas angostas se apilan.
6. **Pasos en el orden del trabajo.** 1 Cargar el PRPA · 2 Revisar lo leído · 3 Comparar con ANSES · 4 Reajustar.
   Cada paso dice si está completo, y el siguiente se ofrece solo cuando el anterior terminó.
7. **No pedir lo que ya se puede leer.** Si el dato está en el PRPA, se completa solo y se marca "leído del PRPA";
   el abogado solo corrige.
8. **Teclado.** Enter en un campo calcula. El foco va al resultado después de calcular. Nada exige el mouse.
9. **Los números se comparan con la vista.** Importes alineados a la derecha con `tabular-nums`, mismas columnas y
   mismo orden que el PRPA, y los nombres de los conceptos como los escribe ANSES.

## Límites que se miden (pantalla)

Se miden con `herramientas/medir_pantalla.js` en el navegador del programa, a **1366 × 768**, con el caso de ejemplo
calculado y todo lo desplegable cerrado.

| # | Qué | Límite |
|---|---|---|
| P1 | Desplazamiento hasta ver el resultado principal (`data-resultado-principal`) después de calcular | 0: se ve en la primera pantalla o queda fijo |
| P2 | Alto de la página con todo cerrado | ≤ 3 pantallas |
| P3 | Tablas de más de 20 filas abiertas sin pedirlo | 0 |
| P4 | Clics para llegar a cualquier anexo o tabla de detalle | ≤ 1 (desde el índice) |
| P5 | Secciones (`h2`) sin entrada en el índice | 0 |
| P6 | Ancho: sin barra de desplazamiento horizontal a 1366 px | 0 |

## Límites que se miden (PDF impreso)

Se mide el PDF que guarda el navegador con "Imprimir informe o guardar como PDF" (A4 vertical), contando páginas con
`herramientas/contar_paginas_pdf.ps1` y mirándolas.

| # | Qué | Límite |
|---|---|---|
| I1 | La primera hoja tiene el resumen completo: datos del caso, cada valor contra ANSES y el veredicto | 1 hoja |
| I2 | Cada anexo empieza en hoja nueva, con su título y número | siempre |
| I3 | Las 120 remuneraciones | ≤ 3 hojas (letra de 9 pt, 2 bloques por hoja si hace falta) |
| I4 | Filas cortadas entre dos hojas | 0; el encabezado de la tabla se repite en cada hoja |
| I5 | Botones, campos, menús o textos de ayuda de pantalla en el PDF | 0 (`.solo-pantalla`) |
| I6 | Se lee en blanco y negro | sí: nada depende del color |

El **Excel** sigue reglas más simples: una hoja "Resumen" primero, encabezados fijos, columnas con ancho y formato de
número. El **CSV** no tiene reglas de diseño.

## Cómo se aplica

- Antes de cambiar una pantalla o el informe: `/revisar-experiencia <pantalla>` mide, compara con estos límites y pide
  la propuesta al agente `disenador-ux-ui`.
- Después del cambio se vuelve a medir y los números van al PR ("antes 9,4 pantallas → después 2,6").
- Para que la medición encuentre las partes, el marcado usa estos atributos: `data-resultado-principal` en el bloque
  del resultado, `data-indice` en el índice de la página y `data-detalle` en cada tabla o anexo largo.

## Mediciones

### Control del detalle del beneficio ("haber caja"), 14/12/2026

Caso de prueba ficticio de 120 meses, control y promedio calculados, 1366 × 768.

| Límite | Antes | Después | Meta |
|--------|-------|---------|------|
| P1 Desplazamiento hasta el resultado | sin marcar | 0 cuando se abre un PRPA (la tabla "PRPA y programa" va en el paso 2, arriba de los datos); con datos pegados a mano no hay tabla | 0 |
| P2 Alto de la página | 18,1 pantallas | 9,8 pantallas | ≤ 3 |
| P3 Tablas largas abiertas | 1 (120 meses) | 0 | 0 |
| P4 Índice | no | sí, fijo debajo del menú | sí |
| P5 Secciones sin entrada en el índice | todas | 0 | 0 |
| P6 Desplazamiento horizontal | sí (2882 px, tabla del reajuste) | no | no |

Qué cambió: índice fijo; pasos 1 (abrir el PRPA), 2 (resultado) y 3 (datos, plegados una vez controlado, salvo errores);
la tabla de 120 meses cerrada en pantalla y completa al imprimir; las tablas anchas del reajuste se desplazan dentro de
su caja. **Sin cumplir todavía:** P2 (9,8 > 3; lo que queda son los anexos, el haber al pago y el reajuste, que van
abiertos).

### Informe impreso del haber caja, 14/12/2026

"Antes": el PDF que imprimió el responsable con v0.6.4 (caso real, no está en el repo), contado con
`herramientas/contar_paginas_pdf.ps1`. "Después": una copia del mismo informe con importes ficticios, impresa con Edge
(`--print-to-pdf`) y la hoja de estilos nueva.

| Límite | Antes (v0.6.4, 14 hojas) | Después | Meta |
|--------|--------------------------|---------|------|
| I1 Primera hoja | solo la tabla "2. Resultado", sin datos del caso; el resumen en la hoja 2 | resumen, comparación con el PRPA y resultados en la hoja 1; los parámetros y los criterios siguen en la 2 | 1 hoja |
| I2 Anexos en hoja nueva | sí | sí | siempre |
| I3 Las 120 remuneraciones | 3 hojas (Anexo II); el Anexo IV en 4 hojas (los tramos repetidos en cada fila) | Anexo IV en 3 hojas (los tramos se dicen una vez; letra de 9 pt) | ≤ 3 |
| I4 Filas cortadas | 0 | 0 | 0 |
| I5 Partes de pantalla | 0 (la fecha y la dirección "127.0.0.1" las agrega el navegador: se quitan desmarcando "Encabezados y pies de página") | igual | 0 |
| I6 Blanco y negro | sí | sí | sí |

También: "(deducido)" va una vez en el encabezado y no en las 120 filas, y las líneas de intereses con neto cero no
se imprimen (una nota dice cuántas son).
