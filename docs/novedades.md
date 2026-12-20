# Novedades

Qué trae cada versión publicada, en el lenguaje del abogado. La entrada nueva va arriba (comando `/publicar-version`).
Las versiones anteriores a la v0.6.7 están en [GitHub Releases](https://github.com/Vartencito/PrevisionAR/releases),
sin detalle de novedades.

## v0.6.7 — 20/12/2026

- **Varios empleadores en el mismo mes (pluriempleo):** se pegan todos los renglones del PRPA; el programa suma las
  remuneraciones de cada mes y aplica el tope a la suma (Decreto 679/95, art. 24, ap. 3). PR #186.
- **Aportes autónomos del PRPA (ficha R022):** un cuadro nuevo recibe el "Detalle de aportes autónomos". En los meses
  con dependencia y autónomo a la vez, el excedente sobre el tope se descuenta de las dos en proporción, como hace ANSES
  (ap. 5 c), y el programa compara la sumatoria y el promedio de autónomos con los del detalle. PR #186.
- **PRPA con más de 120 meses:** el promedio usa los 120 más recientes y dice cuál quedó afuera; antes no calculaba.
  PR #188.
- **Reajuste:** casilla para rehacer el recorte de los meses simultáneos con la remuneración reajustada (viene
  marcada). PR #187.
- Casos dorados nuevos: CD-005 (pluriempleo y autónomos simultáneos) y CD-006 (121 meses y autónomos), al centavo en
  la PC y la PAP.
