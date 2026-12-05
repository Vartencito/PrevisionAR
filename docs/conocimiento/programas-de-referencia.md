# Programas de referencia: cómo resuelven los programas comerciales los puntos abiertos

Relevamiento del 2026-12-05, pedido por el responsable. Objetivo: ver si BlueCorp, Jáuregui y otros programas del rubro muestran un criterio que sirva como **convención provisoria (A VALIDAR)** para las preguntas de la hoja v0.3 (`hoja-reunion-v0.3.md`), hasta tener la respuesta del abogado.

## Advertencias (leer antes de usar este archivo)

1. **Estos programas no son fuente normativa.** Lo que hacen sirve, como mucho, de respaldo de una convención marcada A VALIDAR. Si un programa contradice una norma expresa, manda la norma.
2. **Marcas de verificación.** El primer relevamiento salió de resúmenes del buscador, porque la red de la sesión no dejaba abrir los sitios. El mismo 05/12/2026 el responsable habilitó `bluecorp.com.ar`, `rjyp.com.ar`, `portaldeabogados.com`, `casi.com.ar` y `web.cpcecba.org.ar`, y se leyeron las páginas citadas. Lo leído en la página lleva la marca **[verificado]**. Lo que sigue con **[buscador]** no se pudo confirmar en la página: por la regla del proyecto ("un fragmento de buscador no es fuente"), no se cita en una ficha. Quedan sin abrir YouTube, GitHub, alipso.com, mpd.gov.ar, cgcetucuman.org.ar, LinkedIn, Mercado Libre y las calculadoras públicas.
3. **Resultado de la verificación:** las páginas de BlueCorp y de Jáuregui describen **funciones**, no criterios de cálculo. Ninguna dice cómo cuentan los días, cómo redondean ni cómo compensan la edad. Lo nuevo y confirmado está en la sección 0.
4. Lo que viene **del propio repo** (CD-003, reunión del 27/11) está verificado en el repo y se marca **[repo]**.
5. Fecha de consulta de todos los links: **2026-12-05**.
6. Límites legales (ver `marco-legal-del-software.md`): no se copia código, pantallas, manuales ni textos de estos programas; solo se describe con palabras propias qué criterio aplican.

---

## 0. Lo confirmado al abrir las páginas (05/12/2026)

- **BlueCorp pide datos de los hijos y de la AUH para el cálculo del derecho.** El servicio del CASI pide "cantidad de hijos" e "informar si cobró AUH", además de la historia laboral bajada de Mi ANSES. Es un indicio fuerte de que BlueCorp aplica el cómputo por hijos (art. 22 bis), pero la página no dice con qué criterio (preguntas 22 a 35). [verificado: casi.com.ar/SERVICIO3]
- **BlueCorp prorratea** edad y servicios cuando hay servicios especiales o diferenciales mezclados con comunes. [verificado: casi.com.ar/SERVICIO3]
- **Jáuregui (artículo del autor en el foro):** aplica la regla de **no computar más que el tiempo calendario ni más de 12 meses por año calendario**, la misma que ya aplica el motor (pregunta 7 de la hoja v0.3, P-3). Dice además que la compensación de exceso de edad se aplica también al régimen de personas con discapacidad. Para convertir **jornadas** de trabajo discontinuo toma meses de 25 días laborables (300 jornadas por año, × 1,2 para pasar a días corridos). Eso es solo para jornadas u horas, no para períodos continuos. [verificado: portaldeabogados.com, hilo t=109032]
- **Jáuregui, módulo DERECHO JUB:** Leyes 18.037, 18.038, 24.241, 20.475 y 25.362, **moratorias 24.476 y 26.970** (la página no nombra la 27.705) e IPS de Buenos Aires. Cómputos especiales: embarcados, aeronavegantes, capataces, estibadores, trabajo de temporada, docentes de frontera o escuelas diferenciales y productores de seguros. El módulo HABER 24.241 "controla que el haber liquidado por ANSES sea el correcto", la misma idea que R007. [verificado: rjyp.com.ar/sistema-jauregui]
- **BlueCorp, funciones:**
  - importa el PDF de historia laboral, el PRPA (detalle del beneficio) y el detalle de deuda del SICAM;
  - estima el haber al importar la historia laboral;
  - reajusta a partir de un recibo;
  - liquida fallos (Vergara, Marinati, Vargas y el criterio Actis Caporale sobre el tope de la Res. SSS 6/2009);
  - descarga recibos y expedientes de Mi ANSES con la clave del afiliado.

  [verificado: bluecorp.com.ar/web-app.html]
- **BlueCorp, lista de precios:** "Moratoria 27705", "Moratoria 24476 y 27705 Óptima", "Moratoria UCAPS", "Agregar servicios automáticamente", "Cálculo haber inicial en derecho" y "Calcular reajuste PAD". [verificado: bluecorp.com.ar/precios]
- **Corrección:** la página `web.cpcecba.org.ar/?p=54888` es del **Consejo Profesional de Ciencias Económicas de Córdoba**, no del de CABA. Su biblioteca presta el "Sistema de Cálculos Previsionales DERECHOJUB". [verificado]
- `bluecorp.com.ar/NuevaPlataformaBlueCorpWeb` da error 404: hoy no existe.

**Conclusión práctica:** no aparece ningún criterio publicado que obligue a cambiar una convención del motor. Lo confirmado **respalda** dos convenciones actuales: el tope de 12 meses por año calendario y la compensación 2 a 1 en todos los regímenes. También confirma que conviene seguir con R003 (los programas usan los datos de hijos y AUH) y con el control del detalle (R007).

## 1. Fichas por programa

### 1.1 BlueCorp ("BluWeb")

| Campo | Dato | Fuente (tipo) |
|-------|------|---------------|
| Qué es | Empresa argentina de software de cálculo previsional, con unos 20 años en el rubro y sede en CABA. Hoy funciona como plataforma web (BluWeb), sin instalación | [LinkedIn de la empresa](https://ar.linkedin.com/company/bluecorpsoft) (perfil de la empresa) [buscador]; [bluecorp.com.ar/web-app.html](https://www.bluecorp.com.ar/web-app.html) (sitio del producto) [buscador] |
| Quién lo usa | El sitio dice que el Poder Judicial lo usa desde 2020. El Colegio de Abogados de San Isidro (CASI) ofrece cálculos gratuitos hechos con BlueCorp a sus matriculados (aviso del 01/07/2025). Es el programa que usa el abogado del proyecto | [bluecorp.com.ar](https://www.bluecorp.com.ar/) (sitio del producto) [buscador]; [casi.com.ar/SERVICIO3](https://www.casi.com.ar/SERVICIO3) (colegio de abogados) [verificado]; `notas-de-dominio.md` [repo] |
| Licencia y precio | Comercial, cerrado. Hoy cobra por créditos ("BC") por cálculo: por ejemplo, haber reajustado 1 BC, haber inicial en el cálculo del derecho 0,2 BC, importar historia laboral 0,5 BC; las calculadoras de moratoria figuran sin costo. En 2006 la licencia de escritorio costaba $1.600 (dato de foro) | [bluecorp.com.ar/precios](https://www.bluecorp.com.ar/precios) y [/pricing.html](https://www.bluecorp.com.ar/pricing.html) (sitio del producto) [verificado]; [Portal de Abogados, hilo "PROGRAMA BLUE CORP"](https://portaldeabogados.com/foros/viewtopic.php?t=88806) (foro) [buscador] |
| Funciones | Cálculo del derecho (edad y servicios), haber inicial, reajuste por movilidad y retroactivo (también a partir de un recibo, sin rehacer el haber inicial), actualizaciones, liquidación de sentencias | [bluecorp.com.ar](https://www.bluecorp.com.ar/), [services.html](https://www.bluecorp.com.ar/services.html) (sitio del producto) [buscador] |
| Moratorias | Calculadoras "Moratoria 27705", "Moratoria 24476 y 27705 Óptima" y "Moratoria UCAPS". Según un foro, el cálculo del derecho admite aportes por moratoria, por declaración jurada y por exceso de edad | [bluecorp.com.ar/precios](https://www.bluecorp.com.ar/precios) [buscador]; [Portal de Abogados](https://portaldeabogados.com/foros/viewtopic.php?t=88806) (foro) [buscador] |
| Regímenes diferenciales | El aviso del CASI dice que el cálculo del derecho calcula edad y años exigidos cuando hay servicios especiales o diferenciales, **con prorrateo** | [casi.com.ar/SERVICIO3](https://www.casi.com.ar/SERVICIO3) (colegio) [verificado] |
| Importación | Importa del PDF de historia laboral de Mi ANSES los aportes, remuneraciones y rentas, y arma un haber estimado. Hay un ítem aparte "Importar Historia Laboral Servicios". Importa el detalle de deuda del SICAM y genera los servicios autónomos con sus categorías. Lee el PRPA y el expediente digital. Un botón trae de ANSES los haberes cobrados con la clave del afiliado | [web-app.html](https://www.bluecorp.com.ar/web-app.html) (sitio del producto) [verificado]; [publicación de LinkedIn sobre lectura del PRPA](https://es.linkedin.com/posts/bluecorpsoft_lectura-del-prpa-sab%C3%ADas-que-pod%C3%A9s-ingresar-activity-7087171920491667456-XU8y) [buscador] |
| Control contra ANSES | Herramientas para encontrar diferencias con el promedio y las sumas de remuneraciones y rentas del detalle del beneficio de ANSES. Si el haber inicial no coincide, ofrecen ayuda; cuando coincide, lo bloquean para que no se edite por error | [bluecorp.com.ar](https://www.bluecorp.com.ar/) (sitio del producto) [buscador] |
| Índices | Un foro describe que en pantalla se elige el índice (por ejemplo, ISBIC) y los períodos. En CD-003, BlueCorp actualizó según la Circular ANSES 73/2017 y aplicó topes citando la Res. SSS 6/2009, art. 14 | [Portal de Abogados, "interpretación de bluecorp"](https://www.portaldeabogados.com/foros/viewtopic.php?t=38328) (foro) [buscador]; `casos-dorados.md`, CD-003 [repo] |
| Críticas en foros | Soporte posventa flojo, quejas por actualizaciones y licencias, un usuario dice haber tenido más impugnaciones que con otros programas. El foro tiene a BlueCorp como anunciante (posible sesgo en ambos sentidos) | Hilos de [Portal de Abogados](https://portaldeabogados.com/foros/viewtopic.php?p=940350) (foro) [buscador] |

### 1.2 Sistema Jáuregui ("DerechoJub")

| Campo | Dato | Fuente (tipo) |
|-------|------|---------------|
| Qué es | Programa de cálculo previsional de la editorial de la Revista de Jubilaciones y Pensiones (Guillermo J. Jáuregui). Para Windows. Según foros, hecho en Visual Basic 6 | [rjyp.com.ar/sistema-jauregui](https://www.rjyp.com.ar/sistema-jauregui/) y [ServiciosProfesionales/sistema-jauregui.php](https://www.rjyp.com.ar/ServiciosProfesionales/sistema-jauregui.php) (sitio del producto) [buscador]; [Portal de Abogados](https://portaldeabogados.com/foros/viewtopic.php?p=940350) (foro) [buscador] |
| Licencia y precio | Comercial. Una publicación de Mercado Libre lo ofrece con licencia por 12 meses. Precio actual no encontrado. Incluye, según foros, acceso a la revista y una "escuelita" de capacitación para suscriptores | [Mercado Libre](https://articulo.mercadolibre.com.ar/MLA-876787049-sistema-jauregui-software-de-calculos-previsionales-1-vez-_JM) (aviso de venta) [buscador]; [playlist "Escuelita previsional"](https://www.youtube.com/playlist?list=PLvbsmkhKcEWpaPOwSAMFhZHGqdLZ6s7B4) (video) [buscador] |
| Módulos | "DERECHO JUB" (derecho a la jubilación: Leyes 18.037/18.038 para ceses hasta 1994 y 24.241 para posteriores, más regímenes especiales); "HABER LEY 24.241" (proyectar el haber futuro, controlar el que liquidó ANSES y reajustes judiciales); "HABER LEYES 18.037/8". Calcula diferencias adeudadas de períodos no prescriptos con actualización e intereses. Tiene una función de demanda de reajuste modelo | [rjyp.com.ar](https://www.rjyp.com.ar/sistema-jauregui/) (sitio del producto) [verificado]; [video "Demanda de reajuste modelo"](https://www.youtube.com/watch?v=7jMtUjx5Gwc) (video) [buscador] |
| Regímenes especiales | Modelos para las Leyes 14.499, 22.955, 24.016 (docentes), 22.929 (investigadores), 22.731 y 20.475 (personas con discapacidad) | [rjyp.com.ar](https://www.rjyp.com.ar/sistema-jauregui/) (sitio del producto) [verificado] |
| Quién lo usa | El Ministerio Público de la Defensa lo compró (nota de 2015). La biblioteca del CPCE de Córdoba presta "DERECHOJUB" con asistencia a matriculados. El Colegio de Graduados en Ciencias Económicas de Tucumán lo ofreció en 2021 | [mpd.gov.ar](https://www.mpd.gov.ar/index.php/noticias-h/programa-informatico-para-calculos-previsionales-novedades-de-revista-de-jubilaciones-y-pensiones) (organismo público) [buscador]; [web.cpcecba.org.ar](https://web.cpcecba.org.ar/?p=54888) (consejo profesional) [verificado]; [cgcetucuman.org.ar](https://www.cgcetucuman.org.ar/nuevo-servicio-para-nuestros-matriculados-software-de-calculo-para-jubilaciones/) (colegio profesional) [buscador] |
| Tutoriales | Listas de videos por módulo (DERECHO JUB, HABER 24.241, HABER 18.037/8), enlazadas desde el sitio | [playlist DERECHO JUB](https://www.youtube.com/playlist?list=PLvbsmkhKcEWq_OqnYmGz38_zPnyLMbrWp) (video) [buscador] |
| Doctrina del autor sobre cómputo | Artículo "Cómputos especiales de servicios y otras cuestiones" (escrito a partir de su trabajo con capacitación de ANSES): para pasar **jornadas a días corridos** multiplica por 1,2 (300 jornadas posibles por año frente a 360 días corridos); horas → jornadas dividiendo por 8, y después × 1,2. Es doctrina del autor, **no se sabe si el programa lo aplica así** | [alipso.com](https://www.alipso.com/monografias5/computos-especiales-de-servicios-y-otras-cuestiones/) (copia de monografía) [buscador]; [Portal de Abogados, "Cómputos especiales x Dr. Jáuregui"](https://www.portaldeabogados.com/foros/viewtopic.php?t=109032) (foro, artículo del autor) [verificado] |
| Opiniones | Foristas lo describen como completo y con buena atención del autor, más caro que BlueCorp, y con errores que conviene verificar a mano | [Portal de Abogados, "Bluecorp o Jauregui"](https://portaldeabogados.com/foros/viewtopic.php?t=126341) (foro) [buscador] |

### 1.3 Programa "Moreno"

| Campo | Dato | Fuente (tipo) |
|-------|------|---------------|
| Qué es | Programa de cálculo previsional de un estudio (Moreno), con versión de prueba limitada. Según un forista, también en Visual Basic 6. El estudio también hace cálculos por encargo | [Portal de Abogados, "Jauregui o Moreno"](https://www.portaldeabogados.com/foros/viewtopic.php?t=179633) (foro) [buscador] |
| Precio, vigencia, funciones | No encontrado. No se pudo confirmar que siga a la venta | — |

### 1.4 Servicios de colegios y consejos profesionales

| Servicio | Qué hace | Fuente (tipo) |
|----------|----------|---------------|
| CASI (Colegio de Abogados de San Isidro) | Cálculo gratuito del derecho, del haber y de reajustes con BlueCorp, con turno por correo. Pide las sentencias aplicables. Dice que algunos juzgados federales piden el cálculo antes de dar traslado de la demanda | [casi.com.ar/SERVICIO3](https://www.casi.com.ar/SERVICIO3) [verificado] |
| CPCE Córdoba (Consejo Profesional de Ciencias Económicas de Córdoba; el dominio `cpcecba` corresponde a Córdoba) | La biblioteca presta el sistema DERECHOJUB (Jáuregui) con asistencia | [web.cpcecba.org.ar/?p=54888](https://web.cpcecba.org.ar/?p=54888) [verificado] |
| ADAP (Asociación de Abogados Previsionalistas) | Según un forista, cobraba por cálculo hecho a pedido. Sin datos actuales | [Portal de Abogados](https://portaldeabogados.com/foros/viewtopic.php?p=87804) (foro) [buscador] |

No se encontraron planillas propias de colegios de abogados ni calculadoras de consejos profesionales con criterios publicados.

### 1.5 Calculadoras gratuitas para el público

`servidos.ar/calculadora-jubilacion`, `hacecuentas.com`, `calcularsueldo.com.ar`: estiman edad, años de aportes y haber, y una distingue jubilación ordinaria, PEA y PUAM. Son orientativas, para el público, sin criterios publicados sobre los puntos de la hoja. Una calculadora de terceros (citada en un resultado sobre la historia laboral) toma cada trabajo desde el primer día del mes de inicio hasta el último del mes de fin y junta los días sobrantes de a 30: **es criterio de esa herramienta, no de ANSES**.
Fuentes: [servidos.ar](https://servidos.ar/calculadora-jubilacion), [hacecuentas.com](https://hacecuentas.com/simulador-jubilacion-anses), [calcularsueldo.com.ar](https://calcularsueldo.com.ar/jubilaciones/calcular-jubilacion), [espaciolegal.ar](https://espaciolegal.ar/previsional/contador-de-aportes/) (sitios de divulgación) [buscador].

### 1.6 Otros proyectos de código abierto

| Proyecto | Dato | Fuente (tipo) |
|----------|------|---------------|
| JPG-Informatica-Previsional (GitHub) | Calcula el derecho para ANSES y la caja de Santa Fe. Compensación de edad por servicios **configurable**, por defecto 2 años de edad por 1 de servicio. Los regímenes diferenciales sin requisitos cargados quedan como "evaluación manual". El autor advierte que hay que validarlos | [github.com/juanpablogianastacio-svg/JPG-Informatica-Previsional](https://github.com/juanpablogianastacio-svg/JPG-Informatica-Previsional) (repositorio) [buscador] |
| Iusia (GitHub) | Motor de haber inicial con trazabilidad. Un PR menciona duraciones en meses de 30 días y la compensación 2 a 1 del art. 19. Tiene un issue abierto sobre la compensación en regímenes diferenciales | [PR #23](https://github.com/TheChosenOneReturns/Iusia/pull/23), [issue #94](https://github.com/TheChosenOneReturns/Iusia/issues/94) (repositorio) [buscador] |

Son proyectos sin validación conocida: valen todavía menos que los comerciales como respaldo.

---

## 2. Tabla: punto de la hoja v0.3 → qué hace cada programa

Leyenda de la última columna: **Norma** = qué dice la norma ya relevada en las fichas; **Motor** = qué hace hoy Previsión AR.

| # hoja v0.3 | Punto | BlueCorp | Jáuregui | Otros | ¿Coincide con la norma o con el motor? |
|---|-------|----------|----------|-------|----------------------------------------|
| 76 (P-41, P-1, P-14) | Días y meses: 30/360, día 31, febrero, suma de días de distintos períodos | Según el abogado (27/11), meses de 30 días [repo]. En CD-003 BlueCorp **no calculó** los tiempos: copió los que cargó el operador [repo]. Sitio y foros: **no encontrado** | **No encontrado** cómo cuenta el programa. **El "20 días = 1 mes" no se pudo confirmar**: no apareció en ninguna fuente. Lo más cercano es la doctrina del autor: año de 360 días corridos (300 jornadas × 1,2) para pasar jornadas a días | Una calculadora pública junta días sueltos de a 30. Iusia usa meses de 30 días [buscador] | Norma: no hay norma que fije el método (R001, pregunta 1). Motor: meses calendario y días sueltos sumados de a 30 (columna "Actual"). Lo poco que hay apunta a meses de 30 días, pero ninguna fuente resuelve el día 31 ni febrero |
| 73 (P-42) | Fracción de 6 meses exactos (PC/PAP) | 6 meses exactos **no** suman el año ([dato privado] → 18) [repo, CD-003] | No encontrado | — | Coincide con la letra de la ley ("fracción mayor de seis meses", art. 24 inc. a) y con el motor (R007) |
| 74 (P-36) | Tope de 35 años en la PAP | No encontrado | No encontrado | Un foro dice que en autónomos se computan categorías hasta 35 años: eso es la PC (art. 24 inc. b), no la PAP [buscador] | Motor: PAP sin tope (R007, A VALIDAR). Sin respaldo de programas |
| 1 (P-35) | Truncar o redondear centavos | No encontrado. En CD-001 sus importes difieren de los de ANSES en centavos [repo] | No encontrado | — | Motor: trunca (cinco cuentas de ANSES dan truncado; R007). Los programas no aportan |
| 75 (P-43) | Compensación de edad 2 a 1, en meses | El cálculo del derecho admite "exceso de edad" como fuente de servicios (foro). Cómo lo cuenta: no encontrado | No encontrado | JPG: 2 de edad por 1 de servicio, configurable. Iusia: 2 a 1. Material de curso: 2 meses de exceso dan 1 mes, y la fracción también compensa [buscador] | Coincide con la ley (art. 19) y con el motor (R002: meses ÷ 2 sin redondear hacia arriba). **Ningún programa encontrado usa 12 × 2** como dijo el abogado |
| 2 (R005-P5) | Simultáneos dependencia + autónomo, en tiempo y en promedio | Genera servicios autónomos desde el SICAM para el derecho; cómo pondera los simultáneos: no encontrado | No encontrado | — | Motor: tiempo una vez, suma de promedios (cierra con CD-002). Sin respaldo de programas |
| 77 (P-8) | Corte PC/PAP: 01/07 o 15/07/1994 | No encontrado | No encontrado | — | Motor: corte 01/07/1994. Norma: Decreto 679/95 (PAP desde julio) frente a Decreto 56/94 (vigencia 15/07). Sigue abierto |
| 4 (P-15) | Edad el día del cumpleaños; 29/02 | No encontrado | No encontrado | — | Motor: el día del cumpleaños; 29/02 → 28/02 (CCyC art. 6). Sin respaldo de programas |
| 5 (P-5) | Edad mínima de cómputo 16/18 | No encontrado | No encontrado | — | Norma: Ley 18.037 t.o. 1976, art. 14, dice 16 (R001). El motor no aplica edad mínima. La UCAP cuenta desde los 18 (R004) |
| 22-35 | Años por hijo | Para el cálculo del derecho pide "cantidad de hijos" e "informar si cobró AUH" (servicio del CASI) [verificado]. El criterio no está publicado | No encontrado | — | Sin respaldo de programas |
| 50-63 | Moratorias | Calculadoras de Ley 27.705, combinación "24.476 y 27.705 Óptima" y UCAP. El costo de la moratoria se descuenta del cálculo del derecho [buscador] | No encontrado | — | El nombre "24.476 y 27.705 Óptima" **sugiere** que BlueCorp combina las dos leyes en la misma persona (pregunta 52), pero no se vio cómo. Las demás preguntas: sin respaldo |
| 36-49 | PEA y PUAM | No encontrado | No encontrado | Una calculadora pública distingue ordinaria, PEA y PUAM, sin criterios publicados | Sin respaldo de programas |
| 8-11 | Aviso de régimen diferencial | Calcula edad y servicios exigidos con **prorrateo** cuando hay servicios especiales o diferenciales (aviso del CASI) | Modelos para 14.499, 22.955, 24.016, 22.929, 22.731 y 20.475 | JPG: regímenes sin datos → "evaluación manual" | BlueCorp y Jáuregui siguen calculando regímenes especiales, lo que **sugiere** que se aplican (pregunta 9), pero no prueba qué hace hoy ANSES. Ninguno muestra un aviso por edad como el de R008 |
| 79 (P-45) | Divisor con menos de 120 meses | No encontrado | No encontrado | Un forista dice que "otro programa" toma solas las últimas 120 sin borrar las sobrantes | Norma: Decreto 679/95, dividir por 120. Sin respaldo de programas |
| 78 (P-44) | Monotributo en el promedio | Importa rentas y categorías de la historia laboral y del SICAM; tratamiento del monotributo: no encontrado | No encontrado | Un foro (antiguo) dice que el monotributo de 11/1998 a 03/2000 entra con rentas y que el posterior no da PAP salvo aporte adicional | Sin respaldo de programas. El dato de foro coincide con lo que dijo el video del análisis de haber, no con el abogado |
| 21, 67, 72 | Índice de actualización | Elección de índice en pantalla (por ejemplo, ISBIC) según un foro. En CD-003 usó la Circular ANSES 73/2017 [repo] | Un foro dice que el programa adopta un método de actualización de la jurisprudencia, sin decir cuál | — | Muestra que los programas ofrecen el índice oficial **y** los de los fallos: coincide con la idea de que el abogado elige (pregunta 72) |
| 80 (P-1 de R005) | PBU con años de más de 30 | En CD-003 informa "años de aporte para la PBU: 36" [repo] | No encontrado | Comentario jurídico: el 1 % por año sobre 30 rigió hasta el 28/02/2009 y desde la Ley 26.417 la PBU es suma fija | **Contradice la norma vigente** si se usa para pedidos posteriores a 03/2009 (art. 20 según Ley 26.417): ya señalado en `analisis-videos-haber.md`. Puede ser un dato que BlueCorp muestra por los casos anteriores a 2009 |
| 64-66 | Orden de topes y tope de 420 meses | Aplica topes de la PC, de la remuneración sujeta a aportes y de la remuneración actualizada (Res. SSS 6/2009, art. 14) [repo, CD-003]. Un forista dice que el programa llama "art. 25/Res. 6" al tope sobre la remuneración actualizada | No encontrado | — | El tope sobre la remuneración actualizada está discutido en la Cámara Federal de la Seguridad Social (casos citados en el resultado del buscador). El orden exacto: no encontrado |

---

## 3. Recomendación de convención provisoria por punto (todas A VALIDAR)

No son decisiones: son propuestas para el responsable. La regla general que sale del relevamiento es que **los programas casi no publican sus criterios**, así que en la mayoría de los puntos no hay con qué cambiar lo que ya hace el motor.

| # hoja v0.3 | Propuesta provisoria | Respaldo | Fuerza del respaldo |
|---|----------------------|----------|---------------------|
| 76 | **Mantener el método actual** del motor hasta la respuesta P-41. Si el responsable prefiere alinear con BlueCorp, el 30/360 es la única alternativa con algún respaldo (dicho del abogado sobre BlueCorp; año de 360 días en la doctrina de Jáuregui), pero ese respaldo no resuelve el día 31 ni febrero | Reunión 27/11 [repo]; doctrina de Jáuregui [buscador] | Débil |
| 73 | **6 meses exactos no suman el año** (ya es la convención del motor) | Letra de la ley + BlueCorp en CD-003 [repo] | Media (ley + un programa) |
| 74 | PAP **sin tope** de 35 (ya es la convención) | Decreto 679/95 y art. 30 (R007). Ningún programa lo contradice ni lo confirma | Solo norma |
| 1 | **Truncar** centavos (ya es la convención) | Cuentas de ANSES en CD-001, CD-002 y CD-004 [repo] | Media (por casos de ANSES, no por programas) |
| 75 | **12 ÷ 2**, en meses, sin redondear hacia arriba (ya es la convención) | Art. 19; dos proyectos libres y material de curso usan 2 a 1 [buscador] | Fuerte en la norma; los programas solo acompañan |
| 2 | Tiempo una vez, suma de promedios (ya es la convención) | CD-002 [repo]. Sin dato de programas | Media (por caso de ANSES) |
| 77 | Mantener corte 01/07/1994 | Decreto 679/95 (R001). Sin dato de programas | Solo norma, con duda abierta |
| 4 | Día del cumpleaños; 29/02 → 28/02 | CCyC art. 6 (R002). Sin dato de programas | Solo norma general |
| 5 | Sin cambios. Si se implementa una edad mínima, usar 16 (Ley 18.037 t.o. 1976, art. 14), marcada A VALIDAR | R001. Sin dato de programas | Solo norma, con duda de aplicación |
| 22-35 | Sin cambios: seguir con R003 tal como está | Sin dato de programas | — |
| 50-63 | Sin cambios. Anotar como pista para la pregunta 52 que BlueCorp tiene una calculadora que **combina** 24.476 y 27.705 | Lista de precios de BlueCorp [buscador] | Débil (solo el nombre de la función) |
| 36-49 | Sin cambios: seguir con R006 | Sin dato de programas | — |
| 8-11 | Mantener el aviso de R008. Pista para una función futura: BlueCorp **prorratea** edad y servicios cuando hay servicios diferenciales mezclados con comunes | Aviso del CASI [buscador] | Débil |
| 79 | Dividir por 120 (Decreto 679/95) hasta la respuesta | Sin dato de programas | Solo norma |
| 78 | Sin convención: es función futura (R005) | Solo un foro antiguo | — |
| 21, 67, 72 | Para R005: dejar que el abogado **elija el índice** (oficial o el de la sentencia), como hacen BlueCorp y Jáuregui | Foros [buscador]; CD-003 [repo] | Débil a media |
| 80 | PBU como suma fija sin plus por años (art. 20 vigente). **No seguir** el dato "años para la PBU" de BlueCorp para pedidos posteriores a 03/2009 | Ley 26.417 (R005) | Norma expresa: manda sobre el programa |
| 64-66 | Sin convención nueva. Mantener los topes de R007 con aviso | CD-003 [repo] | — |

---

**Para confirmar estas convenciones con BlueCorp:** `casos-para-comparar-con-bluecorp.md` trae 14 casos ficticios, con lo que da Previsión AR, para que alguien con BlueCorp (el abogado o el servicio del CASI) anote lo que da ese programa.

## 4. Lo que no se pudo averiguar

- **Páginas sin abrir:** YouTube (tutoriales), GitHub (proyectos libres), alipso.com, LinkedIn, Mercado Libre y las calculadoras públicas. Lo que viene de ellas sigue como [buscador].
- **Jáuregui y los "20 días":** no se encontró ninguna fuente que diga que el programa toma 20 días como un mes. Tampoco cómo cuenta el día 31 o febrero.
- **BlueCorp, cómputo de días:** no se encontró en su sitio ni en foros. El único dato sigue siendo lo que dijo el abogado.
- **Ningún programa muestra** cómo trata: la edad el día del cumpleaños y el 29/02, la edad mínima de cómputo, el corte del 01/07 al 14/07/1994, el redondeo de centavos, el tope de la PAP, el divisor con menos de 120 meses, el orden de los topes, los años por hijo, la PEA ni la PUAM.
- **Manuales:** no se encontró ningún manual público de BlueCorp ni de Jáuregui. Los tutoriales en video existen (listas de YouTube enlazadas arriba), pero no se pudieron ver ni leer sus transcripciones.
- **Precio actual** de Jáuregui y Moreno, y vigencia de Moreno.
- **Planillas de colegios de abogados** propias: no se encontraron; los colegios usan BlueCorp (CASI) o Jáuregui (CPCECABA, CGCE Tucumán).

## 5. Funciones de los programas que podrían valer la pena (para el roadmap, no para el MVP)

Ideas sacadas de lo que ofrecen; cada una necesita su requisito y la aprobación del responsable:

- **Importar el PDF de historia laboral de Mi ANSES** (BlueCorp lo hace con períodos, remuneraciones y rentas). Coincide con la etapa 2 de la visión.
- **Importar el detalle de deuda del SICAM** para armar los servicios autónomos con sus categorías.
- **Leer el PRPA** y comparar el promedio y las sumas con el detalle del beneficio de ANSES (Previsión AR ya tiene R007, que va en esa línea).
- **"Congelar" el haber inicial** cuando coincide con el de ANSES, para no editarlo por error.
- **Elegir el índice** de actualización según la sentencia, con trazabilidad.
- **Escrito modelo** (demanda de reajuste) armado con los datos del caso (Jáuregui).
- **No conviene copiar:** el botón de BlueCorp que entra a ANSES con la **clave del afiliado**. Choca con la decisión del 27/11 de no usar contraseñas de terceros y con la regla de privacidad.
