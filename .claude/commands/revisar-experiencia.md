---
description: Mide una pantalla o un informe impreso contra los límites de docs/experiencia-de-uso.md y pide el rediseño al agente disenador-ux-ui, con números de antes y después.
---

Pantalla o informe a revisar (si está vacío, "Control del detalle del beneficio", el haber caja): $ARGUMENTS

Objetivo: que el abogado, que repite esta tarea con cada cliente, vea el resultado sin buscarlo y llegue a cualquier
detalle con un clic. Leé `docs/experiencia-de-uso.md` antes de empezar: ahí están los principios y los límites
P1 a P6 (pantalla) e I1 a I6 (PDF).

1. **Copia de prueba.** Publicá el programa en el scratchpad (`dotnet publish src/PrevisionAR.Web -c Release -r win-x64
   --self-contained true -p:PublishSingleFile=true -o <scratchpad>/pub`) y abrilo con `--urls http://127.0.0.1:5099
   --AbrirNavegador=false --CarpetaDeDatos <scratchpad>/datos-prueba`. Nunca uses la copia ni los casos del abogado.
2. **Datos.** Cargá el caso ficticio de `docs/guia-de-uso.md` (sección 6, Parte 2, pasos 2 a 6) o pegá las 120 líneas
   de un PRPA ficticio (por ejemplo, el de la sección 12 de la guía). Nunca datos reales en capturas que se suban.
3. **Medir la pantalla.** En el navegador del programa, `resize_window` a 1366 × 768, calculá todo, cerrá lo
   desplegable y ejecutá `herramientas/medir_pantalla.js` con la herramienta de JavaScript. Repetí en 1920 × 1080.
   Sacá una captura de la primera pantalla después de calcular. Anotá cada límite: cumple o no, con el número.
4. **Medir el PDF.** Imprimí el informe como PDF (o pedí al responsable el último que imprimió) y corré
   `powershell -File herramientas/contar_paginas_pdf.ps1 -Pdf <pdf> -Imagenes <scratchpad>/hojas`. Mirá las hojas y
   anotá I1 a I6.
5. **Recorrido del abogado.** Contá desplazamientos y clics para: ver si coincide con ANSES; encontrar el mes con tope
   de 04/2016; ver la PC y la PAP de 11/2026; empezar el reajuste; imprimir. Eso va en la tabla de antes.
6. **Propuesta.** Pasale al agente `disenador-ux-ui` las mediciones, la captura y los recorridos, y pedile un
   rediseño que cumpla los límites sin tocar la lógica ni los textos jurídicos. Si hace falta un cambio en `@code`
   (por ejemplo, pestañas con estado o el foco después de calcular), lo programás vos, con su test.
7. **Después del cambio** repetí 3 a 5 y dejá en el PR la tabla de antes y después (límite, antes, después).
   Si un límite no se puede cumplir, explicá por qué y proponé cambiarlo en `docs/experiencia-de-uso.md`.
8. Indicale al responsable cómo probarlo a mano: qué pantalla abrir, qué tocar y qué tiene que ver.
