# Previsión AR — Guía de uso

Guía completa para abogados previsionalistas y para quien prueba el programa. Explica cada pantalla, cada botón y cómo leer los resultados. Corresponde a la **versión 0.4.0** (diciembre de 2026).

**Si es la primera vez:** instale el programa (sección 3) y haga el **caso de ejemplo paso a paso** (sección 6). En unos 20 minutos recorre las funciones principales con datos ficticios y números para comparar.

**Índice**

1. [Qué es y qué hace](#1-qué-es-y-qué-hace)
2. [Privacidad y seguridad](#2-privacidad-y-seguridad)
3. [Instalar, actualizar y desinstalar](#3-instalar-actualizar-y-desinstalar)
4. [Abrir y cerrar el programa](#4-abrir-y-cerrar-el-programa)
5. [Primeros 5 minutos: probar con un ejemplo](#5-primeros-5-minutos-probar-con-un-ejemplo)
6. [Caso de ejemplo paso a paso](#6-caso-de-ejemplo-paso-a-paso)
7. [Cargar y calcular un caso](#7-cargar-y-calcular-un-caso)
8. [Importar la historia laboral de ANSES](#8-importar-la-historia-laboral-de-anses)
9. [Cómo leer el informe](#9-cómo-leer-el-informe)
10. [Guardar, abrir y organizar casos](#10-guardar-abrir-y-organizar-casos)
11. [Copia de seguridad, exportar y traer casos](#11-copia-de-seguridad-exportar-y-traer-casos)
12. [Controlar el detalle del beneficio](#12-controlar-el-detalle-del-beneficio)
13. [Leer PDF escaneados (fotos)](#13-leer-pdf-escaneados-fotos)
14. [Asistente de IA: preguntas sobre sus casos](#14-asistente-de-ia-preguntas-sobre-sus-casos)
15. [Configuración y actualizaciones](#15-configuración-y-actualizaciones)
16. [Reportar un problema](#16-reportar-un-problema)
17. [Si algo no anda](#17-si-algo-no-anda)
18. [Glosario](#18-glosario)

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
- **Promedio de las 120 remuneraciones:** abre el PDF del PRPA (o se pegan sus líneas), calcula el promedio y dice si coincide al centavo con el "Haber Rel. Dep." de ANSES. Se puede probar las veces que haga falta, sin costo.
- **Importa la historia laboral** pegando su texto o abriendo el PDF de ANSES, y propone los períodos para que usted los revise.
- **Lee PDF escaneados** (fotos) del PRPA y de la historia laboral, con el lector de texto de Windows (por defecto), con un modelo de IA en su PC o, si usted lo configura, con un proveedor en internet que le pide permiso antes de cada envío (sección 13).
- **Guarda sus casos** en la PC, con papelera, búsqueda y copia de seguridad.
- **Asistente de IA (opcional):** un chat que explica el informe y responde preguntas sobre sus casos guardados, con un modelo de IA que corre en su PC. No calcula ni decide.

**Lo que todavía no hace:** moratorias, cómputo por hijos, PUAM y PEA, cálculo de regímenes especiales, cálculo completo del haber inicial (PBU y actualización de remuneraciones con los índices oficiales), el Excel del cálculo del haber para presentar, reajustes y retroactivos.

Es una **herramienta de apoyo**: no reemplaza su criterio profesional ni la resolución de ANSES. Las reglas están en revisión con previsionalistas. Cada criterio no confirmado figura en el informe.

## 2. Privacidad y seguridad

- El programa corre **solo en su computadora**. Sus casos nunca se envían a ningún servidor.
- Solo se puede abrir **desde la misma PC**: otra computadora de la red no tiene acceso.
- **Internet:** el programa funciona sin internet y lo usa **solo para dos cosas** (más una tercera que usted puede activar, ver abajo). La primera son las **actualizaciones automáticas**, que vienen activadas (se cambian al instalar o en "Configuración"). Con ellas activadas, al abrirse consulta la página de versiones del proyecto en GitHub y, si hay una versión nueva, la descarga y la instala cuando usted cierra el programa. Esa consulta solo dice "Previsión AR, versión X". GitHub ve la dirección de internet de su conexión, como cuando visita cualquier página, pero **no recibe nada de sus casos ni de su computadora**. La versión `.zip` (sin instalar) nunca consulta. La segunda: el programa usa internet **cuando usted toca Enviar en "Reportar un problema"** (sección 16), aunque tenga las actualizaciones desactivadas o use la versión `.zip`: envía exactamente el mensaje que usted ve en pantalla, nada más.
- **Lectura en internet (opción C, desactivada si usted no la configura, detalle en la sección 13):** si en "Configuración" elige un **modelo de visión en internet**, las páginas **escaneadas** que lea se pueden mandar a ese proveedor. Antes de mandar nada, el programa recorta cada foto (solo la tabla, sin el encabezado con el nombre y el CUIL), no ofrece las páginas donde ve un CUIL de persona o un DNI, le muestra exactamente qué imágenes saldrían y espera que toque **Enviar**; las que desmarque se leen en su PC. El texto de los PDF y sus casos nunca se mandan. El proveedor puede guardar las imágenes según sus condiciones: usted es responsable de contar con la autorización de su cliente. Cada envío queda anotado en `casos.db` (fecha, dirección, modelo, documento y una huella de cada imagen, **sin las imágenes**). La clave del proveedor se guarda cifrada con su cuenta de Windows.
- **Dónde quedan los casos guardados:** en la carpeta de datos del programa de su usuario de Windows, en `%LOCALAPPDATA%\PrevisionAR\casos.db`. La ruta exacta se ve en "Mis casos". **No están cifrados**: proteja su cuenta de Windows con contraseña y, si puede, active BitLocker. En la misma carpeta, `reportes.json` guarda el correo que usted deje en "Reportar un problema" para que le respondan (sección 16), si lo deja.
- **Papelera:** un caso borrado se elimina definitivamente la primera vez que abre el programa después de 30 días, o antes si vacía la papelera. Al eliminarse, el programa sobrescribe esos datos dentro del archivo. El disco puede conservar rastros hasta que se reutiliza ese espacio: contra eso protege BitLocker. Las copias de seguridad descargadas antes siguen teniendo el caso.
- **Archivos que usted descarga** (casos exportados, copias de seguridad, PDF del informe) quedan donde los guarde, bajo su resguardo, como cualquier documento del expediente. "Exportar todos" (sección 11) junta en un solo archivo los datos de **todos** sus casos, sin cifrar: guárdelo en un lugar seguro. El programa no se queda con ninguna copia.
- **Asistente de IA:** habla con Ollama, otro programa de su PC, en la dirección `127.0.0.1`: los datos no salen de la computadora. La conversación no se guarda.
- **Documentos importados:** el texto o el PDF que importa no se guarda: se lee, se proponen los períodos y se descarta.
- **Registro de actividad:** el programa anota los pasos que hace (por ejemplo, "lectura del PRPA: 12 páginas") en `%LOCALAPPDATA%\PrevisionAR\registro\`, para encontrar la causa de un error. Los pasos que anota **no llevan** nombres, CUIL, DNI, importes, el texto de los documentos ni lo que escribe en el asistente; un error técnico inesperado podría incluir un fragmento, y por eso se tapa antes de adjuntarlo a un reporte. Se guarda 14 días y se borra solo; se apaga o se borra en "Configuración" (sección 15). Nunca sale de su PC, salvo que usted lo adjunte al reportar un problema (sección 16).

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

- **Con las actualizaciones automáticas activadas** no tiene que hacer nada (ver la sección 15).
- **A mano:** descargue el instalador de la versión nueva y ábralo. Reemplaza el programa y **conserva sus casos**.
- No instale una versión anterior encima de una más nueva: no podría abrir sus casos.

### Desinstalar

1. Antes, descargue una copia de seguridad desde "Mis casos" y cierre el programa con **Cerrar Previsión AR** (arriba a la derecha).
2. Configuración de Windows → Aplicaciones → "Previsión AR" → Desinstalar.
3. Al final pregunta si también borra los casos guardados en esta PC. La respuesta por defecto es **No**: si elige No, al volver a instalar los encuentra como estaban.

## 4. Abrir y cerrar el programa

1. Busque **Previsión AR** en el menú Inicio o use el acceso directo del escritorio. Con el .zip, haga doble clic en **PrevisionAR.Web.exe**.
2. La primera vez, Windows puede volver a mostrar "Windows protegió su PC": **Más información** → **Ejecutar de todas formas**.
3. Se abre el navegador con la pantalla de Previsión AR. El programa trabaja en segundo plano: no hay otra ventana.
4. Si el navegador no se abre solo, escriba en el navegador `http://127.0.0.1:5064`. Si lo vuelve a abrir mientras ya está abierto, solo se abre otra pestaña con el mismo programa.
5. **Para salir, toque "Cerrar Previsión AR"** (arriba a la derecha) y confirme. Si cierra solo el navegador, el programa se cierra solo **a los 10 minutos** sin ninguna pestaña abierta. Lo que no guardó en "Mis casos" se pierde al cerrar.

**El menú de arriba** está en todas las pantallas:

| Opción | Para qué |
|---|---|
| Cómputo y requisitos de la PBU | Cargar un caso, calcularlo e imprimir el informe |
| Control del detalle del beneficio | Recalcular la PC y la PAP de un beneficio ya otorgado |
| Mis casos | Los casos guardados, la papelera, exportar y traer casos, y la copia de seguridad |
| Asistente | Preguntas al asistente de IA sobre todos sus casos guardados |
| Configuración | Versión del programa, actualizaciones automáticas, asistente de IA y lector de PDF escaneados |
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
| Guía — Caso de ejemplo paso a paso | El caso de la sección 6, ya cargado |

## 6. Caso de ejemplo paso a paso

Un caso **ficticio** para hacer en su computadora y comprobar que todo funciona. Recorre la carga a mano, el cálculo, el informe, el guardado y el control del detalle del beneficio. Al lado de cada paso dice qué tiene que ver. Si algo no coincide, avísenos desde **Reportar un problema** (sección 16).

> Si quiere saltear la carga a mano, en **Ejemplos** elija "Guía — Caso de ejemplo paso a paso" y toque **Cargar ejemplo**: queda todo cargado y puede seguir desde el paso 4.

**La persona:** hombre nacido el **10/03/1960**. Pidió la jubilación el **15/04/2026**. Su historia laboral:

| Empleador o actividad | Desde | Hasta | Tipo | Con aportes |
|---|---|---|---|---|
| Comercio Ficticio SA | 01/03/1985 | 30/06/1999 | Relación de dependencia | Con aportes |
| Actividad autónoma (ficticia) | 01/01/1999 | 31/12/2005 | Autónomo | Con aportes |
| Servicios Ficticios SRL | 01/02/2006 | 31/12/2016 | Relación de dependencia | Con aportes |
| Trabajo sin aportes (ficticio) | 01/01/2017 | 31/12/2017 | Relación de dependencia | Sin aportes |

Fíjese que entre enero y junio de 1999 trabajó en relación de dependencia **y** como autónomo a la vez, y que en enero de 2006 no trabajó.

### Parte 1: cómputo y requisitos (10 minutos)

1. **Abra el programa** (sección 4) y entre a **Cómputo y requisitos de la PBU**. Si quedó algo cargado, toque **Nuevo caso**.
2. **Persona:** en **Referencia del caso** escriba `Ejemplo guía`. Cargue la fecha de nacimiento `10/03/1960` y elija **Hombre**. Deje sin marcar la casilla del régimen diferencial.
3. **Historia laboral:** complete el primer renglón (ya está vacío en pantalla) con el primer período de la tabla de arriba. Para cada uno de los otros tres, toque **Agregar período** y complételo, con su tipo y si tiene aportes.
4. **Cálculo:** en **Fecha de cálculo (solicitud)** ponga `15/04/2026` y toque **Calcular**.
5. **Compare el informe** con esto:

   | Parte del informe | Qué tiene que decir |
   |---|---|
   | Requisitos de la PBU | **Cumple.** Edad: 66 años y 1 mes (pide 65). Servicios: 381 meses (pide 360). Sin compensación de edad |
   | Cómputo de servicios | **31a 9m 0d** (31 años y 9 meses) |
   | Hasta junio de 1994 (sirve para la PC) | 9a 4m 0d, todo en relación de dependencia |
   | Desde julio de 1994 (sirve para la PAP) | 22a 5m 0d: 15a 5m solo en dependencia, 6a 6m solo autónomo y 0a 6m simultáneos |
   | Superposiciones | Una: del 01/01/1999 al 30/06/1999, 181 días, **contada una sola vez** |
   | Períodos no computados | "Trabajo sin aportes (ficticio)", porque no tiene aportes |
   | Aviso de régimen diferencial | No aparece (cumple el régimen general y no marcó la casilla) |
   | Criterios no confirmados | La lista de puntos que todavía tiene que confirmar un previsionalista |

   **Por qué da eso:** de marzo de 1985 a diciembre de 2005 trabajó sin cortes (20 años y 10 meses), y los seis meses de 1999 en que tuvo dos actividades se cuentan una sola vez. De febrero de 2006 a diciembre de 2016 suma 10 años y 11 meses. Total: 31 años y 9 meses. El año 2017 no cuenta porque no tiene aportes.
6. **Pruebe un cambio:** borre la fecha de nacimiento y escriba `10/03/1962`, y toque **Calcular**. Ahora tiene 64 años y **no cumple** la edad; como pasó los 50 y no llega al régimen general, aparece el **aviso de posible régimen diferencial**. Vuelva a poner `10/03/1960` y toque **Calcular**.
7. **Informe en PDF:** toque **Imprimir informe o guardar como PDF** y elija "Guardar como PDF". Abra el PDF: tiene solo el informe, sin los campos de carga.
8. **Guardar:** toque **Guardar**. En **Mis casos** aparece "Ejemplo guía". Ábralo desde ahí, toque **Calcular** y compruebe que da lo mismo.
9. **(Opcional) Asistente de IA:** si instaló Ollama (sección 14), toque **Preguntar al asistente sobre este caso** y luego **Explicar este informe**. La respuesta tiene que repetir los números del informe (31 años y 9 meses, la superposición de 1999).

### Parte 2: control del detalle del beneficio (5 minutos)

Suponga que ANSES otorgó el beneficio y el "detalle del beneficio" dice lo que sigue. Los importes son inventados para el ejemplo.

1. En el menú, entre a **Control del detalle del beneficio**.
2. Cargue (los importes van **sin puntos de miles**; si su navegador lo pide, use coma para los centavos):
   - **Fecha de solicitud:** `15/04/2026`.
   - **Tiempo tomado**, renglón **Hasta el 30/06/1994 (PC)**: Rel. dependencia **9 años y 4 meses**; Autónomos y Simultáneos vacíos.
   - Renglón **Desde el 01/07/1994 (PAP)**: Rel. dependencia **15 años y 5 meses**, Autónomos **6 años y 6 meses**, Simultáneos **0 años y 6 meses**. Son los mismos tiempos que dio el cómputo de la parte 1.
   - **Haber Rel. Dep. (promedio):** `1000000`. **Haber Autónomos (promedio):** `300000`.
   - **PC liquidada:** `135000`. **PAP liquidada:** `265000`. Deje vacío el **Haber mínimo a la solicitud**.
3. Toque **Controlar** y compare:

   | | Calculada por el programa | Liquidada | Diferencia |
   |---|---|---|---|
   | PC | $ 135.000,00 (1,5 % × 9 años × $ 1.000.000) | $ 135.000,00 | Sin diferencia |
   | PAP | $ 265.226,76 (1,5 % × 22 años × el promedio ponderado de dependencia y autónomos) | $ 265.000,00 | **$ 226,76 a favor del beneficiario** |

   Los 9 años y 4 meses cuentan como 9 años porque una fracción de 4 meses no llega a "más de 6 meses". Los 22 años y 5 meses cuentan como 22 por lo mismo. En **Cómo se calculó** está cada paso con su norma, y avisa que el tope de la PC no se controló porque falta el haber mínimo.
4. **Promedio de las 120 remuneraciones:** para probarlo hace falta un PRPA real (o sus 120 líneas). Siga los pasos de la sección 12 con un PRPA suyo: el programa nunca lo guarda ni lo sube.
5. **Haber al pago y movilidad** (al final de la página, versión de prueba): calcula el haber que se cobra el primer mes (haber mínimo, zona austral y haber máximo) y lo lleva mes a mes con los aumentos de ANSES. Para probarlo con un caso ficticio:
   - Cambie la **Fecha de solicitud** a `20/01/2026` y, en **Primer mes**, toque **Usar** al lado de "Mes de la solicitud".
   - Toque **Usar** en la PBU, el haber mínimo y el haber máximo de 01/2026.
   - **PC del primer mes:** `787500`. **PAP del primer mes:** `1575000`.
   - Marque **Sí** en la zona austral (si no marca nada, el programa lo pide: no lo supone).
   - **Calcular hasta el mes:** noviembre 2026. Toque **Calcular el haber**.
   - Como la PBU, la PC y la PAP juntas pasan el haber máximo, cada mes queda en el máximo × 1,40 de la zona austral: 01/2026 da **$ 3.290.635,18 (tope)** y 11/2026 **4.184.272,15 (tope)**. Las marcas "A validar" son criterios que todavía confirma un previsionalista.
6. **Reajuste con los índices que elija** (debajo del haber, versión de prueba): actualiza las mismas 120 remuneraciones del promedio con la cadena de índices que usted arme (RIPTE, ISBIC o movilidad de ANSES) y compara el promedio con el de ANSES. El programa no recomienda índices; con el botón **Empezar el reajuste** carga la cadena del informe de referencia (ADR 0025 y 0027). Para probarlo:
   - Primero lea el PRPA (o pegue los 120 meses) y toque **Calcular el promedio** en la sección del promedio.
   - **Mes de adquisición:** toque **Usar** al lado de "Mes de la solicitud" o elija otro.
   - **Cadena:** en el tramo 1 elija una serie y el mes hasta el que se usa; con **Agregar un tramo** sume las siguientes (por ejemplo: ISBIC hasta 02/2009, movilidad de ANSES hasta 12/2019 y RIPTE hasta la adquisición). El último tramo termina solo en el mes de adquisición.
   - Elija el **corte de decimales** y si se aplica el **tope**, y toque **Calcular el reajuste**.
   - Verá el promedio con la cadena elegida, el de ANSES y la diferencia, y el cuadro de los 120 meses con el coeficiente y los tramos de cada uno. Si la movilidad pasa por 03/2020 (aumento con suma fija), esos meses quedan "Sin coeficiente" y el promedio no se calcula: está consultado con el previsionalista.
   - **Casos mixtos (ficha R022):** si en el promedio cargó aportes autónomos, el reajuste rehace el recorte de los meses con remuneración y renta a la vez, con la remuneración **reajustada** y el tope que eligió (sin tope, no recorta). La renta de autónomo queda como la actualizó ANSES. Aparece una tabla con el **promedio de autónomos** reajustado y el de la sección del promedio: puede **bajar**, porque con una remuneración más alta el recorte crece. Ese promedio es el que usan la PC y la PAP reclamadas. La casilla **Rehacer el recorte proporcional con la remuneración reajustada** viene marcada; si la desmarca, cada mes solo lleva el tope y se usa el promedio de autónomos de la sección del promedio. Es un criterio a validar con el previsionalista (pregunta REA-59).
7. **Haber reclamado y diferencias** (aparece debajo del reajuste, versión de prueba): compara mes a mes el haber que debió cobrar (con el promedio reajustado) con el que cobró (el cuadro del paso 5) y suma el capital; también puede sumar el aguinaldo, aplicar la prescripción y restar pagos a cuenta (abajo). Los intereses van en el paso 8. Necesita el control del paso 4, el cuadro mes a mes del paso 5 y el reajuste del paso 6. Para probarlo:
   - **Haber máximo en el haber reclamado:** elija aplicarlo, no aplicarlo o aplicarlo solo si la quita no supera el 15 %, o el primer mes no y desde el segundo con el 15 % (como el informe de referencia; criterio judicial: el programa no lo recomienda, y es el que carga **Empezar el reajuste**).
   - **Primer mes proporcional:** Sí o No. La nota dice cuántos días pagaría (mes de 30 días, a validar).
   - **Obra social sobre la diferencia:** escriba el porcentaje (por ejemplo, `6`) o déjelo vacío.
   - Toque **Calcular las diferencias**. Con "No aplicarlo", proporcional Sí y obra social 6, el renglón 01/2026 muestra lo que hay **a pagar** por los días desde la solicitud (con solicitud el 20/01, **11/30**), la **obra social** y el **neto**. Con "solo si la quita no supera el 15 %", los meses en que el tope quita menos del 15 % dan 0.
   - **Aguinaldo (ficha R017, opcional):** marque **Calcular el aguinaldo del percibido, del reclamado y de la diferencia** para calcular el de junio y diciembre del haber percibido y del reclamado, y sumar la diferencia (con la obra social) al capital. Elija la **base** (el haber del mes de pago, junio o diciembre, como el informe de referencia, o el mayor haber del semestre) y cómo se cuenta el **semestre del alta** (meses de 30 días o días corridos). La tabla **Aguinaldo por semestre** muestra la fracción ("161/180" o "completo"). Viene apagado: al leer un PRPA no se prende solo. Con el caso del ejemplo da 0, porque en junio se aplica el tope y no hay diferencia.
   - **Prescripción (ficha R018, opcional):** marque **Aplicar la prescripción de dos años antes del reclamo** y escriba la **fecha del reclamo administrativo**. Los meses anteriores a dos años antes del reclamo salen como **(prescripto)** y no suman (el aviso dice cuánto queda afuera); el mes del límite va completo o proporcional, según elija. La prescripción la tiene que oponer ANSES: aplíquela solo si corresponde en su caso. Para probarla con el ejemplo: reclamo 15/03/2028, y enero y febrero de 2026 quedan prescriptos.
   - **Pagos a cuenta (ficha R019, opcional):** toque **Agregar un pago a cuenta** y escriba el mes (`MM/AAAA`), el importe y el concepto (por ejemplo, un reajuste administrativo). Elija si se restan **desde el mes del pago, con intereses**, o **al cierre, sin intereses**. Los bonos por decreto no son pagos a cuenta. La tabla **Capital del retroactivo** muestra diferencias + aguinaldo − pagos.
8. **Intereses del retroactivo** (dentro del informe de diferencias, debajo de la tabla): elija la **tasa** (hoy, la tasa pasiva promedio del BCRA del Comunicado 14290; qué tasa corresponde lo fija la sentencia) y la **fecha de cierre** de la liquidación (o toque **Usar** para el último día que trae el programa), y toque **Calcular los intereses**. Cada mes gana intereses desde el mes siguiente al devengado hasta el cierre; los meses que vencen después del cierre quedan en 0. Con cierre 31/10/2026, el renglón 01/2026 lleva la tasa del **14,9614 %** (valores oficiales del 31/01 y el 31/10/2026) sobre su neto. Si quiere el capital solo hasta el cierre, ponga ese mes como "Calcular hasta el mes" en el paso 5.
9. **Resumen del caso e informe impreso:** arriba de los informes aparece el **Resumen del caso**: los parámetros que eligió y una frase por resultado, cada una con el anexo de donde sale el número ("Anexo IV – Reajuste…"). Solo numera los informes que calculó. Puede escribir una carátula o referencia para el papel (no se guarda). Toque **Imprimir informe o guardar como PDF**: la primera hoja trae el resumen, la tabla "lo que dice el PRPA y lo que calcula el programa" (si abrió un PRPA) y los resultados; cada anexo empieza en hoja nueva. Para que no salgan la fecha y la dirección del programa arriba y abajo de cada hoja, desmarque "Encabezados y pies de página" en la ventana de impresión. En Excel, los importes salen con separador de miles. Si recalcula el reajuste, las diferencias se borran pero lo que eligió (haber máximo, proporcional, obra social, tasa y cierre) queda marcado: toque de nuevo **Calcular las diferencias**.
10. **Exportar el cálculo a Excel o a CSV:** el botón **Exportar el cálculo a Excel** (al lado de "Imprimir") descarga `calculo-AAAA-MM-DD.xlsx` con una hoja "Resumen" (los mismos parámetros y frases de la hoja de resumen) y una hoja por cada cuadro calculado: control de PC y PAP, las 120 remuneraciones con su coeficiente, haber y movilidad, reajuste, diferencias e intereses. Los importes van con **todos los decimales** que usó el programa, como números que Excel puede sumar (en Excel, con separador de miles); los coeficientes y la quita del tope, con 10 decimales. El programa no guarda el archivo: queda donde lo descargue. **Exportar el cálculo a CSV** descarga `calculo-AAAA-MM-DD.csv` con las mismas hojas, una debajo de la otra (punto y coma y coma decimal, para Excel en español). La historia laboral del caso se exporta desde **Mis casos** (planilla de casos y períodos).

### Parte 3: leer un PDF (opcional)

- **Historia laboral:** en **Importar desde la historia laboral de Mi ANSES**, abra el PDF de un cliente (o uno suyo). Revise la tabla de períodos propuestos y toque **Descartar** si solo estaba probando (sección 8).
- **PDF escaneado:** si tiene un PRPA escaneado (una foto), ábralo en **Control del detalle del beneficio** → **Abrir el PDF del PRPA**. Verá "Leyendo la página escaneada…" y después los meses leídos. Compare algunos meses con el PDF (sección 13).

## 7. Cargar y calcular un caso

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
- Para no cargar todo a mano, use **Importar desde la historia laboral de Mi ANSES** (sección 8).

### Cálculo

- **Fecha de cálculo (solicitud):** normalmente, la fecha de la solicitud. Los períodos sin fecha de fin se cuentan hasta este día y la edad se mide a este día.
- Toque **Calcular**. Abajo aparece el informe. Si falta un dato o hay una fecha imposible, el programa lo dice antes de calcular.
- **Imprimir informe o guardar como PDF:** abre la ventana de impresión. Elija su impresora o "Guardar como PDF". En el papel sale solo el informe, sin los campos de carga.
- Si cambia un dato después de calcular, vuelva a tocar **Calcular**: el informe muestra siempre los datos con que se calculó.

## 8. Importar la historia laboral de ANSES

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

## 9. Cómo leer el informe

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

## 10. Guardar, abrir y organizar casos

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

## 11. Copia de seguridad, exportar y traer casos

Al pie de **Mis casos**, sección **Copia de seguridad**:

- **Descargar copia de seguridad:** baja `PrevisionAR-respaldo-AAAA-MM-DD.db` con **todos** sus casos, también los de la papelera. Guárdelo **fuera de esta PC** (pendrive, disco externo) y hágalo seguido: si la PC se rompe, es la única forma de recuperarlos. La copia no está cifrada.
- **Restaurar una copia:** elija un archivo `.db`. El programa lo revisa y le dice cuántos casos tiene antes de reemplazar nada. Confirme con **Sí, restaurar la copia**. La base que tenía no se borra: queda en la misma carpeta como `casos-antes-de-restaurar-AAAA-MM-DD-HHmm.db`, por si quiere volver atrás.

### Llevarse todos los casos a otro programa

Sus casos son suyos: puede sacarlos cuando quiera, en formatos que abre cualquier programa. En **Mis casos**, sección **Exportar todos los casos** (no se exportan los de la papelera):

- **Exportar todos a Excel:** baja `casos-AAAA-MM-DD.xlsx` con tres hojas:
  - **Casos:** una fila por caso, con sus datos y el resultado calculado **al exportar** (servicios en años, meses y días, antes y después de julio de 1994, superposiciones, edad, si cumple los requisitos de la PBU, aviso de régimen diferencial y reglas aplicadas). Son orientativos, como el informe. Si un caso no se pudo calcular (por ejemplo, porque está incompleto), sale igual, con el motivo en la columna **Observación**.
  - **Períodos:** una fila por período de la historia laboral, con los datos de la persona repetidos en cada fila. Tiene las mismas columnas que la plantilla para traer casos (abajo).
  - **Acerca de:** con qué versión y qué día se exportó.
- **Exportar todos a CSV:** lo mismo en dos archivos de texto (`casos.csv` y `periodos.csv`) dentro de un `.zip`, para programas que no leen Excel. Si un texto empieza con `=`, `+`, `-` o `@`, sale con un apóstrofo adelante (`'=...`) para que Excel no lo tome como fórmula; al traerlo de vuelta, el programa lo quita.
- **Exportar todos en formato Previsión AR:** baja `casos-previsionar-AAAA-MM-DD.zip` con un archivo `.previsionar.json` por caso. Es la forma más fiel de pasar **todos** los casos a otra PC con Previsión AR.

Los nombres de los archivos no llevan datos de sus clientes, pero el contenido sí: guárdelos en un lugar seguro.

### Traer casos de otra PC, de una planilla o de otro programa

En **Mis casos**, sección **Traer casos**, elija uno o varios archivos:

- archivos de caso `.previsionar.json`, o el `.zip` de "Exportar todos en formato Previsión AR";
- una **planilla CSV** con las columnas de la plantilla. Toque **Descargar plantilla (CSV)**, ábrala en Excel y cargue **una fila por período**: `N.º de caso`, `Referencia`, `Fecha de nacimiento`, `Sexo` (Hombre o Mujer), `Fecha de cálculo`, `Régimen diferencial` (Sí o No; vacío es No), `Empleador`, `Desde`, `Hasta` (vacío si sigue trabajando), `Tipo` (Relación de dependencia o Autónomo) y `Con aportes` (Sí o No). Las filas con el mismo número forman un caso, y los datos de la persona tienen que coincidir en todas. Fechas como `dd/mm/aaaa`. Guarde con **Archivo → Guardar como → CSV**. La hoja **Períodos** de una exportación a Excel sirve tal cual: guárdela como CSV.

Antes de agregar nada, el programa muestra cada caso con su estado:

- **Se agrega como caso nuevo:** viene marcado.
- **Ya está en "Mis casos" con los mismos datos** o **está repetido en lo que eligió:** no viene marcado; márquelo si igual lo quiere agregar.
- **No se puede abrir:** con el motivo (por ejemplo, una fecha de nacimiento que no es una fecha). Corrija la planilla y vuelva a elegirla.
- Si un período de la planilla tiene un dato que no se entiende (una fecha imposible como 31/02/1990, un tipo desconocido), **no se reemplaza por otro**: ese período queda afuera, el caso aparece **sin marcar** y con el aviso de qué fila revisar. Usted decide si lo agrega así y lo completa a mano, o corrige la planilla.

Toque **Agregar N casos a Mis casos**. Cada uno entra como caso **nuevo**: ningún caso guardado se modifica. Lo que traiga nunca trae resultados: el programa vuelve a calcular cuando abre el caso.

**Desde Jáuregui, BlueCorp u otro programa:** por ahora no hay una importación directa, porque esos programas no publican cómo exportan sus datos. Si su programa exporta a Excel, acomode las columnas a las de la plantilla. Si usa alguno de ellos y puede compartir un archivo exportado **con un caso inventado**, escríbanos desde "Reportar un problema": con eso se puede sumar la importación directa.

## 12. Controlar el detalle del beneficio

Sirve para revisar la PC y la PAP de un beneficio ya otorgado, con los datos del "detalle del beneficio" de ANSES.

**Cómo está armada la pantalla.** Arriba hay un **índice fijo** que se ve siempre, aunque baje: con un clic lleva a cada
parte (Abrir el PRPA, Resultado, Datos, Resumen, PC y PAP, Promedio, Haber al pago, Reajuste). Los pasos van en orden:
**1. Abrir el PRPA**, **2. Resultado** (la tabla que compara el PRPA con el programa) y **3. Datos del PRPA**. Una vez
controlado, los datos se pliegan para que no estorben: toque **Ver y corregir los datos** para abrirlos (si algo no se
pudo leer, quedan abiertos). En el promedio, las 120 remuneraciones mes por mes quedan cerradas: toque **Ver las 120
remuneraciones**. Al imprimir salen siempre completas.

**La forma más rápida: abra el PRPA y listo.** En **1. Abrir el PRPA**, toque
**Abrir el PDF del PRPA** y elíjalo (con texto o escaneado). El programa lee las 120 remuneraciones y, además, la fecha
de solicitud (la fecha inicial de pago), el tiempo tomado, el Haber Rel. Dep. y el de autónomos, la liquidación mensual
(PBU, PC, PAP y zona austral) y el tope que aplicó ANSES. Con eso **calcula solo**, en unos segundos, lo que liquidó
ANSES: el promedio, el control de la PC y la PAP y el haber al pago mes a mes.

La tabla **Lo que dice el PRPA y lo que calcula el programa** pone lado a lado cada valor del PRPA (sumatoria, Haber
Rel. Dep., PBU, PC, PAP, zona austral, descuento por el haber máximo y haber antes de obra social), lo que calcula el
programa con la fórmula escrita (por ejemplo, "1,5 % × 30 años × $ 3.456.789,12") y si **coincide** al centavo. Si
alguno no coincide, revise ese dato contra el PDF. El total impreso del PRPA figura como informativo: ya tiene restada la
obra social, que el programa no calcula.

**Después, el reajuste.** Más abajo, en **Reajuste con los índices que elija**, toque **Empezar el reajuste**: carga los
criterios del informe de referencia y calcula el reajuste, las diferencias y los intereses, con la hoja de resumen y
sus anexos, y deja listos **Exportar el cálculo a Excel** y **Exportar el cálculo a CSV** (una hoja por cuadro). Si
prefiere armar la cadena a mano, use **Agregar un tramo**. Los **criterios precargados** son los del informe de referencia (ISBIC de
personal no calificado hasta 02/2009, movilidad de ANSES hasta 12/2019 y RIPTE hasta la solicitud, sin tope; primer mes
proporcional y sin el haber máximo, y desde el segundo el criterio del 15 %; obra social 6 %; tasa pasiva del BCRA hasta
el último día cargado). El aguinaldo, la prescripción y los pagos a cuenta quedan apagados. Un aviso lo dice en pantalla: son criterios del abogado, cámbielos si su caso usa otros.
Cada dato leído tiene su aviso: **revíselos contra el PDF**; si corrige algo, toque el botón de calcular de esa parte.
Si en **Configuración** eligió un modelo de visión que no se puede usar (por ejemplo, Ollama cerrado), el programa lee
con el lector de Windows y se lo dice. Los pasos que siguen son para cargar o corregir a mano.

1. En el menú, toque **Control del detalle del beneficio**.
2. Copie del detalle:
   - **Solicitud:** la fecha de solicitud.
   - **Tiempo tomado:** años y meses antes y después de julio de 1994, en relación de dependencia, autónomos y simultáneos, como figura en el detalle. Los vacíos valen cero.
   - **Importes del detalle:** "Haber Rel. Dep." y "Haber Autónomos" (los promedios) y, si los tiene, las sumatorias de dependencia y de autónomos (el promedio de dependencia se usa tal como lo imprime el detalle; el de autónomos, si carga su sumatoria, se calcula como sumatoria ÷ meses de autónomo y simultáneos **redondeado** al centavo, como hizo ANSES en los casos vistos: el detalle lo imprime truncado y eso puede dar un centavo de diferencia en la PAP), la PC y la PAP liquidadas y, si lo tiene, el haber mínimo vigente a la solicitud. Sin el haber mínimo no se controla el tope de la PC.
     - **Valores oficiales:** debajo del haber mínimo, el programa muestra el que fijó ANSES para el mes de la solicitud, con su resolución (por ejemplo, "Haber mínimo de 11/2026: $ 444.158,46 (Res. ANSES 304/2026)"). Toque **Usar** para cargarlo: nunca se carga solo. Si después cambia la fecha a otro mes, un aviso se lo recuerda, también en el informe impreso. El informe dice de qué resolución salió, o "cargado por el abogado" si lo escribió usted. Para solicitudes anteriores al 01/03/2009 no se muestra (no hay tope que controlar). Debajo de la fecha de solicitud figura hasta qué mes trae valores el programa; para un mes posterior, cargue el valor de la resolución a mano o actualice el programa.
3. Toque **Controlar** (al final de los datos). Aparece:
   - una tabla con lo que calcula el programa, lo liquidado y la **diferencia**, a favor o en contra del beneficiario;
   - **Cómo se calculó**, paso a paso con las normas;
   - **Normas y criterios todavía no confirmados**.
4. Las solicitudes anteriores al 01/07/2007 quedan fuera de alcance, porque la PAP era del 0,85 %. El programa lo avisa y no calcula.
5. Mientras el programa esté abierto, lo cargado en esta pantalla **se mantiene aunque vaya a otra pestaña** (Mis casos, Configuración...) y vuelva. Se borra al cerrar el programa o al recargar la página (F5). No se guarda con el caso: para conservarlo, toque **Imprimir informe o guardar como PDF** o exporte el cálculo.

### Probar el promedio con las 120 remuneraciones

Sirve para saber, antes de reajustar, si el promedio de remuneraciones da igual que el de ANSES. Se puede probar las veces que haga falta: todo corre en su PC.

1. En la misma pantalla, cargue el **"Haber Rel. Dep."** del detalle: es el promedio de ANSES contra el que se compara.
2. En **1. Abrir el PRPA**, toque **Abrir el PDF del PRPA** y elija el PDF (con texto o escaneado: las fotos se leen con el lector elegido en **Configuración**, sección 13). El programa completa los meses, el Haber Rel. Dep. y la sumatoria si los encuentra, calcula el promedio y le avisa los renglones que no pudo leer y los meses que faltan. Además **controla cada mes con el índice oficial**: le dice cuántos cierran, cuáles completó con el índice porque el lector no leyó un importe, cuáles no cierran (con el valor que da el índice al lado) y si la suma de los meses da la "Sumatoria de Remuneraciones" del PRPA, con el tope que aplicó ANSES. Lo que el programa arregló al leer (una fecha con coma, una letra O en lugar de un cero) también se avisa, mes por mes. **Revise siempre lo leído contra el PDF** y corrija en el cuadro lo marcado; después toque **Calcular el promedio**. El PDF no se guarda.

   Si prefiere, pegue los 120 meses del "Detalle de remuneraciones" del PRPA, uno por línea y **tal como vienen** (por ejemplo: `2016 01.01.2016 31.01.2016 1 PESOS 100000,000000 1250000,5000`). El programa usa el importe actualizado de ANSES y muestra el coeficiente deducido (actualizado ÷ original). También acepta mes/año, remuneración y coeficiente, por ejemplo `03/2020 125.000,50 1,234567`, copiados de una planilla. **No incluya el aguinaldo.**

   **Para BlueCorp:** debajo del cuadro, **Exportar estas remuneraciones a la plantilla de BlueCorp** descarga `remuneraciones-del-prpa-para-bluecorp.xlsx` con el formato de la plantilla de importación de ese programa: un renglón por remuneración, con el período (`mm/aaaa`) y el **importe original** (no el actualizado). Si un mes tiene varios empleadores, el mes se repite; si el PRPA lista más de 120 meses, van los 120 más recientes. Ábrala con la opción de importar de BlueCorp. **Descargar la plantilla vacía** baja la misma planilla sin renglones, para completarla a mano. Si el cuadro tiene un renglón que no se entiende, no se exporta: corríjalo antes.

   **Más de 120 meses:** algunos PRPA listan un mes de más al principio. El programa usa los 120 más recientes (los diez años anteriores al cese) y le dice cuáles quedaron afuera.

   **Varios empleadores en el mismo mes (pluriempleo):** pegue todos los renglones. El programa suma las remuneraciones de cada mes, aplica el tope a la suma (Decreto 679/95, art. 24, ap. 3) y cuenta 120 meses distintos, no 120 renglones. Lo anterior a 02/1994 no tiene tope.

   **Aportes autónomos (casos mixtos, ficha R022):** si el PRPA trae el "Detalle de aportes autónomos", el programa lo copia a su cuadro (o péguelo usted, un período por línea, por ejemplo `03-2001 08-2004 B 42 12345,67`: desde, hasta, categoría, meses e importe actualizado). En los meses que tienen remuneración y renta a la vez, si las dos juntas pasan el tope, el excedente se descuenta de las dos **en proporción**, como hace ANSES (Decreto 679/95, art. 24, ap. 5 c). El programa calcula también la sumatoria y el promedio de autónomos y los compara con los del detalle; en el mes por mes esos meses dicen "(recorte por autónomo)".
3. Si lo tiene, cargue el **tope**: la base imponible máxima. El programa le muestra la del mes de la solicitud y, si carga la **fecha de cese** (solo sirve para esto), la del mes del cese; también puede elegir **otro mes**. Toque **Usar** en la que corresponda: el programa no elige, porque qué mes usa ANSES es una pregunta abierta a los previsionalistas (R009-2). El informe del promedio muestra el tope con su resolución, o "cargado por el abogado" si lo escribió usted. Si quiere, cargue también la **sumatoria de remuneraciones** de relación de dependencia que figura en el detalle del beneficio: si el promedio no coincide, el programa le dice si la diferencia ya está en la suma (algún mes mal cargado).
4. Toque **Calcular el promedio**. Aparece:
   - el promedio calculado y si **coincide al centavo con ANSES** (en verde) o la diferencia (en amarillo);
   - **Cómo se calculó**, con las normas;
   - **Mes por mes**: la remuneración, el coeficiente, la actualizada y si se le aplicó el tope. Sirve para encontrar el dato mal cargado.
5. Si una línea no se entiende, o hay menos de 120 meses distintos (un mes con dos empleadores cuenta una vez), el programa lo dice y no calcula. Un número como `1.125` o `125,000` puede ser miles o decimales: el programa no adivina y pide escribirlo como `1.125,00` o `1,125`. Si cambia un dato, vuelva a tocar **Calcular el promedio**.
6. Si no tiene el promedio de ANSES, puede tocar **Usar este promedio como "Haber Rel. Dep."** y después **Controlar** para ver la PC y la PAP.
7. **Imprimir informe o guardar como PDF** incluye el detalle mes por mes.

## 13. Leer PDF escaneados (fotos)

Muchos PRPA e historias laborales llegan escaneados: el PDF es una foto y no tiene texto para copiar. El programa los lee con un **lector** y pone el texto en el mismo cuadro donde se pega, a la vista y corregible. **El lector solo copia el texto**: después el programa lo interpreta igual que si lo hubiera pegado usted, y nada se carga sin que lo acepte.

**Dónde se usa:**

- **Cómputo y requisitos de la PBU** → **Importar desde la historia laboral de Mi ANSES** → abrir el PDF.
- **Control del detalle del beneficio** → **Abrir el PDF del PRPA**.

Mientras lee aparece "Leyendo la página escaneada N de M…" y el botón **Cancelar la lectura**. Al terminar le dice cuántas páginas leyó, con qué lector y cuáles no pudo leer.

**Los tres lectores** (se elige en **Configuración** → **Lectura de PDF escaneados**):

| Lector | Dónde lee | Ventajas | Límites |
|---|---|---|---|
| **A. Lector de texto de Windows** (viene elegido) | En su PC, sin internet | Rápido, no hay que instalar nada | Necesita el idioma español de Windows. Con un PRPA real escaneado, el programa recuperó los 120 meses exactos en unos 2 segundos, con el control del índice |
| **B. Modelo de visión en esta PC** | En su PC, sin internet (con Ollama) | Puede leer mejor fotos difíciles | Lento (minutos por página sin placa de video), necesita una PC potente y descargar un modelo de visión. Todavía no se midió con un PRPA real |
| **C. Modelo de visión en internet** | En los servidores de un proveedor que usted contrate | Suele leer mejor y más rápido | Las fotos **salen de su PC**, solo con su permiso en cada lectura. Necesita una cuenta y una clave del proveedor |

**Cómo configurar B:** instale Ollama (sección 14) y un modelo de **visión** (uno que lea imágenes). En Configuración elija la opción B, escriba el nombre del modelo y toque **Probar el lector**. Un modelo solo de texto (por ejemplo `llama3.2:3b`) no sirve: el programa lo detecta y avisa "no lee imágenes". Un modelo de visión probado es `gemma3:4b` (en una ventana de comandos: `ollama pull gemma3:4b`).

**Cómo configurar C:**

1. Elija **Modelo de visión en internet**.
2. Escriba la **dirección** del proveedor (tiene que empezar con `https://`), el **modelo** y la **clave** que le dio. La clave se guarda **cifrada con su cuenta de Windows**: otra cuenta u otra PC no la pueden usar, y no se vuelve a mostrar.
3. Marque el **aviso**: las imágenes van a esa dirección, el proveedor puede guardarlas según sus condiciones y usted es responsable de contar con la autorización de su cliente. Si cambia la dirección, tiene que volver a marcarlo y a escribir la clave.
4. Toque **Probar el lector**: solo consulta la lista de modelos del proveedor, **no manda ninguna imagen**. Después toque **Guardar**.

**Qué pasa al leer con C:**

1. Antes de mandar nada, el programa lee cada foto en su PC con el lector A y **recorta** solo la tabla (sin el encabezado con el nombre, el CUIL y el número de beneficio).
2. Si dentro de la tabla ve un CUIL de persona o un DNI, esa página **no se ofrece** (aunque sea el CUIT de un empleador que es persona física): se lee en su PC.
3. Aparece el cuadro **"¿Enviar estas imágenes a internet?"** con cada imagen recortada tal como saldría, una casilla por página y la lista de las que no se mandan, con el motivo. **Mire cada imagen**: el programa no puede detectar un nombre escrito dentro de la tabla.
4. Elija:
   - **Enviar N imágenes:** manda solo las marcadas; el resto se lee en su PC.
   - **Leer todo en esta PC** (si desmarca todas): no sale nada.
   - **Cancelar** (el botón por defecto): no sale nada y no se carga nada.
5. Cada envío queda anotado en sus casos (fecha, dirección, modelo, documento y una huella de cada imagen, **sin las imágenes**). Si no se puede anotar, no se manda nada.

Si la clave guardada no se puede usar (por ejemplo, en otra cuenta de Windows), el programa lo avisa en Configuración y al leer: no cambia de lector por su cuenta.

## 14. Asistente de IA: preguntas sobre sus casos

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

## 15. Configuración y actualizaciones

**Configuración** muestra:

- la **versión del programa**, que conviene mencionar al reportar un problema;
- la casilla **Actualizaciones automáticas** y cuándo se comprobó por última vez si había versiones nuevas;
- la sección **Asistente de IA**: a qué programa de IA de esta PC se conecta (Ollama), con qué modelo, y el botón **Probar conexión**. Con una dirección local (la que viene) los datos no salen de la PC; una dirección externa figura como "todavía no habilitada" y no se le envía nada.
- la sección **Lectura de PDF escaneados**: con qué lector se leen las fotos del PRPA o de la historia laboral (A, el lector de texto de Windows, viene elegido). Cómo elegir y configurar cada opción: sección 13.
- la sección **Registro de actividad**: la casilla para anotar o no los pasos del programa (viene marcada), la casilla **Detallado** (solo si se lo piden para investigar un error), la carpeta, los archivos de cada día y el botón **Borrar los registros**.

**Cómo funcionan las actualizaciones automáticas:**

1. Al abrir el programa, unos segundos después, consulta si hay una versión nueva. Si lo deja abierto, vuelve a consultar cuando abre otra pestaña (por ejemplo, con un nuevo doble clic en el ícono), si pasaron 10 minutos, y cada 6 horas.
2. Si la hay, la descarga y comprueba su huella. Arriba de todas las pantallas aparece **"Hay una versión nueva… Se instalará cuando cierre el programa"**.
3. Al cerrar el programa (con **Cerrar Previsión AR**, o solo a los 10 minutos de cerrar el navegador), se instala sola. Si en ese momento lo vuelve a abrir, no pasa nada malo: al terminar la instalación se abre solo, ya en la versión nueva. La próxima vez que lo abra ya está actualizado, con sus casos intactos.
4. Desde el aviso: **Qué cambió** abre la página de esa versión. **Instalar ahora** pide confirmación (**Instalar ahora** o **Cancelar**); al confirmar, cierra el programa, instala y lo vuelve a abrir en menos de un minuto: **guarde sus casos antes**.

Si desactiva la casilla, se borra lo que se hubiera descargado y no se instala nada. La versión .zip no busca versiones nuevas.

## 16. Reportar un problema

En el menú, a la derecha, **Reportar un problema** sirve para avisar un error, una queja o una sugerencia en cualquier momento.

Si en su versión no aparecen el campo **Su correo para responderle** ni el botón **Enviar**, el envío directo todavía no está habilitado: toque **Preparar el correo** y use los botones para mandarlo desde su correo (los del párrafo "Si no se pudo enviar", abajo).

1. En **¿Qué quiere enviar?** elija Problema, Queja o Sugerencia.
2. En **Su mensaje**, escriba qué hizo, qué esperaba y qué pasó, hasta 3.000 caracteres. **No escriba datos reales de clientes.**
3. Si quiere que le respondan, deje **Su correo para responderle** (opcional). El programa lo recuerda en esta computadora para la próxima vez; si lo borra y envía, lo olvida.
4. Si quiere, marque **Adjuntar el registro de actividad de los últimos días** (viene sin marcar): ayuda mucho a encontrar el error. Se adjuntan los 4 archivos más recientes, con los CUIL, DNI, correos, teléfonos, números largos y su usuario de Windows tapados.
5. Toque **Preparar el envío**. Si el texto parece tener un CUIL, un DNI, un correo o un teléfono, el programa le avisa. **Tapar y continuar** los reemplaza por "[dato quitado]"; **Enviar igual** los deja.
6. Revise **Esto es exactamente lo que se envía**: su texto más la fecha y hora, la versión del programa y la pantalla desde la que abrió el reporte, y su correo si lo dejó. Si marcó la casilla, debajo aparecen los adjuntos: toque cada uno para ver su contenido completo. Nada más de su computadora ni de sus casos.
7. Toque **Enviar**. En unos segundos aparece **"Enviado. Gracias."** No hace falta abrir su correo.

**Si no se pudo enviar** (por ejemplo, sin internet), el programa lo avisa y su mensaje no se pierde: aparecen los botones **Abrir mi correo**, **Abrir en Gmail**, **Abrir en Outlook.com** y **Copiar texto** para mandarlo desde su casilla a la dirección que aparece en pantalla. Si el mensaje es largo, los botones copian el texto y abren el correo para que lo pegue. Los mismos botones aparecen si toca **Prefiero enviarlo desde mi correo**. Desde su correo el registro de actividad no se adjunta solo: si quiere mandarlo, adjunte a mano los archivos más recientes de la carpeta que muestra la pantalla.

**Privacidad:** al tocar Enviar, el mensaje viaja por internet a la casilla del responsable del proyecto, a través de Google (un buzón publicado en esa misma casilla). Google ve la dirección de internet de su conexión, como cuando visita cualquier página. No se envía nada más de su computadora ni de sus casos, y su correo, si lo deja, se usa solo para responderle. Lo lee el responsable del proyecto, con ayuda de un asistente de IA para clasificarlo. No se publica: si lleva a un cambio, se describe con otras palabras y sin datos suyos.

## 17. Si algo no anda

| Qué pasa | Qué hacer |
|---|---|
| "Windows protegió su PC" | **Más información** → **Ejecutar de todas formas** (el programa no tiene firma comercial) |
| "No se pudo iniciar Previsión AR: otro programa está usando el puerto 5064" | Otro programa de la PC ocupa esa dirección: ciérrelo o reinicie la PC y vuelva a abrir Previsión AR |
| El navegador no se abre solo | Escriba `http://127.0.0.1:5064` en el navegador |
| La pantalla se ve sin formato (versión .zip) | Extraiga el .zip completo antes de abrir el programa |
| "Reconectando con el programa…" o "No se pudo reconectar" | Se cerró el programa (con el botón, o solo tras 10 minutos sin pestañas abiertas): vuelva a abrir Previsión AR y recargue la página |
| "Mis casos" muestra un error de la base | La base puede ser de una versión más nueva del programa (instale la última) o estar dañada: restaure una copia de seguridad (sección 11) |
| "Falta el idioma español" o el lector de Windows no está listo | Configuración de Windows → Hora e idioma → Idioma → agregar Español; después reinicie el programa |
| El promedio del PRPA queda unos centavos arriba del de ANSES | Puede ser el tope de la base imponible: es una diferencia conocida que estamos consultando con abogados (pregunta R009-6). Revise el mes por mes |
| El resultado no coincide con el de ANSES | Revise los criterios no confirmados del informe y avísenos (sección 16) con datos ficticios o tapados |

## 18. Glosario

- **PBU (Prestación Básica Universal):** parte fija del haber. Exige edad (65 hombres, 60 mujeres) y 30 años de servicios con aportes (Ley 24.241, art. 19).
- **PC (Prestación Compensatoria):** reconoce los servicios **anteriores** a julio de 1994.
- **PAP (Prestación Adicional por Permanencia):** reconoce los servicios **posteriores** a julio de 1994.
- **Compensación de edad por servicios:** por cada 2 años de edad que sobran, se compensa 1 año de servicios que falta (Ley 24.241, art. 19).
- **Superposición:** dos trabajos al mismo tiempo. Ese tiempo se cuenta una sola vez.
- **Período sin aportes:** se muestra en el informe pero no se computa.
- **Régimen diferencial o especial:** regímenes con requisitos distintos (construcción, docentes, insalubres, etc.). El programa solo los avisa.
- **PRPA:** el informe de ANSES con el detalle de las remuneraciones usadas para el haber. De ahí salen las 120 remuneraciones.
- **Haber Rel. Dep.:** en el detalle del beneficio, el promedio de las remuneraciones en relación de dependencia.
- **Lector (A, B, C):** lo que transcribe el texto de un PDF escaneado. No calcula ni decide: solo copia.
- **Criterio no confirmado (A VALIDAR):** una forma de calcular que la norma no define con precisión y que todavía no confirmó un previsionalista.
