# Roadmap técnico

Qué piezas técnicas tiene el proyecto hoy y cuáles se agregan, y en qué momento.
Regla: **una pieza entra cuando una funcionalidad la necesita, no antes.** Los cambios de arquitectura y sus disparadores están en `docs/arquitectura.md`.
La IA actualiza este archivo cada vez que agrega una pieza o cambia el plan.

## Ya incorporado

| Pieza | Para qué | Desde |
|-------|----------|-------|
| Solución .NET 10 (`.slnx`) con Motor, Web y Tests | Base del proyecto | 2026-11-26 |
| `Directory.Build.props`, `.editorconfig`, `.gitattributes` | Configuración y estilo comunes | 2026-11-26 |
| `CLAUDE.md` | Contexto y reglas para la IA | 2026-11-26 |
| ADR en `docs/decisiones/` | Registro de decisiones | 2026-11-26 |
| Fichas en `docs/normativa/` | Punto de control humano de cada regla | 2026-11-26 |
| CI con GitHub Actions | Compila y corre tests en cada push y PR | 2026-11-26 |
| Dependabot (mensual) | Avisa versiones nuevas de paquetes y acciones | 2026-11-26 |
| Test de arquitectura | Verifica que el motor no dependa de nada externo | 2026-11-26 |
| Modelo de dominio (`HistoriaLaboral`, `PeriodoDeServicio`) y resultado trazable | Base del motor; cada resultado indica su regla | 2026-11-26 |
| Test que revisa el código del motor | Prohíbe `DateTime.Now`, `double` y `float` en el motor (alternativa liviana a un analizador, sin paquetes) | 2026-11-26 |
| Pantalla de prueba en la Web | Cargar una historia laboral y ver el cómputo y los requisitos (sin lógica propia) | 2026-11-26 |
| Agente `investigador-previsional` | Investiga normativa y clasifica preguntas con fuentes | 2026-11-26 |
| Agente `revisor-de-codigo` y comandos `/nueva-ficha`, `/implementar-ficha`, `/procesar-respuestas` | Revisión con ojos nuevos y flujo repetible (ADR 0004) | 2026-11-26 |
| Tests de invariantes | Cientos de historias generadas con semilla fija (ADR 0004) | 2026-11-26 |
| Test de trazabilidad ficha ↔ tests | Falla si un caso o criterio de una ficha implementada no tiene test | 2026-11-26 |
| Medición de cobertura en CI | Informe en cada ejecución; por ahora no bloquea | 2026-11-26 |
| Pantalla separada en componentes (`Components/Resultados`) | Base reutilizable para el informe | 2026-11-26 |
| Gestión con Kanban en GitHub y script de estado | Avance, pronóstico y qué hacer ahora (ADR 0005) | 2026-11-26 |
| Analizadores de .NET y arreglos de la auditoría | Calidad verificada al compilar (ADR 0006) | 2026-11-26 |
| Orquestador `EvaluacionDeDerecho` (R001 + R002 + R008) y test `WebUsaElOrquestadorTests` | La Web llama a un solo punto y el orden de las reglas lo decide el motor (ADR 0008) | 2026-12-05 |
| Importación de la historia laboral por texto (`Web/Importacion`) | Propone períodos desde el texto de Mi ANSES; el abogado los acepta (ADR 0011, issue #55) | 2026-12-05 |
| Agente `arquitecto-de-software` y `docs/arquitectura.md` | Diseño antes de cambios grandes; evolución por disparadores | 2026-11-26 |
| Informe imprimible (HTML con estilos de impresión, "Guardar como PDF" del navegador) | Informe auditable con el paso a paso y las normas de cada ficha, sin librerías de PDF (issue #16) | 2026-11-27 |
| `CatalogoDeFichas` en el motor, con test contra `docs/normativa/` | Única fuente de las normas que cita el informe | 2026-11-27 |
| Guardar y abrir casos en un archivo `.previsionar.json` (JSON versionado, sin base de datos) | Retomar un caso sin volver a cargarlo (ADR 0007, issue #15) | 2026-11-27 |
| Exportar e importar todos los casos (`Web/Planillas`, `Casos/PaqueteDeCasos`): Excel `.xlsx` y CSV escritos sin paquetes, `.zip` de `.previsionar.json`, plantilla CSV con vista previa | "Sin encierro": llevarse los casos a otro programa o traerlos de planillas (ADR 0022). El mismo escritor exporta el cálculo de "Control del detalle" (#87, `Detalle/CalculoEnPlanilla.cs`) | 2026-12-07 |
| Proyecto `PrevisionAR.Web.Tests` (xUnit, mismos paquetes) | Probar el código puro de la Web (ADR 0007) | 2026-11-27 |
| Workflow `release.yml` (ejecutable autocontenido, solo al subir una etiqueta `v*`) | Versión descargable sin instalar .NET (ADR 0009) | 2026-11-27 |

## Próximas piezas (con su disparador)

| Pieza | Se agrega cuando... | Etapa |
|-------|---------------------|-------|
| Umbral mínimo de cobertura que bloquee el CI | La cobertura del motor se estabilice (varias fichas) | MVP |
| Tests de componentes de la UI (bUnit) | La Web tenga lógica propia (hoy solo muestra lo que da el motor) | MVP |
| Ajustes del formato del informe | Responda el abogado la pregunta C4 (issue #17) | MVP |
| Persistencia local con SQLite (`Microsoft.Data.Sqlite` 10.x) | **En curso:** aceptado el 2026-12-05 (ADR 0012, #36). Hechos: PR 1 (`Guardado/BaseDeCasos` con papelera de 30 días), PR 2 (pantallas "Mis casos" y "Papelera", Guardar/Exportar/Abrir archivo) y PR 3 (descargar y restaurar copia de seguridad) | v0.4 |
| Instalador para Windows (Inno Setup) | **Hecho** (ADR 0013, #37): `instalador/PrevisionAR.iss` y `release.yml` en tres trabajos (zip, instalador probado en Windows, versión con `SHA256SUMS.txt`). Falta la prueba manual del responsable en una PC con Windows | v0.4 |
| Actualizaciones automáticas (`Web/Actualizaciones`, preferencia en `preferencias.json`) | **Hecho, ADR 0015, #67** (05/12/2026). `ClienteDeGitHub` (primera clase con red de la Web; la segunda es la de reportes, ADR 0018), `Actualizador`, aviso, "Configuración", casilla del instalador y prueba de actualización silenciosa en `release.yml`. Falta la prueba manual del responsable con dos versiones reales. Consulta GitHub Releases al abrir, descarga el instalador, verifica `SHA256SUMS.txt` e instala al cerrar; casilla en el instalador y en "Configuración". Sin paquetes nuevos. Todo respondido por el responsable (sin firma de huellas ni copia antes de migrar) | v0.4 |
| Reportar un problema (`Web/Reportes`, comando `/procesar-reportes`) | **Aceptado, ADR 0016, #68** (05/12/2026). Pantalla con correo prellenado (`mailto:`), detector de CUIL/DNI/correo/teléfono. Agrega solo fecha, hora, versión y pantalla. Todo respondido por el responsable. **Envío directo, ADR 0018** (06/12/2026): botón "Enviar" al buzón de reportes (script de Google en la casilla de reportes, `ClienteDelBuzonDeReportes`, segunda clase con red de la Web); el correo prellenado queda como alternativa si falla. Buzón publicado por el responsable el 06/12/2026 | v0.4 |
| Lectura de PDF (paquete `PdfPig`, el oficial) | **Hecho** (ADR 0014, fase 1, aprobado el 05/12/2026, PR #66): el importador abre el PDF de la historia laboral sin IA (`Importacion/LectorDePdf`). No lee escaneados | Etapa 2 |
| Tests de regresión con casos reales anonimizados | Los abogados aporten casos | Post-MVP |
| Asistente de IA (`PrevisionAR.Asistente`, `IProveedorDeIA`) | **Aceptado** el 2026-12-05 (ADR 0014: proyecto aparte sin referencia al motor, local por defecto, externo con confirmación). Fase 2 en adelante | Etapa 2 |
| Chat del asistente (`Asistente/Chat`, `Web/Chat`, página "Asistente") | **Aceptado por la IA** el 2026-12-05 (ADR 0017, a pedido del responsable). Fase local en 5 PR (**PR 1 hecho**: proyecto `Asistente` con el proveedor local; **PR 2 hecho**: conversación y control de respuestas; **PR 3 hecho**: contexto armado por la Web; **PR 4 hecho**: configuración del asistente en "Configuración", con "Probar conexión"; **PR 5 hecho**: página "Asistente" y chat en la pantalla de carga, con "Explicar este informe"; falta la prueba manual con un modelo real y verificar la licencia y el tamaño de `llama3.2:3b` en su ficha oficial); fase externa en 2 PR. Sin paquetes nuevos; modelo sugerido `llama3.2:3b` con Ollama. Pendientes del responsable: guardar la conversación y mandar afuera datos de toda la base | Etapa 2 |
| Valores oficiales por mes (`Motor/ValoresOficiales`, `Web/ValoresOficiales/valores-mensuales.csv`, ficha R010) | **Aceptada, ADR 0023** (#33, 09/12/2026; hecho: ficha R010, tabla y carga 07/2024 a 12/2026, y sugerencias con botón "Usar" en Control del detalle): haber mínimo y máximo, PBU y bases imponibles de cada resolución mensual de ANSES, embebidos en el programa y actualizados con cada versión. Primera entrega: sugerencias con botón "Usar" en "Control del detalle" (R007 y R009), sin decidir R009-2. Índices trimestrales: ADR 0024 aceptado, ficha R011; hechos el tipo `SerieDeIndices`, su cargador y la lectura verificada del PRPA (#117); regla hecha (`Motor/Haber/ActualizacionDeRemuneraciones`), pantalla pendiente. Haber al pago (mínimo, zona austral y máximo): ficha R012, `Motor/Haber/HaberMensual`. Movilidad mes a mes: ficha R013, `Motor/Haber/MovilidadDelHaber` (primera regla que calcula con la tabla de R010). Las dos se ven en "Haber al pago y movilidad", al final de Control del detalle (`Web/Detalle/HaberAlPago`). Carga automática de los valores mensuales: flujo `valores-oficiales.yml` con interruptor, que lee el Boletín Oficial y abre un PR (ADR 0024, PR 8). Sin paquetes ni proyectos nuevos. | v0.3 |
| OCR de documentos escaneados (PRPA e historia laboral, #90) | **Aceptado, ADR 0019** (06/12/2026): el responsable eligió las tres opciones, con A por defecto. A: lector de texto de Windows (la Web pasa a compilar para Windows, sin paquetes nuevos); B: modelo de visión local en Ollama; C: modelo de visión externo con imágenes recortadas y confirmación en cada envío. Hecho en 7 PR (plataforma, lector A, PRPA en "Control del detalle", historia laboral, B, C sin pantalla, C con pantalla); la clave de C se cifra con `DataProtectionProvider` (aprobado el 06/12/2026). Publicado en la v0.4.0 | MVP (R009) |
