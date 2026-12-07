# Code signing policy / Política de firma digital

Free code signing provided by [SignPath.io](https://about.signpath.io), certificate by [SignPath Foundation](https://signpath.org).

> Postulación a SignPath Foundation en trámite (ADR 0021). Hasta que se apruebe, las versiones se publican **sin
> firma digital**.
>
> *Application to SignPath Foundation in progress. Until it is approved, releases are published unsigned.*

## English

**Project:** Previsión AR, free and open-source software (Unlicense, OSI-approved) for social security lawyers in
Argentina. It runs locally on the lawyer's Windows PC. Source code: <https://github.com/Vartencito/PrevisionAR>.

**What is signed:** only the binaries that GitHub Actions builds from this repository when a release tag `v*` is pushed
(`.github/workflows/release.yml`):

- the installer `PrevisionAR-vX.Y.Z-instalador-windows.exe` (Inno Setup, per-user, with uninstaller)
- the program `PrevisionAR.Web.exe`, inside the installer and the `.zip`

No binary built on a personal computer is ever signed. Third-party libraries are not signed with this certificate.

**Team roles:**

| Role | Members |
|---|---|
| Committers and reviewers | [Vartencito](https://github.com/Vartencito) |
| Approvers | [Vartencito](https://github.com/Vartencito) |

Every change enters through a pull request with CI checks in green. Changes proposed by people who are not committers
are reviewed by a team member. Every signing request is approved manually. All team members use multi-factor
authentication on GitHub and SignPath.

**Privacy policy:** This program will not transfer any information to other networked systems unless specifically
requested by the user or the person installing or operating it. In detail:

- **Updates:** if the person installing it leaves "Automatic updates" checked (it can be changed at any time in
  "Configuración"), the program asks GitHub for the list of releases and downloads the new installer. Nothing about the
  user's cases or computer is sent.
- **Problem reports:** only when the user presses **Enviar** in "Reportar un problema", the program sends the message
  shown on screen (and, if the user ticks the box, the activity log with personal data masked) to the project's mailbox.
- **Cloud reading (optional, off by default):** only if the user configures an online vision-model provider, scanned
  pages are sent to that provider, after the user sees and approves each upload.

Full details (in Spanish): [user guide, section 2](guia-de-uso.md#2-privacidad-y-seguridad).

## Español

**Qué se firma:** solo lo que arma GitHub Actions a partir del código de este repositorio al publicar una versión
(`.github/workflows/release.yml`):

- el instalador `PrevisionAR-vX.Y.Z-instalador-windows.exe`
- el programa `PrevisionAR.Web.exe`, dentro del instalador y del `.zip`

Nunca se firma un archivo armado en una PC personal. Las bibliotecas de terceros que usa el programa no se firman con
este certificado.

**Roles:** [Vartencito](https://github.com/Vartencito) es el responsable del proyecto: escribe y revisa los cambios y
aprueba cada pedido de firma. Todo entra por pull request, con la integración continua en verde. Los cambios de quienes
no son del equipo los revisa un integrante. Todos usan doble factor de autenticación en GitHub y en SignPath.

**Privacidad:** el programa no envía información a otros sistemas, salvo que lo pida quien lo instala o lo usa:

- la consulta de **actualizaciones** a GitHub, si quedó marcada al instalar (se puede desactivar en "Configuración");
- el **reporte** que el abogado envía con el botón "Enviar" de "Reportar un problema", con lo que ve en pantalla y, si
  marca la casilla, el registro de actividad con los datos personales tapados;
- las **imágenes** que el abogado autoriza a mandar a un proveedor de lectura en internet que él mismo configure
  (desactivado si no lo configura).

El detalle está en la [guía de uso](guia-de-uso.md#2-privacidad-y-seguridad).
