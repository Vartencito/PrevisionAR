# 0021 — Firma digital del instalador (cartel "Windows protegió su PC")

- **Estado:** Propuesta. Espera la decisión del responsable: se trata del modelo de publicación, de su identidad y de una cuenta en un servicio externo
- **Fecha:** 2026-12-06
- **Modifica (si se acepta):** ADR 0009 y 0013 (cómo se arma y publica la versión), `.github/workflows/release.yml`
- **Relacionados:** ADR 0015 (actualizaciones automáticas: comprueban la huella publicada)

## Contexto

Al abrir el instalador, Windows muestra **"Windows protegió su PC"** (Microsoft Defender SmartScreen). El abogado tiene
que tocar "Más información" → "Ejecutar de todas formas". Para alguien no técnico parece un virus, y es el primer
contacto con el programa. El responsable pidió sacarlo antes de difundir el programa entre abogados.

Así funciona SmartScreen hoy:

- **Advierte por falta de reputación, no por falta de firma.** Un programa nuevo o poco descargado muestra el cartel.
- **Sin firma**, la reputación se gana por archivo: cada versión nueva es un archivo nuevo y vuelve a empezar de cero.
  Por eso el cartel no desaparece nunca del todo.
- **Con firma**, la reputación se acumula a nombre del firmante. Las versiones nuevas la heredan, y después de un
  tiempo de descargas sin problemas el cartel deja de aparecer.
- **Ninguna opción lo saca al instante.** Desde 2024, ni los certificados EV (los caros) saltean SmartScreen: Microsoft
  los trata igual que a los comunes. El primer período con firma puede seguir mostrando el cartel hasta ganar reputación.

## Opciones evaluadas

| Opción | Costo | ¿Se puede? | Qué ve el abogado como editor | Veredicto |
|---|---|---|---|---|
| A. **SignPath Foundation** (firma gratis para software libre) | Gratis | Hay que postularse y que lo aprueben. Pide licencia aprobada por OSI (la Unlicense lo es), código público, armado automático en GitHub Actions (ya lo tenemos) y doble factor en GitHub y SignPath | "SignPath Foundation" | **Recomendada** |
| B. **Azure Artifact Signing** (Microsoft) | ~USD 10 por mes | **No**: para personas, solo en EE. UU. y Canadá | — | Descartada por ahora |
| C. **Certificado OV propio** (por ejemplo, Certum para código abierto) | Unos EUR 50 a 100 por año, más validar la identidad | Sí, como persona | El nombre del responsable | Alternativa si A no aprueba |
| D. **Certificado EV** | Más de USD 400 por año | Sí | El nombre del responsable | Descartada: ya no da ventaja contra SmartScreen |
| E. **No firmar** y explicar el cartel | Gratis | Sí | "Editor desconocido" | Es lo de hoy: la guía y el README lo explican |

## Decisión propuesta

1. **Postularse a SignPath Foundation** (opción A). Lo hace el responsable con su cuenta de GitHub, porque implica
   aceptar condiciones y crear una cuenta. La IA prepara todo lo demás.
2. Publicar la **política de firma** que pide el programa: `docs/politica-de-firma.md`.
3. Cuando lo aprueben, la IA suma a `release.yml` el paso de firma del instalador y de `PrevisionAR.Web.exe`, antes
   de calcular las huellas de `SHA256SUMS.txt`. Las huellas tienen que ser las del archivo firmado, porque son las que
   comprueban las actualizaciones automáticas (ADR 0015).
4. Mientras tanto, y después también: la guía (sección 3) y el README siguen explicando el cartel. Cada versión
   publicada se puede enviar a Microsoft como "falso positivo" para análisis
   (<https://www.microsoft.com/wdsi/filesubmission>), lo que a veces acelera la reputación del archivo.
5. Si SignPath no lo aprueba, se evalúa la opción C con un certificado a nombre del responsable.

## Consecuencias

- Con firma, Windows muestra un editor verificado en vez de "Editor desconocido", y la reputación se acumula entre
  versiones: el cartel se vuelve cada vez menos frecuente hasta desaparecer.
- El editor que figura es "SignPath Foundation", no el nombre del responsable: es la condición del programa gratuito.
- Cada versión firmada pasa por SignPath. Si el servicio no responde, la versión se demora; el armado sin firmar
  sigue disponible como respaldo.
- No cambia nada del programa ni de los datos de los abogados: solo cómo se publica.
