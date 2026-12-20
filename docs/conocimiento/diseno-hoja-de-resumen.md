# Diseño de la "Hoja de resumen del caso" (informe impreso, ADR 0024 ajuste 4)

Agente `disenador-ux-ui`, 2026-12-12. Toma el formato del informe "Ajuste" del programa de referencia
(`informes-de-referencia-reajuste.md`, sección 3): una carilla con los parámetros elegidos y una frase por resultado que
cita el cuadro de donde sale el número. Se copia la forma, no textos ni marcas. **La hoja no calcula nada:** solo repite
números que ya devolvió el motor en los bloques de abajo (R007 a R016). Si un número no lo da el motor, la frase no va.

## 1. Dónde va y cómo se numeran los anexos

- **Primera hoja impresa.** Un `article.informe.hoja-de-resumen` (`aria-labelledby="titulo-resumen"`) en
  `ControlDelDetalle.razor`, **arriba de todos los informes** y debajo del `div.solo-pantalla` de carga. En pantalla se
  ve igual, como "Resumen", así el abogado lo revisa antes de imprimir. Aparece en cuanto hay al menos un anexo.
- **Anexos numerados en romano, solo los calculados**, en el orden en que se imprimen:

| Orden | Bloque (componente) | Aparece si |
|---|---|---|
| 1 | Control del detalle (R007) | se tocó "Controlar" |
| 2 | Promedio de las 120 remuneraciones (R009/R011) | hay promedio |
| 3 | Haber al pago y movilidad (R012/R013) | hay haber calculado |
| 4 | Reajuste de las 120 remuneraciones (R014) | hay reajuste |
| 5 | Haber reclamado y diferencias, con intereses (R015/R016) | hay diferencias |

  La numeración se adapta: sin control del detalle, el promedio es el "Anexo I". Una sola función de la página arma la
  lista de anexos presentes y le pasa a cada componente su número (`[Parameter] string? Anexo`), para que el título del
  anexo y la cita de la hoja salgan del mismo dato y nunca se contradigan.
- **Título de cada anexo:** el `h2` actual con el prefijo: "Anexo II – Promedio de las 120 remuneraciones
  actualizadas". El `p` del encabezado no cambia. Los intereses (R016) van dentro del anexo de diferencias: se citan
  como "Anexo V, cuadro Intereses mes a mes".

## 2. Contenido (de arriba hacia abajo)

**Encabezado** (`header`): `h2#titulo-resumen` **Resumen del caso**. `p`: "Solicitud del [fecha del caso privado] · Previsión AR
versión 0.5.0 · Valores oficiales al 11/2026". Debajo, `p.aviso`: "Versión de prueba con criterios a validar.
Herramienta de apoyo: no reemplaza el criterio profesional. Use datos ficticios hasta que el abogado lo valide."

**Referencia del caso (opcional).** `label` "Carátula o referencia (opcional, no se guarda):" + `input type="text"`
(`maxlength="120"`), dentro de la hoja. **Solo en pantalla para imprimir: no se guarda en la base de casos, no va al
registro de actividad ni al reporte de problemas** (no suma datos personales nuevos al programa). Al imprimir, el campo
se oculta (`.solo-pantalla`) y se imprime su texto en un `p.referencia-del-caso` en negrita; si está vacío, se imprime
"Referencia: ______________________" para completar a mano. Se pierde al salir de la pantalla (nota debajo del campo).

**Parámetros elegidos** (`section`, `h3` "Parámetros elegidos por el abogado"): `table.tabla.cuadro-del-mes` de dos
columnas (`th scope="row"` / valor). Cada fila solo si el anexo correspondiente está calculado; el valor se copia del
encabezado de ese anexo, con el mismo texto:

| Fila | Valor (ejemplo CD-001) | Sale de |
|---|---|---|
| Tope a la remuneración actualizada (promedio de ANSES) | $ X — cita del valor oficial, o "sin tope" | Promedio |
| Índices del reajuste | "ISBIC hasta 02/2009; movilidad de 03/2009 a 12/2019; RIPTE de 12/2019 a 01/2026 (mes de adquisición)" | Reajuste |
| Corte de decimales | "trunca a 2 decimales" (texto del corte elegido) | Reajuste |
| Tope a las actualizadas del reajuste | "no (tope liberado)" o "sí ($ X)" | Reajuste |
| Zona austral | sí / no | Haber al pago |
| Haber máximo en el reclamado | "no aplicado" / "aplicado" / "aplicado solo si la quita no supera el 15 %" | Diferencias |
| Primer mes | "proporcional, 11/30 (solicitud 20/01/2026)" o "completo" | Diferencias |
| Obra social sobre la diferencia | "6 %" o "no se descuenta" | Diferencias |
| Tasa de interés y cierre | "Tasa pasiva promedio del BCRA (Com. 14290), al 31/10/2026" | Diferencias (R016) |

**Resultados** (`section`, `h3` "Resultados"): `ol.frases-del-resumen`, una frase por renglón, importes en `strong` con
`tabular-nums`, y al final la cita entre paréntesis. Plantillas (marcadores entre llaves):

1. "El promedio de las 120 remuneraciones con el índice de ANSES es **{promedioAnses}**{, y coincide con el del detalle
   de ANSES | , {diferencia} distinto del detalle de ANSES}. (Anexo {n}, Mes por mes)"
2. "La PC calculada es **{pc}** y la PAP calculada **{pap}**; ANSES liquidó {pcLiq} y {papLiq}. (Anexo {n})"
3. "El haber al pago del primer mes ({mm/aaaa}) es **{haberAlPago}**{; el haber máximo quita {quita}}. (Anexo {n},
   Haber al pago del primer mes)"
4. "Con los índices elegidos, el promedio reajustado es **{promedioReajustado}**: {diferencia} {más | menos} que con el
   índice de ANSES. (Anexo {n}, Promedio reajustado y promedio de ANSES)"
5. "El primer mes, el haber reclamado es **{reclamado}** y el percibido {percibido}: diferencia de {dif}. (Anexo {n},
   Diferencias mes a mes)"
6. "El retroactivo desde {mm/aaaa} hasta {mm/aaaa} suma **{capital}** de capital{, con {k} meses en negativo}.
   (Anexo {n}, Diferencias mes a mes)"
7. "Los intereses al {dd/mm/aaaa} son **{intereses}**; capital más intereses: **{total}**. (Anexo {n}, Intereses mes a mes)"

Los porcentajes ("un 2,0 %") van solo si el motor ya los devuelve (hoy: diferencia del reajuste; la quita del haber
máximo por mes está en R015). Si el responsable quiere más porcentajes, se agregan al motor, no a la pantalla.

**Criterios a validar** (`section.a-validar`, `h3` "Criterios todavía no confirmados"): una línea por anexo presente,
sin repetir la lista: "Anexo III: 3 criterios a validar (fichas R012 y R013)." El conteo sale de `CatalogoDeFichas`.

**Pie:** el mismo de los otros informes ("Herramienta de apoyo. No reemplaza el criterio profesional.").

## 3. Si falta una parte

- Anexo no calculado → **sus filas de parámetros y sus frases no aparecen**. No se escribe "no calculado" en cada
  renglón (ensucia una hoja que se presenta). Una sola línea al final de Resultados, en `p.nota`: "No calculado en este
  informe: reajuste, diferencias." (nombres de los bloques que faltan).
- Calculado pero sin el número (p. ej. reajuste con meses sin coeficiente, intereses con un valor faltante): la frase
  aparece y dice "**sin calcular**" donde iría el importe, con el motivo corto que ya da el anexo, y lleva la cita.
- Dato opcional ausente (PC/PAP liquidadas, obra social): se omite la parte de la frase entre llaves.

## 4. Impresión

- La hoja entra en **una carilla A4**: 11 pt como el resto, tabla de parámetros a 10 pt, sin cuadros mes a mes.
  `break-inside: avoid` en la hoja entera y **`break-after: page`** al final.
- **Cada anexo empieza en hoja nueva** (`.informe + .informe { break-before: page; }` dentro de `@media print`):
  la hoja cita "Anexo III" y el lector tiene que poder encontrarlo por el título, arriba de una hoja. Cuesta alguna
  hoja más en casos chicos (el anexo de control del detalle ocupa media), pero es lo que hace el programa de referencia.
- Encabezado de anexo: el `header` actual (línea gruesa abajo) con el título "Anexo N – …". No se agregan encabezados
  ni pies repetidos por hoja (el navegador no los maneja bien sin paquetes); la referencia del caso va solo en la hoja 1.
- Blanco y negro: la hoja no usa color; los avisos ya llevan borde en impresión.

## 5. Accesibilidad y CSS nuevo

- `ol.frases-del-resumen li { margin-bottom: .5em; }`, `.referencia-del-caso { font-weight: 600; }` y la regla de
  salto de página; solo variables existentes, en `app.css`. El campo de referencia con `label` visible; la nota "no se
  guarda" con `aria-describedby`.

## 6. Para decidir (responsable)

1. **Referencia del caso:** solo en pantalla y no se guarda (propuesta). Alternativa: guardarla con el caso en la base
   local (es un dato personal más en disco; requiere tu sí por privacidad).
2. **Anexo en hoja nueva** (propuesta) o seguidos para ahorrar papel.
3. **Faltantes:** una línea "No calculado: …" (propuesta) o "no calculado" en cada frase.
4. **Frases 1 y 2** (promedio de ANSES, PC/PAP): ¿van en el resumen o solo las del reajuste y el retroactivo, como el
   "Ajuste" de referencia?

## 7. Cómo comprobarlo (CD-001, cuando esté programado)

1. Cargar CD-001 de punta a punta: control del detalle, promedio (PRPA de la carpeta privada de casos dorados), haber al
   pago desde 01/2026 con zona austral, reajuste con la cadena del caso 12 de R014 y tope "No", diferencias con
   criterio "No aplicarlo", proporcional Sí ([fecha del caso privado]), obra social 6, intereses con la tasa pasiva al 31/10/2026.
2. La hoja muestra 5 anexos (I a V) y sus títulos coinciden con las citas. Frase 4: promedio reajustado del programa
   [dato del caso privado] (sin tope). Frase 5: primer mes con diferencia proporcional; frase 6: capital (neto de 01/2026
   [dato del caso privado] con el promedio del programa; [dato del caso privado] con los haberes del informe, caso 6 de R015). Frase 7:
   intereses ≈ [dato del caso privado] y total ≈ [dato del caso privado] (caso 5 de R016; con el neto del programa difiere en centavos).
   Cada número de la hoja tiene que ser idéntico al del anexo citado.
3. Sin reajuste: desaparecen las filas de índices, corte y tope, y las frases 4 a 7; los anexos se renumeran (I a III)
   y aparece "No calculado en este informe: reajuste, diferencias."
4. Escribir una referencia, Ctrl+P: hoja 1 con la referencia impresa y sin el campo; cada anexo en hoja nueva; todo en
   una carilla. Salir y volver a la pantalla: la referencia se borró. Revisar teclado y modo oscuro en pantalla.

## 8. Qué se programó (12/12/2026)

Todo lo de las secciones 1 a 5, con las propuestas de la sección 6 (referencia solo en pantalla, anexo en hoja nueva,
una línea de faltantes, frases 1 y 2 incluidas) hasta que el responsable decida otra cosa. Diferencias con el diseño:
la tabla de parámetros sigue el orden de los anexos (la zona austral va antes que los índices) y la frase 3 dice el
descuento del haber máximo en pesos (el motor no devuelve ese porcentaje). Las elecciones de "Haber reclamado y
diferencias" ahora viven en el componente del reajuste: al recalcularlo se borran los resultados, no lo elegido.
