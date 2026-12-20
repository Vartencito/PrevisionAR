## Qué cambia

<!-- En lenguaje del abogado y del responsable: qué puede hacer ahora el programa o qué se corrigió. -->

Closes #

## Evidencia

<!-- Norma leída en la fuente oficial, casos rehechos a mano, caso dorado que coincide, mediciones de pantalla. -->

## Checklist

- [ ] Hay ficha y la ficha dice lo mismo que el código (criterios y casos con su test `// Criterio N`, `// Caso N`)
- [ ] `dotnet build` sin advertencias y `dotnet test` en verde
- [ ] Revisión del agente `revisor-de-codigo` sin bloqueantes
- [ ] Sin datos reales: si se usó material real, `python herramientas/buscar_datos_reales.py --huellas <archivo>` sale limpio
- [ ] Si cambió una pantalla: `/revisar-experiencia` con números de antes y después
- [ ] Documentación al día: ficha, `docs/vision.md`, guía de uso, preguntas para el abogado
- [ ] Pasos para probarlo a mano
