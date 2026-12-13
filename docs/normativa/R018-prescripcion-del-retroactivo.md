# R018 — Prescripción de las diferencias: dos años antes del reclamo

- **Estado:** Borrador (ADR 0010), 2026-12-12 — **implementada** en el motor (`src/PrevisionAR.Motor/Haber/PrescripcionDelRetroactivo.cs`; se combina en `ArmadoDelRetroactivo.cs`, ADR 0026) con los 6 casos.
- **En pantalla:** dentro del informe "Haber reclamado y diferencias" (`Components/Pages/HaberReclamado.razor`).
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R015 (meses del retroactivo) y R017 (aguinaldo).
- **Decisión de arquitectura:** ADR 0026 (retroactivo completo).
- **Investigación:** `docs/conocimiento/investigacion-reajuste/retroactivo-aguinaldo-y-descuentos.md`, sección 4.
- **Dudas:** REA-25 en `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

Los haberes devengados después de la solicitud prescriben a los dos años. Si el reclamo de reajuste se hizo mucho
después del alta, los meses más viejos ya no se cobran. Esta regla deja afuera esos meses, si el abogado lo pide.

## Norma y fuente

| Qué | Fuente |
|-----|--------|
| Prescribe a los dos años la obligación de pagar haberes devengados después de la solicitud | Ley 18.037 (t.o. 1976), art. 82, vigente por el art. 168 de la Ley 24.241 — [ARCA](https://biblioteca.afip.gob.ar/dcp/TOR_C_018037_1976_11_16) |
| Las prestaciones del art. 17 prescriben según ese art. 82 | Ley 24.241, art. 14, inc. e) — [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| El reclamo administrativo interrumpe la prescripción (desde 07/2024) | Ley 19.549, art. 1 bis, inc. i), texto de la Ley 27.742 — [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/20000-24999/22363/texact.htm) |

Contar los dos años **hacia atrás desde el reclamo administrativo** es práctica judicial (fuente secundaria, REA-25).
Si se aplica o no lo decide el abogado: la prescripción la tiene que oponer ANSES.

## Vigencia

Todos los meses del cuadro de diferencias (R015) y los aguinaldos (R017).

## Excepciones (fuera de esta ficha)

- Haberes devengados **antes** de la solicitud (prescriben al año): el cuadro de diferencias empieza en la solicitud.
- Suspensión o interrupción por otras causas (por ejemplo, el juicio): la fecha la carga el abogado.

## Enunciado

Con la **fecha del reclamo** que escribe el abogado:

1. **Límite** = fecha del reclamo menos dos años (mismo día y mes; si es 29/02 y el año no es bisiesto, 28/02).
2. Cada **mes** del cuadro:
   - termina antes del límite → fracción **0** (prescripto);
   - empieza el día del límite o después → fracción **1**;
   - contiene el límite (mes de corte) → según elija el abogado: *completo* (fracción 1) o *proporcional* (31 − día del
     límite, entre 0 y 30, dividido 30, como el primer mes de R015).
3. **Neto que se cobra** del mes: R015 aplica la fracción a la diferencia (el menor entre los días del proporcional
   de la solicitud y los del mes de corte), trunca a centavos una sola vez y después descuenta la obra social (R015,
   criterio 10; ADR 0026). Con límite el día 31 y mes de corte proporcional, ese mes da 0 días pero no se marca
   "prescripto": solo se marcan los meses que terminan antes del límite.
4. Cada **aguinaldo** (R017) se devenga el último día de junio o diciembre: prescripto entero si ese día es anterior al
   límite; si no, entero.
5. **Prescripto** = suma de lo que quedó afuera (netos menos netos que se cobran).

## Criterios de aceptación

1. Dada una fecha del reclamo, cuando se calcula, entonces el límite es dos años antes y los meses que terminan antes del límite quedan en 0.
2. Dado el mes de corte, cuando el abogado elige "completo", entonces va entero; con "proporcional", por (31 − día del límite) ÷ 30.
3. Dado un aguinaldo, cuando su último día de junio o diciembre es anterior al límite, entonces queda prescripto entero; si no, entero.
4. Dado un límite anterior al primer mes, cuando se calcula, entonces no cambia nada y se informa que no hay meses prescriptos.
5. Dada una fecha del reclamo fuera del rango admitido, cuando se calcula, entonces se rechaza con un mensaje claro.
6. Cada resultado indica la regla R018, el límite, el método del mes de corte y lo prescripto.

## Casos de prueba

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | Reclamo 15/03/2030. Meses 01/2028, 02/2028 y 04/2028 con neto 100.000 cada uno | Límite 15/03/2028: 01 y 02/2028 en **0**; 04/2028 entero; prescripto **200.000** | Enunciado 1 y 2 |
| 2 | Reclamo 15/03/2030, mes 03/2028 con neto 300.000. (a) Completo. (b) Proporcional | (a) **300.000**. (b) 31 − 15 = 16 días: 300.000 × 16/30 = **160.000**; prescripto 140.000 | Criterio 2 (A VALIDAR, REA-25) |
| 3 | Reclamo 15/08/2030: aguinaldo de 06/2028 (devengado 30/06/2028) y de 12/2028 | 06/2028 prescripto entero; 12/2028 entero | Criterio 3 |
| 4 | Reclamo 01/02/2028; meses desde 01/2026 | Límite 01/02/2026: el mes de corte es 02/2026 y empieza el día del límite → entero; 01/2026 en 0 | Borde del criterio 1 |
| 5 | Reclamo 29/02/2028 | Límite **28/02/2026** | Enunciado 1 |
| 6 | (a) Reclamo 10/10/2026 y meses desde 01/2026. (b) Reclamo del 01/01/1901 (límite antes de 1900) | (a) Límite 10/10/2024: nada prescripto. (b) Se rechaza | Criterios 4 y 5 |

## Convenciones propuestas (A VALIDAR)

- Dos años **hacia atrás desde el reclamo administrativo** (REA-25; práctica judicial, fuente secundaria).
- Mes de corte completo o proporcional con mes de 30 días (REA-25).
- Aguinaldo prescripto según su día de devengamiento.
- Apagada por defecto: sin fecha del reclamo, no se aplica. No se precarga (el informe de referencia no la usa).
