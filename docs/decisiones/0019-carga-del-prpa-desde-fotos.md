# 0019 — Carga de las 120 remuneraciones desde las fotos del PRPA

- **Estado:** Propuesta. **Espera la decisión del responsable** (privacidad, IA y dependencias: requieren su "sí", CLAUDE.md)
- **Fecha:** 2026-12-06
- **Relacionados:** issue #90, ficha R009 (#86), ADR 0014 y 0017 (asistente de IA local con Ollama), ADR 0012 (todo queda en la PC)

## Contexto

Pedido del responsable: que el abogado no cargue a mano las 120 remuneraciones del PRPA. Las lee el programa, el abogado las revisa y corrige, y recién ahí se calcula.

Lo que se aprendió con un PRPA real anonimizado (06/12/2026; los datos no están en el repo y se borraron después de cada prueba):

- **Llega como fotos** (escaneado con el celular y armado como PDF). No trae texto: la lectura directa del PDF (PdfPig, como el PDF de Mi ANSES) **no sirve**.
- Cada mes es una línea con formato fijo: año, fecha desde, fecha hasta, cantidad de meses, moneda, importe original e importe actualizado. Desde la v0.3.0 el programa ya lee esas líneas pegadas como texto (R009, criterio 9).
- **Hay un control automático:** el detalle del beneficio trae la "Sumatoria de Remuneraciones". Si un número se lee mal, la suma no cierra y el programa lo avisa (R009, criterio 10). Así un error de lectura no puede pasar inadvertido.

### Disparadores de `docs/arquitectura.md`

| Disparador | ¿Se cumple? | Por qué |
|---|---|---|
| IA | **Según la opción** | B y C usan un modelo de visión |
| Privacidad y manejo de datos | **Sí en C** | Las fotos del PRPA salen de la PC |
| Dependencias nuevas | **Según la opción** | A usa lo que trae Windows; B, un modelo más en Ollama; C, un servicio externo |
| Motor | No | El motor no cambia: la lectura solo produce el texto que hoy se pega a mano (regla 5) |

## Prueba hecha (mismas 4 páginas de remuneraciones)

| Lector | Dónde corre | Líneas completas y correctas de 120 |
|---|---|---|
| Lector de texto de Windows (`Windows.Media.Ocr`, español) | En la PC, sin internet | **71** (60 %). Peor en la hoja más torcida; agrandar la imagen no mejoró (64 con ×2, 53 con ×3) |
| Modelo de visión grande en la nube (la IA de desarrollo, con la imagen) | Fuera de la PC | **120** (100 %): la suma coincidió con la de ANSES y el promedio, al centavo (con el tope, ver R009) |
| Modelo de visión local en Ollama | En la PC | **No probado:** hay que descargar un modelo de unos 6 GB |

## Opciones

| Opción | Calidad | Privacidad | Costo y peso | Contras |
|---|---|---|---|---|
| **A. Lector de Windows** | ~60 % de las líneas; el resto se completa a mano, marcado | Todo en la PC | Gratis, ya viene en Windows 10/11, sin paquetes NuGet | El abogado igual tipea ~50 líneas. Necesita el idioma español de Windows instalado. El proyecto Web pasa a apuntar a Windows (`net10.0-windows10.0.x`) |
| **B. Modelo de visión local (Ollama)** | Probablemente bastante mejor que A (**a medir**) | Todo en la PC | Gratis; descarga de ~6 GB y lento sin placa de video | PC del abogado con 16 GB de RAM o más. Hay que probarlo antes de decidir |
| **C. Modelo de visión en la nube** | La mejor medida (120/120) | **Las fotos salen de la PC** (aunque estén censuradas) | Pago por uso y una clave de un proveedor | Rompe "todo queda en la PC": tendría que ser opcional, con aviso y consentimiento en cada uso, como el envío de reportes (ADR 0018) |

En todas: el resultado va al mismo cuadro de texto de hoy, el abogado lo revisa, las líneas incompletas se marcan y la sumatoria de ANSES controla que no falte ni sobre nada.

## Propuesta de la IA

1. **Ahora, A como primer paso**: es gratis, local y sin dependencias nuevas, y ya ahorra más de la mitad del tipeo. Las líneas que no se lean completas quedan marcadas para corregir.
2. **En paralelo, medir B** con el mismo PRPA (requiere el "sí" para descargar el modelo de ~6 GB en esta PC). Si lee casi todo, reemplaza o complementa a A.
3. **C solo si el responsable lo decide** por privacidad, y siempre opcional.

## Decisiones que necesita el responsable

1. ¿Se avanza con A (lector de Windows)?
2. ¿Se descarga un modelo de visión local de ~6 GB en esta PC para medir B?
3. ¿Se descarta C (nube), o se deja como opción con consentimiento?
