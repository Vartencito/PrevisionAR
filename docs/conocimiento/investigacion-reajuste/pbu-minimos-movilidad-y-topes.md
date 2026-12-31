# PBU reajustada, mínimo del 82 %, movilidad (Badaro, Sánchez, 2020-2024) y topes

Investigación del 12/12/2026 (investigador previsional). Todas las páginas citadas se abrieron ese día, salvo que se
diga otra cosa. Esto **no es una ficha** y no decide criterios: los criterios judiciales los elige el abogado. Las
preguntas existentes están en `../preguntas-previsionalista.md`, sección "Reajuste (REA-n)". Lo ya relevado en
`../fuentes-para-reajuste.md` y `../series-para-reajuste/README.md` no se repite: acá se cita.

Referencias: ✅ la norma lo dice en forma expresa · ⚠️ hay norma o fallo, hay que confirmar cómo se aplica (o la fuente
es secundaria) · ❓ sin norma ni fallo encontrado.

**Aviso sobre las fuentes de fallos:** los sitios oficiales de jurisprudencia de la CSJN (sj.csjn.gov.ar,
sjconsulta) y el repositorio del Ministerio Público de la Defensa no se pudieron leer con las herramientas de esta
investigación (formulario sin acceso directo, errores de conexión o PDF sin texto legible). Por eso casi todo lo que
se dice de fallos sale de **fuentes secundarias** (sitios jurídicos privados, foros, prensa) y va como ⚠️.

## Archivos de esta carpeta

| Archivo | Qué tiene |
|---|---|
| `pbu-minimos-movilidad-y-topes.md` | Este documento |
| `../series-para-reajuste/smvm.csv` | SMVM mensual 01/2018 a 04/2027, una resolución del Consejo por fila, con link al texto oficial. Columnas `mes;smvm;norma;link` |
| `ampo-mopre-pbu.csv` | AMPO, MOPRE y PBU con su norma. Solo 3 valores verificados; el resto son normas identificadas **sin importe** (para buscarlas) |

---

## 1. PBU reajustada: criterio "Marinati"

### 1.1 El fallo

| Dato | Valor | Fuente | Estado |
|---|---|---|---|
| Carátula | "Marinati, Nilda Ana c/ ANSeS s/ reajustes varios" | [diarioprevisional.com.ar](https://diarioprevisional.com.ar/jurisprudencia/2696) · [foro de Portal de Abogados](https://www.portaldeabogados.com/foros/viewtopic.php?t=262302) | ⚠️ secundaria |
| Tribunal | Cámara Federal de la Seguridad Social, **Sala III** (el foro lo dice; diarioprevisional no indica la sala) | ídem | ⚠️ |
| Fecha y expediente | **14/07/2022**, expte. 73433/2010 | ídem | ⚠️ |
| Tipo | Sentencia interlocutoria en la **etapa de ejecución** | diarioprevisional | ⚠️ |

Esto resuelve la parte de identificación de **REA-3** (hasta ahora "no se encontró"). No se pudo abrir el texto oficial.

### 1.2 Qué dice (en palabras propias)

- La sentencia de fondo ya había reconocido el reajuste y **difirió a la ejecución** el recálculo de la PBU, siguiendo
  "Quiroga" (CSJN). ⚠️ (diarioprevisional, foro)
- La protección constitucional se mide sobre **el total del haber inicial**, no sobre cada componente. El recálculo de
  la PBU procede solo si su falta produce una merma con incidencia **superior al 15 %**. ⚠️ (foro, que transcribe la
  sentencia)
- **Fórmula** de la incidencia, según la sentencia: "M.C. x 100 / H.I.R.S.". M.C. es la merma en dinero (PBU
  reajustada menos PBU de la caja); H.I.R.S. es el haber inicial **reajustado según sentencia** (PBU de la caja + PC y
  PAP reajustadas). ⚠️
- **Números del caso:** PBU de la caja $ 200; PBU reajustada propuesta por la actora $ 241,15; merma $ 41,15;
  H.I.R.S. $ 1.008,43 (200 + 795,41 + 13,02). Incidencia 41,15 × 100 / 1.008,43 = **4,08 %** → no supera el 15 %, se
  rechaza el recálculo. La cuenta cierra con esos números. ⚠️
- **Índice para actualizar la PBU: la sentencia no lo dice** según las dos fuentes. El autor del foro opina que se usa
  "el índice de Badaro", aunque reconoce que "el fallo no lo dice". ❓

**Diferencia con lo que hace el programa de referencia:** el informe de CD-001 dice que "Marinati" actualiza el MOPRE
desde 1995 con una cadena de índices y reemplaza la PBU si la diferencia supera el 15 % (ver
`../informes-de-referencia-reajuste.md`). En lo encontrado, el 15 % de Marinati se mide como **merma de la PBU sobre el
haber inicial total reajustado**, no como diferencia entre PBU reajustada y PBU de la caja. Son cuentas distintas: hay
que confirmarlo con el abogado (pregunta propuesta 1).

### 1.3 Otros antecedentes de la PBU

- **CSJN, "Quiroga, Carlos Alberto c/ ANSeS s/ reajustes varios"**, 11/11/2014. Ya relevado (nota del CIJ en
  `../fuentes-para-reajuste.md`, sección 8): habilita pedir el reajuste de la PBU en la ejecución si se prueba el
  perjuicio, **sin fijar porcentaje**. La cita CSJ 68/2010 (46-Q) y Fallos 337:1277 sale de fuentes secundarias
  (resultado de búsqueda; el PDF del [repositorio del MPD](https://repositorio.mpd.gov.ar/documentos/Quiroga,%20Carlos%20Alberto%20c.%20ANSES.pdf)
  no respondió). ⚠️ **14/12/2026: el texto oficial ya se leyó; ver §6.1.**
- **CFSS, Sala III, 2010** (nota CIJ 4306, ya relevada): actualiza con el ISBIC hasta 28/05/2003 la PBU congelada
  (el resumen ya relevado habla de "$ 80", que es el valor del MOPRE; no se volvió a abrir la nota), por analogía con Elliff. Es otro criterio de índice. ⚠️
- **El programa de referencia** agregó una opción "Marinati" al reajuste de la PBU en 2022, según un fragmento de
  búsqueda; la página de novedades de BlueCorp dio error 404. ❓

### 1.4 AMPO, MOPRE y PBU desde 1994 (valores con norma)

| Período | Qué rige | Norma | Estado |
|---|---|---|---|
| 07/1994 en adelante | PBU = 2,5 AMPO (art. 20 original); AMPO definido en el art. 21 | Ley 24.241, texto original ([InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/norma.htm), ya relevado) | ✅ |
| Semestres 04/1994 a 09/1997 | El AMPO lo fija la Secretaría de Seguridad Social **por semestre** | Res. SSS 26/94, 171/94, 126/95, 41/95, 28/96, 85/96 y 27/97 (lista en `ampo-mopre-pbu.csv`) | ⚠️ normas identificadas; **solo un importe verificado** |
| 10/1995 a 03/1996 | AMPO **$ 75** | Res. SSS 41/1995 (B.O. 26/09/1995), [resumen oficial](https://www.argentina.gob.ar/normativa/nacional/norma-27548) | ✅ |
| Desde 08/1997 | El AMPO se reemplaza por el MOPRE, con valor anual | Decreto 833/97 (ya relevado) | ✅ (no trae el valor inicial) |
| 1999 | MOPRE **$ 80** | Res. Conj. 99/1999 y 330/1999 (ya relevado) | ✅ |
| 1999 a 02/2009 | PBU nominal **$ 200** (2,5 × $ 80) | **No se encontró una norma que diga $ 200.** El dato sale de la cuenta 2,5 MOPRE y de los números de Marinati (PBU de la caja $ 200). Los aumentos de 2004 a 2008 se pagaron como **suplementos** aparte (Decretos 1199/04, 764/06, 1346/07, 279/08 y art. 45 Ley 26.198) | ⚠️ |
| 03/2009 | PBU **$ 326**; los suplementos anteriores pasan a integrar la PBU hasta ese monto y el resto va a PC y PAP (art. 14); las referencias al MOPRE se reemplazan por proporciones del haber mínimo (art. 13); el art. 21 se deroga (art. 5); primer ajuste 01/03/2009 (art. 15) | Ley 26.417 ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01)); efectiva desde 01/03/2009 por Res. SSS 6/2009, art. 5 ([texto](https://www.argentina.gob.ar/normativa/nacional/norma-150950/texto)) | ✅ |
| Desde 03/2009 | La PBU sigue la movilidad del art. 32 | Ley 26.417 y movilidad en `../series-para-reajuste/movilidad-2009-2024.csv`; desde 07/2024, R010 | ✅ |

- Un resultado de búsqueda dice que el Decreto 1120/94 ataba las prestaciones al AMPO de cada mes y que el Decreto
  526/95 suprimió esa regla. **No se abrió** ninguno de los dos para este punto. ❓
- **Qué índice usar para "actualizar el MOPRE desde 1995"**: no se encontró ni norma ni fallo que lo diga. Las
  alternativas que aparecen en fuentes son ISBIC (CFSS Sala III, 2010) y Badaro (opinión en un foro). ❓ Es criterio
  del abogado (REA-9 y pregunta propuesta 2).

---

## 2. Haber mínimo del 82 % del SMVM

| Afirmación | Norma y fuente | Estado |
|---|---|---|
| El Estado garantiza a quien cobra PBU con **30 años o más de servicios con aportes efectivos** un suplemento hasta llegar al **82 % del SMVM** "vigente en cada período" | Ley 24.241, art. 125 bis, incorporado por Ley 27.426, art. 5 (B.O. 28/12/2017). [InfoLEG texto actualizado](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) · [Ley 27.426](https://www.argentina.gob.ar/normativa/nacional/305214/texto) | ✅ |
| Quedan **excluidos** quienes accedieron a la PBU por moratoria (Ley 24.476 con el Dto. 1454/05, art. 6 Ley 25.994, Ley 26.970 con los cambios de la Ley 27.260) | Ley 24.241, art. 125 bis, 2.º párrafo | ✅ |
| El SMVM al que remite es el del art. 116 de la Ley de Contrato de Trabajo | ídem | ✅ |
| Reglamentación: rige desde **01/01/2018**; suma regímenes con menos de 30 años si se cumplieron la edad y los años que exigían (diferenciales, ex cajas transferidas, pensiones derivadas, entre otros); ANSES dicta el procedimiento | Res. SSS 25-E/2017 (B.O. 11/01/2018), arts. 1 a 3, [texto](https://www.argentina.gob.ar/normativa/nacional/resolución-25-2017-305749/texto). Ampliada por Res. SSS 3/2018 (no abierta) | ✅ |
| El suplemento queda fuera de la movilidad del art. 32 y puede ser absorbido por ella | Según fuentes secundarias (blogdelcontador, microjuris), en el **Anexo** de la Res. 25-E/2017, que no se pudo leer | ⚠️ |
| Cómo se calcula la diferencia (qué haber se compara: solo la jubilación, con o sin zona austral, con o sin otras prestaciones) | El texto principal no lo dice; estaría en el Anexo. **14/12/2026:** la transcripción privada del Anexo (blogdelcontador) trae 6 puntos (zona austral, aporte al INSSJP, art. 19 y art. 38), resumidos en la ficha R020; el Anexo oficial sigue sin poder abrirse | ⚠️ (REA-46 a REA-48) |
| Uso del 82 % como **piso del haber reclamado** en un reajuste judicial | **No se encontró fallo ni norma** que lo trate. El programa de referencia lo trae como parámetro en la hoja de resumen | ❓ |

### Serie oficial del SMVM

- **Quién lo fija:** el Consejo Nacional del Empleo, la Productividad y el SMVM (Ley 24.013, art. 135, inc. a, según
  la cita de la Res. 10/2024, [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/310324/20240711)). Cuando no
  hay acuerdo, la presidencia del Consejo dicta un laudo; igual sale como resolución del Consejo. ✅
- **Transcripción con norma por fila:** `../series-para-reajuste/smvm.csv` (antes `smvm-2024-2026.csv`), de 02/2024 a 04/2027, con 7 resoluciones abiertas en el
  B.O. o en argentina.gob.ar: 4/2024 (rectificada por 5/2024), 9/2024, 13/2024, 17/2024, 5/2025, 9/2025 y 4/2026. Los
  meses sin resolución nueva (06/2024, 11/2024, 09 y 10/2025) repiten el último valor y lo dicen en la columna `norma`.
- **Control:** los 39 meses coinciden con la serie secundaria de datos.gob.ar `57.1_SMVMM_0_M_34`
  ([CSV](https://apis.datos.gob.ar/series/api/series/?ids=57.1_SMVMM_0_M_34&format=csv&start_date=2017-01-01&limit=200)).
- **Antes de 02/2024** (el 125 bis rige desde 2018): la serie de datos.gob.ar sirve para tomar los números, pero hay
  que abrir cada resolución (2017 a 2023) antes de cargarlos, con el doble control del ADR 0024. No se hizo.

---

## 3. Movilidad "Badaro" y "Sánchez"

### 3.1 "Sánchez, María del Carmen c/ ANSeS s/ reajustes varios"

| Dato | Valor | Fuente | Estado |
|---|---|---|---|
| Tribunal, fecha, cita | CSJN, **17/05/2005**, S. 2758. XXXVIII, Fallos 328:1602 | [Revista jurídica UdeSA](https://revistasdigitales.udesa.edu.ar/index.php/revistajuridica/article/download/42/ayuso/51) y resultados de búsqueda | ⚠️ secundaria |
| Período | **01/04/1991 a 30/03/1995**, no 1991-2002 como decía el pedido | [Página/12, 18/05/2005](https://www.pagina12.com.ar/imprimir/diario/economia/2-51198-2005-05-18.html) y fragmentos del fallo | ⚠️ |
| Qué resolvió | La Ley de Convertibilidad (23.928) no derogó la movilidad por el **índice del nivel general de remuneraciones** del viejo art. 53 de la Ley 18.037; ese ajuste sigue hasta la Ley 24.463 (03/1995) | ídem | ⚠️ |
| A quién aplica | Beneficios del régimen anterior (Leyes 18.037/18.038) con movilidad por ese índice | ídem | ⚠️ |
| Índice después de 09/1993 | La Corte dio 60 días a la Secretaría de Seguridad Social para completarlo (secundaria). La SSS lo hizo en el **Anexo de la Res. SSS 23/2004**: índice del nivel general (INGR) hasta 09/1993 e **índice promedio (IPROM)** desde allí hasta 03/1995 | Res. ANSES (GNPyS) 64/2005 (B.O. 29/09/2005), que cita ese anexo, [texto](https://www.argentina.gob.ar/normativa/nacional/norma-110140/texto) | ✅ que existe; el anexo de la 23/2004 **no se abrió** |

### 3.2 "Badaro, Adolfo Valentín c/ ANSeS s/ reajustes varios"

| Dato | Valor | Fuente | Estado |
|---|---|---|---|
| Fallos | CSJN, **08/08/2006** (Badaro I: declara que falta la movilidad y exhorta al Congreso) y **26/11/2007** (Badaro II, Fallos 330:4866: fija el ajuste) | Resultados de búsqueda; [Diario de Cuyo](https://www.diariodecuyo.com.ar/noticias/el-caso-de-barado-como-antecedente-721477.html); [Página/12, 27/11/2007](https://www.pagina12.com.ar/imprimir/diario/elpais/subnotas/95333-30145-2007-11-27.html) | ⚠️ secundaria |
| Índice y período | **Variaciones anuales del índice de salarios, nivel general, del INDEC**, desde **01/01/2002 hasta 31/12/2006** | [Diario Judicial](https://www.diariojudicial.com/news-20308-jubilaciones-moviles); [La Nación](https://lanacion.com.ar/economia/la-corte-ratifico-limites-al-ajuste-de-jubilaciones-previo-a-este-ano-nid1133449) | ⚠️ |
| Cuánto dio en ese caso | 88,6 %, menos el 11 % de aumentos ya cobrados | Página/12 | ⚠️ |
| Después de 2006 | Elliff (CSJN 2009) aplica Badaro hasta 12/2006 (ya relevado). Algunas cámaras lo extendieron de 01/2007 a 02/2009, hasta la Ley 26.417 | [Diario Judicial](https://www.diariojudicial.com/news-60310-badaro-se-amplia) | ⚠️ |
| A quién aplica | Beneficios con alta anterior al período 2002-2006 cuyos haberes no tuvieron aumentos generales suficientes (los aumentos de 2002-2006 fueron sobre todo al haber mínimo). Que se descuenten los aumentos cobrados sale de la prensa | Página/12 | ⚠️ |
| Liquidación administrativa | ANSES dictó pautas para liquidar sentencias con Badaro (según un resultado de búsqueda; norma no identificada) | — | ❓ |

**Series que harían falta:**

- **1991-1995 (Sánchez):** el INGR y el IPROM del Anexo de la Res. SSS 23/2004. No se encontró en línea. ❓
- **2002-2006 (Badaro):** índice de salarios nivel general del INDEC, serie 2001-2012
  (`sitioanterior.indec.gob.ar/ftp/cuadros/economia/serie_is_2012.xls`, ya identificado en `../fuentes-para-reajuste.md`;
  sigue **sin abrir**: es un XLS que no se pudo leer). Como el fallo usa **variaciones anuales** dentro de 2002-2006,
  no hace falta empalmar con la serie actual del INDEC (base 10/2016, desde 10/2015). Si una cámara lo extiende a
  2007-02/2009, se usaría la misma serie 2001-2012, con la advertencia del INDEC sobre 2007-2015. ⚠️ (REA-7)
- **1995-2001:** no se encontró fallo de la Corte que fije un índice para ese tramo (Ley 24.463: movilidad por
  presupuesto). ❓

---

## 4. Movilidad 2020-2024

### 4.1 Normas (todas ✅, abiertas el 12/12/2026)

- **Ley 27.541, art. 55** (B.O. 23/12/2019, [texto](https://www.argentina.gob.ar/normativa/nacional/ley-27541-333564/texto)):
  suspende por 180 días el art. 32 de la Ley 24.241. El Poder Ejecutivo fija el aumento cada trimestre, atendiendo
  "prioritariamente a los beneficiarios de más bajos ingresos". Manda armar una comisión para un proyecto de ley de
  movilidad.
- **DNU 542/2020** (B.O. 18/06/2020, [texto](https://www.argentina.gob.ar/normativa/nacional/norma-338909/texto)): prorroga
  la suspensión "hasta el 31 de diciembre de 2020".
- **Decreto 163/2020** (B.O. 19/02/2020, [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/225670/20200219)):
  - art. 1: 2,3 % sobre el haber devengado de febrero 2020 **más $ 1.500 fijos** (en pensiones con copartícipes, la
    suma fija se reparte según la parte de cada uno);
  - art. 3: rige desde 01/03/2020 y los incrementos quedan "incorporados como parte integrante del haber";
  - art. 4: el haber mínimo y el máximo suben con el mismo porcentaje y la misma suma fija.
  - No fija la PBU ni las bases imponibles en su articulado.
- **Decretos 495/2020 (6,12 %), 692/2020 (7,5 %) y 899/2020 (5 %)**: porcentajes únicos, ya en
  `../series-para-reajuste/movilidad-2009-2024.csv`.
- **Ley 27.609**: fórmula desde 03/2021 (ya relevada).
- **DNU 274/2024** (B.O. 25/03/2024, [B.O.](https://www.boletinoficial.gob.ar/detalleAviso/primera/305089/20240325)):
  - art. 1: movilidad mensual por IPC;
  - art. 2: primera actualización con las prestaciones de julio 2024;
  - art. 3: la movilidad de junio 2024 se calcula con la fórmula anterior;
  - art. 4: abril = 12,5 % extraordinario sobre marzo más un adelanto de la movilidad de junio; mayo = adelanto;
    junio = el incremento calculado;
  - art. 5: todo es a cuenta de la movilidad de junio por la fórmula anterior. Si lo cobrado supera ese aumento, el
    excedente queda en el haber; si es menor, ANSES paga la diferencia.
  - No fija haber mínimo ni máximo.
  - Los porcentajes de cada mes y la Res. ANSES 186/2024 están en el README de la serie (REA-15).

### 4.2 Fallos sobre la suspensión y las fórmulas (todos ⚠️, fuentes secundarias)

- **CFSS, Sala II, "Galleta, Carmen c/ ANSES s/ reajustes varios", 13/11/2026** ([iProfesional, 27/11/2026](https://www.iprofesional.com/legales/470238-fallo-justicia-formula-movilidad-jubilatoria-recalculo-haber-ipc)):
  - declara la **inconstitucionalidad sobreviniente de la Ley 27.609** en el caso;
  - manda aplicar la Ley 27.426 (70 % IPC + 30 % RIPTE, trimestral) de **01/2021 a 06/2024**, y desde 07/2024 empalmar
    con el DNU 274/2024;
  - condiciona el tope del art. 9 inc. 3 de la Ley 24.463 a que la quita sea igual o mayor al 15 %, citando
    "Rapisarda" (CSJN);
  - aclara que es una pauta para ese expediente.
- **Cámara Federal de Resistencia, "Vega, Miriam del Carmen c/ ANSES s/ reajustes varios"** (nota de [iProfesional, 11/09/2025](https://www.iprofesional.com/legales/437213-justicia-argentina-declara-inconstitucional-suspender-movilidad-jubilatoria)):
  - considera inaplicables el art. 1 de la Ley 27.541 y la fórmula de la Ley 27.609;
  - la nota no dice qué índice ordena aplicar.
- **CFSS, Sala II:** "Torterola" (2021) y "Solís" (28/11/2023) tratan el art. 55 y los decretos de 2020. Solo se vieron
  fragmentos en vLex; no se sabe el resultado. ❓
- **Juzgados que difieren el planteo a la liquidación:** hay votos que critican diferir el planteo contra la Ley 27.541
  y sus decretos a la etapa de liquidación (fragmento en vLex, "Pio"). ❓
- **CFSS, Sala 2, "Regalini", 07/09/2026** (ya relevado): difiere el planteo contra la Ley 27.609.
- **CSJN:** no se encontró un fallo de la Corte que declare inconstitucionales la suspensión de 2020 ni la Ley 27.609.
  ❓

### 4.3 Cómo entran en un reajuste (REA-14 y REA-15)

- **03/2020:** la norma es clara (2,3 % + $ 1.500 incorporados al haber). Cómo se traduce en un índice para el
  reajuste no lo dice ninguna norma ni fallo encontrado. ❓ (REA-14)
- **2021-06/2024:** si el abogado sigue un criterio tipo "Galleta", el programa necesita la **movilidad que habría dado
  la Ley 27.426** trimestre a trimestre. No hay tabla oficial de esa fórmula "hipotética". La fórmula de la Ley 27.426
  está en un anexo que en argentina.gob.ar se ve solo como imagen. Haría falta el IPC del INDEC y el RIPTE trimestral, y
  que el abogado confirme cómo se arma. ❓ (pregunta propuesta 7)
- **04-06/2024:** el art. 5 del DNU 274/2024 es expreso (a cuenta, sin devolver excedentes). Qué porcentaje usar en la
  cadena para cada fecha de alta sigue abierto. ⚠️ (REA-15)

---

## 5. Topes

| Tope | Norma y fuente | Estado |
|---|---|---|
| **Haber máximo** | Ley 24.463, art. 9, inc. 3 (ya relevado; [ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_024463_1995_03_08)). Desde 03/2009 se mueve con el art. 32 (Ley 26.417, art. 9). El valor de cada mes desde 07/2024 está en R010 | ✅ |
| Escala de deducción sobre el excedente del máximo (leyes anteriores) | Res. SSS 6/2009: según la lectura automática, aplica una deducción del 15 % sobre lo que excede el haber máximo de la escala de la Ley 24.463, desde 01/03/2009 ([texto](https://www.argentina.gob.ar/normativa/nacional/norma-150950/texto)). Hay que releerlo: puede referirse al inc. 2 del art. 9 (deducciones de leyes anteriores) | ⚠️ |
| **Tope de la PC** | Ley 24.241, art. 26: máximo de 1 AMPO por año de servicios con aportes (InfoLEG, texto actualizado). Res. SSS 6/2009, reglamentación del art. 24, ap. 6: **0,208 haberes mínimos por año** desde 01/03/2009. Lo repite la Res. SSS 3/2021, ap. 8 ([B.O. 22/02/2021](https://www.boletinoficial.gob.ar/detalleAviso/primera/241052/20210222)) | ✅ |
| **Tope a la remuneración del mes** | Ley 24.241, art. 9: base imponible máxima (75 MOPRE en el texto de la Ley 26.222; desde 03/2009 se mueve por el art. 32, Ley 26.417 art. 10). Art. 25: en el promedio no entra lo que excede ese máximo ni el aguinaldo | ✅ |
| **Tope a la remuneración actualizada** | Res. SSS 3/2021, art. 4, ap. 4: las actualizadas no superan la base máxima vigente a la cesación; las anteriores al 01/02/1994 quedan afuera. Reemplaza el art. 14 de la Res. SSS 6/2009, que la Res. 3/2021 revocó (art. 5) | ✅ (ya relevado en `../indices-de-actualizacion.md`) |
| **Confiscatoriedad del 15 %: "Actis Caporale"** | CSJN, **19/08/1999**, Fallos 323:4216. Según fallos de cámara: el tope vale si la quita no es confiscatoria, y es confiscatoria si supera el **15 %** del haber que correspondería sin topes. Fragmentos de [vLex](https://ar.vlex.com/vid/buso-juan-carlos-c-924199022). Texto oficial no abierto | ⚠️ (REA-4) |
| **"Villanustre, Raúl Félix s/ jubilación"** | CSJN, 17/12/1991. Según cámaras, es una doctrina para **limitar el haber reajustado** de un beneficiario de la Ley 18.037. Se usa cuando se declaran inconstitucionales los topes legales. Fragmentos de [vLex](https://ar.vlex.com/vid/chirino-marta-beatriz-c-924351275). Tomo de Fallos no verificado | ⚠️ (REA-4) |
| **"Gemelli"** | El "Gemelli, Esther Gilda" de la CSJN encontrado es del **28/07/2005** y trata la movilidad del régimen docente (Ley 24.016), **no los topes** ([síntesis](https://desc.scjn.gob.mx/sites/default/files/2020-11/ARG19-S%C3%ADntesis.pdf), solo como fragmento de búsqueda). No se encontró un "Gemelli" sobre el haber máximo | ❓ |
| **"Rapisarda, José León"** | Citado por la CFSS en "Galleta" (2026) como fuente del 15 % | ⚠️ (solo la nota de prensa) |
| **Tope de la PC inconstitucional** | Un título de [microjuris, 18/06/2013](https://aldiaargentina.microjuris.com/2013/06/18/el-art-26-de-la-ley-24241-es-inconstitucional-dado-que-produce-una-merma-en-el-haber-previsional-que-resulta-confiscatoria/) dice que el art. 26 se declaró inconstitucional por merma confiscatoria. No se leyó el fallo | ❓ |
| **"Elliff" y los topes** | No se pudo abrir el texto (MPD y CSJN no respondieron). Lo ya relevado de Elliff es sobre el índice y la Res. ANSES 140/95 | ❓ |
| **Qué topes liberan habitualmente los juzgados** | No hay norma. En lo encontrado: haber máximo, liberado si la quita supera o iguala el 15 % ("Galleta", Actis Caporale); tope a la remuneración actualizada y de la PC, según el abogado y el programa de referencia. No se encontró un relevamiento oficial | ❓ |

---

## Preguntas propuestas para el previsionalista

1. En "Marinati" (CFSS Sala III, 14/07/2022), el 15 % se mide como **merma de la PBU** dividida por el **haber inicial
   total reajustado según sentencia**. El programa de referencia parece comparar la PBU reajustada con la de la caja.
   ¿Cuál usa usted? *(Amplía REA-3: la identificación ya está.)*
2. Para reajustar la PBU: ¿desde qué valor y fecha se parte (PBU de $ 200 / MOPRE $ 80, o AMPO de 1994-1995)? ¿Con qué
   índice (ISBIC, Badaro, RIPTE u otro)? ¿Hasta qué fecha (adquisición del derecho, 02/2009)? *(Relacionada con REA-9.)*
3. Cuando reajusta la PBU, ¿suma los **suplementos** de 2004-2008 que la Ley 26.417 metió dentro de la PBU de $ 326, o
   los deja aparte? *(Nueva.)*
4. ¿Usa el **82 % del SMVM** (art. 125 bis) como piso del haber reclamado? ¿Sobre qué importe lo compara (con o sin
   zona austral) y desde 01/2018? ¿Conoce un fallo que lo aplique en un reajuste? *(Nueva.)*
5. En "Sánchez" (1991-1995), ¿usa el INGR y el IPROM del anexo de la Res. SSS 23/2004? ¿Tiene esa tabla? *(Nueva.)*
6. En "Badaro": ¿aplica las variaciones anuales del índice de salarios del INDEC 2002-2006 y descuenta los aumentos
   cobrados? ¿Lo extiende a 2007-02/2009? *(Amplía REA-7.)*
7. Si sigue un criterio tipo "Galleta" (Ley 27.426 de 01/2021 a 06/2024), ¿de dónde saca los porcentajes trimestrales de
   esa fórmula? ¿Hay una tabla que acepten los juzgados? *(Nueva; relacionada con REA-6 y REA-15.)*
8. ¿Qué es "Rapisarda" (tribunal, fecha) y qué relación tiene con "Actis Caporale" para el 15 %? *(Amplía REA-4.)*
9. Cuando cita "Gemelli" para topes, ¿a qué fallo se refiere? El de la CSJN de 2005 que se encontró es sobre docentes.
   *(Nueva.)*
10. ¿Qué topes libera hoy un juzgado típico: haber máximo, remuneración actualizada, PC, todos con el 15 %? *(Amplía
    REA-4.)*
11. En la escala de deducción de la Res. SSS 6/2009 (15 % sobre el excedente del haber máximo), ¿sigue vigente y para
    qué beneficios? *(Nueva.)*

## Qué necesitaría el programa

**Series de datos (con su fuente oficial):**

| Serie | Para qué | Fuente | Estado |
|---|---|---|---|
| SMVM mensual | Piso del 82 % | Resoluciones del Consejo en el B.O.; `../series-para-reajuste/smvm.csv` (01/2018-04/2027) | Hecha (14/12/2026, #146); las resoluciones nuevas las avisa la carga automática |
| AMPO por semestre (1994-1997) y MOPRE por año (1997-2008) | Punto de partida de la PBU reajustada | Res. SSS de cada semestre y resoluciones conjuntas anuales | Solo $ 75 (10/1995) y $ 80 (1999) verificados; el resto, sin texto en línea |
| Índice de salarios nivel general INDEC 2001-2012 | Badaro y, quizás, la PBU | INDEC, sitio anterior, `serie_is_2012.xls` | Sin abrir |
| INGR e IPROM 1991-1995 | Sánchez | Anexo de la Res. SSS 23/2004 | No encontrado en línea |
| Movilidad hipotética Ley 27.426, 2021-06/2024 | Criterio tipo "Galleta" | No es oficial: se calcularía con IPC INDEC y RIPTE (ya cargado) | Requiere ficha y la fórmula del anexo |
| Haber mínimo mensual antes de 07/2024 | Tope de la PC (0,208 haberes mínimos por año) | Resoluciones de movilidad | Falta (R010 cubre desde 07/2024) |
| Haber máximo y bases imponibles antes de 07/2024 | Topes en casos viejos | Resoluciones de movilidad | Falta |

**Reglas con norma expresa (pueden ir a ficha):**

- Tope de la PC: 0,208 haberes mínimos por año (Res. SSS 6/2009 y 3/2021).
- Tope de la remuneración actualizada (Res. SSS 3/2021, art. 4, ap. 4).
- Suplemento del 82 % del SMVM, con sus exclusiones (art. 125 bis y Res. SSS 25-E/2017).
- Decreto 163/2020 (2,3 % + $ 1.500 incorporados al haber) y DNU 274/2024, art. 5 (a cuenta).

**Parámetros que elegiría el abogado (criterio judicial, con su fallo citado):**

- PBU reajustada: sí o no; índice y tramos; fecha y valor de partida; umbral (15 %) y **cómo se mide** (Marinati: merma
  sobre el haber inicial total reajustado).
- Movilidad: Sánchez (1991-1995), Badaro (2002-2006, con o sin extensión a 2009), tramo 2020 (cómo tratar 03/2020),
  tramo 2021-06/2024 (Ley 27.609 o Ley 27.426).
- Topes liberados: haber máximo, remuneración actualizada y PC, cada uno con o sin el 15 %.
- Piso del 82 % del SMVM: aplicar o no.

---

## 6. Test de incidencia de la PBU (para R021)

Investigación del 14/12/2026 (investigador previsional). Todas las páginas se abrieron ese día. Completa el §1 sin
repetirlo. Acá: ✅ = texto oficial abierto · ⚠️ = fuente secundaria, o fallo oficial que hay que confirmar cómo se
aplica · ❓ = no encontrado.

### 6.1 "Quiroga" (CSJN): texto oficial leído

Fuente: la sentencia firmada, escaneada, en el [repositorio del MPD](https://repositorio.mpd.gov.ar/documentos/Quiroga,%20Carlos%20Alberto%20c.%20ANSES.pdf)
(6 páginas, más un link al dictamen de la Procuración). Esta vez se pudo leer la imagen de cada página.

| Punto | Qué dice (palabras propias; citas cortas) | Estado |
|---|---|---|
| Datos | CSJ 68/2010 (46-Q)/CS1, **11/11/2014**. Firman Lorenzetti, Fayt, Maqueda y Zaffaroni. Viene de la CFSS Sala I (antes, Juzgado Federal de la Seguridad Social N.º 1). La cita **Fallos 337:1277** no figura en el PDF: sale de un fallo de cámara citado por microjuris (abajo) | ✅ datos · ⚠️ tomo de Fallos |
| Qué había hecho la Cámara | Ordenó ajustar la PBU con los parámetros de "Badaro" hasta la adquisición (c. 1). Fundamento: desde la **Res. SSS 27/97**, que llevó el AMPO a **$ 80**, la PBU no se movió en más de diez años (c. 2) | ✅ |
| Naturaleza de la PBU | Rechaza que la PBU esté desvinculada de los salarios: el art. 20 original la ataba al AMPO, que reflejaba variaciones salariales (c. 4 a 6) | ✅ |
| Qué PBU se compara | La Cámara prescindió "del monto de la PBU vigente a la fecha" de adquisición y la reemplazó por otra (c. 7) | ✅ |
| **Sobre qué se mide** | La incidencia de la falta de aumentos de un componente se mide "sobre el total del haber inicial -pues es éste el que goza de protección-" (c. 10) | ✅ |
| **Umbral** | **No fija porcentaje.** Pide constatar si la quita es "confiscatoria" (c. 10). En el c. 8, entre los precedentes sobre resultados confiscatorios, cita **Fallos 323:4216** (el de "Actis Caporale", según §5) | ✅ que no fija número |
| **Índice** | **No fija índice.** Revoca la sustitución por "Badaro" porque faltó el análisis de incidencia (c. 7, 10 y 11) | ✅ |
| **Ejecución** | Revoca ese punto, pero deja a salvo el derecho: si "al tiempo de la liquidación" se prueban los hechos, se puede replantear (c. 11, doctrina "Tudor", Fallos 327:3251) | ✅ |
| PC, PAP y movilidad | Remite a "Elliff" y "Badaro" (c. 12) | ✅ |

**Qué no dice Quiroga:** la fórmula de la incidencia, si el "haber inicial total" lleva la PBU de la caja o la
reajustada, el índice ni el porcentaje. Eso viene de los fallos de cámara y primera instancia (6.2).

### 6.2 El 15 %: fuentes además de "Marinati"

| Fuente | Qué dice | Estado |
|---|---|---|
| **Juzgado Federal de la Seguridad Social N.º 6, "Guerrero, Joaquín Juan Carlos c/ ANSES s/ reajustes varios"**, expte. 52823/2015, sentencia definitiva firmada el **16/09/2026** (jueza subrogante). Publicada por el CIJ: [PDF oficial](https://www.csjn.gov.ar/archivo-cij/d/sentencia-SGU-78c0e37b-4986-4db5-ba48-401b9b804a6f.pdf) | Fija en la sentencia, "por razones de economía procesal", el índice y el método para la liquidación (c. III): | ✅ texto oficial; es criterio de **primera instancia** |
| | 1) Índice: el de **"Badaro"** (CSJN 26/11/2007), **hasta la adquisición del derecho**, "con más los incrementos" de la Ley 26.198 y los Dtos. 1346/07 y 279/08 "según corresponda". La jueza dice que antes usaba el ISBIC, pero que las **tres Salas** de la CFSS se unificaron en Badaro | ✅ lo que dice el juzgado |
| | 2) Fórmula en tres pasos: (PBU actualizada − PBU originaria) ÷ haber inicial total × 100. El haber inicial total es **PBU originaria + PC reajustada + PAP reajustada** | ✅ |
| | 3) Si el porcentaje "supere el 15%", se paga la PBU reajustada. El 15 % sale de **"Actis Caporale"** (CSJN 19/08/1999), aplicado por analogía | ✅ |
| | 4) Dice seguir a "Marinati" (Sala III, 14/07/2022) y **"Battipede, Carlos Omar"** (Sala II, **26/10/2022**) | ✅ la cita · ⚠️ los fallos no se abrieron |
| Fallos de las Salas que cita Guerrero para Badaro en la PBU | Sala I: "Dupin, Juan Pablo" (10/03/2014) y "Mobilia, María Elena" (04/08/2021). Sala II: "Santiago, Fermín Antonio" (22/02/2023). Sala III: "Sadofschi, Carlos Alberto" (21/10/2021) y "Vera, Héctor Isidro" (13/10/2022) | ⚠️ citados en fuente oficial, no abiertos |
| **CFSS Sala II, "Vargas, Aníbal Federico c/ ANSES s/ reajustes varios"**, 12/04/2022 ([microjuris](https://aldiaargentina.microjuris.com/2022/05/03/fallos-jubilaciones-para-fijar-el-limite-de-confiscatoriedad-se-debe-comparar-el-porcentaje-que-representa-la-pbu-respecto-del-haber-total-debiendo-respetarse-la-incidencia-porcentual-una-vez-actua/)) | **Otro método:** compara cuánto pesaba la PBU en el haber al inicio (19,24 %) y cuánto pesa con PC y PAP redeterminadas (7,18 %); la caída relativa (62,68 %) supera el 15 %. Índice: **ISBIC** (Res. ANSES 140/95) hasta la adquisición o hasta la Ley 26.417. Un voto limita la PBU a su peso inicial; otro no. Según el foro de abajo, Sala II lo dejó en "Battipede" | ⚠️ secundaria |
| [Foro de Portal de Abogados](https://portaldeabogados.com/foros/viewtopic.php?p=1471516) | Opiniones: las tres Salas se habrían unificado en "PBU de la caja + PC y PAP reajustadas" como divisor ("Colao", Sala I, 08/2022; "Battipede"); Sala III no reajustaría la PBU si no hay reajuste del haber; la CFSS habría convocado a **plenario** (Acta 406, 12/2025) sobre índice, procedencia y método | ⚠️ foro · ❓ plenario: no se encontró en fuentes oficiales |
| [Diario Judicial, 11/11/2014](https://www.diariojudicial.com/news-71569-un-badaro-para-la-pbu-pero-en-la-ejecucion) | Nota sobre Quiroga; coincide con 6.1 | ⚠️ (confirma, no agrega) |

**Conclusión del punto 2:** el 15 % tiene una segunda fuente **oficial**: "Guerrero" (JFSS 6, 2026), que lo toma de
"Actis Caporale" por analogía y dice seguir a Marinati y Battipede. Quiroga cita Fallos 323:4216 entre los
precedentes de confiscatoriedad, pero no dice 15 %. El texto de Actis Caporale sigue sin abrirse (REA-4).

### 6.2 bis Fallos agregados el 30/12/2026

Salieron de una guía de trabajo de un abogado, armada con IA. Se leyeron **reseñas de terceros, no las sentencias**:
todo ⚠️. Ninguna reseña dice si se reconoce toda la PBU o solo el exceso (REA-57).

| Fallo | Índice de la PBU | Umbral y cuenta |
|---|---|---|
| CFSS Sala II, "Salgado, Rosa Ester", 08/10/2025, expte. 13930/2024 ([reseña](https://www.estudioalvarezg.com/2026/07/juris-2026-Salgado-Rosa-Ester%20.html)) | Badaro 01/2002 a 12/2006 y después Ley 26.198 y Dtos. 1346/07 y 279/08, hasta la adquisición o la Ley 26.417, lo que ocurra primero. "Quiroga" no se limita por fecha de adquisición (REA-54) | No consta |
| Cámara Federal de La Plata, Sala I, "Napolitano, María Cecilia", 18/11/2025, FLP 20337/2023 ([reseña](https://www.estudioalvarezg.com/2026/11/juris-2026-Napolitano-Maria-Cecilia.html)) | Rechaza el ISBIC. AMPO/MOPRE, Badaro 2002-2006 y aumentos generales, hasta la adquisición o el 28/02/2009, lo que ocurra primero. El beneficio es de 07/2021 (REA-54) | No consta para la PBU. Para las remuneraciones aplica el art. 4 de la Ley 27.609 y no el ISBIC |
| CFSS Sala II, "Alarcón, Ramón Bernardo Tomás", 04/03/2026, expte. 14796/2024 ([reseña](https://www.estudioalvarezg.com/2026/07/juris-2026-Alarcon-Ramon-Bernardo-Tomas.html)) | La reseña no lo nombra | "Superior al 15 %", con "Marinati" y "Battipede": MC × 100 ÷ HIRS |
| JFSS N.º 9, "Di Pietro, Raúl Edgardo", 27/03/2026, expte. 16889/2026 ([reseña](https://www.estudioalvarezg.com/2026/07/juris-2026-Di%20Pietro-Raul-Edgardo.html)) | Badaro. El cese es posterior a 08/2016 (REA-54) | Superior al 15 %; el recálculo queda para la ejecución |
| JFSS N.º 8, "Díaz, Rubén Antonio", 07/09/2026, CSS 46248/2023 ([resumen automático](https://jurisprudenciaarg.com/fallos/1447839-diaz-ruben-antonio-c-anses-s-reajustes-varios)) | Badaro | Mayor a 15: (PBU reajustada − PBU sin reajustar) × 100 ÷ haber inicial |

**Qué orientan, sin cerrar ninguna pregunta:** el índice más repetido es Badaro (REA-53); hay fallos que admiten el test
en beneficios posteriores a 02/2009 (REA-54); y las tres reseñas que dan umbral dicen "más del 15 %" (REA-56).

### 6.3 Índices para actualizar la PBU (AMPO/MOPRE $ 80)

**Valor de partida:** la Res. Conj. SSS 29/97 y SH 178/97 (B.O. 28/04/1997), en los considerandos, dice que la Res.
SSS 27/97 fijó el AMPO en "OCHENTA PESOS ($ 80,00)" para el semestre abril-septiembre 1997
([texto](https://www.argentina.gob.ar/normativa/nacional/norma-42956/texto)). ✅ (el texto propio de la 27/97 sigue sin
abrirse; Quiroga c. 2 dice lo mismo). Esto adelanta a **04/1997** el $ 80 que en §1.4 figuraba desde 1999.

**(a) Camino "Badaro" + aumentos legales**

| Tramo | Qué hace falta | Fuente oficial | ¿Está en el repo? |
|---|---|---|---|
| 01/2002 a 12/2006 | Índice de salarios **nivel general** del INDEC | Archivo `serie_is_2012.xls`, en la sección "Series históricas" de la [página de salarios del INDEC](https://www.indec.gob.ar/Nivel4/Tema/4/31/61): <https://www.indec.gob.ar/ftp/cuadros/sociedad/serie_is_2012.xls> (también responde en `sitioanterior.indec.gob.ar/ftp/cuadros/economia/`). Se bajó el 14/12/2026 (55,5 KB). Tiene dos hojas: "Serie histórica IS" (desde **10/2001**, valor al último día de cada mes; nivel general, privado registrado, no registrado y público) y "Coeficiente de empalme" (base IV trim. 2001 = 100 con base abril 2012 = 100) | **No.** ✅ fuente ubicada · ❓ valores: el XLS es binario y no se pudo leer con las herramientas del investigador. Hay que abrirlo en Excel o LibreOffice y transcribir la columna "Nivel general" 10/2001-12/2006 |
| 01/2007 | **13 %** sobre los haberes al 31/12/2006 | Ley 26.198, art. 45 (B.O. 10/01/2007), [texto](https://www.argentina.gob.ar/normativa/nacional/ley-26198-123956/texto). El art. 51 dice que es la movilidad mínima garantizada de 2007 | No ✅ |
| 09/2007 | **12,50 %** sobre los haberes al 31/08/2007, con el suplemento del Dto. 1199/04 si corresponde | Dto. 1346/2007, art. 1 (B.O. 05/10/2007), [texto](https://www.argentina.gob.ar/normativa/nacional/norma-133008/texto) | No ✅ |
| 03/2008 y 07/2008 | **7,50 %** desde el 01/03/2008 y **7,50 %** desde el 01/07/2008 (sobre los haberes al 29/02 y al 30/06), con el suplemento del Dto. 1199/04 | Dto. 279/2008, art. 1 (B.O. 21/02/2008), [texto](https://www.argentina.gob.ar/normativa/nacional/norma-137885/texto). Ojo: son **dos** aumentos | No ✅ |
| Desde 03/2009 | Movilidad del art. 32 | `../series-para-reajuste/movilidad-2009-2024.csv` y R010 | Sí ✅ |

- "Guerrero" actualiza la PBU **solo hasta la adquisición**, así que los aumentos de 2007-2008 entran "según
  corresponda" (lectura posible: solo los anteriores a la adquisición). No está dicho. ⚠️
- El Dto. 764/06 (aumento general de 2006, convalidado por el art. 48 de la Ley 26.198) cae dentro del tramo Badaro.
  Si se descuenta es la duda ya abierta en REA-40. No se abrió. ❓

**(b) Camino ISBIC + movilidad**

| Tramo | Serie | ¿Está en el repo? |
|---|---|---|
| Hasta 02/2009 (o la adquisición) | ISBIC **no calificado**, 01/1988 a 09/2016 | Sí: `../series-para-reajuste/isbic.csv`, con doble control ✅ |
| Desde 03/2009 | Movilidad Ley 26.417 y siguientes | Sí: `../series-para-reajuste/movilidad-2009-2024.csv` ✅ |

**Qué falta, exactamente:**

1. El **índice de salarios del INDEC, nivel general, de 10/2001 a 12/2006** (de `serie_is_2012.xls`, hoja "Serie
   histórica IS"). Alcanza con ese tramo porque el fallo Badaro usa variaciones dentro de 2002-2006. Qué meses forman
   cada "variación anual" (diciembre contra diciembre u otro) lo confirma el abogado (REA-40).
2. Una tabla chica (cuatro filas) con los **aumentos legales 2007-2008** de arriba, con su norma. Los textos ya están
   abiertos; falta volcarlos a un CSV si la ficha lo pide.
3. Para el camino ISBIC **no falta nada**.

### 6.4 Ley 26.417, art. 14 (suplementos dentro de la PBU de $ 326)

- **Texto** ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01), B.O. 16/10/2008): lo que a la
  entrada en vigencia se liquidaba como "Suplemento por Movilidad" y otros incrementos pasa a integrar la PBU "en la
  medida necesaria" para llegar a los $ 326 del art. 4; el resto va a la PC y a la PAP. El art. 15 pone el primer
  ajuste el 01/03/2009. ✅
- **Lo que la ley no dice:** nada sobre el reajuste judicial de la PBU ni sobre si, al medir la incidencia, la "PBU
  originaria" es $ 200 sola o $ 200 más la parte de los suplementos. La pregunta sigue abierta. ⚠️
- **Dato relacionado:** los Dtos. 1346/07 y 279/08 aplican el aumento sobre el haber **con** el suplemento del Dto.
  1199/04, y "Guerrero" suma esos aumentos del lado de la **PBU actualizada**. Del lado de la PBU originaria, el fallo
  no aclara. ⚠️

### 6.5 Preguntas para el abogado (amplían REA-37; no se crean códigos nuevos)

1. ⚠️ ¿Usa la fórmula de "Guerrero"/"Marinati": (PBU actualizada − PBU originaria) ÷ (PBU originaria + PC y PAP
   reajustadas) × 100? ¿O la de "Vargas" (caída del peso de la PBU en el haber)?
2. ⚠️ El 15 %: ¿"más del 15 %" (Guerrero: "supere") o "15 % o más" (como en "Galleta" para el tope)?
3. ⚠️ Índice: ¿Badaro, como dice Guerrero que unificaron las tres Salas, o ISBIC? ¿Hasta la adquisición o hasta
   02/2009?
4. ⚠️ Aumentos 2007-2008 (Ley 26.198 art. 45, Dtos. 1346/07 y 279/08): ¿solo los anteriores a la adquisición?
5. ⚠️ PBU originaria: ¿$ 200, o $ 200 más los suplementos 2004-2008 (Ley 26.417 art. 14)?
6. ⚠️ Badaro: ¿qué meses forman cada variación anual y se descuenta el Dto. 764/06? (REA-40)
7. ❓ ¿Conoce el plenario de la CFSS sobre la PBU (Acta 406, 12/2025, según un foro)? ¿Se dictó?
8. ⚠️ Si la incidencia supera el 15 %, ¿se paga la PBU reajustada entera (Guerrero) o limitada a su peso inicial (un
   voto en "Vargas")? ¿Sala III la rechaza si no hay reajuste del resto del haber?
