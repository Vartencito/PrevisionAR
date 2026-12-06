# R009 — Promedio de las 120 remuneraciones actualizadas (prueba contra ANSES)

- **Estado:** Borrador revisado (ADR 0010) — **implementada** el 2026-12-06 en el motor (`Haber/PromedioDeRemuneraciones`, tests en `Haber/PromedioDeRemuneracionesTests` e `Invariantes/PromedioDeRemuneracionesInvariantesTests`), con la carga de los 120 meses en la pantalla "Control del detalle del beneficio" (`Detalle/RemuneracionesPegadas`). Los puntos **A VALIDAR** esperan al previsionalista y a un PRPA anonimizado.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R005 (normas del haber) y R007 (PC y PAP a partir de los promedios). Es la parte de R005 que **no necesita publicar los índices**: usa el coeficiente de cada mes tal como lo informa ANSES.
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
| Res. SSS 6/2009, art. 14 | La remuneración actualizada no puede superar la base imponible máxima vigente al cese |

**Evidencia de ANSES** (`docs/conocimiento/casos-dorados.md`): CD-001 divide la suma de las 120 remuneraciones actualizadas por 120. CD-001, CD-002 y CD-004 truncan los centavos. CD-004 trunca también un promedio.

## Vigencia

- Remuneraciones en relación de dependencia (art. 24 inc. a). Igual que R007, para beneficios solicitados desde el 01/07/2007.
- El coeficiente de cada mes lo carga el abogado tal como figura en el PRPA. Así la regla no depende de qué disposición trimestral corresponde.

## Excepciones (fuera de esta ficha)

- Rentas de autónomos (art. 24 inc. b) y servicios mixtos con promedios separados: los promedios de autónomos se siguen cargando en R007.
- Elegir el índice: lo trae el PRPA. Publicar las tablas oficiales es el issue #33.
- Reajuste con otro índice (fallos, el más favorable): etapa posterior.
- Menos de 120 meses: el programa avisa y **no calcula** hasta que se responda R005-P4 y P-45.

## Enunciado

1. El abogado carga, para cada mes: el **mes y año**, la **remuneración** y el **coeficiente de actualización** que informa ANSES. Opcionales: el **tope** (base imponible máxima vigente al cese) y el **promedio de ANSES**.
2. **Remuneración actualizada** de cada mes = remuneración × coeficiente, sin redondear.
3. Si se informó el tope, la remuneración actualizada de cada mes no puede superarlo.
4. **Promedio** = suma de las 120 remuneraciones actualizadas ÷ 120, **truncado a centavos**.
5. **Diferencia** = promedio del programa − promedio de ANSES. Si es cero, el informe dice "Coincide al centavo con ANSES".
6. El programa muestra, mes por mes, la remuneración, el coeficiente, la actualizada y si se le aplicó el tope, con la norma de cada paso.

## Criterios de aceptación

1. Dado 120 meses distintos con remuneración y coeficiente, cuando se calcula, entonces el promedio es la suma de remuneración × coeficiente dividida por 120, truncada a centavos.
2. Dado un promedio con más de dos decimales, cuando se calcula, entonces se trunca (no se redondea).
3. Dado un tope informado, cuando una remuneración actualizada lo supera, entonces se toma el tope para ese mes y el detalle lo marca.
4. Dado menos de 120 meses, cuando se calcula, entonces no hay promedio y se avisa cuántos faltan, citando la pregunta abierta.
5. Dado más de 120 meses, o un mes repetido, cuando se calcula, entonces no hay promedio y se dice cuál es el problema.
6. Dado una remuneración o un coeficiente negativos o cero, cuando se calcula, entonces no hay promedio y se marca el mes.
7. Dado el promedio de ANSES, cuando se calcula, entonces se informa la diferencia; con diferencia cero, "Coincide al centavo con ANSES".
8. Cada resultado lleva el código R009.

## Casos de prueba

Datos ficticios, armados para cada criterio.

| # | Entrada | Resultado esperado | Criterio |
|---|---------|--------------------|----------|
| 1 | 120 meses (01/2016 a 12/2025), remuneración 1.000,00, coeficiente 1,5 | Promedio 1.500,00 | 1 |
| 2 | 120 meses, remuneración 100,00, coeficiente 1,23456 | Cada actualizada 123,456; promedio **123,45** (redondeando daría 123,46) | 2 |
| 3 | 60 meses con remuneración 1.000,00 y coeficiente 3 (actualizada 3.000,00) y 60 con 1.000,00 y coeficiente 1. Tope 2.500,00 | Promedio 1.750,00; los 60 primeros marcados con tope. Sin tope daría 2.000,00 | 3 |
| 4 | 119 meses como el caso 1 | Sin promedio: "Falta 1 mes para llegar a 120 (R005-P4)" | 4 |
| 5 | 121 meses como el caso 1 | Sin promedio: "Hay 121 meses; el promedio usa 120" | 5 |
| 6 | Caso 1 con el mes 03/2020 cargado dos veces (120 filas) | Sin promedio: "03/2020 está repetido" | 5 |
| 7 | Caso 1 con coeficiente 0 en 05/2018 | Sin promedio: "05/2018: el coeficiente tiene que ser mayor que cero" | 6 |
| 8 | Caso 1 con promedio de ANSES 1.499,99 | Diferencia +0,01 | 7 |
| 9 | Caso 1 con promedio de ANSES 1.500,00 | Diferencia 0: "Coincide al centavo con ANSES" | 7 |

## Convenciones propuestas (A VALIDAR)

- **Truncar solo el promedio,** no cada remuneración actualizada (R009-1).
- **El tope se aplica a la remuneración ya actualizada,** mes por mes (R009-2).
- **El abogado no carga el aguinaldo** (art. 25). La pantalla lo recuerda (R009-3).
