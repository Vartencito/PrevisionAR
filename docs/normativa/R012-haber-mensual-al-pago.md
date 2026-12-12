# R012 — Haber mensual al pago: mínimo, zona austral y haber máximo

- **Estado:** Borrador revisado (ADR 0010), 2026-12-12 — **implementada** en el motor (`Haber/HaberMensual`) y en la pantalla "Haber al pago y movilidad" de Control del detalle. Los puntos A VALIDAR siguen pendientes del previsionalista.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R007 (PC y PAP), R009 (promedio) y R010 (PBU, haber mínimo y máximo del mes). La usa R015 (haber reclamado, con o sin el haber máximo).
- **Decisión de arquitectura:** ADR 0024 (PR 6: llegar al haber que liquida ANSES).
- **Investigación:** `docs/conocimiento/informes-de-referencia-reajuste.md` y `fuentes-para-reajuste.md` (consulta 2026-12-12).
- **Dudas:** `docs/conocimiento/preguntas-previsionalista.md`: R005-P8 (orden de mínimo y máximo), REA-10 (obra social), P-35 y REA-12 (centavos).

## Para qué sirve

R007 recalcula la PC y la PAP. Esta regla da el paso siguiente: con la PBU, la PC y la PAP del mes, calcula lo que
**ANSES paga antes del descuento de obra social**. Aplica el haber mínimo, la bonificación por zona austral y el haber
máximo con su descuento. Es la parte del informe "Haber Caja" que el abogado compara con la liquidación del PRPA.

## Norma y fuente

| Norma | Qué aporta | Fuente |
|-------|-----------|--------|
| Ley 24.241, arts. 17, 20, 24 y 30 | El haber es la suma de PBU, PC y PAP | [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| Ley 24.241, art. 125 | Haber mínimo garantizado | Ídem |
| Ley 24.463, art. 9, inc. 3 (texto del Decreto 1199/2004) | Haber máximo de las prestaciones: lo que lo supera no se paga | [ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_024463_1995_03_08) |
| Ley 19.485, art. 1 (texto del Decreto 1472/2008, art. 15) | Coeficiente de bonificación 1,40 para las jubilaciones de quienes residen en la zona austral (Río Negro, Neuquén, Chubut, Santa Cruz, La Pampa, Tierra del Fuego e Islas del Atlántico Sur, Carmen de Patagones). No dice cómo se combina con el mínimo ni con el máximo | [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/140000-144999/144653/texact.htm) |
| Resoluciones mensuales de ANSES (R010) | PBU, haber mínimo y haber máximo de cada mes | `valores-mensuales.csv` |

## Vigencia

- Valores en pesos: los del mes que se calcula (R010).
- Coeficiente 1,40: desde el Decreto 1472/2008 (B.O. 16/09/2008). Antes era 1,20. Casos anteriores: fuera de esta ficha.

## Excepciones (fuera de esta ficha)

- **Descuento de obra social (INSSJP):** la Ley 19.032, art. 8, inc. a) dice 3 % hasta el mínimo y 6 % sobre el
  excedente. En CD-001 ANSES descontó otra cosa (5,5 % justo del haber al pago). Hasta que se conteste REA-10 el programa
  **no lo calcula**: muestra el haber antes de obra social.
- **Suplemento del 82 % del SMVM** (art. 125 bis): necesita el SMVM del mes y saber si hay moratoria.
- **Movilidad** de un mes al siguiente y proporcional de días del primer mes: otra regla (siguiente PR).
- Aguinaldo y retroactivo (R015). Reajuste judicial: R014 y R015; esta ficha solo agrega la opción sin el haber máximo (enunciado 7).
- Reparto del complemento al mínimo entre PBU, PC y PAP (ver R005): acá se informa como un total, que alcanza para el
  haber al pago.

## Enunciado

1. **Haber puro** = PBU + PC + PAP del mes.
2. **Complemento al mínimo:** si el haber puro es menor que el haber mínimo del mes, se completa hasta el mínimo.
3. **Zona austral:** si la persona reside en la zona austral, se suma el 40 % del haber del paso 2, **limitado al haber
   máximo** del mes. Así liquidó ANSES en CD-001 (A VALIDAR).
4. **Haber máximo al pago** = haber máximo del mes; con zona austral, × 1,40 (CD-001, A VALIDAR).
5. **Descuento art. 9 inc. 3:** lo que el haber de los pasos 2 y 3 supere el haber máximo al pago.
6. **Haber antes de obra social** = paso 2 + paso 3 − paso 5.
7. **Sin el haber máximo** (solo si el abogado lo elige para el haber reclamado de un reajuste, R015): la zona austral
   es el 40 % del haber del paso 2, **sin límite**, y no hay descuento del paso 5. El haber máximo al pago se informa
   igual. Así calcula el informe "Haber Reajustado" de referencia (A VALIDAR, REA-4). ANSES aplica siempre el máximo.

La zona austral se trunca a centavos, como en R007 (A VALIDAR, P-35). El máximo × 1,40 se **redondea**: así da el
informe de referencia en 11/2026 (2.988.765,82 × 1,40 = 4.184.272,148 → 4.184.272,15) (A VALIDAR).

## Criterios de aceptación

1. Dados PBU, PC y PAP, cuando se calcula, entonces el haber puro es su suma.
2. Dado un haber puro menor que el mínimo, cuando se calcula, entonces se suma el complemento hasta el mínimo y se informa.
3. Dada la zona austral, cuando se calcula, entonces la bonificación es el 40 % del haber (con el complemento), limitado al haber máximo, truncada a centavos.
4. Dada la zona austral, cuando se calcula, entonces el haber máximo al pago es el máximo del mes × 1,40, redondeado a centavos.
5. Dado un haber que supera el máximo al pago, cuando se calcula, entonces se descuenta el excedente (art. 9 inc. 3) y el haber antes de obra social es el máximo al pago.
6. Dado un importe negativo, un haber máximo menor que el mínimo o un mínimo o máximo en cero, cuando se calcula, entonces se rechaza con un mensaje claro.
7. Cada resultado indica la regla R012 y explica cada paso en lenguaje claro, con los puntos A VALIDAR.
8. Dado que el abogado eligió no aplicar el haber máximo, cuando se calcula, entonces la zona austral es el 40 % del haber con el complemento sin límite, no hay descuento y la explicación lo dice.

## Casos de prueba

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | PBU 100.000, PC 300.000, PAP 400.000. Mínimo 300.000, máximo 2.000.000. Sin zona austral | Puro 800.000; sin complemento ni descuento; antes de obra social **800.000** | Arts. 17, 20, 24 y 30 |
| 2 | PBU 100.000, PC 50.000, PAP 50.000. Mínimo 300.000, máximo 2.000.000. Sin zona austral | Complemento 100.000; antes de obra social **300.000** | Art. 125 |
| 3 | PBU 100.000, PC 900.000, PAP 1.500.000. Mínimo 300.000, máximo 2.000.000. Sin zona austral | Puro 2.500.000; descuento 500.000; antes de obra social **2.000.000** | Ley 24.463, art. 9 inc. 3 |
| 4 | PBU 100.000, PC 300.000, PAP 400.000. Mínimo 300.000, máximo 2.000.000. Zona austral | Zona austral 320.000; máximo al pago 2.800.000; antes de obra social **1.120.000** | Ley 19.485, art. 1 |
| 5 | PBU 100.000, PC 900.000, PAP 1.500.000. Mínimo 300.000, máximo 2.000.000. Zona austral | Zona austral 40 % de 2.000.000 = 800.000 (no de 2.500.000); máximo al pago 2.800.000; descuento 500.000; antes de obra social **2.800.000** | CD-001 (forma de ANSES, A VALIDAR) |
| 6 | **CD-001, 01/2026** (caso dorado anonimizado): PBU 159.788,50, PC [dato privado], PAP [dato privado]. Mínimo 349.299,32, máximo 2.350.453,70 (Res. ANSES 381/2025). Zona austral | Puro [dato privado]; zona austral **940.181,48**; descuento art. 9 inc. 3 **[dato privado]**; antes de obra social **3.290.635,18**. Igual a la liquidación del PRPA (ANSES descontó además [dato privado] de obra social: total [dato privado]) | PRPA de CD-001, sección de liquidación |
| 7 | PBU, PC o PAP negativas; mínimo o máximo en cero; máximo menor que el mínimo | Se rechaza con un mensaje claro (por ejemplo, "La PBU no puede ser negativa.") | Criterio 6 |
| 8 | PBU 100.000, PC 50.000, PAP 50.000. Mínimo 300.000, máximo 2.000.000. Zona austral | Complemento 100.000; zona austral 40 % de 300.000 = 120.000; antes de obra social **420.000** | Arts. 125 y Ley 19.485 |
| 9 | PBU 100.000,01, PC 300.000, PAP 400.000. Mínimo 300.000, máximo 2.000.000,03. Zona austral | Zona austral 320.000,004 → **320.000,00**; máximo al pago 2.800.000,042 → **2.800.000,04** (redondeado); antes de obra social **1.120.000,01** | Zona austral truncada; máximo redondeado (A VALIDAR, P-35 y REA-12) |
| 10 | (a) PBU, PC y PAP de 100.000 cada una, sin zona austral. (b) PAP 2.000.000, máximo 2.000.000, zona austral | (a) Sin complemento. (b) Zona austral 800.000; igual al máximo al pago: sin descuento, **2.800.000** | Bordes exactos |
| 11 | Máximo 2.000.000,04, zona austral | Máximo al pago 2.800.000,056 → **2.800.000,06** (redondeado, no truncado) | Informe de referencia (A VALIDAR) |
| 12 | PBU 100.000, PC 900.000, PAP 1.500.000. Mínimo 300.000, máximo 2.000.000. **Sin el haber máximo**: (a) zona austral; (b) sin zona austral | (a) Zona austral 40 % de 2.500.000 = **1.000.000**; máximo al pago 2.800.000 (informado); sin descuento; antes de obra social **3.500.000**. (b) **2.500.000** | Enunciado 7 (A VALIDAR, REA-4) |
| 13 | **CD-001, 01/2026, haber reclamado**: PBU 159.788,50; PC [dato privado] y PAP [dato privado] (R007 con el promedio reajustado del informe, [dato privado], × 0,225 y × 0,465, truncadas). Mínimo 349.299,32, máximo 2.350.453,70. Zona austral, **sin el haber máximo** | Puro [dato privado]; zona austral 1.047.530,308 → **[dato privado]**; antes de obra social **[dato privado]**. El informe "Haber Reajustado" dice [dato privado] porque redondea la PAP (,30) y la zona austral (,31) en vez de truncar (P-35) | Informe de referencia de CD-001 |

## Convenciones propuestas (A VALIDAR)

- **Zona austral sobre el haber limitado al máximo** y **máximo × 1,40**: la ley no lo dice; es lo que hizo ANSES en
  CD-001. Un programa comercial calcula el 40 % sobre el haber completo; al pago da lo mismo, pero cambia la obra social.
- **Orden de mínimo, zona austral y máximo** (R005-P8): el que reproduce CD-001.
- **Centavos:** zona austral truncada (P-35), como en R007; máximo × 1,40 redondeado, como el informe de referencia (REA-12).
  En CD-001 de ANSES los dos dan exactos, así que no lo distinguen.
