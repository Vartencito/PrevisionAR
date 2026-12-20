---
description: Analiza material real (PRPA en PDF, fotos censuradas o informes de otro programa) y mide el programa contra él, sin que nada entre al repo salvo un caso dorado aprobado.
argument-hint: <ruta del PDF o de la carpeta de fotos, y qué querés comprobar>
---

Material y objetivo: $ARGUMENTS

El material tiene datos reales de una persona, aunque esté censurado. **Nada de él entra al repositorio, a GitHub ni
a un mensaje de commit**: ni nombres, CUIL, números de beneficio o expediente, fechas de nacimiento, ni sus importes,
ni siquiera de un caso dorado aprobado: sus datos van a la carpeta privada (`docs/conocimiento/casos-dorados.md`). Material de cursos o de terceros
(tesis, apuntes) tampoco se sube: se resume con palabras propias y se cita.

1. **Copia y huellas.** Copiá el material a una carpeta nueva del scratchpad y trabajá sobre la copia. Abrí el archivo
   de huellas `<scratchpad>/huellas.txt` (fuera del repo) y anotá ahí, a medida que los leés, los importes y datos que
   identifican el caso (promedios, sumatorias, PC, PAP, renglones del detalle, nombres que se vean). Es lo que después
   busca `herramientas/buscar_datos_reales.py`.
2. **Leer.** PDF con texto: PdfPig. PDF escaneado: dibujá las páginas a PNG con `Windows.Data.Pdf` desde un script de
   archivo único (`#:property TargetFramework=net10.0-windows10.0.19041.0`). Fotos: miralas una por una; el lector de
   Windows (OCR) sirve para ubicar páginas, pero pierde renglones y desordena columnas: los números se transcriben a
   mano. Clasificá cada página (detalle de ANSES, informe del programa de referencia, anexo) antes de transcribir.
3. **Transcribir con controles.** Pasá a un archivo del scratchpad lo necesario y controlalo con un script, no a ojo:
   - la suma de los renglones contra la sumatoria impresa (al centavo, con los meses que usa ANSES);
   - el coeficiente (actualizado ÷ original), que tiene que ser el mismo dentro de cada período de actualización;
   - los promedios, la PC y la PAP rehechos con las fórmulas de las fichas.
   Un control que no cierra es un error de transcripción hasta que se demuestre lo contrario.
4. **Medir el programa real**, no una copia de su lógica: un test o un script que llama a lo mismo que usa la pantalla
   (`PromedioDeRemuneraciones`, `ControlDelDetalle`, `LecturaDelPrpa.Extraer`). Anotá qué coincide y qué no, y por qué.
5. **Lo que falla** se convierte en una ficha o un cambio de ficha (si es una regla) y en **pruebas con datos
   ficticios** que copian el patrón del error, no el dato real. Lo que la norma no resuelve va a
   `docs/conocimiento/preguntas-previsionalista.md`, sin importes del caso. El programa de referencia no es fuente: si
   difiere de ANSES, se anota como dato, no se copia su criterio.
6. **Caso dorado.** Si el material reproduce algo al centavo, proponele al responsable sumarlo como caso dorado. Solo
   con su "sí" en la conversación: los datos van a un JSON de la carpeta privada (`tests/Compartido/CasosPrivados.cs`),
   el test que lo lee (`[FactConCasoPrivado("cd-NNN")]`) va al repo sin números, y el registro de
   `docs/conocimiento/casos-dorados.md` dice qué regla comprueba, sin importes, fechas ni tiempos.
7. **Antes de cada commit**, `python herramientas/buscar_datos_reales.py --huellas <scratchpad>/huellas.txt` (con
   sin `--permitir`: ni los casos aprobados tienen datos en el repo). Tiene que salir limpio. Lo que muestra son datos
   reales: no se copia a un PR, un issue, un commit ni al informe de un subagente.
8. **Al terminar**, borrá las copias y las salidas con datos del scratchpad (imágenes, texto, transcripciones), salvo
   lo que el responsable pida conservar. Anotá lo aprendido en sus notas de la carpeta de material, no en el repo.
9. En la documentación y el PR, contá el resultado sin datos personales: "120 de 120 meses con el PRPA de CD-001".
