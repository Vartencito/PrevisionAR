# Marco legal del software

Relevamiento del 2026-11-26. **No es asesoramiento legal**: antes del lanzamiento público conviene una consulta con un abogado de propiedad intelectual.

## ¿Hace falta un permiso o habilitación para usarlo?

No se encontró ninguna norma de ANSES, del Poder Judicial ni de colegios profesionales que exija inscribir u homologar un programa de cálculo previsional. Las liquidaciones las presentan las partes o los peritos y el juez las controla; los errores aritméticos se rectifican a pedido de parte o de oficio. La Cámara Federal de la Seguridad Social llegó a revocar la exigencia de presentar la liquidación junto con la demanda de reajuste ([Diario Judicial](https://www.diariojudicial.com/news-81446-nada-de-liquidaciones)).

## Registro del software (Ley 11.723)

- Software inédito: registro opcional ante la Dirección Nacional del Derecho de Autor ([trámite](https://www.argentina.gob.ar/registrar-la-autoria-de-un-software-inedito-0)).
- Obra publicada nacional: el registro figura como obligatorio, pero su falta suspende los derechos del autor hasta que se registre (art. 63); no impide que otros usen el programa.
- ~~Recomendación: registrar la primera versión publicada.~~ **Decidido por el responsable el 2026-12-05: no se registra.** El programa queda publicado para que cualquier persona lo use con cualquier fin (Unlicense), sin ningún trámite legal.

## Competidores (BlueCorp, Jáuregui, etc.)

- Sus licencias son contratos con sus clientes: no obligan a terceros.
- Los programas de computación no son patentables (Ley 24.481, art. 6 inc. c).
- El derecho de autor protege la expresión (su código, pantallas, manuales), no los métodos ni las fórmulas (ADPIC art. 9.2). Las reglas de cálculo salen de leyes públicas.
- **Límites para Previsión AR:** no copiar código, pantallas, manuales ni textos de ellos; no usar sus marcas (BlueCorp® es marca registrada); no presentarse como "compatible con" ellos.

## Datos personales (Ley 25.326)

- Con la app local, los datos los trata el abogado en su PC; el proyecto no trata datos de nadie.
- Si en el futuro se ofrece IA remota que procese documentos de clientes, el proyecto pasaría a tratar datos de terceros: corresponde inscripción en el Registro Nacional de Bases de Datos Personales y medidas de seguridad ([AAIP](https://www.argentina.gob.ar/aaip/datospersonales/tramites)). Revisar antes de esa etapa.

## Licencia

En Argentina los derechos morales del autor son irrenunciables, por lo que una renuncia total como la de la Unlicense podría no ser plenamente eficaz. Alternativas igual de libres pensadas para ese caso: CC0 (incluye licencia de respaldo) o MIT. **Decisión del responsable** (cambio de licencia requiere su aprobación). **Decidido el 2026-11-27: se mantiene la Unlicense** (ADR 0002, revisión).

## Aviso al usuario

Mantener en el README y en la pantalla: "Herramienta de apoyo. No reemplaza el criterio profesional del abogado."
