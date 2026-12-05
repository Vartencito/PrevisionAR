# 0010 — Revisiones del responsable delegadas en la IA, con evidencia verificable

- **Estado:** Aceptada el 2026-12-05 por el responsable
- **Fecha:** 2026-12-05

## Contexto

Hasta ahora, cada ficha, ADR y cambio de arquitectura esperaba la revisión del responsable ("Requiere aprobación del responsable" en `CLAUDE.md`). Eso dejaba trabajo detenido aunque no hiciera falta ni el responsable ni el abogado.

El 2026-12-05 el responsable pidió, con sus palabras: *"quiero que en lugar de mi revisión, vos hagas todas las revisiones con evidencia de respaldo, aprobá todo si lo notás aprobable. Crea los PRs y automatizá todo en base a evidencia verificable. Avanzá con todo lo que se pueda que no requiera de mí o el abogado."*

## Decisión

La IA hace las revisiones que antes esperaban al responsable y aprueba lo que considere aprobable, **solo con evidencia verificable** y dejando esa evidencia escrita.

### Qué puede aprobar la IA

- Fichas en borrador: pasan a "revisada", con sus puntos **A VALIDAR** todavía pendientes del previsionalista.
- ADR de arquitectura propuestos por la IA.
- Pull requests propios: los mergea cuando se cumplen todas las condiciones de abajo.

### Qué evidencia hace falta

Cada aprobación anota la evidencia en el documento aprobado (ficha o ADR) o en el PR:

1. **Normas:** cada norma citada fue leída en una fuente oficial (argentina.gob.ar, InfoLEG, Boletín Oficial, biblioteca de ARCA, ANSES), con link. Un fragmento de buscador no alcanza.
2. **Casos de prueba:** cuentas rehechas a mano o con un script, y coinciden con lo que dice la ficha. Si hay un caso dorado, coincide con lo que liquidó ANSES.
3. **Código:** `dotnet build` sin advertencias y `dotnet test` en verde, local y en el CI de GitHub, más la revisión del agente `revisor-de-codigo` sin observaciones bloqueantes.

Sin esa evidencia no se aprueba. El punto queda pendiente y se avisa al responsable.

### Qué sigue sin cambiar

- **"Validada" sigue pidiendo a los abogados:** dos abogados, o uno más un caso dorado que coincida. La IA nunca marca una regla como Validada ni responde preguntas del previsionalista.
- **Reglas 1 a 7 de `CLAUDE.md`:** no se inventa normativa, sin ficha no hay código, motor sin dependencias, etc.
- **Visión, licencia, privacidad y manejo de datos:** quedan con el responsable, porque no se resuelven con evidencia técnica. Igual con el alcance de una ficha cuando depende de qué quieren los abogados (por ejemplo, el alcance de R004).
- **Permisos:** la IA no edita `.claude/settings.json` ni ninguna configuración de permisos.

### Cómo se trabaja

- Cada tarea va en su propio PR contra `main`, chico y con "Closes #N" cuando la termina.
- La IA mergea el PR cuando el CI está en verde y el revisor no dejó observaciones bloqueantes.
- Al cerrar la sesión, la IA informa qué aprobó, con qué evidencia y qué quedó pendiente.

## Consecuencias

- El trabajo que no depende del abogado avanza sin esperar.
- El responsable puede auditar cualquier aprobación: la evidencia está en el documento o en el PR.
- **Riesgo:** una aprobación equivocada de la IA puede entrar al código. Lo mitigan los tests de cuatro capas (ADR 0004), la revisión de un agente distinto y que nada pasa a "Validada" sin abogados.
- El responsable puede revocar o acotar esta delegación en cualquier momento. Alcanza con decirlo, y se actualiza este ADR.
