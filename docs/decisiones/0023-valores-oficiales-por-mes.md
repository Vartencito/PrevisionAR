# 0023 — Valores oficiales por mes (haber mínimo, máximo, PBU y bases imponibles)

- **Estado:** Aceptada (responsable, 2026-12-09: aprobó las seis recomendaciones). Propuesta por el arquitecto de software.
  PR 1 (ficha, datos y carga) y PR 2 (sugerencias en la pantalla) implementados
- **Fecha:** 2026-12-09
- **Relacionados:** issue #33 · fichas R005 (haber inicial), R007 (control del detalle), R009 (promedio de las 120
  remuneraciones) · ADR 0006 (arquitectura por disparadores), ADR 0010 (revisiones delegadas), ADR 0011 (lo que viene
  de afuera lo acepta el abogado), ADR 0015 (actualizaciones automáticas), ADR 0022 (`Planillas/LectorDeCsv`)
- **Modifica:** `docs/arquitectura.md` (fila "Series oficiales que se publican seguido" pasa a "Propuesta: ADR 0023")

## Contexto

En la pantalla "Control del detalle del beneficio" el abogado tipea hoy dos valores oficiales que el programa podría
conocer:

| Campo | Ficha | Qué valor es | Hoy |
|-------|-------|--------------|-----|
| Haber mínimo a la solicitud | R007 (tope de la PC: 0,208 haberes mínimos por año, Res. SSS 6/2009, art. 14) | El haber mínimo que fijó ANSES para el mes de la solicitud | Lo tipea el abogado; sin él no se controla el tope |
| Tope (base imponible máxima) | R009 (Res. SSS 6/2009, art. 14) | La base imponible máxima de un mes. **Qué mes (cese o solicitud) es la pregunta abierta R009-2** | Lo tipea el abogado; sin él no se aplica tope |

Desde la movilidad mensual (Ley 24.241, art. 32, según Decreto 274/2024), ANSES publica **una resolución por mes** con
la movilidad, el haber mínimo, el haber máximo, la PBU y las bases imponibles mínima y máxima (ejemplo verificado:
Res. ANSES 304/2026, noviembre 2026, en R005). Son cinco números por mes, siempre los mismos cinco.

Aparte, la Subsecretaría de Seguridad Social publica **cada trimestre** los índices de actualización de remuneraciones
(Disposiciones SSSS, con un anexo de coeficientes). R009 no los necesita: el PRPA ya trae el importe actualizado.

Condiciones fijas: el Motor no lee archivos, no tiene reloj ni dependencias y es determinístico (CLAUDE.md, reglas 3
y 4); no se inventa normativa (regla 1): un mes que no está publicado **no se supone**; la IA no decide criterios
jurídicos (regla 5): R009-2 sigue abierta.

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| **Series oficiales que se publican seguido** | **Sí** | Es exactamente este caso: valores que cambian todos los meses, publicados por ANSES. La tabla prevé que "la Web las carga y se las pasa al Motor como objeto" y que el Motor nunca lee archivos |
| Constantes con vigencia (`Vigencias<T>`) | **No** | Ese disparador es para constantes **de la ley** con dos o tres valores por fecha (por ejemplo, PAP 0,85 % o 1,5 %). Acá son cientos de valores que llegan todos los meses: es una serie de datos, no una constante. Se sigue esperando su propio disparador |
| Capa de aplicación | No | Dos sugerencias en una pantalla no son casos de uso con varios pasos |
| Acceso a internet | No, con la recomendación | Los datos viajan dentro del programa; solo la opción C de la decisión 1 lo dispararía |
| Dependencia nueva | No | Se lee con `LectorDeCsv` (ADR 0022), que ya existe |

Conclusión: se cumple un disparador, y alcanza con **dos carpetas nuevas** (una en el Motor, una en la Web) y un
archivo de datos. Ningún proyecto, paquete ni interfaz nueva.

## Alcance de esta entrega

1. **Tabla de valores mensuales**: por mes, movilidad, haber mínimo, haber máximo, PBU, base imponible mínima y máxima,
   con la norma y el link a la fuente oficial. Desde la primera resolución mensual (al menos 07/2024) hasta la última
   publicada. Los meses anteriores (movilidad trimestral o semestral) pueden venir después **con el mismo formato**.
2. **Dos sugerencias editables** en "Control del detalle": haber mínimo (R007) y base imponible máxima (R009). Ninguna
   entra al cálculo sin un clic del abogado.
3. **Índices trimestrales: previstos, no implementados** (sección final).

**Ajuste respecto del pedido original:** sumé la **movilidad** del mes como columna (un número más por resolución). No
se usa para calcular nada; sirve para un test de coherencia que detecta errores de tipeo al transcribir (decisión 4).
Y propongo una **ficha corta R010** para la búsqueda del valor del mes, porque "sin ficha no hay código" (regla 2) y
porque la regla "un mes no publicado no se supone" tiene que estar escrita y probada.

## Decisión 1 — Dónde viven los datos

| Opción | Pros | Contras | Costo |
|--------|------|---------|-------|
| A. Tabla escrita en C# dentro del Motor (como `RegimenesDeReferencia`) | Lo más directo: sin lectura de archivo, el compilador revisa los tipos | Contradice lo previsto en `arquitectura.md` (las series se cargan **afuera** del Motor). Cada mes se toca código del Motor para cambiar datos. Con los índices trimestrales (cientos de coeficientes por disposición) se vuelve inmanejable. Una persona no la puede abrir en Excel para compararla con el Boletín Oficial | Bajo hoy, alto después |
| **B. Archivo CSV dentro del programa (recurso embebido de la Web)** | Datos separados del código: el cambio mensual es **una línea** en un archivo que se lee como tabla. Se abre en Excel para revisarlo. Viaja con el programa y llega con la actualización automática (ADR 0015), sin red nueva. Se lee con `LectorDeCsv`, que ya existe. Un test lo valida en el CI: un archivo mal cargado nunca llega a un abogado | Unas 60 líneas para pasar el texto a la tabla. Datos nuevos = versión nueva del programa (una por mes, como mucho) | Bajo |
| C. Archivo de datos descargado aparte (por ejemplo, desde GitHub), sin esperar una versión | Datos al día aunque no salga una versión | Una conexión nueva para mantener y proteger (servidores, huella, qué pasa sin internet), y dos versiones que combinar: la del programa y la de los datos. Las versiones ya se actualizan solas | Medio-alto |

**Recomendación: B.** El archivo es `src/PrevisionAR.Web/ValoresOficiales/valores-mensuales.csv`, marcado como
`EmbeddedResource` en el `.csproj` de la Web (así no se puede borrar ni editar en la PC del abogado, y no hay lectura
de disco: el test `AccesoADisco_FueraDeGuardado_NoAparece` sigue pasando). Si un día las resoluciones salen más rápido
que las versiones, o los abogados piden datos al día sin actualizar, se reevalúa C con otro ADR.

### Formato del archivo

Una fila **por mes, siempre** (también cuando, antes de 2024, una resolución valía para tres o seis meses: se repite la
fila con la misma norma). Así la validación es "meses seguidos" y la búsqueda es directa.

```
mes;movilidad;haber_minimo;haber_maximo;pbu;base_imponible_minima;base_imponible_maxima;norma;fuente
2026-11;1.93;444158.46;2988765.82;203182.22;149592.45;4861685.38;Res. ANSES 304/2026;https://www.argentina.gob.ar/normativa/nacional/norma-431696/texto
```

- Separador `;`, UTF-8, mes `aaaa-mm`, importes con **punto decimal y sin separador de miles** (formato fijo de
  máquina: no depende de la configuración regional; el archivo no se edita a mano en Excel, se revisa).
- `movilidad` en porcentaje, tal como lo publica la resolución.
- `norma` obligatoria (cómo la cita la pantalla); `fuente` obligatoria, solo `https` de `boletinoficial.gob.ar`,
  `argentina.gob.ar` o `infoleg.gob.ar` (test).
- La base imponible de la resolución es la del **período devengado** de ese mes; el haber mínimo, máximo y PBU, los del
  **haber** de ese mes. La ficha R010 lo explica; en el archivo son la misma fila porque salen de la misma resolución.

## Decisión 2 — Qué tipos van en el Motor

| Opción | Pros | Contras | Costo |
|--------|------|---------|-------|
| A. `Vigencias<T>` genérico (filas desde-hasta con un valor) | Una pieza para todo lo que cambia con la fecha | Hoy hay una sola serie y su forma (cinco importes por mes) no se parece a la de los índices trimestrales (un coeficiente por mes devengado, elegido por fecha de cese). Un genérico con un solo uso es abstracción sin caso (YAGNI) y es más difícil de leer para una IA sin memoria | Medio |
| **B. Tipos concretos: `ValoresDelMes` y `TablaDeValoresMensuales`** | Nombres del dominio, una sola forma de buscar, la regla "no se supone un mes" en un solo lugar. Los usa la Web hoy y R005 mañana sin moverlos | Si aparece una segunda serie con la misma forma, se extrae lo común en ese momento | Bajo |
| C. Todo en la Web, sin tipos en el Motor | Nada cambia en el Motor | La regla "sin huecos, sin repetidos, un mes no publicado no se supone" quedaría en la capa de pantalla, lejos de los tests del Motor; R005 (que va a usar la PBU y el haber mínimo dentro del cálculo) tendría que moverla | Bajo hoy, mudanza después |

**Recomendación: B.** Los tipos son datos puros con su validación: el Motor sigue sin leer nada; recibe la tabla ya
armada. **En esta entrega ninguna regla del Motor (R007, R009) recibe la tabla**: siguen recibiendo el importe que
confirmó el abogado (`DetalleDelBeneficio.HaberMinimo`, `DatosDelPromedio.Tope`), sin cambios. La tabla la usa la Web
para sugerir. Cuando R005 la necesite para calcular, recibirá la tabla como parámetro y su resultado dirá la versión. **Nota del 12/12/2026:** la primera regla que calcula con la tabla es R013 (movilidad mes a mes, ADR 0024): la recibe como parámetro, usa el porcentaje de movilidad de cada mes y su resultado dice la versión de la tabla y la resolución de cada mes
de los datos (como prevé `arquitectura.md`), con su propia ficha.

Firmas orientativas (no son código definitivo):

```csharp
namespace PrevisionAR.Motor.ValoresOficiales;

/// <summary>Valores que fija ANSES para un mes en su resolución de movilidad (ficha R010). Importes en pesos.</summary>
public sealed record ValoresDelMes(
    int Anio, int Mes,
    decimal MovilidadPorcentaje,
    decimal HaberMinimo, decimal HaberMaximo, decimal Pbu,
    decimal BaseImponibleMinima, decimal BaseImponibleMaxima,
    string Norma, string Fuente)
{
    public string MesYAnio => $"{Mes:00}/{Anio}";
}

/// <summary>Resultado de buscar un mes: los valores, o por qué no hay (nunca las dos cosas). Lleva la regla R010.</summary>
public sealed record BusquedaDeValores(ValoresDelMes? Valores, string? Motivo)
{
    public string Regla => Reglas.ValoresMensuales;   // "R010"
}

/// <summary>
/// Tabla de valores mensuales, un mes por fila, sin huecos ni repetidos, en orden. La arma la Web desde su archivo;
/// el Motor no lee archivos. Un mes fuera de la tabla NO se completa con el más cercano (regla 1: no inventar).
/// </summary>
public sealed class TablaDeValoresMensuales
{
    /// <exception cref="TablaDeValoresInvalidaException">Mes repetido, hueco, desorden, norma o fuente vacía,
    /// importe cero o negativo, mínimo mayor que máximo.</exception>
    public TablaDeValoresMensuales(IReadOnlyList<ValoresDelMes> filas);

    public ValoresDelMes PrimerMes { get; }
    public ValoresDelMes UltimoMes { get; }

    /// <summary>"hasta 11/2026 (Res. ANSES 304/2026)": versión de los datos, para mostrar y para futuros resultados.</summary>
    public string Version { get; }

    public BusquedaDeValores Buscar(int anio, int mes);
    public BusquedaDeValores Buscar(DateOnly fecha);   // usa el año y el mes de la fecha
}
```

`Motivo` cuando falta el mes (textos fijos de la ficha R010):
- **Posterior al último:** "Los valores de 12/2026 todavía no están en esta versión del programa (tiene hasta 11/2026,
  Res. ANSES 304/2026). Busque si hay una actualización o cargue el valor de la resolución de ANSES."
- **Anterior al primero:** "Esta versión tiene valores desde 07/2024. Cargue el valor de la resolución de ANSES de ese
  mes."

Por construcción no hay huecos en el medio, así que esos son los únicos dos casos.

## Decisión 3 — Cómo se ofrece en la pantalla (sin decidir por el abogado)

| Opción | Pros | Contras |
|--------|------|---------|
| A. Completar el campo solo | Cero clics | Un campo que estaba vacío (sin control del tope) pasa a tener valor y **cambia el resultado** sin que el abogado lo haya mirado. Para R009 obliga a elegir cese o solicitud: decide R009-2 |
| **B. Sugerencia al lado del campo con un botón "Usar"** | Nada entra al cálculo sin un clic (mismo criterio que la importación, ADR 0011). Muestra la norma. Sirve igual para los dos campos. Para R009 permite mostrar **los dos meses** sin elegir | Un clic más |
| C. Solo pedir el mes y buscar | Neutral | Más lento; el abogado tiene que saber qué mes buscar sin ayuda |

**Recomendación: B, con un mismo patrón en los dos campos.** El campo sigue siendo editable; si el abogado lo cambia
después de "Usar", el valor es suyo.

**Ajuste del 12/12/2026 (pedido del responsable, ADR 0019):** al leer un PRPA, el bloque "Haber al pago y movilidad"
carga solo la PBU, el haber mínimo y el haber máximo del mes de la solicitud, y el control carga el haber mínimo. Es la
única excepción: cada importe queda en su campo con la misma cita que si se hubiera tocado "Usar", y el abogado lo cambia.

**R007 — haber mínimo.** Junto al campo, si hay fecha de solicitud desde el 01/03/2009 (antes no hay tope que
controlar, `ControlDelDetalle.InicioTopePc`):
> Haber mínimo de 11/2026: $ 444.158,46 (Res. ANSES 304/2026). [Usar]

Si el mes no está en la tabla, en lugar de la sugerencia va el `Motivo`. Si el abogado tocó "Usar" y después cambió la
fecha de solicitud a otro mes, un aviso dice que el haber mínimo cargado es de otro mes (no lo cambia solo).

**R009 — tope.** Se suma un campo **opcional "Fecha de cese"**, solo para sugerir (no va al Motor ni cambia R007).
Junto al campo del tope, sin valor por defecto:
> Base imponible máxima de 01/2026, mes de la solicitud: $ 3.823.372,95 (Res. ANSES 381/2025). [Usar]
> Base imponible máxima de 12/2025, mes del cese: $ … (Res. ANSES …). [Usar]
> Otro mes: [mm/aaaa] → $ … [Usar]
> Qué mes corresponde (cese o solicitud) es una pregunta abierta al previsionalista (R009-2).

Si los dos meses coinciden, una sola línea ("mes del cese y de la solicitud"). La pantalla **no** dice cuál
corresponde. También se ve el aviso de R009-6: en un PRPA real ANSES topeó con 15 centavos menos que el valor
publicado, así que con el valor oficial el promedio puede dar unos centavos más que el de ANSES. El programa no corrige
ese valor.

El informe imprimible de la pantalla, junto a cada importe que salió de una sugerencia sin cambios, cita la norma y el
mes ("Haber mínimo: $ 444.158,46 — Res. ANSES 304/2026, 11/2026"); si el abogado lo cambió, dice "cargado por el
abogado".

## Decisión 4 — Cómo se valida la tabla y cómo llega una actualización

**Validación en dos lugares, con la misma regla:**
- **Motor (`TablaDeValoresMensuales`)**: la regla de dominio. Mes válido (1 a 12, años 1900–2100 como
  `FechasAdmitidas`), orden creciente, cada mes una vez, sin huecos, norma y fuente no vacías, importes mayores que
  cero, haber mínimo ≤ haber máximo, base mínima ≤ base máxima. Si algo falla, excepción con el mes y el problema.
- **Web (`CargaDeValoresOficiales`)**: la lectura del texto. Columnas por título, números con punto decimal, mes
  `aaaa-mm`, fuente en la lista de dominios oficiales. Junta los problemas línea por línea (como ADR 0011) y recién
  arma la tabla si no hay ninguno.
- **CI**: un test de la Web carga **el archivo real embebido** y falla si tiene un solo problema. Un dato mal cargado
  no llega nunca a una versión publicada.
- **Coherencia con la movilidad (control de tipeo):** desde el segundo mes mensual, haber mínimo, máximo y PBU de un mes
  ≈ los del mes anterior × (1 + movilidad), con una tolerancia de unos pesos. Si falla, se revisa la fila contra la
  fuente; **nunca se ajusta el dato para que pase** (si la resolución dice otra cosa, se documenta la excepción en la
  ficha y en el test). No es una regla de cálculo: no se usa para completar nada.
- **Sin reloj:** ningún test compara contra la fecha de hoy (rompería el determinismo del CI). Que falte el mes en curso
  se ve en la pantalla con el `Motivo`, no en los tests.

**En el programa:** `Program.cs` carga la tabla una vez al arrancar y la registra como servicio (`ValoresOficialesCargados`:
tabla o problema). Si por algo no se pudiera leer, el programa abre igual, la pantalla no sugiere nada y lo dice, y el
registro de actividad anota un mensaje sin datos personales. Nunca impide usar el programa.

**Cómo llega una actualización (rutina mensual):**
1. ANSES publica la resolución del mes (suele salir a fin del mes anterior). Se abre un issue "Valores oficiales MM/AAAA".
2. El agente `investigador-previsional` lee la resolución en la fuente oficial y agrega **una fila** al CSV, con norma
   y link. No usa medios privados.
3. CI en verde (validación + coherencia). El agente `revisor-de-codigo` compara la fila con la fuente (revisión
   delegada, ADR 0010; el responsable no tiene que revisar cada número, salvo que prefiera hacerlo: ver preguntas).
4. Se publica una versión de parche; la actualización automática (ADR 0015) la lleva a los abogados.

La pantalla siempre muestra la versión de los datos ("Valores oficiales: hasta 11/2026"), así el abogado sabe qué tiene.

## Dónde vive cada cosa

```
src/PrevisionAR.Motor/
  ValoresOficiales/                       NUEVO. Puro, como todo el Motor.
    ValoresDelMes.cs                      Un mes de la resolución de movilidad.
    TablaDeValoresMensuales.cs            Validación, Version, Buscar (+ BusquedaDeValores).
    TablaDeValoresInvalidaException.cs
    (futuro: SerieDeIndices.cs, índices trimestrales; ver abajo)
  Reglas.cs                               + ValoresMensuales = "R010".
src/PrevisionAR.Web/
  ValoresOficiales/                       NUEVO. Puro: sin disco, red, Blazor ni base.
    valores-mensuales.csv                 Los datos (EmbeddedResource). El único lugar con estos valores.
    CargaDeValoresOficiales.cs            Texto del CSV → TablaDeValoresMensuales o problemas por línea (usa Planillas/LectorDeCsv).
                                          + DelPrograma(): lee el recurso embebido y llama a lo anterior.
  Detalle/
    SugerenciasDeValoresOficiales.cs      NUEVO, puro. Tabla + fechas → sugerencias (etiqueta, mes, importe, norma) o motivo.
                                          Aquí, y no en el .razor, para probarlo sin pantalla.
    DetalleEnEdicion.cs                   + FechaDeCese (opcional, solo para sugerir; no va al Motor).
  Components/Pages/ControlDelDetalle.razor  Muestra las sugerencias y los botones "Usar". No calcula.
  Registro/MensajesDelRegistro.cs         + "No se pudieron leer los valores oficiales" (sin datos).
  Program.cs                              Carga una vez y registra el servicio.
docs/normativa/R010-valores-mensuales-de-movilidad.md   NUEVA ficha (vía /nueva-ficha).
```

**Por qué `ValoresOficiales/` en los dos proyectos:** el nombre dice qué hay adentro y es el lugar obvio para los
índices trimestrales. No va en `Planillas/` (eso es exportar e importar casos) ni en `Detalle/` (los valores servirán
a otras pantallas y a R005).

**Sin interfaces (puertos):** hay una sola fuente de datos y nada que reemplazar. La Web arma la tabla y la pasa como
objeto; si algún día hay una segunda fuente (opción C de la decisión 1), recién ahí se piensa un puerto.

## Cómo se prueba

Todo con xUnit, sin disco ni red, nombres `Metodo_Escenario_ResultadoEsperado`.

- **Motor (`tests/PrevisionAR.Motor.Tests/ValoresOficiales/`)**: con filas ficticias escritas en el test. Un test por
  cada validación (repetido, hueco, desorden, norma vacía, importe cero, mínimo mayor que máximo); `Buscar` en el primer
  mes, el último, el anterior al primero y el posterior al último (con el texto del motivo); `Buscar(DateOnly)` el día 1
  y el último día del mes; `Version`; la regla R010 en el resultado. Casos de la ficha R010 copiados tal cual.
- **Web (`tests/PrevisionAR.Web.Tests/ValoresOficiales/`)**: lectura de un CSV de ejemplo (columnas desordenadas,
  coma decimal rechazada con mensaje, fuente fuera de la lista rechazada, línea mala informada con su número); **el
  archivo real embebido carga sin problemas**; valores conocidos de fuente oficial: 11/2026 haber mínimo
  $ 444.158,46, haber máximo $ 2.988.765,82, PBU $ 203.182,22, base máxima $ 4.861.685,38 (Res. ANSES 304/2026, ya en
  R005) y 01/2026 base máxima $ 3.823.372,95 (Res. ANSES 381/2025, ya en R009); test de coherencia con la movilidad.
- **Sugerencias (`Detalle/SugerenciasDeValoresOficialesTests`)**: solicitud con mes en la tabla → una sugerencia con
  norma; mes posterior → motivo, sin importe; solicitud anterior al 01/03/2009 → sin sugerencia de haber mínimo; cese y
  solicitud en meses distintos → dos sugerencias de tope, **ninguna marcada como la correcta**; mismo mes → una.
- **Prueba manual (para el responsable):** abrir "Control del detalle", poner fecha de solicitud 15/11/2026: aparece
  "Haber mínimo de 11/2026: $ 444.158,46 (Res. ANSES 304/2026)"; tocar "Usar" y calcular: el informe cita la norma.
  Cambiar la fecha a un mes posterior al último cargado: aparece el aviso y no se completa nada. En el bloque de R009,
  poner una fecha de cese de otro mes: aparecen las dos sugerencias del tope, sin que el programa elija.

### Tests de arquitectura que se agregan o cambian

| Test | Dónde | Qué controla | Por qué |
|------|-------|--------------|---------|
| El Motor no lee recursos embebidos | `CodigoDelMotorTests` (patrón nuevo `GetManifestResourceStream\|Assembly\.`) | Que nadie "resuelva" los datos metiendo el CSV dentro del Motor | Regla 3: el Motor recibe todo como parámetro |
| El `.csproj` del Motor no incluye archivos de datos | `ReglasDeArquitecturaTests` | Sin `EmbeddedResource` ni `Content` en el Motor | Ídem |
| `ValoresOficiales/` de la Web es puro | `CodigoPuroDeLaWebTests` (filas `InlineData` nuevas) | Sin `File.`, `Directory.`, `IJSRuntime`, `Microsoft.AspNetCore`, `Sqlite`, `HttpClient`, `Process`, `BaseDeCasos`, `PrevisionAR.Web.Casos` | Se prueba sin pantalla, sin disco y no conoce casos |
| Recurso embebido solo en `ValoresOficiales/` | `CodigoPuroDeLaWebTests` (nuevo) | `GetManifestResourceStream` no aparece en otro archivo de la Web | Un solo lugar obvio donde se cargan datos oficiales |
| Las reglas no reciben la tabla todavía | `ReglasDeArquitecturaTests` (nuevo) | `Motor/Haber/` no usa `TablaDeValoresMensuales` | En esta entrega los valores son **sugerencias**; que una regla los use para calcular (R005) es una decisión aparte, con su ficha. Cuando llegue, este test se cambia a propósito y el porqué queda en el comentario |
| Detalle sigue puro | Ya existe | Sin cambio: `SugerenciasDeValoresOficiales` lo cumple | — |
| Acceso a disco solo en `Guardado/` | Ya existe | Sin cambio: el recurso embebido no es disco | — |

## Índices trimestrales de actualización (previstos, no se implementan)

Cuando una regla los necesite (control de la actualización del PRPA, o reajuste con otro índice), se suman **en las
mismas carpetas y con el mismo patrón**, con su propio ADR corto si la forma cambia:

- Un CSV por disposición en `src/PrevisionAR.Web/ValoresOficiales/indices/` (por ejemplo,
  `disposicion-sss-10-2026.csv`), con una cabecera fija: norma, link, ceses y solicitudes que alcanza (por ejemplo,
  "cesen desde el 31/08/2026 o soliciten desde el 01/09/2026"), y una fila por mes devengado con su coeficiente.
- En el Motor, `ValoresOficiales/SerieDeIndices.cs`: la disposición, su alcance y `CoeficienteDe(anio, mes)`, con el
  mismo criterio de "no se supone": un mes sin coeficiente o una fecha de cese sin disposición publicada se informa,
  no se completa. El resultado de la regla que la use dirá qué disposición aplicó.
- Elegir qué disposición corresponde a un caso es criterio jurídico (cese o solicitud, art. 161): va en la ficha de esa
  regla, no en el cargador.
- No se generaliza a `Vigencias<T>` salvo que las dos series terminen teniendo la misma forma.

## Plan de implementación (PR chicos)

Cada PR con `dotnet build` sin advertencias, `dotnet test` y CI en verde, revisión del agente `revisor-de-codigo`, y
`docs/arquitectura.md`, `docs/roadmap-tecnico.md`, `CLAUDE.md` (estructura) y `docs/guia-de-uso.md` al día.

**PR 1 — Ficha y datos** (tamaño M): ficha R010 (`/nueva-ficha`, revisión delegada), tipos del Motor y sus tests,
`valores-mensuales.csv` con los meses desde la primera resolución mensual hasta la última publicada (transcriptos por el
`investigador-previsional` desde la fuente oficial), `CargaDeValoresOficiales`, carga en `Program.cs` y tests de
arquitectura. Sin cambios visibles para el abogado.

**PR 2 — Sugerencias en la pantalla** (tamaño S): diseño con el agente `disenador-ux-ui`,
`SugerenciasDeValoresOficiales`, campo "Fecha de cese", botones "Usar", cita de la norma en el informe, versión de los
datos visible.

**Después:** rutina mensual en `docs/plan-del-proyecto.md` (decisión 4). Meses anteriores a la movilidad mensual, si
los abogados los necesitan (casos con solicitud anterior a 2024).

## Consecuencias

- El abogado deja de buscar el haber mínimo y la base imponible máxima en el Boletín Oficial; ve de qué norma sale
  cada valor y lo acepta con un clic.
- El programa no decide R009-2: muestra cese y solicitud, y el abogado elige.
- Nunca se usa el valor de otro mes para cubrir uno que falta: la pantalla avisa y el abogado carga el valor a mano.
- Cada mes hay que cargar una fila y publicar una versión. Si se atrasa, el programa sigue funcionando: solo deja de
  sugerir para los meses nuevos.
- El Motor suma tipos de datos puros, sin dependencias; las reglas actuales no cambian sus entradas ni sus resultados.
- Queda el camino armado para R005 (PBU, mínimo y máximo dentro del cálculo) y para los índices trimestrales.

## Qué decidió el responsable (2026-12-09: sí a las seis)

1. **Dónde viven los datos:** ¿un archivo dentro del programa que se actualiza con cada versión (opción B), y no una
   descarga aparte? *Recomendado: sí.*
2. **Sugerir, no completar:** ¿el haber mínimo y el tope aparecen como sugerencia con un botón "Usar", con la norma a la
   vista, en lugar de completarse solos? *Recomendado: sí; así ningún valor entra al cálculo sin que el abogado lo vea.*
3. **Tope de R009 sin elegir:** ¿mostrar el valor del mes de la solicitud y el del mes del cese (con un campo "Fecha de
   cese" opcional), más "otro mes", y aclarar que R009-2 está abierta? *Recomendado: sí.*
4. **Ficha R010:** ¿se escribe una ficha corta para la tabla de valores mensuales (fuente, qué valores, qué pasa si
   falta un mes)? *Recomendado: sí (regla 2: sin ficha no hay código).*
5. **Carga mensual:** ¿la IA carga cada mes la fila nueva y la revisa contra la fuente con el `revisor-de-codigo`
   (ADR 0010), sin que usted revise cada número? *Recomendado: sí; usted puede pedir verlos cuando quiera.*
6. **Desde qué mes:** ¿alcanza con empezar en la primera resolución mensual (2024), y sumar los meses anteriores solo si
   un abogado lo necesita? *Recomendado: sí.*
