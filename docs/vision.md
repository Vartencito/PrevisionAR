# Visión

## Problema

Los abogados previsionalistas de Argentina dependen de plataformas comerciales pagas para sus cálculos (cómputo de servicios, haber, reajustes, retroactivos). Son cajas negras: no muestran cómo calculan ni qué normativa aplican.

## Propuesta

Una herramienta gratuita, local y transparente, donde cada cálculo se pueda auditar paso a paso con la norma que lo respalda.

## Referentes a estudiar

BlueCorp, JubiLex, Universo Prev, PreviProrrata, Sistema Jauregui, Sistema Moreno, Júbilo.

## Etapas

### Etapa 1: Motor previsional
- Cómputo de servicios y aportes
- Derecho jubilatorio
- Edad y prorrateos
- Superposiciones
- Régimen general; luego regímenes especiales
- Informes auditables

### Etapa 2: Automatización documental
- Historias laborales de ANSES
- Recibos de sueldo
- OCR / IA para extracción de datos
- Validación humana obligatoria

### Etapa 3: Plataforma integral
- Reajustes, retroactivos e intereses
- Ejecución de sentencias
- Cajas provinciales
- Gestión de clientes y expedientes

## Reglas de trabajo

- No se desarrolla sin requisitos y criterios de aceptación.
- No se inventa normativa: cada regla tiene fuente verificable (ver `normativa/`).
- La interpretación jurídica relevante la validan previsionalistas.
- Pruebas unitarias, de integración y de regresión.
- Cambios en visión, licencia, privacidad, arquitectura central o reglas validadas requieren aprobación del responsable del proyecto.

## MVP (aprobado 2026-11-26)

Cómputo de servicios del régimen general:
1. Carga manual de historia laboral
2. Cómputo de servicios (años, meses, días)
3. Detección de superposiciones
4. Verificación de requisitos básicos (Ley 24.241), sin moratorias ni regímenes especiales
5. Informe auditable

Fuera del MVP: cálculo del haber, moratorias, regímenes especiales, OCR/IA, base de datos, reajustes, retroactivos.

## Pendiente

- [x] Definir alcance del MVP
- [ ] R001 — Cómputo de servicios con aportes (implementada; falta validar la convención de días con previsionalista)
- [ ] R002 — Requisitos de edad y servicios para la PBU (implementada; falta validar redondeos con previsionalista)
- [ ] R003 — Cómputo de servicios por hijos (borrador con criterios y casos; falta validar con previsionalista)
- [ ] R004 — Moratorias (en investigación)
- [ ] R005 — Haber inicial: PBU, PC y PAP (en investigación)
- [ ] R006 — PUAM y prestación por edad avanzada (borrador con criterios y casos; falta validar con previsionalista)
- [ ] R007 — Control del detalle del beneficio: recalcular PC y PAP (implementada, con pantalla propia; revisada según el ADR 0010; falta validar con previsionalista)
- [ ] R008 — Aviso de posible régimen diferencial o especial (implementada; revisada según el ADR 0010; falta validar con previsionalista)
- [ ] R009 — Promedio de las 120 remuneraciones actualizadas, para probar el cálculo de ANSES (implementada, en la pantalla "Control del detalle del beneficio"; revisada según el ADR 0010; falta validar con previsionalista)
- [ ] R010 — Valores mensuales de ANSES: movilidad, haber mínimo y máximo, PBU y bases imponibles (datos 07/2024 a 12/2026 en el programa; revisada según el ADR 0010)
- [ ] R011 — Actualización de las remuneraciones con el índice oficial (serie y lectura verificada del PRPA hechas; falta la regla mes a mes)
- [ ] R012 — Haber mensual al pago: mínimo, zona austral y haber máximo (implementada en el motor; la obra social espera la pregunta REA-10)
- [ ] R013 — Movilidad mensual del haber (implementada en el motor; igual al informe de referencia de CD-001 en 2026; redondeo A VALIDAR, REA-12)
- [ ] R014 — Reajuste con una cadena de índices elegida por el abogado (implementada en el motor; reproduce el coeficiente del informe de referencia de CD-001; empalme A VALIDAR, REA-13)
- [ ] R015 — Diferencias de haberes mes a mes (implementada en el motor; falta validar con previsionalista)
- [ ] R016 — Intereses del retroactivo con la tasa pasiva del BCRA (implementada en el motor; falta validar con previsionalista)
- [ ] R017 — Aguinaldo del retroactivo (implementada en el motor; falta validar con previsionalista)
- [ ] R018 — Prescripción del retroactivo (implementada en el motor; falta validar con previsionalista)
- [ ] R019 — Pagos a cuenta (implementada en el motor; falta validar con previsionalista)
- [ ] R020 — Piso del 82 % del SMVM en el haber reclamado (en investigación)
- [ ] R021 — Test de incidencia de la PBU reajustada, fallo "Quiroga" (borrador con criterios y casos; criterios judiciales a elección del abogado, REA-53 a REA-57)
- [ ] R022 — Rentas de autónomos del PRPA y tope proporcional de los meses simultáneos (implementada en el motor; convenciones A VALIDAR, R009-13 a R009-15)

Conocimiento del dominio y dudas abiertas: `docs/conocimiento/`.
