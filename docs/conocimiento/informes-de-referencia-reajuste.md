# Informes de referencia: haber de la caja, reajuste, ajuste y diferencias

Análisis de cuatro informes de ejemplo de un programa comercial que usan los previsionalistas (BlueCorp), hechos sobre el
caso dorado **CD-001** (el mismo PRPA anonimizado de la carpeta privada de casos dorados). El responsable los entregó el
10/12/2026 con los datos personales tachados. Los PDF **no están en el repo**: acá se resume con palabras propias qué
calcula cada uno, con qué datos externos y qué pudimos reproducir. Las fuentes oficiales de esos datos están en
`fuentes-para-reajuste.md`; las dudas de criterio, en `preguntas-previsionalista.md` (prefijo REA-).

## Los cuatro informes, en el orden en que se usan

| Informe | Qué responde | Resultado en CD-001 |
|---|---|---|
| **Haber Caja** ("PRUEBA") | ¿Cuánto da el haber calculado como ANSES? (promedio con el índice oficial, PBU, PC, PAP y movilidad) | Haber puro 01/2026: [dato del caso privado]. Al pago 11/2026: 4.184.272,15 |
| **Haber Reajustado** | ¿Cuánto daría con otro índice para las remuneraciones y sin los topes discutidos? | Haber puro 01/2026: [dato del caso privado] (**menor** que el de la caja) |
| **Ajuste** (resumen) | Comparación de los dos en una hoja, con el porcentaje de quita de cada tope ("confiscatoriedad") | Sin diferencias al pago en 11/2026: los dos llegan al haber máximo |
| **Diferencias** | Retroactivo mes a mes (reclamado − percibido), descuentos e intereses | Capital [dato del caso privado] + intereses [dato del caso privado] = [dato del caso privado] al 31/10/2026 |

### 1. Haber Caja

Repite el cálculo de ANSES:

1. **Promedio** de las 120 remuneraciones actualizadas con el índice oficial (R009 y R011, ADR 0024). Da [dato del caso privado],
   9 centavos más que ANSES ([dato del caso privado]) porque usa otro tope (ver `indices-de-actualizacion.md`).
2. **PBU**: la del mes, de la tabla oficial (R010). 01/2026: 159.788,50.
3. **PC** = 1,5 % × años con aportes antes de 07/1994 (hasta 35) × promedio. Acá, con los años del caso.
   Se controla contra el tope del art. 26 Ley 24.241.
4. **PAP** = 1,5 % × años con aportes desde 07/1994 × promedio. Acá, con los años del caso.
5. **Movilidad** mes a mes: PC y PAP se multiplican por el aumento del mes (R010). La PBU se toma de la tabla.
6. **Zona austral**: 40 % del haber puro (coeficiente 1,40, Ley 19.485 art. 1).
7. **Haber máximo**: el de la tabla × 1,4 cuando hay zona austral. El excedente se descuenta (art. 9 inc. 3 Ley 24.463).
8. **Obra social (INSSJP)**: 3 % hasta el haber mínimo y 6 % sobre el resto del haber al pago (Ley 19.032 art. 8 inc. a).

**Lo reprodujimos con los datos que ya tiene el programa.** Usamos `valores-mensuales.csv` (R010), partimos de PBU, PC y
PAP de 01/2026 y aplicamos los pasos 5 a 8. El total al pago coincide **al centavo** en los 11 meses de 2026
(datos en la carpeta privada). El haber puro difiere en 1 centavo en algunos meses: BlueCorp
redondea el haber puro completo y nosotros cada componente.

**Diferencias con lo que liquidó ANSES** (sección "liquidación" del PRPA de CD-001), para la ficha R005:

| Concepto 01/2026 | ANSES (PRPA) | BlueCorp | Por qué |
|---|---|---|---|
| PC | [dato del caso privado] | [dato del caso privado] | Promedio 9 centavos distinto |
| PAP | [dato del caso privado] | [dato del caso privado] | Ídem. Además, ANSES **trunca** a centavos (la cuenta da 3 decimales y ANSES corta el último) |
| Zona austral | 940.181,48 | [dato del caso privado] | ANSES calcula el 40 % sobre el haber **limitado al máximo** (2.350.453,70); BlueCorp, sobre el haber puro completo |
| Desc. art. 9 inc. 3 | [dato del caso privado] | [dato del caso privado] | Consecuencia de la fila anterior |
| Obra social | [dato del caso privado] | [dato del caso privado] | No pudimos reproducir la base de ANSES (pregunta REA-10) |
| **Total** | [dato del caso privado] | (01/2026 se paga proporcional) | |

Al pago, los dos llegan al mismo haber máximo, pero el **descuento de obra social cambia**. Para "llegar al mismo número de
ANSES" el programa tiene que seguir a ANSES, no a BlueCorp, en zona austral y truncado.

### 2. Haber Reajustado

Es el cálculo para el juicio. Cambia tres cosas:

- **Índice de las remuneraciones**: encadena tres índices. Hasta 02/2009, salario básico de la industria y la construcción
  (ISBIC/IPI, del INDEC). Desde 03/2009 hasta 12/2019, solo los aumentos de movilidad de ANSES. Desde 01/2020, RIPTE.
  Muestra el coeficiente de cada mes: 12/2015 = 108,672633, contra 111,45 del índice oficial.
- **Sin tope** a la remuneración actualizada. El informe lo llama "Res. 6/2009 y 3/2021 SSS".
  Con tope, el promedio da [dato del caso privado]; sin tope, [dato del caso privado].
- **PBU reajustada** (criterio "Marinati"): actualiza el MOPRE desde 1995 con otra cadena de índices. Solo la reemplaza si
  la diferencia supera el 15 %. En CD-001 no llega al 15 % y no se aplica.

En CD-001 el reajuste da **menos** que la caja, porque RIPTE creció menos que el índice oficial entre 2020 y 2025. Esto
es importante para el abogado: el programa tiene que mostrar los dos y dejar elegir, nunca decidir solo.

Movilidad del reajustado: la misma de ANSES, pero sin el tope del art. 9 inc. 3 ("Haber al pago" 01/2026 = [dato del caso privado],
por encima del máximo de 3.290.635,18).

### 3. Ajuste (hoja de resumen)

Una carilla con los parámetros elegidos (índices y fechas de cada tramo, topes liberados, criterio de confiscatoriedad,
movilidad, mínimo del 82 % del SMVM, obra social) y una frase por resultado, con el porcentaje de quita de cada tope.
Ejemplo: "el tope a la remuneración actualizada quita $ X, un Y %". Cada frase cita el cuadro de un anexo de
donde sale el número.

Es el formato que el responsable pidió imitar para el informe impreso (ADR 0024, ajuste 4).

### 4. Diferencias (retroactivo e intereses)

Por cada mes desde la solicitud ([fecha del caso privado]) hasta la fecha de cierre (31/10/2026):

1. Haber percibido (el de la caja, al pago) y haber reclamado (el reajustado). La diferencia, en importe y en %.
2. **Tope art. 9 inc. 3 con el criterio del 15 %**: si la diferencia con el tope es menor al 15 % del haber reclamado, se
   aplica el tope y se descuenta. En CD-001 la quita es menor al 15 % desde el segundo mes, así que no queda retroactivo
   desde febrero.
3. Proporcional de días el primer mes (meses de 30 días), SAC proporcional y descuento de obra social sobre la diferencia
   (6 %).
4. **Intereses** con la tasa pasiva para uso de la justicia del BCRA (Comunicación 14290) hasta la fecha de cierre.
5. Pagos a cuenta ingresados (en el ejemplo, ninguno) y la tabla de índices usados, con la fecha hasta la que están
   publicados.

## Datos externos que necesitan

Lo que el programa **ya tiene** (con fuente oficial y pruebas):

- Índice de actualización de remuneraciones de ANSES, mensual desde 1970 (R011, `indices-de-actualizacion.csv`).
- Movilidad, haber mínimo y máximo, PBU y bases imponibles por mes, desde 07/2024 (R010, `valores-mensuales.csv`).
- Para el reajuste (R014), en `series-para-reajuste/`: movilidad de ANSES 03/2009–06/2024, RIPTE mensual e ISBIC.
- Tasa pasiva del BCRA (Com. 14290), diaria desde 1991, con carga automática (R016, `tasa-pasiva-bcra.csv`).

Lo que **falta** (fuentes en `fuentes-para-reajuste.md`; actualizado el 12/12/2026):

| Dato | Para qué | Espera |
|---|---|---|
| MOPRE, PBU e índice de salarios del INDEC 1995–2006 | PBU reajustada ("Marinati") | REA-3, REA-7 y REA-9 |
| SMVM por mes | Mínimo del 82 % en el reclamado | Que un abogado lo pida |
| Haber mínimo y máximo, PBU y bases antes de 07/2024 | Casos con cese anterior | Que un abogado lo pida (ficha R010, Vigencia) |
| Movilidad de 03/2020 y 04–06/2024 | Filas dudosas de la serie de movilidad | REA-14 y REA-15 |

## Qué sigue (propuesta, en el orden del ADR 0024)

**12/12/2026:** la investigación de lo que falta para un reajuste completo (aguinaldo, autónomos, pagos a cuenta,
prescripción, PBU reajustada, 82 % del SMVM, pensión derivada, ejecución de sentencia) y el plan por bloques están en
`investigacion-reajuste/README.md`.

**Estado al 12/12/2026:** los pasos 2 a 6 están programados (R012 a R016, hoja de resumen, Excel del cálculo y carga
automática); el 1 (R005) espera las respuestas del abogado. Lo pendiente de cada uno está en `hoja-reunion-v0.5.md`.

1. **R005 – Haber inicial (PBU, PC, PAP)** con zona austral, art. 9 inc. 3 y obra social como liquida ANSES. Objetivo:
   [dato del caso privado] de CD-001 al centavo. Antes hay que contestar la pregunta de obra social.
2. **Movilidad y haber al pago mes a mes** con R010, reproduciendo el "Haber Caja" de BlueCorp. Ya verificado a mano.
3. **Pantalla e informe impreso** al estilo de estos informes: parámetros arriba, resultados con cita al cuadro y anexos
   numerados.
4. **Reajuste**: fichas nuevas por cada índice alternativo y criterio (cadena ISBIC → movilidad → RIPTE, tope liberado,
   PBU "Marinati"), con el abogado eligiendo cada parámetro.
5. **Diferencias e intereses**: ficha nueva con tasa pasiva, criterio del 15 % del art. 9 inc. 3, SAC y pagos a cuenta.
6. **Carga automática** de cada serie nueva (ADR 0024, ajuste 3), con el mismo control contra la fuente oficial.

Los criterios judiciales (qué índice, qué tope se libera, el 15 %) **los decide el abogado**. El programa solo los ofrece
como opciones con la norma o el fallo citado (regla 5 de CLAUDE.md).
