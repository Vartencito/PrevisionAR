# 0017 — Chat del asistente: preguntas sobre el caso actual y sobre todos los casos guardados

- **Estado:** Aceptada por la IA (ADR 0010), a pedido del responsable. El proyecto `PrevisionAR.Asistente`, el proveedor (local por defecto, externo opcional) y su privacidad ya los aprobó el responsable en el ADR 0014. Dos puntos quedan **pendientes del responsable** (ver al final); el diseño funciona sin ellos, con la opción más prudente por defecto
- **Fecha:** 2026-12-05
- **Issue:** sin issue propio (pedido directo del responsable); PR 1 en #78
- **Relacionados:** ADR 0014 (asistente de IA; este ADR **ajusta** la firma de `IProveedorDeIA`, decisión 6), ADR 0012 (base local), ADR 0015 (red encerrada en una clase), ADR 0016 (detector de datos personales)

## Contexto

Pedido del responsable del 05/12/2026, textual: *"quiero que el asistente de IA sea a su vez un chat con el que se pueda hablar y que el abogado pueda hacerle preguntas sobre todos sus casos cargados en su base y el caso actual que está viendo y pueda ayudarlo."*

Reglas que no cambian:

- **Regla 5:** la IA nunca calcula ni decide reglas jurídicas. En el chat, todo número o conclusión sobre un cómputo sale del motor; la IA solo lo repite y lo explica.
- **Regla 1:** la IA no puede "traer" normativa que no esté en los resultados del programa.
- **Regla 3 y 7:** el motor no cambia. `Web → Motor`, `Web → Asistente`; el Asistente no ve al motor ni a la Web (lo garantiza el compilador, ADR 0014).
- **Privacidad aprobada (ADR 0014):** local sin confirmación; externo apagado por defecto, con CUIL, DNI y nombre tapados, confirmación en cada envío y registro de la huella SHA-256 (no del texto). Clave cifrada con la cuenta de Windows.
- **Equipos:** PC comunes de oficina con Windows, sin placa de video (ADR 0014). Modelos chicos, con poca ventana de contexto y lentos.

Estado del código al escribir este ADR: la fase 1 del ADR 0014 (PDF sin IA) estaba hecha y el proyecto `PrevisionAR.Asistente` no existía. Este ADR lo crea en su primer PR, con las piezas que también va a usar la fase 2 (leer documentos).

### ¿Se cumple algún disparador de `docs/arquitectura.md`?

| Disparador | ¿Se cumple? | Por qué |
|-----------|-------------|---------|
| Importación con IA (etapa 2) | **Ya disparado** (ADR 0014) | El chat es otra función del mismo asistente. No hace falta un proyecto más: usa `PrevisionAR.Asistente`. |
| Acceso a internet | Solo en la fase externa | La tabla ya prevé que el proveedor externo tenga "su propia clase en su proyecto, con la misma regla". La fase local no sale de la PC. |
| Capa de datos | No (salvo que se apruebe guardar la conversación) | La configuración del asistente es un archivo chico en `Guardado/`, como `preferencias.json`. El registro de envíos externos ya lo aprobó el ADR 0014. |
| Capa de aplicación | **No, todavía** | El flujo "leer casos → calcular → armar el contexto → preguntar → controlar" se resuelve con dos piezas puras (una en la Web, otra en el Asistente) y un componente de pantalla. Un proyecto `Aplicacion` tendría un solo caso de uso. Se revisa si aparece una segunda interfaz o un tercer flujo con IA. |
| Valores por vigencia, explicación estructurada, value object | No | El chat no agrega reglas ni cambia los resultados del motor. |

## Decisión 1 — Qué hace el chat y qué no

| Pregunta del abogado | Qué hace el programa sin IA (determinístico) | Qué hace la IA |
|---------------------|-----------------------------------------------|----------------|
| "¿Por qué a este caso no le alcanzan los servicios?" | Calcula con el motor (el mismo resultado que el informe) y pasa los números, las reglas y la explicación como texto | Explica con esos números, citando la regla (`R002`) |
| "¿Qué casos tienen superposiciones?" / "¿Cuántos cumplen?" | Arma un **índice de la base**: totales y listas por categoría (decisión 2) | Responde citando el índice |
| "¿Y si trabaja dos años más?" | Nada: no hay resultado calculado para eso | Responde que no puede calcular y que cargue el período y toque "Calcular" |
| "¿Le conviene la moratoria?" | Nada: no hay ficha ni resultado | Responde que eso no figura en los resultados del programa y que es criterio del abogado |
| "Resumime el caso" / "Explicame el informe" | Pasa los datos y resultados | Resume |

**La respuesta de la IA nunca vuelve al programa:** se muestra y nada más. No llena el formulario, no se guarda en el caso y no llega al motor. (Proponer datos para el formulario es la fase 2 del ADR 0014, con citas comprobadas y revisión; no el chat.)

### Control determinístico de cada respuesta (como la fase 5 del ADR 0014)

Antes de mostrar una respuesta, `ControlDeLaRespuesta` (en el Asistente, puro) la revisa contra **el texto que se le mandó al modelo** (contexto + pregunta):

1. **Números:** cada número de la respuesta tiene que figurar en el contexto o en la pregunta. Se normalizan antes de comparar: separador de miles (`24.241` = `24241`), fechas (`5/12/2026` = `05/12/2026`), porcentajes y decimales con coma. Los años sueltos (`2026`) se aceptan si aparecen como parte de una fecha del contexto; el día y el mes sueltos, no.
2. **Números en palabras con unidad:** "dos años", "treinta meses", "diez mil pesos" se pasan a cifras y se controlan igual. "Dos casos" sin unidad de tiempo o dinero no se controla.
3. **Normas y reglas:** cada código de ficha (`R\d{3}`) y cada "Ley N", "Decreto N", "art. N" tiene que figurar en el contexto. Así la IA no puede citar una norma que el programa no usó (regla 1).
4. **Se ignoran** los números de lista al comienzo de un renglón ("1.", "2)") solo si la lista empieza en 1 y sigue de a uno. Los alias y cualquier otro código con letras y cifras (`C12`, `E3`) tienen que figurar tal cual en el contexto.

**Ajustes de la revisión del PR 2** (casos con test en `ControlDeLaRespuestaTests`):

- Las normas, los alias y las cantidades se buscan **solo en los hechos**; de la pregunta solo valen fechas, meses con año y años. Que el abogado pregunte "¿le aplica la Ley 27.705?" o "¿tiene 30 años de servicios?" no convierte esa ley o ese número en un resultado del programa: el modelo no puede confirmarlos repitiéndolos.
- Un número con unidad de tiempo ("5 años") tiene que figurar con la misma unidad: "5 días" en los hechos no lo respalda. Sin esto, los números chicos (1 a 31) coincidían por azar casi siempre.
- Un punto que no separa grupos de tres cifras es decimal: "36.5 años" es un cálculo y se descarta.
- Fechas con barra, guion o punto, y en palabras ("5 de noviembre de 1990"); meses con año ("03/1988", "marzo de 1988"); "1º" y "N°" se leen sin el signo.
- Normas reconocidas: R con cualquier cantidad de cifras (`R 004`, `R-004`, `R0045`), Ley, Leyes, Decreto (con su año: `460/99` = `460/1999` ≠ `460/2016`), Decreto-Ley, DNU, Resolución, Res., art., arts., artículo, inc., y "Ley" seguida de un nombre ("Ley Bases", "ley de moratoria").
- **Límite conocido:** una norma citada de otra forma (por ejemplo, "la reforma previsional de tal año" sin número ni la palabra "ley") no se detecta. Lo cubren las instrucciones ("no mencione leyes que no figuren en los HECHOS") y el aviso fijo; se dice en la guía.

| Si el control... | Qué se ve |
|------------------|-----------|
| Pasa | La respuesta, con el pie "Respuesta de IA (modelo). Sus números y normas figuran en los resultados del programa. No es un criterio jurídico." |
| Falla | **La respuesta no se muestra.** Aviso: "La respuesta del asistente mencionaba números o normas que no figuran en los resultados del programa (por ejemplo, un cálculo propio). Por seguridad no se muestra. Reformule la pregunta o consulte el informe." Un desplegable "Ver por qué" lista lo que no se encontró (por ejemplo `372`, `Ley 27.705`). Botón "Preguntar de nuevo" |

Opciones que se consideraron para el caso de falla:

| Opción | Pros | Contras |
|--------|------|---------|
| **No mostrar y avisar** (elegida, igual que el ADR 0014) | Un número inventado nunca llega a los ojos del abogado. Simple de probar | Con un modelo flojo, algunas respuestas útiles se pierden |
| Mostrar con los números dudosos tapados ("[número no verificado]") | Se aprovecha el resto del texto | El texto tapado puede cambiar de sentido ("le faltan [..] meses"); el abogado igual puede deducir el número |
| Reintentar solo con una instrucción de corrección | Menos respuestas perdidas | Duplica la espera (en CPU, uno o dos minutos más) y el modelo suele repetir el error |

**Límites conocidos (se dicen en la guía):** el control no detecta un razonamiento equivocado con números correctos ("cumple" cuando el motor dijo "no cumple"), ni un consejo jurídico sin números. Lo mitigan las instrucciones fijas al modelo, el aviso permanente y que la respuesta no se imprime ni cambia nada. Un número calculado por la IA que coincide por casualidad con uno del contexto pasaría el control; es poco probable y el daño es nulo (el número ya era del programa).

### Avisos visibles

- **Fijo arriba del chat:** "Asistente de IA: puede equivocarse. No calcula ni decide: solo repite y explica los resultados del programa. Verifique siempre en el informe. No reemplaza su criterio profesional."
- **En cada respuesta:** el pie del control y el modelo usado.
- **Nada del chat se imprime** (clase `solo-pantalla`, como el resto de la pantalla de carga).

### Instrucciones fijas al modelo

Texto fijo y versionado (`InstruccionesDelChat.Version = "chat-1"`), con un test que falla si cambia sin subir la versión (igual que el ADR 0014). Dice, entre otras cosas: responder en español; usar solo los HECHOS que siguen; citar el caso (`C12`) y la regla (`R002`) de cada dato; copiar los números tal cual, en cifras; nunca calcular, sumar, restar ni estimar; si la pregunta pide un cálculo nuevo, decir que se carguen los datos y se toque "Calcular"; si algo no está en los HECHOS, decir "no figura en los datos del programa"; no dar consejo jurídico. Un **recordatorio corto** de esas reglas se repite al final, justo antes de la pregunta (si el servidor recorta el comienzo del pedido, decisión 2, el recordatorio sobrevive).

## Decisión 2 — Contexto: qué ve el modelo y quién lo arma

### Opciones

| Opción | Pros | Contras | Costo |
|--------|------|---------|-------|
| **A. La Web arma el contexto como texto; el Asistente conversa y desconfía** (recomendada) | La Web ya ve la base y el motor: convierte casos y resultados en texto sin copiar tipos. El Asistente sigue sin ver nada del dominio (regla 5 por compilador). Regla fácil de recordar: *todo lo determinístico que mira casos, en la Web; todo lo que habla con el modelo y lo controla, en el Asistente* | Hay lógica de armado en la Web (en una carpeta pura, con tests) | Bajo |
| B. La Web pasa datos neutros (registros con textos y números) y el Asistente arma todo | Más lógica dentro del proyecto de la IA | Duplica en otro proyecto la forma de los resultados: cada resultado nuevo del motor cambia dos proyectos. El detector de datos personales (en la Web, ADR 0016) habría que moverlo o copiarlo | Medio |
| C. "Herramientas": el modelo pide lo que quiere ver (`buscarCaso`, `resultadoDe`) | Escala a muchos casos sin llenar el contexto | Los modelos chicos en CPU usan mal las herramientas; varios viajes por pregunta (más lento); **el modelo decide qué datos ve**, así que no se puede mostrar antes qué se manda, y con un externo cada viaje pediría otra confirmación | Alto |

Embeddings o búsqueda semántica quedan fuera (pedido del responsable: sin paquetes y determinístico).

**Recomendación: A.**

### Qué entra, en orden de prioridad (selección determinística)

El contexto tiene un **presupuesto** de caracteres. Se llena en este orden, y lo que no entra se informa en pantalla ("No entró el detalle de C7: desmarque otro caso o use una ventana más grande"):

1. **Caso actual, en detalle:** datos cargados (referencia, sexo, fecha de nacimiento, fecha de cálculo, casilla de R008, cada período) y **resultados del motor** (R001 total y desglose, superposiciones, no computados; R002 edad cumplida y requerida, servicios, compensación, faltantes; R008 aviso; y la explicación paso a paso del motor).
2. **Casos marcados** por el abogado en la página "Asistente" (hasta 3), en detalle.
3. **Casos nombrados en la pregunta** (hasta 3), en detalle. Se detectan sin IA: el alias (`C12`) o la referencia del caso dentro de la pregunta, comparando sin mayúsculas, sin acentos y con espacios normalizados, palabra completa, solo referencias de 4 letras o más. En el orden en que aparecen en la pregunta.
4. **Índice de la base** (siempre, es corto): cantidad de casos; cuántos y cuáles (por alias) cumplen los requisitos de la PBU verificados por el programa, no cumplen edad, no cumplen servicios, tienen superposiciones, tienen períodos no computados, tienen el aviso de R008, y cuáles no se pudieron calcular (con el motivo). Cada lista con un tope ("y 12 más"). **Los conteos los hace la Web, no la IA:** un modelo chico cuenta mal.
5. **Resumen de una línea por caso**, del modificado más recientemente al más viejo, hasta llenar el presupuesto: alias, referencia, fecha de cálculo, servicios con aportes (meses), edad cumplida y requerida, cumple o no y regla. Al final: "Resumen de 30 de 42 casos; los demás solo figuran en el índice. Para verlos, nómbrelos o márquelos."

Cada caso de la base se **recalcula con el motor** al armar el contexto (la base guarda solo datos, ADR 0012). Es lo mismo que "Abrir" y "Calcular". El caso actual, si está guardado, no se repite en los resúmenes.

**Ejemplo de detalle (datos ficticios):**

```
[C12] Caso "carpeta 123" — fecha de cálculo 05/12/2026
Datos cargados: Hombre, nacido el 01/03/1960. Régimen diferencial indicado: No.
Períodos (2):
- Empresa A (ficticia), 01/01/1990 a 31/12/2009, relación de dependencia, con aportes
- Estudio B (ficticio), 01/01/2010 a sigue, autónomo, con aportes
Resultados del programa:
- R001 Servicios con aportes: 36 años, 11 meses, 5 días (443 meses completos). Superposiciones: ninguna.
- R002 Edad cumplida 801 meses; requerida 780 meses: cumple. Servicios 443 de 360 meses: cumple.
  Resultado: cumple los requisitos de la PBU verificados por el programa.
- R008 Sin aviso.
Explicación del programa: (los renglones de Explicacion, tal cual)
```

Los números se escriben con los mismos formatos fijos que el informe (`Formato` y `FormatoDeTexto`), sin depender de la configuración regional.

### El caso actual tiene que estar calculado

En la pantalla de carga, el chat usa **el último cálculo** que el abogado tiene a la vista. Si todavía no tocó "Calcular", o cambió datos después, el chat dice "Toque Calcular antes de preguntar, para que el asistente vea los mismos resultados que usted" y no envía. Así cada número de una respuesta se puede comprobar en el informe que está en pantalla. (`Home.razor` guarda junto al cálculo el contenido con que se hizo, para saber si quedó viejo; es la misma comparación que ya usa para "cambios sin guardar".)

### Presupuesto: modelos chicos con poca ventana

- **Ventana configurable** (decisión 5), por defecto **4.096 tokens**. Se estima sin paquetes y del lado seguro: 1 token cada 3 caracteres (en español suele ser 1 cada 3,5 a 4).
- **Reparto fijo:** 512 tokens para la respuesta (`max_tokens`), lo que ocupen las instrucciones (un test controla que no pasen de 1.500 caracteres), hasta el 20 % para la conversación anterior (los últimos turnos que entren, del más nuevo al más viejo) y el resto para el contexto. Con 4.096 tokens quedan unos 7.000 caracteres de contexto: el caso actual en detalle, el índice y unos 30 resúmenes.
- **Estimación:** 3 caracteres por token no es conservador para textos con muchas fechas (en los modelos tipo Llama, "01/01/1990" ocupa unos 6 tokens). La defensa es el control de `prompt_tokens` (95 %); en la prueba manual del PR 5 se verifica que Ollama informe el total del pedido (y no solo lo que no tenía en caché) y, si no, se baja la cuenta a 2 caracteres por token.
- **Por qué importa:** Ollama, si el pedido no entra en su ventana, **recorta el comienzo sin avisar** (y el comienzo son las instrucciones). Además, en CPU cada 1.000 tokens de pedido suman segundos de espera. Defensas: presupuesto conservador; recordatorio al final (decisión 1); y si la respuesta informa `usage.prompt_tokens` igual o mayor al 95 % de la ventana configurada, se descarta con "El pedido no entró en la memoria del modelo; baje la cantidad de casos marcados".
- **Verificado en el PR 2 (05/12/2026)** en la documentación oficial de Ollama ([preguntas frecuentes](https://docs.ollama.com/faq) y [largo del contexto](https://docs.ollama.com/context-length)): la ventana por defecto es de 4.096 tokens (las versiones nuevas la suben según la memoria de la placa de video; en una PC sin placa queda baja), y se cambia para todo el servidor con la variable `OLLAMA_CONTEXT_LENGTH`. El parámetro por pedido (`num_ctx`) es de la API propia de Ollama, no del formato compatible con OpenAI que usa este programa. Por eso el valor por defecto de la configuración es 4.096 y la guía explica `OLLAMA_CONTEXT_LENGTH` como opción avanzada. Como las versiones cambian, la defensa real sigue siendo el control de `prompt_tokens` (95 %).
- **Conversación anterior:** solo se reenvían las preguntas y las respuestas que **pasaron** el control. El contexto se vuelve a armar en cada pregunta con los datos de ese momento.

### Quién hace qué

```
Web (ve la base y el motor)                         Asistente (no ve nada del dominio)
──────────────────────────                         ───────────────────────────────────
BaseDeCasos.AbrirActivos()  ─┐
Caso actual + último cálculo ├─► Chat/CasosParaElChat     (llama a EvaluacionDeDerecho.Evaluar)
                             └─► Chat/ArmadoDelContexto   (prioridades, presupuesto, alias, tapado)
                                        │  ContextoDelChat (texto)
                                        ▼
                                 AsistenteDelChat.Preguntar ─► IProveedorDeIA ─► modelo
                                        │                      (Ollama en 127.0.0.1)
                                        ▼
                                 ControlDeLaRespuesta (números y normas contra lo enviado)
                                        │  MensajeDelChat
                                        ▼
Components/Chat/ChatDelAsistente.razor  (muestra; reemplaza C12 por "C12 (carpeta 123)")
```

## Decisión 3 — Privacidad

### Local (fase que se hace ya)

- Sin confirmación: los datos no salen de la PC (van a otro programa de esta PC, Ollama, en `127.0.0.1`). La pantalla muestra siempre a qué dirección se envía.
- La guía aclara que Ollama es un programa de terceros que el abogado instala; Previsión AR solo le habla en esta PC. Lo que haga Ollama con sus propias actualizaciones es asunto de ese programa.
- **Mientras no exista la fase externa, una dirección que no sea local no envía nada** (el proveedor lo rechaza, con test), aunque esté escrita en la configuración.

### Externo (fase posterior)

Todo lo del ADR 0014 sigue (apagado por defecto, aviso al habilitarlo, confirmación en cada envío sin "no volver a preguntar", permiso atado a la huella del contenido, registro con huella y sin texto, clave cifrada). Lo que agrega el chat:

1. **Tapado por estructura, no por adivinanza.** Como la Web arma el texto, sabe qué campo es qué. Para un envío externo:
   - la **referencia** de cada caso no se manda: va solo el alias (`C12`);
   - la **fecha de nacimiento** no se manda: va la edad cumplida que ya calculó el motor;
   - los **empleadores** se reemplazan por alias (`E1`, `E2`…), porque en servicio doméstico o trabajos para personas el empleador es una persona con nombre;
   - en la **pregunta** escrita por el abogado, las referencias y empleadores conocidos se reemplazan por sus alias, y el CUIL, DNI, correo y teléfono se tapan con `DetectorDeDatosPersonales` (ADR 0016, ya probado);
   - un nombre que el programa no conoce (escrito suelto en la pregunta) no se puede detectar: por eso la confirmación muestra el texto exacto y el abogado puede cancelar y reescribir.
   
   La pantalla vuelve a poner los nombres al mostrar la respuesta ("C12 (carpeta 123)"); la tabla de alias **nunca sale de la PC**. Es más estricto que lo aprobado en el ADR 0014 (que pedía tapar CUIL, DNI y nombre), así que no necesita otro "sí".
2. **Confirmación de cada pregunta:** destino, modelo, **lista de casos incluidos** (con su referencia visible solo en pantalla y su alias), cantidad de caracteres y el texto completo a enviar en un desplegable. "Cancelar" por defecto.
3. **Registro:** una fila en `envios_externos` por pregunta: fecha y hora, destino, modelo, ids de los casos incluidos, caracteres y huella SHA-256. Sin texto.
4. **Una conversación, un proveedor:** si el abogado cambia de proveedor, empieza una conversación nueva. Así una pregunta anterior hecha en local (con nombres) nunca viaja afuera como historial.
5. **Por defecto, el envío externo lleva solo el caso actual y los casos marcados o nombrados, cada uno listado en la confirmación; no lleva el índice ni los resúmenes de toda la base.** Mandar datos (aun tapados) de muchos clientes en un solo envío es una exposición más amplia que la que aprobó el ADR 0014 (los documentos de un caso): queda **pendiente del responsable** (punto 2 del final).

### La conversación: ¿se guarda?

| Opción | Pros | Contras |
|--------|------|---------|
| **No se guarda** (elegida por defecto) | Nada nuevo en disco; la promesa de privacidad no cambia. Cero código de base | Al cerrar la pestaña, salir de la página o cerrar el programa, se pierde |
| Guardarla en la base, con el caso | El abogado retoma la charla | **Cambio de privacidad** (otra copia de datos de clientes, y texto generado por IA guardado junto al caso); tabla nueva, versión 2 del esquema, papelera, respaldo. Pendiente del responsable |

La conversación vive en memoria, dentro del componente de la pantalla. No se escribe en disco ni en los registros del programa.

## Decisión 4 — Pantalla

- **Menú:** nuevo enlace "Asistente" (`/asistente`).
- **Página "Asistente"** (`Components/Pages/Asistente.razor`): aviso fijo; línea "Usando: Local: http://127.0.0.1:11434/v1 (llama3.2:3b)"; buscador de casos guardados con casillas "mirar en detalle" (hasta 3); la conversación; cuadro de texto, "Enviar", "Cancelar" mientras espera y "Nueva conversación". Debajo de cada pregunta: "Se usó: índice de 42 casos, resumen de 30, detalle de C12 y C7" (y lo que no entró). Los alias en las respuestas son enlaces a `/?caso=ID`.
- **En la pantalla de carga** (`Home.razor`): un desplegable "Preguntar al asistente sobre este caso", debajo de "Cálculo" (el chat se arma la primera vez que se abre, para no consultar a Ollama si nadie lo usa, y la conversación se reinicia al cambiar de caso o recalcular con otros datos), con el **mismo componente** (`Components/Chat/ChatDelAsistente.razor`) y el caso actual como parámetro. Botón de atajo "Explicar este informe" que escribe esa pregunta. **Esto cubre la fase 5 del ADR 0014** ("explicar el informe"), que deja de ser una pantalla aparte.
- **Mientras espera:** "El asistente está pensando. En una PC sin placa de video puede tardar uno o dos minutos." con el tiempo transcurrido y "Cancelar". **Sin respuesta "en vivo" palabra por palabra:** el control de la decisión 1 necesita la respuesta completa antes de mostrarla. Si la espera molesta a los abogados, se evalúa más adelante.

### Si no hay modelo local

Al abrir el chat se consulta `GET /v1/models` en la dirección local (sin datos de casos):

| Estado | Qué se ve |
|--------|-----------|
| No responde | **"No se encontró un modelo de IA en esta PC."** Pasos: 1) Descargue Ollama para Windows desde su página oficial (ollama.com) e instálelo. 2) Abra "Símbolo del sistema" y escriba `ollama pull llama3.2:3b` (descarga unos 2 GB, una sola vez). 3) Vuelva acá y toque "Comprobar de nuevo". Requisitos: 8 GB de memoria y 3 GB libres en disco; sin placa de video funciona, pero lento. "El resto del programa funciona igual sin el asistente." |
| Responde, pero falta el modelo configurado | "Ollama está instalado, pero falta el modelo llama3.2:3b. Escriba `ollama pull llama3.2:3b` o elija en Configuración uno de los instalados: (lista)." |
| Listo | El chat |

### Modelo recomendado para CPU

| Modelo | Pros | Contras |
|--------|------|---------|
| **`llama3.2:3b`** (recomendado por defecto) | Unos 2 GB; corre en CPU con 8 GB de memoria. El español está entre sus idiomas con soporte oficial. Licencia comunitaria de Llama 3.2: permite el uso profesional | Algo más flojo que Qwen para copiar números y seguir formatos al pie de la letra (el control de la decisión 1 lo compensa: descarta, no deja pasar). Su política de uso prohíbe el ejercicio no autorizado de profesiones; un abogado matriculado que lo usa como herramienta no entra ahí |
| `qwen2.5:3b` | Tamaño parecido; suele seguir mejor las instrucciones y copiar números y tablas | **Licencia:** a diferencia del resto de la familia Qwen2.5 (Apache 2.0), la versión de 3B tiene una licencia "de investigación" que restringe el uso comercial. Recomendarla para el trabajo de un estudio es un riesgo |

**Recomendación: `llama3.2:3b` como valor por defecto**, cambiable en Configuración. Antes del PR 5 se verifica en las fichas oficiales de cada modelo la licencia y el tamaño actuales, y se prueban los dos con los casos ficticios de los ejemplos (prueba manual, fuera del CI): porcentaje de respuestas que pasan el control y tiempo de respuesta en una PC sin placa de video. Si `qwen2.5:3b` confirma la restricción de licencia, se descarta; si aparece un modelo chico con licencia abierta que rinda mejor, se cambia el valor por defecto sin otro ADR (es un dato de configuración).

## Decisión 5 — Configuración

En la pantalla "Configuración" existente, una sección **"Asistente de IA"**:

| Campo | Por defecto | Notas |
|-------|-------------|-------|
| Dirección | `http://127.0.0.1:11434/v1` | Debajo, calculado por `DireccionesLocales.EsLocal` (nunca una casilla del usuario): "Local: los datos no salen de esta PC" o "Externa: todavía no habilitada" (y, en la fase externa, el aviso del ADR 0014) |
| Modelo | `llama3.2:3b` | Con la lista de modelos instalados si el servidor responde |
| Ventana de contexto (tokens) | 4.096 | Texto de ayuda: "Súbala solo si configuró su modelo para más" |
| Tiempo máximo de espera | 5 minutos | |
| Clave | — | **Solo en la fase externa.** Cifrada con la cuenta de Windows (`ProtectedData`, aprobado en el ADR 0014) |
| "Probar conexión" | — | Pide la lista de modelos, sin datos de casos. Para una dirección externa, solo cuando el abogado toca el botón |

**Dónde se guarda:** en un archivo aparte, `asistente.json`, en la carpeta de datos (`Guardado/ConfiguracionDelAsistente.cs`), **no en `preferencias.json`**: el instalador reescribe `preferencias.json` entero con su casilla (`instalador/PrevisionAR.iss`, `GuardarPreferencias`) y borraría la configuración del asistente en cada instalación con ventanas. Mismo método de escritura segura que `PreferenciasDelPrograma` (archivo `.nuevo` y reemplazo). En desarrollo, `asistente-desarrollo.json`.

## Decisión 6 — Contratos y dónde vive cada cosa

```
src/PrevisionAR.Asistente/                 NUEVO (aprobado en ADR 0014). Sin referencias a proyectos.
  Proveedores/
    IProveedorDeIA.cs                       Interfaz, PedidoAlModelo, MensajeAlModelo, RespuestaDelModelo, EstadoDelProveedor
    ProveedorCompatibleConOpenAI.cs         ÚNICO archivo del Asistente con red (HttpClient).
    DireccionesLocales.cs                   EsLocal(Uri). Puro.
    ConfiguracionDelProveedor.cs            Dirección, modelo, clave, ventana, tiempo máximo.
  Chat/
    Conversacion.cs                         Conversacion, MensajeDelChat, RolDelMensaje, EstadoDelMensaje
    ContextoDelChat.cs                      ContextoDelChat, PrivacidadDelContexto
    AsistenteDelChat.cs                     ArmarPedido (puro) y Preguntar
    InstruccionesDelChat.cs                 Texto fijo y versión
    PresupuestoDelChat.cs                   Reparto de la ventana y estimación de tokens. Puro.
  Evidencia/
    ControlDeLaRespuesta.cs                 Números y normas contra lo enviado. Puro.
  Envios/                                   Fase externa: PermisoDeEnvio y huella SHA-256.
src/PrevisionAR.Web/
  Chat/                                     NUEVO. Puro (sin disco, red, Blazor ni SQLite).
    CasosParaElChat.cs                      Recalcula cada caso con EvaluacionDeDerecho.Evaluar.
    ArmadoDelContexto.cs                    Prioridades, presupuesto, índice, resúmenes, detalle, alias y tapado.
    TextoDelCaso.cs                         Resumen y detalle de un caso, con formatos fijos.
    CasosNombrados.cs                       Busca alias y referencias en la pregunta.
  Guardado/
    BaseDeCasos.cs                          + AbrirActivos(): todos los casos activos en una consulta.
    ConfiguracionDelAsistente.cs            NUEVO. asistente.json.
  Components/Chat/ChatDelAsistente.razor    NUEVO. El chat (usado en Asistente.razor y en Home.razor).
  Components/Pages/Asistente.razor          NUEVO. Página /asistente.
  Components/Pages/Configuracion.razor      + sección "Asistente de IA".
  Program.cs                                Registra la configuración y una fábrica del proveedor.
tests/PrevisionAR.Asistente.Tests/          NUEVO (aprobado en ADR 0014).
```

### Ajuste a la interfaz del ADR 0014

El ADR 0014 definió `PedidoAlModelo(Instrucciones, Contenido, Version)`, de un solo turno. Un chat necesita varios turnos, y la API "chat completions" los recibe como una lista de mensajes con su rol. Aplanarlos en un solo texto mezcla lo que dijo el abogado con lo que respondió el modelo. Como la interfaz todavía no está programada, se ajusta así (la extracción de documentos de la fase 2 usa un solo mensaje):

```csharp
namespace PrevisionAR.Asistente.Proveedores;

/// <summary>Un modelo de lenguaje al que se le pide texto. ADR 0014 y 0017.</summary>
public interface IProveedorDeIA
{
    /// <summary>"Local: http://127.0.0.1:11434/v1 (llama3.2:3b)". Para mostrar y registrar.</summary>
    string Descripcion { get; }

    /// <summary>Lo calcula DireccionesLocales.EsLocal, nunca el usuario.</summary>
    bool EsExterno { get; }

    /// <summary>Pide la lista de modelos (GET /models). No manda datos de casos.</summary>
    Task<EstadoDelProveedor> Comprobar(CancellationToken cancelacion);

    /// <summary>Externo: exige el permiso de la confirmación (fase externa). Hasta entonces, externo no envía.</summary>
    Task<RespuestaDelModelo> Pedir(PedidoAlModelo pedido, PermisoDeEnvio? permiso, CancellationToken cancelacion);
}

public enum RolDelMensaje { Abogado, Asistente }   // "user" y "assistant" en la API

public sealed record MensajeAlModelo(RolDelMensaje Rol, string Texto);

/// <summary>Mismos datos → mismo pedido, byte a byte (la huella del permiso depende de eso).</summary>
public sealed record PedidoAlModelo(string Instrucciones, IReadOnlyList<MensajeAlModelo> Mensajes, string VersionDeLasInstrucciones, int MaximoDeTokensDeRespuesta);

/// <param name="TokensDelPedido">usage.prompt_tokens si el servidor lo informa (para detectar recortes).</param>
public sealed record RespuestaDelModelo(string Texto, string Modelo, int? TokensDelPedido)
{
    /// <summary>Si no es null, no hay respuesta (texto vacío) y esto dice por qué. Se arma con Fallida(...).</summary>
    public ProblemaDelPedido? Problema { get; init; }
}

public sealed record ProblemaDelPedido(TipoDeProblema Tipo, string Mensaje);

public enum TipoDeProblema { SinServidor, FaltaElModelo, TiempoAgotado, RespuestaInvalida, RespuestaCortada, ExternoNoHabilitado }

public abstract record EstadoDelProveedor
{
    public sealed record Listo(IReadOnlyList<string> ModelosInstalados) : EstadoDelProveedor;
    public sealed record SinServidor(string Mensaje) : EstadoDelProveedor;
    public sealed record FaltaElModelo(string Modelo, IReadOnlyList<string> ModelosInstalados) : EstadoDelProveedor;
    public sealed record ExternoNoHabilitado : EstadoDelProveedor;
    public sealed record Fallo(string Mensaje) : EstadoDelProveedor;
}

public sealed record ConfiguracionDelProveedor(Uri Direccion, string Modelo, string? Clave, int VentanaEnTokens, TimeSpan TiempoMaximo);

public sealed class ProveedorCompatibleConOpenAI : IProveedorDeIA
{
    /// <summary>Crea su propio HttpClient: la Web nunca escribe "HttpClient" (sigue su test de red).</summary>
    public static ProveedorCompatibleConOpenAI Crear(ConfiguracionDelProveedor configuracion);

    /// <summary>Para los tests, con un HttpMessageHandler falso (InternalsVisibleTo Asistente.Tests).</summary>
    internal ProveedorCompatibleConOpenAI(ConfiguracionDelProveedor configuracion, HttpMessageHandler manejador);
    // ...
}
```

- El pedido va con `temperature: 0`, `seed` fija y `max_tokens`. Los errores esperables (no responde, 404 de modelo, JSON roto, tiempo agotado, respuesta cortada por `finish_reason: "length"`, redirección) vuelven como `RespuestaDelModelo` con `Problema` o como `EstadoDelProveedor`, no como excepciones a la pantalla.
- **Dirección externa:** en la fase local, `Pedir` devuelve el problema `ExternoNoHabilitado` y `Comprobar` el estado `ExternoNoHabilitado`, con o sin permiso, sin ningún pedido HTTP. En la fase externa, un externo **sin permiso** es un error de programación y lanza; con permiso, envía.
- **Sin redirecciones ni proxy** (`SocketsHttpHandler` con `AllowAutoRedirect = false` y `UseProxy = false`): un programa que escuche en `127.0.0.1` no puede reenviar el pedido a otra máquina, y el proxy del sistema no lo saca de la PC. Una respuesta 3xx vuelve como problema.
- Una configuración inválida (dirección que no es http o https, modelo vacío, tiempo no positivo) lanza al crear el proveedor: la pantalla de Configuración la valida antes (PR 4).

### Tipos del chat

```csharp
namespace PrevisionAR.Asistente.Chat;

public enum PrivacidadDelContexto { Local, TapadoParaEnvioExterno }

/// <summary>Lo que la Web le pasa al Asistente: solo texto. El Asistente no sabe qué es un caso.</summary>
/// <param name="Hechos">Índice, resúmenes y detalles, ya tapados si es para afuera.</param>
public sealed record ContextoDelChat(string Hechos, PrivacidadDelContexto Privacidad);

public enum EstadoDelMensaje { Pregunta, RespuestaControlada, RespuestaDescartada, Error }

/// <param name="Texto">Lo enviado o lo recibido. Vacío si la respuesta se descartó (no se guarda ni en memoria).</param>
/// <param name="NoEncontrados">Números o normas que no pasaron el control ("Ver por qué").</param>
public sealed record MensajeDelChat(RolDelMensaje Rol, string Texto, EstadoDelMensaje Estado, IReadOnlyList<string> NoEncontrados, string? Modelo);

/// <summary>Inmutable. Atada a un proveedor: cambiar de proveedor empieza otra conversación.</summary>
public sealed record Conversacion(string DescripcionDelProveedor, IReadOnlyList<MensajeDelChat> Mensajes);

public static class AsistenteDelChat
{
    /// <summary>Puro: instrucciones + hechos, turnos anteriores controlados que entren, recordatorio y pregunta.</summary>
    public static PedidoAlModelo ArmarPedido(Conversacion conversacion, string pregunta, ContextoDelChat contexto, PresupuestoDelChat presupuesto);

    /// <summary>Pide, controla la respuesta y devuelve la conversación con la pregunta y la respuesta (o el aviso).
    /// Un contexto Local nunca va a un proveedor externo (lanza).</summary>
    public static Task<Conversacion> Preguntar(Conversacion conversacion, string pregunta, ContextoDelChat contexto,
        IProveedorDeIA proveedor, PresupuestoDelChat presupuesto, PermisoDeEnvio? permiso, CancellationToken cancelacion);
}

/// <summary>Reparto fijo de la ventana (decisión 2). Puro.</summary>
public sealed record PresupuestoDelChat(int VentanaEnTokens)
{
    public const int CaracteresPorToken = 3;
    public int CaracteresParaElContexto(int caracteresDeLaConversacionAnterior);
    // ...
}

// --- Archivo aparte: namespace PrevisionAR.Asistente.Evidencia ---

public sealed record ControlDeRespuesta(bool Aprobada, IReadOnlyList<string> NoEncontrados);

public static class ControlDeLaRespuesta
{
    /// <summary>Cada número (normalizado) y cada norma o regla de la respuesta tiene que estar en lo enviado.</summary>
    public static ControlDeRespuesta Controlar(string respuesta, string textoEnviado);
}
```

### Tipos de la Web

```csharp
namespace PrevisionAR.Web.Chat;

/// <summary>Un caso listo para el chat: lo cargado y lo que calculó el motor (o por qué no se pudo).</summary>
/// <param name="Caso">Nulo si el caso guardado no se pudo abrir. ModificadoEl ordena los resúmenes (nulo en el de la pantalla).</param>
public sealed record CasoParaElChat(long? Id, string Alias, CasoEnEdicion? Caso, ResultadoEvaluacionDeDerecho? Resultado, string? ErrorDeCalculo, DateTimeOffset? ModificadoEl);

public static class CasosParaElChat
{
    /// <summary>Recalcula con EvaluacionDeDerecho.Evaluar. Recibe solo datos que cargó el abogado (base o pantalla).</summary>
    public static IReadOnlyList<CasoParaElChat> Calcular(IReadOnlyList<CasoActivo> casosDeLaBase);

    /// <summary>El caso de la pantalla con el cálculo que el abogado tiene a la vista (no se recalcula).</summary>
    public static CasoParaElChat DeLaPantalla(long? id, CasoEnEdicion caso, ResultadoEvaluacionDeDerecho resultado);
}

/// <param name="CasoActual">Con el último cálculo de la pantalla; nulo en la página "Asistente".</param>
/// <param name="ParaEnvioExterno">Tapa por estructura (decisión 3). En la fase local siempre es false.</param>
public sealed record PedidoDeContexto(CasoParaElChat? CasoActual, IReadOnlyList<CasoParaElChat> CasosDeLaBase,
    IReadOnlyList<long> Marcados, string Pregunta, int CaracteresDisponibles, bool ParaEnvioExterno = false);

/// <param name="Alias">"C12" → "carpeta 123", "E3" → "Empresa A". Solo para la pantalla: nunca va al Asistente.</param>
/// <param name="Incluido">"Detalle de C12", "Resumen de 30 de 42 casos"... para "Se usó" y para la confirmación.</param>
public sealed record ContextoArmado(ContextoDelChat ParaElAsistente, string PreguntaParaEnviar,
    IReadOnlyDictionary<string, string> Alias, IReadOnlyList<string> Incluido, IReadOnlyList<string> NoEntro, IReadOnlyList<long> CasosIncluidos);

public static class ArmadoDelContexto
{
    /// <summary>Mismos datos → mismo texto. Nunca pasa de CaracteresDisponibles.</summary>
    public static ContextoArmado Armar(PedidoDeContexto pedido);
}
```

`BaseDeCasos.AbrirActivos()` devuelve `IReadOnlyList<CasoActivo>` (`CasoActivo(long Id, DateTimeOffset ModificadoEl, AperturaDeCaso Apertura)`), en una sola consulta y con la misma validación que `Abrir`.

### Tests de arquitectura

| Test | Dónde | Qué protege |
|------|-------|-------------|
| `Asistente.csproj` no tiene ningún `ProjectReference` y el ensamblado no referencia `PrevisionAR.Motor` ni `PrevisionAR.Web` | `Asistente.Tests/Arquitectura` (nuevo) | Regla 5 (además del compilador). Se mira el `.csproj` porque una referencia sin usar no aparece en el ensamblado |
| `HttpClient`, `HttpRequestMessage`, `HttpMessageHandler`, `System.Net.Http`, `Socket`, `TcpClient`, `WebClient` solo en `Proveedores/ProveedorCompatibleConOpenAI.cs` | Mismo lugar (nuevo) | Un único lugar del Asistente por donde algo sale de la PC (como `ClienteDeGitHub` en la Web) |
| El Asistente no usa `File.`, `Directory.`, `FileStream`, `Process`, `DateTime.Now`, `Environment.` | Mismo lugar (nuevo) | Recibe texto, no toca disco ni reloj |
| `Red_FueraDeClienteDeGitHub_NoAparece` | `Web.Tests` (**no cambia**) | La Web sigue sin red: crea el proveedor con `ProveedorCompatibleConOpenAI.Crear`, sin escribir `HttpClient` |
| `Chat/` sin `File.`, `Directory.`, `IJSRuntime`, `Microsoft.AspNetCore`, `Sqlite`, `HttpClient` | `CodigoPuroDeLaWebTests` (sumar filas) | El armado del contexto es puro y se prueba sin pantalla |
| `EvaluacionDeDerecho.Evaluar` solo en `Home.razor` y `Chat/CasosParaElChat.cs` | `WebUsaElOrquestadorTests` (nuevo test) | El motor se llama en dos lugares conocidos, ninguno de los cuales recibe texto del modelo |
| Los archivos que mencionan `MensajeDelChat` o `RespuestaDelModelo` no mencionan `FilaPeriodo`, `.Filas.`, `BaseDeCasos`, `ArchivoDeCasos` ni `EvaluacionDeDerecho` | `Web.Tests/Arquitectura` (nuevo) | **La respuesta de la IA nunca vuelve al caso ni al motor** |
| `asistente.json` solo en `Guardado/ConfiguracionDelAsistente.cs` | Lo cubre `AccesoADisco_FueraDeGuardado_NoAparece` (ya existe) | La configuración se escribe en el único lugar con disco |
| `Motor_Referencias_SoloUsaEnsambladosDelFramework` | Ya existe | Regla 3 |

El test del ADR 0014 "`Asistente.razor` no llama a `EvaluacionDeDerecho`" sigue valiendo: la página no llama al motor; lo hace `Chat/CasosParaElChat.cs`, con datos de la base.

## Decisión 7 — Cómo se prueba sin modelo

Todo en el CI, sin red, sin modelo y con el mismo resultado en cada corrida. Datos ficticios.

- **`ProveedorFalso`** (en `Asistente.Tests`, y una copia de diez líneas en `Web.Tests` para la prueba de punta a punta): respuestas fijas por orden, cuenta los pedidos y guarda el último `PedidoAlModelo`.
- **`ManejadorHttpFalso : HttpMessageHandler`** (en `Asistente.Tests`): responde como Ollama y como la API de OpenAI, para probar `ProveedorCompatibleConOpenAI` de verdad (cuerpo y encabezados incluidos):
  - `GET /v1/models` → `{"object":"list","data":[{"id":"llama3.2:3b","object":"model"}]}`;
  - `POST /v1/chat/completions` → `{"model":"llama3.2:3b","choices":[{"index":0,"message":{"role":"assistant","content":"..."},"finish_reason":"stop"}],"usage":{"prompt_tokens":812,"completion_tokens":95}}`;
  - modelo inexistente → 404 con `{"error":{"message":"model \"x\" not found, try pulling it first"}}`;
  - servidor apagado → lanza `HttpRequestException` (conexión rechazada); lento → espera hasta que se cancele; JSON roto; respuesta sin `choices`.

| Qué | Casos |
|-----|-------|
| Proveedor | El cuerpo lleva modelo, mensajes en orden con sus roles, `temperature` 0, `seed` y `max_tokens`; sin clave no hay encabezado `Authorization`; 404 → `FaltaElModelo`; apagado → `SinServidor`; tiempo agotado y JSON roto → mensaje, sin excepción; **dirección externa → no hay ningún pedido HTTP** (el manejador cuenta cero) |
| Direcciones | Los casos del ADR 0014 (`127.0.0.1`, `::1`, `localhost` locales; `192.168.0.10`, `10.0.0.5`, dominio público, `127.0.0.1.ejemplo.com`, `localhost.ejemplo.com` externas) |
| Control | Respuesta con números del contexto → aprobada; con un número ausente → descartada y listado; `24.241` contra `24241`; `5/12/2026` contra `05/12/2026`; "dos años" sin "2" en el contexto → descartada; "dos casos" → no se controla; `R004` o `Ley 27.705` ausentes → descartada; listas "1." "2." ignoradas; año suelto de una fecha del contexto → aceptado; día suelto → no |
| Pedido | Mismos datos → mismo pedido byte a byte; respuestas descartadas no vuelven como historial; los turnos viejos se caen primero cuando no entran; recordatorio al final; versión de las instrucciones; instrucciones de menos de 1.500 caracteres |
| Contexto (Web) | Nunca pasa del presupuesto; orden de prioridad; caso nombrado por referencia sin acentos ni mayúsculas y por alias; referencias de menos de 4 letras no cuentan; tope de 3 marcados y 3 nombrados; caso actual guardado no se repite; índice con los conteos correctos para casos ficticios calculados con el motor; caso que no se puede calcular → figura con su motivo; mismo pedido → mismo texto |
| Punta a punta (Web.Tests) | Dado un caso ficticio calculado, cuando el `ProveedorFalso` responde con un número que no salió del motor, entonces la respuesta queda descartada; y con los números del motor, queda controlada |
| Configuración | `asistente.json` en una carpeta temporal: valores por defecto sin archivo, ida y vuelta, archivo roto → valores por defecto sin pisarlo hasta que el abogado guarde |
| Fase externa | Contexto `Local` hacia un externo → lanza; tapado: sin referencias, sin fecha de nacimiento, empleadores con alias, CUIL de la pregunta tapado; permiso de otro contenido → cero pedidos; con permiso → un pedido y una fila con su huella |

**Prueba manual con un modelo real** (fuera del CI, la hace la IA antes del PR 5 y la repite el responsable): instalar Ollama, `ollama pull llama3.2:3b`, cargar los ejemplos ficticios, guardarlos y hacer las preguntas de la tabla de la decisión 1. Anotar cuántas respuestas pasan el control y cuánto tardan.

## Decisión 8 — Plan en PR chicos

Cada PR con `dotnet build` sin advertencias, `dotnet test` y CI en verde, revisión del agente `revisor-de-codigo` y docs al día. Ninguno cambia `src/PrevisionAR.Motor` (diff vacío).

### Fase local (se puede hacer ya)

**PR 1 — Proyecto `Asistente` con el proveedor local, sin pantalla** (tamaño M). Sirve también para la fase 2 del ADR 0014.

- Dado el `.slnx`, cuando se compila, entonces existen `src/PrevisionAR.Asistente` y `tests/PrevisionAR.Asistente.Tests`, el Asistente no tiene `ProjectReference` y la Web lo referencia.
- Dado un `ManejadorHttpFalso` que responde como Ollama, cuando se llama a `Pedir` con dos mensajes, entonces el cuerpo enviado tiene el modelo, los mensajes en orden con roles `user`/`assistant`, `temperature` 0, `seed` y `max_tokens`, y la respuesta trae el texto, el modelo y `prompt_tokens`.
- Dado el servidor apagado, cuando se llama a `Comprobar`, entonces devuelve `SinServidor`; dado un 404 de modelo, entonces `FaltaElModelo` con la lista de instalados; dado JSON roto o tiempo agotado, entonces un mensaje, sin excepción.
- Dada una dirección externa (`192.168.0.10`), cuando se llama a `Pedir` o `Comprobar`, entonces el manejador no recibe ningún pedido y el resultado es `ExternoNoHabilitado`.
- Dados los casos de direcciones del ADR 0014, cuando se evalúa `DireccionesLocales.EsLocal`, entonces da lo esperado en cada uno.
- Dado el código del Asistente, cuando corren los tests de arquitectura, entonces la red aparece solo en `ProveedorCompatibleConOpenAI.cs`, no hay disco, procesos ni reloj, y `Red_FueraDeClienteDeGitHub_NoAparece` de la Web sigue en verde.
- `CLAUDE.md` (estructura y regla 7 con `Web → Asistente` y `Asistente.Tests → Asistente`), `docs/arquitectura.md` y `docs/roadmap-tecnico.md` actualizados.

**PR 2 — Conversación y control de respuestas, sin pantalla** (tamaño M)

- Dados los mismos contexto, conversación y pregunta, cuando se arma el pedido dos veces, entonces los dos son idénticos byte a byte.
- Dada una respuesta del `ProveedorFalso` con un número que no está en lo enviado, cuando se pregunta, entonces el mensaje queda `RespuestaDescartada`, con texto vacío y el número en `NoEncontrados`; con solo números del contexto, `RespuestaControlada`.
- Dada una respuesta que cita `Ley 27.705` o `R004` ausentes del contexto, entonces queda descartada.
- Dada una conversación más larga que el 20 % de la ventana, cuando se arma el pedido, entonces se caen primero los turnos más viejos y nunca entra una respuesta descartada.
- Dada una respuesta con `prompt_tokens` de al menos el 95 % de la ventana, entonces se descarta con el aviso de recorte.
- Dado el texto de las instrucciones, cuando cambia sin subir `InstruccionesDelChat.Version`, entonces falla un test. Verificado con la versión vigente de Ollama: ventana por defecto y forma de cambiarla (decisión 2).

**PR 3 — Contexto armado por la Web, sin pantalla** (tamaño M)

- Dados casos ficticios guardados en una base temporal, cuando se llama a `AbrirActivos`, entonces devuelve todos los activos (no los de la papelera) en una consulta.
- Dados 50 casos ficticios y un presupuesto de 7.000 caracteres, cuando se arma el contexto, entonces no pasa del presupuesto, incluye el caso actual en detalle, el índice completo y los resúmenes más recientes que entren, e informa cuántos quedaron fuera.
- Dada la pregunta "¿qué pasa con Perez?" y un caso con referencia "Pérez", cuando se arma, entonces ese caso entra en detalle; con "C7", el caso 7.
- Dados casos ficticios con y sin superposiciones, cuando se arma el índice, entonces los conteos y las listas coinciden con lo que calculó el motor para cada uno.
- Dado un caso que el motor no puede calcular, entonces figura en el índice con su motivo y el resto sigue.
- `Chat/` en `CodigoPuroDeLaWebTests`; test de `EvaluacionDeDerecho.Evaluar` solo en dos archivos; test de que la respuesta no vuelve al caso.

**PR 4 — Configuración del asistente** (tamaño S)

- Dado que no existe `asistente.json`, cuando se abre "Configuración", entonces se ven la dirección `http://127.0.0.1:11434/v1`, el modelo `llama3.2:3b`, 4.096 tokens y 5 minutos.
- Dado que el abogado cambia el modelo y guarda, cuando cierra y abre el programa, entonces el valor sigue; y reinstalar con ventanas (que reescribe `preferencias.json`) no lo borra.
- Dada una dirección externa, cuando se guarda, entonces se muestra "Externa: todavía no habilitada" y el chat no envía nada.
- Dado Ollama apagado, cuando se toca "Probar conexión", entonces se ve "No se encontró un modelo de IA en esta PC".

**PR 5 — Pantallas del chat** (tamaño M)

- Dado Ollama apagado, cuando se abre "Asistente", entonces se ven las instrucciones de instalación con `ollama pull llama3.2:3b` y el resto del programa funciona.
- Dado un caso en pantalla sin calcular o con cambios después de calcular, cuando se pregunta desde la pantalla de carga, entonces se pide "Toque Calcular antes de preguntar" y no se envía nada.
- Dado un caso calculado, cuando se toca "Explicar este informe", entonces la respuesta aparece con el pie del control y los alias como enlaces, y al imprimir no sale nada del chat.
- Dada una respuesta descartada, entonces se ve el aviso, "Ver por qué" y "Preguntar de nuevo", y nunca el texto descartado.
- Dado que el abogado sale de la página o cierra el programa, cuando vuelve, entonces la conversación ya no está y no quedó nada en la carpeta de datos.
- Guía de uso: sección del asistente (instalar Ollama, qué hace y qué no, límites del control, lentitud en CPU). Licencia y tamaño de `llama3.2:3b` verificados en su ficha oficial; prueba manual de la decisión 7 anotada en el PR.

**Cómo lo prueba el responsable a mano:** instalar Ollama y `ollama pull llama3.2:3b`. Cargar dos ejemplos ficticios, guardarlos con referencias "Prueba 1" y "Prueba 2". Abrir "Prueba 1", Calcular, abrir "Preguntar al asistente" y tocar "Explicar este informe": cada número de la respuesta tiene que estar en el informe. Ir a "Asistente" y preguntar "¿Qué casos cumplen los requisitos?" y "¿Qué pasa con Prueba 2?". Preguntar "¿Y si trabaja dos años más?": tiene que decir que cargue el período y calcule. Apagar Ollama y ver las instrucciones.

### Fase externa (después; comparte piezas con la fase 4 del ADR 0014, la que llegue primero las construye)

**PR 6 — Tapado y permiso, sin pantalla** (tamaño M)

- Dado un contexto para envío externo, cuando se arma, entonces no contiene ninguna referencia, ninguna fecha de nacimiento ni ningún nombre de empleador de los casos incluidos, y la pregunta con un CUIL válido sale con "[dato quitado]".
- Dado un contexto `Local`, cuando se intenta preguntar a un proveedor externo, entonces lanza y no hay pedido HTTP.
- Dado un permiso emitido para otro pedido, entonces no hay pedido HTTP; con el permiso del mismo pedido, uno.
- Dado el punto 2 pendiente sin respuesta, entonces el contexto externo no lleva índice ni resúmenes de la base.

**PR 7 — Confirmación, registro y clave** (tamaño M)

- Dado un proveedor externo habilitado, cuando el abogado pregunta, entonces aparece la confirmación con destino, modelo, casos incluidos, caracteres y texto completo, con "Cancelar" por defecto; al cancelar no hay pedido.
- Dado un envío confirmado, entonces queda una fila en `envios_externos` (esquema versión 2) con fecha, destino, modelo, casos, caracteres y huella, y sin el texto.
- Dada la clave guardada, entonces `asistente.json` no la contiene en claro (en CI, con un cifrador falso; `ProtectedData` solo en Windows).
- Dado un cambio de proveedor, entonces empieza una conversación nueva.
- Guía de uso: la excepción a "no usa internet", como en el ADR 0014.

## Consecuencias

- El abogado puede conversar sobre el caso que tiene en pantalla y sobre todos sus casos guardados, con respuestas que solo repiten números y normas que calculó el programa.
- La regla 5 queda protegida tres veces: el compilador (el Asistente no ve al motor), el control de cada respuesta y que la respuesta nunca vuelve al caso ni al motor (test de arquitectura).
- Se crea el proyecto `PrevisionAR.Asistente` (aprobado en el ADR 0014) antes de la fase 2; esa fase reutiliza el proveedor.
- La fase 5 del ADR 0014 ("explicar el informe") pasa a ser un botón del chat.
- No se agregan paquetes. Ollama y el modelo los instala el abogado; el programa solo les habla en `127.0.0.1`.
- **Límites:** en CPU las respuestas tardan; con muchos casos, el modelo ve el índice y solo una parte de los resúmenes; algunas respuestas útiles se descartan por el control. Todo es opcional: el programa funciona igual sin el asistente.

## Pendiente del responsable

El diseño no depende de estas respuestas: mientras no lleguen, rige lo que dice "Por defecto".

| # | Pregunta | Por qué es suya | Por defecto |
|---|----------|-----------------|-------------|
| 1 | ¿Guardar la conversación en la base, junto con el caso? | Privacidad: otra copia de datos de clientes, más texto de IA guardado. Si dice que sí, va un ADR corto con la tabla, la papelera y el respaldo | **No se guarda**: se pierde al salir de la página o cerrar el programa |
| 2 | Con un proveedor externo, ¿se puede mandar, tapado, el índice y el resumen de **todos** los casos en una misma pregunta? | Privacidad: el ADR 0014 aprobó mandar afuera el material de un caso, no datos de muchos clientes juntos | **No**: afuera va solo el caso actual y los marcados o nombrados, cada uno listado en la confirmación. Solo afecta a la fase externa |
