# Diseño de la parte "Reajuste" (ficha R014)

Propuesta del agente `disenador-ux-ui` (2026-12-12). **No es código ni cambia lógica**: dice qué ve el abogado, con qué
textos y estilos, para que quien programe la sección no tenga que inventar nada. Sigue el formato de
`diseno-pantalla-del-haber.md` y el paso 4 del ADR 0024 (reajuste con el índice que elige el abogado).

Regla que se presenta: **R014** (`ReajusteConCadenaDeIndices.Calcular`). Recibe la cadena de tramos (serie + último mes),
el mes de adquisición, el corte de decimales y las remuneraciones; devuelve, por mes, coeficiente, actualizada y tramos
usados, **o** el motivo por el que no se pudo. Rechaza la cadena inválida con un mensaje (`ArgumentException`).

Principio que manda en toda la sección: **el programa no elige el índice**. No hay cadena precargada, ni serie,
corte o tope marcados de antemano, ni botones del tipo "cadena recomendada" o "la del fallo X".

---

## 1. Dónde va

Componente propio `Components/Pages/Reajuste.razor` (como `HaberAlPagoYMovilidad.razor`), en Control del detalle
**después** de "Haber al pago y movilidad". Recibe de la página: las 120 remuneraciones ya leídas y el resultado del
promedio de R009 (actualizadas y promedio de ANSES), el tope de la sección del promedio con su cita, la fecha de
solicitud y un `AlCambiarElResultado` para el botón de imprimir (sumar `_hayReajuste` a la condición que ya tiene
`_hayHaber`).

Si se arma el índice de la página (diseño del haber, 2.0), se suma: "5. Reajuste".

---

## 2. Carga (dentro de `div.solo-pantalla`)

`<section id="reajuste" aria-labelledby="titulo-reajuste">`

Título (`h2#titulo-reajuste`): **Reajuste con los índices que elija (opcional, ficha R014)**

Aviso de entrada (`p.aviso`):

> Versión de prueba, pendiente de validar por un previsionalista. Qué índice usar en cada período es criterio del
> abogado según la jurisprudencia que invoque: el programa no lo elige ni lo recomienda. Toma las 120 remuneraciones
> del PRPA leídas en el promedio de arriba, las actualiza con la cadena que usted arme y compara el promedio con el de
> ANSES. Usar datos ficticios.

### 2.1 `fieldset` — `legend`: **Mes de adquisición**

| Etiqueta exacta | Control | Sugerencia (`ul.sugerencias`, botón "Usar") |
|---|---|---|
| `Mes de adquisición del derecho (hasta él se actualiza):` | `input type="month"` | "Mes de la solicitud: 01/2026 — Usar" (`aria-label`: "Usar 01/2026 como mes de adquisición") |

Nota (`p.nota`): "El último tramo de la cadena termina en este mes. Los meses posteriores no se actualizan."

### 2.2 `fieldset` — `legend`: **Cadena de índices**

Nota antes de los tramos (`p.nota#nota-cadena`): "Arme los tramos en orden, del más antiguo al más reciente. Cada
tramo usa una serie hasta el mes que indique; el siguiente arranca en ese mismo mes. El último termina en el mes de
adquisición."

Cada tramo es un `div.tramo-de-la-cadena` con `role="group"` y `aria-label="Tramo 1"`:

| Parte | Etiqueta exacta | Control |
|---|---|---|
| Número | **Tramo 1** (texto en negrita, `span.numero-de-tramo`) | — |
| Serie | `Serie:` | `select` con primera opción vacía **"Elegir la serie…"** y luego, en este orden fijo (alfabético, sin preferencia): `ISBIC — personal calificado`, `ISBIC — personal no calificado`, `Movilidad de ANSES`, `RIPTE` |
| Último mes | `Hasta el mes (inclusive):` | `input type="month"`. **En el último tramo no hay campo**: se ve el texto "Hasta el mes de adquisición (01/2026)" o, sin mes, "Hasta el mes de adquisición (todavía no elegido)" |
| Quitar | `Quitar` | `button` con `aria-label="Quitar el tramo 2"`. No aparece si hay un solo tramo |

Debajo de los tramos: `button` **Agregar un tramo** (agrega uno vacío al final; el que era último pasa a pedir su
"Hasta el mes"). Al agregar, el foco va al `select` del tramo nuevo. Al quitar, el foco va al botón "Agregar un tramo".
Se empieza con **un tramo vacío**.

### 2.3 Series disponibles (dentro del mismo fieldset, después de los tramos)

`table.tabla` con `caption` **"Series que trae esta versión"** — se lee de los datos cargados, no se escribe a mano:

| Serie (`th scope="row"`) | Desde | Hasta | Fuente |
|---|---|---|---|
| RIPTE | 07/1994 | 09/2026 | Secretaría de Trabajo, Empleo y Seguridad Social, PDF "RIPTE septiembre 2026" |
| ISBIC — personal calificado | 01/1988 | 09/2016 (serie cerrada) | Secretaría de Seguridad Social, informe ISBIC sept. 2016. 09/2015 a 09/2016: provisorios |
| ISBIC — personal no calificado | 01/1988 | 09/2016 (serie cerrada) | ídem |
| Movilidad de ANSES | 03/2009 (base 100 en 02/2009) | último mes de R010 | Norma de cada aumento (03/2009 a 06/2024) y resoluciones de ANSES (desde 07/2024). Falta 03/2020 |

Los valores de arriba son los de hoy; la pantalla los muestra desde las series cargadas (primer y último mes, fuente).

### 2.4 `fieldset` — `legend`: **Corte de decimales de cada actualizada**

Tres `input type="radio"`, **ninguno marcado al empezar**, cada uno dentro de su `label`:
**Sin cortar** · **Truncar a 4 decimales** · **Redondear a 4 decimales**.
Nota (`p.nota`, `aria-describedby` del fieldset): "El coeficiente nunca se redondea; el corte se aplica a remuneración ×
coeficiente. Elija el mismo que use en el escrito."

### 2.5 `fieldset` — `legend`: **¿Se aplica el tope a las actualizadas?**

Dos radios **Sí** · **No**, ninguno marcado. Nota (`p.nota`): "El tope es la base imponible máxima cargada en la
sección del promedio de arriba (hoy: $ 1.234.567,89 — Res. …)." Si no hay tope cargado: "Todavía no cargó el tope en
la sección del promedio de arriba."

### 2.6 Botón

`p > button.principal` **Calcular el reajuste**. Debajo, el error si lo hay (sección 4).

---

## 3. Resultado (`<article class="informe" aria-labelledby="titulo-informe-reajuste">`)

**Encabezado**

- `h2#titulo-informe-reajuste tabindex="-1"`: **Reajuste de las 120 remuneraciones**
- `p`: "Ficha R014 · Mes de adquisición 01/2026 · Corte: truncar a 4 decimales · Tope: sí ($ … — Res. …)"

**Cadena usada** (`h3` "Cadena elegida por el abogado") — `ol`, un renglón por tramo:
"1. ISBIC — personal no calificado, hasta 02/2009" · "2. Movilidad de ANSES, de 02/2009 a 12/2019" ·
"3. RIPTE, de 12/2019 a 01/2026 (mes de adquisición)".

**Comparación** (`h3` "Promedio reajustado y promedio de ANSES") — `table.tabla.cuadro-del-mes`, `caption`
"Promedio de las 120 actualizadas":

| Concepto (`th scope="row"`) | Importe (`td.numero`) |
|---|---|
| Promedio con la cadena elegida | $ … |
| Promedio con los índices de ANSES (sección del promedio, R009) | $ … |
| **Diferencia** (fila `.total`) | + $ … (+ 12,34 %) |

- Signo siempre escrito ("+" o "−") y el porcentaje sobre el promedio de ANSES, con 2 decimales.
- La caja que envuelve la tabla no usa verde/rojo: un reajuste mayor no es "bien" ni "mal". Sin clase de estado.

**Avisos del resultado** (`div.aviso`, `role="status"`, solo los que correspondan, antes de la tabla):

| Cuándo | Texto exacto |
|---|---|
| Siempre | "Versión de prueba. Qué índice usar en cada período es criterio del abogado; el programa no lo elige." |
| La cadena usa ISBIC y algún mes calculado cae en 09/2015–09/2016 (mes, inicio o fin de tramo) | "El ISBIC de 09/2015 a 09/2016 es provisorio según la publicación oficial: puede cambiar." |
| La cadena usa la movilidad y su tramo cubre 03/2020 | "La movilidad de 03/2020 no tiene porcentaje: el Decreto 163/2020 dio 2,3 % más una suma fija de $ 1.500. Los meses que la necesitan quedan sin coeficiente. Está consultado con el previsionalista (pregunta REA-14)." |
| La cadena usa la movilidad y su tramo cubre 04 a 06/2024 | "Los porcentajes de movilidad de 04 a 06/2024 (DNU 274/2024) están en consulta (pregunta REA-15)." |
| La cadena tiene más de un tramo | "Cómo se empalman los tramos (el siguiente arranca en el último mes del anterior) está por confirmar con el previsionalista (pregunta REA-13)." |

**Mes a mes** (`h3` "Mes a mes") — `table.tabla.cuadro-mensual`, `caption` "Remuneraciones actualizadas con la
cadena elegida y con los índices de ANSES. Importes en pesos."

| Columna (`th scope="col"`) | Contenido |
|---|---|
| **Mes** (`th scope="row"`) | 12/2015 |
| **Remuneración** | `td.numero`, con todas las cifras (como el cuadro del promedio) |
| **Coeficiente reajustado** | `td.numero`, 6 decimales a la vista; sin coeficiente: "—" |
| **Actualizada reajustada** | `td.numero`, 4 decimales; con tope: el importe que entra al promedio y " (tope)", como en R009; sin coeficiente: "—" |
| **Actualizada de ANSES** | `td.numero`, la del promedio de arriba (con " (tope)" si corresponde) |
| **Tramos usados** | `td.tramos-usados`, el texto del motor tal cual ("ISBIC no calificado 05/2005 a 02/2009; …"). Sin coeficiente: `span.error` "Sin coeficiente:" + el motivo del motor tal cual |

- Fila sin coeficiente: `tr.sin-coeficiente`. Se distingue por el texto "Sin coeficiente:" y el "!" de `span.error`,
  no solo por el color.
- Nota bajo la tabla (`p.nota`): "El coeficiente se muestra con 6 decimales, pero el cálculo usa todos."

**Criterios a validar** (`section.a-validar`, igual que en el haber): `h3` "Criterios todavía no confirmados por un
previsionalista", el párrafo de siempre y la lista `CatalogoDeFichas` de R014 ("R014: …").

**Pie**: "Herramienta de apoyo. No reemplaza el criterio profesional."

---

## 4. Estados

| Estado | Dónde | Texto exacto | Clase y rol |
|---|---|---|---|
| **Vacío** (no hay 120 remuneraciones leídas) | Bajo el aviso de entrada | "Para empezar, lea o pegue las 120 remuneraciones del PRPA y calcule el promedio en la sección de arriba (ficha R009): el reajuste usa esas mismas remuneraciones." | `p.nota`. El botón sigue activo (no `disabled`, para que el lector de pantalla lo encuentre) y al tocarlo da este mismo texto como error |
| Falta el mes de adquisición | Junto al botón | "Elija el mes de adquisición." | `p.error`, `role="alert"` |
| Falta la serie de un tramo | ídem | "Elija la serie del tramo 2." | ídem |
| Falta el fin de un tramo | ídem | "Falta el último mes del tramo 1." | ídem |
| Falta el corte | ídem | "Elija cómo cortar los decimales: cambia los centavos de cada actualizada." | ídem |
| Falta decidir el tope | ídem | "Indique si se aplica el tope a las actualizadas." | ídem |
| Tope "Sí" sin tope cargado | ídem | "Eligió aplicar el tope, pero no hay tope cargado en la sección del promedio." | ídem |
| Cadena rechazada por el motor | ídem | El mensaje de la `ArgumentException` tal cual (finales que no crecen, último tramo que no termina en la adquisición) | ídem |
| **Meses sin coeficiente** | Arriba de la comparación, dentro del informe | **"3 meses no tienen coeficiente. No se calcula el promedio reajustado."** + "Vea el motivo de cada uno en la tabla (columna \"Tramos usados\"). Cambie la cadena o espere la respuesta del previsionalista." | `div.error`, `role="alert"`. En la comparación, "Promedio con la cadena elegida" y "Diferencia" dicen "No se calcula". **No se promedia sobre menos meses**: sería inventar un criterio |
| Mes posterior a la adquisición | En su fila | El motivo del motor ("Es posterior al mes de adquisición (01/2026).") | Igual que sin coeficiente |
| **Datos cambiados después de calcular** (cualquier campo de la sección, o un nuevo "Calcular el promedio" arriba) | — | El resultado se borra, como `Olvidar` del haber | — |
| **Calculado** | Foco | El foco va al `h2` del informe (`tabindex="-1"`; la regla `.informe h2:focus` ya existe) | — |

---

## 5. Accesibilidad

- Cada control con su `label` (textos de la sección 2); grupos en `fieldset` + `legend`; cada tramo en
  `role="group"` con `aria-label="Tramo N"`, así el lector dice "Tramo 2, Serie, Elegir la serie…".
- `select`, radios y meses en el orden visual; el foco se mueve solo al agregar o quitar un tramo y al calcular.
- Errores en `role="alert"` pegados al botón; avisos del resultado en `role="status"`.
- Tablas con `caption`, `th scope="col"` y `th scope="row"`. Números alineados a la derecha (`.numero`, ya existe).
- Nada depende del color: "Sin coeficiente:", "(tope)", signo de la diferencia, "No se calcula" van escritos.
- Letra de 16 px en pantalla; foco visible con el `:focus-visible` existente.

---

## 6. Impresión

- Se imprime solo el `article.informe`: encabezado, cadena, comparación, avisos, cuadro de 120 meses (el encabezado
  de la tabla se repite en cada hoja, los renglones no se parten), criterios a validar y pie.
- La carga (tramos, series disponibles, radios) va en `.solo-pantalla`. La tabla "Series que trae esta versión"
  **no** se imprime, pero cada tramo de la "Cadena elegida" sí, para que el papel diga qué series se usaron.
- 120 renglones con 6 columnas entran en A4 vertical con `.cuadro-mensual` (9,5 pt): unas 3 hojas.

---

## 7. CSS nuevo (en `wwwroot/app.css`, solo variables existentes)

```css
/* Reajuste (R014): un tramo de la cadena en una línea; baja de renglón si no entra. */
.tramo-de-la-cadena {
    display: flex;
    flex-wrap: wrap;
    align-items: end;
    gap: var(--e-2) var(--e-4);
    padding: var(--e-3) 0;
    border-bottom: 1px solid var(--borde);
}

.tramo-de-la-cadena .numero-de-tramo {
    min-width: 5rem;
    font-weight: 650;
    color: var(--titulo);
}

/* El texto de tramos es largo: que corte renglón en vez de ensanchar la tabla. */
.tabla td.tramos-usados {
    white-space: normal;
    min-width: 18ch;
    max-width: 40ch;
}

/* Fila sin coeficiente: fondo de error además del texto "Sin coeficiente:". */
.tabla tr.sin-coeficiente td,
.tabla tr.sin-coeficiente th {
    background: var(--error-fondo);
}
```

Se reusa todo lo demás: `fieldset`, `legend`, `label`, `select`/`input`, `.sugerencias` + "Usar", `button.principal`,
`.nota`, `.aviso`, `.error` (y `span.error`), `.a-validar`, `.informe`, `.tabla`, `.numero`, `.total`,
`.cuadro-del-mes`, `.cuadro-mensual`, `.solo-pantalla`. En impresión `--error-fondo` queda en blanco por las reglas
actuales de `@media print`; el texto "Sin coeficiente:" alcanza. Variables nuevas: ninguna.

---

## 8. Para decidir (responsable)

1. **Meses sin coeficiente:** el diseño **no** calcula el promedio reajustado si falta algún mes (no promedia sobre
   menos de 120). Es lo más seguro hasta que el previsionalista diga qué hacer (REA-14).
2. **Columna "Tramos usados":** se muestra el texto del motor tal cual (traza completa, criterio 8). Si en papel resulta
   pesado, la alternativa es mostrar solo "Tramo 1, 2, 3" y la leyenda de la cadena arriba.

## 9. Cómo comprobarlo cuando esté programado

1. Calcular el promedio de CD-001 arriba. En "Reajuste": adquisición 01/2026; tramos ISBIC no calificado hasta
   02/2009, Movilidad de ANSES hasta 12/2019, RIPTE (último); un corte; tope No. Calcular: el renglón 12/2015 dice
   coeficiente 108,672655 (caso 12 de R014). Esa cadena no pasa por 03/2020. Para ver "Sin coeficiente" y el aviso
   REA-14, llevar la movilidad hasta 12/2020.
2. Sin elegir corte o tope: aparece el error y no se calcula.
3. Dos tramos con el mismo mes final: aparece el mensaje del motor.
4. Teclado: agregar y quitar tramos con Tab y Enter; el foco no se pierde.
5. Modo oscuro y Ctrl+P: avisos y filas sin coeficiente legibles; la cadena elegida aparece en el papel.
