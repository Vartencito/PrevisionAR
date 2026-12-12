# R010 — Valores mensuales de movilidad (haber mínimo, máximo, PBU y bases imponibles)

- **Estado:** Borrador revisado (ADR 0010) — **implementada** el 2026-12-09: tabla en el motor (`ValoresOficiales/TablaDeValoresMensuales`) y datos en la Web (`ValoresOficiales/valores-mensuales.csv`). La pantalla "Control del detalle" los sugiere con un botón "Usar" (ADR 0023)
- **Validada por:** (pendiente: no tiene interpretación jurídica; son importes copiados de resoluciones oficiales)
- **Issue:** [#33](https://github.com/Vartencito/PrevisionAR/issues/33) · **ADR:** 0023
- **Fecha de consulta de las fuentes:** 2026-12-09. Detalle mes por mes, con link a cada resolución: `docs/conocimiento/valores-oficiales-mensuales.md`

## Para qué sirve

Cada mes ANSES publica una resolución con los importes que cambian por la movilidad. Esta regla guarda esos importes y responde una sola pregunta: **¿qué valor fijó ANSES para tal mes?** No calcula nada ni decide qué mes corresponde a un caso: eso lo dice la regla que use el valor (por ejemplo, R007 usa el haber mínimo de la solicitud; en R009 el mes del tope es una pregunta abierta, R009-2).

## Norma y fuente

| Norma | Qué aporta | Fuente |
|-------|-----------|--------|
| Ley 24.241, art. 32 (según Decreto 274/2024) | Movilidad mensual de las prestaciones según el IPC, desde julio 2024 | [InfoLEG, texto actualizado](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| Ley 24.241, art. 125 | Haber mínimo garantizado, ajustado por la movilidad | Ídem |
| Ley 24.241, art. 9 | Bases imponibles mínima y máxima, ajustadas por la movilidad | Ídem |
| Ley 24.241, art. 20 (según Ley 26.417) | PBU, ajustada por la movilidad | Ídem |
| Resoluciones mensuales de ANSES, de la 320/2024 (07/2024) a la 327/2026 (12/2026) | Cada una fija, para su mes: movilidad, haber mínimo (art. 1°), haber máximo (art. 2°), bases imponibles (art. 3°, desde el período devengado de ese mes) y PBU (art. 4°) | Una por fila en `valores-mensuales.csv`, con su link al Boletín Oficial o a argentina.gob.ar |

## Vigencia

- Desde 07/2024 (primera resolución con movilidad mensual) hasta la última resolución cargada. Los meses anteriores se suman con el mismo formato si un abogado los necesita.
- Se agrega **una fila por mes** cuando ANSES publica la resolución (rutina mensual, ADR 0023, decisión 4). Desde el 12/12/2026 la fila la puede proponer sola el flujo **Valores oficiales** (ADR 0024, PR 8), que la lee del Boletín Oficial y la controla; ver `docs/plan-del-proyecto.md`.

## Modificaciones

| Fecha (B.O.) | Norma | Qué cambió |
|--------------|-------|-----------|
| 25/03/2024 | Decreto 274/2024 | Movilidad mensual por IPC desde julio 2024 |

## Excepciones

- Meses anteriores a 07/2024: no están en la tabla (movilidad trimestral o semestral). No se completan.
- Índices trimestrales de actualización de remuneraciones (Disposiciones SSSS): otra serie, prevista en el ADR 0023, no implementada.
- Tres importes figuran en la norma con alguna rareza y se copian tal cual: base mínima de 02/2025 (Res. 66/2025, error en letras: se toma la cifra en números), base mínima de 05/2025 y base máxima de 11/2025 (sin centavos en la norma).

## Enunciado

1. La tabla tiene **un mes por fila**, en orden, sin meses repetidos ni huecos. Cada fila trae los seis números de la resolución y la cita de la norma con su link.
2. Si se pide un mes que está en la tabla, se devuelven sus valores tal cual, con la norma.
3. Si se pide un mes que **no** está (posterior al último o anterior al primero), **no se usa el valor más cercano**: se informa hasta qué mes llega la tabla, para que el abogado busque una versión nueva o cargue el valor a mano (regla 1: no inventar).
4. Una tabla mal armada no se acepta: se dice qué mes y qué problema tiene.

## Criterios de aceptación

1. Dado un mes que está en la tabla, cuando se busca, entonces se obtienen sus valores con la norma y la fuente, y el resultado indica la regla R010.
2. Dada una fecha, cuando se busca, entonces se usan su año y su mes (el día 1 y el último día del mes dan lo mismo).
3. Dado un mes posterior al último de la tabla, cuando se busca, entonces no hay valores y el motivo dice hasta qué mes llega la tabla y con qué norma.
4. Dado un mes anterior al primero de la tabla, cuando se busca, entonces no hay valores y el motivo dice desde qué mes empieza.
5. Dada una tabla con un mes repetido, un hueco, meses desordenados, una norma o fuente vacía, un importe cero o negativo, o un mínimo mayor que el máximo, entonces se rechaza indicando el mes y el problema.
6. La versión de la tabla dice el último mes y su norma ("hasta 12/2026 (Res. ANSES 327/2026)").
7. En los datos del programa, desde el segundo mes, el haber mínimo, el haber máximo, la PBU y las dos bases de cada mes coinciden, redondeando a centavos y con una tolerancia de $ 1, con los del mes anterior × (1 + movilidad). Es un control de tipeo: si falla, se revisa la fila contra la resolución; nunca se cambia el dato para que pase.

## Casos de prueba

Casos 1 a 4: con los datos reales del programa (fuente: la resolución citada). Casos 5 a 8: tabla ficticia de tres meses, 01/2030 a 03/2030.

| # | Entrada | Resultado esperado | Fuente del caso |
|---|---------|--------------------|-----------------|
| 1 | Mes 11/2026 | Haber mínimo $ 444.158,46; haber máximo $ 2.988.765,82; PBU $ 203.182,22; base imponible máxima $ 4.861.685,38; Res. ANSES 304/2026 | Res. ANSES 304/2026 (ya citada en R005) |
| 2 | Mes 01/2026 | Base imponible máxima $ 3.823.372,95; Res. ANSES 381/2025 | Res. ANSES 381/2025 (ya citada en R009, pregunta R009-6) |
| 3 | Mes 07/2024 (primer mes) | Haber mínimo $ 215.580,82; PBU $ 98.618,39; Res. ANSES 320/2024 | Res. ANSES 320/2024 |
| 4 | Fecha 15/12/2026 | Haber mínimo $ 453.796,70; base imponible máxima $ 4.967.183,95; Res. ANSES 327/2026 | Res. ANSES 327/2026 |
| 5 | Tabla ficticia; mes 04/2030 | Sin valores. Motivo: "Los valores de 04/2030 todavía no están en esta versión del programa (tiene hasta 03/2030, Res. ficticia 3/2030). Busque si hay una actualización o cargue el valor de la resolución de ANSES." | Construido (criterio 3) |
| 6 | Tabla ficticia; mes 12/2029 | Sin valores. Motivo: "Esta versión del programa tiene valores desde 01/2030. Para 12/2029, cargue el valor de la resolución de ANSES de ese mes." | Construido (criterio 4) |
| 7 | Tabla ficticia con 01/2030 y 03/2030 (falta 02/2030) | Rechazada: "Falta el mes 02/2030: la tabla no puede tener huecos." | Construido (criterio 5) |
| 8 | Tabla ficticia | Versión: "hasta 03/2030 (Res. ficticia 3/2030)" | Construido (criterio 6) |

## Dudas

Ninguna jurídica: la regla solo copia importes. Las preguntas sobre **qué mes** usar están en las fichas que usan los valores (R007, R009-2 y R009-6).
