# Política de firma digital

> Borrador para la postulación a SignPath Foundation (ADR 0021, en propuesta). Hasta que se apruebe, las versiones
> se publican **sin firma digital**.

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## Qué se firma

Solo los archivos que arma GitHub Actions a partir del código de este repositorio, al publicar una versión
(`.github/workflows/release.yml`):

- el instalador `PrevisionAR-vX.Y.Z-instalador-windows.exe`
- el programa `PrevisionAR.Web.exe`, dentro del instalador y del `.zip`

Nunca se firma un archivo armado en una PC personal. Las bibliotecas de terceros que usa el programa no se firman con
este certificado.

## Quién puede publicar

- **Responsable y aprobador:** [Vartencito](https://github.com/Vartencito). Es el único que puede crear una etiqueta
  `v*` y aprobar cada pedido de firma.
- Los cambios entran por pull request, con revisión y la integración continua en verde.
- Todos los que tienen permiso de publicar usan doble factor de autenticación en GitHub y en SignPath.

## Privacidad

Previsión AR corre en la PC del abogado. No envía datos a ningún sistema, salvo:

- la consulta de **actualizaciones** a GitHub (se puede desactivar);
- el **reporte** que el abogado envía con el botón "Enviar" de "Reportar un problema", con lo que ve en pantalla;
- las **imágenes** que el abogado autoriza a mandar a un proveedor de lectura en internet que él mismo configure.

El detalle está en la [guía de uso](guia-de-uso.md#2-privacidad-y-seguridad).
