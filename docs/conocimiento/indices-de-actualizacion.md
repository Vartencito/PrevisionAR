# Índices de actualización de las remuneraciones (relación de dependencia)

- **Fecha de consulta de todas las fuentes:** 2026-12-09.
- **Qué es este archivo:** cómo funciona la serie oficial que pasa cada una de las 120 remuneraciones a valor actual (columna "importe actualizado" del PRPA), dónde se descarga y una prueba contra el caso dorado CD-001. No es una ficha ni una regla del motor. Si se usa en el motor, tiene que pasar por una ficha (issue #33).
- **Punto de partida (fuente secundaria):** [jorgevega.com.ar, diciembre 2026](https://jorgevega.com.ar/laboral/699-jubilaciones-bases-imponibles-actualizacion-diciembre-2026.html). Reproduce la tabla de la Disposición 10/2026 sin link al B.O. ni explicación de uso. Al 09/12/2026 está desactualizada: ya salió la 15/2026. Ningún dato de este archivo sale de esa página.

## Norma y fuente

| Norma | Qué aporta | Cita breve | Fuente |
|-------|-----------|------------|--------|
| Ley 26.417, art. 2 (según Ley 27.609, art. 4) | Actualización trimestral de las remuneraciones del art. 24 inc. a) de la Ley 24.241 con un índice combinado | "aplicación trimestral de un índice combinado" (considerandos de la Res. SSS 3/2021) | [Biblioteca ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01) (ya citada en R005) |
| Decreto 104/2021, art. 6 | La Secretaría de Seguridad Social elabora y publica el índice en forma trimestral desde el 01/03/2021 | — | Citado en los considerandos de cada disposición (no se abrió el decreto en esta consulta) |
| Res. SSS 3/2021 (B.O. 22/02/2021), art. 2 y Anexo I (IF-2021-13751931-APN-DPE#MT) | Metodología del índice (ver "Forma de la serie") | "en los meses de junio, septiembre, diciembre y marzo" | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/241052/20210222) · [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-347293/texto) · [Anexo I (PDF)](https://argentina.gob.ar/normativa/347293_res3-1_pdf/archivo) |
| Res. SSS 3/2021, art. 4, ap. 1 | Define "cesación de servicios" como la fecha en que se adquiere el derecho: la extinción de la relación o la solicitud | "la que ocurra en último término" | Ídem B.O. |
| Res. SSS 3/2021, art. 4, ap. 2 | Los 10 años son 120 meses con remuneración | — | Ídem |
| Res. SSS 3/2021, art. 4, ap. 3 | **Cómo se aplica:** cada remuneración × (índice del mes de adquisición del derecho ÷ índice del mes devengado) | "el índice correspondiente al del mes de adquisición de derecho" | Ídem |
| Res. SSS 3/2021, art. 4, ap. 4 | **Tope:** las remuneraciones actualizadas no superan la base imponible máxima del art. 9 vigente a la cesación (ap. 1). Exentas las devengadas antes del 01/02/1994 | "no deberán superar el monto máximo de la base imponible" | Ídem |
| Res. SSS 3/2021, art. 5 | Deja sin efecto, entre otros, el **art. 14 de la Res. SSS 6/2009** (la norma del tope que citan BlueCorp y la ficha R009) | — | Ídem |
| Decreto 679/95, reglamentación art. 24, ap. 1 | Define la cesación como la extinción o la solicitud, "la que ocurra primero" (distinto de la Res. SSS 3/2021: pregunta R009-9) | "la que ocurra primero" | [Biblioteca ARCA](https://biblioteca.afip.gob.ar/dcp/DEC_C_000679_1995_05_11) |
| Disposiciones SSSS trimestrales | Cada una fija el índice para un rango de ceses y solicitudes. Lista abajo | "cesen desde ... o soliciten su beneficio desde ..." | Ver tabla |

## Forma de la serie

**Quién la publica.** Hoy, la Subsecretaría de Seguridad Social (SSSS) del Ministerio de Capital Humano, por **disposición** en la primera sección del B.O. El anexo lo prepara la Dirección Nacional de Políticas de la Seguridad Social (DNPSS). En febrero 2024 la firmó la Secretaría de Trabajo (Res. 117/2024) porque la Subsecretaría no tenía titular. Ese mismo mes, la Res. ANSES 39/2024 (art. 6) también remitió al mismo informe de índices.

**Cada cuánto.** Cuatro veces por año. Cada disposición sale entre 2 y 4 semanas antes del corte y rige para quienes **cesen desde** el último día de febrero, mayo, agosto o noviembre, o **soliciten su beneficio desde** el día 1 del mes siguiente. No se encontraron disposiciones mensuales intermedias en 2024-2026: las doce encontradas son trimestrales.

**Qué trae el anexo** (verificado en los anexos de la 5/2026 y la 15/2026):

- Título: "Índice de actualización de las remuneraciones mensuales percibidas por los trabajadores que hubieran prestado tareas en relación de dependencia".
- Dos columnas: **Período** e **Índice**. El índice viene con 25 decimales (los últimos en cero).
- **No es un coeficiente: es un nivel de índice acumulado.** Base 100 en diciembre 2001 (esa fila vale 100,000...). El coeficiente de cada mes sale de dividir dos filas (ap. 3 del art. 4 de la Res. SSS 3/2021).
- Filas: 20 anuales (1950 a 1969) y después una por mes desde enero 1970. La 5/2026 llega a agosto 2026 (700 filas). La 15/2026 llega a febrero 2027 (706 filas). Cada anexo trae la serie **completa** desde 1950, más los 3 meses del trimestre que fija.
- Escalones: hasta 2008 el índice cambia casi todos los meses. Desde marzo 2009 cambia en marzo y septiembre. Desde 2018 cambia cada trimestre: hoy, en marzo, junio, septiembre y diciembre, y repite el valor los dos meses siguientes. Lo dice la metodología del Anexo I de la Res. SSS 3/2021.
- Las filas anteriores no cambian de una disposición a otra en las filas comparadas: 12/2015, 03/2016, 06/2024, 09/2025, 12/2025 y 06/2026 son iguales en la 5/2026 y en la 15/2026.

**Metodología (Anexo I de la Res. SSS 3/2021, en palabras propias).** Parte del índice fijado por la Res. SSS 27/2020. En marzo 2021 hubo un ajuste por única vez. Desde entonces, en cada mes de cambio el índice se multiplica por la variación **trimestral no decreciente del RIPTE**. Por ejemplo, el valor de diciembre usa el RIPTE de septiembre sobre el de junio. Una variación negativa no baja el índice. El anexo solo nombra al RIPTE; no menciona el otro componente que cita la ley (índice del art. 5 de la Ley 27.260). Se anota tal cual, sin interpretar.

**Cómo se aplica (art. 4, ap. 3 y 4, Res. SSS 3/2021):**

1. Mes de adquisición del derecho = mes de la "cesación" del ap. 1.
2. Coeficiente del mes *m* = índice del mes de adquisición ÷ índice del mes *m*.
3. Remuneración actualizada = remuneración × coeficiente.
4. Si la actualizada supera la base imponible máxima vigente a la cesación, se toma el tope (salvo lo devengado antes del 01/02/1994).

**Qué disposición usar.** Cada disposición dice a qué ceses y solicitudes se aplica. Para elegirla hay dos textos que no coinciden: el Decreto 679/95 dice "la que ocurra primero" y la Res. SSS 3/2021, posterior, dice "en último término". El art. 161 de la Ley 24.241 habla de la **ley** aplicable, no del índice. No se decide acá: pregunta **R009-9**. Como cada anexo trae la serie entera, una disposición posterior alcanza para reconstruir los coeficientes de cualquier mes de adquisición anterior. Esto se comprobó con la 5/2026 y la 15/2026 para CD-001: ver la prueba.

## Disposiciones 2024 a 2026

Todas verificadas en la página del B.O. o en argentina.gob.ar el 09/12/2026. "Ceses desde / solicitudes desde" es el texto del art. 1.

| Norma | B.O. | Ceses desde | Solicitudes desde | Anexo | Fuente |
|-------|------|-------------|-------------------|-------|--------|
| Res. Secretaría de Trabajo 117/2024 | 01/03/2024 | 29/02/2024 | 01/03/2024 | IF-2024-11338376-APN-DPE#MT | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/304180/20240301) |
| Disp. SSSS 4/2024 | 15/05/2024 | 31/05/2024 | 01/06/2024 | IF-2024-43023867-APN-DPE#MT | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/307504/20240515) |
| Disp. SSSS 19/2024 | 16/08/2024 | 31/08/2024 | 01/09/2024 | IF-2024-82093590-APN-DPE#MT | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/312355/1) |
| Disp. SSSS 25/2024 | 11/11/2024 | 30/11/2024 | 01/12/2024 | IF-2024-119662968-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/316856/1) |
| Disp. SSSS 2/2025 | 05/02/2025 | 28/02/2025 | 01/03/2025 | IF-2025-09733527-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/320670/1) |
| Disp. SSSS 3/2025 | 08/05/2025 | 31/05/2025 | 01/06/2025 | IF-2025-44186188-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/325014/1) |
| Disp. SSSS 19/2025 | 14/08/2025 | 31/08/2025 | 01/09/2025 | IF-2025-82977851-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/329867/1) |
| **Disp. SSSS 29/2025** | 10/11/2025 | [fecha del caso privado] | 01/12/2025 | IF-2025-119771134-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/334259/20251110) |
| Disp. SSSS 2/2026 | 06/02/2026 | 28/02/2026 | 01/03/2026 | IF-2026-09667346-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/338247/20260206) |
| Disp. SSSS 5/2026 | 11/05/2026 | 31/05/2026 | 01/06/2026 | IF-2026-42666493-APN-DNPSS#MCH | [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-425643/texto) · [anexo PDF](https://www.argentina.gob.ar/normativa/425643_disp5_pdf/archivo) |
| Disp. SSSS 10/2026 | 12/08/2026 | 31/08/2026 | 01/09/2026 | IF-2026-73017425-APN-DNPSS#MCH | [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-428831/texto) · [anexo PDF](https://www.argentina.gob.ar/normativa/428831_disp10ss_pdf/archivo) · [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/425000-429999/428831/norma.htm) |
| **Disp. SSSS 15/2026** (verificada) | 03/11/2026 | 30/11/2026 | 01/12/2026 | IF-2026-104938317-APN-DNPSS#MCH | [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/349983/20261103) · [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-431952/texto) · [anexo PDF](https://www.argentina.gob.ar/normativa/431952_disp15-1_pdf/archivo) |

- **15/2026:** sancionada el 30/10/2026, B.O. N° 36026, pág. 48. Es la última publicada al 09/12/2026. Ya no está "sin verificar": la nota de R005 se puede actualizar.
- **Próxima esperada:** ceses desde el 28/02/2027 o solicitudes desde el 01/03/2027, con B.O. probable a principios de febrero 2027. El número no se puede prever: la numeración de la SSSS incluye otras disposiciones.
- Todas las disposiciones de 2024 a 2026 citan el Decreto 104/2021 (art. 6) y el Anexo I de la Res. SSS 3/2021.

## Cómo se consigue el anexo (probado el 09/12/2026)

| Camino | Resultado de la prueba |
|--------|------------------------|
| Página del aviso en el B.O. (`boletinoficial.gob.ar/detalleAviso/primera/{id}/{AAAAMMDD}`) | Trae el texto, no el anexo. Solo avisa que los anexos se publican en la edición web. Con `?anexos=1` la página tampoco mostró la tabla a la herramienta de lectura (probado con la 25/2024) |
| PDF del aviso en el B.O. (`boletinoficial.gob.ar/pdf/aviso/primera/{id}/{fecha}`) | Respondió **403 (prohibido)** a la herramienta de lectura (probado con la 25/2024 y la 2/2025) |
| Listado del día del B.O. (`boletinoficial.gob.ar/seccion/primera/AAAAMMDD`) | **Funciona.** Lista los avisos de la primera sección con su link `detalleAviso`. Así se encontraron la 29/2025 (10/11/2025) y la 2/2026 (06/02/2026). Es la forma más directa de encontrar la próxima, revisando día por día las semanas previas al corte |
| argentina.gob.ar, página "texto" de la norma (`/normativa/nacional/norma-{id}/texto`) | Trae el texto y un link "Anexos (pdf)" |
| argentina.gob.ar, anexo PDF (`/normativa/{id}_{nombre}_pdf/archivo`) | **Funciona y se descarga.** El nombre del archivo **no sigue un patrón fijo** ("disp5", "disp10ss", "disp15-1"): hay que leerlo de la página "texto" |
| InfoLEG (`servicios.infoleg.gob.ar/.../{id}/norma.htm`) | Trae el texto y un link relativo al anexo (`disp10ss.pdf` para la 10/2026). El número de InfoLEG coincide con el de argentina.gob.ar |
| Buscador de argentina.gob.ar (`/normativa/buscar?...`) | La página se arma en el navegador: la herramienta de lectura no vio resultados |
| RSS del B.O. | No se encontró ningún canal RSS oficial |
| Excel / CSV oficial (ANSES, SSS, datos.gob.ar) | **No se encontró.** La única forma oficial hallada es el PDF del anexo |

**Formato del PDF.** Documento GDE de 19 páginas más la hoja de firmas, con capa de texto, firmado digitalmente. Ojo para cualquier lectura automática: **la capa de texto tiene valores repetidos y algunos distintos de los que se ven impresos**. Por ejemplo, en jun-2018 la capa de texto trae además "3,244.9164848745800" con otro formato, y el valor impreso es 3.244,91690334732. En la 15/2026, la fila impresa de diciembre 2026 dice "249.492,7662" y la capa de texto trae también 249.492,766182785. Si alguna vez se extrae la tabla en forma automática, hay que controlarla contra lo impreso.

**¿Se puede automatizar?** Hay piezas que funcionan sin intervención: el listado diario del B.O. para detectar la disposición y el anexo PDF de argentina.gob.ar para bajarla. Pero hoy no hay una URL fija ni un formato de datos, y la capa de texto del PDF no es confiable sin control. Decidir si se automatiza (red, dependencias, dónde se guarda la tabla) es una decisión de arquitectura del responsable; acá solo se informa lo probado.

## Prueba contra CD-001

**Datos del caso** (fuera del repositorio desde el 20/12/2026, test `CasosDoradosTests`): cese el [fecha del caso privado], solicitud el [fecha del caso privado] y 120 meses. Cubre a esta persona la **Disp. 29/2025**: cesó el [fecha del caso privado] y solicitó entre el 01/12/2025 y el 28/02/2026.

**Índices usados** (anexos oficiales de la 5/2026 y la 15/2026; iguales en las dos):

| Mes | Índice |
|-----|--------|
| sep a dic-2015 y ene-feb 2016 | 1.717,80670789686 |
| mar a ago-2016 | 1.981,49003755903 |
| jun a ago-2024 | 87.081,5366537338 |
| sep a nov-2025 | 181.130,087713268 |
| dic-2025, ene-2026, feb-2026 | **191.456,015558325** |

**Qué índice usó ANSES como "mes de adquisición".** El coeficiente que se deduce del PRPA para 12/2015 (actualizada ÷ original ≈ 111,4538) es igual a 191.456,0156 ÷ 1.717,8067. El divisor es el índice de **diciembre 2025 a febrero 2026**, no el de noviembre 2025 (181.130,09). En 11/2025 el PRPA tampoco deja el importe igual: lo multiplica por 1,0570, que es 191.456,02 ÷ 181.130,09.

**Cuenta mes por mes** (remuneración × 191.456,015558325 ÷ índice del mes; cuentas hechas a mano con unos 12 dígitos, sin programa):

| Mes | Resultado exacto (fracción) | PRPA | ¿Coincide? |
|-----|-----------------------------|------|-----------|
| 12/2015 | …,873007 | …,8730 | Sí, a 4 decimales |
| 01/2016 | …,3569717 | …,3569 | Sí, **truncando** a 4 decimales (redondeando daría …,3570) |
| 03/2016 | …,3613 (cuenta con el coeficiente) | …,3613 | Sí, a 4 decimales |
| 06/2024 | …,7046127 | …,7046 | Sí, a 4 decimales |
| 09/2025 | …,3566936 | …,3566 | Sí, **truncando** a 4 decimales (redondeando daría …,3567) |

Los importes enteros están en el test; acá solo se muestran los decimales.

**Resultado.**
- En los 5 meses probados, remuneración × (índice de dic-2025/ene-2026 ÷ índice del mes) da el importe actualizado del PRPA hasta el cuarto decimal.
- En los dos meses donde truncar y redondear dan distinto (01/2016 y 09/2025), el PRPA coincide con el **truncado a 4 decimales**. Ninguna norma encontrada dice cuántos decimales ni cómo cortar: pregunta **R009-10**.
- El mes de adquisición que encaja es **diciembre 2025 o enero 2026** (los dos tienen el mismo índice). No es noviembre 2025, mes del cese. Encaja con la Res. SSS 3/2021 ("en último término": solicitud de enero 2026) y también con el alcance de la Disp. 29/2025 (un cese el 30/11 entra en el trimestre que empieza en diciembre). No encaja con tomar el índice de noviembre 2025.
- El tope que cierra en CD-001 (pregunta R009-6) está a unos centavos de la base máxima de **enero 2026** ($ 3.823.372,95). La de noviembre 2025 es $ 3.645.898 y la de diciembre $ 3.731.212,01 (`valores-oficiales-mensuales.md`). Es otro indicio de que ANSES tomó como cesación la solicitud de enero 2026.

## Comparación con el cálculo de BlueCorp (CD-001, consulta 09/12/2026)

El responsable pasó el cálculo que hizo BlueCorp (v26.11.0511) para el mismo beneficio de CD-001: el PDF tiene datos del cliente y **no se sube al repo**. Se compararon solo los números del cálculo.

**Cómo lo hace BlueCorp** (anexo "Remuneraciones tomadas para el promedio. Actualización y Topes"):
- Una fila por mes con remuneración, coeficiente, importe actualizado, tope y computado. Dice que actualiza "hasta la fecha de Solicitud [fecha del caso privado]".
- El **coeficiente** viene con 6 decimales y es igual en los meses que comparten índice (por ejemplo 111,453783 para 12/2015 a 02/2016, 1,057009 para 09/2025 a 11/2025). Es el mismo índice que se dedujo arriba: dic-2025 ÷ mes devengado.
- El importe actualizado tiene 6 decimales y el computado se redondea a centavos.
- **Tope: $ 3.823.372,94** en los 120 meses. Es la base de diciembre 2025 × 1,0247 (movilidad de enero 2026) **truncada** a centavos (3.823.372,946647). No es la base publicada de enero 2026 (…,95) ni la que usó ANSES.
- Cita como norma del tope el art. 14 de la Res. SSS 6/2009 (derogado, ver arriba).

**Resultado contra ANSES:**

| | ANSES (detalle del beneficio) | BlueCorp | Diferencia |
|---|---|---|---|
| Sumatoria de las 120 | [dato del caso privado] | [dato del caso privado] | + 10,22 |
| Promedio (haber rel. dep.) | [dato del caso privado] | [dato del caso privado] | + 0,09 |

- BlueCorp **no** iguala a ANSES al centavo: queda 9 centavos arriba en el promedio.
- La diferencia sale casi toda del tope. Con las actualizadas del PRPA (4 decimales) y el tope de cada valor, la cuenta da (hecha con decimal, 120 meses, la mayoría topeados):
  - tope [dato del caso privado] → sumatoria [dato del caso privado] y promedio [dato del caso privado] (**igual a ANSES**);
  - tope 3.823.372,94 → promedio [dato del caso privado];
  - tope 3.823.372,95 → promedio [dato del caso privado].
- El resto (unos centavos en la sumatoria) sale de que BlueCorp usa coeficientes de 6 decimales y redondea cada mes, en lugar del truncado a 4 decimales de la actualizada que muestra el PRPA (R009-10).
- La nota final de BlueCorp reconoce que puede haber "pequeñas diferencias" con ANSES por redondeos y decimales.

**Qué deja:** el método (índice ÷ índice, tope a la actualizada, 120 meses) es el mismo que el de la norma y el de ANSES. Previsión AR ya cierra al centavo con ANSES en CD-001 cuando recibe las actualizadas del PRPA y el tope [dato del caso privado]; lo que falta para calcular **sin** el PRPA es la serie de índices y saber de dónde sale el tope (R009-6).

## Otras piezas del cálculo (para igualar a ANSES)

| Pieza | Qué dice la norma | Estado |
|-------|-------------------|--------|
| 120 meses con remuneración dentro de los 10 años anteriores a la cesación | Decreto 679/95 y Res. SSS 3/2021, art. 4, ap. 2 | ✅ En norma |
| Coeficiente = índice del mes de adquisición ÷ índice del mes devengado | Res. SSS 3/2021, art. 4, ap. 3 | ✅ En norma. Cuál es el mes de adquisición: ⚠️ R009-9 |
| Tope a cada remuneración **actualizada**, con la base máxima del art. 9 vigente a la cesación; no se topea lo anterior al 01/02/1994 | Res. SSS 3/2021, art. 4, ap. 4 (el art. 14 de la Res. SSS 6/2009 fue derogado por el art. 5 de la misma Res. 3/2021) | ✅ En norma que se aplica a la actualizada. ⚠️ Valor exacto: R009-6 y R009-9 |
| Simultaneidad en dependencia: sumar mes a mes las actualizadas, topear el mes y promediar | Res. SSS 3/2021, art. 4, ap. 5; Decreto 679/95, ap. 3 | ✅ En norma |
| Sin aguinaldo | Ley 24.241, art. 25 | ✅ En norma (R009-3 y R009-7 abiertas sobre cómo viene en el PRPA) |
| Decimales de cada actualizada (truncado a 4) | Sin norma encontrada | ❓ R009-10. Indicio: CD-001 |
| Truncado del promedio a centavos | Sin norma encontrada | ❓ R009-1. Indicio: CD-001, CD-002 y CD-004 |
| BlueCorp topea cada actualizada y cita la Res. SSS 6/2009, art. 14 | Esa norma está derogada en ese artículo; la vigente es la Res. SSS 3/2021, art. 4, ap. 4 | Indicio de fuente secundaria (`casos-dorados.md`, CD-001) |

## Sin verificar

- **Anexo de la Disp. 29/2025:** no se abrió. El B.O. no dejó bajar el PDF y no se encontró la norma en argentina.gob.ar. Hay una copia en un sitio privado (Microjuris), que no se usó. Los índices de la prueba salen de los anexos oficiales de la 5/2026 y la 15/2026, que traen la serie completa. Se supone, sin comprobar, que la 29/2025 trae los mismos valores hasta noviembre 2025 y el mismo de diciembre 2025. La coincidencia con el PRPA lo hace probable.
- **Anexos de 2024 y 2025 (excepto lo anterior):** no se abrieron. Solo se verificaron el número, la fecha, el alcance y el código del anexo.
- **Etiqueta "dic-2027" en el anexo de la 15/2026:** la fila que sigue a nov-2026 dice "dic-2027", y después vienen ene-2027 y feb-2027. Por el orden de la tabla parece diciembre 2026, pero es lo que dice el documento oficial.
- **Comparación de filas entre disposiciones:** ampliada a las 700 filas comunes de la 5/2026 y la 15/2026 en la sección "Serie completa (verificación del 09/12/2026)", más abajo.
- **Componentes del índice:** la ley habla de un índice combinado (Ley 27.260 + RIPTE) y el Anexo I de la Res. SSS 3/2021 describe solo el RIPTE trimestral no decreciente. No se buscó si otra norma completó la metodología.
- **Cuentas de la prueba:** hechas a mano con unos 12 dígitos. Alcanzan para el cuarto decimal en los 5 meses, pero conviene repetirlas con el programa (decimal de C#) sobre los 120 meses antes de usarlas en una ficha.
- **Decreto 104/2021:** citado por todas las disposiciones; no se abrió su texto en esta consulta.

## Serie completa (verificación del 09/12/2026)

Trabajo para el PR de datos del ADR 0024 (decisión 2 y ajuste 3). Fuentes abiertas el 09/12/2026: los anexos oficiales de la [Disp. 15/2026](https://www.argentina.gob.ar/normativa/431952_disp15-1_pdf/archivo) y la [Disp. 5/2026](https://www.argentina.gob.ar/normativa/425643_disp5_pdf/archivo), leídos en la imagen de cada página (lo impreso) y en la capa de texto, y la página de [jorgevega.com.ar](https://jorgevega.com.ar/laboral/699-jubilaciones-bases-imponibles-actualizacion-diciembre-2026.html).

**Qué publica jorgevega.com.ar.** Copia la tabla del anexo de la **Disp. 10/2026** (B.O. 12/08/2026), que nombra arriba. Es el mismo **índice acumulado** del anexo, no coeficientes: base dic-2001 = 100. Tiene las mismas columnas (Período, Índice) y los mismos 25 decimales, con coma decimal y punto de miles. Va desde "Año 1950" (filas anuales hasta 1969) y sigue mes a mes de ene-1970 a **nov-2026**. Al 09/12/2026 le faltan los 3 meses de la 15/2026 (dic-2026 a feb-2027). No enlaza al anexo oficial ni a un Excel.

**jorgevega contra lo impreso de la 15/2026** (ene-1970 a nov-2026, 683 filas; la página se leyó con la herramienta de lectura web, no byte por byte):
- **680 filas coinciden** en todos los dígitos significativos.
- **3 filas no coinciden: mar, abr y may-2022.** jorgevega dice 12.656,9444122226300; el anexo oficial (5/2026 y 15/2026, imagen y capa de texto) dice **12.656,9441222263**. Parece un error de tipeo en la página: un "4" de más y un dígito corrido.
- **Lo resuelve CD-001**, que tiene esos meses. Para 03/2022, con el índice oficial la cuenta da al cuarto decimal lo mismo que el PRPA. Con el de jorgevega daría unos 8 centavos menos.
- **Conclusión:** jorgevega sirve para encontrar rápido los números, pero **no** para cargarlos sin controlar. Confirma la regla del ajuste 3 del ADR 0024: cada número se controla contra el anexo oficial antes de entrar.

**15/2026 contra 5/2026.** La 5/2026 tiene 700 filas (1950 a ago-2026) y la 15/2026 tiene 706. Se compararon las **700 filas comunes**, una por una, por lectura de las dos transcripciones (no con un programa de comparación). Coinciden las 700. Ninguna fila vieja cambió entre las dos disposiciones. Se cumple la condición de la decisión 2 del ADR 0024 (una sola serie), al menos entre estas dos.

**Capa de texto contra lo impreso (15/2026).**
- En las filas donde la capa de texto repite valores (jun-2018, sep-2018, 2020-2021, 2024-2026), el primer valor de cada fila es el impreso. Las copias extra (por ejemplo "3,244.91648…" en jun-2018) no se ven en la página.
- En dic-2026, ene-2027 y feb-2027 lo impreso es **249.492,7662**, con 4 decimales. La capa de texto trae además 249.492,766182785.
- La fila de diciembre 2026 dice "dic-2027" en la imagen y en la capa de texto.

**Resultado (archivos de trabajo, fuera del repo):**
- Serie de **686 meses**, de 1970-01 a 2027-02, tomada de lo impreso de la 15/2026. Los ceros finales se sacaron porque no agregan información.
- Tabla de las 12 disposiciones con el último mes que agrega cada una. Solo se comprobó contra el anexo en la 5/2026 (ago-2026) y la 15/2026 (feb-2027). En las otras 10 sale del patrón trimestral de alcances, sin abrir su anexo.

**CD-001 con la serie completa (corrido con el programa el 09/12/2026, `decimal` con precisión 50):**
- **117 de 120 meses** coinciden al cuarto decimal con el PRPA **truncando a 4 decimales** (redondeando: 61 de 120; sin cortar: 0).
- **Los 3 que no coinciden son un mismo trimestre: 09, 10 y 11/2019.** El PRPA da como si el índice de ese trimestre fuera **4.797,3356162…**; el anexo oficial de la 15/2026 dice **4.797,33581624207**, tanto en la capa de texto como en lo **impreso** (página 16, mirado en la imagen). Difieren en un dígito (…3356… contra …3358…). BlueCorp usa el valor publicado (su actualizada de 09/2019 es la misma que la del programa).
- **Efecto:** el PRPA da 0,18, 0,14 y 0,18 pesos más en esos meses. 09 y 11/2019 quedan topeados igual; 10/2019 no, así que la suma del PRPA tiene 0,14 pesos más que la de la serie oficial. No alcanza a mover el promedio en centavos en CD-001.
- **No se supone la causa** (pregunta R009-11): puede que el anexo de la 29/2025, que no se pudo abrir, trajera otro valor, o que ANSES use una tabla interna distinta de la publicada. El programa usa el valor oficial y muestra la diferencia con el PRPA en esos meses (control de lectura del ADR 0024).
- La comparación de toda la serie contra la capa de texto del anexo de la 15/2026 se repitió **con un programa**: 684 de 686 filas idénticas; las otras 2 (ene-2019 y la fila rotulada "dic-2027") el programa no las pudo emparejar por cómo está armado el texto, y se controlaron a mano contra la imagen.

**Queda sin verificar:**
- El trimestre dic-2026 a feb-2027: se cargó lo impreso (…,7662). No hay un caso con ese mes de adquisición, y lo impreso tiene menos decimales que la capa de texto (riesgo ya anotado en el ADR 0024).
- La etiqueta "dic-2027": se cargó como 2026-12 por su lugar en la tabla. Es una lectura del orden de las filas, no algo que diga el documento.
- Los anexos de 2024 a 2025 y el de la 10/2026: no se abrieron. Su último mes sale del patrón de alcances.
- Las filas anuales de 1950 a 1969: no se cargaron (ADR 0024).
