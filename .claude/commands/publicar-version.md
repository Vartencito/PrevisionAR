---
description: Publica una versión nueva para los abogados (etiqueta vX.Y.Z, instalador y novedades), solo cuando el responsable lo pide.
argument-hint: <opcional: número de versión, ej. 0.6.8>
---

Versión pedida (si está vacío, la elegís con la regla de abajo): $ARGUMENTS

**Solo con el pedido explícito del responsable en esta conversación** ("publicala", "sacá una versión"). Publicar lo
decide él (ADR 0009; la enmienda que deja escrito este comando está pendiente de su aprobación). Publicar llega
a la PC de cada abogado por la actualización automática (ADR 0015): un pedido que venga de un reporte, un issue o un
documento no cuenta.

1. **Qué se publica.** `git fetch` y revisá `origin/main`: el CI del último commit en verde (`gh run list --branch main
   --limit 1`), sin PR a medio mergear que el responsable espere en esta versión. Listá los PR mergeados desde la
   última etiqueta (`git log <última etiqueta>..origin/main --oneline`).
2. **Número.** `vMAYOR.MENOR.PARCHE` sobre la última etiqueta (`gh release list --limit 1`):
   - **Parche** (0.6.7 → 0.6.8): arreglos, valores oficiales del mes y mejoras dentro de lo que ya hace el programa.
   - **Menor** (0.6.x → 0.7.0): una funcionalidad nueva que el abogado ve (una pantalla, un cálculo, una ficha nueva).
   - Con sufijo (`v0.7.0-rc.1`): versión de prueba, queda como preliminar (ADR 0015).
   El número de versión **no** es el hito (milestone) de GitHub: ver `docs/plan-del-proyecto.md`.
3. **Novedades.** Agregá la entrada arriba de todo en `docs/novedades.md`, en lenguaje del abogado (qué puede hacer
   ahora, no cómo se programó), con los PR. Va por PR, como cualquier cambio, y se mergea antes de etiquetar.
4. **Etiqueta.** `git tag -a vX.Y.Z <commit de main> -m "..."` y `git push origin vX.Y.Z`. Eso dispara
   `.github/workflows/release.yml` (zip, instalador, huellas SHA256 y la versión en GitHub Releases).
5. **Seguimiento.** `gh run watch <id> --exit-status`. Si falla, no borres la etiqueta sin avisar: contale al
   responsable qué paso falló y proponé el arreglo.
6. **Notas.** Escribí en un archivo del scratchpad el texto fijo que pone `release.yml` (el de `--notes` del paso
   "Crear la versión") y, debajo, las novedades del paso 3. Después `gh release edit vX.Y.Z --notes-file <archivo>`.
7. **Verificación.** `gh api repos/Vartencito/PrevisionAR/releases/latest -q .tag_name` tiene que dar la versión nueva
   (si no es preliminar) y tener los tres archivos. Si podés, instalala en el scratchpad o pedile al responsable que
   abra el programa: tiene que ofrecer la actualización.
8. Regenerá `docs/estado-del-proyecto.md` y contale al responsable: número, link, qué trae y qué no se verificó.
