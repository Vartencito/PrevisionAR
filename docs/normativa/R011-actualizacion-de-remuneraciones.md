# R011 — Actualización de las remuneraciones con el índice oficial

- **Estado:** Borrador revisado (ADR 0010), 2026-12-09 — **implementada** en el motor el 2026-12-12: la serie (`Motor/ValoresOficiales/SerieDeIndices`), sus datos (`Web/ValoresOficiales/indices-de-actualizacion.csv` y `disposiciones-de-indices.csv`, PR 1 y 2 del ADR 0024) y la regla mes a mes (`Motor/Haber/ActualizacionDeRemuneraciones`). Falta la pantalla. Del formato del ADR se dejó afuera `primer_mes` (cada disposición agrega un trimestre y se controla así); `boletin_oficial` es informativa.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R009 (promedio de las 120), que recibe las actualizadas que produce esta regla. R010 (valores mensuales), para el tope.
- **Decisión de arquitectura:** ADR 0024 (aceptado el 2026-12-09).
- **Investigación y fuentes:** `docs/conocimiento/indices-de-actualizacion.md` (consulta 2026-12-09).
- **Dudas:** `docs/conocimiento/preguntas-previsionalista.md`, sección R009 (R009-9 mes de adquisición, R009-10 decimales, R009-11 índice de 09 a 11/2019 en CD-001, R009-12 decimales impresos del trimestre dic-2026).
- **Issue:** [#33](https://github.com/Vartencito/PrevisionAR/issues/33).

## Para qué sirve

El PRPA trae cada remuneración con su importe actualizado, pero no el coeficiente. Con esta regla el programa
**calcula** el importe actualizado de cada mes con la serie oficial de índices. Así:
- el abogado puede calcular el promedio solo con las remuneraciones originales (sin el PRPA, o con un PRPA mal leído);
- cada renglón leído del PRPA se puede **controlar**: si el actualizado del PRPA no es igual al calculado, el renglón
  está mal leído o ANSES usó otro índice;
- se puede cambiar el mes del índice, un coeficiente o el corte de decimales y ver el efecto enseguida.

## Norma y fuente

| Norma | Qué aporta | Fuente |
|-------|-----------|--------|
| Ley 26.417, art. 2 (según Ley 27.609, art. 4) | Las remuneraciones del art. 24 de la Ley 24.241 se actualizan con un índice que se publica trimestralmente | [Biblioteca ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01) (link de R005) |
| Decreto 104/2021, art. 6 | La Secretaría de Seguridad Social publica el índice | Citado por todas las disposiciones (texto no abierto en esta consulta) |
| Res. SSS 3/2021, art. 4, ap. 3 | **Coeficiente** = índice del mes en que se adquiere el derecho ÷ índice del mes devengado | [Boletín Oficial](https://www.boletinoficial.gob.ar/detalleAviso/primera/241052/20210222) |
| Res. SSS 3/2021, Anexo I | Metodología del índice | [PDF](https://argentina.gob.ar/normativa/347293_res3-1_pdf/archivo) |
| Disposiciones SSSS trimestrales (la última: 15/2026, B.O. 03/11/2026) | El anexo de cada una publica la serie completa (base dic-2001 = 100; mensual desde 01/1970) y su alcance (ceses desde / solicitudes desde) | Tabla con links en `docs/conocimiento/indices-de-actualizacion.md` |

## Vigencia

- Remuneraciones en relación de dependencia de beneficios alcanzados por la Ley 27.609 (solicitudes desde 03/2021 y sus
  disposiciones). La serie sirve para cualquier mes devengado desde 01/1970.
- Meses devengados antes de 01/1970 (filas anuales del anexo): fuera de esta ficha; el abogado carga el coeficiente o
  usa el actualizado del PRPA.

## Excepciones (fuera de esta ficha)

- **Qué mes es el de adquisición** (cese o solicitud, R009-9): lo elige el abogado. El programa muestra los dos.
- **Tope** a la actualizada: es de R009 (Res. SSS 3/2021, art. 4, ap. 4).
- Simultaneidad (varias remuneraciones del mismo mes) y autónomos: R009 y R007.
- Reajuste con otros índices (fallos): etapa posterior, ficha propia.

## Enunciado

1. El abogado elige el **mes del índice** (mes de adquisición del derecho) y el **corte de decimales** de cada
   actualizada: sin cortar, truncar a 4 decimales o redondear a 4 decimales (mitad hacia arriba). Ninguno tiene valor
   por defecto mientras R009-9 y R009-10 estén abiertas (ADR 0024, decisión 6).
2. Para cada mes devengado: **coeficiente** = índice del mes del índice ÷ índice del mes devengado, sin redondear.
3. **Actualizada** = remuneración × coeficiente, con el corte elegido.
4. Si el mes del índice no está en la serie de esta versión, el abogado puede cargar **ese índice** (un número) con el
   nombre de la disposición. Si no lo carga, no hay coeficientes: nunca se usa el índice de otro mes.
5. El abogado puede cargar el **coeficiente** de un mes; pisa el de la serie en ese mes.
6. Si el renglón trae el **actualizado del PRPA**, se muestra la diferencia con el calculado. El abogado puede pedir
   que se use el del PRPA en ese mes (si es mayor que cero); esa opción gana sobre un coeficiente cargado en el mismo mes.
7. Cada actualizada dice de dónde salió: serie oficial (con la disposición de cuyo anexo sale la serie, la última
   cargada), índice cargado por el abogado, coeficiente cargado por el abogado o PRPA tal cual. Un índice o un
   coeficiente cargado en cero o negativo, o un índice sin disposición, no se usa y se dice por qué. Un índice cargado para
   un mes que la serie ya tiene no se usa (nunca pisa el oficial). Un mes o año imposible, en un renglón o en el mes
   del índice, no se actualiza y se dice por qué.
8. La serie sabe qué disposición alcanza a una fecha de cese y cuál a una fecha de solicitud, según el art. 1 de cada
   una. No decide cuál de las dos fechas usar.

## Criterios de aceptación

1. Dado un mes del índice y un mes devengado que están en la serie, cuando se busca el coeficiente, entonces es el índice del mes del índice dividido por el índice del mes devengado, sin redondear.
2. Dado un corte de decimales elegido, cuando se calcula la actualizada, entonces es remuneración × coeficiente sin cortar, truncada a 4 decimales o redondeada a 4 decimales (mitad hacia arriba), según lo elegido.
3. Dado un mes del índice que no está en la serie y sin índice cargado por el abogado, cuando se calcula, entonces no hay coeficientes y el motivo dice hasta qué mes llega la serie y con qué disposición.
4. Dado un índice del mes del índice cargado por el abogado, cuando se calcula, entonces se usa ese índice y cada actualizada dice que el índice lo cargó el abogado, con la disposición que indicó.
5. Dado un mes devengado anterior al primer mes de la serie, cuando se calcula, entonces ese mes no tiene coeficiente y el motivo pide el coeficiente o el actualizado del PRPA.
6. Dado un mes devengado posterior al mes del índice, cuando se calcula, entonces ese mes no se actualiza y se informa como error de carga, con el mes.
7. Dado un coeficiente cargado por el abogado para un mes, cuando se calcula, entonces se usa ese coeficiente en ese mes y la actualizada lo dice.
8. Dado un actualizado del PRPA, cuando se calcula, entonces se informa la diferencia calculada − PRPA; y si el abogado pidió usar el del PRPA, la actualizada es la del PRPA tal cual.
9. Dada una serie con un mes faltante, repetido o desordenado, un índice cero o negativo, o una disposición sin fuente oficial, cuando se arma la serie, entonces no se acepta y se dice el problema.
10. Dada una fecha de cese o de solicitud, cuando se busca la disposición, entonces se devuelve la que la alcanza según su art. 1, o ninguna si es anterior a la primera cargada.
11. Cada resultado lleva el código R011.

## Casos de prueba

Casos 1 a 10 con una serie **ficticia** (año 2030, no es un dato oficial): 01 a 03/2030 = 100; 04 a 06/2030 = 110;
07 a 09/2030 = 125. Disposición ficticia "Disp. ficticia 1/2030": ceses desde 30/06/2030, solicitudes desde
01/07/2030, hasta 09/2030. Disposición ficticia "Disp. ficticia 0/2030": ceses desde 31/03/2030, solicitudes desde
01/04/2030, hasta 06/2030.

| # | Entrada | Resultado esperado | Criterio |
|---|---------|--------------------|----------|
| 1 | Mes del índice 07/2030, devengado 01/2030, remuneración 1.000,00, sin cortar | Coeficiente 1,25; actualizada 1.250,00 | 1 |
| 2 | Mes del índice 07/2030, devengado 04/2030, remuneración 999,00, sin cortar | Coeficiente 125 ÷ 110 = 1,13636363…; actualizada 1.135,22727272… | 1, 2 |
| 3 | Caso 2 con truncar a 4 / redondear a 4 | 1.135,2272 / 1.135,2273 | 2 |
| 4 | Mes del índice 10/2030, devengado 01/2030, sin índice cargado | Sin coeficiente: "El índice de 10/2030 todavía no está en esta versión (tiene hasta 09/2030, Disp. ficticia 1/2030)…" | 3 |
| 5 | Caso 4 con índice cargado 140 "Disp. ficticia 2/2030", remuneración 1.000,00 | Coeficiente 1,4; actualizada 1.400,00; origen "índice cargado por el abogado (Disp. ficticia 2/2030)" | 4 |
| 6 | Mes del índice 07/2030, devengado 12/2029 | Sin coeficiente: la serie empieza en 01/2030; pide coeficiente o actualizado del PRPA | 5 |
| 7 | Mes del índice 04/2030, devengado 05/2030 | Error de carga: "05/2030 es posterior al mes del índice (04/2030)" | 6 |
| 8 | Caso 1 con coeficiente del abogado 2 en 01/2030 | Actualizada 2.000,00; origen "coeficiente cargado por el abogado" | 7 |
| 9 | Caso 1 con actualizado del PRPA 1.249,90; después con "usar el del PRPA" | Diferencia +0,10; con la opción, actualizada 1.249,90 y origen "PRPA" | 8 |
| 10 | Serie sin 05/2030; con 02/2030 repetido; con 03/2030 = 0 | No se arma; el problema nombra el mes | 9 |
| 11 | Cese 30/06/2030; solicitud 30/06/2030; solicitud 01/07/2030; cese 01/01/2030 | Disp. ficticia 1/2030; Disp. ficticia 0/2030; Disp. ficticia 1/2030; ninguna | 10 |
| 12 | Cualquier resultado de los casos 1 a 11 | Código R011 | 11 |
| 13 | **CD-001** (caso dorado, anonimizado, `CasoDoradoCd001Tests`): las 120 remuneraciones originales, mes del índice 12/2025 (índice 191.456,015558325, Disp. SSSS 15/2026), truncar a 4 | 117 de las 120 actualizadas iguales a las del PRPA (confirmado con la serie completa el 2026-12-09: 117 de 120; los 3 de 09 a 11/2019 difieren, pregunta R009-11) | 1, 2 |

## Convenciones propuestas (A VALIDAR)

- **Mes del índice:** en CD-001 ANSES usó el índice de dic-2025/ene-2026 (solicitud [dato privado], cese [dato privado]), no el
  de noviembre 2025. El programa lo muestra como indicio, sin elegir (R009-9).
- **Decimales:** en CD-001 el PRPA coincide con truncar a 4 decimales (R009-10). Se muestra como indicio, sin elegir.
- **Una sola serie:** cada disposición repite la serie completa; se guarda la de la última y la tabla de alcances
  (ADR 0024, decisión 2), con la condición de que los meses viejos no cambien entre disposiciones.
