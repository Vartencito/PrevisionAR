# ADR 0025 — Criterios precargados al leer el PRPA

- **Estado:** Aceptado por el responsable del proyecto, 12/12/2026. **Cambiado por el ADR 0027** (13/12/2026): los criterios
  ya no se cargan solos al leer el PRPA; los carga el botón "Empezar el reajuste".
- **Relacionado:** ADR 0019 (lectura del PRPA, ajuste del 12/12/2026), ADR 0023 (valores oficiales), ADR 0024
  (reajuste: "el abogado elige, el programa no decide"), fichas R014, R015 y R016.

## Contexto

El responsable pidió que cualquier persona que instale el programa pueda **subir el PRPA y, en unos segundos, exportar
todos los cálculos como el programa de referencia** (BlueCorp): las 120 remuneraciones, PBU, PC y PAP, haber al pago y
movilidad, reajuste, diferencias e intereses. Hasta acá el reajuste y las diferencias no tenían valores por defecto
(ADR 0024): sin que el abogado eligiera cadena, corte, tope, criterio del haber máximo, proporcional, obra social, tasa y
fecha de cierre, no salía nada.

Se le preguntó y eligió (12/12/2026):

1. **Precargar los criterios del informe de referencia** de CD-001 y calcular solo, con un aviso visible.
2. Para el haber máximo en las diferencias, **"como BlueCorp"**: el primer mes sin tope y desde el segundo el criterio
   del 15 %. No hay norma para el primer mes (pregunta REA-17): queda A VALIDAR.

## Decisión

Al leer un PRPA (y solo entonces), `Detalle/CriteriosPrecargados.cs` carga:

| Dato | Precargado | Fuente del criterio |
|------|------------|---------------------|
| Cadena del reajuste | ISBIC personal no calificado hasta 02/2009, movilidad de ANSES hasta 12/2019, RIPTE hasta el mes de la solicitud | Informe "Haber Reajustado" de CD-001 |
| Mes de adquisición | Mes de la solicitud | Ídem |
| Corte de decimales | Sin cortar | Con eso se reproduce el promedio del informe (R014, caso de CD-001) |
| Tope en el reajuste | No (tope liberado) | Informe "Haber Reajustado" |
| Haber máximo en las diferencias | Primer mes sin tope; desde el segundo, criterio del 15 % (nuevo en R015) | Informe "Diferencias" (REA-4 y REA-17) |
| Primer mes | Proporcional (mes de 30 días) | Ídem (REA-17) |
| Obra social | 6 % | Ídem (REA-10) |
| Tasa y cierre | Tasa pasiva del BCRA (Com. 14290), hasta el último día cargado en el programa | Informe "Diferencias" (R016) |

Y calcula en cadena: promedio, control, haber al pago, reajuste, diferencias e intereses. Mientras los criterios sean
los precargados, el reajuste y las diferencias muestran el aviso de `CriteriosPrecargados.Aviso`. El informe impreso y
las planillas dicen, como siempre, qué criterio se usó.

## Por qué no rompe las reglas

- **Regla 5 (la IA no decide):** no hay IA en esto. Es una configuración fija, escrita en el código y en este ADR, que
  el responsable eligió; el motor calcula igual que con los botones.
- **"El abogado elige":** sigue eligiendo. Los criterios quedan en los mismos campos, a la vista, y se cambian con un
  clic. Lo que cambia es el punto de partida: en vez de vacío, el del informe de referencia.
- **No inventar normativa:** nada nuevo se presenta como norma. El criterio nuevo de R015 y los demás siguen marcados
  A VALIDAR con su pregunta.

## Consecuencias

- Un abogado que no mira el aviso puede presentar un cálculo con criterios que no eligió. Se compensa con el aviso en
  pantalla, la hoja de resumen (que lista los parámetros) y la guía.
- La fecha de cierre de los intereses es el último día de la tasa que trae el programa: cambia con cada actualización.
  Para comparar con un informe a otra fecha, hay que cambiarla.
- Con CD-001 (verificado 12/12/2026): promedio reajustado [dato del caso privado] (informe [dato del caso privado]); capital [dato del caso privado]
  (informe [dato del caso privado]); de 02/2026 en adelante, diferencia 0 por el 15 %, como el informe.
