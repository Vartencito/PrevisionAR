# 0024 — Índices de actualización de remuneraciones y promedio automático

- **Estado:** **Aceptada** por el responsable el 2026-12-09 (las 7 decisiones de abajo), con los ajustes de la
  sección "Ajustes del responsable al aprobar". Propuesta del arquitecto de software del mismo día.
- **Fecha:** 2026-12-09
- **Relacionados:** issue #33 · fichas R009 (promedio de las 120), R010 (valores mensuales), R005 (haber inicial) ·
  ADR 0011 (lo de afuera lo acepta el abogado), ADR 0015 (actualizaciones automáticas), ADR 0019 (lectura del PRPA),
  ADR 0023 (valores oficiales por mes; esta propuesta **reemplaza** su sección "Índices trimestrales") ·
  investigación `docs/conocimiento/indices-de-actualizacion.md` · preguntas R009-2, R009-6, R009-9, R009-10
- **Modifica:** `docs/arquitectura.md` (fila "Series oficiales que se publican seguido")

## Ajustes del responsable al aprobar (2026-12-09)

1. **Prioridad: leer el PRPA completo y exacto.** Lo que más trabajo ahorra es que el programa saque las 120
   remuneraciones del PRPA bien, rápido y sin tipear, y que el abogado pueda editar todo. Con eso, la serie de índices
   y las fórmulas, el programa tiene que llegar al mismo haber que ANSES (PBU, PC y PAP) y después poder reajustarlo
   con un índice elegido. El plan de PR de abajo se reordena así (ver "Plan en PR chicos").
2. **La serie sirve también para controlar la lectura.** Cada renglón del PRPA trae el importe original y el
   actualizado. Con la serie cargada, el programa comprueba renglón por renglón que
   `actualizado = original × coeficiente` (con el corte de decimales elegido). Un dígito mal leído rompe esa
   igualdad y el renglón queda marcado, con la corrección probable si hay una sola que cierra. Así la lectura deja de
   depender de que el lector acierte todo: el programa sabe qué renglones están bien.
3. **Carga automática de valores nuevos, que se pueda prender y apagar.** La IA carga los valores apenas se publican.
   Se cumple sin que la app de los abogados descargue nada (decisión 1 aprobada):
   - Un flujo programado del repositorio (GitHub Actions, semanal) busca disposiciones y resoluciones nuevas y, si hay,
     abre un PR con las filas nuevas. El PR pasa por los controles del CI y la revisión delegada, y sale una versión
     de parche que la actualización automática (ADR 0015) reparte.
   - **Interruptor:** una variable del repositorio que el responsable prende o apaga. Desde el 14/12/2026 está
     prendido por defecto (decisión del responsable): se apaga creando `CARGA_AUTOMATICA_DE_VALORES` = `no`. El abogado ya tiene el suyo:
     "Actualizaciones automáticas" en Configuración.
   - **Fuente de los números:** la página de Jorge Vega que usa un previsionalista consultado
     (`jorgevega.com.ar`, con los valores como texto) sirve para **tomar** los números rápido. Cada número se
     **controla** contra el anexo oficial (argentina.gob.ar o B.O.) antes de entrar: si no coincide, el PR no se
     abre solo y queda un issue para revisar (regla 1: el dato vale por la fuente oficial, no por la secundaria).
4. **Informe como el de BlueCorp.** La pantalla y el resumen impreso del cálculo se parecen lo más posible al anexo de
   BlueCorp: datos del caso, cálculo de PBU, PC y PAP con sus fórmulas, y la tabla mes a mes (remuneración,
   coeficiente, actualizada, tope, computada) con el promedio de las 120. Se toma el formato de presentación, no textos
   ni marcas del programa comercial.

## Contexto

Pedido del responsable: que el programa haga lo que hace BlueCorp (remuneración × coeficiente, tope, promedio de
120) **sin cargar a mano los importes actualizados del PRPA**. Cada índice nuevo tiene que entrar al sistema y usarse
en el mes y el cálculo que corresponden. Todo lo más automático posible, y el abogado tiene que poder ajustar todo.

Hoy R009 recibe, por mes, el importe actualizado del PRPA (o un coeficiente tipeado) y el tope que eligió el abogado.
Con eso ya iguala a ANSES al centavo en CD-001 (tope $ [dato del caso privado]). Lo que falta para no depender del PRPA es la
**serie de índices**.

Lo que dejó claro la investigación del 09/12/2026:

1. La serie oficial es **un solo índice acumulado** (base dic-2001 = 100; anual de 1950 a 1969 y mensual desde
   1970). Cada disposición trimestral de la SSSS **republica la serie completa** y le agrega 3 meses.
2. Coeficiente del mes *m* = índice del mes de adquisición ÷ índice del mes *m* (Res. SSS 3/2021, art. 4, ap. 3).
   El tope va sobre la actualizada, con la base máxima vigente a la cesación, y no se topea lo devengado antes del
   01/02/1994 (ap. 4). **Ojo:** la ficha R009 y el motor citan el art. 14 de la Res. SSS 6/2009, que está derogado
   (art. 5 de la Res. SSS 3/2021). Hay que corregir la cita.
3. La única fuente oficial es el **PDF del anexo** en argentina.gob.ar. El nombre del archivo no sigue un patrón, el
   PDF del B.O. da 403, no hay CSV, Excel ni RSS, y **la capa de texto del PDF trae valores distintos de los impresos**.
4. Con la serie, el índice de dic-2025 (= ene-2026), truncado a 4 decimales, se reproducen las actualizadas del PRPA
   de CD-001 (5 meses probados a mano).
5. Siguen abiertas: R009-9 (qué fecha es la cesación: la primera o la última entre cese y solicitud), R009-6 (de dónde
   sale el tope ,80), R009-10 (decimales de cada actualizada) y R009-2 (cuelga de R009-9).

### ¿Se cumple algún disparador?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| Series oficiales que se publican seguido | **Sí** (ya disparado por ADR 0023) | Es la segunda serie prevista: `SerieDeIndices` |
| Constantes con vigencia (`Vigencias<T>`) | No | La serie tiene otra forma que la tabla de R010 (un número por mes, se usa dividiendo dos filas). Sigue sin haber dos usos con la misma forma |
| Acceso a internet | **Solo con la opción B** de la decisión 1 | Sería la tercera clase con red de la Web |
| Capa de aplicación | No | Sigue habiendo una pantalla que llama al motor |
| Proyecto o paquete nuevo | No, con la recomendación | Se lee con `LectorDeCsv` (ADR 0022) |

Conclusión: alcanza con **tipos nuevos en las carpetas `ValoresOficiales/` que ya existen**, una regla nueva del motor
(R011) y cambios en la pantalla de R009. Ningún proyecto, paquete ni conexión nueva.

## Decisión 1 — Cómo entra cada índice nuevo

| Opción | Pros | Contras | Costo |
|--------|------|---------|-------|
| **A. Como los valores mensuales: la IA carga cada disposición y sale una versión de parche** (ADR 0015 la lleva sola) | Sin red nueva. Cada dato pasa por controles en el CI antes de llegar a un abogado. Rutina ya probada con R010. **Cada trimestre solo hay 3 filas nuevas** (los meses viejos no cambian), así que es una tarea chica y fácil de revisar | Hay unos días entre la publicación en el B.O. y la versión nueva. Depende de que alguien (la IA) corra la rutina | Bajo |
| B. La app descarga y lee sola el PDF oficial | Índices al día sin esperar una versión | Tercera clase con red (decisión central). URL sin patrón, B.O. con 403. **La capa de texto del PDF tiene errores comprobados**: un índice mal leído cambia **todos** los cálculos sin que nadie lo vea. Habría que leer lo impreso (OCR) y controlarlo: mucho código frágil para ganar unos días | Alto |
| C. Híbrido: la app avisa que hay disposición nueva y el abogado carga los datos | El abogado no espera | Para "avisar" la app tiene que consultar el B.O. (red nueva igual). Cargar la serie a mano es inviable (700 filas) | Medio |

**Recomendación: A, con una red de seguridad manual de un solo número.**

La clave que hace innecesaria la descarga: cuando sale una disposición nueva, **lo único nuevo que necesita un caso
es el índice del trimestre nuevo** (el del mes de adquisición). Los meses devengados son todos pasados y ya están en la
serie. Entonces, si la versión todavía no llegó, el abogado tipea **un número** (el índice del trimestre, que figura
en la última fila del anexo) y el nombre de la disposición. El programa lo usa solo en ese cálculo, marcado como
"cargado por el abogado: Disp. SSSS N/AAAA", y lo dice en el informe. No hace falta red ni descarga.

**Rutina trimestral (como la mensual de R010):**
1. Semanas antes de cada corte (fin de febrero, mayo, agosto y noviembre), la IA revisa el listado diario del B.O.
   (`boletinoficial.gob.ar/seccion/primera/AAAAMMDD`) y abre un issue "Índices de actualización: Disp. SSSS N/AAAA".
2. El `investigador-previsional` baja el anexo de argentina.gob.ar, transcribe **lo impreso** (no la capa de texto)
   de las 3 filas nuevas y agrega la disposición a la tabla de alcances.
3. Control cruzado: compara contra lo impreso del anexo nuevo al menos las últimas 24 filas y 12 filas al azar de la
   serie cargada (tienen que ser idénticas; si una fila vieja cambió, **se frena** y se consulta: ver decisión 2).
4. CI en verde con los controles automáticos (decisión 4). Revisión del `revisor-de-codigo` contra la fuente
   (ADR 0010). Versión de parche; la actualización automática la reparte.
5. Cuando aparezca un PRPA o un caso dorado con ese mes de adquisición, se suma como test.

**Qué pasa cuando falta un mes (nunca se supone, ADR 0023):**

| Situación | Qué hace el programa |
|-----------|----------------------|
| El mes del índice elegido es posterior al último de la serie | No calcula esos coeficientes. Mensaje: "El índice de 03/2027 todavía no está en esta versión (tiene hasta 02/2027, Disp. SSSS 15/2026). Busque una actualización, cargue el índice de la disposición nueva o use los importes actualizados del PRPA." |
| Un mes devengado anterior a 01/1970 (filas anuales) | Fuera del alcance de R011: se pide el coeficiente o el importe actualizado del PRPA. En la práctica no ocurre (R009 rige para solicitudes desde 07/2007) |
| Un mes devengado posterior al mes del índice | Error de carga, con el mes |
| Nunca | Usar el índice del mes más cercano, extrapolar, o repetir el último trimestre |

## Decisión 2 — Una sola serie, no un CSV por disposición

ADR 0023 había previsto "un CSV por disposición". Con lo que se sabe ahora:

| Opción | Pros | Contras |
|--------|------|---------|
| A. Un CSV por disposición (lo previsto) | Cada archivo es copia fiel de un anexo | 12 archivos de 700 filas casi idénticas; cada trimestre se copian 700 filas para agregar 3. Más lugar para errores de tipeo. Para elegir el índice hay que elegir el archivo, cuando el valor es el mismo en todos |
| **B. Una serie (la de la última disposición) + una tabla chica de alcances** | 3 filas nuevas por trimestre. Una sola búsqueda. La norma de cada tramo queda en la tabla de alcances | Si alguna vez la SSSS **corrigiera** un valor viejo, una sola serie no guardaría el valor anterior para casos viejos |

**Recomendación: B, con una condición que se comprueba en el PR de datos:** se comparan **todas** las filas de dos
anexos (5/2026 y 15/2026, y la 10/2026 si hay diferencias). Si son idénticas, B. Si alguna fila vieja cambió, se vuelve
a A para los tramos afectados y se avisa al responsable. El control del paso 3 de la rutina vigila lo mismo cada
trimestre.

### Formato de los archivos (recursos embebidos en `src/PrevisionAR.Web/ValoresOficiales/`)

`indices-de-actualizacion.csv` — una fila por mes desde 1970-01, sin huecos:

```
mes;indice
2025-12;191456.015558325
```

- Mes `aaaa-mm`; índice con punto decimal, **tal como está impreso**, sin separador de miles. Sin columna de norma
  por fila: todos los valores salen del anexo de la última disposición (lo dice la tabla de alcances).
- Las 20 filas anuales (1950–1969) no se cargan (YAGNI). Si un caso las necesita, otro ADR corto.
- Precisión: `decimal` admite 28 dígitos significativos; los índices impresos tienen bastantes menos. **Riesgo a
  resolver en el PR de datos:** algunas filas impresas tienen menos decimales que la capa de texto (por ejemplo
  249.492,7662 contra 249.492,766182785). Con remuneraciones de millones eso puede mover el cuarto decimal. Se carga
  lo impreso y se comprueba con CD-001 en los 120 meses; si no cierra, se documenta y se consulta antes de seguir.

`disposiciones-de-indices.csv` — una fila por disposición conocida (hoy 12, desde la Res. ST 117/2024):

```
norma;anexo;fuente;ceses_desde;solicitudes_desde;primer_mes;ultimo_mes
Disp. SSSS 15/2026;IF-2026-104938317-APN-DNPSS#MCH;https://www.argentina.gob.ar/normativa/nacional/norma-431952/texto;2026-11-30;2026-12-01;2026-12;2027-02
```

- `primer_mes`–`ultimo_mes`: el tramo de meses de adquisición que esa disposición agregó. Tramos seguidos, sin
  superponerse; el último termina en el último mes de la serie. La **versión** de los datos es la última fila
  ("índices hasta 02/2027, Disp. SSSS 15/2026").
- `fuente`: solo `https` de los dominios oficiales (mismo control que R010).
- Para meses de adquisición anteriores a la primera disposición cargada, el coeficiente se calcula igual (el índice
  está en la serie), pero el programa no sugiere qué tramo corresponde a una fecha: el abogado elige el mes.

## Decisión 3 — Dónde vive cada cosa

```
src/PrevisionAR.Motor/
  ValoresOficiales/
    IndiceDelMes.cs                 NUEVO. (Anio, Mes, Indice).
    DisposicionDeIndices.cs         NUEVO. Norma, anexo, fuente, ceses y solicitudes desde, tramo de meses.
    SerieDeIndices.cs               NUEVO. Valida, busca y calcula coeficientes. Sin reloj ni archivos.
    SerieDeIndicesInvalidaException.cs
  Haber/
    ActualizacionDeRemuneraciones.cs   NUEVO, regla R011: coeficiente, actualizada y método de decimales, mes a mes.
    DatosDeActualizacion.cs            NUEVO. Lo que eligió el abogado (sin fechas de cese ni de solicitud: ver tests).
    PromedioDeRemuneraciones.cs        CAMBIA (R009): origen de cada actualizada, cita de la Res. SSS 3/2021,
                                       sin tope para lo devengado antes de 02/1994.
  Reglas.cs                         + ActualizacionDeRemuneraciones = "R011".
src/PrevisionAR.Web/
  ValoresOficiales/
    indices-de-actualizacion.csv    NUEVO (EmbeddedResource).
    disposiciones-de-indices.csv    NUEVO (EmbeddedResource).
    CargaDeIndices.cs               NUEVO, puro (como CargaDeValoresOficiales): texto → SerieDeIndices o problemas.
  Detalle/
    SugerenciasDeActualizacion.cs   NUEVO, puro: candidatos de mes del índice (por cese y por solicitud) y de tope
                                    (R010), y qué candidato coincide con las actualizadas del PRPA. No elige.
    ActualizacionEnEdicion.cs       NUEVO: lo que el abogado ajusta (mes del índice, tope, decimales, índice manual,
                                    y por mes: remuneración, coeficiente, incluir o excluir). Solo traslada al motor.
  Components/Pages/ControlDelDetalle.razor   Tabla mes a mes y parámetros. No calcula.
  Program.cs                        Carga la serie una vez, igual que los valores mensuales.
```

**Por qué R011 en `Motor/Haber/` y la serie en `Motor/ValoresOficiales/`:** la serie es un dato (como la tabla de
R010); qué hacer con ella (coeficiente, decimales) es una regla con ficha. R009 sigue haciendo lo suyo (tope, suma,
promedio, comparación con ANSES) y recibe de R011 cada actualizada con su origen.

**Sin interfaces (puertos):** hay una sola fuente de datos (el archivo embebido) y nada que reemplazar. La Web arma la
serie y se la pasa al motor como objeto, como con la tabla de R010.

### Firmas orientativas (no son código definitivo)

```csharp
namespace PrevisionAR.Motor.ValoresOficiales;

public sealed record IndiceDelMes(int Anio, int Mes, decimal Indice);

public sealed record DisposicionDeIndices(
    string Norma, string Anexo, string Fuente,
    DateOnly CesesDesde, DateOnly SolicitudesDesde,
    int PrimerAnio, int PrimerMes, int UltimoAnio, int UltimoMes);

/// <summary>Coeficiente de un mes, con los dos índices y su origen; o el motivo por el que no hay. Regla R011.</summary>
public sealed record BusquedaDeCoeficiente(
    decimal? Coeficiente, decimal? IndiceDeAdquisicion, decimal? IndiceDelMes, string? Motivo);

public sealed class SerieDeIndices
{
    /// <exception cref="SerieDeIndicesInvalidaException">Hueco, repetido, desorden, índice ≤ 0, tramos
    /// superpuestos o con huecos, último tramo que no termina en el último mes, fuente vacía.</exception>
    public SerieDeIndices(IReadOnlyList<IndiceDelMes> indices, IReadOnlyList<DisposicionDeIndices> disposiciones);

    public string Version { get; }                       // "hasta 02/2027 (Disp. SSSS 15/2026)"
    public BusquedaDeIndice Buscar(int anio, int mes);   // índice o motivo (nunca el más cercano)

    /// <summary>Índice de adquisición ÷ índice del mes devengado, sin redondear (Res. SSS 3/2021, art. 4, ap. 3).</summary>
    public BusquedaDeCoeficiente CoeficienteDe(int anioAdq, int mesAdq, int anioDevengado, int mesDevengado);

    /// <summary>Qué disposición alcanza a un cese o a una solicitud en esa fecha, según el texto de su art. 1.
    /// No decide cuál de las dos fechas es la cesación (R009-9): la Web pregunta por las dos.</summary>
    public DisposicionDeIndices? DisposicionParaCese(DateOnly fechaDeCese);
    public DisposicionDeIndices? DisposicionParaSolicitud(DateOnly fechaDeSolicitud);
}
```

```csharp
namespace PrevisionAR.Motor.Haber;

/// <summary>Cómo se cortan los decimales de cada actualizada (R009-10 abierta: lo elige el abogado).</summary>
public enum DecimalesDeLaActualizada { SinCortar, TruncarA4, RedondearA4 }

public enum OrigenDelCoeficiente { SerieOficial, IndiceCargadoPorElAbogado, CargadoPorElAbogado, DeducidoDelPrpa }

/// <summary>Lo que eligió el abogado. No tiene fecha de cese ni de solicitud: el motor no puede elegir el mes.</summary>
public sealed record DatosDeActualizacion(
    int AnioDelIndice, int MesDelIndice,          // obligatorio, sin valor por defecto (R009-9)
    DecimalesDeLaActualizada Decimales,           // obligatorio (R009-10)
    IReadOnlyList<MesParaActualizar> Meses)
{
    /// <summary>Índice del mes de adquisición tipeado por el abogado cuando la serie todavía no lo tiene.</summary>
    public IndiceManual? IndiceDeAdquisicionManual { get; init; }   // (Indice, Norma)
}

/// <param name="ActualizadaDelPrpa">Si se leyó del PRPA: solo para comparar, o para usar si el abogado lo pide.</param>
/// <param name="CoeficienteDelAbogado">Si lo tipeó: pisa el de la serie en ese mes.</param>
public sealed record MesParaActualizar(int Anio, int Mes, decimal Remuneracion,
    decimal? ActualizadaDelPrpa, decimal? CoeficienteDelAbogado, bool UsarLaDelPrpa);

public static class ActualizacionDeRemuneraciones
{
    /// <summary>Por mes: coeficiente y su origen, actualizada, diferencia con el PRPA, o el motivo por el que falta.</summary>
    public static ResultadoDeActualizacion Actualizar(DatosDeActualizacion datos, SerieDeIndices serie);
}
```

El resultado de R011 (cada mes con su actualizada y su origen) se convierte en los `RemuneracionMensual` de R009, que
suma un campo `Origen` para que su explicación diga la verdad ("calculada con la serie oficial, Disp. SSSS 15/2026",
"del PRPA tal cual", "coeficiente cargado por el abogado"). Las entradas actuales de R009 siguen funcionando igual.

## Decisión 4 — Cómo se valida la serie

- **Motor (`SerieDeIndices`)**: reglas de forma (meses seguidos desde 1970-01, sin repetidos, índice > 0, tramos de
  disposiciones seguidos y sin superponerse, último tramo = último mes, norma y fuente no vacías). Excepción con el mes.
- **Web (`CargaDeIndices`)**: lectura del texto, línea por línea, como R010.
- **CI, sobre los archivos reales embebidos** (controles de transcripción, no reglas de cálculo; si uno falla se
  revisa la fuente, **nunca se ajusta el dato para que pase**):
  - dic-2001 = 100 (la base que declara el anexo);
  - dentro de cada tramo de una disposición, los 3 meses tienen el mismo índice (metodología del Anexo I de la Res.
    SSS 3/2021: cambia por trimestre desde 2018);
  - desde 03/2021 el índice no baja (variación del RIPTE no decreciente, mismo Anexo I);
  - valores de control copiados del anexo impreso (los de la tabla de la investigación: 12/2015, 03/2016, 06/2024,
    09/2025, 12/2025);
  - **caso dorado CD-001 completo:** con la serie, el mes del índice 12/2025 y `TruncarA4`, las 120 actualizadas son
    iguales a las del PRPA que ya están en `CasosDoradosTests` (datos fuera del repo), y con el tope [dato del caso privado] el promedio es el de
    ANSES. Es la prueba de punta a punta de que la serie y R011 están bien.
- **Sin reloj:** ningún test mira la fecha de hoy. Que falte el trimestre en curso se ve en la pantalla.

## Decisión 5 — El cálculo automático en la pantalla (como el anexo de BlueCorp, pero ajustable)

**Entrada:** las líneas del PRPA leídas (ADR 0019: original y actualizada) o solo las remuneraciones (historia de
remuneraciones, sin actualizada). Leer sigue produciendo solo texto que el abogado ve y corrige (ADR 0019).

**Parámetros arriba de la tabla** (cada uno con su norma y, si está abierta, su pregunta):

| Parámetro | Qué ofrece el programa | Valor por defecto |
|-----------|------------------------|-------------------|
| Mes del índice (mes de adquisición) | Dos sugerencias con botón "Usar": "por la fecha de cese → Disp. X, índice …" y "por la fecha de solicitud → Disp. Y, índice …", más "otro mes" y "índice cargado a mano". Si hay PRPA, marca **cuál reproduce sus actualizadas** ("con este índice, 120 de 120 meses coinciden con el PRPA") | **Ninguno** (R009-9) |
| Tope | Base imponible máxima del mes del cese y del mes de la solicitud (tabla R010, botón "Usar"), "otro valor" y "sin tope". Aviso de R009-6 | **Ninguno** (R009-6) |
| Decimales de cada actualizada | Sin cortar · truncar a 4 · redondear a 4. Al lado: "En CD-001 el PRPA coincide con truncar a 4 (indicio, R009-10)" | **Ninguno** (R009-10) |
| Qué actualizada usar si hay PRPA | La calculada con la serie (el PRPA queda como columna de control) o la del PRPA tal cual (lo de hoy) | A decidir por el responsable (decisión 6 de abajo) |

Sin los parámetros elegidos, la tabla muestra remuneraciones y coeficientes pero **no calcula el promedio** y dice
qué falta elegir. Así el programa nunca decide un criterio jurídico abierto.

**Tabla mes a mes:** Mes · Remuneración · Coeficiente (y su origen) · Actualizada · **PRPA** · **Diferencia** ·
Tope aplicado · Computada · Incluir. El abogado puede:
- cambiar una remuneración o un coeficiente de un mes (queda marcado "cargado por el abogado");
- pedir "usar la del PRPA" en un mes;
- excluir o incluir meses (el promedio sigue exigiendo 120: con más de 120 cargados, el abogado marca cuáles; el
  programa puede **proponer** los 120 más recientes anteriores al mes del índice, sin aplicar nada sin un clic);
- cambiar cualquier parámetro y ver el resultado de nuevo.

**Control contra el PRPA:** cuando hay actualizada del PRPA, la columna "Diferencia" muestra calculada − PRPA por
mes, y arriba un resumen ("118 de 120 meses coinciden; 2 difieren: 01/2016 por $ 0,0001…"). Sirve para detectar un
mes mal leído y para ver qué combinación de parámetros reproduce a ANSES.

**Informe imprimible:** cada valor con su origen (serie oficial con la disposición, PRPA, abogado), los parámetros
elegidos y las preguntas abiertas que los respaldan.

**Sin guardar en el caso, por ahora:** la pantalla "Control del detalle" hoy no se guarda en el `.previsionar.json`.
Guardar los ajustes sería cambiar el formato del archivo (ADR 0007): queda para cuando los abogados lo pidan.

## Decisión 6 — Qué queda como parámetro del abogado mientras las preguntas estén abiertas

| Pregunta | Qué elige el abogado | Qué hace el programa |
|----------|---------------------|----------------------|
| R009-9 (cesación: primero o último) | El mes del índice, y con eso el tramo | Muestra los dos candidatos con su disposición y cuál reproduce el PRPA. No marca ninguno como correcto |
| R009-2 / R009-9 (mes del tope) | El tope | Muestra la base máxima de los dos meses (R010) y deja tipear otro |
| R009-6 (tope ,80) | Un valor de tope a mano | Avisa que ANSES usó 15 centavos menos que lo publicado en CD-001; no corrige ni deriva valores (el método de BlueCorp, base anterior × movilidad, no tiene norma y no se ofrece) |
| R009-10 (decimales) | Sin cortar, truncar o redondear a 4 | Muestra el indicio de CD-001 al lado |
| R009-1 (truncar el promedio) | — | Sigue la convención A VALIDAR actual (ya implementada en R009) |
| Lo que ya está en norma | — | Fijo en el motor con su cita: coeficiente = índice ÷ índice (ap. 3), tope sobre la actualizada (ap. 4), sin tope antes del 01/02/1994 (ap. 4), sin aguinaldo (art. 25) |

**Ajuste del 12/12/2026 (pedido del responsable: el PRPA "a la primera", ADR 0019):** al leer un PRPA, el campo del
tope se completa con el tope que **aplicó ANSES en ese mismo PRPA**: el importe con el que la suma de sus 120
actualizadas da su "Sumatoria de Remuneraciones". No es una corrección ni el método de BlueCorp: es leer lo que hizo
ANSES para reproducir su promedio. Va citado así ("tope que aplicó ANSES según la sumatoria del PRPA, pregunta
R009-6") y el abogado lo cambia por la base publicada con "Usar". En el **reajuste** el tope sigue sin valor por
defecto: solo se aplica si el abogado elige "Sí", y el informe muestra de dónde salió el importe.

Cuando el previsionalista responda una pregunta, el parámetro puede pasar a tener valor por defecto (o desaparecer)
con un cambio en la ficha, sin tocar la arquitectura.

## Fichas

- **R011 nueva — "Actualización de las remuneraciones con el índice oficial"** (vía `/nueva-ficha`): fuente (Ley
  26.417 art. 2, Decreto 104/2021 art. 6, Res. SSS 3/2021 art. 4 ap. 3 y Anexo I, disposiciones), la serie y sus
  alcances, coeficiente, métodos de decimales, qué pasa si falta un mes, controles de transcripción y casos de prueba
  (ficticios + CD-001). Recomendada en lugar de ampliar R009: son otra norma y otro dato, y R009 ya es larga.
- **R009 enmendada** (no está Validada; revisión delegada, ADR 0010): cita del tope a la Res. SSS 3/2021 art. 4 ap. 4
  (en lugar del art. 14 derogado de la Res. SSS 6/2009), sin tope para lo devengado antes del 01/02/1994, origen de
  cada actualizada, y referencia a R011.
- **Pendiente para después (no en este plan):** simultaneidad (varias líneas del mismo mes por distintos empleadores:
  se suman y se topea el mes, Res. SSS 3/2021 art. 4 ap. 5). Hoy R009 marca un mes repetido como error; el abogado
  suma a mano.

## Tests de arquitectura que se agregan o cambian

| Test | Dónde | Qué controla | Por qué |
|------|-------|--------------|---------|
| Solo R011 usa la serie | `ReglasDeArquitecturaTests` (nuevo) | En `Motor/Haber/`, `SerieDeIndices` aparece solo en `ActualizacionDeRemuneraciones.cs` | Un lugar obvio donde se usan los índices |
| El motor no elige el mes del índice | `ReglasDeArquitecturaTests` (nuevo, por reflexión) | `DatosDeActualizacion` y `MesParaActualizar` no tienen propiedades `DateOnly` | Si el motor no recibe fechas de cese ni solicitud, no puede decidir R009-9 por su cuenta |
| Las reglas no reciben la tabla de R010 | Ya existe | Sin cambio: el tope entra como número elegido por el abogado | — |
| El motor no lee recursos | Ya existe | Sin cambio | Regla 3 |
| Recursos embebidos solo en `Web/ValoresOficiales/` y esa carpeta pura | Ya existen | Cubren `CargaDeIndices` sin cambios | — |
| Red solo en las dos clases actuales | Ya existe | Sin cambio: **es el test que impide que entre la opción B sin decisión** | — |
| `Lectura/` sin motor | Ya existe | Leer sigue sin calcular | ADR 0019 |
| `Detalle/` puro | Ya existe | Cubre `SugerenciasDeActualizacion` y `ActualizacionEnEdicion` | — |

## Plan en PR chicos

Cada PR con `dotnet build` sin advertencias, `dotnet test`, CI en verde, revisión del `revisor-de-codigo` y docs al
día (`arquitectura.md`, `roadmap-tecnico.md`, `CLAUDE.md`, `guia-de-uso.md`).

| # | Qué | Tamaño |
|---|-----|--------|
| 0 | Ficha R011 y enmienda de R009 (sin código). Revisión delegada | S |
| 1 | Tipos del motor (`SerieDeIndices`, `DisposicionDeIndices`), `CargaDeIndices`, carga en `Program.cs`, tests con datos ficticios y tests de arquitectura | S |
| 2 | **Datos:** serie completa 1970-01 a 02/2027 de lo impreso de la 15/2026, comparación con la 5/2026 (condición de la decisión 2), tabla de las 12 disposiciones, controles de CI y test de CD-001 con los 120 meses | M |
| 3 | **Lectura verificada del PRPA** (ajuste 2): control renglón por renglón con la serie, meses que faltan, suma contra la sumatoria; medición con un PRPA real fuera del repo. **Hecho** (PR #117): 120 de 120 meses con el lector de Windows, y la suma cierra con la sumatoria usando el tope que aplicó ANSES ([dato del caso privado] en CD-001). Queda afuera la "corrección probable de un dígito": un importe que no cierra se marca con el valor que da el índice, pero no se cambia solo. 09 a 11/2019 de CD-001 no cierran porque ANSES usó otro índice esos meses (pregunta R009-11) | M |
| 4 | Regla R011 (`ActualizacionDeRemuneraciones`) y cambios de R009 (origen, cita, sin tope antes de 02/1994) | M |
| 5 | Pantalla tipo anexo de BlueCorp: parámetros, tabla mes a mes editable con columna PRPA y diferencia, índice manual. Diseño previo con `disenador-ux-ui` | M |
| 6 | Ficha R005 con criterios (PBU, PC, PAP y los descuentos que muestre el caso) contra CD-001, y su regla. **En curso:** la PC y la PAP ya las calcula R007; el paso siguiente quedó en la ficha nueva **R012** (haber mínimo, zona austral y haber máximo), que da 3.290.635,18 en CD-001 igual que ANSES. Falta la obra social (REA-10). Movilidad mes a mes: ficha **R013**, igual al informe de referencia de CD-001 en los 11 meses de 2026. Pantalla "Haber al pago y movilidad" en Control del detalle (diseño en `docs/conocimiento/diseno-pantalla-del-haber.md`) | M-L |
| 7 | Informe impreso estilo BlueCorp (ajuste 4). **Hecho** (12/12/2026): hoja de resumen con parámetros y frases que citan anexos numerados (`Detalle/ResumenDelCaso.cs`, diseño en `docs/conocimiento/diseno-hoja-de-resumen.md`) | M |
| 8 | Flujo programado de carga automática con interruptor (ajuste 3) y rutina en `docs/plan-del-proyecto.md`. **Hecho** (12/12/2026): `herramientas/valores_oficiales.py` lee la resolución mensual de ANSES directo del Boletín Oficial (sin la página secundaria: números contra letras y contra la movilidad del mes anterior) y abre el PR; las disposiciones de índices abren un issue porque su anexo es un PDF y se carga lo impreso. La tasa pasiva del BCRA (R016) se suma al mismo flujo (job `tasa`, `herramientas/tasa_pasiva.py`, 12/12/2026) | M |
| 9 | Reajuste del haber con un índice elegido (ficha propia). **Hecho el promedio reajustado (12/12/2026):** regla R014, series RIPTE, ISBIC y movilidad 2009-2024 con doble control, y la sección "Reajuste" en Control del detalle (diseño en `docs/conocimiento/diseno-pantalla-del-reajuste.md`). Las series se embeben desde `docs/conocimiento/series-para-reajuste/`: editar esos CSV cambia el programa (una sola copia, con su fuente y doble control al lado). **Diferencias (capital):** ficha **R015** en el motor (haber reclamado con R007, R012 sin o con el haber máximo y R013, y la diferencia mes a mes contra el percibido, con el proporcional y la obra social que elija el abogado); con CD-001 da el capital del informe de referencia. En pantalla: bloque "Haber reclamado y diferencias" debajo del reajuste. **Intereses:** ficha **R016** con la serie diaria de la tasa pasiva del BCRA (Com. 14290, API oficial con doble control contra `tas5_ser.txt`, 13.042 días idénticos), embebida desde `docs/conocimiento/series-para-reajuste/tasa-pasiva-bcra.csv`; con CD-001 da [dato del caso privado] y el total [dato del caso privado] del informe. Falta el aguinaldo (REA-11). Antes: ficha **R014** en borrador y series RIPTE e ISBIC con doble control (#127); falta la movilidad 03/2009 a 06/2024 (REA-6) para el caso de control | a definir |

Después, si los abogados lo piden: comparar variantes lado a lado (las combinaciones de parámetros con su promedio
contra ANSES), simultaneidad, guardar los ajustes en el caso.

## Consecuencias

- El abogado calcula el promedio solo con las remuneraciones originales; el PRPA pasa a ser un **control** y no una
  carga obligatoria.
- Ningún criterio abierto se decide en el código: el mes del índice, el tope y los decimales los elige el abogado, con
  la evidencia (PRPA, CD-001) a la vista.
- Cada trimestre hay que cargar 3 filas y publicar una versión. Si se atrasa, el abogado tipea un número o usa el PRPA.
- El motor suma tipos de datos puros y una regla; no lee archivos ni recibe fechas para elegir criterios.
- Se corrige la cita de una norma derogada en R009.
- La Web sigue con dos clases con red.

## Qué tiene que decidir el responsable

**Decidido el 2026-12-09: las 7 aprobadas tal como se recomiendan**, con los ajustes de arriba.

1. **Carga de índices:** ¿la IA carga cada disposición trimestral y sale una versión de parche (opción A), en lugar de
   que el programa descargue el PDF (B) o consulte el B.O. (C)? *Recomendado: sí. B y C suman una conexión nueva y la
   capa de texto del PDF tiene errores comprobados.*
2. **Red de seguridad manual:** si la versión todavía no llegó, ¿el abogado puede tipear el índice del trimestre nuevo
   (un número, con el nombre de la disposición), marcado en el informe como cargado por él? *Recomendado: sí.*
3. **Una sola serie:** ¿se guarda una serie (la de la última disposición) más una tabla de alcances, en lugar de un
   archivo por disposición como preveía ADR 0023, siempre que la comparación completa de dos anexos dé filas
   idénticas? *Recomendado: sí.*
4. **Parámetros sin valor por defecto:** ¿el mes del índice, el tope y los decimales los elige el abogado, sin que el
   programa preseleccione nada, mostrando qué opción reproduce el PRPA? *Recomendado: sí (regla 5 y su pedido). La
   alternativa es preseleccionar lo que indica CD-001 marcado "A VALIDAR"; es más cómodo pero el programa estaría
   eligiendo.*
5. **Qué actualizada se usa cuando hay PRPA:** ¿por defecto la calculada con la serie (el PRPA como columna de
   control) o la del PRPA tal cual, como hoy? *Recomendado: la calculada, con el PRPA como control y un interruptor
   para usar la del PRPA; así se ve enseguida si algo no cierra.*
6. **Fichas:** ¿ficha nueva R011 y enmienda de R009 (incluida la corrección de la norma derogada del tope)?
   *Recomendado: sí.*
7. **Revisión de la carga trimestral:** ¿revisión delegada (IA + `revisor-de-codigo` + test de CD-001), sin que usted
   revise cada número, como en R010? *Recomendado: sí; la carga inicial de 700 filas tiene además la comparación
   completa entre dos anexos.*
