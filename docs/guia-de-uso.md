# Previsión AR — Guía de uso

Guía completa para abogados previsionalistas y para quien prueba el programa. Explica cada pantalla, cada botón y cómo leer los resultados.

**Índice**

1. [Qué es y qué hace](#1-qué-es-y-qué-hace)
2. [Privacidad y seguridad](#2-privacidad-y-seguridad)
3. [Instalar, actualizar y desinstalar](#3-instalar-actualizar-y-desinstalar)
4. [Abrir y cerrar el programa](#4-abrir-y-cerrar-el-programa)
5. [Primeros 5 minutos: probar con un ejemplo](#5-primeros-5-minutos-probar-con-un-ejemplo)
6. [Cargar y calcular un caso](#6-cargar-y-calcular-un-caso)
7. [Importar la historia laboral de ANSES](#7-importar-la-historia-laboral-de-anses)
8. [Cómo leer el informe](#8-cómo-leer-el-informe)
9. [Guardar, abrir y organizar casos](#9-guardar-abrir-y-organizar-casos)
10. [Copia de seguridad y restaurar](#10-copia-de-seguridad-y-restaurar)
11. [Controlar el detalle del beneficio](#11-controlar-el-detalle-del-beneficio)
12. [Asistente de IA: preguntas sobre sus casos](#12-asistente-de-ia-preguntas-sobre-sus-casos)
13. [Configuración y actualizaciones](#13-configuración-y-actualizaciones)
14. [Reportar un problema](#14-reportar-un-problema)
15. [Si algo no anda](#15-si-algo-no-anda)
16. [Glosario](#16-glosario)

---

## 1. Qué es y qué hace

Previsión AR es un programa **gratuito y libre** que corre en su computadora con Windows. Sirve para revisar casos del régimen general (Ley 24.241).

**Lo que hace:**

- **Cómputo de servicios:** suma los años, meses y días de servicios con aportes de una historia laboral. Separa lo anterior y lo posterior a julio de 1994 y la relación de dependencia de los servicios autónomos.
- **Superposiciones:** detecta los tramos en que dos trabajos se pisan y los cuenta una sola vez.
- **Requisitos de la PBU:** verifica la edad (65 años los hombres y 60 las mujeres) y los 30 años de servicios, incluida la compensación de edad excedente por servicios faltantes.
- **Informe auditable:** el paso a paso, con la norma que respalda cada regla y la lista de criterios que todavía no confirmó un previsionalista. Se imprime o se guarda como PDF.
- **Aviso de régimen diferencial o especial:** avisa cuando puede corresponder uno (construcción, docentes, insalubres, aeronavegantes, rurales, etc.), sin calcularlo.
- **Control del detalle del beneficio:** con los datos del detalle de ANSES, recalcula la PC y la PAP y muestra la diferencia con lo liquidado.
- **Promedio de las 120 remuneraciones:** con las remuneraciones y los coeficientes del PRPA, calcula el promedio y dice si coincide al centavo con el de ANSES (versión de prueba).
- **Importa la historia laboral** pegando su texto o abriendo el PDF de ANSES, y propone los períodos para que usted los revise.
- **Guarda sus casos** en la PC, con papelera, búsqueda y copia de seguridad.
- **Asistente de IA (opcional):** un chat que explica el informe y responde preguntas sobre sus casos guardados, con un modelo de IA que corre en su PC. No calcula ni decide.

**Lo que todavía no hace:** moratorias, cómputo por hijos, cálculo de regímenes especiales, cálculo completo del haber (PBU y actualización de remuneraciones).

Es una **herramienta de apoyo**: no reemplaza su criterio profesional ni la resolución de ANSES. Las reglas están en revisión con previsionalistas. Cada criterio no confirmado figura en el informe.

## 2. Privacidad y seguridad

- El programa corre **solo en su computadora**. Sus casos nunca se envían a ningún servidor.
- Solo se puede abrir **desde la misma PC**: otra computadora de la red no tiene acceso.
- **Internet:** el programa funciona sin internet y lo usa **solo para dos cosas** (más una tercera que usted puede activar, ver abajo). La primera son las **actualizaciones automáticas**, que vienen activadas (se cambian al instalar o en "Configuración"). Con ellas activadas, al abrirse consulta la página de versiones del proyecto en GitHub y, si hay una versión nueva, la descarga y la instala cuando usted cierra el programa. Esa consulta solo dice "Previsión AR, versión X". GitHub ve la dirección de internet de su conexión, como cuando visita cualquier página, pero **no recibe nada de sus casos ni de su computadora**. La versión `.zip` (sin instalar) nunca consulta. La segunda: el programa usa internet **cuando usted toca Enviar en "Reportar un problema"** (sección 14), aunque tenga las actualizaciones desactivadas o use la versión `.zip`: envía exactamente el mensaje que usted ve en pantalla, nada más.
- **Lectura en internet (opción C, desactivada si usted no la configura):** si en "Configuración" elige un **modelo de visión en internet**, las páginas **escaneadas** que lea se pueden mandar a ese proveedor. Antes de mandar nada, el programa recorta cada foto (solo la tabla, sin el encabezado con el nombre y el CUIL), no ofrece las páginas donde ve un CUIL de persona o un DNI, le muestra exactamente qué imágenes saldrían y espera que toque **Enviar**; las que desmarque se leen en su PC. El texto de los PDF y sus casos nunca se mandan. El proveedor puede guardar las imágenes según sus condiciones: usted es responsable de contar con la autorización de su cliente. Cada envío queda anotado en `casos.db` (fecha, dirección, modelo, documento y una huella de cada imagen, **sin las imágenes**). La clave del proveedor se guarda cifrada con su cuenta de Windows.
- **Dónde quedan los casos guardados:** en la carpeta de datos del programa de su usuario de Windows, en `%LOCALAPPDATA%\PrevisionAR\casos.db`. La ruta exacta se ve en "Mis casos". **No están cifrados**: proteja su cuenta de Windows con contraseña y, si puede, active BitLocker. En la misma carpeta, `reportes.json` guarda el correo que usted deje en "Reportar un problema" para que le respondan (sección 14), si lo deja.
- **Papelera:** un caso borrado se elimina definitivamente la primera vez que abre el programa después de 30 días, o antes si vacía la papelera. Al eliminarse, el programa sobrescribe esos datos dentro del archivo. El disco puede conservar rastros hasta que se reutiliza ese espacio: contra eso protege BitLocker. Las copias de seguridad descargadas antes siguen teniendo el caso.
- **Archivos que usted descarga** (casos exportados, copias de seguridad, PDF del informe) quedan donde los guarde, bajo su resguardo, como cualquier documento del expediente.
- **Asistente de IA:** habla con Ollama, otro programa de su PC, en la dirección `127.0.0.1`: los datos no salen de la computadora. La conversación no se guarda.
- **Documentos importados:** el texto o el PDF que importa no se guarda: se lee, se proponen los períodos y se descarta.

## 3. Instalar, actualizar y desinstalar

### Instalar

1. Entre a la página de versiones del proyecto: <https://github.com/Vartencito/PrevisionAR/releases>. En la versión más reciente, descargue el **instalador** `PrevisionAR-vX.Y.Z-instalador-windows.exe`.
2. Ábralo. Windows puede mostrar "Windows protegió su PC" porque el programa no tiene firma comercial. Haga clic en **Más información** → **Ejecutar de todas formas**. Es software libre: el código está publicado para quien quiera revisarlo.
3. Siga los pasos. **No pide permisos de administrador** y no hace falta instalar nada más.
   - Deja un acceso directo en el menú Inicio y, si deja marcada esa casilla, en el escritorio.
   - Uno de los pasos es la casilla **Actualizaciones automáticas**. Viene marcada y se puede cambiar después en "Configuración".
4. Al terminar, puede abrir el programa desde la última pantalla del instalador.

**Sin instalar (alternativa):** en la misma página está `PrevisionAR-vX.Y.Z-windows.zip`. Haga clic derecho → **Extraer todo**, elija una carpeta y abra **PrevisionAR.Web.exe** desde esa carpeta. No lo abra desde adentro del .zip. Usa los mismos casos que la versión instalada, pero no se actualiza sola.

**Comprobar la descarga (opcional, para un técnico):** `SHA256SUMS.txt` tiene la huella de cada archivo. En PowerShell, `Get-FileHash <archivo>` debe dar el mismo número.

### Actualizar

- **Con las actualizaciones automáticas activadas** no tiene que hacer nada (ver la sección 13).
- **A mano:** descargue el instalador de la versión nueva y ábralo. Reemplaza el programa y **conserva sus casos**.
- No instale una versión anterior encima de una más nueva: no podría abrir sus casos.

### Desinstalar

1. Antes, descargue una copia de seguridad desde "Mis casos" y **cierre la ventana negra** del programa.
2. Configuración de Windows → Aplicaciones → "Previsión AR" → Desinstalar.
3. Al final pregunta si también borra los casos guardados en esta PC. La respuesta por defecto es **No**: si elige No, al volver a instalar los encuentra como estaban.

## 4. Abrir y cerrar el programa

1. Busque **Previsión AR** en el menú Inicio o use el acceso directo del escritorio. Con el .zip, haga doble clic en **PrevisionAR.Web.exe**.
2. La primera vez, Windows puede volver a mostrar "Windows protegió su PC": **Más información** → **Ejecutar de todas formas**.
3. Se abre una **ventana negra**: es el programa funcionando, **no la cierre** mientras lo usa. También se abre el navegador con la pantalla de Previsión AR.
4. Si el navegador no se abre solo, escriba en el navegador `http://127.0.0.1:5064`.
5. **Para salir, cierre la ventana negra.** Cerrar solo la pestaña del navegador deja el programa abierto.

**El menú de arriba** está en todas las pantallas:

| Opción | Para qué |
|---|---|
| Cómputo y requisitos de la PBU | Cargar un caso, calcularlo e imprimir el informe |
| Control del detalle del beneficio | Recalcular la PC y la PAP de un beneficio ya otorgado |
| Mis casos | Los casos guardados, la papelera y la copia de seguridad |
| Asistente | Preguntas al asistente de IA sobre todos sus casos guardados |
| Configuración | Versión del programa, actualizaciones automáticas y asistente de IA |
| Reportar un problema | Avisar un error, una queja o una sugerencia |

## 5. Primeros 5 minutos: probar con un ejemplo

1. En **Cómputo y requisitos de la PBU**, sección **Ejemplos**, elija un caso de la lista y toque **Cargar ejemplo**.
2. Debajo de la lista aparece qué debería dar ese caso. Los ejemplos salen de las fichas de reglas del proyecto y usan datos ficticios.
3. Toque **Calcular** y compare el informe con lo esperado.

Ejemplos disponibles:

| Ejemplo | Qué muestra |
|---|---|
| R002 caso 1 | Hombre que cumple edad y 30 años de aportes, sin compensación |
| R002 caso 3 | No cumple: le faltan 5 meses de edad; los servicios de más no compensan edad |
| R002 caso 5 | Cumple gracias a la compensación de edad excedente |
| R002 caso 7 | La compensación no alcanza (redondeo a validar) |
| R002 caso 9 | 359 meses y 20 días: los días sueltos no completan el mes 360 (a validar) |
| R001 caso 11 | Dependencia y autónomo al mismo tiempo: el tramo simultáneo se cuenta una vez |
| Mixto | Antes y después de 1994, autónomo, superposición y un período sin aportes |

## 6. Cargar y calcular un caso

Todo se hace en **Cómputo y requisitos de la PBU**, de arriba hacia abajo.

### Caso

- **Guardar:** guarda el caso en "Mis casos". Si el caso ya estaba guardado, actualiza ese mismo caso.
- **Guardar como caso nuevo** (aparece cuando el caso ya está guardado): guarda una copia aparte, para probar variantes sin tocar el original.
- **Nuevo caso:** deja la pantalla en blanco. Si hay cambios sin guardar, primero pregunta (**Sí, descartar los cambios** o **Cancelar**).
- **Exportar a archivo:** descarga un `.previsionar.json` para llevar el caso a otra PC o archivarlo con el expediente.
- **Abrir archivo:** abre un `.previsionar.json`. Después toque **Guardar** si quiere sumarlo a sus casos. Los archivos de versiones anteriores se abren igual.

### Persona

- **Referencia del caso** (opcional): por ejemplo, el número de carpeta. Sale en el informe y sirve para buscarlo en "Mis casos". **Use una referencia, no el nombre del cliente**, si va a compartir el informe o un reporte.
- **Fecha de nacimiento** y **sexo** (Hombre o Mujer).
- Casilla **Trabajó en alguna actividad con régimen diferencial o especial**: márquela si corresponde (construcción, docentes, insalubres, aeronavegantes, rurales, etc.). No cambia el cálculo: hace que el informe muestre el aviso del régimen.

### Historia laboral

Un renglón por cada período:

| Columna | Qué poner |
|---|---|
| Empleador o actividad | Nombre del empleador (o "Autónomo", "Monotributo", etc.) |
| Desde | Primer día del período |
| Hasta (vacío = sigue) | Último día. Vacío si sigue trabajando: se toma hasta la fecha de cálculo |
| Tipo | Relación de dependencia o Autónomo |
| Con aportes | Con aportes o Sin aportes. Los períodos sin aportes se muestran en el informe pero no se computan |

- **Agregar período** suma un renglón; **Quitar** borra ese renglón.
- Para no cargar todo a mano, use **Importar desde la historia laboral de Mi ANSES** (sección 7).

### Cálculo

- **Fecha de cálculo (solicitud):** normalmente, la fecha de la solicitud. Los períodos sin fecha de fin se cuentan hasta este día y la edad se mide a este día.
- Toque **Calcular**. Abajo aparece el informe. Si falta un dato o hay una fecha imposible, el programa lo dice antes de calcular.
- **Imprimir informe o guardar como PDF:** abre la ventana de impresión. Elija su impresora o "Guardar como PDF". En el papel sale solo el informe, sin los campos de carga.
- Si cambia un dato después de calcular, vuelva a tocar **Calcular**: el informe muestra siempre los datos con que se calculó.

## 7. Importar la historia laboral de ANSES

En **Historia laboral**, abra **Importar desde la historia laboral de Mi ANSES**.

1. Tiene dos formas:
   - **Abrir el archivo:** elija el **PDF** de la historia laboral, o un `.txt` o `.html`. El texto leído aparece en el cuadro, para que lo vea.
   - **Pegar el texto:** copie todo el texto de la historia laboral (Ctrl+A y Ctrl+C en la página o en el PDF) y péguelo en el cuadro.
2. Al abrir un archivo, la lectura empieza sola; si pegó el texto, toque **Leer**. El programa muestra una tabla con los **períodos que propone**. La columna **Revisar** explica lo que conviene mirar.
3. Abajo aparecen las **líneas que no pudo leer**, con su número. Esos datos se cargan a mano.
4. Elija **Agregar a la tabla** (suma a lo que ya había), **Reemplazar la tabla** (borra lo anterior) o **Descartar**. **Nada se carga sin que usted lo acepte.**

**Con el PDF "Toda la historia laboral" de ANSES**, el programa reconoce sus secciones:

- Propone **un período por trabajo**, desde el alta hasta la baja que figuran en "Relación laboral". No repite el trabajo por aparecer también en el resumen y en los aportes mes a mes.
- Si la persona **sigue trabajando**, el período queda sin fecha de fin.
- Si hay **meses sin aportes** en medio de un trabajo, lo corta en dos y lo avisa.
- Si un alta o una baja no coincide con los meses con aportes, o un empleador lo recontrató, **lo avisa** en la columna Revisar.
- Las secciones que todavía no se leen (servicios anteriores a 07/94, autónomos, monotributo, casas particulares, etc.) **no se pasan por alto**: si tienen datos, aparecen en las líneas no leídas.

Con otros formatos, el programa busca en cada renglón fechas, CUIT y nombres, y avisa todo lo dudoso. Todo lo importado entra como "Con aportes", porque es lo que registra ANSES: cámbielo si corresponde.

**PDF escaneados** (fotos o imágenes): el programa lee esas páginas con el lector elegido en **Configuración** (por defecto, el **lector de texto de Windows**), en su PC y sin internet (salvo que haya elegido la opción C, que le pide permiso antes de cada envío), y pone el texto en el cuadro. El lector puede equivocarse con una letra o un número: **revise el texto y los períodos propuestos contra el PDF** antes de agregarlos. Si una página no se pudo leer, el programa le avisa cuál. Mientras lee, puede tocar **Cancelar la lectura**. El lector necesita el idioma español de Windows (Configuración de Windows → Hora e idioma → Idioma); si falta, el programa lo dice.

## 8. Cómo leer el informe

El informe tiene estas partes, en este orden:

1. **Encabezado:** referencia del caso, fecha de emisión y fecha de cálculo.
2. **Datos considerados:** los datos con que se calculó.
3. **Requisitos de la PBU:** si **cumple** o **no cumple** la edad y los 30 años, y por qué. Si hubo compensación de edad por servicios, muestra cuántos meses de edad excedente se usaron.
4. **Aviso: posible régimen diferencial o especial** (solo si corresponde): aparece si marcó la casilla, o si la persona no cumple el régimen general y tiene 50 años o más. **No cambia el resultado:** es una señal para revisar la certificación de servicios. Trae la norma de cada régimen.
5. **Cómputo de servicios:** el total en años, meses y días. "27a 3m 10d" son 27 años, 3 meses y 10 días.
6. **Desglose por tramo y tipo:** antes y después de julio de 1994 (sirve para la PC y la PAP), en relación de dependencia y autónomo.
7. **Superposiciones (contadas una sola vez):** los tramos en que dos trabajos se pisan.
8. **Períodos no computados:** los cargados como "Sin aportes" y lo que no se pudo contar, con el motivo.
9. **Normas aplicadas:** cada regla con su norma (ley, decreto y artículo).
10. **Criterios todavía no confirmados por un previsionalista:** por ejemplo, cómo se cuentan los días sueltos. Si alguno no coincide con lo que hace ANSES, el resultado puede cambiar. **Su opinión sobre esos puntos es lo más útil para el proyecto.**

## 9. Guardar, abrir y organizar casos

**Mis casos** (menú de arriba) lista los casos guardados en esta PC, con referencia, fecha de creación y de última modificación.

- **Buscar:** escriba parte de la referencia.
- **Abrir:** lleva el caso a la pantalla de cálculo. Se guardan los datos cargados, no el informe: al abrirlo, toque **Calcular** de nuevo.
- **Exportar:** descarga ese caso como `.previsionar.json`.
- **Borrar:** lo pasa a la **Papelera** (pide confirmación).

**Papelera** (enlace debajo de la lista de "Mis casos"): muestra los casos borrados, cuándo se borraron y desde qué día se eliminan.

- **Recuperar:** lo devuelve a "Mis casos".
- **Eliminar ahora:** lo borra definitivamente (confirma con **Sí, eliminar**).
- **Vaciar papelera:** elimina todos (confirma con **Sí, vaciar**).
- Lo que queda en la papelera se elimina solo al abrir el programa, cumplidos 30 días.

## 10. Copia de seguridad y restaurar

Al pie de **Mis casos**, sección **Copia de seguridad**:

- **Descargar copia de seguridad:** baja `PrevisionAR-respaldo-AAAA-MM-DD.db` con **todos** sus casos, también los de la papelera. Guárdelo **fuera de esta PC** (pendrive, disco externo) y hágalo seguido: si la PC se rompe, es la única forma de recuperarlos. La copia no está cifrada.
- **Restaurar una copia:** elija un archivo `.db`. El programa lo revisa y le dice cuántos casos tiene antes de reemplazar nada. Confirme con **Sí, restaurar la copia**. La base que tenía no se borra: queda en la misma carpeta como `casos-antes-de-restaurar-AAAA-MM-DD-HHmm.db`, por si quiere volver atrás.

## 11. Controlar el detalle del beneficio

Sirve para revisar la PC y la PAP de un beneficio ya otorgado, con los datos del "detalle del beneficio" de ANSES.

1. En el menú, toque **Control del detalle del beneficio**.
2. Copie del detalle:
   - **Solicitud:** la fecha de solicitud.
   - **Tiempo tomado:** años y meses antes y después de julio de 1994, en relación de dependencia, autónomos y simultáneos, como figura en el detalle. Los vacíos valen cero.
   - **Importes del detalle:** "Haber Rel. Dep." y "Haber Autónomos" (los promedios), la PC y la PAP liquidadas y, si lo tiene, el haber mínimo vigente a la solicitud. Sin el haber mínimo no se controla el tope de la PC.
3. Toque **Controlar**. Aparece:
   - una tabla con lo que calcula el programa, lo liquidado y la **diferencia**, a favor o en contra del beneficiario;
   - **Cómo se calculó**, paso a paso con las normas;
   - **Normas y criterios todavía no confirmados**.
4. Las solicitudes anteriores al 01/07/2007 quedan fuera de alcance, porque la PAP era del 0,85 %. El programa lo avisa y no calcula.
5. Esta pantalla no se guarda con el caso: para conservarla, toque **Imprimir informe o guardar como PDF**.

### Probar el promedio con las 120 remuneraciones (versión de prueba)

Sirve para saber, antes de reajustar, si el promedio de remuneraciones da igual que el de ANSES. Se puede probar las veces que haga falta: todo corre en su PC.

1. En la misma pantalla, cargue el **"Haber Rel. Dep."** del detalle: es el promedio de ANSES contra el que se compara.
2. En **Probar el promedio de dependencia con las 120 remuneraciones**, toque **Abrir el PDF del PRPA** y elija el PDF (con texto o escaneado: las fotos se leen con el lector elegido en **Configuración**, en su PC y sin internet, salvo con la opción C, que le pide permiso antes de cada envío). El programa completa los meses, el Haber Rel. Dep. y la sumatoria si los encuentra, calcula el promedio y le avisa los renglones que no pudo leer y los meses que faltan. **Revise siempre lo leído contra el PDF** y corrija en el cuadro lo marcado; después toque **Calcular el promedio**. El PDF no se guarda.

   Si prefiere, pegue los 120 meses del "Detalle de remuneraciones" del PRPA, uno por línea y **tal como vienen** (por ejemplo: `2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000`). El programa usa el importe actualizado de ANSES y muestra el coeficiente deducido (actualizado ÷ original). También acepta mes/año, remuneración y coeficiente, por ejemplo `03/2020 125.000,50 1,234567`, copiados de una planilla. **No incluya el aguinaldo.**
3. Si lo tiene, cargue el **tope**: la base imponible máxima vigente al cese. Si quiere, cargue también la **sumatoria de remuneraciones** de relación de dependencia que figura en el detalle del beneficio: si el promedio no coincide, el programa le dice si la diferencia ya está en la suma (algún mes mal cargado).
4. Toque **Calcular el promedio**. Aparece:
   - el promedio calculado y si **coincide al centavo con ANSES** (en verde) o la diferencia (en amarillo);
   - **Cómo se calculó**, con las normas;
   - **Mes por mes**: la remuneración, el coeficiente, la actualizada y si se le aplicó el tope. Sirve para encontrar el dato mal cargado.
5. Si una línea no se entiende, o no son exactamente 120 meses distintos, el programa lo dice y no calcula. Un número como `1.125` o `125,000` puede ser miles o decimales: el programa no adivina y pide escribirlo como `1.125,00` o `1,125`. Si cambia un dato, vuelva a tocar **Calcular el promedio**.
6. Si no tiene el promedio de ANSES, puede tocar **Usar este promedio como "Haber Rel. Dep."** y después **Controlar** para ver la PC y la PAP.
7. **Imprimir informe o guardar como PDF** incluye el detalle mes por mes.

## 12. Asistente de IA: preguntas sobre sus casos

El asistente es un chat: usted le escribe una pregunta sobre el caso que tiene en pantalla o sobre sus casos guardados, y le contesta en lenguaje claro. Es **opcional**: el resto del programa funciona igual sin él.

**Qué hace y qué no:**

- **Repite y explica** los resultados que calculó el programa: servicios, superposiciones, edad, requisitos de la PBU, avisos.
- **No calcula ni decide.** Si le pide un cálculo nuevo ("¿y si trabaja dos años más?"), le va a pedir que cargue el período y toque **Calcular**.
- **No es un criterio jurídico** ni reemplaza el informe. Verifique siempre en el informe.
- **Nada del chat cambia sus casos**, se guarda o se imprime. Si sale de la página, cambia el caso en pantalla, vuelve a calcular con otros datos o cierra el programa, la conversación se borra. En la pantalla de carga, los enlaces a otros casos se abren en otra pestaña, para no perder lo que está editando.

**Instalarlo (una sola vez):** el asistente usa **Ollama**, un programa gratuito que hace funcionar un modelo de IA en su propia PC.

1. Descargue Ollama para Windows desde su página oficial (ollama.com) e instálelo.
2. Abra "Símbolo del sistema" y escriba `ollama pull llama3.2:3b`. Descarga unos 2 GB, una sola vez.
3. En Previsión AR, abra **Configuración** y toque **Probar conexión**: tiene que decir "Conectado".

Requisitos: 8 GB de memoria y 3 GB libres en disco. Sin placa de video funciona, pero **lento**: una respuesta puede tardar uno o dos minutos. Mientras tanto se ve el tiempo transcurrido y el botón **Cancelar**.

**Privacidad:** con la dirección que viene (`http://127.0.0.1:11434/v1`) los datos van de Previsión AR a Ollama **dentro de su PC** y no salen a internet. Arriba del chat dice siempre "Usando: Local: …". Una dirección externa (otra computadora o un servicio en internet) figura como "todavía no habilitada" y el programa no le envía nada.

**Preguntar sobre el caso en pantalla:**

1. Cargue el caso y toque **Calcular**.
2. Debajo de "Cálculo", toque **Preguntar al asistente sobre este caso**.
3. Toque **Explicar este informe** o escriba su pregunta y toque **Enviar**.

Si todavía no calculó, o cambió algún dato después de calcular, el chat dice **"Toque Calcular antes de preguntar"** y no envía nada. Así cada número de la respuesta está en el informe que tiene a la vista.

**Preguntar sobre todos sus casos:** en el menú, **Asistente**. El asistente ve un **índice** de todos sus casos guardados (cuántos cumplen, cuáles tienen superposiciones, etc.), un **resumen** de cada uno y, **en detalle**, los que marque en la lista de abajo (hasta 3) o nombre en la pregunta por su referencia ("¿qué pasa con carpeta 123?", solo si la referencia tiene 4 letras o más) o por su código ("C12"; úselo para referencias cortas). Por ejemplo: "¿Qué casos cumplen los requisitos?" o "¿Qué casos tienen superposiciones?".

**Cómo leer la respuesta:**

- Los casos aparecen con su código y su referencia, como **C12 (carpeta 123)**. Si toca el enlace, se abre ese caso.
- Debajo de cada pregunta, **"Se usó"** dice qué datos vio el asistente (por ejemplo, "detalle de C12, índice de 42 casos y resumen de 30 de 41 casos") y avisa si algo no entró.
- Debajo de cada respuesta, el pie dice el modelo usado y aclara que no es un criterio jurídico.
- **Nueva conversación** borra la charla y empieza de cero.

**El control de las respuestas:** antes de mostrar una respuesta, el programa revisa que **cada número, fecha y norma** que menciona figure en los datos que calculó. Si el asistente inventó algo (por ejemplo, un cálculo propio o una ley que no figura en los resultados del programa), **la respuesta no se muestra**: aparece un aviso, **Ver por qué** (lo que no se encontró) y **Preguntar de nuevo**.

**Límites del control:** no detecta un razonamiento equivocado con números correctos (por ejemplo, decir "cumple" cuando el informe dice "no cumple"), un consejo jurídico sin números ni una norma citada sin número ni la palabra "ley". Por eso: **ante cualquier duda, manda el informe**.

**Si no anda:**

- "No se encontró un modelo de IA en esta PC": Ollama no está abierto o no está instalado. Siga los pasos de arriba y toque **Comprobar de nuevo**.
- "Falta el modelo": escriba `ollama pull llama3.2:3b` o elija en Configuración uno de los modelos instalados.
- "El pedido no entró en la memoria del modelo": desmarque casos, haga una pregunta más corta o suba la **ventana de contexto** en Configuración (si su PC tiene memoria de sobra).
- Se demora mucho: es normal sin placa de video. Puede tocar **Cancelar** y seguir usando el programa.

## 13. Configuración y actualizaciones

**Configuración** muestra:

- la **versión del programa**, que conviene mencionar al reportar un problema;
- la casilla **Actualizaciones automáticas** y cuándo se comprobó por última vez si había versiones nuevas;
- la sección **Asistente de IA**: a qué programa de IA de esta PC se conecta (Ollama), con qué modelo, y el botón **Probar conexión**. Con una dirección local (la que viene) los datos no salen de la PC; una dirección externa figura como "todavía no habilitada" y no se le envía nada.
- la sección **Lectura de PDF escaneados**: con qué se leen las fotos del PRPA o de la historia laboral. Viene elegido el **lector de texto de Windows** (rápido y sin instalar nada). La otra opción es un **modelo de visión en esta PC** (con Ollama): puede leer mejor fotos difíciles, pero es más lento y necesita una PC potente; escriba el nombre del modelo que instaló y toque **Probar el lector**. Con esas dos opciones las fotos no salen de su computadora. La tercera, **modelo de visión en internet**, usa un proveedor que usted contrate: escriba su dirección (https), el modelo y la clave, marque el aviso y toque **Probar el lector** (solo consulta la lista de modelos, no manda imágenes). Con ella, cada lectura le muestra antes las imágenes recortadas que saldrían (vea "Privacidad").

**Cómo funcionan las actualizaciones automáticas:**

1. Al abrir el programa, unos segundos después, consulta si hay una versión nueva.
2. Si la hay, la descarga y comprueba su huella. Arriba de todas las pantallas aparece **"Hay una versión nueva… Se instalará cuando cierre el programa"**.
3. Al cerrar el programa (la ventana negra), se instala sola. La próxima vez que lo abra ya está actualizado, con sus casos intactos.
4. Desde el aviso: **Qué cambió** abre la página de esa versión. **Instalar ahora** pide confirmación (**Instalar ahora** o **Cancelar**); al confirmar, cierra el programa, instala y lo vuelve a abrir en menos de un minuto: **guarde sus casos antes**.

Si desactiva la casilla, se borra lo que se hubiera descargado y no se instala nada. La versión .zip no busca versiones nuevas.

## 14. Reportar un problema

En el menú, a la derecha, **Reportar un problema** sirve para avisar un error, una queja o una sugerencia en cualquier momento.

Si en su versión no aparecen el campo **Su correo para responderle** ni el botón **Enviar**, el envío directo todavía no está habilitado: toque **Preparar el correo** y use los botones para mandarlo desde su correo (los del párrafo "Si no se pudo enviar", abajo).

1. En **¿Qué quiere enviar?** elija Problema, Queja o Sugerencia.
2. En **Su mensaje**, escriba qué hizo, qué esperaba y qué pasó, hasta 3.000 caracteres. **No escriba datos reales de clientes.**
3. Si quiere que le respondan, deje **Su correo para responderle** (opcional). El programa lo recuerda en esta computadora para la próxima vez; si lo borra y envía, lo olvida.
4. Toque **Preparar el envío**. Si el texto parece tener un CUIL, un DNI, un correo o un teléfono, el programa le avisa. **Tapar y continuar** los reemplaza por "[dato quitado]"; **Enviar igual** los deja.
5. Revise **Esto es exactamente lo que se envía**: su texto más la fecha y hora, la versión del programa y la pantalla desde la que abrió el reporte, y su correo si lo dejó. Nada de su computadora ni de sus casos.
6. Toque **Enviar**. En unos segundos aparece **"Enviado. Gracias."** No hace falta abrir su correo.

**Si no se pudo enviar** (por ejemplo, sin internet), el programa lo avisa y su mensaje no se pierde: aparecen los botones **Abrir mi correo**, **Abrir en Gmail**, **Abrir en Outlook.com** y **Copiar texto** para mandarlo desde su casilla a la dirección que aparece en pantalla. Si el mensaje es largo, los botones copian el texto y abren el correo para que lo pegue. Los mismos botones aparecen si toca **Prefiero enviarlo desde mi correo**.

**Privacidad:** al tocar Enviar, el mensaje viaja por internet a la casilla del responsable del proyecto, a través de Google (un buzón publicado en esa misma casilla). Google ve la dirección de internet de su conexión, como cuando visita cualquier página. No se envía nada más de su computadora ni de sus casos, y su correo, si lo deja, se usa solo para responderle. Lo lee el responsable del proyecto, con ayuda de un asistente de IA para clasificarlo. No se publica: si lleva a un cambio, se describe con otras palabras y sin datos suyos.

## 15. Si algo no anda

| Qué pasa | Qué hacer |
|---|---|
| "Windows protegió su PC" | **Más información** → **Ejecutar de todas formas** (el programa no tiene firma comercial) |
| "No se pudo iniciar Previsión AR: el programa ya está abierto o el puerto 5064 está en uso." | Ya hay una ventana negra abierta: use esa, o ciérrela y vuelva a abrir el programa |
| El navegador no se abre solo | Escriba `http://127.0.0.1:5064` en el navegador |
| La pantalla se ve sin formato (versión .zip) | Extraiga el .zip completo antes de abrir el programa |
| "Reconectando con el programa…" o "No se pudo reconectar" | Se cerró la ventana negra o se cortó el programa: vuelva a abrir Previsión AR y recargue la página |
| "Mis casos" muestra un error de la base | La base puede ser de una versión más nueva del programa (instale la última) o estar dañada: restaure una copia de seguridad (sección 10) |
| El resultado no coincide con el de ANSES | Revise los criterios no confirmados del informe y avísenos (sección 14) con datos ficticios o tapados |

## 16. Glosario

- **PBU (Prestación Básica Universal):** parte fija del haber. Exige edad (65 hombres, 60 mujeres) y 30 años de servicios con aportes (Ley 24.241, art. 19).
- **PC (Prestación Compensatoria):** reconoce los servicios **anteriores** a julio de 1994.
- **PAP (Prestación Adicional por Permanencia):** reconoce los servicios **posteriores** a julio de 1994.
- **Compensación de edad por servicios:** por cada 2 años de edad que sobran, se compensa 1 año de servicios que falta (Ley 24.241, art. 19).
- **Superposición:** dos trabajos al mismo tiempo. Ese tiempo se cuenta una sola vez.
- **Período sin aportes:** se muestra en el informe pero no se computa.
- **Régimen diferencial o especial:** regímenes con requisitos distintos (construcción, docentes, insalubres, etc.). El programa solo los avisa.
- **Criterio no confirmado (A VALIDAR):** una forma de calcular que la norma no define con precisión y que todavía no confirmó un previsionalista.
