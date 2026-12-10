# Análisis de cuatro clases del Sistema Jáuregui (2026-12-06)

**Qué son:** cuatro videos que trajo el responsable, transcritos con su herramienta local (faster-whisper). Son **fuentes secundarias**: clases y tutoriales del programa comercial "Sistema Jáuregui" (DerechoJub) y de su "escuelita" para suscriptores. Sirven para preguntas, indicios e ideas de producto, **nunca para fijar una regla** (regla 1 de `CLAUDE.md`). No se copia nada de la interfaz del programa: se toman ideas de flujo de trabajo, como en `programas-de-referencia.md`.

Las transcripciones **no se suben al repositorio** (material de terceros). Quedan en la PC del responsable: `Desktop\UCEMA\herramientas\transcripciones\`.

| Código | Video | Duración | Fecha del contenido |
|--------|-------|----------|---------------------|
| J1 | "Qué índices utilizar. Nuevos juicios de reajustes previsionales" (escuelita) | 53 min | 17/12/2020 |
| J2 | "Cálculo de haber inicial Ley 24.241" (clase práctica con un caso de 1999) | 18 min | sin fecha (caso de 1999, aumentos de 2004-2006) |
| J3 | "¿Se pueden utilizar las dos moratorias vigentes? Ley 24.476 y 27.705" | 4,5 min | 2023 (la Ley 27.705 ya es ley) |
| J4 | "Tutorial: haber inicial y reajuste de la Ley 24.241" (carga de datos) | 15 min | sin fecha (remuneraciones hasta 2016) |

**Cuidado con las fechas:** J1 es de diciembre de 2020, antes de la Ley 27.609 (movilidad 2021) y del Decreto 274/2024. Lo que dice de índices y movilidad puede estar desactualizado.

## 1. Preguntas pendientes que toca

Ninguna queda **respondida**: son indicios de una fuente secundaria. Algunas ganan una segunda voz que coincide con el abogado.

| Pregunta | Qué dicen las clases | Efecto |
|----------|----------------------|--------|
| **P-45 y R005-P4** (menos de 120 meses de remuneraciones) | J2: si trabajó menos de 120 meses, el promedio de dependencia se divide **por los meses que hay**, sin pasar de 120, y "no se achica". Lo distingue del ingreso base de invalidez y pensión, donde sí puede dividirse por meses en cero | **Coincide con el abogado** (2 voces). Ojo: el caso de J2 es de **servicios mixtos**, y para mixtos el Decreto 679/95 (art. 24, ap. 5 a) sí toma "la totalidad de los meses aportados". Puede que el criterio venga de ahí y se generalice. Repreguntar: ¿vale también para quien solo tiene dependencia? |
| **P-40 y P-44** (¿el monotributo entra en el promedio de autónomos?) | J4: los períodos de monotributo se cargan en la pantalla de autónomos con su categoría, y el importe actualizado tiene que coincidir con el promedio de autónomos del detalle del beneficio | **Indicio a favor del abogado** y en contra del video B: si el promedio de ANSES cierra con esos períodos, ANSES los promedió. Pedir al abogado un detalle del beneficio con monotributo para confirmarlo con un caso dorado |
| **R009-3** (¿el aguinaldo viene aparte?) | J2: cuando las remuneraciones salen de los sistemas de ANSES, **"generalmente"** incluyen el aguinaldo y el programa ofrece quitárselo al desagregar | Indicio de que en algunas fuentes el SAC **viene incluido**. La pantalla de R009 ya pide no cargarlo; conviene preguntar en qué documentos viene mezclado (¿PRPA, historia laboral, certificaciones?) |
| **R009-2** (tope de la remuneración actualizada) | J1: hay discusión sobre si existe un tope de actualización antes de la Res. SSS 6/2009. El programa avisa cada tope que se aplica, con el porcentaje que se pierde, y deja elegir aplicarlo o no | No cambia la convención (el PRPA de CD-001 cierra con el tope por mes). Útil para el reajuste: mostrar cuánto quita cada tope |
| **R005-P7** (tope de la PC) | J1: en un caso de 2019, el "tope de la PC" posterior a 2009 recortó casi un 10 % | Indicio de que ANSES aplica un tope a la PC. No da el valor ni la norma: sigue abierta |
| **R005-P8** (orden de mínimo, máximo y prestaciones) | J2: si el total queda por debajo del haber mínimo, el complemento **se reparte en forma proporcional** entre PBU, PC y PAP. J1: el haber máximo se aplica al final, sobre PBU + PC + PAP (en el ejemplo, quita del 13 %) | Indicio útil para el orden. Confirmar con norma y con CD-002, que tiene "complemento haber mínimo" |
| **R005-P9** (¿índice de la fecha de cese o de la solicitud?) | J2: el programa toma como **fecha de adquisición el cese** si a esa fecha se cumplían edad y servicios; ANSES "siempre paga desde la solicitud". La diferencia puede reclamarse como retroactivo | Abre un tema: la fecha de adquisición del derecho no siempre es la que usa ANSES. Agregar a R005-P9 como pregunta de práctica |
| **R005-P14** (¿índice oficial o de los fallos?) | J1 (2020): para fechas de adquisición **hasta el 28/12/2017**, la cadena de los fallos Elliff/Blanco (índice de salarios hasta 3/1995, ISBIC hasta 2/2009, después los aumentos de la Ley 26.417). Para fechas **posteriores** (Ley 27.426), el fallo Blanco avala el RIPTE: el haber inicial de ANSES "es difícil de cuestionar" salvo que se afecte algún **tope** | Responde en buena parte la pregunta de práctica: **el índice depende de la fecha de adquisición**. Para el reajuste (etapa 3), el programa debería ofrecer variantes por fecha |
| **P-38** (índice de actualización) | J1 (2020): después de la Ley 27.426 las remuneraciones se actualizan solo con el RIPTE, mientras la movilidad usaba 70 % IPC y 30 % RIPTE | Es de 2020: **no responde** qué rige hoy (Ley 27.609, Decreto 274/2024). Sigue abierta |
| **R004-11** (¿se combinan la Ley 24.476 y la UCAP?) | J3 (2023): "lo que tengo entendido" es que ANSES **no acepta** usar las dos moratorias juntas: hay que optar por una | **Indicio en contra** de lo que sugiere la norma (ninguna lo prohíbe). Es una opinión dudosa del propio expositor. Pasa a ser la pregunta central de R004-11 |
| **R004** (deudas de la Ley 24.476 sin cancelar) | J3: un asistente cita la exclusión de quien no canceló planes anteriores antes del 31/12/2021 (Ley 27.705, art. 13, ya en la ficha) y pregunta qué pasa con un plan de la 24.476 en curso. El expositor no lo sabe | Nada nuevo; confirma que es una duda real de los abogados. Hoy pesa menos: la Unidad de Pago venció |
| **P-10** (formato de los documentos de ANSES) | J4: el detalle del beneficio trae, para los años viejos, **12 meses y un total anual** por año; desde cierto año, remuneraciones mes por mes. Trae el régimen (reparto o capitalización; si no dice nada, es reparto) y el "alta mensual" | Suma datos sobre el formato del detalle del beneficio (R007 y la lectura de PDF, ADR 0019) |

## 2. Información nueva para considerar

### Para R009 (promedio de las 120) y la carga de remuneraciones

1. **Remuneraciones anuales.** Las certificaciones viejas traen un total por año (o por los meses trabajados ese año). Los programas lo **reparten en partes iguales** entre los meses. Hoy R009 pide mes por mes: una carga "total del año y meses que cubre" ahorraría mucho tiempo.
2. **Varios empleadores en el mismo mes:** se **suman** las remuneraciones del mes. Coincide con el Decreto 679/95 (art. 24, ap. 3 y 5) sobre simultaneidad. La carga debería preguntar "¿sumar o reemplazar?" cuando el mes ya tiene un importe.
3. **Monedas viejas.** Las remuneraciones anteriores a 1992 están en pesos ley, pesos argentinos o australes. Si el abogado carga el importe original (y no el actualizado del PRPA), el programa tiene que convertir la moneda. Hoy no lo contemplamos: solo importa si el abogado no tiene el actualizado. **Necesita ficha** (fuente: las leyes de cambio de moneda).
4. **Servicio probado sin remuneración probada:** se toma un importe mínimo por año. No sabemos de qué norma sale. Pregunta nueva para el abogado.
5. **Repetir el mismo importe** varios meses seguidos es lo más común: un botón para copiarlo al mes siguiente ahorra tiempo.

### Para autónomos (fuera de R009, pendiente)

6. **Corte de categorías al 28/02/2007:** los períodos de autónomo que cruzan esa fecha se parten, porque cambiaron todas las categorías. Hay que buscar la norma antes de una ficha de autónomos.
7. **Categorías históricas y actuales:** el cálculo de ANSES usa la categoría **actual** equivalente; los cálculos judiciales de equivalencias usan la **histórica**. Una tabla de equivalencias por actividad ayuda al abogado.
8. **Control con el detalle del beneficio:** el promedio de autónomos calculado tiene que coincidir con el del detalle. Es la misma idea de R007.

### Para el reajuste (etapa 3, solo ideas)

9. **Flujo en dos pasadas**, el mismo que contó el abogado el 06/12: primero reproducir a ANSES aceptando todos los topes; después recalcular quitando uno por uno los topes discutibles. Para cada tope el programa muestra **cuánto quita** (en J1: 9,7 % el de la PC y 13 % el haber máximo, unos $ 30.000 de diferencia en 2020).
10. **Topes discutibles** que nombra J1: remuneración máxima computable (cuando se aportó por más, por ejemplo con dos empleadores), tope de la remuneración actualizada, tope de la PC y haber máximo (la jurisprudencia lo declara confiscatorio si quita más del 15 %). Todos tienen fallos detrás: antes de usarlos, buscar los fallos en fuente oficial.
11. **El índice depende de la fecha de adquisición:** hasta el 28/12/2017 la cadena de los fallos; después, el RIPTE de la ley. El programa debería ofrecer la variante que corresponda a la fecha, no una sola.
12. **Leyes 18.037 y 18.038 (ceses hasta 1994)** y los reajustes de autónomos (fallos Rodríguez y Mackler: últimos 15 años o toda la historia, lo que dé más) quedan **fuera de alcance**: J1 dice que ya casi no hay casos de la 18.037.

### Para la carga de datos en general

13. **Fechas de febrero:** el detalle del beneficio a veces trae solo mes y año; al completar el día hay que usar el último día real del mes (28 o 29), no el 30. Conviene que el programa lo corrija o lo avise.
14. **Advertir si se cargan más de 120 meses**, sin impedirlo.

## 3. Qué se propone hacer

- **Anotar los indicios** en `preguntas-previsionalista.md` (hecho en este cambio: sección "Indicios de cuatro clases del Sistema Jáuregui", P-45-bis, R009-7 y R009-8).
- **Repreguntas nuevas** para la próxima hoja de reunión:
  - P-45-bis: ¿el divisor "meses que hay" vale también sin servicios mixtos?
  - R009-7: ¿en qué documentos viene el aguinaldo sumado a la remuneración?
  - R009-8: servicio probado sin remuneración probada, ¿qué importe toma ANSES y de qué norma sale?
  - R004-11 (reformulada): ¿ANSES deja combinar la Ley 24.476 con la UCAP? ¿Tiene algún caso?
  - P-44: ¿puede pasar un detalle del beneficio con monotributo (datos tapados)?
- **Ideas para el tablero** (no se implementan sin decisión): carga de remuneraciones anuales repartidas por mes, "sumar o reemplazar" y "copiar al mes siguiente" en R009; conversión de monedas viejas (ficha nueva); en la etapa 3, el detalle de cuánto quita cada tope.
