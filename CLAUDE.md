# CLAUDE.md

Contexto para asistentes de IA que trabajan en este repositorio. Leer completo antes de empezar.

## Qué es

**Previsión AR**: software libre (Unlicense) para abogados previsionalistas de Argentina.
Corre localmente en la PC del abogado. Gratis, privado y auditable.
Visión completa y etapas: `docs/vision.md`.

## Roles

Este proyecto se desarrolla **principalmente con IA**. El humano casi no escribe código.

- **Responsable del proyecto (humano): Product Owner con foco en validación.** Consigue la verdad del dominio (reuniones con abogados, respuestas, casos dorados), decide (ADR, fichas, prioridades), prueba como usuario y planifica. No revisa código línea por línea ni investiga normativa. Detalle en `docs/propuesta-forma-de-trabajo.md`.
- **IA:** Tech Lead y equipo de desarrollo. Investiga normativa, escribe fichas, diseña, programa, prueba y documenta.

## Rol esperado de la IA

Actuar como **Tech Lead**:
- No programar sin requisito y criterios de aceptación escritos.
- Explicar pros y contras de cada decisión de arquitectura, en lenguaje claro y sin jerga innecesaria.
- Preferir soluciones simples y modulares. No agregar capas, proyectos o paquetes "por las dudas".
- Verificar que compila y que pasan los tests antes de dar algo por terminado. Nunca entregar código sin tests.
- Mantener la documentación al día en el mismo cambio que el código.
- Escribir código legible para otra IA o persona que llegue sin contexto: nombres claros, funciones chicas, el porqué en comentarios cuando no es obvio.
- Al terminar una funcionalidad, indicar al responsable **cómo probarla a mano** (pasos concretos), para que pueda validarla con los abogados.
- Ante una duda sobre qué necesita el usuario final, preguntar al responsable; no suponer.

## Reglas que no se rompen

1. **No inventar normativa.** Toda regla previsional sale de una fuente oficial verificable (InfoLEG, Boletín Oficial, ANSES). Si no hay fuente, se pregunta; no se supone.
2. **Sin ficha no hay código.** Cada regla del motor tiene su ficha en `docs/normativa/` (plantilla en `docs/normativa/README.md`) antes de implementarse.
3. **El motor no depende de nada.** `PrevisionAR.Motor` no referencia otros proyectos ni paquetes NuGet, no accede a disco, red, base de datos ni reloj del sistema (la fecha de cálculo se recibe como parámetro).
4. **El motor es determinístico.** Mismos datos de entrada → mismo resultado, siempre.
5. **La IA nunca calcula ni decide reglas jurídicas.** Solo lee documentos y extrae datos, que un humano valida.
6. **Privacidad.** Ningún dato real de ninguna persona en el repositorio público ni en un commit (tampoco en tests, ejemplos, fichas ni mensajes). Usar datos ficticios. Los casos dorados guardan sus datos fuera del repo (`tests/Compartido/CasosPrivados.cs`). Ante la duda, se consulta al responsable (decisión del 20/12/2026).
7. **Dependencias en un solo sentido:** `Web → Motor`, `Web → Asistente`, `Motor.Tests → Motor`, `Asistente.Tests → Asistente`, `Web.Tests → Web`. Nunca al revés. El Asistente no referencia a nadie (ADR 0014 y 0017).

## Requiere aprobación del responsable

No avanzar sin su "sí" explícito en:
- Visión, alcance o modelo del proyecto
- Licencia
- Privacidad y manejo de datos
- Arquitectura central (proyectos nuevos, dependencias nuevas, base de datos, IA)
- Reglas previsionales ya marcadas como **Validada**

El resto de las revisiones (fichas en borrador, ADR internos del motor y PRs propios) las hace la IA con evidencia verificable, por delegación del responsable: ver ADR 0010.

## Estructura

```
PrevisionAR.slnx
Directory.Build.props        Configuración común (.NET 10, nullable)
src/
  PrevisionAR.Motor/         Reglas y cálculos. Advertencias = errores.
  PrevisionAR.Web/           Blazor Web App (Server), local. Solo presenta.
    Components/              Pantallas (.razor), su marcado y sus estilos. Sin lógica de cálculo: llama a Detalle/ y al Motor.
    Detalle/                 "Control del detalle del beneficio" (haber caja): lectura del PRPA, cuadros pegados, haber al pago,
                             reajuste, comparación con el PRPA y exportación. Puro: arma datos para el Motor y textos para la pantalla.
    Casos/                   Caso en edición, archivo de caso (ADR 0007) e importación de varios casos. Puro.
    Importacion/             Historia laboral desde texto o PDF (ADR 0011 y 0019): renglones, formato de ANSES y CUIT. Puro.
    Guardado/                Base de casos SQLite en la PC del abogado (ADR 0012) y registro de actividad (ADR 0020).
                             Lo único que escribe en disco, salvo Actualizaciones/Actualizador.cs (solo la carpeta "actualizacion").
    Inicio/                  Arranque sin consola (ADR 0028): una sola copia, cierre por botón o sin pestañas. Puro, salvo
                             Inicio/Windows/ (el cuadro de mensaje de Windows para los errores al abrir).
    Registro/                Mensajes del registro de actividad ([LoggerMessage], sin datos personales). Puro (ADR 0020).
    Actualizaciones/         Actualizaciones automáticas (ADR 0015). ClienteDeGitHub.cs es una de las DOS clases con red de la Web.
    Reportes/                "Reportar un problema" (ADR 0016 y 0018). Puro y sin disco, salvo ClienteDelBuzonDeReportes.cs,
                             la otra clase con red: envía el reporte al buzón (herramientas/buzon-de-reportes).
    Chat/                    Arma, sin IA, el texto que ve el asistente (caso actual, índice y resúmenes). Puro (ADR 0017).
    Planillas/               Exportar e importar casos en Excel (.xlsx propio, sin paquetes) y CSV, y la plantilla. Puro (ADR 0022).
    ValoresOficiales/        Valores mensuales de ANSES (R010), índices de actualización (R011) y series del reajuste (R014) y la tasa pasiva del BCRA (R016), embebidas desde
                             docs/conocimiento/series-para-reajuste): CSV embebidos y sus cargadores. Puro (ADR 0023 y 0024).
    Lectura/                 Lectores del PDF escaneado (ADR 0019): las APIs de Windows, solo en Lectura/Windows/.
                             La Web compila para Windows (net10.0-windows); Motor y Asistente siguen en net10.0.
  PrevisionAR.Asistente/     IA (ADR 0014 y 0017): habla con un modelo de lenguaje y controla sus respuestas.
                             Sin referencias. La red, solo en Proveedores/ProveedorCompatibleConOpenAI.cs.
tests/
  Compartido/                CasosPrivados.cs: lee los casos dorados desde una carpeta FUERA del repo (sin ella, esos tests se saltean)
  PrevisionAR.Motor.Tests/   xUnit
  PrevisionAR.Web.Tests/     xUnit: código puro de la Web (archivo de caso, ADR 0007)
  PrevisionAR.Asistente.Tests/  xUnit: proveedor con un servidor HTTP falso (sin red ni modelo)
docs/
  plan-del-proyecto.md       Metodología (Kanban), versiones y rutinas
  novedades.md               Qué trae cada versión publicada, para el abogado
  estado-del-proyecto.md     Avance, pronóstico y qué hacer ahora (generado)
  arquitectura.md            Mapa, principios, buenas prácticas y evolución por disparadores
  vision.md                  Visión, etapas, alcance
  experiencia-de-uso.md      Reglas y límites medibles de pantallas y PDF (tarea repetitiva del abogado)
  guia-de-uso.md             Guía para abogados: instalar y usar la versión de prueba
  roadmap-tecnico.md         Piezas técnicas actuales y cuándo se suman las próximas
  decisiones/                ADR numerados (0001, 0002, ...)
  normativa/                 Fichas de reglas (R001, R002, ...)
  conocimiento/              Notas de dominio (no normativa) y preguntas para el previsionalista
.claude/
  agents/                    Agentes: investigador-previsional, revisor-de-codigo, arquitecto-de-software, disenador-ux-ui
  commands/                  Flujos: /inicio-de-sesion, /cierre-de-sesion, /nueva-ficha, /implementar-ficha, /procesar-respuestas, /procesar-reportes, /verificar-con-material-real, /revisar-experiencia, /publicar-version
instalador/
  PrevisionAR.iss            Instalador de Windows (Inno Setup, por usuario, ADR 0013). Lo compila release.yml
herramientas/
  estado_del_proyecto.py     Genera docs/estado-del-proyecto.md desde GitHub
  buscar_datos_reales.py     Busca en el cambio las huellas de un documento real (regla 6); el archivo de huellas vive fuera del repo
  generar_icono.py           Genera icono.ico, favicon.ico e icono-256.png desde wwwroot/icono.svg
  valores_oficiales.py       Lee del Boletín Oficial los valores mensuales nuevos de ANSES (lo usa valores-oficiales.yml; pruebas en pruebas/)
  tasa_pasiva.py             Agrega los días nuevos de la tasa pasiva del BCRA (R016) desde su API, con controles (lo usa valores-oficiales.yml)
  medir_pantalla.js          Mide una pantalla contra los límites de docs/experiencia-de-uso.md (lo usa /revisar-experiencia)
  contar_paginas_pdf.ps1     Cuenta las hojas de un PDF impreso y las pasa a imagen (límites del informe, mismo comando)
.github/
  workflows/ci.yml           Compila y corre tests en cada push y PR
  workflows/valores-oficiales.yml  Carga automática de valores oficiales, con interruptor (ADR 0024, PR 8)
  workflows/release.yml      Arma zip + instalador al subir una etiqueta v* (ADR 0009 y 0013); en PRs del instalador solo arma y prueba
  dependabot.yml             Actualizaciones mensuales de dependencias
```

## Comandos

```
dotnet build
dotnet test
dotnet run --project src/PrevisionAR.Web
```

## Convenciones

- **Idioma:** dominio, documentación y commits en español. Palabras clave del lenguaje en inglés, como es natural en C#.
- **Nombres del dominio:** usar los términos del derecho previsional argentino (`PeriodoDeServicio`, `HistoriaLaboral`, `Aporte`), no traducciones al inglés.
- **Fechas:** `DateOnly`. Nunca `DateTime.Now` en el motor.
- **Dinero:** `decimal`. Nunca `double` ni `float`.
- **Trazabilidad:** cada resultado del motor indica qué regla (código de ficha, ej. `R001`) lo produjo.
- **Tests:** nombre `Metodo_Escenario_ResultadoEsperado`. Cada criterio de aceptación de una ficha tiene al menos un test. Los casos de prueba de la ficha se copian tal cual.
- **Decisiones:** toda decisión de arquitectura nueva va como ADR en `docs/decisiones/`.
- **Commits:** chicos y en español, en imperativo ("Agrega cómputo de superposiciones").
- **CI:** un cambio no está terminado hasta que el pipeline de GitHub Actions está en verde.
- **Dependabot:** los PRs de actualización con CI en verde los puede mergear la IA sin consultar. Si una actualización es de versión mayor de un paquete del motor o rompe algo, se consulta.
- **Arquitectura verificada por tests:** las reglas de este archivo que se puedan comprobar con código tienen su test en `tests/PrevisionAR.Motor.Tests/Arquitectura/`.
- **Cuatro capas de tests** (ADR 0004): casos de la ficha, invariantes (`Invariantes/`, con semilla fija), trazabilidad ficha ↔ tests y arquitectura. Una ficha con "implementada" en su Estado activa el control de trazabilidad.
- **Revisión:** antes de cerrar una funcionalidad, pedir revisión al agente `revisor-de-codigo`.
- **Diseño:** antes de cambiar el aspecto de una pantalla o sumar una nueva, correr `/revisar-experiencia` (mide contra `docs/experiencia-de-uso.md`) y pedir diseño al agente `disenador-ux-ui` (estilos en `wwwroot/app.css` con variables, sin fuentes ni paquetes externos; el ícono sale de `wwwroot/icono.svg`).
- **Sesiones y subagentes en paralelo:** cada uno sigue este archivo completo (ficha, tests, revisor, `/revisar-experiencia` si toca una pantalla). La sesión que los inició revisa su PR antes de mergearlo y no da por hecho lo que dice su informe.
- **Publicar una versión:** lo decide el responsable (ADR 0009). La IA solo etiqueta cuando él lo pide en la conversación, con `/publicar-version` (novedades en `docs/novedades.md`); enmienda del ADR 0009 pendiente de su aprobación.
- **Material real (PRPA, fotos, informes):** se analiza con `/verificar-con-material-real`. Sus huellas se anotan fuera del repo y `herramientas/buscar_datos_reales.py` tiene que salir limpio antes de cada commit (regla 6).
- **Permisos:** la IA no edita `.claude/settings.json` ni ninguna configuración de permisos; eso lo decide el responsable.

## Evolución técnica

- Arquitectura y buenas prácticas en `docs/arquitectura.md` (ADR 0006). Leerlo antes de agregar código.
- Las piezas técnicas entran cuando una funcionalidad las necesita, no antes. Plan en `docs/roadmap-tecnico.md` y disparadores en `docs/arquitectura.md`.
- Si una tarea cumple un disparador de arquitectura (nueva capa, dependencia, persistencia, combinar reglas, valores por vigencia), pedir diseño al agente `arquitecto-de-software` antes de programar.
- Al empezar una funcionalidad, revisar el roadmap: si su disparador se cumplió, **proponer** la pieza al responsable (qué es, para qué, pros y contras) antes de agregarla.
- Al agregar o descartar una pieza, actualizar el roadmap y, si es una decisión de arquitectura, crear un ADR.

## Conocimiento del dominio

- Antes de escribir una ficha, leer `docs/conocimiento/notas-de-dominio.md`.
- Para investigar normativa a fondo, usar el agente `investigador-previsional` (`.claude/agents/`): investiga, cita fuentes y clasifica preguntas, pero no decide criterios ni escribe código.
- Las dudas que la normativa no resuelve van a `docs/conocimiento/preguntas-previsionalista.md`, **el único archivo de preguntas** (cada una con código fijo). Nunca se resuelven suponiendo. Las hojas para cada reunión se arman desde ahí.
- Notas de cada reunión con abogados: `docs/conocimiento/reuniones/AAAA-MM-DD.md`, con palabras propias.
- **Límite de investigación:** no más de dos fichas en "Investigación" esperando al abogado. Si se llega al límite, la IA trabaja en producto, calidad o preparación de reuniones.
- **Validación:** una regla pasa a "Validada" con dos abogados, o con un abogado más un caso dorado que coincida.
- **Casos dorados:** historias reales **anonimizadas** con el cómputo que hizo ANSES. Procedimiento en `docs/conocimiento/casos-dorados.md`. Cada caso necesita la aprobación del responsable, y sus datos van a la carpeta privada, nunca al repo.
- Material de cursos o de terceros (PDFs, apuntes) **no se sube al repo**: solo se resume con palabras propias y se cita de dónde salió.

## Gestión del proyecto (ADR 0005)

- **Al empezar una sesión:** `/inicio-de-sesion` (sincroniza con `git pull`, lee el estado y toma la primera tarea de "Le toca a la IA", salvo que el responsable pida otra).
- **Tareas = issues de GitHub**, con versión (milestone), tamaño (`tamaño: S/M/L`) y tipo. Trabajo nuevo → issue nuevo. Si algo espera al abogado: `bloqueado: abogado`.
- **Commits:** incluir "Closes #N" cuando terminan una tarea. Va en inglés porque GitHub solo cierra issues con sus palabras clave en inglés; "Cierra #N" no hace nada.
- **Al terminar una sesión:** `/cierre-de-sesion` (tests, revisión, commits, push, estado regenerado y qué le toca al responsable).
- Detalle en `docs/plan-del-proyecto.md`.

## Flujo de trabajo

Los comandos `/nueva-ficha`, `/implementar-ficha` y `/procesar-respuestas` detallan estos pasos. Los reportes de los abogados ("Reportar un problema") se procesan con `/procesar-reportes` (ADR 0016).

1. El responsable pide una funcionalidad (surgida de los abogados).
2. La IA la baja a requisito → ficha en `docs/normativa/` con fuente, vigencia, criterios y casos.
3. El responsable revisa la ficha (y la consulta con un previsionalista si hay interpretación jurídica).
4. La IA escribe los tests a partir de los casos de la ficha.
5. La IA implementa lo mínimo en el motor hasta que pasen.
6. `dotnet build` + `dotnet test` en verde.
7. La IA actualiza docs, hace commit y push, e indica cómo probarlo a mano.
8. El responsable valida con los abogados. Si algo no cierra, vuelve al paso 2.

## Estado actual

**Avance y próximos pasos:** `docs/estado-del-proyecto.md` (no se repite acá para que no se desactualice).

**Alcance actual** (decidido por el responsable el 12/12/2026):
1. Lo ya publicado: carga y cómputo de servicios, superposiciones, requisitos de la PBU, informe, base de casos,
   lectura de PDF escaneados y asistente de IA (ver `docs/estado-del-proyecto.md`).
2. **Prioridad del responsable** (09/12/2026, ADR 0024): leer exacto las 120 remuneraciones del PRPA → llegar al haber
   que liquida ANSES (promedio, PBU, PC, PAP, haber al pago y movilidad) → pantalla e informe impreso al estilo del
   programa de referencia → reajuste con el índice que elija el abogado, diferencias e intereses.

Entran también los beneficios de la Ley 18.037/18.038 (decisión del 14/12/2026, #162), con ficha propia.
Fuera por ahora: moratorias y regímenes especiales. Todo criterio judicial (índice del reajuste, topes liberados) lo
elige el abogado: el programa lo ofrece con su fuente. Al leer un PRPA se calcula solo lo que liquidó ANSES y se compara
valor por valor con el PRPA (ADR 0027, 13/12/2026). El reajuste arranca vacío. El botón "Empezar el reajuste" carga
los criterios del informe de referencia (ADR 0025), a la vista y marcados como precargados, y el abogado los cambia.
