# R015 — Diferencias de haberes: haber reclamado contra haber percibido, mes a mes (capital)

- **Estado:** Borrador (ADR 0010), 2026-12-12 — **implementada** en el motor (`Haber/DiferenciasDeHaberes.cs`) con los 11 casos.
- **En pantalla:** bloque "Haber reclamado y diferencias" debajo del reajuste en Control del detalle (`Components/Pages/HaberReclamado.razor`, armado en `Detalle/DiferenciasDelReajuste.cs`; diseño en `docs/conocimiento/diseno-diferencias-del-reajuste.md`). Con CD-001 cargado de punta a punta, el neto de 01/2026 da [dato privado].
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R014 (promedio reajustado), R007 (PC y PAP con ese promedio), R012 (haber al pago, con o sin el haber
  máximo) y R013 (movilidad de cada mes, del haber percibido y del reclamado).
- **Decisión de arquitectura:** ADR 0024, fila 9 (reajuste: diferencias).
- **Investigación:** `docs/conocimiento/informes-de-referencia-reajuste.md` (informes "Haber Reajustado" y
  "Diferencias") y `docs/conocimiento/fuentes-para-reajuste.md`.
- **Dudas:** REA-4 (criterio del 15 %), REA-10 (obra social), REA-17 y REA-18 (nuevas) en
  `docs/conocimiento/preguntas-previsionalista.md`.

## Para qué sirve

En un juicio de reajuste, el abogado reclama la diferencia entre el haber que **debió cobrar** (el "reclamado", con el
promedio reajustado de R014) y el que **cobró** (el "percibido", el que liquida ANSES). Esta regla compara los dos mes a
mes y suma el capital del retroactivo. No calcula intereses ni aguinaldo: van en otras fichas.

Cada criterio judicial lo **elige el abogado**; el programa no trae ninguno marcado (regla 5 de CLAUDE.md):

- si al haber reclamado se le aplica el **haber máximo** (art. 9, inc. 3, Ley 24.463), no se le aplica, o se le aplica
  solo cuando la quita no supera el 15 %;
- si al primer mes se le paga un **proporcional** de días;
- qué porcentaje de **obra social** se descuenta de la diferencia, si alguno.

## Norma y fuente

| Qué | Fuente |
|-----|--------|
| El haber se compone de PBU, PC y PAP, y se mueve con la movilidad | Ley 24.241, arts. 17, 24, 30 y 32 (R007, R012 y R013) — [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| Haber máximo de las prestaciones | Ley 24.463, art. 9, inc. 3 (texto del Decreto 1199/2004) — [ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_024463_1995_03_08) |
| Si el haber máximo es confiscatorio cuando la quita supera el 15 % | **Criterio judicial** ("Actis Caporale", CSJN, Fallos 323:4216, citado por fuentes secundarias; REA-4). Lo elige el abogado |
| Descuento para el INSSJP | Ley 19.032, art. 8, inc. a) — [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/15000-19999/16081/texact.htm). Si se descuenta del retroactivo y cuánto: REA-10. El abogado escribe el porcentaje |
| Devengamiento y proporcional del primer mes | Decreto 679/95, reglamentación del art. 19 (ver "Investigación del devengamiento") |

### Investigación del devengamiento

Consulta del 2026-12-12 (detalle en `fuentes-para-reajuste.md`, sección 7):

- **Desde cuándo se paga:** el Decreto 679/95, anexo, reglamentación del art. 19 de la Ley 24.241, punto 1, dice que la
  PBU "se devengará desde la presentación de la solicitud"
  ([argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-19348/texto)). Para la PC y la PAP no se
  encontró texto; que empiecen el mismo día parece práctica (A VALIDAR, REA-17).
- **Proporcional del primer mes:** no se encontró norma. El informe de referencia usa un mes de 30 días (26/30 para una
  solicitud del 05/01); con los días reales de enero sería 27/31. Es una convención: la confirma el abogado (REA-17).
- **Prescripción:** Ley 18.037, art. 82 (vigente por el art. 168 de la Ley 24.241): los haberes devengados prescriben
  al año (antes de la solicitud) o a los dos años (después), y la solicitud interrumpe el plazo. Queda fuera de esta
  ficha: el abogado elige el primer mes del cuadro.

## Vigencia

Sirve para los meses que cubre el cuadro de movilidad del haber percibido (R013, valores desde 07/2024). Antes de eso no
hay valores mensuales en el programa (R010).

## Excepciones (fuera de esta ficha)

- **Intereses** del retroactivo: la tasa la fija la sentencia (REA-5). Necesita una serie nueva (tasa pasiva del BCRA).
- **Aguinaldo** (R017), **pagos a cuenta** (R019) y **bonos** (REA-16). La **prescripción** (R018) entra en el paso 6:
  recorta los días del mes (ADR 0026).
- **Suplemento del 82 % del SMVM** en el reclamado.
- **PBU reajustada** ("Marinati", REA-3).
- **Obra social del haber percibido**: R012 muestra el haber antes de obra social; esta regla compara los dos haberes
  antes de obra social y, si el abogado lo pide, descuenta un porcentaje solo de la diferencia, como el informe de
  referencia.

## Enunciado

Para cada mes del cuadro, desde el primer mes hasta el último:

1. **Percibido:** el haber antes de obra social de ANSES (R012 y R013 con la PC y la PAP liquidadas).
2. **Reclamado sin tope** y **reclamado con tope:** el haber antes de obra social con la PC y la PAP recalculadas por R007
   con el promedio reajustado (R014), movidas con R013, y el haber al pago de R012 sin y con el haber máximo.
3. **Quita del tope** = (reclamado sin tope − reclamado con tope) ÷ reclamado sin tope, en %. Se informa siempre.
4. **Reclamado** según el criterio elegido:
   - *Aplicar el haber máximo:* el reclamado con tope (como liquida ANSES).
   - *No aplicar el haber máximo:* el reclamado sin tope.
   - *Aplicarlo solo si la quita no supera el 15 %:* con tope si la quita es **menor o igual** al 15 %; si no, sin tope
     (A VALIDAR, REA-4: sobre qué haber se mide).
   - *El primer mes sin tope y desde el segundo el criterio del 15 %:* lo que hizo el informe de referencia en CD-001
     (A VALIDAR, REA-17: no se encontró norma para el primer mes). Es el criterio que carga "Empezar el reajuste" (ADR 0025 y 0027).
5. **Diferencia** = reclamado − percibido.
6. **Proporcional del primer mes** (si el abogado lo pide y el primer mes es el de la solicitud): diferencia ×
   días ÷ 30, con días = 31 − día de la solicitud, entre 0 y 30 (mes de 30 días, como el informe de referencia:
   solicitud del 05/01 → 26/30; A VALIDAR, REA-17). Los demás meses van completos.
7. **Obra social** (si el abogado escribe un porcentaje): porcentaje × diferencia del paso 6. Solo en los meses con
   diferencia positiva.
8. **Neto del mes** = paso 6 − paso 7. **Capital** = suma de los netos de todos los meses.

Cada importe se **trunca** a centavos, como R007 y R012 (A VALIDAR, P-35). La quita en % no se trunca.

Un mes con diferencia **negativa** (el reclamado es menor que el percibido) se muestra tal cual, entra en la suma del
capital y se avisa: puede pasar si el índice elegido creció menos que el de ANSES, como en CD-001 (A VALIDAR, REA-18).

## Criterios de aceptación

1. Dado un mes, cuando se calcula, entonces se informan el percibido, el reclamado sin tope, el reclamado con tope, la quita en %, el reclamado elegido y la diferencia.
2. Dado el criterio "aplicar", cuando se calcula, entonces el reclamado es el con tope; con "no aplicar", el sin tope.
3. Dado el criterio del 15 %, cuando la quita es menor o igual al 15 %, entonces el reclamado es el con tope; si supera el 15 %, el sin tope.
4. Dado el proporcional pedido y el primer mes igual al de la solicitud, cuando se calcula, entonces la diferencia del primer mes se multiplica por (31 − día) ÷ 30, entre 0 y 30 días; los demás meses no cambian.
5. Dado un porcentaje de obra social, cuando se calcula, entonces se descuenta de cada diferencia positiva y no de las negativas.
6. Dados varios meses, cuando se calcula, entonces el capital es la suma de los netos y se avisa si algún mes da negativo.
7. Dado un importe negativo, un año fuera del rango admitido, un reclamado con tope mayor que el sin tope, un porcentaje fuera de 0 a 100 %, meses repetidos o desordenados, o ningún mes, cuando se calcula, entonces se rechaza con un mensaje claro.
8. Dado el criterio "primer mes sin tope y desde el segundo el 15 %", cuando se calcula, entonces el primer mes usa el reclamado sin tope y los demás siguen el criterio del 15 %.
9. Cada resultado indica la regla R015, el criterio elegido y los puntos A VALIDAR.
10. Dada una prescripción (R018), cuando se calcula, entonces los días de cada mes son el menor entre el proporcional de la solicitud y lo que deja la prescripción, se trunca una sola vez, y un mes prescripto queda con 0 y marcado.

## Casos de prueba

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | Un mes 03/2030: percibido 1.000.000; reclamado sin tope y con tope 1.200.000. Criterio "aplicar". Sin proporcional ni obra social | Quita 0 %; reclamado 1.200.000; diferencia **200.000**; capital **200.000** | Enunciado 5 |
| 2 | Un mes: percibido 2.000.000; sin tope 2.800.000; con tope 2.000.000. (a) "Aplicar". (b) "No aplicar" | Quita 28,571… %. (a) Diferencia **0**. (b) Diferencia **800.000** | Criterio 2 |
| 3 | Criterio del 15 %, percibido 2.000.000, con tope 2.000.000. (a) Sin tope 2.200.000. (b) Sin tope 2.500.000 | (a) Quita 9,09 %: reclamado con tope, diferencia **0**. (b) Quita 20 %: reclamado sin tope, diferencia **500.000** | Criterio 3 (A VALIDAR, REA-4) |
| 4 | Criterio del 15 %, sin tope 2.000.000, con tope 1.700.000, percibido 1.700.000 | Quita **15 %** exacto: no supera, se aplica el tope; diferencia **0** | Borde del criterio 3 |
| 5 | Dos meses 01 y 02/2030, diferencia de 300.000 cada uno. Proporcional pedido, solicitud del (a) 05/01/2030, (b) 01/01/2030, (c) 31/01/2030, (d) 05/12/2029 | (a) 01/2030: 300.000 × 26/30 = **260.000**; 02/2030: 300.000; capital 560.000. (b) 30/30: 300.000. (c) 0/30: **0**. (d) El primer mes no es el de la solicitud: sin proporcional, 600.000 | Criterio 4 (A VALIDAR, REA-17) |
| 6 | **CD-001, 01/2026** con los haberes de los informes de referencia: percibido 3.290.635,18 (liquidación del PRPA); reclamado sin tope [dato privado] ("Haber Reajustado"); con tope 3.290.635,18. Criterio "no aplicar"; proporcional, solicitud del [dato privado]; obra social 6 % | Diferencia [dato privado]; × 26/30 = 325.624,788… → **[dato privado]**; obra social 19.537,486… → **[dato privado]**; neto y capital **[dato privado]**, igual al capital del informe "Diferencias" | Informe "Diferencias" de CD-001 (redondea en vez de truncar: 325.624,79 − 19.537,49, mismo neto). Toma el reclamado del informe como dato: encadenando el motor (R007 y R012 truncan, caso 13 de R012) el reclamado es [dato privado] y el neto **[dato privado]**. Ningún criterio reproduce el informe completo: no aplicó el tope en 01/2026 y sí desde 02/2026 (REA-17) |
| 7 | Dos meses: (a) percibido 1.000.000, reclamado 900.000; (b) percibido 1.000.000, reclamado 1.100.000. Obra social 6 % | (a) Diferencia **−100.000**, sin obra social, neto −100.000. (b) Diferencia 100.000, obra social 6.000, neto 94.000. Capital **−6.000** y aviso de mes negativo | Criterios 5 y 6 (A VALIDAR, REA-18) |
| 8 | Diferencia 100.000,01 × 26/30 = 86.666,6753… y obra social 6 % de 86.666,67 = 5.200,0002 | Proporcional **86.666,67**; obra social **5.200,00**; neto **81.466,67** | Truncado a centavos (A VALIDAR, P-35) |
| 10 | (a) Diferencia de −300.000 con proporcional, solicitud del 05/01/2030, obra social 6 %. (b) Obra social 0 %. (c) Solicitud del 29/02/2028, diferencia 300.000 | (a) −300.000 × 26/30 = **−260.000**, sin obra social. (b) Obra social **0**. (c) 31 − 29 = **2 días**: 300.000 × 2/30 = **20.000** (mes de 30 también en febrero, A VALIDAR, REA-17) | Bordes de los criterios 4 y 5 |
| 11 | Criterio "primer mes sin tope y desde el segundo el 15 %". (a) Tres meses 01, 02 y 03/2030 con percibido 2.000.000 y con tope 2.000.000; sin tope 2.200.000 (quita 9,09 %) en 01 y 02, y 2.500.000 (quita 20 %) en 03. (b) Un solo mes, 01/2030, como el 01 de (a) | (a) 01/2030: sin tope, diferencia **200.000**. 02/2030: con tope, diferencia **0**. 03/2030: quita mayor al 15 %, sin tope, diferencia **500.000**. Capital **700.000**. (b) Sin tope, diferencia **200.000** | Criterio 8 (A VALIDAR, REA-17; así quedan los meses del informe "Diferencias" de CD-001) |
| 12 | 01 y 02/2030 con diferencia 300.000 cada uno; proporcional, solicitud del 05/01/2030; prescripción con límite 15/01/2030 (reclamo 15/01/2032) y mes de corte proporcional | 01/2030: el menor entre 26 y 16 días → 300.000 × 16/30 = **160.000**; 02/2030: **300.000** | Criterio 10 (ADR 0026, ficha R018) |
| 9 | Percibido −1; con tope mayor que sin tope; obra social 1,5 (150 %) o −1 %; año 0; meses 02/2030 y 01/2030 (desordenados) o 01/2030 dos veces; lista vacía | Se rechaza con un mensaje claro | Criterio 7 |

## Convenciones propuestas (A VALIDAR)

- **Criterio del 15 %** medido sobre el reclamado sin tope, antes de obra social y con zona austral (REA-4). En CD-001 el
  informe de referencia no aplicó el tope en 01/2026 aunque la quita era del 10,25 %, y sí desde 02/2026: REA-17
  pregunta por qué.
- **Proporcional** con mes de 30 días (REA-17).
- **Obra social** como un porcentaje parejo sobre la diferencia, como el informe de referencia (6 %); la ley tiene una
  escala de 3 % y 6 % (REA-10).
- **Meses negativos** dentro del capital (REA-18).
