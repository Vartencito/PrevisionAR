# Normativa

Cada regla que use el motor tiene una ficha en esta carpeta. Sin ficha, no se implementa. Se crea con `/nueva-ficha`
y se programa con `/implementar-ficha`.

## Ciclo de una ficha

| Estado | Quién lo pone | Qué significa |
|--------|---------------|---------------|
| Investigación | La IA, mientras espera respuestas del abogado | Como máximo dos fichas a la vez (CLAUDE.md, límite de investigación) |
| Borrador | La IA, al escribirla | Investigada, con criterios y casos; falta revisarla |
| Borrador revisado (ADR 0010) | La IA, con la evidencia del ADR 0010 | Normas leídas en la fuente oficial y casos rehechos a mano; puede programarse. Sus puntos **A VALIDAR** siguen abiertos |
| … — **implementada** el AAAA-MM-DD | La IA, al programarla | Agrega las rutas de código y tests. Activa el test de trazabilidad: cada caso y criterio necesita su test |
| Validada | Solo con dos abogados, o un abogado y un caso dorado que coincida | La IA nunca la pone. Cambiarla pide el "sí" del responsable |

Cuando una regla cambia después de implementada, la ficha dice qué cambió y por qué ("Cambio del AAAA-MM-DD"), con
la evidencia (norma, caso dorado o respuesta del abogado), y los casos se ajustan antes que el código.

## Plantilla de ficha

Copiar en un archivo nuevo, por ejemplo `R023-tema-de-la-regla.md`. Las secciones con *(si hay)* se borran si no
aplican. El título después de "R023 — " tiene que ser igual al de `CatalogoDeFichas.cs` (lo controla un test).

```markdown
# R023 — Nombre de la regla

- **Estado:** Borrador
- **Validada por:** (pendiente: responsable del proyecto y previsionalista)
- **Depende de:** (otras fichas, si hay)
- **Fecha de consulta de las fuentes:** AAAA-MM-DD
- **Issue:** [#N](https://github.com/Vartencito/PrevisionAR/issues/N)

## Para qué sirve
Qué problema del abogado resuelve, en dos o tres líneas.

## Norma y fuente
| Norma | Qué dice (con palabras propias, citas de menos de 15 palabras) |
|-------|------------------------------------------------------------------|
| Ley N, art. X ([fuente oficial](link)) | ... |

## Vigencia
Desde / hasta, y qué norma la modificó.

## Excepciones (fuera de esta ficha)
Casos donde no aplica o aplica distinto, y qué ficha los cubre.

## Enunciado
Qué hace el programa, en pasos numerados y lenguaje claro.

## Criterios de aceptación
1. Dado ..., cuando ..., entonces ...

## Casos de prueba
Datos ficticios, armados para cada criterio y rehechos a mano. Un caso dorado no se copia acá: se cita por su código.

| # | Entrada | Resultado esperado | Criterio |
|---|---------|--------------------|----------|
| 1 | ... | ... | 1 |

## Convenciones propuestas (A VALIDAR) *(si hay)*
Lo que la norma no resuelve: la propuesta, su respaldo y el código de la pregunta en
`docs/conocimiento/preguntas-previsionalista.md`. En el código, aisladas y comentadas con ese código.

## Pendiente *(si hay)*
Lo que queda para otra ficha o PR, con su issue.
```

En los tests, cada caso lleva `// Caso N` y cada criterio `// Criterio N`, dentro de una clase cuyo resumen nombra la
ficha ("ficha R023"). Sin eso, el test de trazabilidad falla en cuanto la ficha dice "implementada".
