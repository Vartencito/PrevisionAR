# R014 — Reajuste: remuneraciones actualizadas con una cadena de índices elegida por el abogado

- **Estado:** Borrador (ADR 0010), implementada en el motor (`Haber/ReajusteConCadenaDeIndices.cs`) el 2026-12-12, con
  los 12 casos. Convenciones A VALIDAR (REA-13), aunque el caso 12 las respalda. El 2026-12-20 se sumaron los meses
  simultáneos con autónomo (criterios 9 y 10, casos 13 a 15; R022): los usa el promedio reajustado (R009) y el haber
  reclamado (`Detalle/DiferenciasDelReajuste.cs`). A VALIDAR: REA-59.
- **En pantalla:** sección "Reajuste" de Control del detalle (`Components/Pages/Reajuste.razor`), con las series
  embebidas desde `docs/conocimiento/series-para-reajuste/`. Con CD-001 (datos fuera del repositorio) y la cadena del
  informe da el promedio sin tope del informe salvo unos centavos, con corte "sin cortar" e ISBIC no calificado (la diferencia sale del centavo del RIPTE 12/2019, caso 12).
  Si en el promedio se cargaron aportes autónomos, muestra el promedio de autónomos reajustado contra el de la sección
  del promedio y, mes a mes, la renta computada, con la marca "(recorte)" en los meses recortados.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R009 (promedio de las 120, que recibe las actualizadas de esta regla), R022 (recorte de los meses
  simultáneos con autónomo), R007 (PC y PAP), R012 y R013 (haber al pago y movilidad del haber reajustado).
- **Decisión de arquitectura:** ADR 0024, fila 9.
- **Investigación:** `docs/conocimiento/informes-de-referencia-reajuste.md` (informe "Haber Reajustado"),
  `docs/conocimiento/fuentes-para-reajuste.md` y las series en `docs/conocimiento/series-para-reajuste/`.
- **Dudas:** REA-1, REA-2, REA-6, REA-8, REA-13 y REA-59 en `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

En un juicio de reajuste, el abogado no actualiza las remuneraciones con el índice oficial (R011) sino con otro que
eligió según la jurisprudencia que invoca (por ejemplo: ISBIC hasta 02/2009, movilidad de ANSES hasta 12/2019 y RIPTE
después). Esta regla **no elige** ningún índice ni tramo: aplica la cadena que arma el abogado y muestra el coeficiente
de cada mes, para comparar el promedio reajustado con el de ANSES.

## Norma y fuente

| Qué | Fuente |
|-----|--------|
| Actualización de remuneraciones para el haber inicial | Ley 24.241, art. 24 inc. a) (texto Ley 26.417, art. 12) — [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| Qué índice corresponde a cada tramo | **Criterio judicial** (fallos citados en `fuentes-para-reajuste.md`, sección 8): lo elige el abogado, el programa no lo decide |
| Meses simultáneos con autónomo | Decreto 679/95, reglamentación del art. 24, ap. 5 c): el excedente sobre el máximo se descuenta en proporción de la remuneración y la renta (ficha R022) |
| Series | RIPTE e ISBIC: PDF oficiales (`series-para-reajuste/README.md`). Movilidad: normas de cada aumento 03/2009-06/2024 (`series-para-reajuste/movilidad-2009-2024.csv`, con doble control) y R010 desde 07/2024 |

## Vigencia

- Sirve para cualquier mes devengado que cubran las series de la cadena: ISBIC desde 01/1988 hasta 09/2016, RIPTE desde
  07/1994 y la movilidad desde 03/2009 (base 100 en 02/2009) hasta 02/2020, porque 03/2020 no tiene porcentaje (REA-14). Fuera de eso, el mes queda sin
  coeficiente (criterio 5).

## Excepciones (fuera de esta ficha)

- **Tope** a la remuneración actualizada: es del promedio (R009). El abogado elige si se aplica; esta ficha solo lo
  traslada, también al recorte de los meses simultáneos (enunciado 8).
- **Reajuste de las rentas de autónomo** (Makler, haberes mínimos): criterio judicial, issue #158. Acá la renta queda
  como la actualizó ANSES en el PRPA.
- PBU reajustada (criterio que el informe llama "Marinati", REA-3) y el 15 % de confiscatoriedad (REA-4).
- Diferencias, intereses y aguinaldo (otras fichas).

## Enunciado

1. El abogado arma la **cadena**: una lista de tramos en orden, cada uno con una **serie** y el **último mes** del tramo
   (estrictamente creciente de un tramo al siguiente). El último tramo termina en el **mes de adquisición** (el mismo
   que elige en R011).
2. Un mes devengado *m* pertenece al tramo *j* si `fin_{j−1} < m ≤ fin_j` (para el primero, si `m ≤ fin_1`).
3. **Coeficiente** de *m* en el tramo *j*:
   `serie_j(fin_j) ÷ serie_j(m)` × el producto, para cada tramo siguiente *i*, de `serie_i(fin_i) ÷ serie_i(fin_{i−1})`.
   Cada tramo lleva el importe hasta su final y el siguiente arranca en el último mes del anterior (A VALIDAR, REA-13).
4. Una serie de **porcentajes** (la movilidad) se convierte primero en índice acumulado: vale 100 el **mes anterior**
   al primer porcentaje, y cada mes multiplica el anterior por (1 + porcentaje). Un porcentaje se carga como fracción
   (10 % = 0,10) y un mes sin aumento se carga como 0; un mes ausente es un faltante (enunciado 6). Así, el índice de
   un mes ya incluye el aumento de ese mes, y la remuneración de ese mes no lo recibe (A VALIDAR, REA-13).
5. **Actualizada** = remuneración × coeficiente, con el corte de decimales que eligió el abogado (como R011). El
   coeficiente no se redondea.
6. Si a una serie le falta un mes que la cuenta necesita (el mes *m*, o el final o el comienzo de un tramo), ese mes no
   tiene coeficiente y se dice qué serie y qué mes faltan. Si falta el final de un tramo, quedan sin coeficiente todos
   los meses de ese tramo y de los anteriores. Nunca se usa otro mes ni otra serie.
7. Cada actualizada dice qué tramos y qué series la produjeron.
8. **Meses simultáneos con autónomo** (R022): si el abogado cargó el "Detalle de aportes autónomos", el promedio
   reajustado (R009) rehace el recorte proporcional de R022 con la **reajustada** del mes (D), la renta del PRPA (A) y
   el **tope que eligió el abogado** (T): dependencia T × D ÷ (D + A) y renta T × A ÷ (D + A), si D + A > T y el mes es
   desde 02/1994. Sin tope elegido no se recorta: la renta entra entera. La renta no se reajusta. Con una reajustada
   más alta el recorte crece: el promedio de autónomos puede **bajar** respecto del de ANSES (A VALIDAR, REA-59).
   **Es una opción del abogado, aplicada por defecto** (decisión del responsable del 20/12/2026): si elige no rehacer
   el recorte, la dependencia de cada mes solo lleva el tope (como un mes sin autónomo) y el promedio de autónomos
   es el de la sección del promedio (R009), sin cambios.
9. La PC y la PAP reclamadas (R007) usan los dos promedios reajustados: el de dependencia y el de autónomos del enunciado 8
   (la sumatoria de autónomos truncada a centavos y su promedio, como los imprime el PRPA).

## Criterios de aceptación

1. Dado un mes en el último tramo, cuando se calcula, entonces el coeficiente es `serie(fin) ÷ serie(m)`.
2. Dado un mes en un tramo anterior, cuando se calcula, entonces el coeficiente encadena los tramos siguientes (enunciado 3), y el último mes de un tramo pertenece a ese tramo (enunciado 2).
3. Dada una serie de porcentajes, cuando se usa en la cadena, entonces se convierte en índice acumulado con base 100 el mes anterior al primer porcentaje.
4. Dado el corte de decimales elegido, cuando se calcula la actualizada, entonces se aplica como en R011 (redondeo "mitad hacia arriba").
5. Dada una serie a la que le falta un mes necesario, cuando se calcula, entonces esos meses no tienen coeficiente y el motivo nombra la serie y el mes.
6. Dada una cadena sin tramos, con finales que no crecen, o cuyo último tramo no termina en el mes de adquisición, cuando se calcula, entonces se rechaza con un mensaje claro.
7. Dado un mes devengado posterior al de adquisición, cuando se calcula, entonces no se actualiza y se dice por qué.
8. El resultado indica la regla R014 y, en cada mes, los tramos usados.
9. Dados períodos de autónomo y el tope elegido, cuando se calcula el promedio reajustado, entonces en cada mes simultáneo
   desde 02/1994 cuya reajustada más la renta pasa el tope, las dos se recortan en proporción (enunciado 8); sin tope
   elegido no se recorta, y la renta no se reajusta.
10. Dado un promedio reajustado con autónomos, cuando se calcula el haber reclamado, entonces la PC y la PAP usan el
    promedio de autónomos reajustado y no el de ANSES. Si el detalle tiene meses de autónomo pero no se cargaron los
    períodos en el promedio, se usa el de ANSES y se avisa que el recorte no se rehízo.
11. Dado que el abogado elige no rehacer el recorte (la opción viene marcada), cuando se calcula, entonces la reajustada
    de cada mes solo lleva el tope, la PC y la PAP usan el promedio de autónomos de la sección del promedio, y se dice
    que fue una elección.

## Casos de prueba

Series **ficticias** (no son datos oficiales): A = 100, 110, 121, 133,1 de 01 a 04/2030; B = 200, 220, 242, 266,2 de 01
a 04/2030; C = porcentajes 0; 0,10; 0,10; 0,10 de 01 a 04/2030; D = porcentajes 0,05; 0,10 de 01 a 02/2030.

| # | Entrada | Resultado esperado | Criterio |
|---|---------|--------------------|----------|
| 1 | Cadena: A hasta 04/2030. Mes 02/2030, remuneración 1.000 | Coeficiente 133,1 ÷ 110 = 1,21; actualizada 1.210 | 1 |
| 2 | Cadena: A hasta 02/2030, B hasta 04/2030. Mes 01/2030, 1.000 | (110 ÷ 100) × (266,2 ÷ 220) = 1,1 × 1,21 = 1,331; actualizada 1.331 | 2 |
| 3 | Cadena del caso 2. Meses 02/2030 y 03/2030 (borde del empalme) | 02/2030 está en el tramo A: (110 ÷ 110) × 1,21 = 1,21. 03/2030 está en el tramo B: 266,2 ÷ 242 = 1,1 | 2 |
| 4 | Cadena: C hasta 04/2030. Mes 01/2030, 1.000 | C acumulado: 12/2029 = 100; 100; 110; 121; 133,1. Coeficiente 1,331; actualizada 1.331 | 3 |
| 5 | Cadena: D hasta 02/2030. Meses 12/2029 y 01/2030, 1.000 | D acumulado: 12/2029 = 100; 01 = 105; 02 = 115,5. Coeficientes 1,155 y 1,1; actualizadas 1.155 y 1.100 | 3 |
| 6 | Caso 2 con remuneración 333,35, truncar / redondear a 4 decimales | 333,35 × 1,331 = 443,68885 → **443,6888** / **443,6889** | 4 |
| 7 | Cadena: A hasta 05/2030, adquisición 05/2030. Mes 02/2030 | Sin coeficiente: "La serie A no tiene 05/2030" | 5 |
| 8 | Cadena: A hasta 04/2030. Mes 12/2029 | Sin coeficiente: "La serie A no tiene 12/2029" | 5 |
| 9 | Cadena vacía; A hasta 03/2030 y B hasta 02/2030; A hasta 02/2030 y B hasta 02/2030; último tramo hasta 03/2030 con adquisición 04/2030 | Se rechazan con un mensaje claro | 6 |
| 10 | Cadena: A hasta 04/2030, adquisición 04/2030. Mes 05/2030 | No se actualiza: "posterior al mes de adquisición" | 7 |
| 11 | Caso 2 | Regla R014; el mes dice "A 01/2030 a 02/2030; B 02/2030 a 04/2030" (el texto del empalme depende de REA-13) | 8 |
| 12 | La cadena del informe "Haber Reajustado" de CD-001 (solo series públicas): ISBIC hasta 02/2009, movilidad hasta 12/2019 y RIPTE hasta 01/2026 (mes de adquisición). Series de `series-para-reajuste/` | Coeficiente de 12/2015 = **108,672655** con el RIPTE 12/2019 del PDF oficial actual (49.574,33). Con 49.574,34 da **108,672633**, exacto el informe: el informe usó una publicación anterior del RIPTE con un centavo más | 2, 3 |
| 13 | Serie E (ficticia): 100 en cada mes de 04/2020 a 03/2030 y 200 en 04/2030. Cadena: E hasta 04/2030 (adquisición). 120 meses de 04/2020 a 03/2030 con remuneración 450. Autónomo 04/2029 a 03/2030, 12 meses, renta 300. Tope elegido 1.000 | Coeficiente 2: reajustada 900. En los 12 meses simultáneos 900 + 300 = 1.200 > 1.000: dependencia 750, renta 250. W = (108 × 900 + 12 × 750) ÷ 120 = **885,00**; sumatoria de autónomos 3.000, R = **250,00**. (Con las actualizadas de ANSES, 450 + 300 no pasa el tope y R da 300: el reajuste baja R) | 9 |
| 14 | Caso 13 sin tope elegido | Sin recorte: W **900,00**, R **300,00** | 9 |
| 15 | Caso 13 en el haber reclamado, con un detalle ficticio: hasta 06/1994, 10 años de dependencia; desde 07/1994, 19 años de dependencia y 1 año simultáneo (los 12 meses del caso 13); sin haber mínimo | PC = 1,5 % × 10 × 885 = **132,75**. PAP: promedio (228 × 885 + 12 × (885 + 250)) ÷ 240 = 897,50; 1,5 % × 20 × 897,50 = **269,25**. Con el R de ANSES (300) la PAP daría 270,00 | 10 |
| 16 | Caso 13 con la opción "rehacer el recorte" desmarcada | Sin recorte: cada mes topea 900 en 1.000 (no pasa): W **900,00**. Promedio de autónomos: el de la sección del promedio (300,00). En el detalle del caso 15: promedio (228 × 900 + 12 × (900 + 300)) ÷ 240 = 915,00; PAP = 1,5 % × 20 × 915,00 = **274,50**; PC = 1,5 % × 10 × 900 = **135,00** | 11 |

## Convenciones propuestas (A VALIDAR)

- **Empalme y mes base de los porcentajes** (REA-13): el tramo siguiente arranca en el último mes del anterior, y la
  movilidad vale 100 el mes anterior a su primer aumento (así el tramo de movilidad que empieza en 03/2009 tiene dato en
  02/2009, donde termina el ISBIC). El caso 12 las respalda: con ellas se llega al coeficiente del informe de referencia (falta la confirmación del abogado).
- La columna del ISBIC (calificado o no calificado) la elige el abogado (REA-1); no hay valor por defecto.
- **Meses simultáneos en el reajuste** (REA-59): el recorte de R022 se rehace con la reajustada y el tope elegido, la
  renta queda como la actualizó ANSES y, sin tope, no se recorta. Como el recorte puede bajar el promedio de autónomos
  del cliente, el abogado puede desmarcarlo (enunciado 8); viene marcado porque es lo que dice la norma. La norma no habla del reajuste: es la misma regla
  aplicada a la remuneración que se reclama.
- RIPTE en pesos o como índice (REA-8) da el mismo cociente; lo que importa es usar el dato publicado más reciente. El
  PDF oficial no marca valores provisorios (`series-para-reajuste/README.md`).
