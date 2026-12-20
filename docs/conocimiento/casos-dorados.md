# Casos dorados

Un **caso dorado** es una historia laboral real, **anonimizada**, junto con el cómputo que hizo **ANSES** para esa misma persona. Sirve para comprobar que el programa calcula igual que ANSES, que es la validación más fuerte que tenemos (forma de trabajo aprobada el 2026-11-27).

## Qué pedirle al abogado

Para cada caso, lo que tenga de esto (cuanto más, mejor):

1. La **historia laboral** con los períodos: empleador (se reemplaza por "Empresa A", "Empresa B"…), fechas desde y hasta, tipo (dependencia o autónomo) y si tiene aportes.
2. **Lo que calculó ANSES:** total de años, meses y días de servicios, y si otorgó o denegó el beneficio. Sale de la resolución, del cómputo de servicios o de la liquidación.
3. Fecha de nacimiento, sexo según la Ley 24.241, fecha de la solicitud y prestación pedida.
4. Si hubo moratoria, años por hijo u otra particularidad, cuál.

Sirven más los casos **en el límite**: cerca de los 360 meses, con días sueltos, con febrero o un día 31 en los extremos, con trabajos superpuestos o períodos que cruzan julio de 1994.

## Cómo anonimizar (lo hace el responsable, antes de pasárselo a la IA)

| Dato | Qué hacer |
|------|-----------|
| Nombre, DNI, CUIL, domicilio, número de expediente o de beneficio | **Borrar.** No se guardan |
| Empleadores | Reemplazar por "Empresa A", "Empresa B"… (si importa el rubro, "Empresa A (comercio)") |
| Fecha de nacimiento | Mantener **mes y año** y poner día 01, salvo que el día importe para el caso (cumpleaños el mismo día de la solicitud). En ese caso, avisarlo |
| Fechas de los períodos | **Se mantienen exactas**: son las que prueban el cálculo |
| Montos | No hacen falta para el cómputo de servicios. No pasarlos |
| Capturas o PDF de ANSES | Tapar los datos personales **antes** de pasarlos. Mejor todavía: transcribir los números en una tabla |

Si un caso no se puede anonimizar sin perder lo que lo hace interesante, **no se usa**.

## Cómo llega en la práctica (desde el 12/2026)

El responsable deja en su carpeta de material (fuera del repositorio) fotos o PDF con los datos personales tapados: el
PRPA de ANSES y, a veces, el informe del programa de referencia del mismo caso. La IA lo analiza con
`/verificar-con-material-real`: transcribe con controles (la suma contra la sumatoria impresa, el coeficiente
constante en cada período, los promedios, la PC y la PAP rehechos), anota las huellas del caso fuera del repo y
**propone** sumarlo. Entra recién con el "sí" del responsable en la conversación, y se anota la fecha de aprobación.

## Cómo entra al proyecto

**Ningún dato real de una persona va al repositorio público ni a un commit** (decisión del responsable del 20/12/2026).
Un caso dorado vive en dos partes:

1. **Datos (privados):** un archivo JSON por caso (`cd-001.json`, …) en la carpeta `casos-dorados-privados` de la
   carpeta de material del responsable, fuera del repositorio (o donde diga la variable de entorno
   `PREVISIONAR_CASOS_PRIVADOS`). Tiene los renglones del PRPA, los tiempos, las fechas y los importes de ANSES, y lo
   que hace falta para comparar. El detalle de cada caso (qué se vio en el documento) está en
   `documentacion-con-datos-reales/` de la misma carpeta.
2. **Tests (en el repositorio, sin números):** `CasosDoradosTests` (motor) y los marcados con `[FactConCasoPrivado]` en
   la Web leen esos archivos con `tests/Compartido/CasosPrivados.cs`. En una PC sin la carpeta y en el CI de GitHub se
   saltean, con el motivo; en la PC del responsable corren y tienen que pasar.

Pasos:

1. El responsable trae el caso con los datos personales tapados (pegado en el chat o en fotos o PDF de su carpeta de
   material) y aprueba en la conversación que sea caso dorado.
2. La IA transcribe con controles (`/verificar-con-material-real`), escribe el JSON en la carpeta privada y agrega el
   test que lo lee. En el repositorio solo describe qué regla comprueba el caso, sin importes, fechas exactas ni tiempos.
3. Si el programa no da lo mismo que ANSES, **no se ajusta el código para que coincida**: se abre una pregunta.
4. `herramientas/buscar_datos_reales.py` con las huellas del caso tiene que salir limpio antes de cada commit.

Un caso dorado que coincide, más la confirmación de un abogado, alcanza para marcar una regla como **Validada**.

## Registro

Sin datos de las personas: qué se comprobó con cada caso. Los datos están en la carpeta privada.

| Código | Qué es | Qué se comprobó |
|--------|--------|-----------------|
| CD-001 | PRPA y detalle del beneficio de ANSES de 2026, solo relación de dependencia, más el informe del programa de referencia | Promedio de las 120 remuneraciones con el tope (R009), PC y PAP al centavo (R007), índices de actualización (R011), haber al pago y movilidad (R012, R013), reajuste, diferencias e intereses contra el informe (R014 a R017). Días sueltos que se descartan y fracciones de 6 meses que no suman (P-1, P-9). Falta la historia laboral |
| CD-002 | Detalle del beneficio de ANSES de 2009, relación de dependencia con meses simultáneos de autónomo | PC con fracción mayor de 6 meses y PAP con simultáneos ponderados (R007, casos 3 y 4 en su versión real). Probablemente no es del régimen general (P-32) |
| CD-003 | Informe del programa de referencia de 2017, con autónomo antes de 7/94. Es el mismo caso que CD-006 | Solo referencia (no es evidencia de ANSES); su PRPA llegó después como CD-006 |
| CD-004 | Detalle del beneficio de ANSES de 2025, con moratoria | PC solo autónomos y PAP solo dependencia (R007, casos 1 y 2 en su versión real). La moratoria cuenta para los años, no para la PC ni la PAP |
| CD-005 | PRPA de ANSES de un caso mixto (2021), con pluriempleo y autónomos simultáneos, más el informe del programa de referencia | Pluriempleo (R009, criterio 11), recorte proporcional de los meses simultáneos (R022), PC y PAP del alta al centavo con el promedio de autónomos redondeado (R007, criterio 13). Las sumatorias quedan a una diferencia chica sin explicar (R009-13) |
| CD-006 | PRPA de ANSES de 2017, con moratoria, relación de dependencia y autónomo antes de 7/94 | El PRPA lista un mes de más y ANSES promedia los 120 más recientes (R009, criterio 5); promedio de dependencia truncado; PC y PAP al centavo; 6 meses exactos no suman el año (P-9); promedio de autónomos impreso un centavo menos (R009-15) |

## Resumen de la evidencia de ANSES

| Tema | Qué muestran los casos | Casos | Pregunta |
|------|------------------------|-------|----------|
| Días sueltos | Se descartan en el cálculo, en cada tramo y sin sumarse entre tramos | CD-001, CD-002, CD-004 | P-1, P-14 |
| Fracción de año (PC y PAP) | Hasta 6 meses no suma (también 6 exactos); más de 6 meses suma un año | CD-001, CD-002, CD-004, CD-006 | P-9 |
| Tramo desde 7/94 | El motor coincide con ANSES | CD-001 | P-2, P-8 |
| Moratoria | Cuenta para los 30 años, no para la PC ni la PAP | CD-004 | R004-1, R004-2 |
| Centavos | Se truncan, no se redondean | CD-001, CD-002, CD-004, CD-006 | R005, R009-1 |
| Servicios mixtos | Promedio ponderado por meses de cada tipo (n, m y p); recorte proporcional en los simultáneos | CD-002, CD-005, CD-006 | R001, R005, R022 |
| Más de 120 meses en el PRPA | Se usan los 120 más recientes | CD-006 | R009, criterio 5 |

## Plantilla para pasar una historia laboral

Lo más fácil es pegar en el chat el PDF o la captura **con los datos personales tapados**. Si se transcribe, sirve este formato (una fila por período, tal como figura en ANSES, sin juntar ni corregir nada):

| # | Empleador | Desde (dd/mm/aaaa) | Hasta (dd/mm/aaaa) | Tipo (dependencia / autónomo) | ¿Con aportes? | Observaciones de ANSES (si las hay) |
|---|-----------|--------------------|--------------------|-------------------------------|---------------|-------------------------------------|
| 1 | Empresa A | | | | | |
| 2 | Empresa B | | | | | |

Agregar debajo: el **total de años, meses y días** que informó ANSES (antes y después del 7/94), la fecha de solicitud y, para la edad, el mes y el año de nacimiento más cuántos días antes o después del cumpleaños se pidió.

**Cómo se compara:** la IA carga los períodos en el programa con la misma fecha de cálculo y compara tramo por tramo los años, meses y días contra ANSES. Si coinciden, el caso pasa a ser un test permanente. Si no coinciden, se anota la diferencia y se pregunta: no se cambia el código para forzar que coincida.
