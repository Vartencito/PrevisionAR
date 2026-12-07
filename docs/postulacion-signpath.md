# Respuestas para el formulario de SignPath Foundation

Para copiar y pegar en <https://signpath.org/apply.html> (ADR 0021). El formulario está en inglés. Si pide algo que no
está acá, conviene responder en inglés y con lo que dice `docs/politica-de-firma.md`.

| Campo (probable) | Respuesta |
|---|---|
| Project name | Previsión AR |
| Repository URL | https://github.com/Vartencito/PrevisionAR |
| Project homepage | https://github.com/Vartencito/PrevisionAR |
| Download page | https://github.com/Vartencito/PrevisionAR/releases |
| Code signing policy URL | https://github.com/Vartencito/PrevisionAR/blob/main/docs/politica-de-firma.md |
| License | The Unlicense (OSI-approved) |
| Programming language / platform | C# (.NET 10), Windows desktop (local Blazor Server app) |
| Build system | GitHub Actions (`.github/workflows/release.yml`), triggered by a release tag |
| Artifacts to sign | Inno Setup installer (`PrevisionAR-vX.Y.Z-instalador-windows.exe`) and `PrevisionAR.Web.exe` |
| Maintainers / team | Vartencito (author, reviewer and approver) |
| Contact email | El de su cuenta de GitHub |

**Short description (en inglés):**

> Previsión AR is a free, open-source (Unlicense) desktop tool for social security lawyers in Argentina. It computes
> years of service and checks pension eligibility requirements under Law 24.241, and produces an auditable report that
> cites the legal source of each step. It runs entirely on the lawyer's Windows PC: client data never leaves the
> computer. Releases are built by GitHub Actions from the public repository; we want to sign the installer so lawyers
> are not scared away by the SmartScreen warning.

**Si pregunta por la reputación o el uso del proyecto:**

> Actively developed since November 2026 (see commit history and releases v0.1.0 to v0.4.1), with automatic updates,
> a user guide for lawyers and a test suite of over 1,200 tests run on every pull request. It is shared with
> social security lawyers in Argentina for testing and feedback.

**Si pregunta por privacidad:**

> The program does not transfer any information to other networked systems unless specifically requested by the user
> or the person installing it: update checks against GitHub (opt-out at install and in settings), problem reports the
> user sends explicitly, and an optional, off-by-default cloud reading feature that asks for approval before each
> upload. Details: https://github.com/Vartencito/PrevisionAR/blob/main/docs/politica-de-firma.md
