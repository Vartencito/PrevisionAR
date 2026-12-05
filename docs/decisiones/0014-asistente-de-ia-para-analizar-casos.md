# 0014 — Asistente de IA para analizar el material de un caso

- **Estado:** Propuesta. El responsable aprobó la **dirección** el 05/12/2026 (respuestas textuales abajo). Los detalles de privacidad, dependencias, alcance y arquitectura central esperan su "sí" explícito ("Pendiente del responsable")
- **Fecha:** 2026-12-05
- **Issue:** a crear (etapa 2, "Automatización documental", `docs/vision.md`)
- **Relacionados:** ADR 0011 (importación por texto con propuesta y revisión), ADR 0012 (base local), ADR 0009 (app solo en `127.0.0.1`)

## Contexto

Respuestas del responsable del 05/12/2026, textuales:

- **Dónde corre:** "local por defecto, pero el usuario puede elegir una url externa para que otro modelo de tercero o un servidor pueda analizarlo".
- **Qué hace:** "La misión principal es recopilar los datos de todo el material subido por el abogado, y luego utilizar esos datos para enviárselos al motor y que este los calcule. También debería ser posible que la ia pueda indicarle al abogado si falta información que puede ser relevante, como que la IA detecte que falta algún documento de haber, etc. Al final, todo lo que propone la IA lo propone el abogado".
- **Funciones elegidas:** "Leer documentos", "Resumir y señalar" y "Explicar el informe".

Reglas que no cambian:

- **Regla 5:** la IA nunca calcula ni decide reglas jurídicas. Solo lee documentos y extrae datos, **que un humano valida**. "Todo lo que propone la IA lo propone el abogado" se entiende así: nada llega al motor sin que el abogado lo acepte.
- **Regla 3:** el motor no cambia ni depende de nada. Recibe los datos aceptados por el mismo camino que la carga a mano.
- **Regla 1:** la lista de documentos que "deberían estar" es conocimiento del dominio: sale de una ficha con fuente y validación, no de la IA.
- **Privacidad:** hoy el programa no sale a internet (guía de uso). Un proveedor externo cambia esa promesa: lo decide el responsable.
- **Alcance:** el MVP deja fuera OCR e IA (`CLAUDE.md`). Empezar esta etapa antes de cerrar la v0.4 es una decisión de alcance del responsable.

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| Importación con IA (etapa 2) | **Sí** | Es este pedido. La tabla prevé un proyecto aparte que produce "períodos propuestos" validados por un humano. |
| Value object de `PeriodoDeServicio` (segundo lugar de entrada) | No | Lo propuesto entra a la tabla del formulario, como el importador (ADR 0011). |
| Validación que junte todos los errores | No | La revisión de propuestas ya junta sus observaciones (ADR 0011). |
| Capa de aplicación | No, todavía | Leer, proponer, aceptar y calcular son pasos que el abogado dispara uno por uno desde la pantalla. Se revisa si aparece un flujo automático de varios pasos. |

## Decisión 1 — Qué hace la IA y qué no

| Función | La IA hace | El programa hace sin IA (determinístico) | El abogado |
|---------|-----------|-------------------------------------------|-----------|
| **Leer documentos** | Propone períodos, datos de la persona y tipo de cada documento, **cada dato con su cita** (documento, página y texto) | Pasa el PDF a texto; comprueba que cada cita exista literalmente en el documento | Acepta, corrige o descarta cada propuesta |
| **Resumir y señalar** | Resume el material y señala dudas (huecos, datos contradictorios, páginas ilegibles), con cita | Detecta huecos entre períodos y la lista de faltantes (decisión 6) | Decide qué hacer |
| **Explicar el informe** | Explica en lenguaje simple el informe **ya calculado** por el motor | Comprueba que cada número de la explicación figure en el informe | Lee; la explicación no forma parte del informe impreso |
| **Calcular** | **Nunca** | El motor, con los datos aceptados, cuando el abogado toca "Calcular" | Toca "Calcular" (o "Aceptar y calcular") |

La IA no recibe nunca resultados del motor para "corregirlos", y nada de lo que diga cambia un resultado.

## Decisión 2 — Dónde vive el código

### Opción A: carpeta `src/PrevisionAR.Web/Asistente/`

| Pros | Contras |
|------|---------|
| Ningún proyecto nuevo (como ADR 0012). | La regla "la IA no llama al motor" se controla solo con tests que leen texto: un `using` mal puesto la puede saltar de formas que el test no ve. |

### Opción B: proyecto `src/PrevisionAR.Asistente` que **no referencia al motor** (recomendada)

`Web → Asistente`, `Web → Motor`, `Asistente.Tests → Asistente`. El Asistente no referencia al Motor ni a la Web.

| Pros | Contras |
|------|---------|
| **El compilador garantiza la regla 5:** el código de la IA no puede llamar al motor porque no lo ve. Es la garantía más fuerte posible, y es una regla del proyecto, no una preferencia. | Dos proyectos nuevos (`Asistente` y `Asistente.Tests`): arquitectura central. |
| El acceso a la red (HTTP) queda encerrado en un proyecto; la Web sigue sin salir a la red. | Hay que convertir sus propuestas (tipos propios con texto y fechas) a las de la Web. Es una función chica, en la Web. |
| Es lo que ya preveía la tabla de disparadores. | |

**Recomendación: opción B.** La diferencia con el ADR 0012, que eligió una carpeta: acá hay una regla del proyecto (la 5) que el compilador puede hacer cumplir; allá no había nada que proteger con un proyecto aparte.

```
src/PrevisionAR.Asistente/        NUEVO. Sin referencia al Motor ni a la Web.
  Proveedores/                    IProveedorDeIA, proveedor compatible con la API de OpenAI, direcciones locales.
  Envios/                         Permiso de envío externo y su registro (qué se mandó).
  Extraccion/                     Instrucciones fijas al modelo y lectura estricta de sus respuestas.
  Evidencia/                      Comprobación de citas y de números contra el texto original.
src/PrevisionAR.Web/
  Importacion/LectorDePdf.cs      NUEVO. PDF → texto por página (decisión 4). Sin IA.
  Importacion/                    PeriodoPropuesto suma una "Fuente" opcional (decisión 5).
  Components/Pages/Asistente.razor  NUEVO. Subir material, ver propuestas, faltantes y confirmaciones de envío.
tests/PrevisionAR.Asistente.Tests/  NUEVO.
```

El Asistente **recibe texto, nunca archivos**: la Web lee los documentos y le pasa el texto. Así no toca disco.

## Decisión 3 — Proveedor de IA: local por defecto, externo opcional

### Una interfaz, una implementación real y una falsa

```csharp
/// <summary>Un modelo de lenguaje al que se le pide texto. ADR 0014.</summary>
public interface IProveedorDeIA
{
    /// <summary>Para mostrar y registrar: "Local: http://127.0.0.1:11434 (llama3.1:8b)".</summary>
    string Descripcion { get; }

    /// <summary>Verdadero si la dirección no es de esta PC. Lo calcula el programa, no el usuario.</summary>
    bool EsExterno { get; }

    /// <summary>Para un proveedor externo exige un permiso emitido por la confirmación del abogado.</summary>
    Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion);
}

public sealed record PedidoAlModelo(string Instrucciones, string Contenido, string VersionDeLasInstrucciones);

public sealed record RespuestaDelModelo(string Texto, string Modelo);
```

- **Implementación real:** `ProveedorCompatibleConOpenAI(Uri direccion, string modelo, string? clave, HttpClient http)`. Habla el formato "chat completions" de la API de OpenAI, que entienden Ollama, LM Studio, llama.cpp, vLLM y la mayoría de los servicios de terceros. Es **la misma clase** para local y externo: cambia la configuración, y la guardia (decisión 3b) decide según la dirección.
- **Sin paquetes:** `HttpClient` y `System.Text.Json`, que vienen con .NET. Alternativas descartadas: el paquete oficial de OpenAI (solo su servicio y su versión de la API) y `Microsoft.Extensions.AI` (útil si se usaran varios formatos de proveedor; hoy hay uno solo). Se reevalúan si algún proveedor necesario no es compatible con ese formato.
- **Implementación falsa** (solo en tests): `ProveedorFalso`, con respuestas fijas por pedido. Es la razón de la interfaz: probar todo sin modelo y sin red, siempre igual.
- **Local por defecto:** `http://127.0.0.1:11434/v1` (Ollama). El programa **no trae un modelo** (pesan varios GB): si no hay un servidor local, el asistente dice "No se encontró un modelo de IA en esta PC" con instrucciones, y el resto del programa funciona igual. El asistente es opcional.
- **Qué es "local":** solo `127.0.0.1`, `::1` y `localhost`. Cualquier otra dirección, **incluido un servidor del propio estudio en la red** (192.168.x.x), se trata como externa: los datos salen de la PC. Lo decide una función pura con tests (`DireccionesLocales.EsLocal(Uri)`), nunca una casilla que marque el usuario.
- Para que las respuestas varíen lo menos posible: temperatura 0 y semilla fija cuando el proveedor lo admite. Igual **la IA no es determinística**, y por eso nada determinístico depende de ella.

### 3b — Privacidad del proveedor externo (lo decide el responsable)

1. **Apagado por defecto.** Para habilitarlo, el abogado va a "Configuración del asistente", escribe la dirección, el modelo y la clave, y acepta un aviso: "Los documentos que analice se van a enviar a {dirección}. Ese tercero puede guardarlos según sus condiciones. Usted es responsable de contar con autorización de su cliente."
2. **Confirmación antes de cada envío afuera.** Una ventana muestra: destino, modelo, qué documentos y páginas se mandan, cantidad de caracteres y el comienzo del texto. Botones "Enviar" y "Cancelar" (Cancelar por defecto). Sin confirmar, no hay envío. No existe "no volver a preguntar".
3. **El permiso viaja en el código:** `PermisoDeEnvio` solo lo crea la confirmación y vale para **un** pedido (el contenido que se confirmó, comparado por su huella SHA-256). El proveedor externo sin permiso, o con el permiso de otro contenido, no envía y lanza un error. Un test lo controla.
4. **Registro de envíos** en la base local (ADR 0012), tabla `envios_externos`: fecha y hora, destino, modelo, caso, documentos y páginas, cantidad de caracteres y huella SHA-256 del contenido. **No guarda el texto enviado** (sería otra copia de datos sensibles; el texto se puede reconstruir con los documentos y la huella prueba qué se mandó). Se ve en "Configuración del asistente" y se puede exportar.
5. **Local no pide confirmación** (no sale de la PC), pero la pantalla muestra siempre a qué dirección se está enviando.
6. **La clave del proveedor externo:** se guarda cifrada con la cuenta de Windows (DPAPI, paquete oficial `System.Security.Cryptography.ProtectedData`) o no se guarda y se pide en cada sesión. **Pregunta para el responsable** (es una dependencia nueva).
7. **Tapar datos antes de enviar (opcional, fase 4):** reemplazar el CUIL y el DNI de la persona por marcas (`[CUIL]`) antes de mandar afuera, con una función pura y probada. Los nombres no se pueden tapar de forma confiable; la confirmación lo aclara.
8. La guía de uso cambia: "El programa no usa internet, **salvo** que usted configure un asistente externo, y solo con su confirmación en cada envío."

## Decisión 4 — Cómo se lee un PDF

| Opción | Pros | Contras |
|--------|------|---------|
| **PdfPig** (paquete NuGet `PdfPig` de UglyToad, licencia Apache 2.0; ojo: `UglyToad.PdfPig` en NuGet NO es el oficial, solo .NET, sin bibliotecas nativas; recomendada) | Lee el texto de los PDF generados por computadora (como los de Mi ANSES y la mayoría de las certificaciones), con su página. Corre igual en Linux (CI) y Windows. También arma PDF, lo que permite crear PDF ficticios en los tests sin otro paquete. | **No lee PDF escaneados** (son imágenes): para eso hace falta OCR. |
| OCR con Tesseract | Lee escaneados. | Biblioteca nativa y archivos de idioma pesados; calidad variable en sellos y tablas. |
| OCR de Windows (`Windows.Media.Ocr`) | Viene con Windows, sin paquete. | Ata la Web a Windows (los tests del CI corren en Linux). |
| Mandar imágenes de las páginas a un modelo con visión | Lee escaneados y tablas. | Otro paquete para convertir páginas en imágenes; los modelos locales con visión son pesados; con un externo, las imágenes salen de la PC. |

**Recomendación: PdfPig ahora, sin OCR.** Si una página no tiene texto, se informa ("La página 3 de 'recibo.pdf' es una imagen escaneada; todavía no se puede leer") y va a la lista de lo no leído. El OCR va a un ADR aparte cuando haya muestras reales tapadas (lo mismo que dejó pendiente el ADR 0011).

- `LectorDePdf` vive en `Web/Importacion`, recibe los bytes y devuelve el texto **por página**. Es puro (sin disco ni Blazor), controlado por `CodigoPuroDeLaWebTests`, con un tamaño máximo.
- **Sirve sin IA:** el texto del PDF de la historia laboral de Mi ANSES entra directo al importador determinístico del ADR 0011. Es la primera entrega útil (fase 1) y no envía nada a ningún modelo.
- Los documentos subidos **no se guardan** en la base ni en disco: viven en memoria mientras dura la sesión. Guardarlos con el caso es otra decisión de privacidad (pregunta).

## Decisión 5 — Reuso de la propuesta con revisión (ADR 0011)

La IA no inventa una pantalla nueva para los datos: usa el mismo circuito del importador.

1. La IA responde en **JSON con un esquema fijo** (lista de períodos con empleador, desde, hasta, tipo y cita; datos de la persona con cita; tipo de cada documento).
2. `Extraccion/` lo lee **en forma estricta**: JSON inválido, fechas imposibles, valores desconocidos o campos faltantes no se adivinan; esa propuesta se descarta y se informa ("La IA devolvió un período que no se pudo leer").
3. `Evidencia/` comprueba cada cita **contra el texto original del documento**: la cita tiene que aparecer literalmente (normalizando espacios) en la página indicada, y las fechas y el empleador propuestos tienen que estar en esa cita. Si no, la propuesta **no se ofrece como dato**: pasa a "Señalado por la IA, no encontrado en el documento".
4. La Web convierte lo que pasó a `PeriodoPropuesto` (ADR 0011), que suma un campo opcional **`Fuente`** ("historia-laboral.pdf, pág. 2: «…»"), y lo muestra en la **misma tabla** con "Revisar", "Agregar a la tabla" y "Reemplazar la tabla". Origen: "Con aportes" por defecto, como hoy (pregunta 46 del previsionalista sigue abierta).
5. Si el documento es una historia laboral que también entiende el importador determinístico, se muestran las **diferencias** entre las dos lecturas: donde no coinciden, se marca para revisar.
6. Fecha de nacimiento y sexo propuestos se muestran al lado del valor actual del formulario, con su cita, y solo cambian si el abogado toca "Usar este dato".
7. Recién con los datos en el formulario el abogado toca **"Calcular"**: el motor recibe exactamente lo mismo que con la carga a mano.

## Decisión 6 — Lista de documentos faltantes

**La lista de lo que debería estar no la decide la IA.** Es conocimiento previsional (regla 1) y sale de una ficha nueva (por ejemplo `R0xx — Documentación del caso`), con fuente (requisitos de ANSES para iniciar el trámite) y validada por el previsionalista.

- **Lista fija (determinística):** documentos que corresponden según los datos del caso. Ejemplos a confirmar en la ficha: DNI, historia laboral de ANSES, certificación de servicios y remuneraciones de cada empleador en relación de dependencia, comprobantes de aportes como autónomo, partidas de nacimiento de hijos (si se usa R003) y certificación de servicios diferenciales (si se marcó la casilla de R008). Vive como regla con su ficha y sus tests; si depende de reglas del motor, en el motor, con trazabilidad.
- **Qué aporta la IA:** propone el **tipo** de cada documento subido ("parece una certificación de servicios de Empresa A"), que el abogado confirma o corrige. Con los tipos confirmados, la lista fija marca qué falta.
- **Huecos de la historia laboral:** se calculan sin IA (meses sin ningún período entre el primero y el último).
- **Observaciones de la IA** ("el recibo de marzo de 2005 está cortado", "el nombre del empleador no coincide entre dos documentos"): se muestran **aparte**, rotuladas "Sugerencias de la IA, no verificadas", y cada una con su cita comprobada.

### Riesgo de que la IA invente datos

| Riesgo | Mitigación |
|--------|-----------|
| Inventa un período o una fecha | Sin cita literal en el documento, no se ofrece como dato (decisión 5, paso 3). Todo pasa por la revisión del abogado |
| Interpreta mal un dato que sí está (por ejemplo, confunde fecha de egreso con fecha de emisión) | La cita se muestra al lado; diferencias con el importador determinístico marcadas; revisión obligatoria |
| Dice que falta un documento que no hace falta (o al revés) | La lista de faltantes es determinística y sale de una ficha; las sugerencias de la IA van aparte y rotuladas |
| Explica el informe con números distintos | Cada número de la explicación tiene que figurar en el informe; si no, la explicación no se muestra y se avisa. La explicación nunca se imprime como parte del informe |
| Respuesta distinta cada vez | Temperatura 0 y semilla; se registra modelo y versión de las instrucciones en cada propuesta; el resultado del motor no depende de la IA |

## Cómo se prueba

En `tests/PrevisionAR.Asistente.Tests` y `tests/PrevisionAR.Web.Tests`, **siempre con `ProveedorFalso`**: sin red, sin modelo y con el mismo resultado en cada corrida. Todo con datos ficticios.

- **Lectura estricta:** respuestas válidas, JSON roto, fecha imposible, tipo desconocido, campo faltante, texto antes o después del JSON. Ninguna se "arregla" en silencio.
- **Citas:** una cita que está en la página → se ofrece; una cita inventada, en otra página, o con fechas que no figuran en la cita → va a "no encontrado".
- **Números de la explicación:** un número ausente en el informe descarta la explicación.
- **Direcciones:** `127.0.0.1`, `::1`, `localhost` son locales; `192.168.0.10`, `10.0.0.5`, un dominio público, `127.0.0.1.ejemplo.com` y `localhost.ejemplo.com` son externas.
- **Guardia:** externo apagado → no hay pedido; externo sin permiso → no hay pedido; permiso de otro contenido → no hay pedido; con permiso → un pedido y una fila en el registro con su huella. El `ProveedorFalso` cuenta los pedidos que recibió.
- **Instrucciones al modelo:** el texto fijo de las instrucciones tiene su versión y un test que falla si cambia sin subir la versión (los cambios son deliberados y quedan registrados en las propuestas).
- **PDF:** con PDF ficticios armados en el test con PdfPig: texto por página, página sin texto informada, archivo que no es PDF, tamaño máximo.
- **Ida a la tabla:** una respuesta falsa de períodos termina en `PeriodoPropuesto` con `Fuente`, y aceptar la propuesta deja las mismas filas que la importación por texto.
- **Prueba manual con un modelo real** (fuera del CI): instrucciones en el ADR de implementación para probar con Ollama y un documento ficticio.

### Tests de arquitectura que se agregan

| Test | Qué protege |
|------|-------------|
| El ensamblado `PrevisionAR.Asistente` no referencia `PrevisionAR.Motor` ni `PrevisionAR.Web` | Regla 5: la IA no puede calcular. Lo garantiza también el compilador |
| `Motor_Referencias_SoloUsaEnsambladosDelFramework` (ya existe) y `HttpClient` y `PdfPig` prohibidos en `CodigoDelMotorTests` | Regla 3 |
| `HttpClient` solo aparece en `PrevisionAR.Asistente/Proveedores` (ni en la Web ni en otra carpeta) | Un único lugar por donde algo puede salir de la PC |
| `PdfPig` solo en `Web/Importacion/LectorDePdf.cs` | Un lugar obvio para leer PDF |
| Las páginas de la Web no llaman a `EvaluacionDeDerecho` desde `Asistente.razor` | El cálculo sigue en la pantalla de carga, después de aceptar (complementa `WebUsaElOrquestadorTests`) |

## Plan por fases

Cada fase es uno o más PR chicos, con build, tests, CI en verde y revisión del agente `revisor-de-codigo`. Ninguna empieza sin el "sí" del responsable a sus preguntas.

| Fase | Qué entrega | Depende de | Criterios verificables |
|------|-------------|-----------|------------------------|
| 0 | Este ADR aprobado, issue creado, preguntas al previsionalista (lista de documentos, muestras tapadas de PDF) | Responsable | Preguntas cargadas en `docs/conocimiento/preguntas-previsionalista.md` |
| 1. PDF sin IA | Abrir el PDF de la historia laboral en el importador del ADR 0011 (`LectorDePdf` con PdfPig) | Aprobar PdfPig | PDF ficticio → mismas propuestas que pegar su texto; página escaneada informada; el motor no cambia |
| 2. Leer documentos con IA local | Proyecto `Asistente`, proveedor local, extracción con citas comprobadas, revisión en la tabla con `Fuente` | Aprobar proyecto nuevo | Con `ProveedorFalso`: citas inventadas nunca llegan a la tabla; sin servidor local, mensaje y el resto anda; tests de arquitectura en verde |
| 3. Faltantes | Ficha `R0xx — Documentación del caso`, lista determinística, tipos de documento propuestos por la IA, huecos, sugerencias rotuladas | Ficha revisada; respuestas del previsionalista | Cada criterio de la ficha con su test; sugerencias de la IA separadas de la lista fija |
| 4. Proveedor externo | Configuración, confirmación por envío, permiso, registro en la base, clave | ADR 0012 implementado; respuestas de privacidad | Tests de la guardia; registro con huella; guía de uso actualizada |
| 5. Explicar el informe | Explicación en lenguaje simple con control de números | Fase 2 | Número ausente → explicación descartada; no sale en la impresión |
| Después | OCR, imágenes, recibos de sueldo | ADR aparte con muestras reales | — |

## Consecuencias

- El abogado puede subir material y recibir una propuesta de datos con la cita de dónde salió cada uno, sin perder el control: nada llega al motor sin que lo acepte.
- La regla 5 queda protegida por el compilador (el Asistente no ve al motor) y por la comprobación de citas.
- Se suman dos proyectos (`Asistente` y sus tests) y, según las respuestas, dos paquetes (PdfPig y, quizá, `ProtectedData`).
- Con proveedor externo, la promesa "no usa internet" pasa a tener una excepción explícita, confirmada en cada envío y registrada.
- La calidad depende del modelo que use el abogado; un modelo local chico en una PC común puede ser lento o flojo. Por eso todo es opcional y la carga a mano sigue siendo el camino principal.

## Decidido por el responsable (05/12/2026)

- **Cuándo:** después de la base SQLite y el instalador. Primero la fase 1 (leer el PDF sin IA) y después las fases con IA.
- **Proveedor externo:** se **tapan el CUIL, el DNI y el nombre** antes de enviar, y el registro guarda **solo la huella**, no el texto.
- **Clave del proveedor externo:** se guarda cifrada con la cuenta de Windows (no eligió pedirla en cada sesión).
- **Documentos subidos:** se descartan al cerrar (no eligió guardarlos con el caso).

## Decidido por el responsable (05/12/2026, segunda parte)

Aprobó los cuatro puntos pendientes:

1. **Arquitectura central:** proyecto `PrevisionAR.Asistente` que no referencia al motor.
2. **Dependencia:** PdfPig para leer PDF (fase 1, sin IA).
3. **Dependencia:** `System.Security.Cryptography.ProtectedData` para guardar cifrada la clave del proveedor externo (fase 4).
4. **Privacidad, red del estudio:** un servidor en la red del estudio cuenta como externo, con confirmación antes de cada envío.

**Equipos de los abogados:** PC comunes de oficina con Windows. Consecuencia para la fase 2: el proveedor local apunta a modelos chicos (que corren en el procesador, sin placa de video dedicada), la guía advierte que puede ser lento y la carga a mano y el importador siguen siendo el camino principal. El modelo concreto se propone en la fase 2, probado contra PDF ficticios.
