# Diseño de la parte "Haber al pago y movilidad"

Propuesta del agente `disenador-ux-ui` (2026-12-12). **No es código ni cambia lógica**: describe qué ve el abogado,
con qué textos y con qué estilos, para que quien programe la pantalla (R012 y R013) no tenga que inventar nada.
Sigue el orden del ADR 0024 (PRPA → haber como ANSES → informe → reajuste) y toma de los informes de referencia
(`informes-de-referencia-reajuste.md`) solo la **forma de presentar** (datos arriba, cálculo con su norma, cuadro mes a
mes); los textos, nombres y el orden son propios.

Reglas del motor que se presentan:

- **R012** (`HaberMensual.Calcular`): con PBU, PC, PAP, haber mínimo, haber máximo y zona austral de **un** mes, devuelve
  haber puro, complemento al mínimo, zona austral, máximo al pago, descuento por el máximo, haber antes de obra social
  y los pasos explicados (con sus "A VALIDAR").
- **R013** (`MovilidadDelHaber.Calcular`): con PC y PAP del primer mes, primer y último mes y zona austral, devuelve un
  renglón por mes (coeficiente acumulado, PC, PAP, valores oficiales del mes con su resolución y el resultado de R012),
  la versión de la tabla y, si se cortó antes, el motivo.

---

## 1. ¿Sección dentro de Control del detalle o página propia?

| | Sección dentro de Control del detalle | Página propia ("Haber al pago") |
|---|---|---|
| **Pros** | Sigue el orden natural del trabajo: PRPA → promedio → PC y PAP → haber. La PC y la PAP recién calculadas pasan solas, sin volver a tipearlas. Un solo "Imprimir" saca todo el cálculo junto, como el anexo que el abogado adjunta. No suma una entrada al menú ni estado compartido entre páginas | Nombre claro en el menú. Se imprime sola. Lugar natural para sumar después el reajuste y la comparación (ADR 0024, pasos 3 y 4). Sirve también al que solo tiene la liquidación de ANSES y no el PRPA |
| **Contras** | La página ya es larga (carga, lectura del PRPA, promedio, control). El título "Control del detalle" deja de describir todo lo que hace. Imprime todo junto aunque el abogado quiera solo el haber | Para llevar la PC y la PAP de una página a la otra hace falta guardarlas en algún lado (estado compartido o el caso): es una decisión de arquitectura nueva. Si no, el abogado las vuelve a tipear y puede equivocarse |

**Recomendación: sección dentro de Control del detalle, armada como componente propio** (por ejemplo
`Components/Resultados/HaberAlPago.razor`), ubicada **después** del informe del promedio y del control de PC y PAP.

- Hoy gana la continuidad: el valor del programa es que la PC y la PAP calculadas lleguen al haber sin tipear.
- Al ser un componente, mudarlo a una página propia cuando llegue el reajuste es mover una etiqueta, no rehacerlo.
- Para que la página larga no canse: un **índice al principio**, solo en pantalla (ver 2.0).
- El título de la página pasa a "Cálculo del haber (promedio, PC y PAP, haber al pago)". **Lo decide el responsable**
  (cambia un nombre de pantalla que los abogados ya conocen). Mientras tanto, se deja el actual.

Observación aparte: hoy en la página el informe del control (PC y PAP) aparece **antes** que el del promedio, aunque el
promedio se calcula primero. Al imprimir queda al revés del orden de trabajo. Se propone invertirlos cuando se sume esta
sección (solo marcado, sin tocar lógica).

---

## 2. Estructura

Igual que el resto de la página: lo que se carga va en `.solo-pantalla` (no se imprime) y el resultado va en
`<article class="informe">` (se imprime).

### 2.0 Índice de la página (solo pantalla, arriba de todo)

```
<nav class="solo-pantalla" aria-label="Partes de esta página">
  En esta página: 1. Datos del detalle · 2. Promedio de las 120 remuneraciones · 3. PC y PAP · 4. Haber al pago y movilidad
</nav>
```

Cada parte es un enlace a la sección (ancla con `id`). Sin estilos nuevos: párrafo con enlaces.

### 2.1 Carga (dentro de `.solo-pantalla`)

**Sección** `<section id="haber-al-pago" aria-labelledby="titulo-haber">`

Título (`h2`): **Haber al pago y movilidad (opcional, fichas R012 y R013)**

Texto de entrada (`p.aviso`):

> Versión de prueba, pendiente de validar por un previsionalista. Con la PBU, la PC y la PAP del primer mes, el
> programa calcula el haber que se cobra ese mes (con el haber mínimo, la zona austral y el haber máximo) y lo lleva
> mes a mes con los aumentos de movilidad de ANSES. No descuenta la obra social (PAMI), ni calcula el aguinaldo ni los
> días del primer mes. Usar datos ficticios.

**Bloque A — `<fieldset>` "Primer mes"** (`legend`: **Primer mes**)

| Campo | Etiqueta exacta | Control | Sugerencias (lista `.sugerencias`, botón "Usar") |
|---|---|---|---|
| Mes | `Primer mes (el del alta o el de la solicitud):` | `input type="month"` | "Mes de la solicitud: 01/2026 — Usar" |
| PBU | `PBU del primer mes:` | `input type="number" step="0.01"` | "PBU de 01/2026: $ 159.788,50 — Res. ANSES …/2026 — Usar" (de la tabla R010) |
| PC | `PC del primer mes:` | ídem | "PC calculada por el programa: $ … — Usar" · "PC liquidada por ANSES: $ … — Usar" |
| PAP | `PAP del primer mes:` | ídem | "PAP calculada por el programa: $ … — Usar" · "PAP liquidada por ANSES: $ … — Usar" |
| Haber mínimo | `Haber mínimo del primer mes:` | ídem | "Haber mínimo de 01/2026: $ … — Res. ANSES … — Usar" |
| Haber máximo | `Haber máximo del primer mes (sin zona austral):` | ídem | "Haber máximo de 01/2026: $ … — Res. ANSES … — Usar" |

- Cada campo va en un `div.campo-con-sugerencia` con su `ul.sugerencias` y `FilaDeSugerencia`, **igual que el haber
  mínimo y el tope de más arriba**. El abogado puede usar la sugerencia o escribir otro número: todo es editable.
- Si un campo no tiene sugerencia (mes fuera de la tabla), en la lista va `li.nota`:
  "No hay valor de 03/2027 en esta versión (tiene hasta 12/2026). Escríbalo a mano con la resolución de ANSES."
- Si el abogado escribió un valor distinto del oficial del mes, se reusa el aviso que ya existe para el haber mínimo
  (`SugerenciasDeValoresOficiales.AvisoDeOtroMes`) o uno igual: `p.aviso` en `role="status"`:
  "El valor cargado no es el de la tabla oficial de 01/2026 ($ …). Se usa el suyo para el primer mes; el cuadro mes a
  mes usa siempre los valores oficiales."

**Bloque B — `<fieldset>` "Zona austral"** (`legend`: **¿La persona reside en la zona austral?**)

- Dos `input type="radio"`: **Sí** · **No**. **Ninguno marcado al empezar**: es un dato que cambia el haber en un 40 %
  y no se supone (regla 1 de CLAUDE.md). Cada radio dentro de su `label`.
- Nota debajo (`p.nota`, enlazada con `aria-describedby`):
  "Zona austral (Ley 19.485): suma un 40 % al haber y sube el haber máximo en la misma proporción."

**Bloque C — `<fieldset>` "Cuadro mes a mes"** (`legend`: **Cuadro mes a mes**)

| Campo | Etiqueta exacta | Control | Sugerencia |
|---|---|---|---|
| Último mes | `Calcular hasta el mes:` | `input type="month"` | "Último mes con valores en esta versión: 12/2026 (Res. ANSES …) — Usar" (de `TablaDeValoresMensuales.Version`) |

Nota (`p.nota`): "El cuadro arranca en el primer mes de arriba. La PBU, el haber mínimo y el máximo de cada mes salen de
las resoluciones de ANSES que trae el programa; la PC y la PAP se actualizan con la movilidad de cada mes."

**Botones** (en un `p` al final de la sección):

- `button.principal`: **Calcular el haber**
- Junto al botón de imprimir que ya existe: si hay resultado del haber, el botón "Imprimir informe o guardar como PDF"
  también se muestra (hoy aparece con control o promedio; sumar el haber a esa condición).

### 2.2 Resultado (dentro de `<article class="informe">`)

```
<article class="informe" aria-labelledby="titulo-informe-haber">
  <header>
    <h2 id="titulo-informe-haber" tabindex="-1">Haber al pago y movilidad</h2>
    <p>Primer mes 01/2026 · Zona austral: sí · Fichas R012 y R013 · Valores oficiales hasta 12/2026 (Res. ANSES …)</p>
  </header>
```

**Sección 1 — `h3` "Datos del primer mes"**

Párrafo corrido, como los "Datos considerados" del control:
"PBU: $ … · PC: $ … · PAP: $ … · Haber mínimo: $ … · Haber máximo: $ … · Zona austral: sí"
con `<OrigenDelValor>` después de cada importe ("— Res. ANSES 304/2026, 01/2026", "(cargado por el abogado)",
"(calculada por el programa, ficha R007)", "(liquidada por ANSES)"). Así el informe impreso dice de dónde salió cada
número.

**Sección 2 — `h3` "Haber al pago del primer mes"**

Tabla `.tabla.cuadro-del-mes` con `caption` "Haber del primer mes, antes de descontar la obra social":

| Concepto (`th scope="row"`) | Importe (`td.numero`) |
|---|---|
| PBU | … |
| PC | … |
| PAP | … |
| **Haber puro** (PBU + PC + PAP) | … |
| Complemento hasta el haber mínimo | … o "No corresponde" |
| Zona austral (40 %) `A validar` | … o "No corresponde" |
| Haber máximo al pago `A validar` (solo con zona austral) | … |
| Descuento por superar el haber máximo | − … o "No corresponde" |
| **Haber antes de obra social** (fila `.total`) | … |

- "No corresponde" en texto, no un cero: el abogado distingue "se aplicó y dio 0" de "no se aplicó".
- `A validar` es la marca chica `.marca-a-validar` (ver 4). Va en las filas cuyo criterio está marcado A VALIDAR en
  R012 (zona austral sobre el haber limitado al máximo; máximo × 1,40 y sus centavos).

Debajo, `h4` **Cómo se calculó** y `<ol>` con `Resultado.Explicacion` tal cual. Los pasos que contienen "A VALIDAR" se
muestran con la marca `.marca-a-validar` al principio del renglón (en vez de dejar el texto en mayúsculas perdido al
final). Si eso requiere separar el texto, se deja como está y alcanza con la sección 4.

**Sección 3 — `h3` "Mes a mes con la movilidad"**

Párrafo antes de la tabla: "Desde 01/2026 hasta 11/2026 · Zona austral: sí (todos los meses) · Valores oficiales
hasta 12/2026 (Res. ANSES …)."

Tabla `.tabla.cuadro-mensual`, `caption`: "Haber de cada mes, antes de descontar la obra social. Importes en pesos."

| Columna (`th scope="col"`) | Contenido | Formato |
|---|---|---|
| **Mes** (`th scope="row"` en cada fila) | 01/2026 | `MesYAnio` |
| **Aumento del mes** | 2,47 % (el primer mes: "—") | `Valores.MovilidadPorcentaje`, 2 decimales |
| **Coeficiente acumulado** `A validar` | 1,271544 | 6 decimales a la vista (el cálculo usa todos: lo dice una nota bajo la tabla) |
| **PBU** | 159.788,50 | `td.numero` |
| **PC** | [dato privado] | `td.numero` |
| **PAP** | [dato privado] | `td.numero` |
| **Haber antes de obra social** | 4.184.272,15 (tope) | `td.numero`; marcas en texto: "(mínimo)" si hubo complemento, "(tope)" si hubo descuento por el máximo, igual que "(tope)" en el cuadro del promedio |
| **Resolución** | Res. ANSES 304/2026 | `Valores.Norma` |

- Sin "$" en cada celda (el `caption` dice "en pesos"): la tabla entra en A4 vertical y se lee mejor. Si el responsable
  prefiere el "$", entra igual con letra de impresión de 9,5 pt (ver 4).
- La zona austral se dice **una vez** arriba, no en cada renglón.
- Nota bajo la tabla (`p.nota`): "El coeficiente acumulado multiplica los aumentos desde el segundo mes; se muestra
  con 6 decimales, pero el cálculo usa todos. La PC y la PAP de cada mes son las del primer mes por ese coeficiente,
  redondeadas a centavos (a validar)."
- **El primer renglón del cuadro usa la PBU, el mínimo y el máximo de la tabla oficial**, no los que el abogado editó
  en el bloque A (así funciona R013). Si son distintos, encima de la tabla va un `p.aviso`:
  "El primer renglón usa los valores oficiales de 01/2026. Usted cargó otra PBU ($ …) para el haber del primer mes de
  arriba; por eso los dos importes no coinciden."

**Sección 4 — `section.a-validar`** (reusar el formato de `Resultados/Informe.razor`)

`h3` **Criterios todavía no confirmados por un previsionalista**

> El cálculo usa estas convenciones propuestas. Si alguna no coincide con el criterio de ANSES, el resultado puede
> cambiar.

Lista con `CatalogoDeFichas` de R012 y R013 (normas y puntos a validar), con el código adelante ("R012: …").
Hoy son: zona austral sobre el haber limitado al máximo; máximo × 1,40 redondeado; zona austral truncada (P-35);
coeficiente acumulado y redondeo (REA-12); orden de mínimo y máximo (R005-P8); obra social sin calcular (REA-10).

**Pie** (`footer`): "Herramienta de apoyo. No reemplaza el criterio profesional." (el mismo de la página).

---

## 3. Estados

| Estado | Dónde | Qué se ve (texto exacto) | Clase y rol |
|---|---|---|---|
| **Vacío** (sin PC ni PAP) | Bajo el título de la sección | "Para empezar, calcule la PC y la PAP con el botón \"Controlar\" o escríbalas a mano en el primer mes." | `p.nota` |
| **Falta la zona austral** | Junto al botón | "Indique si la persona reside en la zona austral: cambia el haber en un 40 %." | `p.error`, `role="alert"` |
| **Falta un campo** | Junto al botón | "Falta el haber máximo del primer mes." (uno por campo, el primero que falte) | `p.error`, `role="alert"` |
| **Datos rechazados por el motor** | Junto al botón | El mensaje de `DatosDelHaberMensualInvalidosException` tal cual (ya está escrito para el abogado: "El haber máximo no puede ser menor que el mínimo. Revise los valores del mes.") | `p.error`, `role="alert"` |
| **Cuadro cortado** (falta un mes en la tabla) | Encima del cuadro, dentro del informe | Título en negrita: "El cuadro llega hasta 12/2026." y debajo el `Motivo` del motor tal cual (dice hasta qué mes hay valores y qué hacer). Se muestran los meses que sí se calcularon | `div.aviso`, `role="status"`. Se imprime |
| **Cuadro cortado por movilidad negativa** | Ídem | "El cuadro se cortó en 03/2026." + `Motivo` ("La movilidad de 03/2026 figura negativa…") | `div.error`, `role="alert"`: es un error de datos, se destaca más. Se distingue porque el motivo menciona "negativa"; si se prefiere no depender del texto, alcanza con `div.aviso` para los dos |
| **Ningún mes calculado** | En lugar del cuadro | "No se pudo calcular ningún mes del cuadro." + `Motivo` | `div.error`, `role="alert"` |
| **Datos cambiados después de calcular** | — | El resultado se borra (como hoy hace `OlvidarPromedio`), para no imprimir un informe que no corresponde a lo cargado | — |
| **Calculado** | Foco | El foco va al `h2` del informe (`tabindex="-1"`, la regla `h1:focus` ya existe; sumar `h2:focus` igual) para que el lector de pantalla anuncie el resultado | — |

Ningún estado depende solo del color: el error lleva el "!" de `.error::before` y el texto dice qué pasó.

---

## 4. Estilos: qué se reusa y qué hace falta

**Se reusa tal cual** (`wwwroot/app.css`): `section`, `fieldset` y `legend`, `label`, campos `input`,
`.campo-con-sugerencia`, `.sugerencias` + `FilaDeSugerencia`, `button.principal`, `.nota`, `.aviso`, `.error`,
`.a-validar`, `.informe` (header, section, footer), `.tabla` (con su `thead` que se repite en cada hoja y renglones que
no se parten), `.total`, `.origen-del-valor` y el componente `OrigenDelValor`, `.solo-pantalla`.

**Variables nuevas: ninguna.** La paleta actual alcanza (aviso, error, éxito, bordes) en claro, oscuro e impresión.

**Clases nuevas** (cuatro, chicas, en `app.css`):

```css
/* Importes alineados a la derecha para comparar cifras de un vistazo. */
.tabla .numero {
    text-align: right;
    white-space: nowrap;
}

/* Marca "A validar" en una fila o un paso: texto + borde, no solo color. */
.marca-a-validar {
    display: inline-block;
    margin-left: var(--e-2);
    padding: 0 var(--e-2);
    font-size: .875rem;          /* única excepción a 16 px: es una etiqueta corta junto a texto de 16 px */
    font-weight: 650;
    color: var(--aviso-texto);    /* #6B4A00 sobre #FFF6DD: más de 7:1 (AA) */
    background: var(--aviso-fondo);
    border: 1px solid var(--aviso-borde);
    border-radius: var(--radio-chico);
}

/* Cuadro de un mes (concepto e importe): la fila del total se separa. */
.cuadro-del-mes tr.total th,
.cuadro-del-mes tr.total td {
    font-weight: 650;
    border-top: 2px solid var(--borde-fuerte);
}

@media print {
    /* El cuadro mes a mes entra en A4 vertical. */
    .cuadro-mensual { font-size: 9.5pt; }
    .marca-a-validar { color: #000000; background: none; border-color: #000000; }
}
```

Si se agrega `h2:focus { outline: none; }` como el `h1:focus` existente, solo cuando el foco lo pone el programa.

---

## 5. Accesibilidad

- Cada campo con su `label` (texto de la tabla 2.1). Los grupos van en `fieldset` + `legend` (primer mes, zona austral,
  cuadro). Los radios de zona austral tienen `aria-describedby` hacia la nota.
- Botones "Usar" con `aria-label` completo ("Usar $ 159.788,50 como PBU del primer mes"), como ya hace el tope.
- Errores en `role="alert"` pegados al botón; motivo de corte en `role="status"` (o `alert` si es error de datos).
- Tablas con `caption`, `th scope="col"` en el encabezado y `th scope="row"` en el mes o el concepto: el lector de
  pantalla lee "11/2026, Haber antes de obra social, 4.184.272,15 (tope)".
- Números con `tabular-nums` (ya en `.tabla`) y alineados a la derecha (`.numero`).
- "A validar", "(tope)", "(mínimo)" y "No corresponde" están escritos: nada depende del color.
- Foco visible: el de `:focus-visible` existente. Orden de tabulación = orden visual.
- Letra de 16 px en pantalla; la marca "A validar" de 14 px es la única excepción y va siempre junto a texto de 16 px.

---

## 6. Impresión

- Se imprime solo el `article.informe`: encabezado con primer mes, zona austral, fichas y versión de la tabla; datos
  con su origen; cuadro del primer mes; cuadro mes a mes (el encabezado se repite en cada hoja); avisos de corte;
  criterios a validar; pie.
- En blanco y negro: los avisos y la sección "a validar" ya llevan borde negro en `@media print`; la marca
  "A validar" también (ver 4).
- Tamaño: un año de cuadro (12 renglones) entra en media hoja; 36 meses, en una hoja y media. Para más meses no hace
  falta nada: la tabla se parte sola por renglones.

---

## 7. Límites del motor que la pantalla tiene que decir (no se resuelven con diseño)

1. **El cuadro mes a mes no deja editar la PBU, el mínimo ni el máximo de cada mes**: R013 los toma siempre de la tabla
   oficial. El abogado edita la PC y la PAP del primer mes, el primer y el último mes y la zona austral. Si se quiere
   que pueda pisar un valor de un mes puntual, hace falta un cambio en R013 (decisión del responsable, ficha nueva o
   ampliada).
2. **El primer renglón del cuadro y el "haber del primer mes" pueden diferir** si el abogado editó la PBU, el mínimo o
   el máximo: la pantalla lo avisa (2.2, sección 3).
3. Obra social, aguinaldo y proporcional de días del primer mes: fuera de R012 y R013. La pantalla lo dice en el aviso
   de entrada y en el nombre de la columna ("antes de obra social").

## 8. Cómo comprobarlo cuando esté programado

1. Abrir "Control del detalle", calcular el promedio de CD-001 y "Controlar". En "Haber al pago y movilidad", usar la
   PC y la PAP calculadas, primer mes 01/2026, valores sugeridos, zona austral **Sí**, hasta 11/2026. Calcular: el
   renglón 11/2026 tiene que decir 4.184.272,15 (tope) y el 03/2026, 3.481.889,53 (tope) (casos de R013).
2. Pedir hasta un mes posterior al último de la tabla: se ven los meses que hay y el aviso "El cuadro llega hasta…".
3. Calcular sin marcar la zona austral: aparece el error y no se calcula.
4. Teclado: recorrer todo con Tab; el foco se ve; Enter en "Usar" completa el campo.
5. Windows en modo oscuro: avisos, marca "A validar" y tablas legibles.
6. Vista de impresión (Ctrl+P): solo los informes, en A4 vertical, sin columnas cortadas y con "A validar" visible en
   blanco y negro.

## 9. Qué quedó para otra entrega (12/12/2026)

- El índice de la página (2.0) y la marca "A validar" dentro de los pasos de "Cómo se calculó".
- La cita de la PC y la PAP se deduce comparando el importe con lo sugerido: si la calculada y la liquidada son iguales,
  dice "calculada". Pasarla a código puro con el botón que se tocó, cuando se arme el informe impreso completo.
