# Investigación para un reajuste completo (12/12/2026)

Pedido del responsable: investigar todo lo que falta para que el programa haga reajustes **completos** (aguinaldo,
autónomos y lo demás que hoy no tiene en cuenta), guardarlo para que el programa lo pueda usar y armar el plan para
implementarlo.

**Esto no es normativa del programa.** Son notas de investigación con fuentes. Ninguna regla de acá se programa sin su
ficha en `docs/normativa/` (regla 2 de CLAUDE.md). Los criterios judiciales los elige el abogado: el programa solo los
ofrece con su fuente (regla 5). Marcas: ✅ norma clara · ⚠️ hay norma o fallo, falta confirmar cómo se aplica · ❓ sin
norma encontrada. Lo que sale de fuentes secundarias está marcado en cada archivo y no sirve solo para una ficha.

## Archivos

| Archivo | Qué tiene |
|---|---|
| [retroactivo-aguinaldo-y-descuentos.md](retroactivo-aguinaldo-y-descuentos.md) | Aguinaldo (art. 31, Ley 24.241), pagos a cuenta, bonos, prescripción (art. 82, Ley 18.037), ganancias, obra social y liquidación de sentencia |
| [autonomos.md](autonomos.md) | Promedio de autónomos (Decreto 679/95), categorías A–J e I–V, MOPRE, reajuste ("Makler", método "Failembogen") |
| [pbu-minimos-movilidad-y-topes.md](pbu-minimos-movilidad-y-topes.md) | PBU reajustada ("Marinati"), piso del 82 % del SMVM, "Sánchez", "Badaro", movilidad 2020-2024 ("Galleta") y topes |
| [indices-y-jurisprudencia.md](indices-y-jurisprudencia.md) | "Elliff", "Blanco", RIPTE, índice oficial R011 por tramos, series del INDEC que harían falta |
| [funciones-de-un-reajuste-completo.md](funciones-de-un-reajuste-completo.md) | Qué módulos ofrecen los programas de liquidación, pensión derivada, régimen 18.037, ejecución de sentencia, honorarios, y tabla función → ¿la tiene hoy? |
| [bonos-previsionales.csv](bonos-previsionales.csv) | Bonos, subsidios, refuerzos y ayudas por decreto, una fila por mes de pago, de 12/2019 a 12/2025 completo (relevado el 14/12/2026, #148) y algunos meses de 2026 (faltan 03 a 08, 10 y 11 de 2026). Cada fila con decreto, artículo del tope, artículo de "no computable", fecha de B.O. y link oficial |
| [rentas-de-referencia-autonomos.csv](rentas-de-referencia-autonomos.csv) | Rentas de referencia de autónomos por categoría, con norma o publicación de ARCA por fila. De 03/2009 a 02/2014, las RG de AFIP que sustituyeron el Anexo III de la RG 2217/2007 (#148). Vacíos con nota: II a V de 03/2007 a 02/2009 y todo 2014 (sin fuente oficial encontrada) |
| [../series-para-reajuste/smvm.csv](../series-para-reajuste/smvm.csv) | Salario mínimo vital y móvil de 01/2018 a 04/2027, con su resolución por fila (se unieron las dos transcripciones el 14/12/2026, #146). 09/2021 a validar (REA-45) |
| [ampo-mopre-pbu.csv](ampo-mopre-pbu.csv) | AMPO, MOPRE y PBU desde 1994: normas identificadas, solo 3 importes verificados |

Los CSV de esta carpeta son **material de trabajo**: todavía no los carga el programa. Cuando una ficha los necesite, se
pasan a `series-para-reajuste/` (o a `ValoresOficiales/`) con el doble control del ADR 0024. Todos usan `;` como
separador y punto como separador decimal (unificado el 14/12/2026, #148). Ningún código ni test los lee hoy.

Las preguntas que salieron de acá ya están en `../preguntas-previsionalista.md`: **REA-19 a REA-44** (y se actualizaron
REA-3 "Marinati" y REA-11 aguinaldo, que ya tienen fuente). Una corrección quedó en `../fuentes-para-reajuste.md`, §8:
las resoluciones que cayeron con "Blanco" no usaban solo el RIPTE, sino un índice combinado.

## Lo más importante que se encontró

1. **El aguinaldo sí tiene norma:** art. 31 de la Ley 24.241 ("prestación anual complementaria"), 50 % en junio y
   diciembre, con proporcional en el semestre del alta. Falta la base (haber del mes o el mayor del semestre) y cómo se
   aplica a la diferencia del retroactivo (REA-19 a REA-22).
2. **Autónomos:** el Decreto 679/95 valora cada mes con la renta de su categoría **vigente a la solicitud** y trae la
   fórmula mixta que ya usa R007. En juicio se usa "Makler" con el método de haberes mínimos. Falta cómo llegan las
   categorías mes a mes (el detalle del beneficio solo trae el promedio) (REA-28 a REA-31).
3. **"Marinati" apareció** (CFSS Sala III, 14/07/2022): el 15 % se mide como merma de la PBU sobre el haber inicial total
   reajustado, que no es la cuenta que parece hacer el programa de referencia (REA-37).
4. **Bonos:** cada decreto dice que no se computan para ningún otro concepto. Lo normal es ignorarlos (REA-24).
5. **Prescripción:** art. 82 de la Ley 18.037, vigente; desde 07/2024 el reclamo administrativo la interrumpe (REA-25).
6. **El índice oficial de hoy (R011)** está armado por tramos (RIPTE 1995-2008, movilidad, RIPTE trimestral desde
   03/2018): aplicar "Elliff" cambia más que el tramo anterior a 2009 (REA-33 y REA-34).
7. **Fallo nuevo "Galleta"** (CFSS Sala II, 13/11/2026, fuente secundaria): Ley 27.426 en lugar de la 27.609 para la
   movilidad de 01/2021 a 06/2024 (REA-36).

## Plan para implementarlo

Cada paso es un issue en GitHub (#145 a #162), en la versión **v0.6 Reajuste completo**. Orden: primero lo que completa la liquidación
que ya hace el programa (retroactivo), después los criterios alternativos del reajuste y al final las funciones nuevas.

**Límite que manda el orden** (CLAUDE.md): no más de dos fichas en "Investigación" esperando al abogado. Hoy están R004
(moratorias, fuera del alcance) y R005. Mientras no se libere un lugar, la IA trabaja en los datos (bloque 0) y en la
hoja de reunión; las fichas nuevas se escriben de a una a medida que el abogado contesta.

**Bloque 0. Datos con norma clara (no esperan al abogado)**
- Hoja de reunión v0.6 con REA-19 a REA-44, ordenada por prioridad.
- Serie del SMVM completa desde 01/2018, con resolución por fila y carga automática (ADR 0024).
- Valores mensuales de ANSES antes de 07/2024 (haber mínimo y máximo, PBU, bases): la ficha R010 ya lo prevé en
  "Vigencia". Los usan el tope de la PC, el piso del 82 % y Makler.
- Rentas de referencia de autónomos 03/2007-02/2015 y bonos 2020-2025, completando los CSV de acá. Hecho el
  14/12/2026 (#148), salvo los vacíos con nota del CSV de rentas (II a V de 03/2007 a 02/2009 y 2014).

**Bloque 1. Completar el retroactivo** (fichas nuevas, una por vez)
- Aguinaldo del percibido, del reclamado y de la diferencia, con sus intereses (art. 31, Ley 24.241).
- Prescripción de dos años con la fecha del reclamo (art. 82, Ley 18.037). Dato nuevo en el caso: fecha del reclamo.
- Pagos a cuenta cargados por el abogado (importe, mes, concepto), con la imputación que él elija.
- Obra social del retroactivo con la escala 3 % / 6 % como alternativa al porcentaje parejo de hoy (REA-10 y REA-22).
- Hoja de ajuste con el % de quita de cada tope y el criterio del 15 % ("Actis Caporale") como opción.

**Bloque 2. Criterios alternativos del reajuste** (opciones que elige el abogado)
- Tramo RIPTE trimestral con atraso como opción de la cadena (R014).
- Piso del 82 % del SMVM en el reclamado (art. 125 bis, Ley 24.241).
- PBU reajustada ("Marinati"): series AMPO/MOPRE e índice a definir con el abogado.
- Movilidad alternativa del haber: Ley 27.426 en 2021-2024 ("Galleta", necesita IPC) y "Badaro" 2002-2006 (índice de
  salarios del INDEC).
- Autónomos: control del promedio como ANSES y reajuste con "Makler". Necesita saber de dónde salen las categorías.

**Bloque 3. Funciones nuevas**
- Ejecución de sentencia: comparar la liquidación de ANSES con la del programa, mes a mes. Necesita un ejemplo
  anonimizado de liquidación de ANSES.
- Pensión derivada (art. 98, Ley 24.241): el reajuste del causante pasa a la pensión.
- Honorarios en UMA (Ley 27.423), si los abogados lo piden.

- **Beneficios de la Ley 18.037/18.038** (jubilaciones y pensiones anteriores al SIPA): **entran en el alcance**
  (decisión del responsable, 14/12/2026, #162). Necesitan ficha propia, series viejas de movilidad e índices y los
  casos de los abogados (REA-44).

**Fuera por ahora, salvo decisión del responsable:** regímenes especiales y moratorias (alcance del 12/12/2026).

Varios pasos cumplen disparadores de arquitectura (datos nuevos en el archivo de caso, combinar reglas): pasan por el
agente `arquitecto-de-software` antes de programarse.
