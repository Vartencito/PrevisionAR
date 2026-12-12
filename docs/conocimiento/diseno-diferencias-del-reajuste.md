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
