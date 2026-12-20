# Series para el reajuste: RIPTE, ISBIC y movilidad 2009-2024

La movilidad 03/2009 a 06/2024 está en su propia sección, al final. Transcripción de dos series oficiales que usan los informes de reajuste (ver `../informes-de-referencia-reajuste.md` y
`../fuentes-para-reajuste.md`, secciones 1 y 2). Hecha el 12/12/2026 por el investigador previsional.

Esto **no es una ficha** ni decide qué índice corresponde a cada caso: eso es criterio judicial y lo elige el abogado
(preguntas REA- en `../preguntas-previsionalista.md`). Acá solo están los números publicados, con su fuente.

## Formato de los archivos

- Separador `;`, codificación UTF-8, una fila por mes.
- `mes` en formato `AAAA-MM`.
- Números con punto decimal y sin separador de miles. Se copiaron **tal cual** el PDF: con los mismos decimales, sin
  redondear ni recalcular.
- `fuente`: nombre del PDF oficial del que sale el valor (link abajo).

## ripte.csv

- **Qué es:** remuneración imponible promedio de los trabajadores estables (RIPTE), en pesos, mensual. La elabora la
  Subsecretaría de Seguridad Social (Secretaría de Trabajo, Empleo y Seguridad Social, Ministerio de Capital Humano).
  Metodología: Res. SSS 2-E/2018, art. 5 y Anexo II.
- **Columnas:** `mes;ripte;fuente`. Solo se transcribió la columna "Monto en $". El PDF trae además la variación
  mensual, un índice base 07/94 = 100 y un "índice no decreciente" de uso exclusivo para riesgos del trabajo
  (Res. ex MTEySS 467/2021); esas columnas **no** se copiaron.
- **Rango:** 07/1994 a 09/2026, **387 meses**, sin huecos.
- **Provisorios:** el PDF no marca ningún valor como provisorio, y la página tampoco lo dice. Por eso no hay columna
  `provisorio`.
- **Fuente oficial:**
  - Página: <https://www.argentina.gob.ar/trabajo/seguridadsocial/ripte>
  - PDF: <https://www.argentina.gob.ar/sites/default/files/ripte_septiembre_2026-mdch.pdf> (11 páginas, texto
    seleccionable, "Septiembre 2026").
  - Consultado el 12/12/2026. Era el último publicado: la página informa 09/2026 como último mes. El PDF cambia de
    nombre cada mes y el botón "Descargar" de la página tenía el link mal armado ese día.
- **No se usó** la API de series de datos.gob.ar (`158.1_REPTE_0_0_5`), que es secundaria y tenía mal el mes 08/2026
  (ver `../fuentes-para-reajuste.md`). En este CSV, 08/2026 = 1982518.19, como dice el PDF.

## isbic.csv

- **Qué es:** índice de salarios básicos de la industria y la construcción (ISBIC), nominal, base 1988 = 100, mensual,
  para personal calificado y no calificado. Informe de la Secretaría de Seguridad Social (ex MTEySS), septiembre 2016.
  El PDF indica como fuente a la D.N. de Programación Económica, con datos de la D.N. de Negociación Colectiva. Es la
  serie que citan los fallos "Elliff" y "Blanco" (personal no calificado).
- **Columnas:** `mes;calificado;no_calificado;fuente;provisorio`. Se transcribieron las dos columnas "Índice"; las de
  variación porcentual no se copiaron. Se agregó `provisorio` (si/no), con el mismo criterio pedido para el RIPTE, porque
  el PDF marca con asterisco ("Datos provisorios") los meses **09/2015 a 09/2016**, en las dos columnas.
- **Rango:** 01/1988 a 09/2016, **345 meses**, sin huecos. La serie está cerrada: no hay datos posteriores.
- **Decimales:** 1988 viene con tres decimales (ej. 01/1988 = 40,687); desde 1989, con uno. Se respetó así.
- **No se transcribió** el cuadro de valores anuales de la página 1 (1988 a 2015). No es la serie mensual y el PDF no
  explica cómo se obtiene cada valor anual.
- **Fuente oficial:**
  - Página: <https://www.argentina.gob.ar/trabajo/seguridadsocial/isbic>
  - PDF: <https://www.argentina.gob.ar/sites/default/files/indice_isbic.pdf> (10 páginas, texto seleccionable).
  - Consultado el 12/12/2026.

## Cómo se controló la transcripción

Los dos PDF tienen capa de texto. Se leyó el texto y, al mismo tiempo, la imagen de cada página. Controles hechos:

1. **Continuidad:** se contaron las filas y se comprobó que no faltan meses ni hay repetidos. RIPTE: 387 filas, de 07/1994
   a 09/2026 (6 + 31 × 12 + 9). ISBIC: 345 filas, de 01/1988 a 09/2016 (28 × 12 + 9). Los números de línea de meses
   elegidos al azar coinciden con su posición esperada.
2. **Muestra contra el PDF:** se releyeron del CSV ya escrito 20 meses del RIPTE (1994-12, 1997-03, 1999-09, 2001-11,
   2003-10, 2005-06, 2007-08, 2008-11, 2010-04, 2012-09, 2013-11, 2014-05, 2016-02, 2017-10, 2019-07, 2021-08, 2022-11,
   2023-05, 2024-08, 2025-12) y 22 del ISBIC, en las dos columnas (1988-07, 1989-10, 1990-06, 1991-02, 1992-11, 1993-08,
   1994-04, 1996-08, 2003-09, 2004-07, 2005-11, 2006-09, 2007-07, 2008-11, 2009-10, 2010-05, 2011-04, 2012-06, 2013-06,
   2014-10, 2015-08, 2016-09). Se compararon con el PDF y coincidieron todos.
3. **Variaciones mensuales:** para los meses con saltos grandes o raros, se recalculó la variación con los valores
   transcriptos y se comparó con la columna de variación del PDF. Coincidieron todas, redondeadas a un decimal:
   - RIPTE: 04/1995 (−2,4 %), 10/2003 (3,8 %), 04/2008 (6,6 %), 12/2009 (8,1 %), 03/2011 (6,8 %), 02/2014 (5,3 %),
     01/2020 (7,1 %), 10/2023 (11,7 %), 01/2024 (14,7 %), 08/2026 (1,9 %) y 09/2026 (2,0 %).
   - ISBIC: 12/1988 a 01/1989, donde cambia la cantidad de decimales (7,4 %); 07/1989 (215,3 % y 218,2 %); 02/1990
     (94,5 % y 106,7 %); 08/1993 no calificado (10,4 %); 11/2003 calificado (15,0 %); 11/2005 (11,0 % y 6,0 %);
     10/2009 calificado (8,4 %); 04/2014 calificado (11,4 %); 04/2016 calificado (9,8 %).
4. **Índice del RIPTE:** en 01/2014 y 09/2026, el monto dividido por el de 07/1994 (874,87) reproduce el índice base
   07/94 = 100 del PDF (1.004,15 y 231.147,95).
5. **Contra el relevamiento anterior:** los valores del ISBIC no calificado de 01, 02 y 03/2009 que figuran en
   `../fuentes-para-reajuste.md` coinciden con el CSV.

No se hizo una comparación automática fila por fila (el investigador no escribe código). Antes de cargar estas series
en el programa conviene el doble control del ADR 0024: un script que recalcule la variación de **todos** los meses y la
compare con la del PDF.

## Meses que quedaron afuera y particularidades

- **Ningún mes quedó afuera** en las dos series: todos se pudieron leer.
- Particularidades del PDF (no son errores de la transcripción):
  - RIPTE 10/2003 está impreso "$ 1008,52", sin punto de miles, a diferencia del resto. Se tomó como 1008.52.
    La variación (3,8 %) y el índice (115,28) lo confirman.
  - RIPTE 07/2000: la variación está impresa "- 2,3%", con un espacio. No afecta al monto.
  - ISBIC: en 1993 y 1999 el mes 9 figura como "Setiembre". Se cargó como mes 09.
  - ISBIC 2008-11, calificado: 1.153.333,0. Se ve raro, pero la variación del PDF (1,0 %) es coherente con él.
  - Varios tramos del ISBIC no cambian durante años (por ejemplo, calificado 224.575,2 de 08/1996 a 05/2003). Así está
    en el PDF.

## Doble control completo (12/12/2026)

Además de la muestra del investigador, se comparó **cada mes** de los dos CSV con el texto extraído por programa
(`pdftotext`) de los mismos PDF oficiales, bajados de nuevo ese día:

- **RIPTE:** 387 de 387 meses idénticos (incluido 10/2003, impreso sin punto de miles).
- **ISBIC:** 345 de 345 meses idénticos en las dos columnas (342 por programa; 10, 11 y 12/1988 quedan después de un
  corte de página y se compararon a mano).

Con esto se cumple el doble control del ADR 0024 para cargar las series en el programa cuando la ficha del reajuste
lo pida. Qué serie y qué tramo usar sigue siendo criterio del abogado (REA-1, REA-2 y REA-8).

## movilidad-2009-2024.csv

Transcripción hecha el 12/12/2026 por el investigador previsional.

- **Qué es:** el porcentaje de movilidad de los haberes de la Ley 24.241 (art. 32) de cada aumento, de 03/2009 a
  06/2024 inclusive. Desde 07/2024 la movilidad es mensual y ya está en R010 (`valores-mensuales.csv`).
- **Columnas:** `mes;porcentaje;norma;link`. Una fila por mes, **184 filas** (03/2009 a 06/2024, sin huecos).
  - `porcentaje`: fracción con punto decimal, con los mismos decimales que la norma (11,69 % → `0.1169`; 5 % → `0.05`).
  - Meses sin aumento: `0` y norma `sin aumento`.
  - 03/2020: `porcentaje` **vacío**, porque el aumento no es un porcentaje único (ver abajo).
  - `norma`: número, artículo y fecha del Boletín Oficial. `link`: la página oficial que se abrió para leer el valor.
- **Cómo se armó:** para cada aumento se abrió el texto de la norma en argentina.gob.ar/normativa (InfoLEG), en el
  Boletín Oficial o en la biblioteca de ARCA, y se copió el porcentaje del artículo que lo fija (escrito en letras y
  números; se controló que coincidieran). Los buscadores y sitios privados se usaron solo para encontrar el número de
  la norma. Varios valores que se recordaban de memoria o de sitios privados resultaron **mal**: 09/2012 es 11,42 %
  (no 11,31 %), 03/2017 es 12,96 %, 09/2017 es 13,32 % y 12/2019 es 8,74 % (no 8,51 %).
- **Quién fija el porcentaje, por época:**
  - 03/2009 a 09/2017 (Ley 26.417, semestral, marzo y septiembre): resolución de ANSES.
  - 03/2018 a 12/2019 (Ley 27.426, trimestral): resolución de la Secretaría de Seguridad Social (primero del MTEySS y,
    desde 12/2018, del Ministerio de Salud y Desarrollo Social; por eso hay dos "Res. SSS 2/2018" distintas).
  - 2020 (fórmula suspendida por la Ley 27.541): decretos del Poder Ejecutivo.
  - 03/2021 a 03/2024 (Ley 27.609, trimestral): resolución de ANSES.
  - 04/2024 a 06/2024: DNU 274/2024 (transición) y resoluciones de ANSES.
- **Ojo con 2017:** ANSES dictó dos resoluciones gemelas por aumento: una para asignaciones familiares (Ley 27.160,
  Res. 33-E/2017 y 175-E/2017) y otra para jubilaciones (art. 32 Ley 24.241, Res. 34-E/2017 y 176-E/2017). Se citan
  las de jubilaciones. El porcentaje es el mismo.

### Meses dudosos (los decide el abogado)

- **03/2020, Decreto 163/2020, art. 1:** 2,3 % sobre el haber de febrero 2020 **más** una suma fija de $ 1.500. El
  decreto no fija tramos: es la misma regla para todos, pero el aumento efectivo en porcentaje cambia según el haber.
  El haber mínimo y el máximo se actualizan con el mismo 2,3 % más $ 1.500 (art. 4). No se convirtió a un porcentaje.
  Cómo tratarlo en un reajuste (solo el 2,3 %, el porcentaje efectivo de cada haber, u otro) es criterio judicial.
- **04/2024, DNU 274/2024, art. 4, inc. 1:** 12,5 % extraordinario sobre el haber de marzo y, sobre ese resultado, un
  adelanto de la movilidad de junio. Ninguna norma oficial abierta publica el adelanto solo: las Res. ANSES 186/2024 y
  188/2024 dicen que **en conjunto** fue 27,40 %. Se cargó `0.2740`. (Las notas de prensa hablan de 13,24 % de
  adelanto; 1,125 × 1,1324 da 1,2740, pero ese 13,24 % no se encontró en norma.)
- **05/2024:** adelanto de 11,01 % (DNU 274/2024, art. 4, inc. 2). El valor sale de los considerandos de la Res. ANSES
  97/2024 y 186/2024, no de un artículo.
- **06/2024, Res. ANSES 186/2024:** el art. 1 fija la movilidad de junio por la Ley 27.609 en **41,48 %**, y el art. 2
  fija el incremento de junio por el DNU 274/2024 en **8,83 %**. El DNU (art. 5) dice que los aumentos de abril y mayo
  son a cuenta del de junio y que se descuentan los puntos ya cobrados. El art. 3 de la resolución dice que el ajuste
  depende de la fecha de adquisición del derecho de cada persona. Se cargó `0.0883` (el aumento del mes para quien
  cobró abril y mayo), pero para altas recientes puede ser otro. Lo confirma el abogado.
- **Bonos y refuerzos (2019 a 2024):** hubo sumas fijas mensuales por decreto que no se relevaron (por ejemplo, de
  12/2019 en adelante). En esta serie esos meses figuran con `0`, porque el CSV registra la movilidad del haber. Si el
  abogado necesita los bonos, se relevan aparte; no se mezclan con los porcentajes.

### Control contra el informe de referencia de CD-001

El informe da coeficiente 12/2015 = 108,672633 con la cadena ISBIC → movilidad → RIPTE. Con los 12 aumentos de esta
serie de 03/2016 a 12/2019 (multiplicados) y el RIPTE de 01/2026 dividido el de 12/2019 (`ripte.csv`), la cuenta a
mano da **108,67265**: coincide hasta el cuarto decimal. Con el RIPTE de 12/2025 da 107,83, que no coincide. Esto
confirma los 12 porcentajes de 2016-2019, y es un dato para REA-13 (dónde empalman los tramos). Es una cuenta de
control, no una convención de cálculo: cómo arma la cadena el programa lo decide la ficha R014 con el abogado.

La diferencia en el sexto decimal sale del RIPTE de 12/2019: el PDF oficial actual dice 49.574,33 y, con 49.574,34, la
regla R014 da **108,672633**, exacto el informe. El informe usó una publicación anterior con un centavo más. Está como
caso 12 de la ficha R014, con las dos cifras.

### Fuentes oficiales (todas consultadas el 12/12/2026)

El link de cada aumento está en la columna `link`. Normas marco:

- Ley 26.417 (movilidad semestral desde 03/2009): [biblioteca de ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01).
- DNU 274/2024: [Boletín Oficial, 25/03/2024](https://www.boletinoficial.gob.ar/detalleAviso/primera/305089/20240325).
- Res. ANSES 62/2024 (haber mínimo de abril 2024, menciona el 12,5 % pero no el adelanto): [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-397818/texto).
- Res. ANSES 36/2023, 220/2023 y 260/2022 citan, respectivamente, las Res. 27/2023, 216/2023 y 256/2022: sirvieron
  para identificar el número y se controlaron con el texto propio de cada una.

## Doble control de la movilidad (12/12/2026)

Hecho por otro investigador, sobre `movilidad-2009-2024.csv` tal como quedó en el commit e6fe25b.

**Método.**

1. **Segunda tabla independiente.** No se encontró una tabla oficial completa en formato legible: los "Indicadores
   monetarios de la seguridad social" de la Secretaría de Seguridad Social
   (<https://www.argentina.gob.ar/trabajo/seguridadsocial/imss>) solo muestran el último mes en la página, y sus PDF
   no se pudieron leer con las herramientas disponibles. Se usó como fuente **secundaria** el cuadro de la Liga del
   Consorcista, que lista cada aumento de 2009 a 2025 con su norma marco:
   <https://ligadelconsorcista.org/noticia/cuadro-comparativo-anual-aumentos-en-jubilaciones-pensiones> (consultado el
   12/12/2026). Ese cuadro no rotula el mes de cada aumento entre 2009 y 2023: se asignaron en orden (marzo y
   septiembre hasta 2017; marzo, junio, septiembre y diciembre desde 2018), que es la periodicidad de la Ley 26.417 y
   de la Ley 27.426/27.609. Para 2024 sí trae abril, mayo y junio.
2. **Comparación mes por mes** de los 184 meses. Los meses con `0` se controlaron contra esa periodicidad legal (no
   hay aumentos fuera de los meses que fija cada ley, salvo los de 2024, que el cuadro informa por mes).
3. **Cada diferencia**, contra el texto oficial de la norma.
4. **Muestra al azar contra la norma oficial** (abriendo el link de la columna `link`).

**Resultado de la comparación.** 183 de 184 meses coinciden con la tabla secundaria, incluidos los tres meses
dudosos de 2024 (27,40 %, 11,01 % y 8,83 %) y 03/2020 (la tabla también lo informa como 2,3 % más $ 1.500, sin
porcentaje único). **Una diferencia:**

- **09/2011:** el CSV dice 16,82 %; la tabla secundaria, 16,32 %. La Res. ANSES 448/2011, art. 4
  ([texto](https://www.argentina.gob.ar/normativa/nacional/norma-185517/texto)), dice "DIECISEIS CON OCHENTA Y DOS
  CENTESIMOS POR CIENTO (16,82%)". **El CSV está bien; no se cambió.** La propia tabla secundaria lo confirma: su total
  de 2011 (34,15 %) es la suma 17,33 + 16,82, así que el 16,32 es una errata de tipeo.

**Muestra contra la norma oficial (13 aumentos, todos coinciden con el CSV, en letras y números):**

| Mes | Norma y artículo | Valor en la norma |
|---|---|---|
| 09/2010 | Res. ANSES 651/2010, art. 4 | 16,90 % |
| 09/2011 | Res. ANSES 448/2011, art. 4 | 16,82 % |
| 03/2013 | Res. ANSES 30/2013, art. 4 | 15,18 % |
| 03/2014 | Res. ANSES 27/2014, art. 4 | 11,31 % |
| 09/2015 | Res. ANSES 396/2015, art. 4 | 12,49 % |
| 03/2016 | Res. ANSES 28/2016, art. 4 | 15,35 % |
| 06/2018 | Res. SSS 6/2018, art. 1 | 5,69 % |
| 06/2019 | Res. SSS 8/2019, art. 1 | 10,74 % |
| 09/2020 | Decreto 692/2020, art. 1 | 7,50 % |
| 12/2021 | Res. ANSES 243/2021, art. 1 | 12,11 % |
| 06/2022 | Res. ANSES 128/2022, art. 1 | 15,00 % |
| 09/2023 | Res. ANSES 186/2023, art. 1 | 23,29 % |
| 03/2024 | Res. ANSES 38/2024, art. 1 | 27,18 % |

Además se releyó la Res. ANSES 186/2024: art. 1 (41,48 %) y art. 2 (8,83 %) y, en los considerandos, el 27,40 % de
abril en conjunto y el 11,01 % de mayo, como dice el CSV. Todas las páginas se consultaron el 12/12/2026 en el link
de la columna `link`.

**Conclusión.** No se cambió ningún valor del CSV. Con esto se cumple el doble control del ADR 0024 para la serie de
movilidad. Siguen abiertos, porque son criterio del abogado y no de transcripción, los meses dudosos de arriba
(03/2020, 04/2024, 05/2024 y 06/2024).

## tasa-pasiva-bcra.csv

Tasa pasiva promedio del BCRA para uso de la justicia (Comunicado 14290, 05/08/1991): **porcentaje acumulado** desde la
base 01/04/1991, un valor por **día corrido**, del 01/04/1991 al 14/12/2026 (13.042 días, sin huecos). Columnas
`fecha;valor` (fecha AAAA-MM-DD, valor con punto decimal, tal cual lo publica el BCRA). La usa la ficha R016.

- **Qué es:** cada día capitaliza la tasa efectiva mensual promedio de caja de ahorros y plazo fijo del segundo día hábil
  anterior (notas metodológicas del BCRA, `tasmet.pdf`, marzo 2026, págs. 4 a 9). Por eso el BCRA publica valores un par
  de días por delante.
- **Cómo se usa** (texto del Comunicado 14290 y de `tasmet.pdf`): interés entre dos fechas =
  [(100 + valor del día final) ÷ (100 + valor del día anterior al inicio) − 1] × 100.
- **Fuente:** API oficial del BCRA, variable 43 "Tasa de interés Comunicado P 14.290 (Uso de justicia)":
  `https://api.bcra.gob.ar/estadisticas/v4.0/monetarias/43?desde=AAAA-MM-DD&hasta=AAAA-MM-DD` (bajada el 12/12/2026).

### Doble control (12/12/2026)

- Contra el archivo de texto oficial del BCRA
  [`tas5_ser.txt`](https://www.bcra.gob.ar/archivos/Pdfs/PublicacionesEstadisticas/tas5_ser.txt) (serie 3539): los
  **13.042 días son idénticos**, sin un día de más ni de menos.
- Contra el ejemplo de `tasmet.pdf`: 31/08/2021 = 3.405,3887 y 01/09/2022 = 4.641,7722 (35,27 %). Iguales.
- Contra la Com. "B" 13239: 01/09/2026 = 26.863,9116 y 30/09/2026 = 27.245,1710. Iguales.
- Contra el informe "Diferencias" de CD-001: capital [dato del caso privado] de 01/2026 con intereses desde el 31/01/2026 hasta el
  31/10/2026 da 14,9614 % y **[dato del caso privado]**, igual al informe al centavo (ficha R016, caso 5).

Para actualizarla: `python herramientas/tasa_pasiva.py --escribir` baja de la API los días nuevos y los agrega al final
solo si el último día cargado coincide, no hay huecos y el acumulado no baja (si no, informa y no escribe). Con el
interruptor de la carga automática encendido, el flujo `valores-oficiales.yml` lo corre dos veces por semana y abre el PR.

## smvm.csv

- **Qué es:** salario mínimo, vital y móvil (SMVM) mensual, en pesos, que fija el Consejo Nacional del Empleo, la
  Productividad y el Salario Mínimo, Vital y Móvil (CNEPySMVM) por resolución. Lo usa el piso del 82 % del SMVM en el
  haber reclamado (art. 125 bis, Ley 24.241, desde 01/2018; ficha pendiente, #155).
- **Columnas:** `mes;smvm;norma;link`. Una fila por mes con la resolución (y el inciso) que fija ese valor y el link al
  texto oficial (Boletín Oficial o argentina.gob.ar). Si en un mes no hubo resolución nueva, la fila lo dice ("sin
  resolucion nueva: sigue ...") y repite el valor.
- **Rango:** 01/2018 a 04/2027, **112 meses**, sin huecos. Los meses futuros salen de resoluciones ya publicadas que
  fijan el cronograma por adelantado (Res. 4/2026 llega hasta 04/2027).
- **Origen:** une las dos transcripciones de `../investigacion-reajuste/` (01/2018-01/2024 y 02/2024-04/2027), hechas
  resolución por resolución el 12/12/2026. Se unieron el 14/12/2026 (#146).
- **Doble control (14/12/2026):** los 112 meses coinciden con la serie `57.1_SMVMM_0_M_34` de la API de series de
  datos.gob.ar (fuente secundaria), sin ninguna diferencia.
- **A validar:** 09/2021 (REA-45): la Res. 6/2021 y la Res. 11/2021 fijan valores distintos desde la misma fecha; el
  CSV usa 31.104 (Res. 11/2021), como la serie oficial.
- **Resoluciones nuevas:** el flujo `valores-oficiales.yml` (carga automática) busca en el Boletín Oficial las
  resoluciones del Consejo que todavía no están en este CSV y abre un issue para transcribirlas. No las carga solo:
  cada resolución trae su propio cronograma y se transcribe y controla a mano, igual que las disposiciones de índices.
- Todavía **no** está embebido en el programa: se suma cuando lo use una regla (ficha del piso del 82 %).

## valores-mensuales-2009-2024.csv

Transcripción hecha el 14/12/2026 por el investigador previsional (#147).

- **Qué es:** los valores mensuales de ANSES de **03/2009 a 06/2024** inclusive: haber mínimo garantizado, haber
  máximo, PBU y bases imponibles mínima y máxima (art. 9, Ley 24.241). Es el tramo anterior al CSV embebido de R010
  (`src/PrevisionAR.Web/ValoresOficiales/valores-mensuales.csv`, que arranca en 07/2024). **No** está embebido en el
  programa: se suma cuando lo pida una ficha.
- **Columnas:** las mismas que el CSV de R010:
  `mes;movilidad;haber_minimo;haber_maximo;pbu;base_imponible_minima;base_imponible_maxima;norma;fuente`.
  - `movilidad`: porcentaje del aumento de ese mes, como lo escribe la norma (11,69 % → `11.69`). Vacío en los meses
    sin aumento y en 03/2020 (ver abajo). Es la misma serie de `movilidad-2009-2024.csv`, pero en porcentaje y no en
    fracción.
  - Montos con punto decimal, sin separador de miles, con los decimales de la norma (03/2013: `2165`; 06/2018 PBU:
    `3825.00`).
  - `norma`: resolución y artículos que fijan los montos, con fecha del Boletín Oficial; desde 2018, también la norma
    que fija el porcentaje. Meses sin resolución nueva: "sin resolucion nueva: sigue ..." y se repite el valor.
  - `fuente`: la página oficial que se abrió para leer los montos.
- **Rango:** 03/2009 a 06/2024, **184 filas**, sin huecos ni repetidos (se comprobó mes por mes). Sigue sin corte con
  07/2024 del CSV de R010: 206.931,10 × 1,0418 = 215.580,82.
- **Celdas vacías:** solo `movilidad` (meses sin aumento y 03/2020). **Ningún monto quedó vacío**: los 46 aumentos
  tienen su resolución leída en fuente oficial.

### Quién fija los montos, por época

- **03/2009 a 09/2017:** la misma resolución de ANSES que fija la movilidad (arts. 4 a 8: movilidad, haber mínimo,
  haber máximo, bases imponibles y PBU). En 2017 se usaron las resoluciones de jubilaciones (34-E y 176-E).
- **03/2018 a 03/2024:** una resolución de ANSES propia (arts. 1 a 4: haber mínimo, haber máximo, bases imponibles,
  PBU). El porcentaje sale de otra norma: Secretaría de Seguridad Social (2018-2019), decretos (2020) o resolución de
  ANSES aparte (2021-2024). Las dos se citan en `norma`.
- **04/2024 a 06/2024:** Res. ANSES 62/2024, 97/2024 y 188/2024, con los aumentos del DNU 274/2024.

### Fuentes

Todas consultadas el 14/12/2026, en argentina.gob.ar/normativa (InfoLEG), el Boletín Oficial o la biblioteca de ARCA.
El link exacto de cada resolución está en la columna `fuente`. Los buscadores y sitios privados (Liga del Consorcista,
blogs contables, prensa) se usaron solo para encontrar el número de la resolución de cada mes; ningún valor se tomó de
ellos.

### Cómo se controló

1. **Continuidad:** 184 filas, de 2009-03 a 2024-06, cada mes en la línea que le corresponde; los meses de aumento
   coinciden línea por línea con `movilidad-2009-2024.csv`.
2. **Cadena con la movilidad (las cinco columnas, los 46 aumentos):** se comprobó a mano que cada valor nuevo sea el
   anterior × (1 + movilidad). Todos cierran con diferencias de redondeo de **0 a 5 centavos** (las mayores, en la base
   imponible máxima, que ANSES calcula sin redondear el valor anterior), salvo las excepciones de abajo. Es un control
   independiente de la lectura: un dígito mal copiado rompe la cadena.
3. **Sitios privados como segunda fuente (solo control):** para 2018-2024 los resúmenes de la Liga del Consorcista y
   blogs contables coinciden con la norma. En 09/2018 (8.637,13), 03/2019 (10.410,37), 06/2020 (16.864,05), 09/2021
   (25.922,42), 12/2022 (50.124,26), 09/2023 (87.459,76) y 03/2024 (134.445,30) la prensa había publicado cifras con
   centavos distintos; se usó siempre la de la norma.
4. **Pendiente para el doble control completo del ADR 0024:** no se pudo leer una tabla oficial completa de otra fuente
   (los PDF de "Indicadores monetarios de la seguridad social" no se pudieron abrir con las herramientas disponibles).
   Antes de embeber la serie conviene un script que compare los 184 meses contra esa tabla o que rehaga la cadena del
   punto 2 con todos los decimales.

### Excepciones a la cadena (no son errores de transcripción)

- **03/2009 (inicio):** la PBU de 364,10 sale de 326 (Ley 26.417, art. 4; ver `../investigacion-reajuste/ampo-mopre-pbu.csv`)
  × 1,1169 = 364,11. Diferencia de un centavo.
- **03/2020, Decreto 163/2020:** haber mínimo y máximo = anterior × 1,023 **más $ 1.500** (cierran al centavo: 15.891,49
  y 106.934,71). La PBU sube **solo el 2,3 %** (6.799,08), sin la suma fija. Las bases imponibles suben **9,38 %**: los
  considerandos de la Res. ANSES 76/2020 dicen que se actualizan por la variación del RIPTE del tercer trimestre de
  2019, según una resolución del MTEySS. La columna `movilidad` queda vacía, igual que en `movilidad-2009-2024.csv`.
- **03/2021, PBU:** no sale de la PBU de 12/2020 (8.144,14) sino de **$ 8.707,78**, que fija el Decreto 104/2021 según los
  considerandos de la Res. ANSES 48/2021; 8.707,78 × 1,0807 = 9.410,50. Las otras cuatro columnas siguen la cadena.
- **03/2024, PBU:** la Res. ANSES 39/2024, art. 4, dice $ 61.502,69 (en letras y en números), pero 48.358,70 × 1,2718
  da **61.502,59**. El mes siguiente confirma que ANSES calculó con 61.502,59: 61.502,59 × 1,2740 = 78.354,30, que es la
  PBU de 04/2024 (con 61.502,69 daría 78.354,43). En el CSV quedó **61502.69, tal cual la norma**. Diez centavos.
- **04/2024 a 06/2024:** los montos cierran con los porcentajes del CSV de movilidad (27,40 %, 11,01 % y 8,83 %), que
  son los dudosos ya explicados en la sección de `movilidad-2009-2024.csv`.
- **06/2024, haber máximo:** el art. 2 de la Res. ANSES 188/2024 dice que el haber máximo de $ 1.392.450,38 rige "a
  partir del mes de mayo de 2024", mientras los otros artículos dicen junio. La cuenta (1.279.472,92 × 1,0883) indica
  junio, y la Res. ANSES 97/2024 ya había fijado el de mayo. No se encontró fe de erratas. Se cargó en 06/2024.
- **Cambios de tope:** fuera de los casos de arriba, no hubo cambios de tope ni de base que no siguieran la movilidad
  en este período.

### Dudas para el previsionalista

- **03/2020:** qué porcentaje usar para ese mes cuando se necesite uno (ya planteado en `movilidad-2009-2024.csv`).
- **03/2024, PBU:** si se usa 61.502,69 (texto de la norma) o 61.502,59 (lo que surge de la cuenta y usa ANSES el mes
  siguiente).
- **06/2024, haber máximo:** confirmar que el "mayo" del art. 2 de la Res. ANSES 188/2024 es un error material y que el
  tope rige desde junio.
