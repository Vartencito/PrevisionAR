# 0018 — Envío directo de "Reportar un problema"

- **Estado:** Aceptada. El responsable eligió el canal, el correo para responder que se recuerda, la vista previa con "Enviar" y que se pueda enviar con las actualizaciones apagadas (06/12/2026). El resto lo aprueba la IA por delegación (ADR 0010)
- **Fecha:** 2026-12-06
- **Modifica:** ADR 0016, decisión del responsable 2 (canal por correo prellenado) y el texto de privacidad de la pantalla. El resto del ADR 0016 sigue vigente
- **Relacionados:** ADR 0015 (primera clase con red y sus reglas), ADR 0017 (confirmación antes de cada envío externo)

## Contexto

Pedido del responsable: "Para reportar un problema, en lugar de abrir el mail con un botón, que simplemente se envíe a mi correo y nada más; abrir el mail sería agregar un paso más, añadir fricción."

Enviar desde el programa obliga a dos cosas que el ADR 0016 evitaba: **salir a internet** y que **algo del otro lado reciba** el mensaje y lo mande por correo. Y una restricción: Previsión AR es software libre, así que **nada secreto puede ir dentro del programa** (cualquiera lo saca del código o del archivo instalado).

### Disparadores de `docs/arquitectura.md`

| Disparador | ¿Se cumple? | Por qué |
|---|---|---|
| Acceso a internet | **Sí (se amplía)** | Segunda clase con red en la Web. Mismas reglas que el ADR 0015: lista fija de servidores, solo HTTPS, redirecciones a mano, sin datos de casos |
| Privacidad y manejo de datos | **Sí** | El texto del abogado (y su correo, si lo deja) pasa por Google |
| Dependencias nuevas | No en NuGet | Alcanza con `HttpClient`. Sí aparece un servicio externo: Google Apps Script |
| Motor, capas, base | No | El motor no cambia. Lo único nuevo en disco es el correo para responder (`Guardado/`) |

## Opciones evaluadas

| Opción | Qué pasa con las claves | Veredicto |
|---|---|---|
| A. SMTP con la casilla de reportes | La contraseña queda dentro del programa: cualquiera podría **leer todos los reportes** y mandar spam desde la casilla, y Google la bloquearía. El responsable la propuso; se le explicó el riesgo y eligió C1 | Descartada |
| B. Servicio de formularios (Formspree, Web3Forms…) | Sin secreto (el identificador es público por diseño), pero una empresa más ve y a veces guarda los mensajes, con tope mensual y quizás sin aceptar envíos que no salen de un navegador | Alternativa |
| **C1. Script de Google en la cuenta de la casilla de reportes** | Ninguna clave en el programa: el permiso de enviar correo vive en el script, dentro de la cuenta del responsable. El mensaje pasa solo por Google, que ya recibe esos correos | **Elegida** |
| C2. Cloudflare Worker | Sin clave en el programa, pero necesita dominio propio o una segunda cuenta de envío de correo | Más trabajo para el responsable |
| D. Issue de GitHub | Público: choca con "nada del abogado va a GitHub" (ADR 0016, límite 5) | Descartada |
| E. Si el envío falla, el correo prellenado de hoy | — | **Se combina con C1**: ningún reporte se pierde |

## Decisión 1 — Canal: buzón en Google Apps Script, con el correo como alternativa

- `herramientas/buzon-de-reportes/Codigo.gs`: un script de unas 100 líneas que el responsable publica **una sola vez** como aplicación web en la cuenta de la casilla de reportes (pasos en `LEEME.md`). Recibe `{"asunto", "cuerpo", "responderA"}` y lo manda por correo a esa misma cuenta, con "Responder a" igual al correo del abogado si lo dejó. Responde `{"ok": true}` o `{"ok": false, "motivo": ...}`.
- **No guarda los mensajes.** Solo lleva un contador de envíos de hoy.
- **Antiabuso** (la dirección del buzón es pública): descarta lo que no tiene el formato del programa (asunto que empieza con "[Previsión AR] ", largos máximos, correo con forma de correo) y acepta como mucho **50 reportes por día**. Si se pasa, el programa ofrece el correo prellenado.
- Si lo atacan igual: implementación nueva (dirección nueva) y versión nueva del programa, que llega sola con las actualizaciones automáticas.
- Para cambiar el script sin cambiar la dirección: "Gestionar implementaciones" → "Nueva versión".

## Decisión 2 — La pantalla

1. Escribir y elegir el tipo (como en el ADR 0016).
2. **Su correo para responderle (opcional).** Con envío directo el responsable ya no ve el correo del abogado; sin este campo no podría contestarle. Vacío es válido.
3. **Preparar el envío** → detector de datos personales ("Tapar y continuar" / "Enviar igual"), sobre el mensaje, no sobre el correo.
4. **Vista previa** "Esto es exactamente lo que se envía": "Responder a", asunto y cuerpo (decisión del responsable: se mantiene).
5. **Enviar** → "Enviado. Gracias." Si falla: "No se pudo enviar… Su mensaje no se perdió", y aparecen los botones del ADR 0016 (correo, Gmail, Outlook.com, copiar). También con el enlace "Prefiero enviarlo desde mi correo".
6. **Mientras el buzón no esté publicado** (dirección vacía en el código), la pantalla funciona exactamente como en el ADR 0016.

Texto de privacidad en la pantalla: "Al tocar Enviar, el mensaje de arriba viaja por internet a la casilla del responsable del proyecto, a través de Google. No se envía nada más de su computadora ni de sus casos. Si deja su correo, se usa solo para responderle. Su mensaje lo lee el responsable del proyecto, con ayuda de un asistente de IA para clasificarlo. No se publica: si lleva a un cambio, se describe con otras palabras y sin datos suyos."

## Decisión 3 — El correo para responder se recuerda

Decisión del responsable: se guarda en la PC para no escribirlo cada vez.

- `Guardado/CorreoParaRespuestas.cs`, archivo `reportes.json` en la carpeta de datos (aparte de `preferencias.json`, que el instalador reescribe entero; `reportes-desarrollo.json` en desarrollo).
- Se guarda **solo después de un envío exitoso**. Si el abogado borra el campo y envía, el archivo se borra.
- La pantalla lo dice junto al campo.

## Decisión 4 — Se puede enviar con las actualizaciones apagadas y en la versión .zip

Decisión del responsable: el envío lo inicia el abogado al tocar "Enviar", con lo que ve en la vista previa. La casilla "Actualizaciones automáticas" sigue controlando solo las actualizaciones. Cambian los textos que prometían "si desactiva las actualizaciones, el programa no usa internet para nada": guía (sección 2), "Configuración" e instalador.

## Decisión 5 — Código y pruebas

```
src/PrevisionAR.Web/Reportes/
  ReporteParaEnviar.cs           Puro. Asunto + cuerpo de la vista previa + responderA validado; ComoJson().
  ClienteDelBuzonDeReportes.cs   La segunda clase con red de la Web. Servidores: script.google.com y
                                 script.googleusercontent.com (Google contesta el POST con una redirección ahí,
                                 donde está la respuesta del script). La dirección del buzón vive solo acá.
src/PrevisionAR.Web/Guardado/CorreoParaRespuestas.cs
src/PrevisionAR.Web/Components/Pages/ReportarProblema.razor
herramientas/buzon-de-reportes/  Codigo.gs + LEEME.md (no corre en CI; se prueba a mano).
```

- El cliente recibe el manejador HTTP (en los tests, uno falso), sigue como mucho 3 redirecciones a mano y solo a esos dos servidores, tiene 20 segundos de tiempo máximo y un tope de 64 KB para la respuesta, y nunca lanza excepciones: `Enviado`, `SinConexion` o `Rechazado`.
- Sin interfaz ni paquete nuevo (una sola implementación, como `ClienteDeGitHub`).
- Tests con servidor falso: el cuerpo enviado es idéntico a la vista previa; solo el encabezado `User-Agent` genérico; redirección de Google → `Enviado`; redirección a otro servidor o a `http` → `Rechazado` sin seguirla; `{"ok": false}`, HTML, 4xx/5xx o respuesta enorme → `Rechazado`; sin conexión o sin respuesta → `SinConexion`; dirección vacía o que no es de `script.google.com` → no sale ningún pedido.
- Tests de arquitectura: la red solo en `ClienteDeGitHub.cs` y `ClienteDelBuzonDeReportes.cs` (también `SmtpClient`); `github.com` solo en la primera y `script.google.com` solo en la segunda; ninguna de las dos ve `Casos`, `Guardado`, `Chat`, el motor ni las preferencias; `Reportes/` sigue puro salvo el cliente.

## Consecuencias

- El abogado envía con un clic, sin abrir su correo. Sin internet, usa el camino de siempre.
- El responsable mantiene un script en su cuenta de Google (unos 15 minutos al publicarlo; casi sin mantenimiento). Si Google cambia las condiciones de Apps Script, el programa cae al correo prellenado.
- Los reportes llegan con remitente "Previsión AR" desde la propia casilla; para contestar se usa "Responder" (va al correo que dejó el abogado).
- Un caso raro: si Google ejecutó el script pero la respuesta no llegó (corte en el medio), el programa dice "no se pudo" y el abogado podría mandarlo dos veces.
- Ya no es cierto que "con las actualizaciones apagadas el programa no usa internet": se corrigieron los textos.
- El circuito de `/procesar-reportes` no cambia: el correo del abogado (en "Responder a") tampoco va a GitHub.

## Pendiente del responsable

Publicar el script (`herramientas/buzon-de-reportes/LEEME.md`) y pasarle la dirección a la IA, que la pone en `ClienteDelBuzonDeReportes.DireccionDelBuzon`. Hasta entonces, la pantalla funciona como en el ADR 0016.
