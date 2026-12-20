# R009 — Promedio de las 120 remuneraciones actualizadas (prueba contra ANSES)

- **Estado:** Borrador revisado (ADR 0010) — **implementada** el 2026-12-06 en el motor (`Haber/PromedioDeRemuneraciones`, tests en `Haber/PromedioDeRemuneracionesTests` e `Invariantes/PromedioDeRemuneracionesInvariantesTests`), con la carga de los 120 meses en la pantalla "Control del detalle del beneficio" (`Detalle/RemuneracionesPegadas`). El 2026-12-06 se sumó la carga de las líneas del PRPA tal cual (importe original y actualizado) y la comparación con la sumatoria de ANSES (criterios 9 y 10). El 2026-12-20 se sumaron el pluriempleo (varias remuneraciones en el mismo mes, criterios 11 y 12), los meses anteriores a 02/1994 sin tope (criterio 13) y el recorte de los meses simultáneos con autónomos (ficha R022). Los puntos **A VALIDAR** esperan al previsionalista.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R005 (normas del haber) y R007 (PC y PAP a partir de los promedios). Es la parte de R005 que **no necesita publicar los índices**: usa el importe actualizado de cada mes tal como lo informa ANSES en el PRPA (o el coeficiente, si el abogado lo tiene).
- **Fecha de consulta de las fuentes:** las de R005 (2026-11-26) y R007 (2026-11-27). Pedido del abogado: `docs/conocimiento/reuniones/2026-12-06.md`.
- **Dudas:** `docs/conocimiento/preguntas-previsionalista.md`, sección R009 (códigos R009-n).
- **Issue:** [#86](https://github.com/Vartencito/PrevisionAR/issues/86) (v0.3).

## Para qué sirve

El abogado necesita reproducir el cálculo de ANSES **al centavo** antes de reajustar. Hoy lo prueba en programas comerciales que cobran cada prueba o son lentos. Con esta regla carga las 120 remuneraciones del PRPA, cada una con su coeficiente de actualización. El programa calcula el promedio y lo compara con el de ANSES. Si coincide, ese promedio pasa a R007 para calcular la PC y la PAP. Corre en la PC del abogado: se puede probar sin límite.

## Norma y fuente

Las fuentes con link están en la tabla "Norma y fuente" de `R005-haber-inicial.md`. Las que usa esta ficha:

| Norma | Qué aporta |
|-------|-----------|
| Ley 24.241, art. 24 inc. a) (según Ley 26.417, art. 12) | La PC de dependencia se calcula sobre el promedio de las remuneraciones **actualizadas** de los 10 años anteriores al cese. No se computan períodos de inactividad sin remuneración |
| Ley 24.241, art. 25 | El promedio **no incluye el aguinaldo (SAC)** ni lo que supere el tope del art. 9 |
| Decreto 679/95, reglamentación art. 24 | Los 10 años son **120 meses con remuneraciones** |
| Ley 26.417, art. 2 (según Ley 27.609, art. 4) | Las remuneraciones se actualizan con un índice que se publica trimestralmente (Disposiciones SSSS) |
| Decreto 679/95, reglamentación del art. 24, ap. 3 | **Pluriempleo:** con más de una remuneración simultánea, se suman mes a mes las actualizadas; si la suma de un mes pasa el máximo del art. 9, se toma ese máximo; lo devengado antes del 01/02/1994 queda exento; se promedia por 120 meses ([ARCA](https://biblioteca.afip.gob.ar/dcp/DEC_C_000679_1995_05_11), consultado el 2026-12-20) |
| Decreto 679/95, reglamentación del art. 24, ap. 5 c) | En los meses con dependencia y autónomo a la vez, el excedente sobre el máximo se descuenta en proporción de las dos: ficha R022 |
| Res. SSS 3/2021, art. 4, ap. 4 | La remuneración actualizada no puede superar la base imponible máxima del art. 9 vigente a la cesación, salvo lo devengado antes del 01/02/1994. (Hasta el 2026-12-09 esta ficha citaba el art. 14 de la Res. SSS 6/2009, que derogó el art. 5 de la Res. SSS 3/2021: `docs/conocimiento/indices-de-actualizacion.md`) |

**Caso dorado CD-001** (desde el 2026-12-06, test `CasoDoradoCd001Tests`): con las 120 remuneraciones del PRPA y el tope por mes, el promedio coincide al centavo con ANSES.

**Evidencia de ANSES** (`docs/conocimiento/casos-dorados.md`): CD-001 divide la suma de las 120 remuneraciones actualizadas por 120. CD-001, CD-002 y CD-004 truncan los centavos. CD-004 trunca también un promedio.

**PRPA de ejemplo** (aportado por el responsable el 2026-12-06, censurado; **no está en el repo**): el "Detalle de remuneraciones" trae una línea por mes con Año, Fecha desde, Fecha hasta, Cant. meses, moneda, **importe original** e **importe actualizado**. **No trae el coeficiente.** El detalle del beneficio trae la "Sumatoria de Remuneraciones" (relación de dependencia) y el período; ahí, sumatoria ÷ 120 truncada a centavos da exactamente el "Haber Rel. Dep.". Responde la pregunta R009-4 y respalda la convención R009-1.

**Prueba de punta a punta con ese PRPA (2026-12-06; los datos no están en el repo y se borraron después de la prueba):**
- Las 120 líneas, transcriptas desde las fotos y pegadas en el programa, se leyeron todas.
- **Sin tope**, la suma da unos 31 millones más que la sumatoria de ANSES: el tope **sí** se aplica.
- Con un tope de **$ [dato privado] aplicado a cada remuneración ya actualizada** (74 de los 120 meses lo superan), la suma coincide con la sumatoria de ANSES (diferencia menor a un centavo) y el promedio **coincide al centavo** con el Haber Rel. Dep. Respalda la convención R009-2.
- La base imponible máxima oficial para el devengado enero 2026 es **$ 3.823.372,95** (Res. ANSES 381/2025, en el mes del cese y la solicitud). Con esa cifra el promedio daría 9 centavos más que el de ANSES. **ANSES usó 15 centavos menos que la cifra publicada**: no se supone por qué (pregunta R009-6).

**PRPA real con pluriempleo** (aportado el 2026-12-20, censurado; caso dorado **CD-005**): 220 líneas para 120 meses,
con dos o tres empleadores por mes y una línea de un mes parcial ([dato privado], "1" en cantidad de meses).
Con las actualizadas de cada mes sumadas y el tope de $ 283.742,60 aplicado a la suma del mes, más el recorte de los
meses simultáneos de R022, la sumatoria de dependencia se reproduce a $ [dato privado] de $ 30,7 millones. Topear cada línea
por separado daría unos $ 14 millones más.

## Vigencia

- Remuneraciones en relación de dependencia (art. 24 inc. a). Igual que R007, para beneficios solicitados desde el 01/07/2007.
- El importe actualizado (o el coeficiente) de cada mes lo carga el abogado tal como figura en el PRPA. Así la regla no depende de qué disposición trimestral corresponde.

## Excepciones (fuera de esta ficha)

- Rentas de autónomos y meses simultáneos con dependencia: ficha R022 (este cálculo la usa). El promedio de autónomos para la PC y la PAP sigue saliendo del detalle (R007).
- Elegir el índice: lo trae el PRPA. Publicar las tablas oficiales es el issue #33.
- Reajuste con otro índice (fallos, el más favorable): etapa posterior.
- Menos de 120 meses: el programa avisa y **no calcula** hasta que se responda R005-P4 y P-45.

## Enunciado

1. El abogado carga, para cada remuneración: el **mes y año**, la **remuneración** y, o bien el **importe actualizado** que informa el PRPA, o bien el **coeficiente de actualización**. Opcionales: el **tope** (base imponible máxima vigente al cese), el **promedio de ANSES** y la **sumatoria de ANSES**.
1b. **Pluriempleo:** un mes puede tener más de una remuneración (varios empleadores, o una línea de un mes parcial). Las
   remuneraciones del mismo mes se suman: la original con la original y la actualizada con la actualizada. Desde ahí el mes es uno solo.
2. **Remuneración actualizada** de cada remuneración = el importe actualizado del PRPA, tal cual. Si se cargó el coeficiente, = remuneración × coeficiente, sin redondear. Cuando viene del PRPA, el coeficiente se **deduce** (actualizada ÷ remuneración) solo para mostrarlo.
3. Si se informó el tope, la suma actualizada de cada mes no puede superarlo, salvo en los meses anteriores a 02/1994,
   que no tienen tope (Decreto 679/95, art. 24, ap. 3 b). En los meses simultáneos con autónomo rige el recorte de R022.
4. **Promedio** = suma de los 120 meses ya topeados ÷ 120, **truncado a centavos**.
5. **Diferencia** = promedio del programa − promedio de ANSES. Si es cero, el informe dice "Coincide al centavo con ANSES".
6. Si se informó la sumatoria de ANSES, se compara con la suma de las 120 actualizadas que entran en el promedio. Si la suma no coincide, hay un mes mal cargado. Si coincide y el promedio no, la diferencia está en la división o el truncado.
7. El programa muestra, mes por mes (con la cantidad de remuneraciones del mes), la remuneración, el coeficiente (cargado o deducido), la actualizada y si se le aplicó el tope, con la norma de cada paso.

## Criterios de aceptación

1. Dado 120 meses distintos con remuneración y coeficiente, cuando se calcula, entonces el promedio es la suma de remuneración × coeficiente dividida por 120, truncada a centavos.
2. Dado un promedio con más de dos decimales, cuando se calcula, entonces se trunca (no se redondea).
3. Dado un tope informado, cuando una remuneración actualizada lo supera, entonces se toma el tope para ese mes y el detalle lo marca.
4. Dado menos de 120 meses, cuando se calcula, entonces no hay promedio y se avisa cuántos faltan, citando la pregunta abierta.
5. Dados más de 120 meses distintos, cuando se calcula, entonces se usan los 120 más recientes (los diez años inmediatamente anteriores al cese, Ley 24.241, art. 24 inc. a) y la explicación dice cuáles quedan afuera. *(Cambio del 2026-12-20: antes no se calculaba. El PRPA del caso dorado CD-006 lista 121 meses y su sumatoria es exactamente la de los 120 más recientes: test `CasoDoradoCd006Tests`.)* **Convención A VALIDAR:** el motor no recibe la fecha de cese, así que toma el último mes cargado como el del cese (la explicación pide revisarlo). Si un mes que queda afuera tenía renta de autónomo, deja de ser simultáneo y su renta entra entera a la sumatoria de autónomos (R022); no hay evidencia de cómo lo hace ANSES.
6. Dado una remuneración o un coeficiente negativos o cero, cuando se calcula, entonces no hay promedio y se marca el mes.
7. Dado el promedio de ANSES, cuando se calcula, entonces se informa la diferencia; con diferencia cero, "Coincide al centavo con ANSES".
8. Cada resultado lleva el código R009.
9. Dado un mes con importe actualizado informado, cuando se calcula, entonces se usa ese importe tal cual (no remuneración × coeficiente) y el coeficiente que se muestra es actualizada ÷ remuneración.
10. Dada la sumatoria de ANSES, cuando se calcula, entonces se informa la diferencia entre la suma del programa y la de ANSES.
11. Dado un mes con más de una remuneración, cuando se calcula, entonces el mes entra una sola vez con la suma de sus actualizadas, y el tope se aplica a esa suma (no a cada línea).
12. Dadas más de 120 líneas que suman 120 meses distintos, cuando se calcula, entonces hay promedio y la explicación dice cuántos meses tienen más de una remuneración.
13. Dado un mes anterior a 02/1994 que supera el tope, cuando se calcula, entonces se toma entero y el detalle explica por qué.

## Casos de prueba

Datos ficticios, armados para cada criterio.

| # | Entrada | Resultado esperado | Criterio |
|---|---------|--------------------|----------|
| 1 | 120 meses (01/2016 a 12/2025), remuneración 1.000,00, coeficiente 1,5 | Promedio 1.500,00 | 1 |
| 2 | 120 meses, remuneración 100,00, coeficiente 1,23456 | Cada actualizada 123,456; promedio **123,45** (redondeando daría 123,46) | 2 |
| 3 | 60 meses con remuneración 1.000,00 y coeficiente 3 (actualizada 3.000,00) y 60 con 1.000,00 y coeficiente 1. Tope 2.500,00 | Promedio 1.750,00; los 60 primeros marcados con tope. Sin tope daría 2.000,00 | 3 |
| 4 | 119 meses como el caso 1 | Sin promedio: "Falta 1 mes para llegar a 120 (R005-P4)" | 4 |
| 5 | 121 meses como el caso 1 (01/2016 a 01/2026), el primero con remuneración 9.000,00 | Promedio 1.500,00 con los 120 más recientes; la explicación dice "Queda afuera: 01/2016" | 5 |
| 6 | Caso 1 con el mes 03/2020 cargado dos veces y sin 04/2020 (120 filas, 119 meses) | Sin promedio: "Falta 1 mes para llegar a 120" (el mes repetido ya no es un error: es pluriempleo) | 4, 5 |
| 7 | Caso 1 con coeficiente 0 en 05/2018 | Sin promedio: "05/2018: el coeficiente tiene que ser mayor que cero" | 6 |
| 8 | Caso 1 con promedio de ANSES 1.499,99 | Diferencia +0,01 | 7 |
| 9 | Caso 1 con promedio de ANSES 1.500,00 | Diferencia 0: "Coincide al centavo con ANSES" | 7 |
| 10 | 120 meses con remuneración 1.000,00 e importe actualizado 1.234,5678 | Promedio 1.234,56; coeficiente deducido 1,2345678 (la pantalla lo muestra con 6 decimales: 1,234568) | 9 |
| 11 | Caso 1 con sumatoria de ANSES 180.000,00 | Diferencia de la suma 0 | 10 |
| 12 | Caso 1 con sumatoria de ANSES 179.000,00 | Diferencia de la suma +1.000,00 | 10 |
| 13 | 120 meses de 1.000,00 con coeficiente 1, más una segunda línea de 500,00 en 03/2020 (121 líneas) | Promedio = 120.500 ÷ 120 = 1.004,166… → **1.004,16**; "1 mes tiene más de una remuneración" | 11, 12 |
| 14 | Caso 13 con tope 1.200,00 | 03/2020: 1.500 → 1.200 (con tope por línea no se topearía). Promedio = 120.200 ÷ 120 = **1.001,66** | 11 |
| 15 | 120 meses de 01/1993 a 12/2002, remuneración 1.000,00 y coeficiente 3 (actualizada 3.000,00). Tope 2.500,00 | 01/1993 a 01/1994 (13 meses) sin tope. Promedio = (13 × 3.000 + 107 × 2.500) ÷ 120 = **2.554,16** | 13 |

## Cambios aprobados para implementar (ADR 0024, PR 4)

Aprobados con el ADR 0024 el 2026-12-09; entran como criterios numerados cuando se implementen, con sus tests:
- Cada actualizada lleva su **origen** (R011): serie oficial con la disposición, índice o coeficiente cargado por el abogado, o PRPA tal cual. El detalle lo muestra.
- ~~**Sin tope** para los meses devengados antes del 01/02/1994~~: implementado el 2026-12-20 (criterio 13).
- Las actualizadas pueden venir de R011 (calculadas con la serie) en lugar del PRPA; el PRPA queda como columna de control.

## Convenciones propuestas (A VALIDAR)

- **Truncar solo el promedio,** no cada remuneración actualizada (R009-1).
- **El tope se aplica a la remuneración ya actualizada,** mes por mes (R009-2). Con pluriempleo, a la suma del mes (el Decreto 679/95, ap. 3 b, lo dice).
- **El abogado no carga el aguinaldo** (art. 25). La pantalla lo recuerda (R009-3).
- **La sumatoria de ANSES se compara con la suma después del tope** (cuelga de R009-2). Se compara **truncada a centavos**: el detalle imprime la sumatoria con 4 decimales pero los dos últimos en cero (en CD-001 la suma exacta tiene 4 decimales y la de ANSES coincide solo hasta el centavo).
