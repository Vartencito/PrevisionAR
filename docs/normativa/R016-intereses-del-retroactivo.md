# R016 — Intereses del retroactivo con la tasa que elija el abogado

- **Estado:** Borrador (ADR 0010), 2026-12-12 — **implementada** en el motor (`Haber/InteresesDelRetroactivo.cs`) con los 7 casos.
- **En pantalla:** dentro del informe "Haber reclamado y diferencias" (`Components/Pages/HaberReclamado.razor`, `Detalle/InteresesDelReajuste.cs`), con la serie embebida (`ValoresOficiales/CargaDeTasasDeInteres.cs`). Diseño: sección 9 de `docs/conocimiento/diseno-diferencias-del-reajuste.md`.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R015 (neto de cada mes del retroactivo).
- **Decisión de arquitectura:** ADR 0024, fila 9 (reajuste: diferencias e intereses).
- **Investigación:** `docs/conocimiento/fuentes-para-reajuste.md` (sección 6 y 6.1) y la serie con su doble control en
  `docs/conocimiento/series-para-reajuste/` (`tasa-pasiva-bcra.csv`).
- **Dudas:** REA-5 (qué tasa y desde cuándo) y REA-18 (meses negativos) en `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

El retroactivo de un reajuste se paga con intereses: cada mes adeudado los gana desde que se debió pagar hasta la fecha
de cierre de la liquidación. Esta regla los calcula mes a mes con una serie de tasa acumulada, y suma capital e
intereses. **Qué tasa usar lo fija la sentencia**: el abogado la elige; el programa no trae ninguna marcada.

## Norma y fuente

| Qué | Fuente |
|-----|--------|
| Intereses de las diferencias "devengadas mes a mes" con la "Tasa Pasiva Promedio que publica el Banco Central" | Ley 27.260, art. 6 (Reparación Histórica) — [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/263691/texto) |
| Criterio judicial: la tasa pasiva promedio del BCRA repara el perjuicio | CSJN, "Spitale" (Fallos 327:3721, 2004), según las cédulas oficiales de "Argento" y "Cahais" (links en `fuentes-para-reajuste.md`, 6.1). **Lo elige el abogado** |
| Serie y forma de uso: porcentaje acumulado diario; interés = [(100 + valor final) ÷ (100 + valor del día anterior al inicio) − 1] | BCRA, Comunicado 14290 (05/08/1991) — [PDF](https://www.bcra.gob.ar/archivos/Pdfs/comytexord/P14290.pdf) — y notas metodológicas `tasmet.pdf` (2026) |

## Vigencia

Desde el 01/04/1991 (base de la serie) hasta el último día publicado que trae el programa (hoy 14/12/2026).

## Excepciones (fuera de esta ficha)

- Otras tasas (activa del Banco Nación, TIM, tasa de la Ley 27.802): el programa no tiene sus series todavía.
- Intereses sobre intereses (capitalización). El aguinaldo (R017), la prescripción (R018) y los pagos a cuenta (R019)
  llegan como líneas del retroactivo armadas por `ArmadoDelRetroactivo` (ADR 0026).
- Intereses sobre la obra social: se calculan sobre el **neto** de R015, como el informe de referencia.

## Enunciado

Para cada mes del retroactivo con neto (R015):

1. **Día anterior al inicio** = el **último día del mes devengado** (los intereses corren desde el día 1 del mes
   siguiente, cuando se debió pagar). Así reproduce el informe de referencia al centavo (A VALIDAR, REA-5).
2. **Tasa del mes** = (100 + valor de la fecha de cierre) ÷ (100 + valor del día del paso 1) − 1, **truncada a 6
   decimales** (4 decimales en %). Así da el informe de referencia (A VALIDAR).
3. **Intereses del mes** = neto × tasa, **redondeados** a centavos (en CD-001 un interés que termina en ,945 queda en ,95; truncado daría ,94. A VALIDAR, P-35).
4. Un mes cuyo día del paso 1 es igual o posterior a la fecha de cierre no gana intereses (todavía no se debía).
5. Un mes con neto negativo o cero no gana intereses (A VALIDAR, REA-18).
6. Si a la serie le falta el día del paso 1 o la fecha de cierre, ese mes no tiene intereses y se dice qué día falta; el
   total de intereses no se calcula (nunca se usa otro día).
7. **Total** = capital (suma de los netos) + suma de los intereses.

## Criterios de aceptación

1. Dados un neto, la serie y la fecha de cierre, cuando se calcula, entonces se informan el día inicial, los dos valores de la serie, la tasa del mes en % y los intereses.
2. Dada la tasa, cuando se calcula, entonces se trunca a 6 decimales y los intereses se redondean a centavos.
3. Dado un mes cuyo último día es igual o posterior al cierre, o con neto negativo o cero, cuando se calcula, entonces no gana intereses y se dice por qué.
4. Dada una serie sin el día que hace falta, cuando se calcula, entonces ese mes queda sin intereses con el motivo y el total de intereses no se calcula.
5. Dados varios meses, cuando se calcula, entonces el total es el capital más la suma de los intereses.
6. Dada una serie con algún valor menor o igual a −100, meses desordenados o repetidos, o ningún mes, cuando se calcula, entonces se rechaza con un mensaje claro.
7. El resultado indica la regla R016, el nombre de la serie elegida y los puntos A VALIDAR.
8. Dadas líneas con concepto (ADR 0026), cuando se calcula, entonces un mes puede repetirse con otro concepto (aguinaldo, pago a cuenta) pero no con el mismo; un pago a cuenta restado desde su mes gana intereses negativos (R019) y uno restado al cierre tiene 0 de intereses con su motivo.

## Casos de prueba

Serie ficticia: 31/01/2030 = 100; 28/02/2030 = 110; 31/03/2030 = 120 (los demás días, sin valor).

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | Neto de 01/2030 = 100.000; cierre 31/03/2030 | Día inicial 31/01/2030; (100 + 120) ÷ (100 + 100) − 1 = **10 %**; intereses **10.000**; total **110.000** | Com. 14290 |
| 2 | Netos de 01/2030 = 100.000 y 02/2030 = 50.000; cierre 31/03/2030 | 01/2030: 10.000. 02/2030: 220 ÷ 210 − 1 = 4,7619047… → **4,7619 %**; 50.000 × 0,047619 = **2.380,95**. Capital 150.000; intereses 12.380,95; total **162.380,95** | Criterios 2 y 5 |
| 3 | Netos de 01/2030 = −10.000 y 03/2030 = 100.000 (último día = cierre); cierre 31/03/2030 | 01/2030: **0**, "neto negativo". 03/2030: **0**, "todavía no se debía". Total = capital = **90.000** | Criterio 3 (A VALIDAR, REA-18) |
| 4 | (a) Neto de 01/2030 = 100.000; cierre 15/03/2030 (sin valor en la serie). (b) Neto de 12/2029 = 100.000; cierre 31/03/2030 (falta el 31/12/2029) | Sin intereses: "no tiene el valor del 15/03/2030" o "del 31/12/2029"; total de intereses sin calcular | Criterio 4 |
| 5 | Neto de 01/2026 = 100.000,05 (ficticio); cierre 31/10/2026; serie oficial | Día inicial 31/01/2026 = 24.057,1468; cierre = 27.671,4021; tasa **14,9614 %**; 100.000,05 × 0,149614 = 14.961,4074… → intereses **14.961,41** (redondeado); total **114.961,46** | Valores oficiales de la serie; con el neto de CD-001 da los intereses del informe "Diferencias" (datos fuera del repositorio, `CasosDoradosTests`) |
| 6 | Serie con un valor −100; meses 02/2030 y 01/2030; sin meses | Se rechaza con un mensaje claro | Criterio 6 |
| 7 | Neto de 02/2028 = 100.000 (bisiesto); serie con 29/02/2028 = 50 y 31/03/2028 = 65; cierre 31/03/2028 | Día inicial **29/02/2028**; 165 ÷ 150 − 1 = **10 %**; intereses **10.000** | Enunciado 1 |
| 8 | (a) 01/2030 con dos líneas: haber del mes 100.000 y aguinaldo 50.000; serie ficticia del caso 1. (b) 01/2030 dos veces como haber del mes | (a) Intereses **10.000** y **5.000**. (b) Se rechaza | Criterio 8 (ADR 0026; pagos a cuenta en R019, casos 1 y 2) |

## Convenciones propuestas (A VALIDAR)

- **Desde cuándo corre** (REA-5): desde el mes siguiente al devengado. La sentencia de ejemplo dice "desde que cada suma
  fue debida"; el informe de referencia usa el último día del mes como día anterior al inicio.
- **Tasa truncada a 6 decimales** (truncar o redondear la tasa dan lo mismo en CD-001) e **intereses redondeados** a centavos: es lo único que reproduce el informe al centavo. El resto del programa trunca como ANSES (P-35); acá no hay un cálculo de ANSES para comparar.
- **Sin intereses sobre meses negativos** (REA-18).
