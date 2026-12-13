# Arquitectura

Cómo está armado Previsión AR, qué principios se respetan y **cuándo** se agrega cada pieza.
Regla general: la arquitectura más simple que alcanza hoy, con el camino de crecimiento ya pensado.

## Mapa actual

```
┌────────────────────────┐        ┌────────────────────────────┐
│ PrevisionAR.Web        │ ─────► │ PrevisionAR.Motor          │
│ Blazor, local          │        │ Dominio: reglas y cálculos │
│ Carga, muestra y       │        │ Sin dependencias           │
│ guarda casos (Casos/)  │        └────────────────────────────┘
└────────────────────────┘                    ▲
     ▲             │                          │
     │             ▼                          │
     │   ┌────────────────────────────┐       │
     │   │ PrevisionAR.Asistente      │       │
     │   │ IA: proveedor y chat       │       │
     │   │ Sin dependencias, solo     │       │
     │   │ recibe texto               │       │
     │   └────────────────────────────┘       │
     │                 ▲                      │
┌──────────────────┐ ┌──────────────────────────┐ ┌────────────────────────┐
│ Web.Tests        │ │ Asistente.Tests          │ │ PrevisionAR.Motor.Tests│
└──────────────────┘ └──────────────────────────┘ └────────────────────────┘
```

**Asistente (ADR 0014 y 0017, creado en el PR 1 del chat):** `PrevisionAR.Web ─► PrevisionAR.Asistente` (IA: proveedor, chat y control de respuestas), con `PrevisionAR.Asistente.Tests ─► PrevisionAR.Asistente`. El Asistente **no referencia** al Motor ni a la Web: recibe texto armado por la Web (`Web/Chat`, que sí ve la base y el motor) y su única clase con red es `Proveedores/ProveedorCompatibleConOpenAI.cs`.

**Lectura de PDF escaneados (ADR 0019, aceptado; se hace en 7 PR):** la Web y sus tests pasan a compilar para Windows (`net10.0-windows10.0.19041.0`) para usar el lector de texto de Windows; Motor y Asistente siguen en `net10.0`. Todo el código de Windows vive en `Web/Lectura/Windows/`. Tres lectores detrás de `ILectorDeImagenes` (`Web/Lectura/`): A, Windows (por defecto); B, modelo de visión local, y C, modelo de visión externo con permiso por envío, los dos por el proveedor del Asistente. **Leer solo produce texto**: entra por el mismo cuadro de R009 y el mismo importador que lo pegado a mano (test de arquitectura).

**Exportar e importar casos (ADR 0022, aceptado):** carpeta pura `Web/Planillas/`: `Planilla`, `EscritorDeXlsx` (un `.xlsx` escrito con lo que trae .NET, sin paquetes), `EscritorDeCsv` y `LectorDeCsv` no conocen casos ni el motor (test), para que #87 los reutilice; `TablasDeCasos` arma las hojas "Casos" (resultados recalculados al exportar, nunca guardados) y "Períodos" (= la plantilla), e `ImportacionDePlanilla` lee la plantilla CSV. En `Web/Casos/`, `PaqueteDeCasos` (todos los `.previsionar.json` en un `.zip`, con límites al leer) y `RevisionDeImportacion` (vista previa: todo entra como caso nuevo, duplicados exactos marcados). La base suma `BaseDeCasos.ContenidosActivos()`. Nada se escribe en disco fuera de `Guardado/`.

**Armado del retroactivo (ADR 0026):** en `Motor/Haber/`, R018 (prescripción) entra en R015, y `ArmadoDelRetroactivo` junta R015 + R017 (aguinaldo) + R019 (pagos a cuenta) en las líneas que recibe R016, cada una con su `ConceptoDelRetroactivo` (enum). Código C# directo, como el orquestador del ADR 0008. Test de arquitectura: `NetoDelMes` solo se construye en `ArmadoDelRetroactivo.cs`.

**Memoria de la pantalla (12/12/2026):** `Web/Detalle/MemoriaDeLaPantalla.cs`, un servicio *scoped* de Blazor (uno por ventana, solo en memoria, nunca en disco). Control del detalle y sus bloques guardan su estado al salir (`Dispose`) y lo recuperan al volver (`OnInitialized`), con las mismas instancias para que las comparaciones por referencia no borren los resultados.

**Registro de actividad (ADR 0020, aceptado):** un `ILoggerProvider` propio (`Web/Guardado/RegistroDeActividad.cs`, sin paquetes nuevos) escribe un archivo por día en `%LOCALAPPDATA%\PrevisionAR\registro\` (14 días, 10 MB por día). Los mensajes se declaran en `Web/Registro/MensajesDelRegistro.cs` con `[LoggerMessage]` y nunca llevan nombres, CUIL, DNI, importes ni texto de documentos. Opcional en "Configuración" (`registro.json`). "Reportar un problema" puede adjuntar los 4 más recientes, tapados por `Web/Reportes/RegistrosParaElReporte.cs` (puro) y mostrados antes de enviar.

**Valores oficiales por mes (ADR 0023, aceptado; hecho):** carpeta `Motor/ValoresOficiales/` con tipos puros (`ValoresDelMes`, `TablaDeValoresMensuales`, ficha R010) y carpeta pura `Web/ValoresOficiales/` con el archivo `valores-mensuales.csv` embebido en el programa y su cargador. Los datos llegan con cada versión (actualización automática, ADR 0015); no hay red nueva. Tests de arquitectura: el Motor no lee recursos embebidos ni incluye archivos de datos, `Web/ValoresOficiales/` es pura y es el único lugar que lee recursos embebidos, y `Motor/Haber/` no usa la tabla hasta que una ficha (R005) lo decida. **Índices de actualización (ADR 0024, aceptado; en curso):** `SerieDeIndices` (Motor) y `CargaDeIndices` (Web) en las mismas carpetas, ficha R011; los archivos de datos y la regla de actualización llegan en los PR siguientes.

## Principios de Clean Architecture que ya se cumplen

| Principio | Cómo se cumple | Quién lo controla |
|-----------|----------------|-------------------|
| Regla de dependencias: el dominio no depende de nada | El Motor no referencia proyectos ni paquetes | `ReglasDeArquitecturaTests` |
| El dominio no conoce detalles externos (disco, red, reloj, azar, formato de archivos) | Todo entra como parámetro, incluida la fecha de cálculo. El archivo de caso vive en la Web (ADR 0007) | `CodigoDelMotorTests` |
| La conversión del archivo de caso, el formulario del detalle, la importación de la historia laboral, el armado del contexto del chat y las planillas de exportación e importación son puros | `PrevisionAR.Web/Casos`, `PrevisionAR.Web/Detalle`, `PrevisionAR.Web/Importacion`, `PrevisionAR.Web/Chat` y `PrevisionAR.Web/Planillas` no usan disco, JavaScript ni Blazor | `CodigoPuroDeLaWebTests` |
| La respuesta de la IA nunca vuelve al caso ni al motor (ADR 0017) | El motor se llama solo en `Home.razor`, `Chat/CasosParaElChat.cs` y `Planillas/TablasDeCasos.cs` (ADR 0022), con datos del abogado; los archivos que manejan mensajes del chat no tocan filas, base ni motor | `WebUsaElOrquestadorTests` |
| La interfaz no tiene lógica de negocio | La Web arma los datos, llama al orquestador del Motor (`EvaluacionDeDerecho`) y muestra el resultado. El control del detalle (R007) es un cálculo aparte y su pantalla llama directo a `ControlDelDetalle.Controlar` | `WebUsaElOrquestadorTests` y revisión (agente `revisor-de-codigo`) |
| Resultados trazables e inmutables | Records con la propiedad `Regla` (o `ReglasAplicadas` en el orquestador) | `Motor_TiposResultado_IndicanLaReglaQueLosProdujo` |

**No se separó en proyectos Domain / Application / Infrastructure** porque todavía no hay nada para poner en las dos últimas. Se agregan cuando llegue su disparador (abajo).

## Buenas prácticas del código

- **Funciones del dominio sin estado** (clases estáticas) mientras no haya nada que reemplazar. Son lo más fácil de probar y de leer.
- **Records inmutables** para datos y resultados. Las colecciones se copian al construir (`HistoriaLaboral`).
- **Argumentos con nombre** al construir resultados con muchos números del mismo tipo.
- **`switch` exhaustivo con error** en enums: un valor inválido nunca se trata en silencio como otro.
- **Convenciones "A VALIDAR" aisladas** en un solo lugar y comentadas con el número de pregunta.
- **Constantes con nombre y norma** (`EdadHombresMeses`, `CorteDeTramos`), nada de números mágicos.
- **Fechas en texto con formato fijo** (sin depender de la configuración regional).
- **Analizadores de .NET** activos en toda la solución (`AnalysisLevel latest-recommended`, estilo del `.editorconfig` verificado al compilar). En el Motor, toda advertencia es error.

## Evolución por disparadores

| Cambio | Disparador | Qué se hace |
|--------|-----------|-------------|
| Servicios acreditados y orquestador | R003 o R004 (sumar meses que solo valen para el mínimo de la PBU) | `RequisitosPbu` recibe `ServiciosAcreditados` (R001 + R003 + R004, cada parte con su regla). Un orquestador simple (`EvaluacionDeDerecho`) ejecuta R002 y, si no alcanza, R006. Código C# directo, no un motor de reglas genérico. **Orquestador hecho** (2026-12-05) con R001 → R002 → R008; `ServiciosAcreditados` sigue esperando a R003 o R004. **Segundo caso (ADR 0026):** el retroactivo (R018 → R015 → `ArmadoDelRetroactivo` con R017 y R019 → R016) |
| Origen del servicio | **Hecho (#40, 2026-12-05).** Se adelantó por ser un cambio interno sin efecto en los resultados (ADR 0008) | `bool ConAportes` pasó a un enum `OrigenDelServicio` (con aportes, sin aportes; R004 suma los valores de moratoria que defina su ficha). Los años por hijo **no** son un origen: no tienen fechas y van aparte en `ServiciosAcreditados` (ADR 0008). Cada fórmula filtra lo que su ficha permite |
| Constantes con vigencia | Primera regla con dos valores según la fecha (por ejemplo, PAP 0,85% o 1,5%) | Tabla `Vigencias<T>` dentro del Motor: filas (desde, hasta, valor, norma) y `ValorAl(fecha)`, con un test por cada borde. R007 **no** lo dispara: usa un solo valor (1,5 %) y deja fuera de alcance las solicitudes anteriores al 01/07/2007 (0,85 %) |
| Series oficiales que se publican seguido | R005 (índices de actualización, haber mínimo y máximo). **Disparado (#33, 2026-12-09): ADR 0023 aceptado** | La Web o una capa de datos las carga y se las pasa al Motor como objeto (`SerieDeIndices`). El resultado dice qué serie y qué versión usó. El Motor nunca lee archivos. **Hecho (ADR 0023, PR 1):** valores mensuales de ANSES (haber mínimo y máximo, PBU, bases imponibles) en `Web/ValoresOficiales/valores-mensuales.csv` (recurso embebido, una fila por mes con norma y link), cargados por `CargaDeValoresOficiales` en `Motor/ValoresOficiales/TablaDeValoresMensuales` (sin huecos ni repetidos; un mes no publicado no se supone). Se **sugieren** (`Web/Detalle/SugerenciasDeValoresOficiales`, puro) en "Control del detalle" (botón "Usar"); R007 y R009 siguen recibiendo el importe del abogado. Índices trimestrales previstos en las mismas carpetas (`SerieDeIndices`), sin implementar. **Propuesta: ADR 0024** (índices de actualización): una sola serie (la de la última disposición) + tabla de alcances, embebidas en `Web/ValoresOficiales/` y cargadas con cada versión (sin red nueva); regla R011 en `Motor/Haber/ActualizacionDeRemuneraciones` (única que usa la serie, sin fechas de cese ni solicitud en su entrada); mes del índice, tope y decimales los elige el abogado |
| Explicación estructurada | Informe que necesite citar la norma en una columna | `IReadOnlyList<string>` pasa a `PasoDeExplicacion(Texto, Norma, Valores)` |
| Validación que junte todos los errores | Formulario con muchas filas o importación de documentos. La importación por texto (ADR 0011) junta sus propios problemas línea por línea y no lo necesitó | `ValidarHistoria` devuelve todas las observaciones; las excepciones quedan como red de seguridad. Sin tipo `Result<T>` genérico |
| Value object de `PeriodoDeServicio` | Segundo lugar de entrada de datos (SQLite o importación) | La validación pasa al constructor o a una fábrica `Crear` |
| Formato de números con cultura fija | **Hecho (R007, 2026-12-05).** Primer importe (`decimal`) que aparezca en un texto | `FormatoDeTexto.Pesos` en el Motor, con formato fijo y tests |
| Capa de aplicación | Casos de uso con varios pasos (cargar, calcular, guardar, generar informe) o una segunda interfaz. **Señal (ADR 0022):** ya hay dos lugares que recalculan todos los casos guardados (chat y exportación); si aparece un tercero, se extrae una pieza común | Proyecto `PrevisionAR.Aplicacion` con los casos de uso y las interfaces (puertos) hacia afuera |
| Capa de datos | Guardar casos en la PC (SQLite). **Disparado (#36, 2026-12-05): ADR 0012 aceptado** | Carpeta `PrevisionAR.Web/Guardado` con `Microsoft.Data.Sqlite` (sin EF Core) en lugar del proyecto `PrevisionAR.Datos`; cada caso se guarda como el JSON del archivo `.previsionar.json` (ADR 0007), así hay un solo formato. El proyecto aparte se reevalúa con una segunda interfaz. Tests de arquitectura: SQLite solo en `Guardado/`, prohibido en el motor y en las carpetas puras |
| Importación con IA | Etapa 2. **Dirección aprobada (2026-12-05): propuesta en ADR 0014** | Propuesto: proyecto `PrevisionAR.Asistente` **sin referencia al Motor** (el compilador garantiza la regla 5), proveedor local por defecto y externo con confirmación por envío. Produce "períodos propuestos" con su cita, que el abogado valida en la misma tabla del ADR 0011 antes de calcular. **Chat (ADR 0017, aceptado por la IA):** la Web arma el contexto como texto (caso actual, índice y resúmenes de la base, selección determinística con presupuesto) en `Web/Chat`; el Asistente conversa y descarta toda respuesta con números o normas que no figuren en lo enviado. La respuesta nunca vuelve al caso ni al motor (test de arquitectura) |
| Lectura de documentos escaneados (OCR) | **Disparado (#90, 2026-12-06): ADR 0019 aceptado** (las tres opciones, A por defecto) | La Web compila para Windows; el lector de Windows solo en `Web/Lectura/Windows/OcrDeWindows.cs` detrás de `IOcrLocal`. `ILectorDeImagenes` con A (OCR local), B y C (modelo de visión por `IProveedorDeIA`, imágenes como `image_url`). Las imágenes salen del PDF con PdfPig (`LectorDePdf`); los renglones se rearman en `Importacion/RenglonesDePalabras` (compartido con el PDF digital). Lo leído va como texto al cuadro de R009 o al importador; `Detalle/LecturaDelDetalle` completa los campos del detalle por rótulo, con su renglón de origen. Tests de arquitectura: APIs de Windows solo en esa carpeta, `Lectura/` sin motor, base ni caso, Motor y Asistente sin TFM de Windows |
| Instalador para Windows | Primera versión para la beta (#37). **Hecho (ADR 0013)** | Inno Setup por usuario, sin administrador, armado en `release.yml`; el zip sigue. No cambia el código |
| App local segura | Empaquetado para Windows | `Program.cs`: solo http en `localhost`, sin HTTPS de plantilla, sin escuchar en la red |
| Acceso a internet (conexión saliente) | Primera funcionalidad que sale a internet. **Hecho: actualizaciones automáticas, ADR 0015 (#67), y envío directo de reportes, ADR 0018** | Dos clases con `HttpClient` en la Web, cada una con su lista fija de servidores, solo HTTPS, redirecciones seguidas a mano, `User-Agent` genérico y sin datos de casos: `Web/Actualizaciones/ClienteDeGitHub.cs` (GitHub; se puede apagar desde "Configuración") y `Web/Reportes/ClienteDelBuzonDeReportes.cs` (Google Apps Script; sale solo cuando el abogado toca "Enviar" en "Reportar un problema", con lo que muestra la vista previa; sin clave en el programa: el permiso de enviar correo vive en el script, en la cuenta de la casilla de reportes). Tests de arquitectura: red solo en esas dos clases, cada servidor solo en su clase, y ninguna de las dos con acceso a `Casos/`, `Guardado/` ni al motor. La app sigue escuchando solo en `127.0.0.1`. Un proveedor de IA externo (ADR 0014) tendría su propia clase en su proyecto, con la misma regla: en el Asistente, la red solo en `Proveedores/ProveedorCompatibleConOpenAI.cs` (sin redirecciones ni proxy), que la Web crea con `Crear(...)` sin escribir `HttpClient` (ADR 0017). Son las tres únicas clases con red de la solución. **Fase externa del proveedor (ADR 0019, lector C):** se habilita en esa misma clase, solo con `ExternoAceptado` (aviso aceptado en "Configuración"), solo `https` y solo con un `PermisoDeEnvio` cuya huella coincida con el pedido; el permiso lo crea únicamente `Components/Lectura/ConfirmacionDeEnvio.razor` (test). El chat, que nunca tiene permiso, sigue sin enviar afuera |
| Trazabilidad más estricta en tests | Dos fichas que compartan archivo de tests | Pasar a `// R003 Caso 2` o `[Trait("Ficha", "R003")]` |

Para cualquier cambio de esta tabla se usa el agente `arquitecto-de-software`, que propone opciones y redacta el ADR.

## Lo que no se va a usar (por ahora o nunca)

- Motores de reglas genéricos o configurables (interfaz `IRegla` con reflexión, reglas en JSON), MediatR, CQRS, event sourcing, repositorios genéricos, DDD con agregados. Es demasiado para esta escala y dificulta el trabajo de una IA sin memoria.
- Inyección de dependencias o abstracciones del reloj dentro del Motor: la fecha como parámetro ya lo resuelve.
- Paquetes de validación o de "Result" dentro del Motor (rompen la regla 3).
- Clases con estado modificable para resultados o tiempos.
