# R019 — Pagos a cuenta del retroactivo

- **Estado:** Borrador (ADR 0010), 2026-12-12 — **implementada** en el motor (`src/PrevisionAR.Motor/Haber/PagosACuenta.cs`; se combina en `ArmadoDelRetroactivo.cs`, ADR 0026) con los 5 casos.
- **En pantalla:** dentro del informe "Haber reclamado y diferencias" (`Components/Pages/HaberReclamado.razor`).
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R015 (capital) y R016 (intereses).
- **Decisión de arquitectura:** ADR 0026 (retroactivo completo).
- **Investigación:** `docs/conocimiento/investigacion-reajuste/retroactivo-aguinaldo-y-descuentos.md`, sección 2.
- **Dudas:** REA-23 en `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

A veces ANSES ya pagó parte de lo reclamado (un reajuste administrativo, un primer pago de la sentencia, un acuerdo de
Reparación Histórica). Esa suma se resta del retroactivo. Esta regla la resta como elija el abogado.

## Norma y fuente

| Qué | Fuente |
|-----|--------|
| En los acuerdos de Reparación Histórica se descuenta lo cobrado por los Decretos 1199/2004 y 764/2006 | Ley 27.260, art. 5 — [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/263691/texto) |

**No se encontró una norma general** sobre cómo se imputan los pagos a cuenta en una liquidación de sentencia: el
programa no supone ninguna forma. El abogado carga cada pago y elige cómo se resta (REA-23). El informe de referencia
trae una sección de "pagos a cuenta ingresados" (en CD-001, ninguno).

## Vigencia

Cualquier mes que el programa admita.

## Excepciones (fuera de esta ficha)

- Imputar primero a intereses y después a capital (art. 903 del CCCN o similares): no se ofrece hasta REA-23.
- Bonos por decreto: no son pagos a cuenta (art. 7 de cada decreto).

## Enunciado

Por cada pago que carga el abogado (mes del pago, importe mayor que cero y concepto):

1. *Restar con intereses desde el mes del pago:* entra al retroactivo como una línea negativa de ese mes y R016 le
   calcula intereses negativos con la misma fórmula (desde el último día del mes del pago hasta el cierre).
2. *Restar al cierre, sin intereses:* se resta del total (capital más intereses) al final.

**Total de pagos a cuenta** = suma de los importes. Cada línea indica el concepto.

## Criterios de aceptación

1. Dado un pago con "restar con intereses", cuando se arma el retroactivo, entonces aparece como una línea negativa de su mes que gana intereses negativos.
2. Dado un pago con "restar al cierre", cuando se calcula, entonces se resta del total y no lleva intereses.
3. Dados varios pagos, cuando se calcula, entonces el total de pagos es la suma de los importes.
4. Dado un importe cero o negativo, un concepto vacío o un mes fuera del rango admitido, cuando se calcula, entonces se rechaza con un mensaje claro.
5. Cada resultado indica la regla R019 y la imputación elegida.

## Casos de prueba

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | Un pago de 50.000 en 03/2030, "restar con intereses"; serie con valor 10 el 31/03/2030 y 21 al cierre | Línea de 03/2030 con neto **−50.000** e intereses −50.000 × (121 ÷ 110 − 1) = **−5.000** | Criterio 1 |
| 2 | El mismo pago, "restar al cierre" | Se restan **50.000** del total, sin intereses | Criterio 2 |
| 3 | Pagos de 10.000 y 25.000,50 | Total de pagos **35.000,50** | Criterio 3 |
| 4 | Importe 0; importe −1; concepto vacío; año 0 | Se rechaza con un mensaje claro | Criterio 4 |
| 5 | Sin pagos | No cambia nada; total de pagos **0** | Enunciado |

## Convenciones propuestas (A VALIDAR)

- Las dos formas de restar quedan a elección; no se ofrece imputar primero a intereses (REA-23).
- Sin pagos cargados no se resta nada. No se precarga (en CD-001 no hubo pagos).
