# R021 — Test de incidencia de la PBU reajustada ("Quiroga")

- **Estado:** Borrador, 2026-12-14. Sin código todavía.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R014 (cadena de índices, si la PBU se actualiza con el programa), R005 y R007 (PBU, PC y PAP del
  haber inicial).
- **Investigación:** `docs/conocimiento/investigacion-reajuste/pbu-minimos-movilidad-y-topes.md`, secciones 1 y 6.
- **Dudas:** REA-3, REA-37, REA-53 a REA-58 en `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

La PBU quedó congelada en $ 200 desde 1997 hasta 2008, mientras las remuneraciones con las que se calculan la PC y
la PAP se actualizaban. Muchos jubilados reclaman que se reajuste también la PBU.

La Corte Suprema, en "Quiroga" (2014), no concedió ese reajuste en forma automática. Lo admitió solo si se prueba que
la falta de actualización de la PBU tuvo un efecto confiscatorio sobre el **haber inicial completo**, y dejó esa
prueba para la etapa de ejecución. Los tribunales lo resuelven con una cuenta, el **test de incidencia**: cuánto pesa
lo que se perdió de PBU sobre el haber inicial. Si pasa de un umbral (en general, 15 %), se reajusta la PBU.

**Todo lo que no es una cuenta es criterio judicial y lo elige el abogado:** cómo se actualiza la PBU, qué va en el
denominador, el umbral y si se reconoce toda la PBU reajustada o solo lo que excede el umbral. El programa hace la
cuenta con lo que el abogado elige y cita de dónde sale cada criterio.

## Norma y fuente

| Qué | Fuente | Estado |
|-----|--------|--------|
| PBU como componente del haber; desde 03/2009, monto fijo que sigue la movilidad | Ley 24.241, arts. 17 y 20, según Ley 26.417, art. 4 ([InfoLEG, texto actualizado](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm)) | ✅ |
| PBU de $ 326 desde 03/2009; los suplementos anteriores pasan a integrarla | Ley 26.417, arts. 13 y 14 ([ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_026417_2008_10_01)) | ✅ |
| PBU de $ 200 (2,5 × $ 80) entre 1997 y 2008. El AMPO valía $ 80 desde 04/1997 | Cuenta del art. 20 original; Res. SSS 27/97, citada por la Res. Conj. 29/97 (investigación, §6). Ninguna norma encontrada dice "$ 200" | ✅ el $ 80; ⚠️ el $ 200 |
| La PBU no se reajusta en forma automática; se mide la incidencia sobre el **total del haber inicial** (cons. 10); no fija índice ni porcentaje, pide ver si la quita es confiscatoria y cita "Actis Caporale" (cons. 8); revoca el uso automático de "Badaro" y deja el punto para la liquidación (cons. 11) | CSJN, "Quiroga, Carlos Alberto c/ ANSES s/ reajustes varios", CSJ 68/2010, 11/11/2014. Texto oficial leído (PDF del [repositorio del MPD](https://repositorio.mpd.gov.ar/documentos/Quiroga,%20Carlos%20Alberto%20c.%20ANSES.pdf)); la cita "Fallos 337:1277" no figura en el PDF | ✅ (la cita de Fallos, ⚠️) |
| Misma fórmula que esta ficha: (PBU actualizada − PBU originaria) ÷ (PBU originaria + PC y PAP reajustadas) × 100; si **supera** el 15 %, se paga la PBU reajustada. Toma el 15 % de "Actis Caporale" por analogía; actualiza con Badaro hasta la adquisición más la Ley 26.198 y los Dtos. 1346/07 y 279/08 | JFSS N.º 6, "Guerrero", expte. 52823/2015, 16/09/2026, publicado por el CIJ (investigación, §6) | ✅ (primera instancia) |
| Fórmula: merma de la PBU × 100 ÷ haber inicial reajustado según sentencia; umbral 15 %. También "Battipede" (CFSS Sala II, 26/10/2022), citado por "Guerrero" | CFSS, Sala III, "Marinati, Nilda Ana c/ ANSeS s/ reajustes varios", 14/07/2022 (investigación, §1.1 y §1.2) | ⚠️ |
| El mismo test, con el mismo ejemplo y la misma fórmula ("mecanismo Marinatti") | Curso "Reajustes a fondo", clase 4 (Dr. M. E. Nuñez, 2026): material de terceros, no se sube al repo | ⚠️ (fuente secundaria) |
| Cinco fallos de 2025-2026 sobre índice, umbral y beneficios posteriores a 2009, leídos en reseñas | Investigación, §6.2 bis | ⚠️ (REA-53, REA-54 y REA-56) |
| Cómo actualiza la PBU cada tribunal (Badaro 2002-2006 y aumentos, o ISBIC hasta 02/2009 y movilidad), dónde mide la incidencia (sentencia o ejecución), umbral (> 15 % o ≥ 15 %) y si reconoce solo el exceso | Mapa de criterios del mismo curso, con fallos de cada cámara; no verificado fallo por fallo | ⚠️ (REA-53 a REA-57) |

## Vigencia

- Se aplica a beneficios con PBU de la Ley 24.241 (desde 07/1994) cuya PBU de caja quedó **sin actualizar**: en la
  práctica, fechas de adquisición hasta 02/2009. Desde 03/2009 la PBU sigue la movilidad (Ley 26.417).
- **A VALIDAR (REA-54):** si el test tiene sentido para adquisiciones posteriores a 02/2009. El curso cita un juzgado
  (San Martín, Sala II) que lo admite "también para beneficios post 2009".

## Excepciones (fuera de esta ficha)

- **Qué índice usar** para actualizar la PBU: lo elige el abogado y se arma con la cadena de índices de R014. Esta
  ficha recibe la PBU actualizada (calculada con R014 o escrita a mano).
- Series. **Camino ISBIC:** ya están `isbic.csv` y `movilidad-2009-2024.csv`. **Camino Badaro:** falta el índice de
  salarios del INDEC, nivel general, de 10/2001 a 12/2006 (fuente oficial ubicada: `serie_is_2012.xls`, sin
  transcribir) y una serie con los cuatro aumentos legales de 2007-2008 (Ley 26.198, art. 45, 13 % en 01/2007;
  Dto. 1346/07, 12,5 % en 09/2007; Dto. 279/08, 7,5 % en 03/2008 y 7,5 % en 07/2008). Ver la investigación, §6.
- Otro método que compara el peso de la PBU en el haber antes y después ("Vargas", CFSS Sala II, 2022, fuente
  secundaria): no entra en esta ficha (REA-55).
- Topes y confiscatoriedad del haber máximo (REA-4), el piso del 82 % (R020) y la movilidad posterior (R013).

## Enunciado

Datos: la **PBU de caja** (la que liquidó ANSES al alta), la **PBU actualizada** a la misma fecha, la **PC** y la
**PAP** del haber inicial, y los criterios que elige el abogado.

1. **PBU actualizada.** O la escribe el abogado, o se calcula como valor de partida × coeficiente de la cadena de R014
   desde el mes de partida hasta el mes de adquisición (por ejemplo, $ 200 de 04/1997).
2. **Merma** = PBU actualizada − PBU de caja.
3. **Denominador** = PBU de caja + PC + PAP. La PC y la PAP son las que el abogado elige: **reajustadas según la
   sentencia** (criterio de "Marinati") o **las de caja** (criterio que el curso atribuye a "Quintana", CFSS Sala III).
   Variante: **con la PBU actualizada** en lugar de la de caja (A VALIDAR, REA-55).
4. **Incidencia** = merma × 100 ÷ denominador. Se muestra con 2 decimales; la comparación usa el valor sin redondear.
5. **Supera el umbral** si la incidencia es **mayor** que el umbral (por defecto, el que elija el abogado; el más
   citado es 15 %). Variante: **mayor o igual** (A VALIDAR, REA-56).
6. **PBU que se reconoce:**
   - si no supera el umbral, la PBU de caja;
   - si lo supera, la PBU actualizada;
   - variante "**solo el exceso**" (criterio que el curso atribuye a la Cámara de Salta): PBU de caja + (merma −
     umbral × denominador ÷ 100), truncada a centavos (A VALIDAR, REA-57).
7. El resultado dice la cuenta completa, qué criterio eligió el abogado y la fuente de cada uno, y lleva la regla R021.

**Validación:** PBU de caja, PC o PAP negativas, PBU actualizada en cero o negativa, umbral negativo o mayor que 100,
o denominador en cero → error con mensaje claro. Si la PBU actualizada es **menor** que la de caja, la merma es
negativa: no supera el umbral y se avisa que la actualización no mejora la PBU.

## Convenciones (A VALIDAR)

| Punto | Propuesta | Respaldo |
|-------|-----------|----------|
| Denominador | PBU de caja + PC + PAP reajustadas ("haber inicial reajustado según sentencia") | "Guerrero" (JFSS 6, 2026, texto oficial), "Marinati" (H.I.R.S.) y el ejemplo del curso. Variantes como opción (REA-55) |
| PBU de caja | La que liquidó ANSES (en general $ 200), sin sumar los suplementos 2004-2008 | La Ley 26.417, art. 14, metió los suplementos en la PBU desde 03/2009, pero no dice nada del reajuste judicial (REA-58) |
| Umbral | "Mayor que" el umbral | "Guerrero" y "Marinati" dicen que tiene que superar el 15 %; el curso atribuye "≥ 15 %" a "Quintana" (REA-56) |
| Qué se reconoce si supera | Toda la PBU actualizada | "Quiroga" habilita el reajuste; "solo el exceso" queda como opción (REA-57) |
| Decimales | Incidencia sin redondear para comparar; se muestra con 2 decimales. PBU reconocida truncada a centavos | Igual que el resto del motor (R007, P-35) |
| Precarga | Ninguna: el test arranca vacío. El botón "Empezar el reajuste" podrá precargar los criterios del informe de referencia, a la vista y marcados como precargados (ADR 0025) | Regla del proyecto: el criterio judicial lo elige el abogado |

## Criterios de aceptación

1. **No supera.** Dada una incidencia menor que el umbral, cuando se hace el test, entonces la PBU que se reconoce es
   la de caja y se informa la incidencia.
2. **Supera.** Dada una incidencia mayor que el umbral, cuando se hace el test, entonces la PBU que se reconoce es la
   actualizada.
3. **Igual al umbral.** Dada una incidencia exactamente igual al umbral, cuando el criterio es "mayor que", entonces no
   supera; cuando es "mayor o igual", entonces supera.
4. **Denominador con PBU actualizada.** Dado el criterio "con la PBU actualizada en el denominador", cuando se hace el
   test, entonces el denominador usa la PBU actualizada en lugar de la de caja.
5. **Solo el exceso.** Dado el criterio "solo el exceso" y una incidencia que supera el umbral, entonces la PBU
   reconocida es la de caja más lo que la merma excede el umbral, truncado a centavos.
6. **PBU actualizada desde la cadena.** Dado un valor de partida, un mes de partida y una cadena de R014, entonces la
   PBU actualizada es el valor de partida × el coeficiente de la cadena hasta el mes de adquisición, y se dice con qué
   series.
7. **Actualización que no mejora.** Dada una PBU actualizada menor que la de caja, entonces no supera y se avisa.
8. **Datos inválidos.** Importes negativos, PBU actualizada en cero, umbral fuera de 0 a 100 o denominador en cero →
   error con mensaje claro.
9. **Trazabilidad.** El resultado indica la regla R021, la cuenta paso a paso y la fuente de cada criterio elegido.

## Casos de prueba

Los casos 1 y 2 usan los números publicados de un fallo y de un ejemplo de curso (no son datos de un cliente). Los
demás son construidos. Cuentas rehechas a mano en decimal el 14/12/2026.

| # | Datos de entrada | Resultado esperado | Fuente del caso |
|---|------------------|--------------------|-----------------|
| 1 | PBU de caja 200; PBU actualizada 241,15; PC 795,41; PAP 13,02; umbral 15 %, "mayor que" | Merma 41,15. Denominador 1.008,43. Incidencia 4,0806… → **4,08 %**. No supera: PBU **200,00** | "Marinati" (CFSS Sala III, 2022), según fuentes secundarias; mismo ejemplo en el curso (criterio 1) |
| 2 | PBU de caja 200; PBU actualizada 500; PC 1.200; PAP 600; umbral 15 % | Merma 300. Denominador 2.000. Incidencia **15,00 %**. Con "mayor que": **no supera**, PBU 200,00. Con "mayor o igual": **supera**, PBU 500,00 | Construido (criterio 3) |
| 3 | PBU de caja 200; PBU actualizada 600; PC 1.000; PAP 300; umbral 15 % | Merma 400. Denominador 1.500. Incidencia 26,666… → **26,67 %**. Supera: PBU **600,00** | Construido (criterio 2) |
| 4 | Igual que el 3, con la PBU actualizada en el denominador | Denominador 600 + 1.000 + 300 = 1.900. Incidencia 21,052… → **21,05 %**. Supera: PBU **600,00** | Construido (criterio 4) |
| 5 | Igual que el 3, con "solo el exceso" | Umbral en pesos: 15 % × 1.500 = 225. Exceso: 400 − 225 = 175. PBU **375,00** | Construido (criterio 5) |
| 6 | Valor de partida 200 en 04/1997; cadena de un tramo con una serie ficticia que vale 100 en 04/1997 y 250 en el mes de adquisición | Coeficiente 2,5. PBU actualizada **500,00** | Construido (criterio 6) |
| 7 | PBU de caja 200; PBU actualizada 180; PC 1.000; PAP 300 | Merma −20. Incidencia −1,33 %. No supera, con aviso. PBU **200,00** | Construido (criterio 7) |
| 8 | PBU de caja 200; PBU actualizada 0 | **Error:** la PBU actualizada tiene que ser mayor que cero | Construido (criterio 8) |
| 9 | Umbral 120 % | **Error:** el umbral va de 0 a 100 | Construido (criterio 8) |

## Preguntas abiertas

En `docs/conocimiento/preguntas-previsionalista.md`, sección Reajuste: REA-3 ("Marinati"), REA-53 (índice y punto de
partida que usa su juzgado), REA-54 (beneficios posteriores a 02/2009), REA-55 (qué va en el denominador y qué método usa), REA-56
("mayor que" o "mayor o igual"), REA-57 (toda la PBU o solo el exceso) y REA-58 (PBU de caja con o sin los
suplementos). Las dudas sobre los índices (Badaro o ISBIC, aumentos 2007-2008, plenario de la CFSS) están en REA-37.
