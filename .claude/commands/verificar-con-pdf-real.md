---
description: Mide el programa contra un PDF real (PRPA, historia laboral o informe de otro programa) sin que nada del PDF entre al repo.
argument-hint: <ruta del PDF y qué querés comprobar>
---

PDF y objetivo: $ARGUMENTS

El PDF tiene datos reales de una persona. **Nada de él entra al repositorio, a GitHub ni a un mensaje de commit**: ni
nombres, CUIL, números de beneficio o expediente, ni sus importes, salvo que ya estén en un caso dorado anonimizado
aprobado (`docs/conocimiento/casos-dorados.md`, por ejemplo CD-001).

1. Copiá el PDF a una carpeta nueva del scratchpad. Trabajá siempre sobre la copia.
2. Mirá si tiene texto (PdfPig) o es escaneado. Para verlo, dibujá las páginas a PNG con `Windows.Data.Pdf` desde un
   script de archivo único (`#:property TargetFramework=net10.0-windows10.0.19041.0`) y leé las imágenes.
3. Medí el programa real, no una copia de su lógica: un script del scratchpad que referencia `src/PrevisionAR.Web` y
   llama a lo mismo que usa la pantalla (por ejemplo, `LectorDeDocumentos` + `LecturaDelPrpa.Extraer`). Anotá el tiempo,
   cuántos datos salieron bien y cuáles fallaron, y por qué.
4. Compará contra la verdad (un caso dorado del repo, o el propio PDF leído a mano) con un script, no a ojo.
5. Lo que falla se convierte en **pruebas con datos ficticios** que copian el patrón del error (por ejemplo, "fecha con
   coma"), no el dato real. Después se arregla el código hasta que pasen y se vuelve a medir.
6. Al terminar, borrá las copias y las salidas del scratchpad (imágenes, texto, listas de meses). Dejá los scripts si no
   tienen datos. Recordale al responsable que el original sigue en su carpeta y que lo borre cuando no lo necesite.
7. En la documentación y el PR, contá el resultado sin datos personales: "120 de 120 meses con el PRPA de CD-001".
