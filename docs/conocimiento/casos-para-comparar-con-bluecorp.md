# Casos para comparar Previsión AR con BlueCorp

Preparada el 05/12/2026. Sirve para **comparar** cómo calcula BlueCorp los puntos que el abogado todavía no respondió, mientras llegan sus respuestas (ver `programas-de-referencia.md`). Para imprimir.

**Cómo usarla:**

1. Alguien con BlueCorp carga cada caso en el **cálculo del derecho**: puede ser el abogado del proyecto, o el servicio gratuito del Colegio de Abogados de San Isidro para sus matriculados (`programas-de-referencia.md`, sección 1.3).
2. En la columna "BlueCorp da" se anota lo que muestra el programa: el tiempo de servicios (años, meses y días) y si dice que tiene derecho o no.
3. Donde BlueCorp da otro número, se anota también cómo lo explica, si lo hace.
4. La hoja completa vuelve al responsable, que la pasa a la IA para incorporarla.

**Importante:**

- **Todos los datos son inventados.** No hay ninguna persona real detrás. No cargar datos de clientes en esta hoja.
- Lo que haga BlueCorp **no es normativa**: si coincide con nosotros, la convención gana respaldo; si no coincide, es una pista para preguntarle al abogado. **Nada cambia en el programa** hasta la respuesta del abogado (CLAUDE.md, regla 1).
- En todos los casos, la historia es **con aportes, en relación de dependencia y sin régimen diferencial**, salvo donde se indica otra cosa.
- "Previsión AR da" se calculó con el motor actual (motor del 05/12/2026, sin cambios desde el PR #54). Formato: "20a 6m 0d" son 20 años, 6 meses y 0 días.

## Bloque 1 — Cómo se cuentan los días y los meses (preguntas 73 y 76 de la hoja v0.3)

No hace falta mirar el derecho: solo el tiempo de servicios. Mujer nacida el 10/05/1960, cálculo al 01/12/2026.

| Caso | Qué prueba | Períodos | Previsión AR da | BlueCorp da |
|---|---|---|---|---|
| B01 | Mes de 31 días | Empresa A, 01/01/2001 al 31/01/2001 | 0a 1m 0d | |
| B02 | Febrero completo (28 días) | Empresa A, 01/02/2001 al 28/02/2001 | 0a 1m 0d | |
| B03 | Un "mes" que cruza febrero | Empresa A, 15/02/2001 al 14/03/2001 | 0a 0m 28d (no llega al mes: son dos pedazos de mes que suman 28 días) | |
| B04 | Días sueltos de dos trabajos que suman más de 30 | Empresa A, 10/03/2001 al 25/03/2001; Empresa B, 05/06/2001 al 20/06/2001 | 0a 1m 2d (16 + 16 = 32 días, que se juntan de a 30) | |
| B13 | Período de "2 años justos" que no empieza el día 1 | Hombre nacido el 20/03/1961, cálculo al 01/12/2026. Empresa A, 20/03/1977 al 19/03/1979; Empresa B, 01/04/1979 al 31/03/2007 | 30a 0m 1d (el primer período da 2a 0m 1d: 12 días de marzo de 1977 + 19 días de marzo de 1979 = 31 días). Tiene derecho | |

**Qué buscamos:** si BlueCorp cuenta los meses de 30 días (B01 y B02 darían distinto, o B03 daría 1 mes), si junta días sueltos y de a cuántos (B04), y si B13 le da 30a 0m 0d.

## Bloque 2 — Edad y fecha en que se cumple (preguntas 4 y 5)

| Caso | Qué prueba | Datos | Previsión AR da | BlueCorp da |
|---|---|---|---|---|
| B09 | Cálculo el mismo día del cumpleaños | Mujer nacida el 15/08/1966, cálculo al 15/08/2026. Empresa A, 01/08/1990 al 31/07/2020 | Edad 60a 0m, servicios 30a 0m 0d. **Tiene derecho** (cumple la edad ese mismo día) | |
| B10 | Nacida un 29 de febrero, año no bisiesto | Mujer nacida el 29/02/1964, cálculo al 28/02/2024. Empresa A, 01/02/1990 al 31/01/2020 | Edad 59a 11m, servicios 30a 0m 0d. **No tiene derecho** (para el programa cumple 60 el 01/03/2024) | |
| B13 | Trabajo desde los 16 años | (Mismo caso del bloque 1.) El primer período empieza el día que cumple 16 | Cuenta esos 2 años. Total 30a 0m 1d, tiene derecho | |

**Qué buscamos:** si BlueCorp da derecho en B09; en B10, si toma el 28/02 o el 01/03; en B13, si descuenta los años entre los 16 y los 18 (en ese caso le faltarían servicios).

## Bloque 3 — Superposiciones, simultáneos y períodos sin aportes

Hombre nacido el 10/05/1960, cálculo al 01/12/2026.

| Caso | Qué prueba | Períodos | Previsión AR da | BlueCorp da |
|---|---|---|---|---|
| B06 | Dos empleos que se pisan 3 años | Empresa A, 01/01/1995 al 31/12/2005; Empresa B, 01/01/2003 al 31/12/2010 | 16a 0m 0d (los 3 años pisados se cuentan una vez). No tiene derecho | |
| B11 | Dependencia y autónomo en los mismos años | Empresa A, 01/01/1985 al 31/12/2004 (dependencia); actividad propia, 01/01/2000 al 31/12/2014 (**autónomo**) | 30a 0m 0d. Antes de 07/1994: 9a 6m. Desde 07/1994: 20a 6m, de los cuales 5a 0m simultáneos, 5a 6m solo dependencia y 10a 0m solo autónomo. Tiene derecho | |
| B12 | Período sin aportes en el medio | Empresa A, 01/01/1980 al 31/12/1999; Empresa B, 01/01/2000 al 31/12/2009 (**sin aportes**); Empresa C, 01/01/2010 al 31/12/2021 | 32a 0m 0d (Empresa B no se computa). Tiene derecho | |

**Qué buscamos:** que BlueCorp también cuente una sola vez lo superpuesto; cómo reparte los simultáneos antes y después de julio de 1994 (pregunta 2).

## Bloque 4 — Compensación de edad por servicios (2 años de edad por 1 de servicios)

Hombre, una sola relación laboral: Empresa A, 01/12/1995 al 30/11/2023 (28 años justos). Cálculo al 01/12/2025.

| Caso | Qué prueba | Nacimiento | Previsión AR da | BlueCorp da |
|---|---|---|---|---|
| B07 | Le sobran 66 meses de edad: compensan los 24 que faltan | 10/05/1955 (70a 6m) | Compensa 24 meses (usa 48 de edad). **Tiene derecho** | |
| B08 | Le sobran 42 meses: compensan 21 de los 24 | 10/05/1957 (68a 6m) | Compensa 21 meses, faltan 3. **No tiene derecho** | |

## Bloque 5 — Fracción de 6 meses exactos y período sin fecha de fin

| Caso | Qué prueba | Datos | Previsión AR da | BlueCorp da |
|---|---|---|---|---|
| B05 | 20 años y 6 meses exactos (pregunta 73) | Hombre nacido el 10/05/1960, cálculo al 01/12/2026. Empresa A, 01/03/1990 al 31/08/2010 | 20a 6m 0d. Antes de 07/1994: 4a 4m; desde 07/1994: 16a 2m. Si BlueCorp calcula el haber, anotar cuántos años toma para la PC y la PAP (la ley dice "fracción **mayor** de seis meses": creemos que 20, no 21) | |
| B14 | Sigue trabajando (sin fecha de fin) | Mujer nacida el 10/05/1962, cálculo al 01/12/2026. Empresa A, desde 01/01/2010, sin fecha de fin | 16a 11m 1d (cuenta hasta la fecha de cálculo inclusive). No tiene derecho | |

## Después de la comparación

- Las coincidencias se anotan en `programas-de-referencia.md` (sección 3), como respaldo **débil** de la convención.
- Las diferencias se agregan a la hoja de la próxima reunión, junto a la pregunta del abogado que corresponde.
- Si un resultado de "Previsión AR da" cambia porque cambió el motor, se regenera esta tabla.
