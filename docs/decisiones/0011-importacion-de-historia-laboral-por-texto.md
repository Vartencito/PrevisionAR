# 0011 — Importar la historia laboral pegando su texto (propuesta + revisión humana)

- **Estado:** Aceptada el 2026-12-05 por la IA (ADR 0010), a pedido del responsable
- **Fecha:** 2026-12-05
- **Issue:** #55

## Contexto

El responsable pidió copiar funciones de los programas comerciales (`docs/conocimiento/programas-de-referencia.md`). La primera es importar la historia laboral de Mi ANSES, como hace BlueCorp, para no cargar a mano decenas de períodos.

Problemas:

- **No tenemos una muestra real** del formato (pregunta 10 al abogado). Las notas periodísticas dicen que el informe trae, por cada trabajo, empleador, CUIT y fechas, pero no hay un modelo oficial.
- La IA no puede decidir reglas jurídicas (regla 5). Lo que se importe lo tiene que validar un humano.
- Leer PDF exige un paquete externo, y sin una muestra no se puede saber si alcanza.

## Opciones

| Opción | Pros | Contras |
|--------|------|---------|
| **A. Pegar el texto (o abrir .txt/.html) y proponer períodos, que el abogado acepta** (elegida) | Sin dependencias nuevas. Tolera formatos distintos: busca fechas, CUIT y nombres, no columnas fijas. Se prueba con datos ficticios | El abogado tiene que copiar el texto del PDF. Puede proponer mal un período raro, aunque lo dudoso se informa |
| B. Leer el PDF con un paquete (por ejemplo, PdfPig) | Un clic menos | Dependencia nueva. Sin una muestra, igual habría que adivinar el formato |
| C. Esperar la muestra del abogado | Formato exacto | Frena una función pedida |

## Decisión

Opción A.

- Código puro en `PrevisionAR.Web/Importacion` (`ImportadorDeHistoriaLaboral`), controlado por `CodigoPuroDeLaWebTests`. No es lógica jurídica: solo reconoce fechas dd/mm/aaaa o mm/aaaa, CUIT y texto. Por eso vive en la Web y no en el Motor.
- Produce **períodos propuestos**, con observaciones para revisar (sin fecha de fin, monotributo, casas particulares, meses sueltos agrupados), y la lista de líneas que no pudo leer, con su número.
- La tabla de carga no cambia hasta que el abogado toca "Agregar a la tabla" o "Reemplazar la tabla".
- Lo importado entra como "Con aportes", porque es lo que registra ANSES. El abogado puede cambiarlo.
- **A VALIDAR:** el formato real de Mi ANSES (pregunta 10). Además, un mes declarado se toma completo y todo entra "con aportes" (pregunta 46).
- **Ante la duda, se informa y no se propone** (ajustes de la revisión): una fecha sola sin empleador o con rótulo de encabezado (nacimiento, emisión) va a "líneas no leídas"; las fechas en otro formato (aaaa-mm-dd, dd/mm/aa, "ene 2010") también; solo "autónomo/s" o "monotributo" como palabra entera marcan autónomo ("Ciudad Autónoma" no); un número de 11 dígitos es CUIT solo si su dígito verificador es correcto. El archivo se lee en UTF-8 o, si no lo es o el HTML lo declara, en Latin-1.
- Blazor recibe hasta 1 MB por mensaje (`MaximumReceiveMessageSize` en `Program.cs`) para que entre un texto largo pegado. Es seguro porque la app solo atiende a esta PC (ADR 0009).

## Consecuencias

- Cuando llegue una muestra real, se agrega como test con datos tapados y se ajusta la lectura.
- Leer PDF directamente se reevalúa con esa muestra (opción B), con su propio ADR por ser una dependencia nueva.
- El disparador "Validación que junte todos los errores" (`docs/arquitectura.md`) queda cubierto **para la importación**: el importador junta todos los problemas línea por línea. El Motor no cambia: los períodos propuestos ya tienen fechas válidas y ordenadas.
- La "importación con IA" de la etapa 2 sigue aparte. Esta función no usa IA.

## Actualización (2026-12-05): formato real del PDF de ANSES (issue #75)

Llegó la primera muestra real, aportada por el responsable: un PDF "TODA LA HISTORIA LABORAL". **No se sube al repo** (regla 6). La lectura genérica proponía cada trabajo dos veces (resumen y aportes), con la superposición falsa que eso arma. También armaba un período con el encabezado, leía mal "Relación laboral" y tomaba meses completos.

- `Importacion/FormatoDeAnses` reconoce el PDF por sus títulos ("Relación laboral" y "Aportes en relación de dependencia") y lee cada sección por lo que es. Cualquier otro texto sigue con la lectura genérica. No es un proyecto ni una dependencia nueva: es código puro, en la misma carpeta y bajo el mismo test de arquitectura.
- Un período por tramo de meses consecutivos con aportes del mismo CUIT. El nombre sale del resumen. El alta y la baja de "Relación laboral" dan el día exacto del primer y del último mes; si no caen en esos meses, se toma el mes completo y se avisa. Las filas con la misma alta se juntan en una relación. "Sigue trabajando" solo si la relación más reciente del último tramo no tiene baja: una relación vieja sin baja no deja abierta una nueva que ya terminó. Un alta o una baja que no fue límite de un período se avisa en ese período, o como renglón no leído si cae en un mes sin aportes. Un hueco sin aportes corta el período, con aviso. **A VALIDAR** (preguntas 10 y 46).
- **Ante la duda, se informa:** las secciones que todavía no se leen (antes de 07/94, autónomos, monotributo, casas particulares, etc.) no se ignoran. Si tienen datos, cada renglón va a "líneas no leídas" con el nombre de la sección.
- Los tests (`FormatoDeAnsesTests`) usan una plantilla **ficticia** con el mismo formato de renglones que entrega `LectorDePdf`.
