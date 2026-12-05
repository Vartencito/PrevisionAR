# Previsión AR — Guía de uso

Versión de prueba. Para abogados previsionalistas. Lleva unos 5 minutos.

## Qué hace (y qué no)

- **Hace:** calcula los años de servicios con aportes de una historia laboral, detecta superposiciones, verifica si la persona cumple la edad y los 30 años para la PBU (con compensación de edad) y arma un informe con el paso a paso y las normas que respaldan cada regla.
- **Avisa, sin calcular,** cuando puede corresponder un régimen diferencial o especial (construcción, docentes, insalubres, aeronavegantes, rurales, etc.).
- **Controla el detalle del beneficio** (pantalla aparte): con los años y promedios que figuran en el "detalle del beneficio" de ANSES, recalcula la PC y la PAP y muestra la diferencia con lo liquidado.
- **No hace todavía:** moratorias, cómputo por hijos, cálculo de regímenes especiales, cálculo completo del haber (PBU y actualización de remuneraciones). La historia laboral se carga a mano o se importa (pegando su texto o abriendo su PDF): el programa propone los períodos y usted los revisa. Todavía no lee PDF escaneados (fotos o imágenes).
- Es una **herramienta de apoyo**: no reemplaza su criterio profesional ni la resolución de ANSES.

## Privacidad

- El programa corre **solo en su computadora**. Sus casos nunca se envían a ningún servidor.
- **Actualizaciones automáticas** (vienen activadas; se cambian en "Configuración" o al instalar): el programa funciona sin internet y lo usa **solo para esto**. Al abrirse, consulta la página de versiones del proyecto en GitHub y, si hay una versión nueva, la descarga y la instala cuando usted cierra el programa. Esa consulta solo dice "Previsión AR, versión X": GitHub ve la dirección de internet de su conexión, como cuando visita cualquier página, pero **no recibe nada de sus casos ni de su computadora**. Si las desactiva, el programa no usa internet para nada.
- La versión `.zip` (sin instalar) no consulta nunca: se actualiza a mano.
- Solo se puede abrir desde la misma PC: otra computadora de la red no tiene acceso.
- Los casos que **guarde** quedan en esta PC, en la carpeta de datos del programa de su usuario de Windows (`%LOCALAPPDATA%\PrevisionAR\casos.db`; la ruta exacta se ve en "Mis casos"). No se envían a ningún lado y **no están cifrados**: proteja su cuenta de Windows con contraseña y, si puede, active BitLocker.
- Un caso borrado va a la **papelera** y se elimina la primera vez que abre el programa después de 30 días (o antes, si usted la vacía). Al eliminarse, el programa sobrescribe esos datos dentro del archivo. Como con cualquier archivo, el disco puede conservar rastros hasta que se reutiliza ese espacio: contra eso protege BitLocker. Las copias de seguridad que haya descargado antes siguen teniendo ese caso.
- "Exportar a archivo" descarga un `.previsionar.json` (normalmente en "Descargas"). Ese archivo y los PDF del informe quedan donde usted los guarde, bajo su resguardo, como cualquier documento del expediente.

## Instalar

1. Descargue el **instalador** `PrevisionAR-vX.Y.Z-instalador-windows.exe` desde la página de versiones del proyecto: <https://github.com/Vartencito/PrevisionAR/releases>.
2. Ábralo. Windows puede mostrar "Windows protegió su PC" porque el programa no tiene firma comercial: haga clic en **Más información** → **Ejecutar de todas formas**. Es software libre: el código está publicado en GitHub para quien quiera revisarlo.
3. Siga los pasos. **No pide permisos de administrador** y no hace falta instalar nada más. Deja un acceso directo en el menú Inicio (y en el escritorio, si deja marcada esa casilla). Uno de los pasos es la casilla **Actualizaciones automáticas** (ver Privacidad).
4. **Actualizar:** con las actualizaciones automáticas activadas, no tiene que hacer nada. Si las desactivó o usa el .zip, descargue el instalador de la versión nueva y ábralo: reemplaza el programa y **conserva sus casos**. No instale una versión anterior encima de una más nueva: no podría abrir sus casos. Si una versión nueva le trae un problema, avísenos desde "Reportar un problema".
5. **Desinstalar:** antes, descargue una copia de seguridad desde "Mis casos" y **cierre la ventana negra** del programa. Después: Configuración de Windows → Aplicaciones → "Previsión AR" → Desinstalar. Al final pregunta si también borra los casos guardados en esta PC: la respuesta por defecto es **No**. Si elige No, al volver a instalar los encuentra como estaban.

**Sin instalar (alternativa):** en la misma página está `PrevisionAR-vX.Y.Z-windows.zip`. Haga clic derecho → **Extraer todo** → elija una carpeta y abra **PrevisionAR.Web.exe** de esa carpeta. Usa los mismos casos que la versión instalada.

**Comprobar la descarga (opcional, para un técnico):** `SHA256SUMS.txt` tiene la huella de cada archivo. En PowerShell, `Get-FileHash <archivo>` debe dar el mismo número.

## Abrir

1. Busque **Previsión AR** en el menú Inicio (o use el acceso directo del escritorio). Si usa el .zip, haga doble clic en **PrevisionAR.Web.exe**.
2. La primera vez, Windows puede volver a mostrar el aviso "Windows protegió su PC": **Más información** → **Ejecutar de todas formas**.
3. Se abre una ventana negra (es el programa funcionando: **no la cierre** mientras lo usa) y el navegador con la pantalla de Previsión AR.
4. Si el navegador no se abre solo, escriba esta dirección en el navegador: `http://127.0.0.1:5064`.
5. Para salir, cierre la ventana negra.

## Usar

1. **Probar con un ejemplo:** en "Ejemplos", elija un caso de la lista y toque **Cargar ejemplo**. Debajo aparece qué resultado debería dar. Toque **Calcular** y compare.
2. **Cargar un caso propio:**
   - Referencia del caso (opcional, por ejemplo un número de carpeta). Sale en el informe.
   - Fecha de nacimiento y sexo.
   - Si trabajó en alguna actividad con régimen diferencial o especial (casilla; por defecto, no).
   - **Importar desde Mi ANSES (opcional):** en "Historia laboral", abra "Importar desde la historia laboral de Mi ANSES". Copie todo el texto de la historia laboral (de la página o del PDF: Ctrl+A y Ctrl+C), péguelo en el cuadro y toque **Leer**. También puede **abrir el PDF** de la historia laboral (o un archivo .txt o .html): el texto que leyó aparece en el cuadro, para que lo vea. Si alguna página es un escaneo, el programa le avisa cuál no pudo leer. El PDF no se guarda ni se envía a ningún lado (se lee sin IA). El programa muestra los períodos que encontró, con una columna "Revisar" y la lista de líneas que no pudo leer. Revíselos y toque **Agregar a la tabla** o **Reemplazar la tabla**. Nada se carga sin que usted lo acepte, y el texto no se guarda.
     - **Con el PDF "Toda la historia laboral" de ANSES**, el programa reconoce sus secciones. Propone un período por trabajo, con el día del alta y de la baja que figuran en "Relación laboral", y no repite el trabajo por aparecer también en el resumen. Si la persona sigue trabajando, el período queda sin fecha de fin. Las secciones que todavía no se leen (autónomos, monotributo, servicios anteriores a 07/94, etc.) no se pasan por alto: si tienen datos, aparecen en la lista de líneas no leídas para que las cargue a mano.
   - Un renglón por cada período de la historia laboral: empleador, desde, hasta (vacío si sigue trabajando), tipo y origen ("Con aportes" o "Sin aportes", en una lista). **Agregar período** suma un renglón.
   - Fecha de cálculo: normalmente, la fecha de la solicitud.
3. Toque **Calcular**. Abajo aparece el informe: si cumple los requisitos, el paso a paso, el cómputo separado antes y después de julio de 1994, las superposiciones y los períodos que no se computaron.
4. **Guardar el caso para seguir otro día:** toque **Guardar**. El caso queda en **Mis casos** (menú de arriba), aunque cierre el programa. Para retomarlo, entre a Mis casos y toque **Abrir**; se puede buscar por referencia. Se guardan solo los datos cargados: al abrirlo, toque **Calcular** de nuevo. **Nuevo caso** deja la pantalla en blanco.
   - **Llevar un caso a otra PC o a la carpeta del cliente:** **Exportar a archivo** (en la pantalla del caso o en Mis casos) descarga un `.previsionar.json`. En la otra PC, use **Abrir archivo** y después **Guardar** para sumarlo a sus casos. Los archivos guardados con la versión anterior se abren igual.
   - **Borrar:** en Mis casos, **Borrar** lo pasa a la **Papelera**, donde se puede **Recuperar** durante 30 días.
   - **Copia de seguridad:** al pie de Mis casos, **Descargar copia de seguridad** baja un archivo `PrevisionAR-respaldo-AAAA-MM-DD.db` con todos sus casos (también los de la papelera). Guárdelo **fuera de esta PC** (pendrive o disco externo) y hágalo seguido: si la PC se rompe, es la única forma de recuperar los casos. La copia no está cifrada.
   - **Restaurar una copia:** en el mismo lugar, elija el archivo `.db`. El programa lo revisa y le dice cuántos casos tiene antes de reemplazar nada. La base que tenía no se borra: queda en la misma carpeta con el nombre `casos-antes-de-restaurar-AAAA-MM-DD-HHmm.db`, por si quiere volver atrás (si no la necesita, puede borrarla a mano).
5. **Imprimir o guardar como PDF:** toque **Imprimir informe o guardar como PDF**. En la ventana de impresión elija su impresora o "Guardar como PDF". En el papel sale solo el informe, sin los campos de carga.

## Controlar el detalle del beneficio

1. Arriba de la pantalla, toque **Control del detalle del beneficio**.
2. Copie del detalle de ANSES:
   - la fecha de solicitud;
   - el tiempo tomado antes y después de julio de 1994, en años y meses, por relación de dependencia, autónomos y simultáneos (los vacíos valen cero);
   - los promedios ("Haber Rel. Dep." y "Haber Autónomos");
   - la PC y la PAP liquidadas;
   - si lo tiene, el haber mínimo vigente a la solicitud (sin él no se controla el tope de la PC).
3. Toque **Controlar**. Aparece una tabla con lo que calcula el programa, lo liquidado y la diferencia ("a favor" o "en contra" del beneficiario), el paso a paso con las normas y los criterios todavía no confirmados.
4. Solicitudes anteriores al 01/07/2007 quedan fuera de alcance (la PAP era 0,85 %): el programa lo avisa y no calcula.
5. Esta pantalla no se guarda en el archivo del caso: para conservarla, imprímala o guárdela como PDF.

## Cómo leer el resultado

- **Años, meses y días:** "27a 0m 0d" son 27 años, 0 meses y 0 días.
- **Superposiciones:** cuando dos trabajos se pisan en el tiempo, ese tramo se cuenta una sola vez.
- **Aviso de régimen diferencial o especial:** aparece si marcó la casilla, o si la persona no cumple el régimen general y tiene 50 años o más. No cambia el resultado: es una señal para revisar la certificación de servicios. Trae una lista de referencia con la norma de cada régimen.
- **Criterios no confirmados:** al final del informe hay una lista de criterios que todavía no confirmó un previsionalista, como el tratamiento de los días sueltos. Si alguno no coincide con lo que hace ANSES, el resultado puede cambiar. **Su opinión sobre esos puntos es lo más útil para nosotros.**

## Si algo no anda o no coincide

- **"No se pudo iniciar: el programa ya está abierto"**: ya hay una ventana negra abierta. Use esa, o ciérrela y vuelva a abrir el programa.
- **La pantalla se ve sin formato**: extraiga el .zip completo antes de abrir el programa (no lo abra desde adentro del .zip).

Anote el caso (con datos ficticios o tapados), qué resultado esperaba y cuál le dio el programa, y avísenos desde **Reportar un problema**. **No envíe datos reales de clientes.**

## Configuración

En el menú, **Configuración** muestra la versión del programa, la casilla **Actualizaciones automáticas** y cuándo se comprobó por última vez si había versiones nuevas. El programa funciona sin internet; con la casilla activada, usa internet solo para buscar e instalar versiones nuevas. Si desactiva la casilla, se borra lo que se hubiera descargado y no se instala nada. La versión .zip no busca versiones nuevas.

Cuando hay una versión nueva lista, arriba de todas las pantallas aparece **"Hay una versión nueva… Se instalará cuando cierre el programa"**, con **Qué cambió** (abre la página de esa versión) e **Instalar ahora** (guarde sus casos antes: el programa se cierra y vuelve a abrirse solo en menos de un minuto).

## Reportar un problema

En el menú de arriba, a la derecha, **Reportar un problema** sirve para avisar un error, una queja o una sugerencia en cualquier momento.

1. Elija el tipo (Problema, Queja o Sugerencia) y escriba qué hizo, qué esperaba y qué pasó. Hasta 3.000 caracteres.
2. Toque **Preparar el correo**. Si el texto parece tener un CUIL, un DNI, un correo o un teléfono, el programa le avisa. **Tapar y continuar** reemplaza esos datos por "[dato quitado]".
3. Revise la vista previa. Es **exactamente** lo que se envía: su texto más la fecha y hora, la versión del programa y la pantalla desde la que abrió el reporte. Nada de su computadora ni de sus casos.
4. Toque **Abrir mi correo**, **Abrir en Gmail** o **Abrir en Outlook.com**, revise el mensaje y envíelo. Si no se abre nada, use **Copiar texto** y mándelo a la dirección que aparece en pantalla.

El programa no envía nada por su cuenta: el correo sale desde su casilla. Lo lee el responsable del proyecto, con ayuda de un asistente de IA para clasificarlo. Si lleva a un cambio, se describe con otras palabras y sin datos suyos.
