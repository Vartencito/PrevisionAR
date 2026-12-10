# Hoja corta para el abogado — versión 0.4 (urgentes)

Preparada el 06/12/2026 y actualizada el 09/12/2026 para la v0.4.1 y la v0.4.2. **Reemplaza, para la próxima charla, a la parte 1.A y 2 de la hoja v0.3**: son solo las preguntas que **traban** algo que el programa ya calcula o está por calcular. El número entre corchetes es el código de `preguntas-previsionalista.md`, para pasar las respuestas después.

**Cómo usarla:**

- Leer cada pregunta tal cual y **marcar una casilla**. No hace falta explicar nada más.
- Si duda, marcar **"No sé"**: es una respuesta válida y nos sirve (no se inventa nada).
- Si tiene un caso real de ANSES que lo muestre, anotar "tengo caso" al lado: después se lo pedimos con los datos tapados.
- Todos los ejemplos son inventados.
- Duración estimada: **20 minutos** para las preguntas y **25 minutos** para probar el programa (parte 2).

---

## Parte 1 — Preguntas urgentes

### A. Promedio de las 120 remuneraciones (la función que pidió el 06/12)

**1. [P-45-bis]** Una persona tiene **solo** trabajos en relación de dependencia y en total **80 meses** de remuneraciones (menos de 120). ¿Por cuánto divide ANSES la suma?
☐ Por 80 (los meses que hay) ☐ Por 120 ☐ No sé

**2. [P-45-bis]** ¿Y si la persona tiene servicios **mixtos** (dependencia y autónomo) con 80 meses de dependencia?
☐ Por 80 ☐ Por 120 ☐ No sé

**3. [R009-2]** El tope (la base imponible máxima), ¿se aplica a **cada mes ya actualizado**?
☐ Sí, mes por mes, después de actualizar ☐ No, de otra forma ☐ No sé

**4. [R009-2]** ¿Qué valor del tope usa ANSES?
☐ El vigente en el mes del cese ☐ El vigente en el mes de la solicitud ☐ No sé

**5. [R009-6]** En un caso real, ANSES topeó en $ [dato privado] y la base publicada para ese mes es $ 3.823.372,95 (15 centavos más). ¿Sabe por qué?
☐ ANSES recalcula el tope con la movilidad y no usa el valor publicado ☐ Es un error de ANSES ☐ No sé

**6. [R009-3 y R009-7]** En el **PRPA**, el aguinaldo:
☐ No aparece ☐ Aparece en una línea aparte ☐ Viene sumado al sueldo del mes ☐ No sé

**7. [R009-5]** Para presentar el cálculo, el Excel tiene que traer (marcar todas las que correspondan):
☐ Los 120 meses (sueldo, coeficiente y actualizado) ☐ El promedio ☐ La PC y la PAP ☐ Un formato que pide el juzgado o ANSES (¿cuál? _____________)

### B. Centavos y fracciones (cambian números que el programa ya muestra)

**8. [35]** Cuando la cuenta da más de dos decimales ($ [dato privado]), ANSES:
☐ Corta siempre ($ [dato privado]) ☐ Redondea ☐ No sé

**9. [P-42]** Una persona tiene **20 años y 6 meses exactos** de servicios para la PC. ¿Cuántos años toma ANSES?
☐ 20 ☐ 21 ☐ No sé

**10. [R005-P5]** En los meses en que tuvo **a la vez** dependencia y autónomo, el programa suma los dos promedios y cuenta el tiempo una sola vez (así cierra al centavo un caso real). ¿Es así?
☐ Sí ☐ No ☐ No sé

### C. Cómputo de servicios (lo que el programa ya cuenta)

**11. [P-41]** ¿Cuántos días cuenta ANSES en cada caso?
- (a) Del 10/05 al 31/05: ☐ 21 días ☐ 22 días ☐ No sé
- (b) Del 15/01 al 14/02: ☐ 1 mes ☐ 1 mes y 1 día ☐ No sé
- (c) Del 31/01/2020 al 29/02/2020: ☐ 1 mes ☐ 1 mes y 1 día ☐ No sé

**12. [P-43]** A una persona le **faltan 6 meses** de servicios y tiene **12 meses de edad de más**. La ley dice "2 años de edad compensan 1 de servicios". ¿Llega a los 30 años?
☐ Sí, justo (12 ÷ 2 = 6) ☐ Sí y le sobra (12 × 2 = 24) ☐ No sé

**13. [P-8]** Un trabajo que cruza julio de 1994: los días **del 01/07 al 14/07/1994**, ¿van a la PC o a la PAP?
☐ A la PAP (desde el 01/07) ☐ A la PC (hasta el 14/07) ☐ No sé

### D. Qué servicios cuentan para el haber

**14. [P-44]** Los períodos de **monotributo**, ¿entran en el promedio de autónomos de la PC y la PAP?
☐ Sí, siempre ☐ No, solo sirven para llegar a 30 años ☐ Depende de la época o la categoría ☐ No sé

**15. [R004-1 y R004-2]** Los meses de **moratoria** (Ley 24.476 o Ley 27.705), ¿suman a la PC o la PAP?
☐ No, solo sirven para llegar a 30 años ☐ Sí ☐ Depende de la ley ☐ No sé

**16. [R004-11]** ¿ANSES deja usar en la misma persona la Ley 24.476 (hasta 1993) **y** la Ley 27.705 (hasta 2012)?
☐ Sí ☐ No, hay que elegir una ☐ No sé

### E. Un pedido

**17. [31 y P-44]** ¿Nos puede pasar, con los datos tapados, (a) un **PRPA con menos de 120 meses** y (b) un **detalle del beneficio con monotributo**?
☐ Sí, los dos ☐ Solo uno: ______ ☐ No tengo

---

## Parte 2 — Instalar y probar el programa (en la PC del abogado)

**Qué hace falta:** una PC con **Windows 10 u 11** y conexión a internet solo para descargarlo. No pide permisos de administrador ni instalar nada más. Sus casos **no salen de la PC**.

### Instalar (5 minutos)

1. Abrir <https://github.com/Vartencito/PrevisionAR/releases> y, en la versión de arriba (la **v0.4.2**, o la **v0.4.1** si todavía no salió), descargar el archivo que termina en `-instalador-windows.exe`.
   - Si ya tiene instalada una versión anterior, no hace falta reinstalar: con las actualizaciones automáticas activadas, el programa baja la versión nueva al abrirse y la instala al cerrarlo. La versión instalada se ve en **Configuración**.
2. Abrir el archivo descargado. Si Windows muestra **"Windows protegió su PC"**, tocar **Más información** → **Ejecutar de todas formas** (aparece porque el programa no tiene firma comercial; es software libre).
3. Seguir los pasos con **Siguiente**. Dejar marcada la casilla **Actualizaciones automáticas**.
4. Al terminar, tocar **Finalizar** con la casilla de abrir el programa marcada.

### Abrir y cerrar

- Se abren **una ventana negra** (es el programa: **no cerrarla** mientras se usa) y el navegador con Previsión AR.
- Si el navegador no se abre solo, escribir `http://127.0.0.1:5064` en el navegador.
- **Para salir, cerrar la ventana negra.**

### Prueba 1: ejemplo ficticio (10 minutos) — comprueba que todo anda

1. Entrar a **Cómputo y requisitos de la PBU**.
2. En **Ejemplos**, elegir **"Guía — Caso de ejemplo paso a paso"** y tocar **Cargar ejemplo** (viene desde la v0.4.1).
3. En **Fecha de cálculo (solicitud)** escribir (o verificar que figure) `15/04/2026`. Tocar **Calcular**.
4. Revisar que el informe diga:
   - Requisitos de la PBU: **Cumple** (edad 66 años y 1 mes; 381 meses de servicios).
   - Cómputo de servicios: **31a 9m 0d**.
   - Hasta junio de 1994: **9a 4m 0d**. Desde julio de 1994: **22a 5m 0d**.
   - Una superposición del 01/01/1999 al 30/06/1999, **contada una sola vez**.
5. Tocar **Imprimir informe o guardar como PDF** → "Guardar como PDF" y abrir el archivo.

☐ Dio todo igual ☐ Algo no coincidió: _______________________________

### Prueba 2: un caso suyo real (10 minutos) — lo importante

1. Entrar a **Control del detalle del beneficio**.
2. Cargar del detalle del beneficio la **fecha de solicitud** y el **"Haber Rel. Dep."**.
3. En **Probar el promedio de dependencia con las 120 remuneraciones**, tocar **Abrir el PDF del PRPA** y elegir el PRPA del cliente (sirve también escaneado). El PDF **no se guarda ni se sube**.
4. Revisar lo leído contra el PDF, cargar el **tope** (base imponible máxima) si lo tiene y tocar **Calcular el promedio**.
5. Mirar si sale en verde **"coincide al centavo con ANSES"** o en amarillo con la diferencia.

☐ Coincidió al centavo ☐ No coincidió (diferencia: $ ________) ☐ No pudo leer el PDF

### Prueba 3: sacar los casos a Excel y volver a traerlos (5 minutos) — solo con la v0.4.2

1. Guardar el caso de la prueba 1 (**Guardar caso**).
2. Entrar a **Mis casos** → **Exportar todos los casos** → **Exportar todos a Excel**. Abrir el archivo `casos-AAAA-MM-DD.xlsx`: tiene las hojas **Casos** y **Períodos**.
3. En **Mis casos** → **Traer casos**, tocar **Descargar plantilla (CSV)** y abrirla en Excel: son las columnas para cargar casos desde una planilla.
4. Opcional: volver a traer el `.zip` de **Exportar todos en formato Previsión AR**. El programa avisa que el caso **ya está** y no lo marca.

☐ Anduvo y me sirve ☐ Anduvo, pero le falta: _______________ ☐ Algo falló: _______________

### Si algo falla

- Usar **Reportar un problema** (menú de arriba). Envía el texto que se ve en pantalla y, si se marca la casilla, el registro de actividad del programa (no lleva datos de clientes). **No escribir nombres, CUIL ni datos del cliente.**
- La guía completa está en `docs/guia-de-uso.md` (secciones 3, 6, 11 y 12).

### Tres preguntas al terminar

**18. [22]** ¿Le resultó más rápido que hacer la misma prueba en Jáuregui o BlueCorp?
☐ Más rápido ☐ Igual ☐ Más lento

**19. [22]** ¿Lo usaría para los casos de esta semana?
☐ Sí ☐ Sí, si agregan: ______________ ☐ No

**20. [11]** ¿Qué es lo **primero** que le falta?
☐ El Excel del cálculo del haber (para presentar) ☐ Haber inicial completo ☐ Moratorias ☐ Importar desde Jáuregui o BlueCorp ☐ Otra: ______________
