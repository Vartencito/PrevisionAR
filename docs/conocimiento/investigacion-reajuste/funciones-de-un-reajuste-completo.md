# Funciones de un reajuste completo: qué ofrecen los programas y qué normas rigen

Relevamiento del 12/12/2026, pedido por el responsable. Objetivo: saber qué módulos tiene que tener Previsión AR para
hacer un reajuste **completo**, como los programas comerciales que usan los previsionalistas, y qué norma respalda cada
paso. **No es una ficha**: ninguna regla de acá se implementa sin su ficha en `docs/normativa/`.

**Cómo leer este archivo**

- Todo está escrito con palabras propias. No se copian textos, pantallas ni manuales de los programas.
- Fecha de consulta de todos los links: **12/12/2026**, salvo que se diga otra.
- Marcas: ✅ la norma lo dice en forma expresa · ⚠️ hay norma o fuente, pero hay que confirmar cómo se aplica ·
  ❓ no se encontró norma.
- **[oficial]** = InfoLEG, ARCA (ex AFIP), argentina.gob.ar o Boletín Oficial. **[secundaria]** = sitio privado, prensa o
  base de jurisprudencia privada: sirve para orientar la búsqueda, nunca para una ficha.
- Los programas comerciales **no son fuente normativa** (ver `programas-de-referencia.md`, advertencia 1).

---

## 1. Qué módulos ofrecen los programas de liquidación

### 1.1 Lo que dice cada programa (solo la lista de funciones)

| Programa | Funciones que declara en su sitio | Fuente |
|---|---|---|
| **BlueCorp** (BluWeb) | Derecho al beneficio, haber inicial, liquidaciones de reajuste, retroactivos y actualizaciones. En otras páginas ya relevadas: lectura del PRPA, de la historia laboral y del detalle de deuda del SICAM; reajuste desde un recibo; liquidación de fallos (Vergara, Marinati, Vargas, Actis Caporale); moratorias; reajuste "PAD". El sitio **no menciona** honorarios, pensiones ni aguinaldo como módulo | [bluecorp.com.ar/services.html](https://www.bluecorp.com.ar/services.html); `programas-de-referencia.md` sección 0 (consulta 05/12/2026) |
| **BlueCorp, en el servicio del CASI** | Diferencias del haber mensual, retroactivo e intereses a partir de sentencias de reajuste | [casi.com.ar/SERVICIO3](https://www.casi.com.ar/SERVICIO3) |
| **BlueCorp, informes de CD-001** | Cuatro informes: haber de la caja, haber reajustado, hoja de ajuste con el % de quita de cada tope, y diferencias (retroactivo mes a mes, proporcional del primer mes, SAC proporcional, obra social sobre la diferencia, intereses con tasa pasiva, pagos a cuenta, tabla de índices usados) | `informes-de-referencia-reajuste.md` [repo] |
| **Sistema Jáuregui**, módulo DERECHO JUB | Derecho bajo Leyes 18.037, 18.038, 24.241, 20.475, 25.362, moratorias 24.476 y 26.970, e IPS de Buenos Aires; cómputos especiales (embarcados, aeronavegantes, estibadores, temporada, docentes de frontera, productores de seguros) | [rjyp.com.ar/sistema-jauregui](https://www.rjyp.com.ar/sistema-jauregui/) |
| **Sistema Jáuregui**, módulo HABER 24.241 | Proyecta el haber futuro, controla el que liquidó ANSES, calcula el haber reajustado para el juicio, **calcula la ejecución de sentencia**, calcula y actualiza rentas vitalicias, y arma una demanda que discute solo los topes que afectan al caso | Ídem |
| **Sistema Jáuregui**, módulo HABER 18.037/8 | Haber inicial y reajustado de beneficios del régimen anterior (planteando la inconstitucionalidad de los arts. 49, 53 y 55 de la Ley 18.037), mes a mes hasta hoy; diferencias no prescriptas con actualización e intereses; demandas modelo para dependencia, autónomos, mixtos y leyes especiales (14.499, 22.955, 24.016, 22.929, 22.731, cajas provinciales transferidas) | Ídem |
| **RivoLegal** (gestión de estudio) | Liquidaciones con RIPTE y movilidad, retroactivos exportables a PDF, intereses (sin detalle), **honorarios sobre la diferencia cobrada** (como cobro del estudio al cliente, no regulación judicial), alertas de plazos, seguimiento de expedientes, borradores de escritos con IA | [rivolegal.com/soluciones/abogados-previsionales.html](https://rivolegal.com/soluciones/abogados-previsionales.html) |
| **ANSES** (del lado del organismo), aplicativo SICASENT | Liquida sentencias de reajuste de la Ley 24.241 (primera etapa: beneficios otorgados por PRPA sin reajustes posteriores): carga de parámetros de la sentencia, preliquidación, control del haber máximo, retroactivo, retención de impuesto a las ganancias, embargos | Procedimiento PREV-24-36/22, vigente desde 20/04/2022, leído en un sitio privado que lo reproduce: [ejbombellisuarez.com.ar](https://www.ejbombellisuarez.com.ar/ok/index.php/es/normativa/351-prev-24-36-22-anses-proceso-de-liquidaciones-de-sentencias-judiciales-aplicativo-sicasent-liquidaciones-semiautomaticas) [secundaria] |

No se encontró ningún manual público de BlueCorp ni de Jáuregui. Lo de arriba sale de lo que cada sitio declara.

### 1.2 Lista unificada de funciones de un reajuste completo

Reúne lo que ofrece al menos uno de los programas. Entre paréntesis, quién lo ofrece.

1. **Derecho** a la prestación (BlueCorp, Jáuregui).
2. **Haber inicial** como lo liquida ANSES: promedio, PBU, PC y PAP (BlueCorp, Jáuregui).
3. **Control del haber de ANSES** contra el recálculo (BlueCorp, Jáuregui).
4. **Haber reajustado** con otro índice, sin topes y con la PBU reajustada (BlueCorp, Jáuregui).
5. **Movilidad** mes a mes del haber percibido y del reclamado (BlueCorp).
6. **Haber al pago**: mínimo, máximo, zona austral y obra social (BlueCorp).
7. **Retroactivo** (diferencias mes a mes), con prescripción y proporcional del primer mes (BlueCorp, Jáuregui).
8. **Aguinaldo** proporcional sobre las diferencias (BlueCorp, en el informe de CD-001).
9. **Intereses** con la tasa que fija la sentencia (BlueCorp, Jáuregui, RivoLegal).
10. **Pagos a cuenta** que se descuentan del retroactivo (BlueCorp, en el informe).
11. **Confiscatoriedad de los topes**: % de quita de cada tope (BlueCorp).
12. **Ejecución de sentencia**: liquidar lo que manda el fallo firme y controlar la liquidación de ANSES (Jáuregui; del lado de ANSES, SICASENT).
13. **Régimen anterior** (Leyes 18.037 y 18.038) y leyes especiales (Jáuregui).
14. **Rentas vitalicias** de las AFJP (Jáuregui).
15. **Escritos modelo** (Jáuregui, RivoLegal).
16. **Honorarios**: solo RivoLegal, y como cobro al cliente. Ningún programa declara calcular la regulación judicial.
17. **Pensiones derivadas** y **PUAM**: ningún sitio lo declara como módulo propio.
18. **Importación** de PRPA, historia laboral, SICAM y recibos (BlueCorp).

### 1.3 Parámetros que piden (lo que se pudo ver)

- Datos del caso: fechas de nacimiento, cese, solicitud y alta; servicios; remuneraciones; zona austral.
- Del reajuste: índice de cada tramo y su fecha, topes que se liberan, criterio de confiscatoriedad (15 %), PBU
  reajustada o no, mínimo del 82 % del SMVM, obra social.
- De las diferencias: fecha de inicio (solicitud o reclamo), fecha de cierre, prescripción, pagos a cuenta, tasa de interés.
- Para el derecho (servicio del CASI): cantidad de hijos y si cobró AUH.

Fuente: `informes-de-referencia-reajuste.md` sección 3 y [casi.com.ar/SERVICIO3](https://www.casi.com.ar/SERVICIO3).

---

## 2. Pensiones derivadas

### 2.1 Lo que dice la norma

| # | Regla | Marca | Norma y fuente |
|---|---|---|---|
| P1 | Tienen derecho a pensión, si muere un jubilado, un beneficiario de retiro por invalidez o un afiliado en actividad: el cónyuge, el o la conviviente y los hijos solteros hasta los 18 años (sin límite de edad si están incapacitados). El conviviente necesita 5 años de convivencia, o 2 si hay hijos en común | ✅ | Ley 24.241, art. 53 ([InfoLEG, texto actualizado](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm)) [oficial] |
| P2 | En el régimen público, el haber de la pensión por fallecimiento se rige por los arts. 97 y 98. La pensión de un **beneficiario** usa el art. 98, apartado 3; la de un afiliado **en actividad**, el apartado 2 | ✅ | Ley 24.241, arts. 27 y 28, incs. b) y c) (ídem) [oficial] |
| P3 | Porcentajes sobre la prestación que **cobraba el causante** (si era jubilado): 70 % para el cónyuge o conviviente si no hay hijos con derecho; 50 % si los hay; 20 % por cada hijo | ✅ | Ley 24.241, art. 98 (ídem): "El setenta por ciento (70%) para la viuda, viudo o conviviente" [oficial] |
| P4 | Sin cónyuge ni conviviente, el 50 % se reparte entre los hijos. La suma de las pensiones no puede pasar el 100 %: si pasa, se baja cada una en proporción. Si alguien pierde el derecho, se recalculan las demás | ✅ | Ley 24.241, art. 98 (ídem; párrafo III según Ley 24.733) [oficial] |
| P5 | Si el causante estaba en actividad, la base es la "prestación de referencia": 70 % o 50 % del promedio de lo declarado en los últimos 5 años, según su regularidad de aportes | ✅ | Ley 24.241, art. 97 (ídem) [oficial] |
| P6 | Si muere un afiliado mayor de 65 años, la pensión es el 70 % de lo que le correspondía al causante | ✅ | Ley 24.241, art. 34 bis, ap. 5 (ídem) [oficial] |
| P7 | La pensión se rige por la ley vigente a la **fecha de la muerte** del causante | ✅ | Ley 24.241, art. 161 (según Ley 26.222) (ídem) [oficial] |
| P8 | En el régimen anterior la pensión era el **75 %** del haber del causante | ✅ | Ley 18.037 t.o. 1976, art. 52 ([ARCA](https://biblioteca.afip.gob.ar/dcp/TOR_C_018037_1976_11_16)); Ley 18.038 t.o. 1980, art. 38 ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_018038_1980_03_31)) [oficial] |

### 2.2 Cómo se reajusta una pensión derivada de un jubilado con reajuste

| # | Pregunta | Marca | Lo encontrado |
|---|---|---|---|
| P9 | Si el haber del causante se reajusta, ¿la pensión se recalcula como el % del art. 98 sobre el haber reajustado? | ⚠️ | El art. 98 toma como base la prestación que "se encontraba percibiendo el causante". Que un reajuste judicial posterior cambie esa base es una lectura razonable, pero **la norma no lo dice**. Es criterio del abogado o de la sentencia |
| P10 | ¿La pensionada puede cobrar las diferencias **del causante** (hasta la muerte) además de las suyas? ¿Como heredera o por derecho propio? | ❓ | No se encontró norma previsional. Probablemente lo rige el derecho sucesorio y lo que diga la sentencia |
| P11 | Si el causante tenía haber máximo con zona austral, ¿el tope se aplica antes o después del 70 %? | ❓ | No se encontró norma. Mismo problema que REA-4 y REA-10 |
| P12 | ¿Y si el causante tenía un beneficio de la Ley 18.037 (pensión del 75 %) pero murió después del 15/07/1994? | ⚠️ | El art. 161 dice que rige la ley de la fecha de muerte. Cómo se combina con un haber de jubilación calculado con la ley anterior: no resuelto |

**Qué cambia para el programa:** el cálculo de la pensión es una multiplicación (P3/P4) sobre el haber mensual del
causante, que el programa ya sabe calcular (R012, R013, R014). Lo nuevo sería: datos de los derechohabientes, fecha de
muerte, el reparto con el tope del 100 % y dos tramos de diferencias (del causante y de la pensión).

---

## 3. Beneficios con alta anterior a la Ley 24.241 y regímenes con haber distinto

Solo se identifica qué cambia y qué norma rige. No se resuelve.

| # | Qué cambia | Marca | Norma y fuente |
|---|---|---|---|
| A1 | **Ley aplicable:** la jubilación se rige por la ley vigente al cese o a la solicitud (la que ocurra primero), si en ese momento ya tenía derecho | ✅ | Ley 24.241, art. 161 ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm)) [oficial] |
| A2 | **Derogación con excepciones:** la Ley 24.241 derogó las Leyes 18.037 y 18.038, salvo el art. 82 de la 18.037 (prescripción), y las mantiene en forma supletoria en lo compatible | ✅ | Ley 24.241, arts. 156 y 168 (ídem) [oficial] |
| A3 | **Fórmula del haber (dependencia):** un porcentaje del 70 % al 82 % del promedio de remuneraciones actualizadas de los 10 años antes del cese. El % sube con los años de edad por encima de la mínima | ⚠️ | Ley 18.037 t.o. 1976, art. 49 ([ARCA](https://biblioteca.afip.gob.ar/dcp/TOR_C_018037_1976_11_16)) [oficial]. La copia de ARCA muestra el texto **"según Ley 24.241"**. No se verificó el texto vigente en cada época (los beneficios viejos pueden haberse calculado con otra redacción) |
| A4 | **Fórmula del haber (autónomos):** promedio de los montos actualizados de las categorías en que aportó, según el tiempo en cada una | ✅ | Ley 18.038 t.o. 1980, art. 36 ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_018038_1980_03_31)) [oficial] |
| A5 | **Movilidad:** la Ley 18.037 ataba la movilidad a la variación del nivel general de salarios (reajuste dentro de los 60 días de una variación del 10 %). La Ley 24.463 cambió el régimen: hasta 03/1991 por el índice de su Anexo 1, de 04/1991 en adelante según resoluciones, y desde su vigencia la que fije el presupuesto | ⚠️ | Ley 18.037, art. 53 (ARCA, marcado derogado por art. 168 Ley 24.241); Ley 24.463, art. 7 ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/15000-19999/16102/texact.htm)) [oficial]. Qué movilidad se reclama en cada período es materia de fallos (Badaro y otros), no de norma |
| A6 | **Haber máximo y quitas:** los beneficios anteriores a la 24.241 tenían escalas de deducción propias | ⚠️ | Ley 24.463, art. 9, inc. 2 (según Ley 25.239); el inc. 1 fue derogado por el Decreto 1199/2004 (InfoLEG, ídem) [oficial]. Vigencia actual: no verificada |
| A7 | **Prescripción** de haberes: 1 año para lo devengado antes de la solicitud y 2 años para lo posterior; la solicitud interrumpe | ✅ | Ley 18.037, art. 82 (ARCA), vigente por el art. 168 de la Ley 24.241 [oficial]. Ya citado en R015 |
| A8 | **Pensión** del régimen anterior: 75 % | ✅ | Ver P8 |
| A9 | **Regímenes especiales** con haber distinto (docentes 24.016, investigadores 22.929, servicio exterior 22.731, 14.499, 22.955, discapacidad 20.475, cajas provinciales transferidas) | ❓ | Solo se identificaron por la lista de Jáuregui y por R008. No se leyeron sus fórmulas de haber. Están **fuera del alcance actual** (CLAUDE.md) |

---

## 4. Ejecución de sentencia

### 4.1 Lo que dice la norma

| # | Regla | Marca | Norma y fuente |
|---|---|---|---|
| E1 | Las sentencias que condenan a ANSES se cumplen "dentro del plazo de CIENTO VEINTE (120) días hábiles", contado desde que ANSES **recibe efectivamente el expediente administrativo** | ✅ | Ley 24.463, art. 22, según Ley 26.153 (B.O. 26/10/2006, vigente con el presupuesto 2007) ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/15000-19999/16102/texact.htm)) [oficial] |
| E2 | Si se agota la partida del presupuesto para sentencias, el Jefe de Gabinete puede ampliarla para pagar en el plazo | ✅ | Ídem [oficial] |
| E3 | El **orden de pago** lo fija cada ley de presupuesto, con prioridad para personas de mayor edad y con enfermedades graves o terminales | ⚠️ | Lo dice la ficha oficial del servicio "Consultar las sentencias judiciales de ANSES" ([argentina.gob.ar](https://www.argentina.gob.ar/servicio/consultar-las-sentencias-judiciales-de-anses)) [oficial], pero no cita la ley de presupuesto ni el artículo. No se abrió la ley de presupuesto vigente |
| E4 | ANSES publica cada mes el **listado de sentencias** con su resultado; se consulta por nombre, número de beneficio y mes. El área es la Dirección General Análisis y Liquidación de Sentencias Judiciales | ✅ (dato administrativo) | Ídem [oficial]. La página no muestra fecha de actualización |
| E5 | El retroactivo de la sentencia se acredita en la **misma cuenta** donde se cobra el haber | ⚠️ | Res. ANSES 1250/2024 (B.O. 30/12/2024) reemplaza el anexo del procedimiento de pago de prestaciones ([argentina.gob.ar, norma 407823](https://www.argentina.gob.ar/normativa/nacional/norma-407823)) [oficial]. Que ese anexo trate el pago de sentencias en la misma cuenta lo dice la prensa ([iProfesional, 08/01/2025](https://www.iprofesional.com/impuestos/420359-jubilaciones-nuevo-metodo-de-cobro-de-sentencias-por-reajuste-de-haberes)) [secundaria]: no se leyó el anexo |
| E6 | Plan de ANSES para simplificar la liquidación de sentencias: primero se reajusta el haber mensual y después se paga el retroactivo; prioridad por antigüedad de la sentencia | ❓ | Res. ANSES 307/2024 (28/06/2024), vista **solo en prensa y foros** (iProfesional y Portal de Abogados). No se encontró en el B.O. ni en argentina.gob.ar |
| E7 | Del lado de ANSES, el aplicativo SICASENT: el computista carga los parámetros de la sentencia firme, se arma una preliquidación con dos supervisiones (control del haber máximo y del retroactivo) y la liquidación final incluye retención de **impuesto a las ganancias** y **embargos** | ⚠️ | PREV-24-36/22, en sitio privado [secundaria]. No es norma publicada en el B.O. |
| E8 | **Costas:** en los juicios previsionales contra ANSES "las costas serán por su orden" | ⚠️ | Ley 24.463, art. 21 (InfoLEG, ídem) [oficial]. Su constitucionalidad está discutida: la CSJN la habría validado ("Flagello") y algunas cámaras la declararon inconstitucional ("Cattaneo", Cámara Federal de Córdoba). **Solo visto en prensa jurídica** (diariojudicial.com, abogados.com.ar): no se abrió ningún fallo |
| E9 | Que el plazo del art. 22 rige para reajustes y **no** para sentencias que mandan otorgar un beneficio | ❓ | Solo en notas y extractos de fallos [secundaria] ([abogados.com.ar](https://abogados.com.ar/index.php/determinan-plazo-para-el-cumplimiento-de-sentencias-que-ordenan-la-concesion-de-un-beneficio-de-pension-por-invalidez/8964)). No se abrió el fallo |
| E10 | Si el actor impugna la liquidación de ANSES, tiene que presentar sus **propios cálculos**; las objeciones genéricas se rechazan | ❓ | Extractos de fallos de la CFSS en una base privada (vLex) [secundaria]. Es justamente lo que el programa produce, pero no hay norma que fije el formato |

### 4.2 Pasos típicos (armados con lo de arriba; a confirmar con el abogado)

1. Sentencia firme (de cámara o de la CSJN) con los criterios: índice, topes, PBU, intereses, costas.
2. Vuelve el expediente a ANSES. Desde que lo recibe corren los 120 días hábiles (E1).
3. ANSES reajusta el haber mensual y liquida el retroactivo (E6, E7): retiene ganancias, embargos y, quizás, obra social.
4. ANSES publica el resultado en el listado mensual (E4) y acredita en la cuenta del beneficio (E5).
5. El abogado **compara** la liquidación de ANSES con la suya y, si no coincide, la impugna con sus cálculos (E10).
   Si vence el plazo sin pago, pide la ejecución.
6. Honorarios del abogado (sección 5).

**Documentos que produce ANSES** (según E7, fuente secundaria): preliquidación, liquidación final con ganancias y
embargos, formulario del computista y resultado publicado en el listado. **No se encontró** un modelo público de la
liquidación que recibe el abogado. **Qué controla el abogado** (propuesta, a confirmar): el haber reajustado de cada mes,
el retroactivo, la tasa y el período de intereses, la prescripción, la retención de ganancias y la de obra social, y los
pagos a cuenta.

---

## 5. Honorarios en juicios previsionales

| # | Regla | Marca | Norma y fuente |
|---|---|---|---|
| H1 | La UMA (Unidad de Medida Arancelaria) vale el 3 % de la remuneración básica del juez federal de primera instancia. La CSJN publica su valor | ✅ | Ley 27.423, art. 19 ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/305000-309999/305057/texact.htm)) [oficial]; valores en [csjn.gov.ar/transparencia/uma](https://www.csjn.gov.ar/transparencia/uma) (no abierta) |
| H2 | En procesos con monto, el honorario es un % del monto por tramos de UMA (por ejemplo, de 22 % a 33 % hasta 15 UMA, y de 12 % a 15 % desde 751 UMA) | ✅ | Ley 27.423, art. 21 (ídem) [oficial] |
| H3 | La regulación indica el importe en pesos y en UMA; se paga dentro de los 10 días de quedar firme | ✅ | Ley 27.423, arts. 51 y 54 (ídem) [oficial] |
| H4 | El **art. 36**, que regulaba los honorarios en las causas de seguridad social, fue **derogado** por el Decreto 157/2018 (B.O. 27/02/2018) | ✅ | Ley 27.423, nota de InfoLEG al art. 36 (ídem) [oficial]. Qué base se usa hoy en un juicio previsional (retroactivo, una cantidad de haberes, otra) **no está en la ley**: ❓ |
| H5 | Costas por su orden (art. 21 Ley 24.463): el jubilado paga a su abogado, ANSES al suyo | ⚠️ | Ver E8 |

**Ningún programa** de los relevados declara calcular la regulación judicial de honorarios. RivoLegal solo registra el
honorario que el estudio cobra al cliente sobre lo percibido.

---

## 6. Función → ¿la tiene Previsión AR hoy? → qué haría falta

Estado tomado de las fichas de `docs/normativa/` (líneas "Estado") y de `docs/estado-del-proyecto.md`, al 12/12/2026.

| Función | ¿La tiene? | Qué haría falta |
|---|---|---|
| Derecho a la PBU (edad, servicios, compensación) | Sí (R001, R002) | Validación del abogado |
| Cómputo por hijos, moratorias, PEA/PUAM | No (R003, R004, R006 en borrador sin implementar) | Respuestas del abogado; moratorias fuera del alcance actual |
| Lectura del PRPA | Sí (R009, ADR 0019 y 0025) | — |
| Control del haber de ANSES | Sí (R007) | — |
| Promedio de 120 remuneraciones con índice oficial | Sí (R009, R011) | — |
| Haber inicial completo (PBU + PC + PAP como liquida ANSES) | Parcial (R005 en Investigación, sin implementar; R007 controla PC y PAP) | Respuestas a R005 y REA-10 (obra social) |
| Haber al pago: mínimo, máximo, zona austral | Sí (R012) | Obra social: no se calcula hasta REA-10 |
| Movilidad mes a mes | Sí (R013, R010) | Valores antes de 07/2024 cuando un abogado los pida |
| Reajuste con cadena de índices | Sí (R014, con las series de `series-para-reajuste/`) | REA-1, REA-2, REA-13 a REA-15 |
| Tope liberado y % de quita (confiscatoriedad) | Parcial (R012 permite el reclamado sin máximo; R015 mide diferencias) | Ficha del criterio del 15 % (REA-4) |
| PBU reajustada ("Marinati"/Quiroga) | No | REA-3, REA-7, REA-9 y series MOPRE |
| Mínimo del 82 % del SMVM en el reclamado | No | Serie del SMVM y ficha |
| Retroactivo mes a mes (capital) | Sí (R015) | Prescripción, proporcional del primer mes (REA-17) |
| Intereses | Sí (R016, tasa pasiva) | REA-5: tasa y período que usan los juzgados |
| Aguinaldo sobre diferencias | No | REA-11: falta la norma |
| Pagos a cuenta | No (R015 y R016 lo dejan afuera) | Ficha nueva: cómo se imputan (a capital o a intereses, en qué fecha) |
| Bonos y refuerzos | No | REA-16 |
| Hoja de resumen e informe impreso | Sí (hoja de resumen, Excel del cálculo) | Ajustes que pida el abogado (#17) |
| Ejecución de sentencia (liquidar el fallo firme y comparar con la liquidación de ANSES) | Parcial: los cálculos están (R014–R016), falta cargar los criterios de **la sentencia** y la liquidación de ANSES para compararlas | Ficha nueva; un ejemplo anonimizado de liquidación de ANSES |
| Retenciones de la liquidación (ganancias, embargos, obra social sobre el retroactivo) | No | Preguntas EJ- (abajo); probablemente solo mostrar lo que retuvo ANSES |
| Plazo de 120 días hábiles | No | Calcular el vencimiento necesita un calendario de feriados y saber cuándo se recibió el expediente: dato que carga el abogado |
| Pensión derivada (70/50/20 %) | No | Ficha nueva con arts. 53, 97, 98; preguntas PEN- |
| Beneficios Ley 18.037/18.038 | No | Ficha nueva; series viejas de índices y movilidad; fuera del alcance actual salvo decisión del responsable |
| Regímenes especiales | No (solo el aviso de R008) | Fuera del alcance actual |
| Honorarios (UMA, art. 21 Ley 27.423) | No | Serie de valores de la UMA y respuesta a HON-1 (base de cálculo) |
| Rentas vitalicias de AFJP | No | Fuera del alcance; solo si un abogado lo pide |
| Escritos modelo | No | Decisión del responsable (contenido jurídico) |

---

## 7. Preguntas propuestas para el previsionalista

Propuestas para pasar a `preguntas-previsionalista.md` (este archivo no lo edita). Códigos sugeridos.

**Pensiones (PEN-)**

1. ⚠️ Cuando se reajusta el haber de un jubilado ya fallecido, ¿la pensión se recalcula aplicando el % del art. 98 sobre el haber reajustado del causante, mes a mes? *(Art. 98 habla de la prestación que "se encontraba percibiendo" el causante.)*
2. ❓ ¿Quién cobra las diferencias del causante hasta su muerte: la pensionada, los herederos por sucesión, o depende de la sentencia? ¿Se liquidan en el mismo cálculo?
3. ❓ Con zona austral y haber máximo, ¿el tope se aplica al haber del causante antes del 70 %, o a la pensión?
4. ⚠️ ¿Hay casos frecuentes de pensión con causante del régimen 18.037 (75 %)? ¿Vale la pena que el programa los tenga?

**Ejecución de sentencia (EJ-)**

5. ❓ ¿Qué documento entrega ANSES con la liquidación de la sentencia y qué datos trae? ¿Puede conseguir uno anonimizado?
6. ⚠️ ¿Desde qué fecha cuentan los 120 días hábiles en la práctica, y cómo sabe el abogado cuándo ANSES "recibió el expediente"?
7. ❓ En la liquidación de ANSES, ¿se retiene obra social e impuesto a las ganancias sobre el retroactivo? ¿El abogado los controla o los acepta?
8. ❓ ¿Cómo se imputan los **pagos a cuenta** (por ejemplo, un primer pago de ANSES antes de la liquidación final): primero a intereses o a capital, y a qué fecha?
9. ❓ Cuando impugna una liquidación, ¿qué formato de planilla piden los juzgados? ¿Sirve el informe de diferencias del programa?
10. ⚠️ ¿Se sigue aplicando el art. 21 de la Ley 24.463 (costas por su orden) en los juzgados donde trabaja?

**Honorarios (HON-)**

11. ❓ Derogado el art. 36 de la Ley 27.423, ¿sobre qué base regulan hoy los juzgados los honorarios en un reajuste (el retroactivo con intereses, una cantidad de haberes futuros, otra)?
12. ❓ ¿Le serviría que el programa calcule los honorarios en UMA, o lo hace aparte?

**Régimen anterior (ANT-)**

13. ⚠️ ¿Tiene casos con beneficio de la Ley 18.037/18.038? ¿Con qué redacción del art. 49 se calculaba el haber en cada época?
14. ❓ Para esos beneficios, ¿qué movilidad se reclama por período (Ley 24.463 art. 7, Badaro, otros)?

**Aguinaldo** ya está en REA-11 y **bonos** en REA-16: no se repiten.

---

## 8. Qué necesitaría el programa

Ordenado de lo más cercano a lo ya hecho a lo más lejano. Cada punto necesita su ficha y, si toca la arquitectura,
pasar por el arquitecto (CLAUDE.md).

1. **Ejecución de sentencia sobre lo que ya existe:** cargar los criterios de la sentencia (índice, topes, tasa, desde
   cuándo) y la liquidación que hizo ANSES, y mostrar mes a mes la diferencia entre las dos. Los cálculos ya están (R014 a
   R016); falta el dato de ANSES y una pantalla de comparación.
2. **Pagos a cuenta** en el retroactivo y en los intereses (después de EJ-8).
3. **Aguinaldo** sobre las diferencias (después de REA-11).
4. **Confiscatoriedad** (% de quita de cada tope y criterio del 15 %) como opción del abogado (después de REA-4).
5. **Pensión derivada:** derechohabientes, fecha de muerte, reparto 70/50/20 % con tope del 100 %, y dos tramos de
   diferencias (después de PEN-1 a PEN-3). Usa el haber mensual que el programa ya calcula.
6. **PBU reajustada y mínimo del 82 % del SMVM:** series nuevas (MOPRE, SMVM) con fuente oficial.
7. **Honorarios en UMA:** serie de la UMA (acordadas de la CSJN) y la escala del art. 21 Ley 27.423 (después de HON-11).
8. **Vencimiento de los 120 días hábiles:** solo si el abogado lo pide; necesita feriados nacionales y la fecha de
   recepción del expediente.
9. **Régimen anterior (18.037/18.038) y regímenes especiales:** fuera del alcance actual. Necesitan decisión del
   responsable, series históricas y fichas propias.

**Datos nuevos que harían falta:** valores de la UMA, SMVM mensual, MOPRE, movilidad anterior a 2009 (para 18.037),
un ejemplo anonimizado de liquidación de sentencia de ANSES y uno de pensión derivada.

---

## Fuentes consultadas (12/12/2026)

Oficiales:
- [Ley 24.241, texto actualizado (InfoLEG)](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm): arts. 27, 28, 34 bis, 53, 97, 98, 129, 156, 160, 161 y 168.
- [Ley 24.463, texto actualizado (InfoLEG)](https://servicios.infoleg.gob.ar/infolegInternet/anexos/15000-19999/16102/texact.htm): arts. 7, 9, 15 a 23.
- [Ley 18.037 t.o. 1976 (ARCA)](https://biblioteca.afip.gob.ar/dcp/TOR_C_018037_1976_11_16): arts. 49, 52, 53, 55 y 82.
- [Ley 18.038 t.o. 1980 (ARCA)](https://biblioteca.afip.gob.ar/dcp/LEY_C_018038_1980_03_31): arts. 36 y 38.
- [Ley 27.423, texto actualizado (InfoLEG)](https://servicios.infoleg.gob.ar/infolegInternet/anexos/305000-309999/305057/texact.htm): arts. 19, 21, 36, 51 y 54.
- [Ley 27.423, normas que la modifican (argentina.gob.ar)](https://www.argentina.gob.ar/normativa/nacional/norma-305057/normas-modifican).
- [Consultar las sentencias judiciales de ANSES (argentina.gob.ar)](https://www.argentina.gob.ar/servicio/consultar-las-sentencias-judiciales-de-anses).
- [Res. ANSES 1250/2024 (argentina.gob.ar)](https://www.argentina.gob.ar/normativa/nacional/norma-407823).

Programas (no normativos):
- [bluecorp.com.ar/services.html](https://www.bluecorp.com.ar/services.html), [rjyp.com.ar/sistema-jauregui](https://www.rjyp.com.ar/sistema-jauregui/), [rivolegal.com](https://rivolegal.com/soluciones/abogados-previsionales.html), [casi.com.ar/SERVICIO3](https://www.casi.com.ar/SERVICIO3).

Secundarias (solo orientan):
- [PREV-24-36/22 reproducido en ejbombellisuarez.com.ar](https://www.ejbombellisuarez.com.ar/ok/index.php/es/normativa/351-prev-24-36-22-anses-proceso-de-liquidaciones-de-sentencias-judiciales-aplicativo-sicasent-liquidaciones-semiautomaticas).
- [iProfesional, 08/01/2025, Res. ANSES 1250/24 y 307/24](https://www.iprofesional.com/impuestos/420359-jubilaciones-nuevo-metodo-de-cobro-de-sentencias-por-reajuste-de-haberes).
- [abogados.com.ar, plazo del art. 22 en pensión por invalidez](https://abogados.com.ar/index.php/determinan-plazo-para-el-cumplimiento-de-sentencias-que-ordenan-la-concesion-de-un-beneficio-de-pension-por-invalidez/8964).
- Resultados del buscador sobre costas (diariojudicial.com, abogados.com.ar) y extractos de fallos de la CFSS en vLex: no se abrieron los fallos.

**No se pudo abrir:** el informe de la Auditoría General de la Nación sobre la gestión judicial de ANSES
(agn.ar, informe 85/2015: error de certificado) y un documento de la Defensoría del Pueblo (PDF sin texto legible).
**No se encontró:** la Res. ANSES 307/2024 en fuente oficial, un manual público de BlueCorp o Jáuregui, y una norma que
regule el aguinaldo de los jubilados (REA-11).
