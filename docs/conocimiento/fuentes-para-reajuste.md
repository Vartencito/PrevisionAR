# Fuentes de datos para el reajuste de haberes

Relevamiento del 12/12/2026 (investigador previsional). Objetivo: saber de dónde sale, en fuente oficial, cada dato externo que usan los informes de reajuste, retroactivo e intereses de un programa comercial. No es una ficha: no decide criterios ni fórmulas. Las dudas van a `preguntas-previsionalista.md`, sección "Reajuste (REA-n)".

Ya relevado en otros archivos (no se repite acá): índices de actualización de remuneraciones de la SSS (`indices-de-actualizacion.md`, ADR 0024) y valores mensuales de ANSES desde 07/2024 (`valores-oficiales-mensuales.md`, ficha R010).

Todas las páginas citadas se abrieron el 12/12/2026. Donde dice "sin verificar" es porque solo se vio un resumen o un fragmento, no el texto.

## Tabla resumen

| Dato | Fuente oficial | Formato | Desde | Frecuencia | ¿Automatizable? |
|------|----------------|---------|-------|------------|-----------------|
| RIPTE | Subsecretaría de Seguridad Social (Min. de Capital Humano) | PDF con capa de texto | 07/1994 | Mensual, hasta ~45 días después del mes | Parcial: el PDF no tiene nombre fijo. La API de datos.gob.ar es secundaria y tuvo un error (ver abajo) |
| ISBIC (salarios básicos industria y construcción) | Ex MTEySS, Secretaría de Seguridad Social | PDF con capa de texto | 01/1988 | Serie cerrada (último dato 09/2016) | Sí, una sola vez (no cambia) |
| Movilidad 03/2009 a 06/2024 | Resoluciones de ANSES / SSS por cada aumento | PDF/HTML en Boletín Oficial | 03/2009 | Semestral, luego trimestral | No: no se encontró una tabla oficial completa |
| Movilidad desde 07/2024 | Resolución mensual de ANSES (ya en R010) | HTML en B.O. | 07/2024 | Mensual | Ya resuelto en el repo |
| MOPRE | Decreto 833/97 y resoluciones conjuntas anuales | HTML/PDF | 1997 | Anual (de hecho quedó fijo en $80) | No hace falta: es un valor fijo |
| PBU anterior a 03/2009 | Decretos de cada aumento | B.O. | 1994 | Irregular | Sin verificar |
| Índice de salarios INDEC | INDEC | CSV, XLS | 10/2015 en la serie actual (base oct-2016) | Mensual | Sí (CSV público) |
| Índice de salarios INDEC 2001-2015 | INDEC, sitio anterior | XLS | 10/2001 | Serie cerrada | Sin verificar (no se abrió el archivo) |
| SMVM | Consejo Nacional del Empleo, la Productividad y el SMVM (resoluciones en B.O.) | HTML en B.O. | 1965 (serie de datos.gob.ar) | Cuando sale cada resolución | Parcial: la resolución es oficial; la serie CSV es secundaria y coincidió en lo controlado |
| Tasa pasiva BCRA "uso de la Justicia" (Com. 14290) | BCRA | API JSON (Estadísticas v4.0, variable 43), XLS por año, XLS histórico, TXT, PDF mensual | 01/04/1991 | Diaria, todos los días corridos (publicación mensual en Com. "B") | Sí: API pública sin registro (verificada el 12/12/2026) |

## 1. RIPTE

- **Qué es y quién lo publica:** remuneración imponible promedio de los trabajadores estables. Lo publica la Subsecretaría de Seguridad Social. Página: [argentina.gob.ar/trabajo/seguridadsocial/ripte](https://www.argentina.gob.ar/trabajo/seguridadsocial/ripte).
- **Archivo:** un PDF que se reemplaza cada mes. El abierto fue [ripte_septiembre_2026-mdch.pdf](https://www.argentina.gob.ar/sites/default/files/ripte_septiembre_2026-mdch.pdf): 11 páginas, con texto seleccionable. Trae por mes el monto en pesos, la variación, un índice base 07/1994 = 100 y un "índice no decreciente" de uso exclusivo para riesgos del trabajo (Res. ex MTEySS 467/2021).
- **Rango:** desde 07/1994 ($ 874,87) hasta 09/2026 ($ 2.022.244,09).
- **Metodología:** Res. SSS 2-E/2018, art. 5 y Anexo II ([argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/306850/texto), B.O. 15/02/2018).
- **Descarga automática:** no hay login ni captcha, pero el nombre del PDF cambia cada mes y el link de la página estaba roto el día de la consulta. Se puede leer, pero hay que buscar el archivo nuevo a mano.
- **Fuente secundaria:** la API de series de tiempo de datos.gob.ar, serie `158.1_REPTE_0_0_5` ([CSV](https://apis.datos.gob.ar/series/api/series/?ids=158.1_REPTE_0_0_5&format=csv)). Publicada por la Subsecretaría de Programación Macroeconómica, no por quien elabora el RIPTE. Coincidió con el PDF de 03 a 07/2026, pero **08/2026 figura con el valor de junio** (1.915.878,76 en vez de 1.982.518,19). No sirve sin control contra el PDF.

## 2. ISBIC (salarios básicos de la industria y la construcción)

- **Fuente:** página [argentina.gob.ar/trabajo/seguridadsocial/isbic](https://www.argentina.gob.ar/trabajo/seguridadsocial/isbic) y PDF [indice_isbic.pdf](https://www.argentina.gob.ar/sites/default/files/indice_isbic.pdf) (Secretaría de Seguridad Social, informe de septiembre 2016, 10 páginas con texto).
- **Contenido:** mensual de 01/1988 a 09/2016, base 1988 = 100, dos columnas: personal **calificado** y **no calificado**. Datos definitivos hasta 08/2015 y provisorios de 09/2015 a 09/2016. Elaborado con datos de las direcciones de Programación Económica y de Negociación Colectiva.
- **Algunos valores (no calificado):** 01/2009 1.207.779,6; 02/2009 1.213.938,4; 03/2009 1.218.476,5.
- **En la misma página:** informe metodológico (`informe_isbic.pdf`) y anexos (`anexos_informe_isbic.pdf`).
- **Serie anterior del INDEC:** "Salarios básicos de convenio de la industria y la construcción", en la biblioteca del INDEC (`biblioteca.indec.gob.ar/bases/minde/2mi354.pdf`). No se abrió.
- **Automatizable:** sí, una sola vez, porque la serie está cerrada. Conviene cargarla con doble control, como los índices de la SSS (ADR 0024).

## 3. Movilidad desde 03/2009

- **Fórmulas por ley:**
  - Ley 26.417 (B.O. 16/10/2008): el art. 6 sustituye el art. 32 de la Ley 24.241 (fórmula en el anexo) y el art. 15 fija el primer ajuste en marzo 2009. Ajuste semestral (marzo y septiembre). Texto en la [biblioteca de ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01).
  - Ley 27.426: ajuste trimestral (70 % IPC + 30 % RIPTE).
  - Ley 27.541 (diciembre 2019): suspendió la fórmula; en 2020 los aumentos salieron por decreto.
  - Ley 27.609: nueva fórmula desde 2021.
  - DNU 274/2024: movilidad mensual por IPC desde 07/2024 (ya en R010).
- **Resumen oficial de las fórmulas:** documento de trabajo del Observatorio de la Seguridad Social de ANSES sobre la ley de movilidad (diciembre 2020). Trae las fórmulas, no la tabla de porcentajes.
- **Tabla de porcentajes:** **no se encontró una tabla oficial completa** de 03/2009 a 06/2024. Cada aumento sale en una resolución (de la SSS o de ANSES, según la época) o en un decreto (2020). **Actualización 12/12/2026:** se relevaron una por una en `series-para-reajuste/movilidad-2009-2024.csv`, con la norma y el link de cada aumento y los meses dudosos explicados en `series-para-reajuste/README.md`.
- **Fuentes oficiales que podrían tenerla (sin verificar):**
  - El Boletín Estadístico de la Seguridad Social (BESS) es trimestral y viene en Excel: [página](https://www.argentina.gob.ar/trabajo/seguridadsocial/bess), por ejemplo `estadisticas_de_seguridad_social_indicadores_09-2026.xlsx`, de 16 hojas. No se pudo leer el contenido.
  - Los "Indicadores monetarios de la seguridad social" (IMSS) salen en un PDF mensual desde 03/2021: [página](https://www.argentina.gob.ar/trabajo/seguridadsocial/imss). El de 11/2026 trae movilidad 1,93 %, haber mínimo $ 444.158, PBU $ 203.182, bases $ 149.592 / $ 4.861.685, SMVM $ 398.800 y el RIPTE.
- **Fuente secundaria:** sitios privados como jorgevega.com.ar publican la tabla completa. Por ADR 0024, sirven solo para tomar números y controlarlos contra la resolución de cada aumento.

## 4. MOPRE, PBU y salarios INDEC 2002-2006

- **AMPO en el texto original de la Ley 24.241** ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/norma.htm)): la PBU valía 2,5 AMPO (art. 20), el art. 21 definía el AMPO y el art. 9 fijaba la base mínima en 3 AMPO.
- **Decreto 833/97** (B.O. 29/08/1997, [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-45405/texto)): reemplaza el AMPO por el MOPRE (art. 1) y aplica el cambio a todas las referencias (art. 3). Dice que el valor se fija por año, pero **no trae el valor inicial**.
- **MOPRE $ 80:** Res. Conjunta 99/1999 (MTySS) y 330/1999 (MEyOySP), art. 1, que fija $ 80 para 1999 (B.O. 22/03/1999). Texto leído en el [repositorio del Ministerio de Salud](https://e-legis-ar.msal.gov.ar/htdocs/legisalud/migration/pdf/2864.pdf). **No se encontraron** las resoluciones de los años siguientes que lo mantuvieron.
- **Fin del MOPRE en las prestaciones:** la Ley 26.417, art. 13, reemplaza las referencias al MOPRE por una proporción del haber mínimo. El art. 4 fija la PBU en $ 326.
- **No confundir:** el Decreto 404/2019 vincula el MOPRE al haber mínimo solo para las multas de riesgos del trabajo (Ley 24.557), no para la PBU.
- **Valores de la PBU entre 1994 y 2009:** salieron por decretos de aumento. **Sin verificar** (no se relevaron).
- **Índice de salarios del INDEC:**
  - **Serie actual:** desde 10/2015, base octubre 2016 = 100. Archivos: [indice_salarios.csv](https://www.indec.gob.ar/ftp/cuadros/sociedad/indice_salarios.csv), [variacion_indice_salarios.csv](https://www.indec.gob.ar/ftp/cuadros/sociedad/variacion_indice_salarios.csv), [variaciones_salarios_10_26.xls](https://indec.gob.ar/ftp/cuadros/sociedad/variaciones_salarios_10_26.xls) y metadatos. Último informe abierto: agosto 2026, publicado el 21/10/2026.
  - **Advertencia del INDEC:** los datos de 2007 a 2015 se toman con reservas por la emergencia estadística.
  - **Serie 2001-2012** ("nivel general", la que usó el fallo Badaro para 2002-2006): según el sitio anterior del INDEC está en `sitioanterior.indec.gob.ar/ftp/cuadros/economia/serie_is_2012.xls`. **No se abrió.**

## 5. Salario mínimo, vital y móvil (SMVM)

- **Norma:** resoluciones del Consejo Nacional del Empleo, la Productividad y el SMVM, publicadas en el B.O. La última encontrada es la Res. 4/2026 (B.O. 02/09/2026, [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/429565/texto)). Su art. 1 fija los valores mensuales:

  | Mes | SMVM |
  |-----|------|
  | 09/2026 | $ 383.800 |
  | 10/2026 | $ 391.200 |
  | 11/2026 | $ 398.800 |
  | 12/2026 | $ 406.400 |
  | 01/2027 | $ 414.200 |
  | 02/2027 | $ 422.000 |
  | 03/2027 | $ 429.600 |
  | 04/2027 | $ 437.000 |

  También fija el valor por hora.
- **Serie histórica:** datos.gob.ar, serie `57.1_SMVMM_0_M_34` (mensual; hay variantes diaria y por hora), desde 1965. Coincidió con la Res. 4/2026 de 09/2026 a 04/2027. Es secundaria: para meses viejos hay que controlar contra cada resolución.
- La ley que crea el Consejo (Ley 24.013) no se abrió.

## 6. Tasa pasiva BCRA para uso de la Justicia (Comunicado 14290)

- **Publicación mensual:** una Comunicación "B" con un anexo de valores diarios. Ejemplo: [Com. "B" 13239](https://www.bcra.gob.ar/archivos/Pdfs/Comytexord/B13239.pdf) del 01/10/2026. Trae la columna "Com. 14290 – Uso de la Justicia", base 01/04/1991, en porcentaje acumulado: 01/09/2026 = 26.863,9116; 30/09/2026 = 27.245,1710.
- **Archivos de series:**
  - [indAAAA.xls](https://www.bcra.gob.ar/archivos/pdfs/PublicacionesEstadisticas/ind2026.xls): un archivo por año.
  - [diar_ind.xls](https://www.bcra.gob.ar/archivos/Pdfs/PublicacionesEstadisticas/diar_ind.xls): la serie histórica.
  - [tas5_ser.txt](https://www.bcra.gob.ar/archivos/Pdfs/PublicacionesEstadisticas/tas5_ser.txt): texto plano.
  - No piden login. El formato interno de los XLS no se pudo leer.
- **Metodología:** [tasmet.pdf](https://www.bcra.gob.ar/archivos/Pdfs/PublicacionesEstadisticas/tasmet.pdf) (actualizado en marzo 2026).
  - Cómo se arma la serie: capitaliza todos los días la tasa diaria equivalente a la tasa efectiva mensual ponderada de caja de ahorros y plazo fijo.
  - Cómo calcula el interés el BCRA: recomienda tomar el valor del día hasta el que corre el interés (tm) y el del **día anterior** al inicio (t0). Interés = (100 + tm) ÷ (100 + t0) − 1.
  - Ejemplo del propio documento: $ 100 del 01/09/2021 al 01/09/2022 dan $ 135,27.
- **Texto del comunicado 14290** (abierto el 12/12/2026, [P14290.pdf](https://www.bcra.gob.ar/archivos/Pdfs/comytexord/P14290.pdf), escaneado, 1 página, fechado 05/08/1991):
  - Lo dicta el BCRA según el art. 10 del Decreto 941/91, como serie de tasa pasiva que "podrá ser utilizada por los Jueces" (art. 622 del Código Civil de entonces).
  - La serie capitaliza día a día la tasa diaria equivalente a la tasa efectiva mensual promedio ponderada de caja de ahorros común y plazo fijo, del **segundo día hábil anterior** a la fecha informada.
  - Trae la misma fórmula de tasmet: i = [(100 + tm) ÷ (100 + t0) − 1] × 100, con t0 = valor del "día anterior a partir del cual se devengan los intereses". Los datos se recopilan cada mes en una Com. "B".
- **Qué es el número publicado:** un **porcentaje acumulado** desde la base 01/04/1991 (no una tasa diaria ni un coeficiente). Factor entre dos fechas = (100 + valor final) ÷ (100 + valor del día anterior al inicio). Tasmet, págs. 4 a 9: hoy pondera saldos de caja de ahorros y montos efectivamente depositados a plazo fijo (30-59 días y 60 o más); la fórmula vigente sale de la Com. "A" 3052 (punto 5.5, desde 23/12/1999). La cobertura cambió: hasta 08/2000 una muestra de bancos de CABA y GBA; desde 07/2010 todo el país.
- **Ejemplo verificado contra la API (12/12/2026):** tasmet usa t0 = 3.405,3887 (31/08/2021) y tm = 4.641,7722 (01/09/2022) → 35,27 %. La API del BCRA da 3405,3887 para el 31/08/2021, igual que el documento.
- **API oficial del BCRA (Estadísticas v4.0), abierta el 12/12/2026:**
  - Lista de variables: [api.bcra.gob.ar/estadisticas/v4.0/monetarias](https://api.bcra.gob.ar/estadisticas/v4.0/monetarias). La **variable 43** es "Tasa de interés Comunicado P 14.290 (Uso de justicia)", categoría "Principales Variables", unidad "En porcentaje", desde 1991-04-01; último dato al consultar: 2026-12-12 = 28.268,4485.
  - Serie: `https://api.bcra.gob.ar/estadisticas/v4.0/monetarias/43?desde=AAAA-MM-DD&hasta=AAAA-MM-DD`. Devuelve JSON con `results[0].detalle[]` de pares `fecha` / `valor` y `metadata.resultset` (`count`, `offset`, `limit` = 1000 por página). Trae **todos los días corridos** (09/2026: 30 registros).
  - Controles: 01/04/1991 = 0,1005; 01/09/2026 = 26.863,9116 y 30/09/2026 = 27.245,1710 (igual que la Com. "B" 13239).
  - En la lista **no se encontró** la TIM ni la tasa de la Ley 27.802 (se revisaron unas 1.000 variables, hasta el id 1021).
- **Archivo TXT `tas5_ser.txt`:** sin encabezado, separador `;`, fecha DD/MM/AAAA, punto decimal, tres columnas: código de serie, fecha y valor. Mezcla varias series (A1828, CCCN, CER, UVA, UVI, ICL) identificadas solo por un código numérico (por ejemplo, 8764 a 8767 son series que empiezan el 30/09/2023, las de la Com. "A" 7847). **No se identificó el código de la serie 14290** porque el archivo pesa unos 3,9 millones de caracteres. Para el programa conviene usar la API (variable 43) o el XLS.
- **XLS** (`diar_ind.xls`, `ind2026.xls`): no se pudieron descargar ni leer con las herramientas de esta investigación.
- **Series nuevas:** en el mismo documento figuran la TIM (Res. de Directorio 1/26, base 03/06/1993, para el art. 768 inc. c del CCCN) y una "tasa pasiva Ley 27.802, art. 55, inc. a" (Res. de Directorio 45/26, base 03/06/1993, para créditos laborales). Ninguna nombra a la seguridad social. Qué tasa corresponde a cada juicio es criterio judicial (pregunta REA-5).
- **El dato no es de ANSES:** la tasa la elige la sentencia. El BCRA solo publica la serie.

### 6.1 Qué tasa usan en lo previsional (fuentes oficiales abiertas el 12/12/2026)

- **Ley 27.260, art. 6** (B.O. 22/07/2016, [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/263691/texto)): para los acuerdos de la Reparación Histórica, las diferencias "devengadas mes a mes" entre el haber reajustado y el percibido llevan intereses hasta el pago, con la "Tasa Pasiva Promedio que publica el Banco Central". **No nombra el Comunicado 14290** ni dice desde qué día corren.
- **CSJN, "Spitale" (Fallos 327:3721, 14/09/2004):** **no se abrió el texto oficial.** Su doctrina sale de dos cédulas oficiales de la Secretaría de Jurisprudencia de la CSJN:
  - **"Argento"** (A. 458. XL, [cédula](http://sjconsulta.csjn.gov.ar/sjconsulta/impresiones/analisisDocumental.html?idAnalisisDocumental=700356)) remite a Spitale. La tasa pasiva promedio del BCRA "es adecuadamente satisfactoria del menoscabo patrimonial", por la índole previsional y el carácter alimentario de la deuda.
  - **"Cahais"** (C. 928. XLI, [cédula](https://sjconsulta.csjn.gov.ar/sjconsulta/impresiones/analisisDocumental.html?idAnalisisDocumental=736932); la fecha no figura en la cédula) dice que el Congreso adoptó el criterio de Spitale en la Ley 27.260, art. 6.
- **Tasa activa del Banco Nación:** en fuentes oficiales solo aparece en la **disidencia** del juez Maqueda en "Cahais", que la propone para créditos previsionales. No es la mayoría.
- **Ejemplo de primera instancia:** Juzgado Federal de la Seguridad Social n.º 8, sentencia definitiva del 15/09/2025 (expte. CSS 50228/2022, [PDF en csjn.gov.ar](https://www.csjn.gov.ar/tribunales-federales-nacionales/d/sentencia-SGU-7bd57f0a-a9fd-4c22-95e7-acdce9df5ef3.pdf)). Manda liquidar intereses "desde que cada suma fue debida" con la "tasa pasiva promedio mensual" del BCRA y cita Spitale. Tampoco nombra el Comunicado 14290.
- **TIM y tasa de la Ley 27.802:** no se encontró ninguna sentencia de la seguridad social que las use.
- **Duda que queda (REA-5):** las sentencias dicen "tasa pasiva promedio (mensual) que publica el BCRA" sin nombrar la serie. Que sea la del Comunicado 14290 (la única "para uso de la justicia") es práctica de las liquidaciones, no texto expreso. También queda abierto desde qué fecha corre cada mes (el devengamiento, el día 1 o el día de pago).

## 7. Normas citadas en los informes

| Tema | Norma y artículo | Link oficial | Estado |
|------|------------------|--------------|--------|
| Haber máximo de las prestaciones otorgadas después de la Ley 24.463 | Ley 24.463, art. 9, inc. 3 (texto del Decreto 1199/2004, art. 4): hasta que el Presupuesto cumpla el art. 17 de la Ley 24.241, el haber máximo no supera $ 3.100. La biblioteca vincula el Decreto 764/2006, art. 4, que lo aumentó desde 01/06/2006. El inc. 2 tiene una escala de deducciones para leyes anteriores. | [ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_024463_1995_03_08) | ⚠️ El texto está; el valor del máximo en cada mes sale de las resoluciones de movilidad (desde 07/2024, en R010). Su relación con el criterio del 15 % es judicial (REA-4). |
| Bonificación por zona austral 40 % | Ley 19.485, art. 1 (texto del Decreto 1472/2008, art. 15, B.O. 16/09/2008): coeficiente 1,40 para jubilaciones, pensiones y otras prestaciones de beneficiarios que viven en Río Negro, Neuquén, Chubut, Santa Cruz, La Pampa, Tierra del Fuego, Islas del Atlántico Sur y Carmen de Patagones. El texto original de 1972 decía 1,20. | [InfoLEG, texto actualizado](https://servicios.infoleg.gob.ar/infolegInternet/anexos/140000-144999/144653/texact.htm) · [original](https://www.argentina.gob.ar/normativa/nacional/norma-144653/texto) | ✅ |
| Aporte al INSSJP (PAMI) de los jubilados | Ley 19.032, art. 8, inc. a) (texto de la Ley 25.615, art. 6): 3 % hasta el haber mínimo y 6 % sobre lo que lo excede, incluido el haber complementario. | [ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_019032_1971_05_13) | ✅ El texto lo dice. Sobre qué importe se aplica (con o sin zona austral, el retroactivo) no se investigó (REA-10). |
| Desde cuándo se devenga la jubilación ordinaria (consulta 2026-12-12) | Decreto 679/95 (B.O. 22/05/1995), anexo, reglamentación del art. 19 de la Ley 24.241, punto 1: la PBU "se devengará desde la presentación de la solicitud", si a esa fecha el peticionario ya tenía derecho. El mismo anexo, art. 24 inc. a), define el cese como la extinción de la relación laboral o la solicitud, lo que ocurra primero (es para elegir los 120 meses; no fija devengamiento de la PC ni de la PAP). Ley 18.037 (t.o. 1976), art. 44 inc. a): pagaba desde el día en que se dejó de cobrar remuneración; esa ley fue derogada por la Ley 24.241, art. 168 (salvo el art. 82), aunque el art. 156 la deja como supletoria. | [Decreto 679/95](https://www.argentina.gob.ar/normativa/nacional/norma-19348/texto) · [Ley 18.037 t.o. 1976, ARCA](https://biblioteca.afip.gob.ar/dcp/TOR_C_018037_1976_11_16) · [Ley 24.241, InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) | ⚠️ Expreso para la PBU. Que la PC y la PAP sigan la misma fecha es práctica, no texto expreso. |
| Proporcional de días del primer mes (consulta 2026-12-12) | **No se encontró norma** (búsqueda en argentina.gob.ar, InfoLEG y ANSES). El informe de referencia cuenta los días con un mes de 30 días (por ejemplo, una solicitud del 20/01 da 11/30: 30 − 20 + 1); con los días reales de enero serían 12/31. | — | ❓ Convención de cálculo: la confirma el abogado. |
| Prescripción de las diferencias (consulta 2026-12-12) | Ley 18.037 (t.o. 1976), art. 82, vigente por la excepción del art. 168 de la Ley 24.241: los derechos a los beneficios son imprescriptibles; prescribe al año la obligación de pagar haberes (incluidos reajustes) devengados antes de la solicitud y a los dos años los devengados después; la solicitud interrumpe el plazo. Ley 24.241, art. 14 inc. e): las prestaciones son imprescriptibles, salvo las del art. 17, que se rigen por ese art. 82. La página de ARCA marca el art. 82 como "derogado" en su índice, pero la nota general reproduce la excepción. | [Ley 18.037 t.o. 1976, ARCA](https://biblioteca.afip.gob.ar/dcp/TOR_C_018037_1976_11_16) · [Ley 24.241, InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) | ✅ El texto lo dice. Cómo se cuenta (desde el reclamo administrativo, mes a mes) es aplicación: lo confirma el abogado. |
| SAC (aguinaldo) proporcional | Ley 23.041, art. 1 (B.O. 04/01/1984): 50 % de la mayor remuneración del semestre. Decreto 1078/84, art. 1 y 2: proporcional al tiempo trabajado en el semestre. Las dos normas hablan de trabajadores; **no nombran a jubilados**. | [Ley 23.041](https://www.argentina.gob.ar/normativa/nacional/ley-23041-28165/texto) · [Decreto 1078/84](https://www.argentina.gob.ar/normativa/nacional/decreto-1078-1984-105143/texto) | ⚠️ No se encontró la norma que regula el haber anual complementario de las prestaciones ni su proporcional en el mes de alta (REA-11). La Ley 19.032 menciona el "haber complementario" solo para el aporte. |

## 8. Fallos (solo identificación; los criterios los confirma el abogado)

| Fallo | Tribunal y fecha | Qué resolvió (en palabras propias) | Fuente abierta |
|-------|------------------|------------------------------------|----------------|
| "Elliff, Alberto José c/ ANSeS s/ reajustes varios" (E.131.XLIV, Fallos 332:1914) | CSJN, 11/08/2009 | La Res. ANSeS 140/95 se excedió al limitar la actualización de las remuneraciones. Ordena actualizar con el índice de salarios básicos de la industria y la construcción (personal no calificado) hasta la adquisición del derecho, y la movilidad de Badaro hasta 12/2006. | Texto en un sitio privado (ejbombellisuarez.com.ar). **No se abrió el texto oficial de la CSJN**: el sitio sj.csjn.gov.ar no respondió. |
| "Blanco, Lucio Orlando c/ ANSeS s/ reajustes varios" (CSS 42272/2012/CS1-CA1) | CSJN, 18/12/2018 | Confirma Elliff (ISBIC). Declara inconstitucionales la Res. ANSeS 56/2018 y la Res. SSS 1/2018, que usaban un índice combinado: INGR hasta 03/1995, RIPTE de 04/1995 a 06/2008 y movilidad de la Ley 26.417 después (Decreto 807/2016 y Res. SSS 6/2016; corregido el 12/12/2026, ver `investigacion-reajuste/indices-y-jurisprudencia.md`, §2.2). Exhorta al Congreso. Hubo voto concurrente y una disidencia. | [Nota oficial del CIJ](https://www.csjn.gov.ar/archivo-cij/nota-32887-PREVISIONAL---La-Corte-Suprema-falla-a-favor-de-los-jubilados.html) |
| "Quiroga, Carlos Alberto" | CSJN, 11/11/2014 | El reajuste de la PBU se puede pedir en la ejecución de sentencia si se demuestra el perjuicio. **No fija un porcentaje.** | Nota oficial del CIJ (nota-14392) |
| Cámara Federal de la Seguridad Social, Sala III (nota del CIJ del 14/06/2010) | CFSS | Actualiza la PBU congelada en $ 80 con el ISBIC hasta 28/05/2003, aplicando Elliff por analogía. | Nota oficial del CIJ (nota-4306) |
| "Actis Caporale" (Fallos 323:4216) | CSJN, 1999 (las fuentes difieren entre 1999 y 2000) | Los autores lo citan como el fallo del 15 %: el tope del art. 9, inc. 3, de la Ley 24.463 sería confiscatorio si la quita supera ese porcentaje. | **Solo fuentes secundarias.** Texto oficial no abierto (2026-12-12: sjconsulta.csjn.gov.ar solo tiene un formulario de búsqueda que no se pudo usar; la búsqueda web no devolvió el texto). |
| "Villanustre, Raúl Félix s/ jubilación" (V.30.XXII) | CSJN, 17/12/1991 | Citado junto con Actis Caporale sobre los topes. | Solo fuentes secundarias. No se verificó el tomo de Fallos. |
| RIPTE "desde 2020" | ? | **No se identificó un fallo de la CSJN.** Hay fallos de Cámara que usan el RIPTE en lugar del ISBIC: por ejemplo, CFSS Sala 2, "Regalini", 07/09/2026 (resumen en un sitio privado). Ese fallo usa el RIPTE para remuneraciones anteriores a 02/2009, el art. 3 de la Ley 27.426 después, y difiere el planteo contra la Ley 27.609 (cita "Wald", 19/08/2025). | Solo fuentes secundarias (REA-2). |
| "Marinati, Nilda Ana" | ? | **No se encontró** en ninguna fuente, ni oficial ni privada. | REA-3 |

## Qué falta verificar

- Tabla de movilidad de 03/2009 a 06/2024: relevar cada resolución en el B.O.
- Valores de la PBU de 1994 a 2009 y las resoluciones que mantuvieron el MOPRE en $ 80.
- Contenido de los Excel del BESS, de `serie_is_2012.xls` del INDEC y de los XLS del BCRA. Con las herramientas de esta investigación no se pudieron leer.
- Textos oficiales de la CSJN de Elliff, Actis Caporale y Villanustre, en sj.csjn.gov.ar.
- ~~Comunicado P14290 del BCRA~~ (abierto el 12/12/2026, sección 6).
- Texto oficial de "Spitale" (Fallos 327:3721) y fecha de "Cahais", en sj.csjn.gov.ar.
- Código de la serie 14290 dentro de `tas5_ser.txt` y columnas de `ind2026.xls` / `diar_ind.xls`.
