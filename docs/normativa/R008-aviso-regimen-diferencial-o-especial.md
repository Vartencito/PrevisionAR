# R008 — Aviso de posible régimen diferencial o especial

- **Estado:** Borrador revisado (ADR 0010) — **implementada** el 2026-12-05 (`Avisos/AvisoDeRegimenDiferencial`, evaluada por el orquestador `EvaluacionDeDerecho`), con pantalla e informe. La edad de 50 años sigue A VALIDAR (R008-3)
- **Validada por:** (pendiente: responsable y previsionalista)
- **Tarea:** issue #42 (versión v0.2)
- **Alcance:** solo un **aviso** para el abogado. El programa **no calcula** ningún régimen diferencial ni especial, ni decide si la persona está comprendida en alguno.
- **Depende de:** R002 (requisitos de la PBU: edad, servicios y resultado).
- **Fecha de consulta de todas las fuentes:** 05/12/2026. Textos leídos en argentina.gob.ar (Normativa) y en la biblioteca de ARCA. InfoLEG y el Boletín Oficial no se pudieron abrir desde la sesión.

## Para qué sirve

Muchas actividades tienen un régimen propio que pide menos edad o menos años, o cuenta el tiempo de otra forma. Si el programa solo conoce el régimen general, a esas personas les dice "no tiene derecho" aunque puedan tenerlo. Dos casos reales del proyecto (CD-002, varón jubilado con 55 años, y CD-004, mujer con 50 años) muestran que pasa. El aviso evita que el abogado tome ese "no" como definitivo.

## Norma y fuente

### A. Base general: los regímenes diferenciales siguen vigentes dentro del SIPA

| Norma | Qué aporta | Cita breve | Fuente |
|-------|-----------|------------|--------|
| Ley 24.241, art. 157 | El Poder Ejecutivo debía proponer la lista de actividades con tratamiento particular. **Hasta que el Congreso dicte esa ley, siguen vigentes las disposiciones de la Ley 24.175** (que prorrogó los regímenes diferenciales) y el Decreto 1021/74 | "continúan vigentes las disposiciones de la Ley Nº 24.175 y prorrogados los plazos allí establecidos" | [argentina.gob.ar, texto actualizado](https://www.argentina.gob.ar/normativa/nacional/ley-24241-639/actualizacion) |
| Decreto 4257/68, art. 10 | En la certificación de servicios, el empleador debe indicar en qué artículo del decreto está comprendida la tarea y, si corresponde, la disposición que la declaró insalubre | "el empleador deberá hacer constar expresamente la norma del presente en que se encuentren comprendidas" | [argentina.gob.ar, texto original](https://www.argentina.gob.ar/normativa/nacional/norma-170834/texto) |

### B. Lista de referencia (no exhaustiva)

Se muestran como ejemplos en el aviso. **Edad y años son solo informativos: el programa no los usa para calcular nada.**

| Régimen | Tipo | Norma | Edad y años (referencia) | Fuente |
|---------|------|-------|--------------------------|--------|
| Tareas penosas, riesgosas o insalubres: contacto con pacientes en infecto-contagiosas y hospitales psiquiátricos; cámaras frías; ferroviarios de conducción; choferes de colectivos de líneas regulares; minería a cielo abierto; ambientes declarados insalubres | Diferencial | Decreto 4257/68, art. 1 | 55 años varones, 52 mujeres; 30 años de servicios | [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-170834/texto) |
| Laminación, acería y fundición; minas subterráneas | Diferencial | Decreto 4257/68, art. 2 (inc. a sustituido por el Decreto 2338/69) | 50 años; 25 años de servicios | Ídem · [Decreto 2338/69](https://www.argentina.gob.ar/normativa/nacional/norma-170972/texto) |
| Aeronavegantes | Diferencial | Decreto 4257/68, art. 3 | 50 años; 30 años de servicios, con bonificación por horas de vuelo (hasta el 50 % del total) | Ídem |
| Antártida e Islas del Atlántico Sur | Diferencial | Decreto 4257/68, art. 4 | 55 años; 30 años de servicios; el tiempo se computa doble | Ídem |
| Industria de la construcción | Diferencial | Ley 26.494, arts. 1 y 3 | 55 años sin distinción de sexo; 300 meses con aportes, con al menos el 80 % de los últimos 180 meses en la construcción. Varones: 60 años el primer año de vigencia, 57 el segundo y 56 el tercero | [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/ley-26494-152510/texto) |
| Trabajo agrario | Especial | Ley 26.727, arts. 78 y 79 | 57 años sin distinción de sexo; 25 años de servicios con aportes. Si alternó con otras tareas, se prorratea | [argentina.gob.ar, texto actualizado](https://www.argentina.gob.ar/normativa/nacional/192152/actualizacion) |
| Docentes (inicial, primario, medio, técnico y superior no universitario) | Especial | Ley 24.016, art. 3 | 60 años varones, 57 mujeres; 25 años de servicios, 10 frente a alumnos (sin esos 10, 30 años). Escuelas muy desfavorables o de educación especial: 4 años por cada 3 | [argentina.gob.ar](https://www.argentina.gob.ar/normativa/nacional/norma-415/texto) |
| Investigadores científicos y tecnológicos | Especial | Ley 22.929, arts. 3 y 4 | Igual edad que el régimen general (65 y 60) y 30 años; 15 continuos o 20 discontinuos en la actividad. **No baja la edad: cambia el haber** | [Biblioteca ARCA](https://biblioteca.afip.gob.ar/dcp/LEY_C_022929_1983_09_27) |
| Magistrados y funcionarios del Poder Judicial y del Ministerio Público de la Nación | Especial | Ley 24.018, arts. 8 y 9 (texto de la Ley 27.546) | Igual edad que el régimen general (65 y 60) y 30 años con aportes, más requisitos propios. **No baja la edad: cambia el haber (82 %)** | [argentina.gob.ar, texto actualizado](https://www.argentina.gob.ar/normativa/nacional/norma-417/actualizacion) |
| Profesionales y auxiliares expuestos a rayos X y radiaciones | Diferencial | Ley 16.611, art. 1 | 20 años de servicios efectivos, sin edad mínima en el texto | [argentina.gob.ar, texto original](https://www.argentina.gob.ar/normativa/nacional/ley-16611-231271/texto) |

**No entran en la lista** porque no se pudo leer la norma en una fuente oficial: dragado y balizamiento (se cita el Decreto 1852/75), choferes de carga (se cita la Ley 20.740), Ballet Estable del Teatro Colón (ordenanzas de la Ciudad de Buenos Aires, no nacionales), servicio exterior (Ley 22.731) y subte (no se encontró norma nacional). El aviso es genérico, así que la lista no tiene que estar completa.

## Vigencia

- **Base general:** el art. 157 de la Ley 24.241 está vigente en el texto actualizado al 05/12/2026.
- **Decreto 4257/68:** se leyó el **texto original** (1968), con una modificación verificada (Decreto 2338/69). **Confirmar** que la Ley 24.175 lo incluye entre los regímenes prorrogados y que no hay otras modificaciones (pregunta R008-1).
- **Ley 24.016 (docentes) y Ley 22.929 (investigadores):** la Ley 24.241 (art. 168) y el Decreto 78/94 los dieron por derogados. Después se restablecieron: el Decreto 137/2005 para docentes, y la biblioteca de ARCA marca la Ley 22.929 como "Vigente", con un fallo de la Corte (Fallos 322:752) a favor. **Confirmar** con el abogado que ANSES los aplica hoy (R008-1).
- **Ley 16.611 (radiología):** es de 1964, anterior a la Ley 24.241. No se encontró su situación actual: **no se sabe si sigue vigente** (R008-1).
- **Reformas recientes:** hay notas de prensa de 2026 sobre proyectos para eliminar o unificar regímenes diferenciales. **No se encontró ninguna ley ni decreto sancionado** en argentina.gob.ar. Hay que confirmarlo antes de publicar la versión (R008-2).

## Modificaciones

| Fecha | Norma | Qué cambió |
|-------|-------|-----------|
| 16/05/1969 | Decreto 2338/69 | Sustituye el art. 2 inc. a del Decreto 4257/68: laminación, acería y fundición ya no necesitan declaración de insalubridad, alcanza con el ambiente de alta temperatura |
| 2009 | Ley 26.494 | Crea el régimen diferencial de la construcción |
| 2011 | Ley 26.727 | Régimen de trabajo agrario, con jubilación a los 57 años |
| 2020 | Ley 27.546 | Modifica la Ley 24.018 (judiciales) |

## Excepciones

- **Los regímenes que no bajan la edad** (investigadores, judiciales) no se detectan por la edad: solo por la respuesta del abogado sobre la actividad (criterio 1).
- **Autónomos:** el Decreto 4257/68 (art. 5) solo comprende a trabajadores en relación de dependencia. El aviso no lo distingue: es genérico.
- **Moratoria:** no se sabe si una moratoria se puede combinar con un régimen diferencial (CD-004 parece hacerlo). Pregunta R008-4.

## Enunciado

El programa muestra el aviso **"Puede corresponder un régimen diferencial o especial. Este programa no lo calcula: verificá la actividad con la certificación de servicios."** en dos situaciones:

1. **El abogado indica que la persona trabajó en una actividad con régimen diferencial o especial.** Se avisa siempre, aunque cumpla el régimen general: un régimen especial puede dar un haber mejor (docentes, judiciales, investigadores).
2. **La persona no cumple los requisitos del régimen general (R002) y tiene 50 años o más.** Puede que sí los cumpla en un régimen con menos edad o menos años.

El aviso acompaña al resultado de R002 y no lo cambia: si R002 dice "no tiene derecho", sigue diciéndolo. Incluye la lista de referencia (sección B) con la norma de cada régimen y aclara que no es completa.

## Datos de entrada

- **Nuevo:** "¿Trabajó en alguna actividad con régimen diferencial o especial?" Sí | No. Por defecto, **No**.
- Ya existentes: el resultado de R002 (si tiene derecho) y la edad cumplida a la fecha de cálculo que calcula R002.

## Convenciones (A VALIDAR)

| Punto | Decisión propuesta | Respaldo |
|-------|-------------------|----------|
| Edad mínima para avisar sin que el abogado marque la actividad | **50 años** cumplidos a la fecha de cálculo, contando el día del cumpleaños (igual que R002) | Es la menor edad de los regímenes **nacionales** verificados (Decreto 4257/68, arts. 2 y 3). Avisar desde cualquier edad llenaría de avisos los casos de gente joven. **A VALIDAR (R008-3)** |
| Qué falta del régimen general | Se avisa si R002 da "no tiene derecho" **por cualquier motivo** (falta edad, faltan servicios o ambas cosas) | Los regímenes de la lista piden menos edad o menos años (25 en lugar de 30). Separar los motivos no aporta nada a un aviso genérico. **A VALIDAR** |
| Respuesta del abogado | Dos opciones (Sí / No), con No por defecto. Sin "No sé": quien no sabe deja No, y el aviso por edad igual funciona | Más simple. La actividad se prueba con la certificación de servicios (art. 10 del Decreto 4257/68), no con la palabra de la persona |
| Dónde se evalúa | En el motor, como regla R008, **después** de R002 | Mantiene la trazabilidad. Es una regla que depende del resultado de otra, el mismo caso que R006 en el ADR 0008: ver "Antes de implementar" |

## Criterios de aceptación

1. **Actividad indicada.** Dado que el abogado marca "Sí", entonces se muestra el aviso, tenga o no derecho según R002.
2. **Sin actividad y con derecho.** Dado "No" y que R002 da "tiene derecho", entonces no hay aviso.
3. **Sin actividad, sin derecho y 50 años o más.** Dado "No", R002 da "no tiene derecho" y la persona tiene 50 años o más, entonces se muestra el aviso.
4. **Menos de 50 años.** Dado "No", R002 da "no tiene derecho" y la persona tiene menos de 50 años, entonces no hay aviso (A VALIDAR, R008-3).
5. **Cumple 50 ese día.** Dada una fecha de cálculo igual al día en que cumple 50, entonces cuenta como 50 años.
6. **No cambia R002.** El aviso nunca cambia el resultado de R002 ni dice que la persona tiene derecho por otro régimen.
7. **Contenido del aviso.** El aviso dice que el programa no calcula esos regímenes, que la actividad se acredita con la certificación de servicios y muestra la lista de referencia con la norma de cada régimen, aclarando que no es completa.
8. **Trazabilidad.** El aviso indica la regla R008 y por qué se mostró (actividad indicada, o no cumple el régimen general con 50 años o más).

## Casos de prueba

Fecha de cálculo para todos: **01/01/2026**. "Servicios" = un período con aportes en relación de dependencia. Los resultados de R002 salen de sus propias reglas (ver R002).

| # | Persona | Servicios | Actividad | R002 | Resultado esperado | Fuente del caso |
|---|---------|-----------|-----------|------|--------------------|-----------------|
| 1 | Hombre, nacido 15/03/1960 (65a 9m) | 01/01/1990–31/12/2019 (360 meses) | Sí | Tiene derecho | **Aviso**, motivo: actividad indicada. R002 sigue diciendo "tiene derecho" | Construido (criterios 1 y 6) |
| 2 | Hombre, nacido 15/03/1960 (65a 9m) | 01/01/1990–31/12/2019 (360 meses) | No | Tiene derecho | **Sin aviso** | Construido (criterio 2) |
| 3 | Hombre, nacido 01/01/1970 (56a 0m) | 01/01/2001–31/12/2025 (300 meses) | No | No tiene derecho (falta edad) | **Aviso**, motivo: no cumple el régimen general y tiene 50 años o más | Construido (criterio 3; edad y años como en la construcción) |
| 4 | Mujer, nacida 01/01/1964 (62a 0m) | 01/01/2001–31/12/2025 (300 meses: faltan 60) | No | No tiene derecho (compensa 12 de 60 meses) | **Aviso**, motivo: no cumple el régimen general y tiene 50 años o más | Construido (criterio 3; caso de faltan servicios) |
| 5 | Mujer, nacida 01/01/1976 (cumple 50 ese día) | 01/01/2006–31/12/2025 (240 meses) | No | No tiene derecho | **Aviso** | Construido (criterio 5) |
| 6 | Mujer, nacida 02/01/1976 (49a 11m) | 01/01/2006–31/12/2025 (240 meses) | No | No tiene derecho | **Sin aviso** (le falta un día para los 50) | Construido (criterio 4, **A VALIDAR R008-3**) |
| 7 | Mujer, nacida 02/01/1976 (49a 11m) | 01/01/2006–31/12/2025 (240 meses) | Sí | No tiene derecho | **Aviso**, motivo: actividad indicada. R002 sigue diciendo "no tiene derecho" | Construido (criterios 1 y 6) |

Cuentas a mano: caso 4, la mujer tiene 24 meses de edad excedente (62a menos 60a); 24 ÷ 2 = 12 meses compensados, menos que los 60 que faltan. Caso 6: el 01/01/2026 todavía no cumplió 50 (los cumple el 02/01/2026); tiene 49 años y 11 meses cumplidos.

## Antes de implementar

- **Revisión:** hecha el 2026-12-05 (delegada, ADR 0010). Evidencia: cada norma de la lista se leyó en argentina.gob.ar o en la biblioteca de ARCA, con link; las edades de los casos 1 a 7 se rehicieron a mano con la convención de R002. La edad de 50 años es una decisión de uso: queda en una sola constante, marcada A VALIDAR, hasta la respuesta R008-3.
- **Arquitectura:** R008 se evalúa después de R002 y según su resultado. Entra por el orquestador `EvaluacionDeDerecho` del ADR 0008 (aceptado el 2026-12-05, con este ajuste), así la Web no decide el orden de las reglas.
- **Pantalla y archivo de caso:** la pregunta nueva va en el formulario y se guarda en el archivo del caso (ADR 0007). El archivo de casos viejos no la trae: se lee como "No".

## Preguntas abiertas

En `docs/conocimiento/preguntas-previsionalista.md`, sección R008 (R008-1 a R008-4). También aportan datos a P-32 y P-34 (CD-002 y CD-004).
