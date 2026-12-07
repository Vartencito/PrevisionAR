# Previsión AR

[![CI](https://github.com/Vartencito/PrevisionAR/actions/workflows/ci.yml/badge.svg)](https://github.com/Vartencito/PrevisionAR/actions/workflows/ci.yml)

**Programa gratuito y de código abierto para abogados previsionalistas de Argentina.**
Corre en su PC con Windows: sus casos nunca salen de su computadora.

> ⚠️ **Versión de prueba.** Es una herramienta de apoyo: no reemplaza su criterio profesional ni la resolución de
> ANSES. Algunas reglas todavía están en revisión con previsionalistas, y el informe lo indica. Verifique el resultado
> antes de usarlo en un caso real.

## Para abogados

### Qué hace hoy

- **Cómputo de servicios** con aportes (años, meses y días), con detección de superposiciones.
- **Requisitos de la PBU** del régimen general (Ley 24.241): edad y años de servicio, con compensación de edad.
- **Aviso de posible régimen diferencial o especial**, según los períodos cargados.
- **Control del detalle del beneficio de ANSES** y del **promedio de las 120 remuneraciones**, para ver si coincide al centavo.
- **Importar la historia laboral** pegando su texto o abriendo el PDF de ANSES (también escaneado).
- **Informe imprimible** que muestra la norma detrás de cada paso.
- **Mis casos**: guardar, organizar y respaldar los casos en su PC, y **exportarlos todos** a Excel o CSV para llevárselos a otro programa (o traerlos de una planilla). Sus casos son suyos: sin encierro.

### Qué todavía no hace

Cálculo completo del haber, moratorias, regímenes especiales, reajustes ni retroactivos. El orden en que se van sumando
está en [la visión del proyecto](docs/vision.md).

### Cómo probarlo

1. Entre a la **[página de versiones](https://github.com/Vartencito/PrevisionAR/releases)** y, en la primera de
   arriba (la más reciente), descargue el instalador `PrevisionAR-vX.Y.Z-instalador-windows.exe`.
2. Al abrirlo, Windows puede mostrar **"Windows protegió su PC"**, porque el programa todavía no tiene firma digital
   (está en trámite: ver la [política de firma](docs/politica-de-firma.md)). Toque **Más información** → **Ejecutar de todas formas**.
3. Siga la **[guía de uso](docs/guia-de-uso.md)**. Trae un caso de ejemplo paso a paso que lleva unos 15 minutos.

Requisitos: Windows 10 u 11. No necesita internet para funcionar.

### Privacidad

- **Sus casos quedan en su PC.** No hay servidores propios ni cuentas, y nada se usa para entrenar modelos de IA.
- El programa usa internet **solo** para buscar actualizaciones (se puede desactivar) y cuando usted toca **Enviar**
  en "Reportar un problema", y en ese caso envía solo lo que ve en pantalla.
- La lectura de PDF escaneados se hace en su PC. Solo si usted configura un proveedor en internet se envían las
  imágenes, y siempre con su permiso en cada envío.
- Detalle completo en la [sección 2 de la guía](docs/guia-de-uso.md#2-privacidad-y-seguridad).

### Opiniones y errores

Dentro del programa, **Reportar un problema** le llega directo al responsable del proyecto. Se lee todo. Por favor,
**no envíe datos reales de clientes**: use datos inventados o tapados.

## Cómo se hacen las reglas

- **Cada regla sale de una norma oficial** (InfoLEG, Boletín Oficial, ANSES) y tiene su ficha con la fuente, la
  vigencia y los casos de prueba en [`docs/normativa/`](docs/normativa/).
- **La validan abogados.** Una regla se da por buena con dos previsionalistas, o con uno más un caso real cuyo cómputo
  de ANSES coincida. Mientras tanto, el informe la marca "en revisión".
- **La IA ayuda a programar, pero no decide ni calcula.** Los cálculos los hace un motor determinístico (mismos datos,
  mismo resultado). La IA solo puede leer documentos y proponer datos, que usted revisa.

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org)
(postulación en trámite). Qué se firma, quién aprueba cada firma y la política de privacidad:
[`docs/politica-de-firma.md`](docs/politica-de-firma.md).

## Principios

- **Gratis y libre.** Dominio público ([Unlicense](LICENSE)): cualquiera puede usarlo, revisarlo y mejorarlo.
- **Local y privado.** Corre en la PC del abogado. Los expedientes quedan en su máquina.
- **Auditable.** Cada resultado indica qué regla lo produjo y con qué norma.

## Para desarrolladores

Requisitos: .NET SDK 10 (Visual Studio 2026 o la línea de comandos `dotnet`).

```
dotnet build
dotnet test
dotnet run --project src/PrevisionAR.Web
```

```
src/
  PrevisionAR.Motor/        Reglas y cálculos (sin dependencias, determinístico)
  PrevisionAR.Web/          Interfaz Blazor que corre localmente
  PrevisionAR.Asistente/    Asistente de IA opcional (modelo local) y control de sus respuestas
tests/                      Pruebas xUnit de cada proyecto
docs/
  vision.md                 Visión, alcance y etapas
  arquitectura.md           Mapa, principios y buenas prácticas
  decisiones/               Registro de decisiones (ADR)
  normativa/                Fichas de reglas previsionales con su fuente
```

Avance y próximos pasos: [`docs/estado-del-proyecto.md`](docs/estado-del-proyecto.md) ·
Plan: [`docs/plan-del-proyecto.md`](docs/plan-del-proyecto.md) ·
Contexto para asistentes de IA: [`CLAUDE.md`](CLAUDE.md).
