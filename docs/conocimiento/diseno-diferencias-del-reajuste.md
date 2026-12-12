# Diseño del bloque "Haber reclamado y diferencias" (ficha R015)

Propuesta del agente `disenador-ux-ui` (2026-12-12). **No es código ni cambia lógica.** Sigue el estilo de
`diseno-pantalla-del-reajuste.md` y `diseno-pantalla-del-haber.md`. Los mensajes de falta ya escritos en
`Detalle/DiferenciasDelReajuste.cs` se reusan tal cual. Principio: **el programa no elige ningún criterio**.

## 1. Dónde va

Dentro de `Reajuste.razor`, **debajo** del `article.informe` del reajuste (no es un componente aparte: usa su promedio
reajustado). Si se arma el índice de la página: "6. Haber reclamado y diferencias". Recibe además el detalle controlado,
el `HaberAlPagoCalculado` del bloque del haber y la tabla de valores. Suma `_hayDiferencias` a la condición del botón
de imprimir.

## 2. Carga (`div.solo-pantalla`, `<section id="diferencias" aria-labelledby="titulo-diferencias">`)

`h2#titulo-diferencias`: **Haber reclamado y diferencias (opcional, ficha R015)**

`p.aviso`: "Versión de prueba, pendiente de validar por un previsionalista. Compara, mes a mes, el haber que debió
cobrar (con el promedio reajustado de arriba) con el que cobró (el cuadro de "Haber al pago y movilidad"). Cada
criterio lo elige usted. Calcula el capital: no incluye intereses ni aguinaldo. Usar datos ficticios."

**Vacío:** si falta algo de arriba, debajo del aviso un `p.nota` con el mismo texto de falta que da el cálculo (orden:
promedio reajustado, control del detalle, cuadro mes a mes, valores oficiales). El botón no se deshabilita.

**2.1 `fieldset` — `legend` "Haber máximo en el haber reclamado"** — tres radios, ninguno marcado:
- **Aplicarlo (como liquida ANSES)**
- **No aplicarlo**
- **Aplicarlo solo si la quita no supera el 15 %**

`p.nota` (por `aria-describedby`): "El haber máximo es el del art. 9, inc. 3, de la Ley 24.463. Si es confiscatorio
cuando quita más del 15 % es un criterio judicial ("Actis Caporale"): elija el que invoque en el escrito."

**2.2 `fieldset` — `legend` "Primer mes proporcional"** — dos radios **Sí** · **No**, ninguno marcado. Etiqueta del
grupo en la nota: `p.nota` con la fecha y los días, calculados de la fecha de solicitud del detalle:
- Si el cuadro empieza en el mes de la solicitud: "La solicitud es del [dato privado]: el primer mes (01/2026) pagaría
  26 de 30 días (mes de 30 días, a validar)."
- Si no: "El cuadro empieza en 02/2026 y la solicitud es del [dato privado]: aunque elija Sí, el primer mes va completo."
- Sin detalle controlado: "La fecha de solicitud sale del control del detalle de arriba (todavía no hecho)."

**2.3 Obra social** (sin fieldset): `label` "Obra social sobre la diferencia, en % (opcional):" + `input
type="number" min="0" max="100" step="0.01" inputmode="decimal"`, ancho chico, con sufijo visible "%". `p.nota`: "Vacío =
no se descuenta. Solo se descuenta de los meses con diferencia a favor."

**2.4** `p > button.principal` **Calcular las diferencias**. Errores debajo (sección 4).

## 3. Resultado (`<article class="informe" aria-labelledby="titulo-informe-diferencias">`)

**Encabezado:** `h2#titulo-informe-diferencias tabindex="-1"` **Haber reclamado y diferencias**; `p`: "Ficha R015 ·
Haber máximo: no aplicado · Primer mes: proporcional, 26/30 (solicitud [dato privado]) · Obra social: 6 %". Sin obra social:
"Obra social: no se descuenta". Sin proporcional: "Primer mes: completo".

**Avisos** (`div.aviso`, `role="status"`, antes de las tablas, solo los que correspondan):

| Cuándo | Texto exacto |
|---|---|
| Siempre | "Versión de prueba. Capital sin intereses ni aguinaldo: esos se calculan aparte." |
| `HayMesesNegativos` | "En 3 meses el haber reclamado es menor que el percibido (diferencia negativa, con signo −). Se restan del capital. Si se restan o se dejan en cero está consultado con el previsionalista (pregunta REA-18)." |
| `Aviso` (cuadro más corto) | "El cuadro de diferencias llega hasta 05/2026, más corto que el del haber percibido: " + el motivo tal cual |

**Haber reclamado del primer mes** (`h3` "Haber reclamado: primer mes") — `table.tabla.cuadro-del-mes`, `caption`
"Con el promedio reajustado ($ …, ficha R014)":

| Concepto (`th scope="row"`) | Importe |
|---|---|
| Prestación compensatoria (PC) reclamada | $ … |
| Prestación adicional por permanencia (PAP) reclamada | $ … |

`p.nota`: "La PBU es la misma que liquidó ANSES. PC y PAP recalculadas con la ficha R007 y movidas mes a mes con la
R013."

**Mes a mes** (`h3` "Diferencias mes a mes") — `table.tabla.cuadro-mensual.cuadro-de-diferencias`, `caption`
"Haberes antes de obra social. Importes en pesos." Columnas (`th scope="col"`), en este orden:

| # | Encabezado | Contenido (`td.numero` salvo Mes) |
|---|---|---|
| 1 | **Mes** | `th scope="row"`, 01/2026 |
| 2 | **Percibido** | haber de ANSES |
| 3 | **Reclamado sin tope** | |
| 4 | **Reclamado con tope** | |
| 5 | **Quita del tope** | "10,25 %" (2 decimales); 0 → "0,00 %" |
| 6 | **Reclamado elegido** | importe + marca escrita: " (tope)" si `TopeAplicado` y quita > 0; " (sin tope)" si no se aplicó y quita > 0; sin marca si quita = 0 |
| 7 | **Diferencia** | con signo siempre escrito: "+ [dato privado]" / "− 100.000,00" (signo menos U+2212) |
| 8 | **A pagar** | `DiferenciaAPagar`; en el mes proporcional, importe + " (26/30)". **Columna oculta** si ningún mes tiene proporcional |
| 9 | **Obra social** | "− [dato privado]"; meses negativos o sin descuento: "—". **Columna oculta** si no se escribió porcentaje |
| 10 | **Neto** | con signo, como Diferencia |

Fila de mes negativo: `tr.mes-negativo` (fondo de aviso) + el signo "−" escrito en Diferencia y Neto: no depende del
color. `tfoot > tr.total`: `th scope="row" colspan` hasta la columna anterior a Neto, texto **"Capital (suma de los
netos)"**, y en Neto el capital con signo. Notas bajo la tabla (`p.nota`): "La quita se muestra con 2 decimales; la
comparación con el 15 % usa todos." · "Cada importe se trunca a centavos (a validar)."

**Criterios a validar** (`section.a-validar`, igual que en R014): `h3` "Criterios todavía no confirmados por un
previsionalista", el párrafo de siempre y la lista `AValidar` del resultado tal cual.

**Pie**: "Herramienta de apoyo. No reemplaza el criterio profesional. No incluye intereses, aguinaldo, pagos a cuenta,
bonos ni prescripción."

## 4. Estados

| Estado | Texto | Clase |
|---|---|---|
| Faltas (promedio, detalle, cuadro, valores, criterio, proporcional) | Los de `DiferenciasDelReajuste.Falta`, tal cual | `p.error role="alert"` junto al botón |
| Obra social no numérica | "Escriba el porcentaje de obra social como número (por ejemplo, 6) o déjelo vacío." | ídem |
| Rechazo del motor (p. ej. más de 100 %) | El mensaje de la excepción tal cual | ídem |
| Cambia un campo del bloque, o se recalcula el reajuste o el haber de arriba | Se borra el resultado (como `Olvidar`) | — |
| Calculado | Foco al `h2` del informe | — |

## 5. Accesibilidad e impresión

- Radios en `fieldset`+`legend`, cada uno dentro de su `label`; el campo de % con `label` y `aria-describedby` a su nota.
- Marcas "(tope)", "(sin tope)", "(26/30)", signos "+"/"−" y "—" van escritos. Avisos `status`, errores `alert`.
- Se imprime solo el `article.informe`. 10 columnas en A4 vertical: con `.cuadro-de-diferencias` a 8,5 pt entran; el
  encabezado se repite por hoja y los renglones no se parten (reglas actuales de `.cuadro-mensual`).

## 6. CSS nuevo (en `wwwroot/app.css`, solo variables existentes)

```css
/* Diferencias (R015): mes con diferencia negativa; el signo "−" ya va escrito. */
.tabla tr.mes-negativo td,
.tabla tr.mes-negativo th {
    background: var(--aviso-fondo);
}

@media print {
    /* 10 columnas de importes en A4 vertical. */
    .cuadro-de-diferencias {
        font-size: 8.5pt;
    }
}
```

Todo lo demás se reusa (`fieldset`, `.nota`, `.aviso`, `.error`, `.a-validar`, `.informe`, `.tabla`, `.numero`,
`.total`, `.cuadro-del-mes`, `.cuadro-mensual`, `.solo-pantalla`). En impresión el fondo de aviso queda blanco; el signo
alcanza.

## 7. Para decidir (responsable)

1. **Columnas ocultas:** "A pagar" y "Obra social" se ocultan si no se usan. Alternativa: mostrarlas siempre con "—".
2. **Marca del tope:** solo cuando el tope cambió algo (quita > 0). Alternativa: "(con tope)"/"(sin tope)" en todos.
3. **Totales parciales:** el motor solo da el capital; no se suman en pantalla percibido ni diferencia (sería cálculo
   fuera del motor). Si el abogado los quiere en el papel, se agregan al motor.

## 8. Cómo comprobarlo cuando esté programado

1. CD-001: promedio, haber al pago con cuadro desde 01/2026, reajuste. Criterio "No aplicarlo", proporcional Sí
   ([dato privado]), obra social 6. El renglón 01/2026: A pagar [dato privado] (26/30), obra social − [dato privado], neto [dato privado] con el promedio del programa ([dato privado]). El caso 6 de R015 ([dato privado] y [dato privado]) usa los haberes del informe.
2. Sin elegir criterio o proporcional: error y no calcula. Obra social 150: mensaje del motor.
3. Con meses negativos: aviso REA-18, filas con fondo y signo "−", capital con signo.
4. Teclado, modo oscuro y Ctrl+P (10 columnas legibles, encabezado repetido).

## 9. Intereses (ficha R016)

Agregado del agente `disenador-ux-ui` (2026-12-12). Mismo principio: **nada marcado, todo lo elige el abogado**.

**Decisiones.** (a) **Tabla aparte** dentro del mismo `article.informe`, después de "Diferencias mes a mes" y antes de
los criterios a validar: la de diferencias ya tiene hasta 10 columnas a 8,5 pt; sumarle 4 la haría ilegible en A4
vertical. (b) **Botón propio**, no junto con las diferencias: el capital sirve solo, y cambiar la fecha de cierre (lo
más frecuente) no obliga a recalcular las diferencias.

**9.1 Carga** — `div.solo-pantalla` **dentro** del informe, debajo de la tabla de diferencias; se muestra solo con
diferencias calculadas. `h3#titulo-intereses`: **Intereses del retroactivo (opcional, ficha R016)**.
- `label` "Tasa de interés:" + `select`: "Elegir la tasa…" (valor vacío, elegida al entrar) · "Tasa pasiva promedio
  del BCRA (Com. 14290)". `p.nota` (`aria-describedby`), solo con la tasa elegida: "Fuente: BCRA, Comunicado 14290
  (porcentaje acumulado diario). El programa tiene datos hasta el 14/12/2026. Qué tasa corresponde lo fija la sentencia."
- `label` "Fecha de cierre de la liquidación:" + `input type="date"`, vacío. Con la tasa elegida, al lado,
  `button.secundario` **Usar el 14/12/2026** (último día con valor de la serie); sin tasa no se muestra.
- `p > button.principal` **Calcular los intereses**. Errores debajo (9.4).

**9.2 Resultado** — `section` con `h3#titulo-informe-intereses tabindex="-1"` **Intereses mes a mes**; `p`: "Ficha R016
· Tasa pasiva promedio del BCRA (Com. 14290) · Cierre: 31/10/2026 (valor de la serie: 27.671,4021)".
Avisos (`div.aviso role="status"`): siempre "Versión de prueba. Intereses simples sobre el neto de cada mes, desde el mes
siguiente al devengado." · si `Intereses` es null: "Falta al menos un valor de la serie (ver la columna Motivo): el
total de intereses no se calcula. Elija otra fecha de cierre o espere la actualización de la serie."

`table.tabla.cuadro-mensual`, `caption` "Importes en pesos. Tasa del período = variación de la serie entre el día
inicial y el cierre." Columnas: **Mes** (`th scope="row"`) · **Neto** (con signo, como en diferencias) · **Día
inicial** (31/01/2026) · **Valor de la serie** (4 decimales; "—" si falta) · **Tasa del período** ("14,9614 %"; "—"
si no gana) · **Intereses** ("[dato privado]"; "0,00" si no gana; "sin calcular" si falta el valor) · **Motivo** (el texto
del motor tal cual; vacío si gana). **Motivo se oculta** si ningún mes lo tiene. Fila sin calcular: `tr.mes-negativo`
(fondo de aviso) + "sin calcular" escrito.

Totales: `table.tabla.cuadro-del-mes`, `caption` "Totales", filas `th scope="row"`: **Capital (suma de los netos)** ·
**Intereses** · **Total (capital más intereses)**, en `tr.total`. Si falta un valor: Intereses y Total dicen "sin
calcular". Nota: "La tasa se trunca a 4 decimales en %; los intereses se redondean a centavos (a validar)."

**Ajustes de textos existentes cuando hay intereses calculados:** encabezado del informe suma "· Intereses: tasa pasiva
BCRA al 31/10/2026"; el aviso "Capital sin intereses ni aguinaldo: esos se calculan aparte" pasa a "Capital sin
aguinaldo. Los intereses, más abajo."; el pie pierde "intereses". El `p.aviso` de la carga (2) cambia "no incluye
intereses ni aguinaldo" por "los intereses se calculan aparte, abajo; no incluye aguinaldo".

**A validar:** misma `section.a-validar`; la lista de R016 va debajo de la de R015 con un `h4` "Intereses (R016)".

**9.4 Estados**

| Estado | Texto | Clase |
|---|---|---|
| Sin tasa | "Elija la tasa de interés." | `p.error role="alert"` |
| Sin fecha | "Escriba la fecha de cierre de la liquidación o use la sugerida." | ídem |
| Rechazo del motor | El mensaje de la excepción tal cual | ídem |
| Cambia la tasa o la fecha | Se borran los intereses (no las diferencias) | — |
| Cambia algo de diferencias, se recalculan, o el reajuste/haber de arriba | Se borran diferencias **e** intereses; la carga de intereses se oculta pero **conserva** tasa y fecha | — |
| Calculado | Foco al `h3` de intereses | — |

Impresión: la carga no se imprime; la tabla (7 columnas) va al tamaño normal de `.cuadro-mensual`. Sin CSS nuevo.

**Para decidir (responsable):** 1) botón aparte (propuesto) o calcular todo junto; 2) mostrar "Valor de la serie" por
mes (lo pide el criterio 1; alternativa: solo en el encabezado); 3) conservar tasa y fecha al recalcular diferencias
(propuesto) o vaciarlas; 4) textos ajustados del aviso y del pie de R015.

**Cómo comprobarlo:** CD-001 con el renglón de 01/2026 (neto [dato privado]), tasa pasiva, cierre 31/10/2026: tasa
14,9614 %, intereses [dato privado], total [dato privado]. Cierre 15/12/2026: "sin calcular" y total sin calcular. Sin tasa:
error. Cambiar la fecha: se borran solo los intereses. Teclado, modo oscuro y Ctrl+P.
