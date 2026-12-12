# R013 — Movilidad mensual del haber

- **Estado:** Borrador revisado (ADR 0010), 2026-12-12 — **implementada** en el motor (`Haber/MovilidadDelHaber`) y en la pantalla "Haber al pago y movilidad" de Control del detalle. Los puntos A VALIDAR siguen pendientes del previsionalista.
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** R010 (movilidad, PBU, mínimo y máximo de cada mes) y R012 (haber al pago de cada mes).
- **Decisión de arquitectura:** ADR 0024 (camino PRPA → haber como ANSES → informe → reajuste).
- **Investigación:** `docs/conocimiento/informes-de-referencia-reajuste.md` (informe "Haber Caja", anexo de movilidad).
- **Dudas:** `docs/conocimiento/preguntas-previsionalista.md`: REA-12 (cómo redondea ANSES la movilidad).

## Para qué sirve

Con la PC y la PAP del primer mes (las del alta o las de R007), calcula el haber de cada mes siguiente con los aumentos
de movilidad publicados. Es el cuadro "Movilidad del haber mensual" del informe "Haber Caja", y es la base del
retroactivo y del reajuste.

## Norma y fuente

| Norma | Qué aporta | Fuente |
|-------|-----------|--------|
| Ley 24.241, art. 32 (texto del Decreto 274/2024) | Movilidad mensual de las prestaciones (incluye PC y PAP) según el IPC; nunca puede bajar el haber | [InfoLEG](https://servicios.infoleg.gob.ar/infolegInternet/anexos/0-4999/639/texact.htm) |
| Ley 24.241, art. 30 inc. d) | La PAP se asimila a la PC en la movilidad | Ídem |
| Resoluciones mensuales de ANSES (R010) | Porcentaje de cada mes y PBU, mínimo y máximo ya actualizados | `valores-mensuales.csv` |

## Vigencia

- Movilidad mensual: desde 07/2024 (Decreto 274/2024). La tabla del programa tiene los meses de 07/2024 a 12/2026.
- Meses anteriores a 07/2024 (otra fórmula de movilidad): fuera de esta ficha.

## Excepciones (fuera de esta ficha)

- Proporcional de días del primer mes y aguinaldo.
- Obra social (REA-10).
- Movilidad anterior a 07/2024 y movilidad judicial del reajuste.

## Enunciado

1. El **primer mes** usa la PC y la PAP dadas, sin aumento.
2. Cada mes siguiente: **coeficiente acumulado** = producto de (1 + movilidad del mes) desde el segundo mes hasta ese
   mes. PC y PAP del mes = PC y PAP del primer mes × coeficiente acumulado, **redondeado** a centavos (A VALIDAR,
   REA-12).
3. La **PBU**, el **haber mínimo** y el **máximo** de cada mes se toman de la tabla oficial (R010), sin recalcular.
4. Con esos valores, el haber al pago de cada mes sale de R012 (mínimo, zona austral y máximo).
5. Si un mes no está en la tabla, el cálculo se corta ahí y se dice hasta qué mes llega la tabla (no se inventa).

## Criterios de aceptación

1. Dado el primer mes, cuando se calcula, entonces la PC y la PAP son las dadas y el coeficiente es 1.
2. Dado un mes siguiente, cuando se calcula, entonces PC y PAP = las del primer mes × coeficiente acumulado, redondeadas a centavos.
3. Dado cada mes, cuando se calcula, entonces la PBU, el mínimo y el máximo son los de la tabla, con su norma.
4. Dado cada mes, cuando se calcula, entonces el haber al pago es el de R012 con esos valores y la zona austral pedida.
5. Dado un mes que no está en la tabla, cuando se calcula, entonces se devuelven los meses anteriores y un motivo que dice hasta qué mes llega la tabla.
6. Dado un mes final anterior al inicial, PC o PAP negativas, un mes fuera de 1 a 12 o un año fuera del rango admitido, cuando se calcula, entonces se rechaza con un mensaje claro.
7. El resultado indica la regla R013, la versión de la tabla y la resolución de cada mes.
8. Dado un mes con movilidad negativa en la tabla, cuando se calcula, entonces se corta ahí y se avisa (art. 32: la movilidad no puede bajar el haber).
9. Dado que el abogado eligió no aplicar el haber máximo (haber reclamado de R015), cuando se calcula, entonces cada mes usa R012 sin el haber máximo (R012, enunciado 7).

## Casos de prueba

| # | Datos de entrada | Resultado esperado | Sale de |
|---|------------------|--------------------|---------|
| 1 | Tabla ficticia 01 a 03/2030: movilidad 0 %, 10 %, 10 %; PBU 100.000, 110.000, 121.000; mínimo 200.000; máximo 2.000.000. PC 300.000, PAP 400.000 desde 01/2030 hasta 03/2030, sin zona austral | Coeficientes 1; 1,1; 1,21. PC 300.000; 330.000; 363.000. PAP 400.000; 440.000; 484.000. Haber al pago 800.000; 880.000; 968.000 | Art. 32 |
| 2 | Misma tabla, PC 100,05 (PAP 0) desde 01/2030 hasta 03/2030 | PC 03/2030 = 100,05 × 1,21 = 121,0605 → **121,06**. Encadenado daría 110,06 × 1,1 = 121,066 → 121,07: no se encadena | Coeficiente acumulado (A VALIDAR) |
| 3 | Misma tabla, desde 02/2030 hasta 05/2030 | Devuelve 02 y 03/2030 y el motivo dice que la tabla tiene hasta 03/2030 | Criterio 5 |
| 4 | Desde 03/2030 hasta 01/2030, o PC −1 | Se rechaza con un mensaje claro | Criterio 6 |
| 5 | **CD-001** con la PC y la PAP del informe "Haber Caja" de referencia: PC [dato privado] y PAP [dato privado] en 01/2026, zona austral, hasta 11/2026, tabla del programa | PC y PAP iguales al informe: 03/2026 **883.979,82** y **1.826.891,63**; 06/2026 **964.621,52** y **1.993.551,15**; 11/2026 **1.062.300,26** y **2.195.420,54**. Haber antes de obra social = máximo × 1,40 todos los meses: 03/2026 **3.481.889,53**, 11/2026 **4.184.272,15** | Informe de referencia (ver `informes-de-referencia-reajuste.md`) |
| 6 | Tabla ficticia 11/2030 a 02/2031 (movilidad 0, 10, 10, 10 %). (a) Desde 11/2030 hasta 02/2031. (b) Desde 12/2030 hasta 12/2030. (c) Desde 10/2030 hasta 12/2030 | (a) Cruza el año: 4 meses, coeficiente de 02/2031 = 1,331. (b) Un mes, coeficiente 1. (c) Ningún mes y el motivo dice desde qué mes tiene valores | Criterios 1, 2 y 5 |
| 7 | Tabla ficticia con movilidad −1 % en el segundo mes | Devuelve el primer mes y avisa que la movilidad no puede bajar el haber | Criterio 8 |
| 8 | Tabla del caso 1 con máximo 500.000. PC 300.000, PAP 400.000 desde 01/2030 hasta 03/2030, sin zona austral. (a) Con el haber máximo. (b) Sin el haber máximo | (a) Haber al pago 500.000 los tres meses (descuento 300.000; 380.000; 468.000). (b) **800.000; 880.000; 968.000**, sin descuento | Criterio 9 |

## Convenciones propuestas (A VALIDAR)

- **Coeficiente acumulado y redondeo** (REA-12): es lo único que reproduce el informe de referencia en los 11 meses de
  2026. Encadenar mes a mes, redondeando o truncando, se aparta 1 a 2 centavos desde 06/2026. Las PBU de la tabla oficial
  también salen así (159.788,50 × coeficiente de 02 a 11/2026 = 203.182,22, la de 11/2026). ANSES no publica la PC y la
  PAP mes a mes; falta un caso de ANSES para confirmarlo.
- El informe de referencia usa en 03/2026 una PBU de 169.075,54; la resolución oficial dice 169.075,53. El programa usa
  la oficial.
