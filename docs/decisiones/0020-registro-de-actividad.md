# 0020 — Registro de actividad (log) y adjuntarlo a "Reportar un problema"

- **Estado:** Aceptada. El responsable pidió el registro y aprobó la propuesta ("sí avanzá con todo", 06/12/2026), incluido adjuntar al reporte, de forma opcional, los registros más recientes con los datos personales tapados. El resto lo aprueba la IA por delegación (ADR 0010)
- **Fecha:** 2026-12-06
- **Modifica:** CLAUDE.md (Guardado/ escribe también la carpeta `registro`), ADR 0016, decisión 1 (lista cerrada de datos del reporte: se suma el adjunto opcional) y ADR 0018 (el buzón acepta adjuntos)
- **Relacionados:** ADR 0012 (carpeta de datos), ADR 0019 (lector de PDF escaneados)

## Contexto

Un abogado (el responsable, probando) abrió un PRPA escaneado con la opción B y un modelo solo de texto. La pantalla mostró un error genérico y no quedó nada escrito: hubo que reconstruir a mano qué modelo se usó y qué respondió Ollama. Hoy el programa no guarda ningún registro; la ventana negra muestra pocos avisos y se pierden al cerrarla.

Pedido del responsable: una sección en Configuración para que el programa escriba en una carpeta todos los pasos que ejecuta, para trazar errores, y que al reportar un problema se puedan subir, si el abogado quiere, los 3 o 4 registros más recientes con los datos personales ofuscados.

### Disparadores de `docs/arquitectura.md`

| Disparador | ¿Se cumple? | Por qué |
|---|---|---|
| Persistencia (disco) | **Sí** | Archivos nuevos en la carpeta de datos. Van en `Guardado/`, el único lugar que escribe en disco |
| Privacidad y manejo de datos | **Sí** | El registro podría contar qué hizo el abogado; el adjunto sale de la PC por el buzón |
| Dependencias nuevas | No | `Microsoft.Extensions.Logging` ya viene con ASP.NET Core. Se descartó Serilog (paquete nuevo) |
| Red | No nueva | El adjunto viaja por el mismo buzón del ADR 0018 |
| Motor | No | El motor no registra nada: sigue sin depender de nada (CLAUDE.md, regla 3) |

## Opciones evaluadas

| Opción | Veredicto |
|---|---|
| A. Serilog con su escritor de archivos | Paquete nuevo y más configuración de la que hace falta. Descartada |
| **B. Proveedor propio de `ILogger` (unas 150 líneas) en `Guardado/`** | Sin paquetes, encaja con las reglas de disco y se prueba con una carpeta temporal. **Elegida** |
| C. Guardar el registro en `casos.db` | Mezcla datos técnicos con los casos y complica la copia de seguridad. Descartada |

## Decisión 1 — Qué se registra y qué nunca

- **Se registra:** inicio y cierre (versión, modo de ejecución), actualizaciones (cada cambio de estado), lectura de PDF (páginas con texto y escaneadas, lector usado, cuánto tardó, páginas leídas y los problemas de cada página), promedio de las 120 (cantidad de meses, líneas no leídas, problemas, si coincidió con ANSES), control del detalle (resultado o error), importación de la historia laboral (cantidad de períodos y avisos), prueba del lector y del asistente en Configuración, envío de reportes (resultado) y **todo error no previsto** con su detalle técnico (ASP.NET Core y Blazor ya los informan por `ILogger`).
- **Nunca se registra:** nombres, CUIL, DNI, importes, fechas de nacimiento, el texto de los documentos, lo que se pregunta al asistente ni sus respuestas. Los mensajes del programa se escriben con cantidades y estados, no con datos.
- Con el lector C, el mensaje de error que devuelve el proveedor (hasta 200 letras) se anota como problema de lectura: es texto ajeno al programa, pero sirve para saber por qué falló, y en el adjunto se tapa como todo lo demás.
- Un error inesperado puede traer un pedazo de dato en su mensaje técnico (por ejemplo, una línea que no se pudo leer). Por eso el adjunto del reporte se tapa siempre (decisión 4) y el registro queda en la PC, junto a `casos.db`, con la misma protección (la cuenta de Windows).

## Decisión 2 — Dónde y cuánto

- Carpeta `%LOCALAPPDATA%\PrevisionAR\registro\` (`registro-desarrollo\` con `dotnet run`), un archivo por día: `previsionar-AAAA-MM-DD.log`, texto UTF-8, una línea por evento: hora, nivel, de dónde viene y mensaje.
- Se borran solos los archivos de más de **14 días** (al arrancar). Un día no pasa de **10 MB**: si se llega, se anota una línea que lo dice y no se escribe más ese día.
- Si no se puede escribir (disco lleno, permisos), el programa sigue funcionando: el registro nunca corta una tarea.

## Decisión 3 — Configuración

Sección **"Registro de actividad"** en Configuración, guardada en `registro.json` (aparte de `preferencias.json`, que reescribe el instalador):

- **Anotar la actividad del programa**: activado por defecto. Es local y no lleva datos de clientes; sin él no se puede ayudar cuando algo falla.
- **Detallado**: desactivado por defecto. Agrega los pasos internos, para buscar un problema puntual.
- La ruta de la carpeta, los archivos que hay y un botón **Borrar los registros**. No hay botón "Abrir la carpeta": abrir el Explorador es iniciar un proceso, y solo `Program.cs` y el `Actualizador` pueden hacerlo (test de arquitectura). La ruta se puede copiar.
- Los cambios valen al instante, sin reiniciar.

## Decisión 4 — Adjuntar los registros a "Reportar un problema"

- Casilla **"Adjuntar el registro de actividad de los últimos días"**, desmarcada por defecto (lo que sale de la PC lo elige el abogado, como en el ADR 0016). Se adjuntan los **4 archivos más recientes**, de cada uno las últimas 150.000 letras como máximo.
- **Antes de mostrarlos se tapan:** CUIL, DNI, correos y teléfonos (el mismo detector del ADR 0016), toda tira de 7 dígitos o más y el nombre de usuario de Windows dentro de las rutas (`C:\Users\[usuario]\...`, aunque tenga espacios). Se lee solo el final de cada archivo (600.000 bytes) para no tapar 10 MB en la pantalla.
- La vista previa lista los adjuntos con su tamaño y deja ver el texto completo ya tapado: lo que se ve es exactamente lo que se envía.
- Viajan en el mismo envío al buzón, en un campo nuevo `registros` (lista de `{nombre, contenido}`), y el buzón los manda como archivos adjuntos del correo. El buzón valida el nombre (`previsionar-AAAA-MM-DD.log`), la cantidad (hasta 4) y el largo.
- **Si se envía desde el correo del abogado** (buzón caído o elegido), los adjuntos no entran en un enlace de correo: la pantalla lo dice. El abogado puede adjuntar los archivos de la carpeta a mano.
- **El buzón publicado hoy ignora el campo nuevo** (no rechaza el reporte, pero no adjunta nada). El responsable tiene que actualizar el script con "Nueva versión" (la dirección no cambia; pasos en `herramientas/buzon-de-reportes/LEEME.md`).

## Consecuencias

- Más fácil diagnosticar: el abogado reporta y el responsable ve los pasos y el error exacto.
- Un archivo más por día en la PC, con tope de tamaño y de días.
- Los tests de arquitectura siguen: el disco solo en `Guardado/`, `Reportes/` sin disco (recibe los textos ya leídos) y la red solo en las dos clases permitidas.
