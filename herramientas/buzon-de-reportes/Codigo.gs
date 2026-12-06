/**
 * Buzón de reportes de Previsión AR (ADR 0018).
 *
 * Recibe lo que envía "Reportar un problema" y lo manda por correo a la cuenta de Google donde está publicado
 * (la casilla dedicada de reportes). No guarda el mensaje en ningún lado: solo lleva un contador de envíos por día.
 * No tiene claves ni contraseñas: la dirección de este buzón es pública y está en el código del programa.
 *
 * Qué espera (JSON, por POST): {"asunto": "...", "cuerpo": "...", "responderA": "..." (opcional),
 *   "registros": [{"nombre": "previsionar-AAAA-MM-DD.log", "contenido": "..."}] (opcional, ADR 0020)}
 * Los registros llegan ya tapados por el programa y se mandan como archivos adjuntos del correo.
 * Qué responde (JSON): {"ok": true} o {"ok": false, "motivo": "..."}
 *
 * Cómo publicarlo: herramientas/buzon-de-reportes/LEEME.md
 */

/** Tope de reportes por día: frena el abuso (la dirección es pública) y queda lejos de la cuota de Gmail. */
var MAXIMO_POR_DIA = 50;

/** Largos máximos: el programa deja escribir 3.000 caracteres, más los datos de arriba y el pie. */
var LARGO_MAXIMO_DEL_ASUNTO = 200;
var LARGO_MAXIMO_DEL_CUERPO = 8000;
var LARGO_MAXIMO_DEL_CORREO = 254;

/** Registros de actividad adjuntos (ADR 0020): iguales a RegistrosParaElReporte.cs. */
var MAXIMO_DE_REGISTROS = 4;
var LARGO_MAXIMO_DEL_REGISTRO = 160000;
var NOMBRE_DE_REGISTRO = /^previsionar-\d{4}-\d{2}-\d{2}\.log$/;

/**
 * Todo reporte del programa empieza así; lo demás se descarta. La o con tilde se arma con su código (243) para que
 * el script funcione aunque los acentos se estropeen al copiarlo y pegarlo (ya pasó, y el buzón rechazaba todo).
 */
var O_CON_TILDE = String.fromCharCode(243);
var PRINCIPIO_DEL_ASUNTO = '[Previsi' + O_CON_TILDE + 'n AR] ';

function doPost(e) {
  var reporte;
  try {
    reporte = JSON.parse(e.postData.contents);
  } catch (error) {
    return responder(false, 'formato');
  }

  var problema = validar(reporte);
  if (problema) {
    return responder(false, problema);
  }

  // El candado evita que dos reportes simultáneos se salteen el contador.
  var candado = LockService.getScriptLock();
  if (!candado.tryLock(10000)) {
    return responder(false, 'ocupado');
  }

  try {
    // El contador sube antes de enviar: si Gmail rechaza el envío (cuota), queda uno de más. Es del lado seguro.
    if (!contarUnoMas()) {
      return responder(false, 'tope');
    }

    var opciones = { name: 'Previsi' + O_CON_TILDE + 'n AR' };
    if (reporte.responderA) {
      opciones.replyTo = reporte.responderA;
    }

    if (reporte.registros && reporte.registros.length > 0) {
      opciones.attachments = reporte.registros.map(function (registro) {
        return Utilities.newBlob(registro.contenido, 'text/plain', registro.nombre);
      });
    }

    MailApp.sendEmail(Session.getEffectiveUser().getEmail(), reporte.asunto, reporte.cuerpo, opciones);
    return responder(true, null);
  } finally {
    candado.releaseLock();
  }
}

/**
 * Ejecutar UNA vez desde el editor (elegir "autorizar" arriba y tocar Ejecutar) para que Google pida el permiso de
 * enviar correo. Sin ese permiso, cada reporte falla con "No cuentas con el permiso para llamar a MailApp.sendEmail".
 * No envía nada: solo muestra cuántos correos quedan hoy.
 */
function autorizar() {
  Logger.log('Permiso concedido para ' + Session.getEffectiveUser().getEmail() + '. Correos disponibles hoy: ' + MailApp.getRemainingDailyQuota());
}

/** Un pedido por GET (por ejemplo, abrir la dirección en el navegador) no envía nada. */
function doGet() {
  return responder(false, 'solo-post');
}

function validar(reporte) {
  if (!reporte || typeof reporte.asunto !== 'string' || typeof reporte.cuerpo !== 'string') {
    return 'formato';
  }

  if (reporte.asunto.indexOf(PRINCIPIO_DEL_ASUNTO) !== 0 || reporte.asunto.length > LARGO_MAXIMO_DEL_ASUNTO) {
    return 'asunto';
  }

  if (reporte.cuerpo.length === 0 || reporte.cuerpo.length > LARGO_MAXIMO_DEL_CUERPO) {
    return 'cuerpo';
  }

  var correo = reporte.responderA;
  if (correo !== undefined && correo !== null) {
    if (typeof correo !== 'string' || correo.length > LARGO_MAXIMO_DEL_CORREO || !/^[^@\s,;<>"]+@[^@\s,;<>"]+\.[^@\s,;<>"]+$/.test(correo)) {
      return 'responderA';
    }
  }

  var registros = reporte.registros;
  if (registros !== undefined && registros !== null) {
    if (!Array.isArray(registros) || registros.length > MAXIMO_DE_REGISTROS) {
      return 'registros';
    }

    for (var i = 0; i < registros.length; i++) {
      var registro = registros[i];
      if (!registro || typeof registro.nombre !== 'string' || !NOMBRE_DE_REGISTRO.test(registro.nombre)
          || typeof registro.contenido !== 'string' || registro.contenido.length > LARGO_MAXIMO_DEL_REGISTRO) {
        return 'registros';
      }
    }
  }

  return null;
}

/** Suma un envío al contador de hoy. Devuelve false si ya se llegó al tope. */
function contarUnoMas() {
  var propiedades = PropertiesService.getScriptProperties();
  var hoy = Utilities.formatDate(new Date(), 'America/Argentina/Buenos_Aires', 'yyyy-MM-dd');
  var clave = 'envios-' + hoy;
  var enviados = Number(propiedades.getProperty(clave) || '0');
  if (enviados >= MAXIMO_POR_DIA) {
    return false;
  }

  // Solo queda el contador de hoy: los de días anteriores se borran.
  var claves = propiedades.getKeys();
  for (var i = 0; i < claves.length; i++) {
    if (claves[i].indexOf('envios-') === 0 && claves[i] !== clave) {
      propiedades.deleteProperty(claves[i]);
    }
  }

  propiedades.setProperty(clave, String(enviados + 1));
  return true;
}

function responder(ok, motivo) {
  var respuesta = ok ? { ok: true } : { ok: false, motivo: motivo };
  return ContentService.createTextOutput(JSON.stringify(respuesta)).setMimeType(ContentService.MimeType.JSON);
}
