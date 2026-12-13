# ADR 0027 — Al leer el PRPA, primero lo de ANSES; el reajuste se empieza con un botón

- **Estado:** Aceptado por el responsable del proyecto, 13/12/2026.
- **Cambia:** ADR 0025 (los criterios precargados ya no se cargan ni calculan solos al leer el PRPA).
- **Relacionado:** ADR 0019 (lectura del PRPA), ADR 0024 (el abogado elige), fichas R007, R009, R010, R012 y R014.

## Contexto

El responsable pidió (13/12/2026) que el programa traiga lo más básico para que el previsionalista suba el PRPA y vea en
pantalla **todos los valores leídos junto con el cálculo de cada uno**: las 120 remuneraciones, el promedio, la PBU, la
PC y la PAP, con la fórmula, y que el resultado sea el mismo que el de ANSES. Recién después empieza el reajuste.

Con el ADR 0025, al leer el PRPA el programa también precargaba la cadena del reajuste y calculaba reajuste,
diferencias e intereses: el abogado veía de golpe un reclamo armado con criterios que no eligió, antes de comprobar que
el punto de partida (lo que liquidó ANSES) estaba bien leído.

Se le preguntó y eligió:

1. **"Solo lo de ANSES"**: al subir el PRPA se calcula y muestra solo lo que liquidó ANSES. El reajuste arranca vacío y
   el abogado lo empieza con un botón ("Empezar el reajuste"), que ofrece como punto de partida los criterios del
   informe de referencia.
2. **"Leído, calculado y diferencia"**: una tabla con el dato, lo que dice el PRPA, lo que calcula el programa con la
   fórmula escrita y si coincide al centavo.

## Decisión

- `Detalle/ComparacionConElPrpa.cs` (puro) arma la tabla **"Lo que dice el PRPA y lo que calcula el programa"** con lo
  que ya calculan el motor y la Web, sin cálculo nuevo: sumatoria y promedio (R009), PBU (R010), PC y PAP (R007), zona
  austral, descuento por el haber máximo y haber antes de obra social (R012). Cada renglón dice la fórmula con los
  números del caso y la ficha. El total impreso del PRPA se muestra como **informativo**: ya restó la obra social, que el
  programa no calcula (pregunta REA-10).
- `Reajuste.razor` ya no precarga ni calcula al leer un PRPA: lo deja vacío y muestra el botón **"Empezar el
  reajuste"**, que carga los mismos criterios del ADR 0025 (`CriteriosPrecargados`) y calcula en cadena reajuste,
  diferencias e intereses, con el mismo aviso de "criterios precargados".
- El botón se ofrece mientras la cadena está sin tocar (sin mes de adquisición ni series elegidas): si el abogado ya
  empezó a armarla a mano, no se la pisa. También aparece con las remuneraciones pegadas a mano, no solo con el PRPA:
  es un punto de partida que el abogado pide, no una precarga automática.
- La tabla no dice "Coincide" en lo que no se pudo verificar: si la liquidación leída no suma el total impreso, o si la
  PC o la PAP se completaron con ese total, esos renglones dicen "Sin verificar" y no cuentan como coincidencias. La
  comparación es exacta, sin redondear: los dos lados ya vienen cortados a centavos.
- Siguen igual: qué criterios se precargan (tabla del ADR 0025) y que todos se cambian uno por uno.

## Consecuencias

- **A favor:** el abogado primero comprueba, valor por valor, que el programa reproduce lo de ANSES; el reclamo arranca
  solo cuando él lo pide. Más fiel a "el abogado elige" (ADR 0024).
- **En contra:** un clic más para llegar al reclamo completo. La hoja de resumen y el Excel no traen el reajuste hasta
  que se toca el botón.
