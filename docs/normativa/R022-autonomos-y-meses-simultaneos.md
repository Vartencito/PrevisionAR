# R022 — Rentas de autónomos del PRPA y tope proporcional de los meses simultáneos

- **Estado:** Borrador revisado (ADR 0010) — **implementada** el 2026-12-20 en el motor (`Haber/MesesSimultaneos`, usada por `Haber/PromedioDeRemuneraciones`; tests en `Haber/MesesSimultaneosTests`). Los puntos A VALIDAR esperan al previsionalista.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R009 (promedio de las 120 remuneraciones) y R007 (PC y PAP con los dos promedios).
- **Fecha de consulta de las fuentes:** 2026-12-20.
- **Issue:** [#185](https://github.com/Vartencito/PrevisionAR/issues/185) (v0.6).

## Para qué sirve

Cuando una persona aportó a la vez en relación de dependencia y como autónomo, ANSES no suma sin más las dos cosas:
en cada mes con las dos, si la remuneración más la renta pasan el máximo imponible, recorta las dos en proporción.
Ese recorte cambia los dos promedios del PRPA (W de dependencia y R de autónomos) y, con ellos, la PC y la PAP.

Con esta regla el abogado carga (o el programa lee del PRPA) el "Detalle de aportes autónomos" y el programa
reproduce las dos sumatorias de ANSES. Así puede ver si ANSES aplicó bien el recorte antes de reajustar.

## Norma y fuente

| Norma | Qué aporta |
|-------|-----------|
| Ley 24.241, art. 24 inc. b) | La PC del autónomo se calcula sobre el promedio mensual de los montos actualizados de las categorías en que revistó |
| Ley 24.241, art. 24 inc. c) | Servicios en dependencia y autónomos, sucesivos o simultáneos, se combinan en proporción al tiempo de cada clase (fórmula de R007) |
| Decreto 679/95, reglamentación del art. 24, ap. 4 | Cada categoría se toma con su renta "vigente al momento de la solicitud" |
| Decreto 679/95, reglamentación del art. 24, ap. 5 c) | En los meses simultáneos se suman remuneración y renta; si la suma pasa el máximo del primer párrafo del art. 9, el excedente "se descontará de manera proporcional" de las dos. No rige para lo devengado antes del 01/02/1994 |
| Decreto 679/95, reglamentación del art. 24, ap. 5 d) | Los dos promedios se calculan por separado. Los meses computables no pueden pasar de 420 |

Texto consultado el 2026-12-20 en la [biblioteca de ARCA](https://biblioteca.afip.gob.ar/dcp/DEC_C_000679_1995_05_11) (vigente; el Decreto 460/1999 no modificó estos apartados).

**PRPA real con meses simultáneos** (aportado por el responsable el 2026-12-20, censurado; caso dorado **CD-005**, aprobado el mismo día, test `CasoDoradoCd005Tests`; números
solo como evidencia de la regla):
- 120 meses de dependencia con dos o tres empleadores a la vez (220 líneas) y 140 meses de autónomo en 4 períodos.
  59 de esos meses caen dentro de los 120 de dependencia.
- Tope (base imponible máxima de 09/2021): $ 283.742,60.
- Con el descuento **proporcional** del ap. 5 c), aplicado a la suma de las remuneraciones actualizadas del mes (sin topear
  cada línea), las dos sumatorias del PRPA se reproducen con un error de $ [dato privado] en dependencia ($ 30,7 millones,
  0,0008 %) y de $ 8,41 en autónomos ($ 2,7 millones). Los otros repartos posibles fallan por mucho: prioridad a la
  dependencia, $ 884.368 de más; prioridad al autónomo, $ 485.172 de menos; topear el mes de dependencia antes de
  prorratear, $ 357.650 de menos. El resto ($ 265 en el total de las dos clases, igual con cualquier reparto) está
  fuera de los meses simultáneos y no se explica con los datos de las fotos.
- Un programa comercial de referencia hace un reparto distinto y llega a otras sumatorias que ANSES.

## Vigencia

- Beneficios del régimen de la Ley 24.241 con promedio de dependencia de R009 (solicitudes desde el 01/07/2007, igual que R007).
- Meses devengados desde el 01/02/1994. Los anteriores no se recortan (ap. 5 c).

## Excepciones (fuera de esta ficha)

- **Calcular la renta de cada categoría** (tablas de categorías, MOPRE, valores a la solicitud): acá se usa el importe
  actualizado que imprime el PRPA para cada período. Es el issue #32 y la ficha pendiente de #158.
- **Reajuste de las rentas** (Makler, haberes mínimos): criterio judicial, issue #158.
- **Tope de 420 meses** (ap. 5 d): el programa avisa si se pasa, no elige los meses menos favorables.
- **Monotributo** (P-44 abierta): no se trata distinto; se carga como lo imprima el PRPA.
- El recorte en el reajuste del promedio (con la reajustada y el tope que elige el abogado) está en la ficha R014
  (enunciado 8, desde el 2026-12-20).

## Enunciado

1. El abogado carga los períodos del "Detalle de aportes autónomos" del PRPA: mes y año desde, mes y año hasta,
   categoría, cantidad de meses e importe actualizado (la renta de un mes del período).
2. Cada mes de cada período tiene esa renta. Un mes no puede estar en dos períodos.
3. **Mes simultáneo:** un mes con remuneraciones de dependencia (de los 120 de R009) y renta de autónomo.
4. Si el mes simultáneo es posterior a enero de 1994, hay tope y **remuneraciones actualizadas del mes (D) + renta (A)
   > tope (T)**: la dependencia computada es T × D ÷ (D + A) y la renta computada es T × A ÷ (D + A). Sin redondear.
   D es la suma de las actualizadas del mes **sin el tope** de R009: en el mes simultáneo el recorte proporcional
   reemplaza al tope de la dependencia sola.
5. Si D + A no pasa el tope, o el mes es anterior a febrero de 1994, no hay recorte: D sigue con el tope de R009 y la renta entra entera.
6. **Sumatoria de autónomos** = suma de las rentas computadas de todos los meses de autónomo.
   **Promedio de autónomos (R)** = sumatoria ÷ meses de autónomo, truncado a centavos (así lo imprime el PRPA).
7. El promedio de dependencia (W) de R009 se calcula con la dependencia computada del punto 4.
8. Si se informan la sumatoria o el promedio de autónomos de ANSES, se comparan.
9. Sin tope no se recorta nada, y el programa avisa que no se controló la simultaneidad.

## Criterios de aceptación

1. Dados períodos de autónomo, cuando se calcula, entonces cada mes del período entra con la renta del período.
2. Dado un período cuya cantidad de meses no coincide con los meses entre desde y hasta, o con desde posterior a hasta,
   meses o renta en cero o negativos, cuando se calcula, entonces no hay promedio y se dice qué línea revisar.
3. Dado un mes que figura en dos períodos, cuando se calcula, entonces no hay promedio y se nombra el mes.
4. Dado un mes simultáneo cuya suma pasa el tope, cuando se calcula, entonces la dependencia y la renta se recortan en
   proporción (T × D ÷ (D + A) y T × A ÷ (D + A)), con D sin topear.
5. Dado un mes simultáneo cuya suma no pasa el tope, entonces no se recorta.
6. Dado un mes simultáneo anterior a 02/1994, entonces no se recorta ni se topea.
7. Dado que no hay tope, entonces no se recorta y la explicación lo avisa.
8. El promedio de autónomos es la suma de las rentas computadas ÷ meses de autónomo, truncado a centavos; el de
   dependencia usa la dependencia recortada.
9. Dadas la sumatoria o el promedio de autónomos de ANSES, entonces se informa la diferencia; con cero, que coincide.
10. Dados más de 420 meses entre dependencia y autónomo (un mes simultáneo cuenta una vez), entonces se avisa (ap. 5 d) sin descartar meses.
11. Cada resultado cita la regla R022 y la norma de cada paso.

## Casos de prueba

Datos ficticios. "Dependencia 900" = 120 meses de 01/2016 a 12/2025 con remuneración 900 y coeficiente 1, salvo que se diga otra cosa.

| # | Entrada | Resultado esperado | Criterio |
|---|---------|--------------------|----------|
| 1 | Dependencia 900. Autónomo 01/2025 a 12/2025, 12 meses, renta 300. Tope 1.000 | Cada mes de 2025: dependencia 750, renta 250. W = (108 × 900 + 12 × 750) ÷ 120 = **885,00**. Sumatoria de autónomos 3.000; R = **250,00**. (Con prioridad a la dependencia daría W 900 y R 100) | 1, 4, 8 |
| 2 | Caso 1 con tope 1.500 | Sin recorte: W **900,00**, R **300,00** | 5 |
| 3 | Caso 1 más otro período 06/2010 a 05/2011, 12 meses, renta 400 | R = (12 × 400 + 12 × 250) ÷ 24 = **325,00**; W 885,00 | 1, 8 |
| 4 | Dependencia de 01/1993 a 12/2002 (120 meses), 900. Autónomo 12/1993 a 02/1994, 3 meses, renta 300. Tope 1.000 | 12/1993 y 01/1994 sin recorte ni tope; 02/1994: 750 y 250. W = (119 × 900 + 750) ÷ 120 = **898,75**. R = 850 ÷ 3 = 283,333… → **283,33** | 6, 8 |
| 5 | Caso 1 sin tope | Sin recorte: W 900,00, R 300,00, y aviso de que no se controló la simultaneidad | 7 |
| 6 | Caso 1 con el período cargado con 11 meses | Sin promedio: "01/2025 a 12/2025 son 12 meses y el período dice 11" | 2 |
| 7 | Períodos 01/2025 a 06/2025 (6 meses) y 06/2025 a 12/2025 (7 meses), renta 300 | Sin promedio: "06/2025 está en dos períodos de autónomo" | 3 |
| 8 | Dependencia 900 salvo 03/2025 = 1.200. Autónomo solo 03/2025, 1 mes, renta 300. Tope 1.000 | 03/2025: dependencia 1.000 × 1.200 ÷ 1.500 = 800; renta 200. W = (119 × 900 + 800) ÷ 120 = 899,166… → **899,16**. R **200,00** | 4 |
| 9 | Caso 1 con sumatoria de autónomos de ANSES 2.999,99 y promedio de ANSES 250,00 | Diferencia de la sumatoria +0,01; el promedio coincide | 9 |
| 10 | Dependencia 900. Autónomo 01/1980 a 12/2015, 432 meses, renta 100 (sin simultáneos). Tope 1.000 | Se calcula (R 100,00) y avisa: 552 meses, más que los 420 del Decreto 679/95 | 10 |
| 11 | Caso 1 con renta 0 | Sin promedio: la renta tiene que ser mayor que cero | 2 |

## Convenciones propuestas (A VALIDAR: preguntas R009-13, R009-14 y R009-15)

- **D sin topear:** el recorte usa la suma de las actualizadas del mes sin aplicarle antes el tope de la dependencia.
  Es lo único que reproduce las sumatorias del PRPA real (ver arriba). La norma no lo dice en forma expresa.
- **Sin redondeo por mes:** la dependencia y la renta recortadas se suman con todos sus decimales. Truncar la renta
  de cada mes cambia la sumatoria del PRPA real en $ 0,25: no alcanza para decidir.
- **R truncado:** el PRPA imprime R truncado (lo mismo que W). Para la PC y la PAP, R007 usa la sumatoria ÷ meses (criterio 13).
- **El "importe actualizado" de un período es la renta de un mes**, no el total del período: en el PRPA real, meses × importe
  de cada período, con el recorte de los meses simultáneos, da la sumatoria de autónomos (a $ 8,41).

## Pendiente

- ~~Aplicar el recorte también al promedio reajustado (R014)~~: hecho el 2026-12-20 (R014, enunciado 8; A VALIDAR, REA-59).
- Los $ 265 que no se explican en el PRPA real (fuera de los meses simultáneos): conseguir otro PRPA mixto.
