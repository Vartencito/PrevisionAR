---
description: Cierra la sesión dejando todo verificado, subido y con los próximos pasos claros para el responsable.
---

1. `dotnet build` y `dotnet test`. Si algo falla, arreglalo o avisá; no cierres con el CI en rojo.
2. Si hubo cambios de código sin revisar, pedí revisión al agente `revisor-de-codigo` y aplicá lo que corresponda.
   Si en la sesión se trabajó con material real (PRPA, fotos, informes), corré
   `python herramientas/buscar_datos_reales.py --huellas <scratchpad>/huellas.txt` sobre cada rama antes del push.
3. Commits chicos en español, con "Closes #N" en los que terminan una tarea (GitHub solo reconoce la palabra en inglés). `git push`. Si no hay `gh`, verificá con la API pública que el issue se haya cerrado.
4. `python herramientas/estado_del_proyecto.py` (usa `gh` si está; si no, la API pública), commit y push del estado.
5. **Nada colgado:** `gh pr list --state open` (los PR de datos automáticos se revisan y mergean; los propios se
   terminan o se explica por qué quedan), las sesiones paralelas que se iniciaron terminaron con su PR mergeado o
   anotado, y si main tiene cambios que el abogado ve y no están publicados, preguntale al responsable si publica
   (`/publicar-version`).
6. Si se procesaron reportes (`/procesar-reportes`), listá cuáles, los issues abiertos y las respuestas que el responsable todavía tiene que enviar. El texto de los reportes no se guarda en el repo.
7. Si apareció trabajo nuevo, creá el issue con versión, tamaño y tipo (o listalo para el responsable si no hay `gh`).
8. Cerrá con un resumen para el responsable, en este orden:
   - **Qué quedó hecho** (con links a issues o archivos).
   - **Qué tenés que hacer vos**: decisiones pendientes y preguntas para el abogado.
   - **Cómo probarlo a mano**: pasos concretos.
