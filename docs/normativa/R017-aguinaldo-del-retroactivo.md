# R017 — Aguinaldo (prestación anual complementaria) del haber percibido, del reclamado y de la diferencia

- **Estado:** Borrador (ADR 0010), 2026-12-12 — **implementada** en el motor (`src/PrevisionAR.Motor/Haber/AguinaldoDelRetroactivo.cs`; se combina en `ArmadoDelRetroactivo.cs`, ADR 0026) con los 8 casos.
- **En pantalla:** dentro del informe "Haber reclamado y diferencias" (`Components/Pages/HaberReclamado.razor`).
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R015 (percibido y reclamado elegido de cada mes).
- **Decisión de arquitectura:** ADR 0026 (retroactivo completo).
- **Investigación:** `docs/conocimiento/investigacion-reajuste/retroactivo-aguinaldo-y-descuentos.md`, sección 1.
- **Dudas:** REA-11 y REA-19 a REA-22 en `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

Si el haber que correspondía era mayor, el aguinaldo que correspondía también lo era. Esta regla calcula, por semestre,
el aguinaldo del haber percibido, el del reclamado y su diferencia, que se suma al retroactivo y gana intereses (R016).

## Norma y fuente

| Qué | Fuente |
|-----|--------|
| Prestación anual complementaria: dos cuotas del 50 %, en junio y diciembre, sobre las prestaciones del art. 17 (PBU, PC, PAP) | Ley 24.241, art. 31 — [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| Proporcional en el semestre del alta: "en proporción al tiempo en que se devengaron los haberes" | Ley 24.241, art. 31, segundo párrafo |
| La PAP sigue a la PC a los efectos de la prestación anual complementaria | Ley 24.241, art. 30, inc. d) |
| El aporte al INSSJP alcanza al haber complementario | Ley 19.032, art. 8, inc. a) — [ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_019032_1971_05_13) |

Que el aguinaldo se reclame **sobre la diferencia** del retroactivo no lo dice una norma expresa: se deduce del art. 31.
El informe de referencia de CD-001 incluye un "SAC proporcional" en las diferencias (A VALIDAR, REA-21).

## Vigencia

Los semestres cuyo mes de pago (junio o diciembre) está en el cuadro de diferencias (R015).

## Excepciones (fuera de esta ficha)

- Semestres sin su mes de pago en el cuadro (por ejemplo, el cierre es en octubre): ese aguinaldo todavía no se debía.
- Bonos por decreto: no entran en la base (art. 7 de cada decreto).
- Escala 3 % / 6 % de la obra social: se usa el mismo porcentaje parejo de R015 (REA-10 y REA-22).

## Enunciado

Por cada semestre (enero a junio, julio a diciembre) cuyo mes de pago está en el cuadro:

1. **Base** de cada haber (percibido y reclamado elegido de R015), según elija el abogado:
   - *Haber del mes de pago:* el de junio o de diciembre.
   - *Mayor haber del semestre:* el mayor de los meses del semestre que están en el cuadro.
2. **Fracción del semestre:** 1, salvo que la fecha de solicitud caiga dentro del semestre. Entonces, según elija el
   abogado:
   - *Meses de 30 días:* (31 − día de la solicitud, entre 0 y 30, como R015) + 30 × meses que siguen hasta el fin del
     semestre, dividido 180. Solicitud del 20/01 → (11 + 150) ÷ 180.
   - *Días corridos:* días desde la solicitud hasta el fin del semestre, inclusive, dividido los días del semestre.
     Solicitud del 20/01 (de un año no bisiesto) → 162 ÷ 181.
3. **Aguinaldo** = base × 50 % × fracción, para el percibido y para el reclamado.
4. **Diferencia** = aguinaldo reclamado − aguinaldo percibido.
5. **Obra social** (si el abogado escribió un porcentaje en R015): porcentaje × diferencia, solo si es positiva.
6. **Neto** = diferencia − obra social. Se devenga el último día de junio o de diciembre (para R016).

Cada importe se trunca a centavos, como R015 (A VALIDAR, P-35). La fracción no se redondea.

## Criterios de aceptación

1. Dado un cuadro con junio o diciembre, cuando se calcula, entonces hay un aguinaldo por cada semestre con su mes de pago en el cuadro, y ninguno para los demás.
2. Dada la base "haber del mes de pago", cuando se calcula, entonces se usa el haber de junio o diciembre; con "mayor haber del semestre", el mayor de los meses del semestre en el cuadro.
3. Dada una solicitud dentro del semestre, cuando se calcula, entonces se aplica la fracción con el método elegido (meses de 30 días o días corridos); si la solicitud es anterior al semestre, la fracción es 1.
4. Dado un porcentaje de obra social, cuando se calcula, entonces se descuenta solo de las diferencias positivas.
5. Dados importes con más de dos decimales, cuando se calcula, entonces cada importe se trunca a centavos.
6. Dado un cuadro vacío, meses desordenados o repetidos, un haber negativo o un porcentaje fuera de 0 a 100 %, cuando se calcula, entonces se rechaza con un mensaje claro.
7. Cada resultado indica la regla R017, la base, el método del proporcional y los puntos A VALIDAR.

## Casos de prueba

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | Meses 01 a 06/2030, percibido 1.000.000 y reclamado 1.200.000 todos. Solicitud 01/12/2029. Base "mes de pago" | Un aguinaldo, 06/2030: percibido **500.000**, reclamado **600.000**, diferencia **100.000** | Enunciado 1 a 4 |
| 2 | Meses 01 a 05/2030 (sin junio) | Ningún aguinaldo | Criterio 1 |
| 3 | Meses 01 a 06/2030; reclamado 1.300.000 en 03/2030 y 1.200.000 los demás; percibido 1.000.000. (a) Base "mes de pago". (b) "Mayor del semestre" | (a) Reclamado 600.000, diferencia **100.000**. (b) Reclamado **650.000**, diferencia **150.000** | Criterio 2 (A VALIDAR, REA-19) |
| 4 | Como el caso 1, solicitud 05/01/2030. (a) Meses de 30 días. (b) Días corridos | (a) Fracción 176/180: percibido 488.888,88, reclamado 586.666,66, diferencia **97.777,78**. (b) 177/181: percibido 488.950,27, reclamado 586.740,33, diferencia **97.790,06** | Criterio 3 (A VALIDAR, REA-20) |
| 5 | Como el caso 1, obra social 6 %. Otro semestre con reclamado menor que el percibido (diferencia −50.000) | Obra social **6.000**, neto **94.000**; el negativo queda en −50.000 sin obra social | Criterio 4 |
| 6 | Base 1.000.000,01 y fracción 176/180 | 1.000.000,01 × 0,5 × 176 ÷ 180 = 488.888,893… → **488.888,89** | Criterio 5 (A VALIDAR, P-35) |
| 7 | 01 a 10/2026 (ficticio, con la estructura de CD-001): en 06/2026 el reclamado elegido es igual al percibido (tope del 15 % desde el segundo mes, R015 caso 11). Solicitud 20/01/2026, meses de 30 días | Un aguinaldo (06/2026) de **161/180** con diferencia **0**: el capital no cambia | Como el informe "Diferencias" de CD-001 ("SAC proporcional") |
| 8 | Lista vacía; 02/2030 antes que 01/2030; 01/2030 dos veces; percibido −1; obra social 150 % | Se rechaza con un mensaje claro | Criterio 6 |

## Convenciones propuestas (A VALIDAR)

- **Base:** el art. 31 dice "50 % … en los meses de junio y diciembre"; no dice "el mayor del semestre", como la Ley
  23.041 para trabajadores. Las dos opciones quedan a elección (REA-19).
- **Proporcional:** meses de 30 días, como el primer mes de R015, o días corridos (REA-20).
- **Aguinaldo sobre la diferencia:** calculado como aguinaldo reclamado − aguinaldo percibido (REA-21). Si la sentencia
  libera el haber máximo, el reclamado del mes ya lo trae liberado (R015).
- **Obra social:** el mismo porcentaje parejo de R015 (REA-22).
- **Precarga** (ADR 0025 y 0026): con "Empezar el reajuste" (ADR 0027) el aguinaldo queda **apagado**. En CD-001 la diferencia de junio es
  0 (va con el tope), así que el informe de referencia no muestra qué base ni qué proporcional usa (REA-19 y REA-20).
  Si el abogado lo prende, arranca con "mes de pago" y "meses de 30 días"; en CD-001 da 0 y no cambia el capital.
