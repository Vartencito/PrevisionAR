# Servicios autónomos: promedio, categorías y reajuste

Relevamiento del 12/12/2026 (investigador previsional). Todas las páginas citadas se abrieron ese día. **No es una ficha** y no decide criterios: junta lo que dicen las normas, lo que hacen ANSES y los jueces, y lo que queda por preguntar. Las citas textuales tienen menos de 15 palabras; el resto está con palabras propias.

Marcas: ✅ la norma lo dice en forma expresa · ⚠️ hay norma, pero hay que confirmar cómo se aplica · ❓ no se encontró norma.

Contexto en el repo: R005 (haber inicial), R007 (control del detalle del beneficio, ya usa la fórmula n/m/p), R009 (promedio de dependencia), R011 (actualización de remuneraciones), R014 (cadena de índices del reajuste). Hoy el motor **recibe** el promedio de autónomos ("Haber Autónomos") como dato cargado; no lo calcula.

Tabla de categorías y rentas, con la fuente de cada fila: `rentas-de-referencia-autonomos.csv` (misma carpeta).

---

## 1. Cómo calcula ANSES el promedio de autónomos (PC y PAP)

### 1.1 Lo que dice la ley

| # | Afirmación | Marca | Fuente |
|---|-----------|-------|--------|
| 1 | Los autónomos aportan sobre **rentas de referencia** fijadas por **categorías** que define la reglamentación, según la capacidad contributiva y la condición frente al IVA. | ✅ | Ley 24.241, art. 8 ([InfoLEG, texto actualizado](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm)) |
| 2 | Esas rentas se ajustan con el índice de movilidad del art. 32, con la periodicidad que fije el Poder Ejecutivo. | ✅ | Ley 26.417, art. 3 ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01)); nota de InfoLEG al art. 8 |
| 3 | PC solo autónomo: 1,5 % por año (fracción mayor de 6 meses = 1 año), **hasta 35 años**, sobre el "promedio mensual de los montos actualizados de las categorías" en que revistó el afiliado. | ✅ | Ley 24.241, art. 24 inc. b) (texto de la Ley 24.347) (InfoLEG, ídem) |
| 4 | PC mixta (servicios sucesivos o simultáneos en dependencia y autónomos): se suman las dos partes "en forma proporcional al tiempo computado para cada clase". | ✅ | Ley 24.241, art. 24 inc. c) (InfoLEG, ídem) |
| 5 | PAP: 1,5 % por año de servicios con aportes, con la misma forma y metodología que la PC. | ✅ | Ley 24.241, art. 30 (InfoLEG, ídem) |

### 1.2 Lo que dice el Decreto 679/95 (reglamentación)

Fuentes: [biblioteca de ARCA](https://biblioteca.afip.gob.ar/dcp/DEC_C_000679_1995_05_11) y [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-19348/texto), que trae también el Anexo I.

| # | Afirmación | Marca |
|---|-----------|-------|
| 6 | **Autónomos (reglamentación del art. 24, ap. 4):** se toman las rentas de referencia de las categorías en que revistó el afiliado, "considerando los valores vigentes al momento de la solicitud". O sea: no hay un índice mes a mes como en dependencia. Cada mes vale **lo que vale hoy su categoría**. | ✅ |
| 7 | **No hay límite de 10 años para autónomos:** el límite de 120 meses está escrito solo para dependencia (ap. 2). Para autónomos, la ley habla del promedio de las categorías y el decreto no recorta el período. Coincide con lo que dijo el abogado el 27/11 ("todas las categorías aportadas"). | ⚠️ (la norma no lo dice con esas palabras; se deduce de que el recorte está solo en el ap. 2) |
| 8 | **Mixtos (ap. 5):** a) dependencia, los 120 meses actualizados (si son menos, todos los meses de dependencia); b) autónomos, como en el ap. 4; c) en los meses simultáneos se suman remuneración y renta, y si la suma pasa el máximo del art. 9 se descuenta el excedente en proporción (no rige para lo devengado antes del 01/02/1994); d) se calculan por separado los dos promedios y la suma de meses no puede pasar de **420 (35 años)**: se eliminan los "meses menos favorables para el cálculo"; e) se aplica la fórmula del Anexo I. | ✅ |
| 9 | **Fórmula del Anexo I (PC mixta):** PC = 0,015 × N × [((n + p) × W + (m + p) × R) ÷ (n + m + p)], con n = meses solo en dependencia, m = meses solo autónomos, p = meses simultáneos (todos antes del 01/07/1994), W = promedio de dependencia, R = promedio de autónomos; n + m + p ≤ 420; N = años, con la fracción mayor a 0,5 redondeada hacia arriba, y N ≤ 35. **Es la fórmula que ya usa R007** (en los meses simultáneos pesan W + R) y que cerró al centavo con CD-002. | ✅ |
| 10 | **PAP (reglamentación del art. 30):** usa todos los meses con aportes desde julio de 1994 inclusive, "sin limitación en cuanto al tiempo" (considerandos). | ✅ |
| 11 | ¿La PAP mixta usa la misma fórmula del Anexo I con los meses desde 07/1994? El art. 30 de la ley remite a la metodología de la PC, pero no se leyó un anexo propio para la PAP. CD-002 cierra con esa fórmula. | ⚠️ |
| 12 | **Servicios con aportes, autónomos:** los períodos en que las cotizaciones se devengaron **e ingresaron** (art. 2 del decreto). Un mes adeudado no cuenta. | ✅ (ya en R001) |

### 1.3 Categorías a lo largo del tiempo

| # | Afirmación | Marca | Fuente |
|---|-----------|-------|--------|
| 13 | **03/1994 a 02/2007:** 15 categorías con letra (A, B, B', C, C', D, D', E, E', F, G, G', H, I, J), en pesos en el texto original (A $ 183 … J $ 3.660), encuadradas por tablas según la actividad. Las "prima" (con apóstrofo) son para actividades con régimen diferencial. El Decreto 701/97 facultó a ajustar los montos por la variación del AMPO. | ✅ | Decreto 433/94, reglamentación del art. 8 ([ARCA](https://biblioteca.afip.gob.ar/dcp/DEC_C_000433_1994_03_24)), modificado por Decretos 1262/94, 701/97 y 1712/2004 |
| 14 | **Desde 01/03/2007:** 5 categorías con número romano: I = 5 MOPRE, II = 7, III = 10, IV = 16, V = 22. Encuadre según tablas por tipo de actividad e ingresos brutos anuales. | ✅ | Decreto 1866/2006, art. 1, art. 3 y Anexos I y II ([ARCA](https://biblioteca.afip.gob.ar/dcp/DEC_C_001866_2006_12_12)) |
| 15 | **Equivalencia de las categorías viejas para el haber:** la Res. SSS 27/2007 expresa cada categoría vieja en MOPRE (A = 3,9; B y B' = 4,7875; C y C' = 6,4; D y D' = 9,575; E y E' = 15,9875; F = 22,3625; G y G' = 31,9625; H = 47,9625; I y J = 60), tomando las rentas vigentes hasta el 27/02/2007. Rige para los arts. 24 inc. b) y 97 de la Ley 24.241 y para prestaciones pedidas desde la vigencia del Decreto 1866/2006 (art. 4). | ✅ | Res. SSS 27/2007, arts. 1 y 4 (B.O. 27/02/2007) ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/125000-129999/125725/norma.htm)) |
| 16 | **Categorías anteriores a 1994** (Ley 18.038, Decreto-Ley 7825/63, Ley 14.397): también se pasan a MOPRE, según la misma resolución y la equiparación del Decreto 1361/80. La tabla de esas equivalencias **no está** en el texto de InfoLEG. | ⚠️ | Res. SSS 27/2007, art. 2 (ídem). Falta leer el Decreto 1361/80 |
| 17 | **Corte del 27 o 28/02/2007:** los considerandos de la Res. SSS 27/2007 hablan del 28/02/2007 y el art. 1 del 27/02/2007. El Decreto 1866/2006 rige desde el 01/03/2007. El "corte al 28/02/2007" de las clases del Sistema Jáuregui coincide con estas normas. | ⚠️ (diferencia de un día entre considerandos y artículo) | Ídem |
| 18 | Una B' vale para el haber lo mismo que una B (mismo MOPRE), aunque la B' pague más aporte (el 3 % adicional de los regímenes diferenciales). | ✅ para el MOPRE (Res. SSS 27/2007); el recargo, Decreto 433/94 y 1866/2006 | Ídem |

### 1.4 Cómo se pasa de MOPRE a pesos hoy

| # | Afirmación | Marca | Fuente |
|---|-----------|-------|--------|
| 19 | Las referencias al MOPRE en las prestaciones se reemplazan por "una determinada proporción del haber mínimo garantizado"; la equivalencia la fija la autoridad que indique la reglamentación. | ✅ el texto; ⚠️ no se encontró la norma que fija esa proporción para las rentas de autónomos | Ley 26.417, art. 13 ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01)) |
| 20 | ARCA publica cada mes un PDF "Valores vigentes" con: aportes de las categorías I a V (y prima), aportes de las categorías viejas A a J ("vigentes hasta febrero de 2007", que siguen pagando quienes no se reempadronaron) y la tabla de **rentas de referencia** de I a V (art. 8). Hay archivo por mes en [arca.gob.ar/autonomos/categorias-y-aportes](https://www.arca.gob.ar/autonomos/categorias-y-aportes/2026.asp) desde **marzo 2015** (en 2015, semestral). El PDF **no cita la resolución** que fija los importes. | ⚠️ publicación oficial, no norma | PDFs de 03/2015, 07/2025, 09/2026 y 11/2026, abiertos y transcriptos en el CSV |
| 21 | Controles hechos con los PDF de ARCA (11/2026): II/I = 1,4000 (7/5), V/I = 4,3999 (≈ 22/5); aporte I ÷ renta I = 0,3200 (27 % SIPA + 5 % PAMI); aporte de la A vieja ÷ aporte de la I nueva = 0,7800 = 3,9/5, y lo mismo con la B (0,9575 = 4,7875/5). **Las tablas de ARCA son coherentes con los MOPRE del Decreto 1866/2006 y de la Res. SSS 27/2007.** | Cuenta propia, sobre datos oficiales | CSV |
| 21 bis | Control con las RG de 2009 a 2013 (14/12/2026): en cada tabla II/I = 1,4 y V/I = 4,4, y el cociente entre una tabla y la anterior es igual a la movilidad del semestre de `../series-para-reajuste/movilidad-2009-2024.csv` (por ejemplo 446,76 ÷ 400 = 1,1169 en 03/2009 y 1.435,93 ÷ 1.255,07 = 1,1441 en 09/2013). Encadenando las movilidades de 03/2014, 09/2014 y 03/2015 desde la RG 3534/2013 se llega a 2.215,48, a un centavo del PDF de ARCA de 03/2015. Coincide con el art. 3 de la Ley 26.417 (las rentas se ajustan con la movilidad). | Cuenta propia, sobre datos oficiales | CSV |
| 22 | Por lo tanto, **una lectura posible** (no escrita en ninguna norma leída): renta de una categoría vieja a la fecha de solicitud = MOPRE de la categoría × (renta I vigente ÷ 5). | ⚠️ inferencia: confirmar con un caso de ANSES | — |
| 23 | **Prueba con CD-004** (un año de autónomo anterior a 1994; datos en la carpeta privada): la renta de la categoría I de ARCA vigente a la solicitud, × 0,78 (categoría A), queda a unos pesos del "Haber Autónomos" de ANSES (0,004 %). **No cierra al centavo.** Además esos meses son anteriores a 1994 (categorías de la Ley 18.038, punto 16), así que no se sabe qué categoría tenía. Sirve como indicio de que ANSES usa valores del orden de la categoría mínima a la fecha de solicitud, no como prueba. | ⚠️ | `docs/conocimiento/casos-dorados.md` (CD-004) y PDF de ARCA 07/2025 |

### 1.5 Monotributo y moratorias (solo para ubicar el tema)

- **Monotributo:** sigue abierta la P-44 (¿entra en el promedio de autónomos?). No se investigó en esta tanda. ❓
- **Moratorias (Ley 24.476 y planes de pago):** la deuda se calcula con la categoría mínima y el valor del aporte de **junio de 1994** (Ley 24.476, art. 5; ya en R004). Una sentencia de primera instancia de 2026 (ver 3.3) usa para esos meses "los valores vigentes de las categorías actualizadas al mes de junio de 1994" según la RG AFIP 1624/04, Anexo I. La RG 1624/04 **no se abrió**. ⚠️

---

## 2. Dónde están los montos (tabla de categorías y rentas)

| Período | Qué hay | Dónde | Marca |
|---------|---------|-------|-------|
| Antes de 03/1994 | Categorías de la Ley 18.038 y anteriores | No relevado. La Res. SSS 27/2007 remite al Decreto 1361/80 | ❓ |
| 03/1994 – 02/2007 | 15 categorías con letra, en pesos (texto original del Decreto 433/94) | Decreto 433/94 (en el CSV). Los ajustes posteriores por AMPO (Decreto 701/97) no se relevaron | ⚠️ |
| Para el haber, categorías viejas | Equivalencia en MOPRE | Res. SSS 27/2007, art. 1 (en el CSV) | ✅ |
| Desde 03/2007 | Categorías I a V, en MOPRE | Decreto 1866/2006, Anexo I (en el CSV) | ✅ |
| Desde 03/2015 | Rentas I a V y aportes en pesos, por mes | PDFs de ARCA (4 meses transcriptos en el CSV) | ⚠️ publicación oficial sin resolución citada |
| 03/2007 – 02/2009 | Rentas en pesos | Anexo III original de la RG AFIP 2217/2007 (B.O. 23/02/2007): no está en texto en InfoLEG ni en argentina.gob.ar y el PDF de la biblioteca de ARCA no abrió. Solo la I ($ 400) está confirmada, por la RG AFIP 2249/2007, art. 1 inc. b) | ⚠️ II a V vacías en el CSV |
| 03/2009 – 02/2014 | Rentas I a V en pesos, por semestre | RG AFIP 2585/2009, 2673/2009, 2800/2010, 2922/2010, 3063/2011, 3189/2011, 3305/2012, 3389/2012, 3453/2013 y 3534/2013, art. 1 de cada una (todas en el CSV, relevadas el 14/12/2026). Son las diez versiones del Anexo III de la RG 2217 que lista la biblioteca de ARCA | ✅ |
| 03/2014 – 02/2015 | Rentas en pesos | No se encontró norma: después de la RG 3534/2013 ninguna RG sustituyó el Anexo III (la RG 3721/2015 lo eliminó) y ARCA publica PDF por año recién desde 2015. Solo fuentes privadas | ❓ vacías en el CSV |

**¿Hay una tabla oficial descargable?** No como CSV o Excel. Lo más cercano es un **PDF por mes de ARCA**, con texto seleccionable, nombre predecible (`Valores-autonomos-desde-<mes>-<año>.pdf`) y sin login. Se podría cargar como los valores de ANSES (ADR 0024), con doble control: los cocientes del punto 21 sirven de verificación automática.

**Para el cálculo de ANSES** alcanza con la tabla vigente **a la fecha de solicitud** (punto 6) y las equivalencias en MOPRE. **Para el reajuste judicial** al estilo Makler/Failembogen (3.3) hace falta, además, la serie **histórica** de los valores de cada categoría y del haber mínimo mes a mes, que no está completa en fuente oficial.

---

## 3. Reajuste de autónomos en juicio

### 3.1 Elliff y Blanco no son para autónomos

| # | Afirmación | Marca | Fuente |
|---|-----------|-------|--------|
| 24 | Elliff (CSJN, 11/08/2009) y Blanco (CSJN, 18/12/2018) tratan la actualización de las **remuneraciones** de dependencia (ISBIC hasta 02/2009, RIPTE rechazado para 1995-2008). No hablan de categorías de autónomos. | ⚠️ (ya en `fuentes-para-reajuste.md`, sección 8) | Nota oficial del CIJ sobre Blanco |
| 25 | CFSS, Sala III, 28/02/2020 (expte. CSS 92569/2014): aplica el art. 24 inc. b) y el Decreto 679/95 (valores vigentes a la solicitud) a los autónomos y usa Elliff **solo** para dependencia. No cuestiona el art. 24 inc. b). | ⚠️ secundaria (vLex, texto parcial) | [vLex](https://ar.vlex.com/vid/leyes-juan-ramon-c-843435016) |
| 26 | Cámara Federal de Mendoza, Sala B, 03/08/2020 (FMZ 21274/2014): dice que el método legal para actualizar las categorías de autónomos es **distinto** del de las remuneraciones de dependencia. El extracto se corta antes de resolver. | ⚠️ secundaria | [vLex](https://ar.vlex.com/vid/crespin-juan-andres-c-847029043) |
| 27 | Una consulta profesional de 2011 propone pedir el ISBIC (Elliff) para las rentas de autónomos, pero reconoce que **no hay jurisprudencia** que lo avale y que es incompatible con pedir Makler. | ⚠️ secundaria (Microjuris, 03/08/2011) | [Microjuris](https://aldiaargentina.microjuris.com/2011/08/03/%c2%bfque-se-debe-reclamar-en-una-demanda-de-reajuste-jubilatoriopensionario-contra-la-anses-cuando-los-servicios-son-exclusivamente-autonomos-y-el-beneficio-fue-otorgado-bajo-el-regimen-de-la-ley/) |
| 28 | No se encontró un fallo que aplique el RIPTE a las categorías de autónomos. | ❓ | Búsquedas en vLex, CSJN y buscador general |

### 3.2 El criterio usual: "Makler" (y "Failembogen" para el cálculo)

| # | Afirmación | Marca | Fuente |
|---|-----------|-------|--------|
| 29 | **"Makler, Simón c/ ANSeS s/ inconstitucionalidad ley 24.463"**, CSJN, 20/05/2003: según la cita de una sentencia oficial, hay que considerar **todos los años y categorías efectivamente aportados**, para que se refleje el esfuerzo contributivo. Nació en un beneficio de la Ley 18.038 (que tomaba los últimos 15 años). **No se abrió el texto oficial de la CSJN**; el número de Fallos no se confirmó. | ⚠️ | Citado en la sentencia de JFSS n.º 7 (punto 31) |
| 30 | Varias cámaras lo aplican también a beneficios de la **Ley 24.241**, rechazando el argumento de ANSES de que era solo para la Ley 18.038: por ejemplo, Cámara Federal de Rosario, Sala A, 13/07/2023 (FRO 14202/2020). Otras lo discuten (Mendoza, Sala B, 2021). | ⚠️ secundaria | [vLex](https://ar.vlex.com/vid/zamboni-rodolfo-omar-c-938370113) |
| 31 | **Cómo lo liquida una sentencia oficial reciente** (Juzgado Federal de la Seguridad Social n.º 7, sentencia definitiva firmada el 16/09/2026, expte. 41132/2025, servicios mixtos, adquisición 2011; [PDF en csjn.gov.ar](https://www.csjn.gov.ar/archivo-cij/d/sentencia-SGU-d5de7d47-0fea-4337-80a0-b1a39a62b512.pdf)). Siguiendo **"Failembogen, Indy"** (CFSS, Sala II, 11/03/2009) ordena a ANSES: a) poner la categoría aportada en cada período; b) el haber mínimo de ese período; c) cuántos haberes mínimos representa la categoría en cada período; d) sumar c); dividir por los meses aportados (promedio en "haberes mínimos"); multiplicar por el **haber mínimo vigente al obtener la prestación**. Eso da la renta presunta promedio para el 1,5 % por año del art. 24 inc. b), y **el mismo promedio** se usa para la PAP. | ⚠️ primera instancia (no es doctrina obligatoria), fuente oficial | PDF citado, considerando III |
| 32 | La misma sentencia **excluye** de ese método los meses de autónomo pagados por **moratoria o plan de pagos** (no se aportaron en su momento): para ellos usa los valores de las categorías a junio de 1994 (RG AFIP 1624/04, Anexo I), citando "Pedrotti" (CFSS, Sala I, 16/06/2017). | ⚠️ ídem | Ídem |
| 33 | En la misma sentencia, la parte de dependencia va con Elliff/Blanco (ISBIC hasta 02/2009 y después los índices de las Leyes 26.417, 27.426 y 27.609), con tope de Res. SSS 6/2009 inaplicable, piso en el haber percibido, intereses con tasa pasiva (Spitale) y prescripción de 2 años (art. 82, Ley 18.037). Coincide con lo ya relevado en `fuentes-para-reajuste.md`. | ⚠️ ídem | Ídem |
| 34 | Otras sentencias citadas como antecedentes del criterio Makler en CFSS: "Tognon" (Sala I, 23/11/2004) y "Failembogen" (Sala II, 11/03/2009); "Said Moisés" (Sala I, 27/04/2010) según Microjuris. **No se abrieron.** | ⚠️ | Ídem y Microjuris |
| 35 | "Rodríguez" (que las clases y un foro mencionan para quien tuvo categorías altas al final): **no se identificó** el fallo (carátula, tribunal ni fecha). | ❓ | — |
| 36 | Otros planteos que aparecen: tope de 35 años del art. 24 inc. b) (Juzgado n.º 5, "Moreira", 28/10/2003, según Microjuris; no abierto) y CSJN "V., L.M." (1985) sobre el prorrateo de la Ley 18.038 (citado en CFSS, Sala II, 26/10/2021, [vLex](https://ar.vlex.com/vid/am-emilio-cesar-c-886990303)). | ⚠️ secundaria | — |
| 36 bis | **Moratoria, más fallos (30/12/2026):** "Fernández, Horacio" (CFSS, Sala I, 16/06/2017, expte. 36626/2014) dice que los aportes ingresados por moratoria o SICAM no se actualizan: no se pagaron cuando se hacían las tareas y ya entraron a valores actualizados al fijarse la deuda. "Alarcón" (CFSS, Sala II, 04/03/2026) dice lo mismo de los planes de regularización. Coinciden con el punto 32. | ⚠️ sumario y reseña, no las sentencias | [Boletín 65, AADTYSS](https://www.aadtyss.org.ar/files/documentos/254/Boletin65.pdf) · [reseña](https://www.estudioalvarezg.com/2026/07/juris-2026-Alarcon-Ramon-Bernardo-Tomas.html) |

### 3.3 Qué significa para el cálculo

- **ANSES:** promedio = suma, mes por mes, de la renta **de hoy** (a la solicitud) de la categoría de cada mes ÷ meses. Si alguien aportó en categoría alta cuando valía mucho en relación con el haber mínimo y hoy esa categoría vale poco, pierde.
- **Makler/Failembogen:** se mide cada mes en "haberes mínimos de ese momento" y se lleva a pesos con el haber mínimo a la solicitud. El "índice" no es el ISBIC ni el RIPTE: es la **relación renta de la categoría ÷ haber mínimo** de cada época.
- **Cómo lo hacen los programas comerciales:** no se encontró documentación pública de BlueCorp ni de Jáuregui sobre su método para autónomos (en `programas-de-referencia.md` figura que importan las categorías del SICAM). ❓

---

## 4. Cómo figura en el PRPA / detalle del beneficio y cómo recalcularlo

| # | Afirmación | Marca | Fuente |
|---|-----------|-------|--------|
| 37 | El detalle del beneficio trae "**Haber Autónomos**", que es el promedio R de la fórmula (junto a "Haber Rel. Dep.", que es W), y los tiempos tomados por tramo separados en dependencia, autónomos y simultáneos. El programa ya los lee (ADR 0019) y los usa en R007. | ✅ práctica verificada con CD-002 y CD-004 | `docs/normativa/R007-control-detalle-del-beneficio.md`, `docs/decisiones/0019-carga-del-prpa-desde-fotos.md` |
| 38 | En los casos del repo el detalle **no trae la lista de categorías por mes**: solo el promedio. Las categorías salen de la historia laboral de ANSES (sección autónomos), del padrón histórico de autónomos o del SICAM de ARCA. En la muestra de historia laboral del repo esa sección decía "NO REGISTRA", así que su formato **no se conoce**. | ⚠️ | `preguntas-previsionalista.md` (P-10), `analisis-videos-haber.md` |
| 39 | **Recalcular como ANSES** (para controlar el "Haber Autónomos"): por cada mes con aporte ingresado, tomar su categoría; si es posterior al 01/03/2007, la renta I a V vigente a la solicitud; si es anterior, la equivalencia en MOPRE (Res. SSS 27/2007) pasada a pesos (punto 22, a confirmar); sumar y dividir por los meses; truncar a centavos como en CD-004 (convención ya vista en R007). | ⚠️ el método de conversión de MOPRE a pesos no está escrito; el redondeo es una observación de casos | — |
| 40 | **Recalcular como Makler/Failembogen** (reajuste): con las mismas categorías por mes, hace falta la renta de cada categoría **en cada mes histórico** y el haber mínimo de cada mes; luego el método del punto 31. | ⚠️ (criterio judicial, lo elige el abogado) | Sentencia del punto 31 |

---

## Preguntas propuestas para el previsionalista

1. Para controlar el "Haber Autónomos" de ANSES: ¿ANSES valora cada mes con la renta de su categoría **vigente a la fecha de solicitud**, aunque la persona haya cesado mucho antes? (Decreto 679/95 lo dice; ya es la R005-P11.)
2. Para las categorías viejas (A a J, antes de 03/2007): ¿ANSES las pasa a pesos como MOPRE × (renta de la categoría I ÷ 5)? ¿Tiene un detalle del beneficio con autónomos de esa época para comprobarlo?
3. Para meses de autónomo **anteriores a 1994** (Ley 18.038): ¿de dónde sale la categoría y su equivalencia? ¿Lo trae la historia laboral o el padrón histórico?
4. ¿Dónde ve usted las categorías mes por mes: historia laboral de ANSES, padrón histórico, SICAM? ¿Nos puede pasar un ejemplo con los datos tapados?
5. En juicio, para autónomos, ¿qué pide hoy: Makler con el método de "haberes mínimos" de Failembogen, o algún otro? ¿Alguna cámara aplica ISBIC o RIPTE a las categorías?
6. ¿Conoce el fallo "Rodríguez" que se cita para autónomos con categorías altas al final? ¿Carátula y fecha?
7. Para los meses pagados por moratoria o plan de pagos, ¿los jueces los excluyen siempre de Makler y los dejan a valores de junio de 1994?
8. ¿Se plantea el tope de 35 años del art. 24 inc. b) para autónomos? ¿Con qué resultado?
9. En servicios mixtos, ¿el método Makler se aplica solo a R (autónomos) y W sigue con Elliff/Blanco, y después se combinan con la fórmula del Anexo I?
10. ¿Los meses simultáneos (dependencia y autónomo) se reajustan igual, sumando W + R recalculados?
11. Monotributo (P-44): ¿entra en el promedio de autónomos y, si entra, con qué categoría y valor?
12. ¿El corte entre categorías viejas y nuevas lo toman el 28/02/2007 o el 27/02/2007?

## Qué necesitaría el programa

**Datos que carga o lee el abogado**
- Lista de **períodos de autónomo con su categoría** mes por mes (o por tramos), con marca de si fue aporte en término, moratoria o plan de pagos, y si es régimen diferencial (prima).
- El "Haber Autónomos" del detalle (ya se lee) para el control.

**Tablas (con fuente por fila, como el CSV de esta carpeta)**
- Equivalencias en MOPRE: categorías I a V (Decreto 1866/2006) y A a J (Res. SSS 27/2007). Ya transcriptas. ✅
- Rentas I a V en pesos por mes desde 2015 (PDF de ARCA), con controles automáticos de cocientes (punto 21). De 03/2009 a 02/2014 ya están con su RG (punto 21 bis). Faltan II a V de 03/2007 a 02/2009, todo 2014 y las equivalencias anteriores a 1994.
- Para Makler: rentas históricas de cada categoría **en cada mes** desde 1994 (y antes, si hay casos) y el **haber mínimo** histórico mes a mes. Desde 07/2024 el haber mínimo ya está (R010); 2009-2024 se puede armar con la movilidad del repo; antes de 2009 no está relevado.

**Reglas que sí tienen norma (candidatas a ficha)**
- Promedio R = suma de rentas a la solicitud ÷ meses con aporte ingresado (Decreto 679/95, ap. 4).
- Fórmula mixta del Anexo I, tope de 420 meses descartando los menos favorables, tope de 35 años en la PC (ya en R007/R005).
- Suma de remuneración y renta en meses simultáneos con tope del art. 9 y descuento proporcional, salvo lo devengado antes del 01/02/1994 (ap. 5 c).

**Parámetros que elige el abogado (criterio judicial)**
- Método para R en el reajuste: "como ANSES" (renta a la solicitud) o "Makler/Failembogen" (haberes mínimos de cada época).
- Qué hacer con meses de moratoria o plan de pagos (excluirlos de Makler o no).
- Si se libera el tope de 35 años o el de 420 meses.

**Lo que no hay que hacer sin confirmar**
- Convertir MOPRE a pesos con la regla del punto 22 sin un caso de ANSES que cierre al centavo.
- Tratar el monotributo como autónomo (P-44 abierta).

## Qué falta verificar

- Texto oficial de "Makler" (CSJN, 20/05/2003) y de "Failembogen" (CFSS, Sala II, 11/03/2009).
- RG AFIP 1624/04, Anexo I (valores a junio de 1994), y Decreto 1361/80 (equivalencias anteriores).
- Norma que fija la proporción MOPRE/haber mínimo después de la Ley 26.417 (art. 13), si existe para autónomos.
- Montos en pesos de 03/1994 a 02/2007 (ajustes por AMPO del Decreto 701/97), el Anexo III original de la RG AFIP 2217/2007 (categorías II a V de 03/2007 a 02/2009) y los valores de 03/2014 y 09/2014 (sin norma encontrada). Lo de 03/2009 a 02/2014 quedó relevado el 14/12/2026.
- Formato de la sección de autónomos en la historia laboral y en el SICAM.
