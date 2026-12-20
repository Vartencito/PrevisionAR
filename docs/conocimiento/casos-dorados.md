# Casos dorados

Un **caso dorado** es una historia laboral real, **anonimizada**, junto con el cómputo que hizo **ANSES** para esa misma persona. Sirve para comprobar que el programa calcula igual que ANSES, que es la validación más fuerte que tenemos (forma de trabajo aprobada el 2026-11-27).

## Qué pedirle al abogado

Para cada caso, lo que tenga de esto (cuanto más, mejor):

1. La **historia laboral** con los períodos: empleador (se reemplaza por "Empresa A", "Empresa B"…), fechas desde y hasta, tipo (dependencia o autónomo) y si tiene aportes.
2. **Lo que calculó ANSES:** total de años, meses y días de servicios, y si otorgó o denegó el beneficio. Sale de la resolución, del cómputo de servicios o de la liquidación.
3. Fecha de nacimiento, sexo según la Ley 24.241, fecha de la solicitud y prestación pedida.
4. Si hubo moratoria, años por hijo u otra particularidad, cuál.

Sirven más los casos **en el límite**: cerca de los 360 meses, con días sueltos, con febrero o un día 31 en los extremos, con trabajos superpuestos o períodos que cruzan julio de 1994.

## Cómo anonimizar (lo hace el responsable, antes de pasárselo a la IA)

| Dato | Qué hacer |
|------|-----------|
| Nombre, DNI, CUIL, domicilio, número de expediente o de beneficio | **Borrar.** No se guardan |
| Empleadores | Reemplazar por "Empresa A", "Empresa B"… (si importa el rubro, "Empresa A (comercio)") |
| Fecha de nacimiento | Mantener **mes y año** y poner día 01, salvo que el día importe para el caso (cumpleaños el mismo día de la solicitud). En ese caso, avisarlo |
| Fechas de los períodos | **Se mantienen exactas**: son las que prueban el cálculo |
| Montos | No hacen falta para el cómputo de servicios. No pasarlos |
| Capturas o PDF de ANSES | Tapar los datos personales **antes** de pasarlos. Mejor todavía: transcribir los números en una tabla |

Si un caso no se puede anonimizar sin perder lo que lo hace interesante, **no se usa**.

## Cómo llega en la práctica (desde el 12/2026)

El responsable deja en su carpeta de material (fuera del repositorio) fotos o PDF con los datos personales tapados: el
PRPA de ANSES y, a veces, el informe del programa de referencia del mismo caso. La IA lo analiza con
`/verificar-con-material-real`: transcribe con controles (la suma contra la sumatoria impresa, el coeficiente
constante en cada período, los promedios, la PC y la PAP rehechos), anota las huellas del caso fuera del repo y
**propone** sumarlo. Entra recién con el "sí" del responsable en la conversación, y se anota la fecha de aprobación.

## Cómo entra al proyecto

1. El responsable trae el caso con los datos personales tapados: pegado en el chat o, como pasa desde 12/2026, en fotos o PDF en su carpeta de material (ver la sección anterior). Dice de qué abogado viene (solo para la trazabilidad interna, no se publica su nombre sin su permiso).
2. La IA lo carga como `CD-001`, `CD-002`… en una tabla de casos dorados de la ficha que corresponda, con su origen ("resolución ANSES 2025, anonimizada").
3. **El responsable aprueba cada caso antes de que entre al repositorio** (regla de privacidad de `CLAUDE.md`).
4. La IA agrega el test. Si el programa no da lo mismo que ANSES, **no se ajusta el código para que coincida**: se abre una pregunta, porque la diferencia puede venir de un criterio de ANSES que no conocemos o de un error de carga.

Un caso dorado que coincide, más la confirmación de un abogado, alcanza para marcar una regla como **Validada**.

## Registro

| Código | Qué es | Estado |
|--------|--------|--------|
| CD-001 | Jubilación PBU/PC/PAP otorgada por ANSES en 2026. Varón, todos los servicios en relación de dependencia | **Parcial:** tiene el cómputo de ANSES, la fecha de cese y **las 120 remuneraciones del PRPA** (promedio, PC y PAP al centavo, test `CasoDoradoCd001Tests`). Faltan los períodos de la historia laboral |
| CD-002 | Prestación PBU/PC/PAP otorgada por ANSES en 2009. Varón, relación de dependencia con dos meses simultáneos de autónomo después de 7/94 | **Parcial:** tiene el cómputo de ANSES pero no los períodos. Probablemente no es del régimen general común (ver P-32) |
| CD-003 | Jubilación ordinaria de 2017, con [dato privado] de autónomo antes de 7/94. **Solo hay un cálculo de BlueCorp** y una página de remuneraciones: no es evidencia de ANSES | **Referencia:** sirve para ver la fórmula de servicios mixtos y para preguntar; no valida nada |
| CD-004 | Prestación PBU/PC/PAP **con moratoria** otorgada por ANSES en 2025. Mujer, autónomo antes de 7/94 y relación de dependencia después | **Parcial:** tiene el cómputo de ANSES pero no los períodos. La edad no cierra con la jubilación ordinaria (P-34) |
| CD-005 | Jubilación PBU/PC/PAP otorgada por ANSES en 2023 (solicitud 10/2021). Servicios **mixtos**: pluriempleo en relación de dependencia y aportes autónomos simultáneos | **Parcial:** tiene el PRPA completo (220 renglones de remuneraciones, detalle de aportes autónomos, tiempos, promedios, sumatorias y haber al alta). PC y PAP al centavo; las sumatorias, a $ [dato privado] y $ 8,41 (test `CasoDoradoCd005Tests`). Faltan los períodos de la historia laboral |
| CD-006 | Prestación PBU/PC/PAP **con moratoria** otorgada por ANSES en 2017. Relación de dependencia y 212 meses de autónomo antes de 7/94, sin simultáneos | **Parcial:** tiene el PRPA (121 renglones de remuneraciones, detalle de aportes autónomos, tiempos, promedios, sumatorias, PC y PAP). Sumatoria, promedio de dependencia, PC y PAP al centavo (test `CasoDoradoCd006Tests`). Faltan los períodos de la historia laboral |

### CD-001 (parcial) — aprobado por el responsable el 2026-11-27

Origen: notificación de acuerdo de beneficio y "Detalle del beneficio" de ANSES, con fecha de solicitud en enero de 2026, traídos por el responsable. Se registran solo los datos del cómputo. **No se guardan** el nombre, el documento, el CUIL, el domicilio, la región, los números de beneficio y de expediente ni los importes.

**Datos de la persona y fechas**

- [dato privado]. La solicitud se presentó **el día siguiente** a cumplir 65 años. "Cierre del cómputo", adquisición del derecho y solicitud son la misma fecha.
- Las 120 remuneraciones tomadas son las de los 120 meses anteriores al mes de la solicitud (el mes de la solicitud no entra).

**Cómputo de ANSES**

| | Antes del 7/94 | Después del 7/94 | Total |
|--|----------------|------------------|-------|
| Tiempo informado (relación de dependencia) | [dato privado] | [dato privado] | [dato privado] |
| Tiempo tomado para el cálculo | [dato privado] | [dato privado] | **[dato privado]** (ver P-29) |

Autónomos y simultáneos: vacíos.

**Lo que se pudo comprobar con las cuentas del propio documento**

1. **Los días sueltos se descartan** para el cálculo: los 19 días del tramo anterior a 7/94 no pasan a "tiempo tomado" ni se redondean a un mes (P-1, P-14).
2. **Las fracciones de 6 meses o menos no cuentan como año, ni en la PC ni en la PAP.** La PC y la PAP son exactamente 1,5 % × 15 años y 1,5 % × 31 años del mismo promedio (la relación PAP/PC es 31/15 al centavo). Los 4 y 5 meses sueltos no suman (P-9). El caso no muestra qué pasa con una fracción **mayor** de 6 meses.
3. **El tiempo se separa en antes y después de "7/94"** (P-8). El documento no aclara si julio de 1994 entra en uno u otro tramo.
4. **El promedio** es la suma de las 120 remuneraciones actualizadas dividida por 120 (R005).
5. **Centavos:** la PAP del documento es 1 centavo menor que la cuenta exacta. Sugiere que ANSES **trunca** en lugar de redondear (R005-n, a confirmar con más casos).
6. **Edad:** se otorgó con la solicitud presentada al día siguiente de cumplir 65. Es compatible con el criterio de R002 de fecha a fecha (P-15), pero no prueba qué pasa el mismo día del cumpleaños.

**Ampliación del 2026-11-27 (cálculo de BlueCorp del mismo caso, aprobado por el responsable)**

- **Cese de actividades: [dato privado]** (la solicitud fue en enero de 2026). ANSES computa los servicios hasta el cese, no hasta la solicitud.
- **Tramo desde 7/94, comparado con el motor:** un período del 01/07/1994 al [dato privado] da **[dato privado]** en el motor, igual que ANSES. Es la primera coincidencia del motor con un cómputo real. Confirma que se cuentan las dos fechas y que el tramo empieza el 01/07/1994. Supone trabajo continuo, sin cortes; se confirma con la historia laboral.
- **El tramo antes de 7/94 va a definir el método de días.** Con trabajo continuo hasta el 30/06/1994, los 19 días salen si el ingreso fue el **10/02/1979** con el método actual del motor (meses calendario), y si fue el **12/02/1979** con meses de 30 días. La fecha real de ingreso alcanza para saber qué método usa ANSES (P-1, A2-bis).
- **BlueCorp no es evidencia independiente del cómputo de tiempo:** copió los tiempos que había cargado ANSES ("informados por el operador"); no los calculó desde los períodos.
- **Para el haber (R005, a verificar en la fuente oficial antes de usarlo):** BlueCorp limita cada remuneración actualizada a un tope mensual (cita la Res. SSS 6/2009, art. 14) y muestra un tope para la PC. Sus importes difieren de los de ANSES en algunos centavos.

**Ampliación del 2026-12-06 (PRPA del mismo caso, aprobado por el responsable para entrar anonimizado)**

El responsable trajo el PRPA con los datos personales tapados y aprobó que entre como caso dorado. Se registran, en el test `tests/PrevisionAR.Motor.Tests/Haber/CasoDoradoCd001Tests.cs`, las 120 remuneraciones (año, mes, importe original e importe actualizado de 12/2015 a 11/2025), el "Haber Rel. Dep.", la "Sumatoria de Remuneraciones" y la PC y la PAP liquidadas. Siguen sin guardarse el nombre, los documentos, el domicilio y los números de beneficio, expediente y cuenta.

1. **R009, promedio:** con cada remuneración actualizada topeada en $ [dato privado], la suma coincide al centavo con la sumatoria de ANSES y el promedio coincide al centavo con el Haber Rel. Dep. 74 de los 120 meses superan el tope. **Sin tope no cierra** (diferencia de más de 31 millones en la suma).
2. **Tope:** la base imponible máxima publicada para el devengado enero 2026 es $ 3.823.372,95 (Res. ANSES 381/2025). Con esa cifra el promedio da 9 centavos más que ANSES: pregunta **R009-6**.
3. **Sumatoria:** ANSES la imprime con 4 decimales, pero los dos últimos en cero. La suma exacta tiene fracciones de centavo, así que se compara al centavo.
4. **R007, PC y PAP:** con el Haber Rel. Dep., 15 años para la PC y 31 para la PAP, las dos coinciden al centavo con lo liquidado.

**Qué hace falta para completarlo:** la historia laboral de esta persona (empleadores reemplazados por letras, fechas exactas, con o sin aportes) para cargarla en el programa y ver si da [dato privado] y [dato privado].

### CD-002 (parcial) — aprobado por el responsable el 2026-11-27

Origen: "Detalle del beneficio" y notificación de acuerdo de ANSES de 2009, traídos por el responsable. **No se guardan** el nombre, el documento, el CUIL, el domicilio, la región, el cónyuge ni los números de beneficio, expediente o cuenta. De los importes se registran solo los que hacen falta para verificar la fórmula (son de 2009 y no identifican a nadie).

**Datos de la persona y fechas**

- [dato privado]. Edad a la solicitud: **[dato privado]**. Con esa edad no podía acceder a la jubilación ordinaria del régimen general: es probable un régimen diferencial o especial (P-32).
- Cierre del cómputo: 31/12/2008. Solicitud y adquisición del derecho: octubre de 2009.

**Cómputo de ANSES**

| | Antes del 7/94 | Después del 7/94 |
|--|----------------|------------------|
| Informado, relación de dependencia | [dato privado] | [dato privado] |
| Informado, simultáneos (dependencia y autónomo) | — | [dato privado] |
| Tomado para el cálculo, relación de dependencia | [dato privado] | [dato privado] |

- Tiempo total informado: **[dato privado]**, que no coincide con la suma de los tramos (unos 26 años): ver P-33.
- Tiempo total tomado: impreso **"[dato privado]"**. ANSES sumó años y meses sin pasar los 13 meses a 1 año.

**Lo que se pudo comprobar con las cuentas del propio documento**

1. **Una fracción de más de 6 meses suma un año en la PC (P-9).** La PC se calculó con **17 años** a partir de [dato privado]: 1,5 % × 17 × promedio de relación de dependencia ([dato privado]) = [dato privado], igual que ANSES.
2. **Los días sueltos se descartan en cada tramo sin sumarse entre tramos (P-1, P-14).** Hay [dato privado] en el otro: juntos pasarían de un mes, pero ANSES descarta los dos.
3. **PAP con servicios mixtos.** Con 9 años y el promedio ponderado de la fórmula de servicios simultáneos (111 meses solo en dependencia y 2 meses simultáneos, con promedios de [dato privado] en dependencia y [dato privado] en autónomos): 1,5 % × 9 × [dato privado] = [dato privado], y ANSES pagó **92,12**. Coincide con la fórmula de n, m y p que el motor ya separa (R001, criterio 12) y es **el segundo indicio de que ANSES trunca** los centavos (el primero es CD-001).
4. La resolución cita casi las mismas leyes que la de CD-001 (24.241, 24.476, 25.865 y 25.994 art. 6), 16 años antes: refuerza que es un texto fijo (P-30).

**Qué hace falta para completarlo:** saber el régimen (P-32) y la historia laboral con los períodos.

### CD-003 (referencia, solo BlueCorp) — aprobado por el responsable el 2026-11-27

> **20/12/2026:** es el mismo caso que **CD-006**, que trae el PRPA de ANSES. Con él se confirmó que los 6 meses exactos
> no suman el año (P-9: ANSES liquidó la PC con 18 años y la PAP con 17) y que ANSES promedia los 212 meses de
> autónomo, no los 80 que cargó BlueCorp.

Origen: cálculo de BlueCorp ("Haber Caja" y "Haber reajustado") de una jubilación ordinaria con solicitud en septiembre de 2017, más una página de remuneraciones de ANSES (2012 a 2017). **No se guardan** nombres, documentos, domicilio, región, números de cuenta ni de beneficio, ni el nombre de quien hizo el cálculo en BlueCorp.

**No es evidencia de ANSES:** los tiempos los cargó a mano quien usó BlueCorp ("informados por el operador") y los años para la PC y la PAP los decidió BlueCorp. Se registra para la fórmula y para preguntar.

| | Antes del 7/94 | Después del 7/94 |
|--|----------------|------------------|
| Relación de dependencia | [dato privado] | [dato privado] |
| Autónomos | [dato privado] | — |

- Cese: [dato privado]. Solicitud: [dato privado].
- **6 meses exactos, según BlueCorp, no suman el año:** PC con 18 años a partir de [dato privado] (10m + [dato privado]) y PAP con 17 años a partir de [dato privado]. Coincide con el texto de la ley ("fracción **mayor** de seis meses"), pero falta confirmarlo con un cómputo de ANSES (P-9).
- **PC con servicios mixtos:** 1,5 % × 18 × promedio ponderado de dependencia (10 meses) y autónomos (212 meses). Es la fórmula de n, m y p que el motor ya separa (R001, criterio 12).
- Solo 80 de los 212 meses de autónomo tienen renta cargada. El resto podría ser moratoria, pero el documento no lo dice.
- Para el haber (R005, a verificar en las fuentes oficiales): BlueCorp aplica topes de la PC (Ley 24.241, arts. 24 y 26), de la remuneración sujeta a aportes (arts. 9 y 25) y de la remuneración actualizada (Res. SSS 6/2009, art. 14). Las remuneraciones se actualizaron según la Circular ANSES 73/2017.

### CD-004 (parcial, con moratoria) — aprobado por el responsable el 2026-11-27

Origen: "Detalle del beneficio" y notificación de acuerdo de ANSES, con solicitud en julio de 2025, traídos por el responsable. **No se guardan** nombre, documento, CUIL, domicilio, región ni números de beneficio o expediente.

**Datos de la persona y fechas**

- [dato privado]. Edad a la solicitud: **[dato privado]**. No alcanza la edad de la jubilación ordinaria (60): hay que saber por qué régimen se otorgó (P-34).
- Tipo de beneficio: **"PBU/PC/PAP - MORATORIA"**. Cierre del cómputo: noviembre de 2023. Solicitud y adquisición del derecho: julio de 2025.
- Aparece una "deuda por moratoria" con una cuota remanente de un centavo.

**Cómputo de ANSES**

| | Antes del 7/94 | Después del 7/94 | Total |
|--|----------------|------------------|-------|
| Informado | Autónomos [dato privado] | Dependencia [dato privado] | **[dato privado]** |
| Tomado para el cálculo | Autónomos [dato privado] | Dependencia [dato privado] | **[dato privado]** |

**Lo que se pudo comprobar con las cuentas del propio documento**

1. **La moratoria cuenta para llegar a los 30 años, pero no para la PC ni la PAP (R004-1, R004-2).** Los tramos suman [dato privado] y el total informado es exactamente 30 años: la diferencia, unos 11 meses, sería la moratoria. "Tomado para el cálculo" ([dato privado]) no la incluye. Falta confirmar con qué ley se hizo la moratoria (P-34).
2. **Fracciones (P-9):** la PC se calculó con 1 año a partir de [dato privado] (1,5 % × 1 × promedio de autónomos = [dato privado]; ANSES pagó [dato privado]) y la PAP con 28 años a partir de [dato privado] (1,5 % × 28 × promedio = [dato privado]; ANSES pagó [dato privado]).
3. **Autónomos por meses enteros:** de [dato privado] son 13 meses ([dato privado]), contando el primer y el último mes. El promedio de autónomos es la suma de 13 rentas dividida por 13.
4. **Centavos truncados:** las dos cuentas del punto 2 y el promedio de autónomos ([dato privado] por cuenta, [dato privado] en ANSES) se truncan, no se redondean.
5. **El texto de las leyes es fijo:** la resolución cita las mismas leyes (24.241, 24.476, 25.865, 25.994 art. 6 y 27.705) que las de CD-001 y CD-002, que no tienen moratoria. Lo que indica la moratoria es el tipo de beneficio, no la lista de leyes (P-30).

**Qué hace falta para completarlo:** el régimen y la ley de la moratoria (P-34), y la historia laboral con los períodos.

## Resumen de la evidencia de ANSES (al 2026-11-27)

| Tema | Qué muestran los casos | Casos | Pregunta |
|------|------------------------|-------|----------|
| Días sueltos | Se descartan en el cálculo, en cada tramo y sin sumarse entre tramos | CD-001, CD-002, CD-004 | P-1, P-14 |
| Fracción de año (PC y PAP) | Hasta 6 meses no suma; más de 6 meses suma un año. 6 meses exactos: solo hay el criterio de BlueCorp | CD-001, CD-002, CD-004 (CD-003, solo BlueCorp) | P-9 |
| Tramo desde 7/94 | El motor coincide con ANSES ([dato privado]) | CD-001 | P-2, P-8 |
| Moratoria | Cuenta para los 30 años, no para la PC ni la PAP | CD-004 | R004-1, R004-2 |
| Centavos | Se truncan, no se redondean (5 cuentas) | CD-001, CD-002, CD-004 | R005 |
| Leyes citadas en la resolución | Texto fijo, igual con o sin moratoria | CD-001, CD-002, CD-004 | P-30 |
| Servicios mixtos | Promedio ponderado por meses de cada tipo (n, m y p) | CD-002 (CD-003, solo BlueCorp) | R001, R005 |

## Plantilla para pasar una historia laboral

Lo más fácil es pegar en el chat el PDF o la captura **con los datos personales tapados**. Si se transcribe, sirve este formato (una fila por período, tal como figura en ANSES, sin juntar ni corregir nada):

| # | Empleador | Desde (dd/mm/aaaa) | Hasta (dd/mm/aaaa) | Tipo (dependencia / autónomo) | ¿Con aportes? | Observaciones de ANSES (si las hay) |
|---|-----------|--------------------|--------------------|-------------------------------|---------------|-------------------------------------|
| 1 | Empresa A | | | | | |
| 2 | Empresa B | | | | | |

Agregar debajo: el **total de años, meses y días** que informó ANSES (antes y después del 7/94), la fecha de solicitud y, para la edad, el mes y el año de nacimiento más cuántos días antes o después del cumpleaños se pidió.

**Cómo se compara:** la IA carga los períodos en el programa con la misma fecha de cálculo y compara tramo por tramo los años, meses y días contra ANSES. Si coinciden, el caso pasa a ser un test permanente. Si no coinciden, se anota la diferencia y se pregunta: no se cambia el código para forzar que coincida.

### CD-005 (parcial, mixto) — aprobado por el responsable el 2026-12-20

Origen: PRPA de ANSES con los datos personales tapados y el informe "Haber Caja" del programa de referencia del mismo caso,
traídos por el responsable (fotos del 20/12/2026, fuera del repositorio). Se registran, en
`tests/PrevisionAR.Motor.Tests/Haber/CasoDoradoCd005Tests.cs`, los 220 renglones de remuneraciones (año, mes, importe
original e importe actualizado), el detalle de aportes autónomos, los tiempos tomados, los promedios, las sumatorias y la
PC y la PAP del alta. **No se guardan** el nombre, los documentos, el domicilio, los empleadores ni los números de
beneficio, expediente o cuenta.

**Fechas y tiempos**

- Cese [dato privado], solicitud y adquisición del derecho [dato privado], acuerdo [dato privado], alta 12/2023.
- Tiempo tomado: dependencia [dato privado] antes del 7/94 y [dato privado] después; autónomos [dato privado] y [dato privado]; simultáneos [dato privado] y [dato privado].

**Lo que se pudo comprobar**

1. **Pluriempleo (R009, criterio 11):** 99 de los 120 meses tienen dos o tres remuneraciones (un renglón cubre solo del 10
   al 28 de febrero). ANSES las suma y topea la suma del mes.
2. **Meses simultáneos (R022):** en 59 meses hay remuneración y renta a la vez. Descontando el excedente sobre el tope en
   proporción, con la remuneración del mes sin topear antes, la sumatoria de dependencia queda $ [dato privado] por encima de la de
   ANSES (sobre $ 30,7 millones) y la de autónomos $ 8,41. Las otras lecturas (prioridad a la dependencia, al autónomo o
   topear antes) erran por cientos de miles. La diferencia que queda no se explica: preguntas R009-13 y R009-14.
3. **PC y PAP (R007, criterio 13):** con el "Haber Rel. Dep." impreso y el promedio de autónomos calculado como sumatoria ÷
   140 meses redondeado (el detalle lo imprime un centavo menos), la PC y la PAP de origen son $ [dato privado] y $ [dato privado].
   Con los ocho aumentos de la Ley 27.609 hasta 09/2023, truncando en cada uno, dan $ [dato privado] y $ [dato privado]: lo que
   liquidó ANSES al alta, al centavo. Con el promedio de dependencia redondeado la PAP no cierra (pregunta R009-15).
4. El programa de referencia reparte los meses simultáneos de otra forma y sus sumatorias no coinciden con las de ANSES.

**Qué hace falta para completarlo:** la historia laboral con los períodos, para comparar el cómputo de servicios.

### CD-006 (parcial, con moratoria) — aprobado por el responsable el 2026-12-20

Es el mismo caso que CD-003 (mismas fechas y tiempos), ahora con el PRPA de ANSES.

Origen: PRPA de ANSES de 2017 con los datos personales tapados y los informes del programa de referencia del mismo caso
("Ejemplo 3", fotos fuera del repositorio). Se registran, en `tests/PrevisionAR.Motor.Tests/Haber/CasoDoradoCd006Tests.cs`,
los 121 renglones de remuneraciones (año, mes, importe original e importe actualizado), el detalle de aportes autónomos,
los tiempos tomados, los promedios, las sumatorias y la PC y la PAP liquidadas. **No se guardan** el nombre, los
documentos, la fecha de nacimiento, el domicilio, la obra social, el banco ni los números de beneficio o expediente.

**Fechas y tiempos**

- Cese [dato privado]; solicitud, adquisición del derecho e inicial de pago [dato privado]; alta al mensual 11/2017.
- Prestación "PBU/PC/PAP - MORATORIA", con una deuda en 59 cuotas (la moratoria está fuera del alcance actual).
- Tiempo tomado: dependencia [dato privado] antes del 7/94 y [dato privado] después; autónomos [dato privado] antes del 7/94 (categoría A,
  04/1974 a 08/1980 y 07/1981 a 09/1992); sin simultáneos.

**Lo que se pudo comprobar**

1. **121 meses en el PRPA, 120 en el promedio (R009, criterio 5):** el detalle lista de 07/2007 a 07/2017; la sumatoria de
   ANSES es exactamente la de los 120 más recientes. Con este caso se cambió el criterio: antes el programa no calculaba.
2. **Promedio de dependencia truncado:** el Haber Rel. Dep. es la sumatoria ÷ 120 truncada, y la PAP liquidada sale de
   ese valor. El programa de referencia lo redondea y su PAP da un centavo más.
3. **Promedio de autónomos impreso un centavo menos (pregunta R009-15):** la sumatoria ÷ 212 da un importe exacto y el
   detalle imprime un centavo menos. La PC da igual con los dos valores.
4. **PC y PAP al centavo (R007):** con 18 años para la PC ([dato privado] + [dato privado]) y 17 para la PAP.
5. **Junio y diciembre** traen importes con fracciones de 1/13 que, desde fines de 2009, quedan casi a la mitad del
   sueldo (pregunta R009-16). Al pie hay un bloque "RESOL. 298" con otro cálculo (pregunta R009-17).
6. El programa de referencia toma 80 meses de autónomo en lugar de 212; no cambia el promedio porque es una sola categoría.

**Qué hace falta para completarlo:** la historia laboral con los períodos.
