# 0026 — Aguinaldo, prescripción y pagos a cuenta del retroactivo

- **Estado:** **Aceptada** por la IA con evidencia (ADR 0010), 2026-12-12, sobre la propuesta del arquitecto de software.
  Es un cambio interno del motor (sin proyectos, paquetes ni persistencia nuevos). Se avisa al responsable porque cambia
  lo que suma el retroactivo. Evidencia: los casos de R015 a R019 en verde, el invariante "con todo apagado el
  retroactivo es igual a R015" y el test de arquitectura de `NetoDelMes`.
- **Fecha:** 2026-12-12
- **Relacionados:** fichas R015 (diferencias) y R016 (intereses), fichas nuevas R017, R018 y R019 · ADR 0008
  (orquestador simple), ADR 0024 ("el abogado elige"), ADR 0025 (criterios precargados) · investigación
  `docs/conocimiento/investigacion-reajuste/retroactivo-aguinaldo-y-descuentos.md` (secciones 1, 2 y 4) · preguntas
  REA-10, REA-11, REA-17 y REA-18
- **Modifica:** `docs/arquitectura.md` (mapa: armado del retroactivo)

## Contexto

Hoy el retroactivo es solo la suma de los netos de R015, con intereses de R016. El informe de referencia de CD-001
además muestra aguinaldo proporcional y una sección de pagos a cuenta, y la investigación encontró norma para el
aguinaldo (Ley 24.241, art. 31) y la prescripción (Ley 18.037, art. 82; Ley 24.241, art. 14 inc. e). Se suman tres
reglas, todas con opciones que elige el abogado y **apagadas por defecto**, para que la precarga del ADR 0025 siga
dando lo mismo que el informe de referencia:

- **R017 Aguinaldo** (art. 31): por cada semestre cuyo mes de devengamiento (06 o 12) está en el cuadro.
- **R018 Prescripción** (art. 82): límite = fecha del reclamo administrativo − 2 años.
- **R019 Pagos a cuenta:** lista que carga el abogado, imputada al mes devengado o al total al cierre.

Se cumple el disparador "combinar reglas" de `docs/arquitectura.md`: hay que juntar cuatro reglas en una sola lista
para los intereses. Igual que en el ADR 0008, la respuesta es **código C# directo**, no un motor de reglas.

## Opciones

| | Opción | Pros | Contras | Costo |
|-|--------|------|---------|-------|
| A | **La Web junta las reglas** (`Detalle/` arma la lista para R016) | Nada nuevo en el motor | Lógica de negocio en la interfaz (rompe un principio verificado); el orden y los redondeos quedan fuera de los tests del motor | Bajo, pero se paga después |
| B | **Tres reglas + un armador en el motor**, y la prescripción se aplica **adentro de R015** (recomendada) | Un solo lugar para truncar y descontar obra social; el armador es chico y probable; la Web sigue sin calcular | R015 cambia su contrato (un dato opcional más) | Medio |
| C | Tres reglas + un armador que **también** aplica la prescripción con una fracción sobre el neto de R015 (la propuesta inicial) | R015 no cambia | Doble truncado (proporcional de la solicitud × fracción de la prescripción) y la obra social se recalcula fuera de R015: la misma regla en dos lugares | Medio |

## Decisión (opción B)

### Orden del cálculo

```
R018 (si se eligió) ─► R015 (con la prescripción) ─► ArmadoDelRetroactivo: R015 + R017 + R019 ─► R016
```

El armador **recibe** el resultado de R015 (que ya se muestra en su propio cuadro); no lo vuelve a calcular.

### Motor (`src/PrevisionAR.Motor/Haber/`), clases estáticas puras

| Archivo | Regla | Firma de ejemplo |
|---------|-------|------------------|
| `PrescripcionDelRetroactivo.cs` | R018 | `ResultadoDePrescripcion Calcular(DatosDePrescripcion d)`; `DatosDePrescripcion(DateOnly FechaDelReclamo, CriterioDelMesDelLimite MesDelLimite)`; `ResultadoDePrescripcion(DateOnly Limite, CriterioDelMesDelLimite MesDelLimite, IReadOnlyList<string> AValidar)` con `Regla` y `int? DiasExigibles(int anio, int mes)` (0 = prescripto, null = completo, 1..30 = proporcional) |
| `AguinaldoDelRetroactivo.cs` | R017 | `ResultadoDelAguinaldo Calcular(DatosDelAguinaldo d)`; `DatosDelAguinaldo(IReadOnlyList<DiferenciaDelMes> Meses, DateOnly Alta, BaseDelAguinaldo Base, FraccionDelSemestre Fraccion, decimal? PorcentajeDeObraSocial, ResultadoDePrescripcion? Prescripcion)` → una `AguinaldoDelSemestre` por semestre (base percibida y reclamada, fracción como numerador/denominador, SAC percibido, SAC reclamado, diferencia, obra social, neto, `Prescripto`) |
| `PagosACuenta.cs` | R019 | `ResultadoDePagosACuenta Calcular(DatosDePagosACuenta d)`; `PagoACuenta(int Anio, int Mes, decimal Importe, string Concepto)`; `DatosDePagosACuenta(IReadOnlyList<PagoACuenta> Pagos, ImputacionDelPago Imputacion)`. Valida (importe > 0, mes válido, concepto no vacío) y devuelve las líneas con su tipo |
| `ArmadoDelRetroactivo.cs` | combina | `ResultadoDelRetroactivo Armar(DatosDelRetroactivo d)`; `DatosDelRetroactivo(ResultadoDeDiferencias Diferencias, ResultadoDelAguinaldo? Aguinaldo, ResultadoDePagosACuenta? Pagos)`; `ResultadoDelRetroactivo(IReadOnlyList<NetoDelMes> Lineas, decimal Capital, IReadOnlyList<string> ReglasAplicadas)` |

Enums nuevos (con `switch` exhaustivo y error, como `CriterioDelHaberMaximo`). Nombres como quedaron en el código:
`BaseDelAguinaldo { HaberDelMesDePago, MayorHaberDelSemestre }`, `ProporcionalDelAguinaldo { MesesDe30Dias, DiasCorridos }`,
`MesDeCorteDeLaPrescripcion { Completo, Proporcional }`, `ImputacionDelPago { ConInteresesDesdeElMesDelPago,
AlCierreSinIntereses }` y `ConceptoDelRetroactivo` (abajo). En las firmas de la tabla, `FraccionDelSemestre` se llama
`ProporcionalDelAguinaldo` y `CriterioDelMesDelLimite`, `MesDeCorteDeLaPrescripcion`.

### Cambios en R015 (`DiferenciasDeHaberes`)

- `DatosDeDiferencias` suma `ResultadoDePrescripcion? Prescripcion { get; init; }` (sin ella, igual que hoy).
- Días pagados de cada mes = el menor entre el proporcional de la solicitud y `Prescripcion.DiasExigibles(...)`; se
  trunca **una sola vez** sobre la diferencia completa, y la obra social sigue en el mismo lugar.
- `DiferenciaDelMes` suma `bool Prescripto` (el mes queda en el cuadro con 0, para que se vea por qué).
- Se hace público `DiferenciasDeHaberes.ObraSocial(decimal aPagar, decimal? porcentaje)`: R017 lo usa en vez de copiar
  la fórmula (un solo lugar para el "% parejo" de REA-10).

### Cambios en R016 (`InteresesDelRetroactivo`)

- `NetoDelMes(int Anio, int Mes, decimal Neto, ConceptoDelRetroactivo Concepto = ConceptoDelRetroactivo.HaberDelMes)`.
  `ConceptoDelRetroactivo { HaberDelMes, Aguinaldo, PagoACuentaAlMes, PagoACuentaAlCierre }`. **Un enum, no un texto**:
  el comportamiento nunca depende de comparar cadenas; el texto para pantalla y planilla sale de un `switch`.
- Meses en orden no decreciente; se rechaza la misma pareja (mes, concepto) repetida.
- `PagoACuentaAlMes`: gana intereses aunque sea negativo (es lo que lo descuenta con su interés desde ese mes).
  `PagoACuentaAlCierre`: 0 de intereses con su motivo, pero entra en el capital, así el `Total` de R016 ya es el
  total de la liquidación y nadie resta afuera. El resto sigue con la regla de hoy (≤ 0 no gana, REA-18).
- `InteresesDelMes` suma el `Concepto`.

### Web (`src/PrevisionAR.Web/Detalle/`, puro)

- `DatosDeLasDiferenciasEnEdicion` suma: aguinaldo (sí/no, base, fracción), prescripción (sí/no, fecha del reclamo,
  mes del límite), pagos a cuenta (lista de filas en edición e imputación). Las opciones nuevas arrancan **apagadas
  (`false`), no vacías**: no entran en `FaltaElegir`. `Copia()` copia la lista de pagos fila por fila (hoy es
  `MemberwiseClone`, que compartiría la lista).
- `CriteriosPrecargados.SonLosDeLasDiferencias` tiene en cuenta las opciones nuevas: si el abogado prende una, el
  aviso de criterios precargados desaparece.
- `DiferenciasDelReajuste.Calcular` llama R018 → R015 → R017 → R019 → `ArmadoDelRetroactivo`; `DiferenciasCalculadas`
  suma `ResultadoDelRetroactivo Retroactivo` (y su aguinaldo y pagos, para los cuadros). `InteresesDelReajuste` pasa
  `Retroactivo.Lineas` a R016 tal cual.
- `ResumenDelCaso.DeLasDiferencias`, `CalculoEnPlanilla` (hojas "Aguinaldo" y "Pagos a cuenta"; la de intereses suma
  la columna Concepto) y `HaberReclamado.razor` usan `Retroactivo.Capital`. La pantalla nueva pasa antes por el agente
  `disenador-ux-ui`.
- Nada se guarda en el archivo de caso (como hoy las diferencias). Los pagos cargados viven en
  `MemoriaDeLaPantalla`.

## Cómo se prueba

- Cada ficha (R017, R018, R019) con sus casos y criterios (`Motor.Tests/Haber/`), con trazabilidad al pasar a
  "implementada". R015 y R016 suman casos por los cambios (prescripción adentro de R015; concepto y pagos en R016).
- `ArmadoDelRetroactivoTests`: orden de las líneas, `Capital` = suma de las líneas, y con todo apagado las líneas son
  exactamente los netos de R015 con concepto `HaberDelMes`.
- **Invariante** (`Invariantes/`, semilla fija): con R017, R018 y R019 apagados, capital, intereses y total son
  idénticos a los de hoy. Caso de CD-001 en `Web.Tests`: con la precarga del ADR 0025 (aguinaldo apagado) y con el
  aguinaldo prendido sigue dando [dato del caso privado] de capital.
- **Revisión (12/12/2026):** la precarga del aguinaldo quedó apagada, como dice el Contexto: el informe de CD-001 no
  permite saber qué base ni qué proporcional usa. R015 devuelve también la prescripción aplicada y lo prescripto en
  pesos, y el armado suma R018 a `ReglasAplicadas`.
- `Web.Tests`: `Copia()` no comparte la lista de pagos; el aviso de precarga se apaga al prender una opción.

## Tests de arquitectura

Ya cubren lo nuevo sin cambios: `Motor_TiposResultado_IndicanLaReglaQueLosProdujo` (los `Resultado*` nuevos llevan
`Regla`; `ResultadoDelRetroactivo` lleva `ReglasAplicadas`), `CatalogoDeFichasTests` (agregar R017–R019 a `Reglas`,
al catálogo y a `docs/normativa/` con el mismo título), `ReglasDelHaber_SoloLaMovilidadUsaLaTablaDeValoresMensuales`
(ninguna regla nueva usa la tabla) y `CodigoPuroDeLaWebTests` (todo vive en `Detalle/`).

Se agrega uno: **`NetoDelMes` solo se construye en `Motor/Haber/ArmadoDelRetroactivo.cs`** (fuera de los tests). Así
los intereses siempre reciben la lista armada y nadie arma una lista paralela en la Web que se salte el aguinaldo, la
prescripción o los pagos.

## Consecuencias

- R015 y R016 cambian de contrato con valores por defecto: los llamados actuales no cambian de resultado.
- Las convenciones sin norma quedan A VALIDAR con su pregunta: base y fracción del aguinaldo (REA-11), aguinaldo del
  reclamado con o sin tope, obra social pareja sobre el aguinaldo (REA-10), mes del límite, aguinaldo prescripto, cómo
  se imputan los pagos (preguntas propuestas 1 a 9 de la investigación; se pasan a `preguntas-previsionalista.md`).
- Los pagos cargados se pierden al cerrar el programa hasta que el archivo de caso guarde las diferencias (issue
  aparte si los abogados lo piden).
- El aguinaldo sobre la base del reclamado usa el `Reclamado` de R015 (con el criterio del haber máximo ya aplicado),
  no el haber sin tope: lo dice la ficha R017 y queda A VALIDAR.
