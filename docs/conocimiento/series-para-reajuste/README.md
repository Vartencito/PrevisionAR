# Series para el reajuste: RIPTE e ISBIC

Transcripción de dos series oficiales que usan los informes de reajuste (ver `../informes-de-referencia-reajuste.md` y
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
