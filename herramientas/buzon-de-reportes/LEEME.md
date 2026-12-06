# Buzón de reportes (ADR 0018)

"Reportar un problema" envía el reporte a este buzón, un script de Google publicado en la **cuenta de Gmail de la
casilla de reportes** (la de `src/PrevisionAR.Web/Reportes/DestinoDeReportes.cs`). El script lo manda por correo a
esa misma cuenta. No tiene claves ni contraseñas, y no guarda los mensajes: solo cuenta cuántos llegaron hoy.

Lo publica el responsable **una sola vez** (unos 15 minutos). La IA no puede hacerlo: hace falta entrar a la cuenta.

## Publicarlo

1. Entre a <https://script.google.com> con la cuenta de la **casilla de reportes** (no con su cuenta personal).
2. Toque **Nuevo proyecto**. Arriba a la izquierda, cambie "Proyecto sin título" por `Buzón de reportes de Previsión AR`.
3. Borre todo lo que hay en el editor y pegue el contenido completo de `Codigo.gs` (este mismo directorio). Toque el
   ícono de guardar.
4. Arriba a la derecha, toque **Implementar** → **Nueva implementación**.
5. En "Seleccionar tipo" (el engranaje), elija **Aplicación web** y complete:
   - Descripción: `Buzón v1`
   - Ejecutar como: **Yo** (la cuenta de la casilla)
   - Quién tiene acceso: **Cualquier usuario** (tiene que ser este; si no, el programa no puede enviar)
6. Toque **Implementar**. Google pide permisos:
   - **Autorizar acceso** → elija la cuenta de la casilla.
   - Va a decir "Google no verificó esta app": es normal, porque la app es suya. Toque **Configuración avanzada** →
     **Ir a Buzón de reportes de Previsión AR (no seguro)** → **Permitir**. Pide permiso para "enviar correo
     electrónico en su nombre": es lo que hace el buzón (se lo manda a usted mismo).
7. **Dé el permiso de enviar correo** (la publicación no siempre lo pide): arriba, en la lista de funciones, elija
   **autorizar** y toque **Ejecutar**. Acepte los permisos como en el paso anterior. Abajo tiene que aparecer
   "Permiso concedido para …". Sin esto, el buzón rechaza todos los reportes.
   Si al tocar Ejecutar aparece "No se puede abrir el archivo en estos momentos" (y la dirección tiene `authuser=`),
   es porque el navegador tiene varias cuentas de Google abiertas: hágalo en una ventana privada, entrando solo con
   la cuenta de la casilla.
8. Copie la **URL de la aplicación web** (empieza con `https://script.google.com/macros/s/` y termina en `/exec`) y
   pásesela a la IA. Esa dirección va en `src/PrevisionAR.Web/Reportes/ClienteDelBuzonDeReportes.cs` y queda pública
   en el código: no es un secreto.

El código del script no depende de los acentos (la única que importa se arma con su código numérico): si al pegarlo los comentarios se ven
con letras raras ("Ã³"), no importa.

## Probarlo

- Abra la URL en el navegador: tiene que mostrar `{"ok":false,"motivo":"solo-post"}`. Eso confirma que está publicado
  y que no envía nada por GET.
- Envíe un reporte desde el programa: en unos segundos llega a la casilla, con el remitente "Previsión AR". Si el
  abogado dejó su correo, al tocar "Responder" la respuesta va a él.

## Si hay que cambiar el script

Pegue el código nuevo, guarde y vaya a **Implementar** → **Gestionar implementaciones** → el lápiz → en "Versión"
elija **Nueva versión** → **Implementar**. Así **la URL no cambia** y los programas instalados siguen funcionando.
Una "Nueva implementación" crearía otra URL y obligaría a sacar una versión nueva del programa.

**Registros adjuntos (ADR 0020):** desde la versión del programa que agrega "Adjuntar el registro de actividad", el
script adjunta al correo hasta 4 archivos `previsionar-AAAA-MM-DD.log`. Para que lleguen hay que actualizar el script
con **Nueva versión**, como se explica arriba. Hasta entonces, el script viejo manda el correo igual, sin los adjuntos.

## Si llega spam

La URL es pública. El script descarta lo que no tiene el formato del programa y acepta como mucho 50 reportes por
día (cuando se llega al tope, el programa le ofrece al abogado enviarlo desde su correo). Como la dirección es pública, alguien podría gastar los 50 envíos de un día: ese día los abogados envían desde su correo (el programa se lo ofrece solo). Si aun así llega basura:
cree una implementación nueva (URL nueva), pásele la URL a la IA para sacar una versión del programa, y cuando
esa versión haya llegado a los abogados, archive la implementación vieja en "Gestionar implementaciones".

## Límites de Google

Una cuenta gratuita puede enviar unos 100 correos por día desde scripts: el tope de 50 queda lejos. Google puede,
de vez en cuando, pedir que vuelva a autorizar el script; si los reportes dejan de llegar, entre a
<https://script.google.com>, abra el proyecto, elija **autorizar** y toque **Ejecutar** para que vuelva a pedir permiso.
