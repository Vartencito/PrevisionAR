// Mide una pantalla de Previsión AR contra los límites de docs/experiencia-de-uso.md (P1 a P6).
// Se pega tal cual en el navegador del programa (herramienta javascript del navegador de Claude o la consola F12),
// con la ventana en 1366 × 768, el caso de ejemplo calculado y todo lo desplegable cerrado. Devuelve un objeto.
// Solo lee la página: no cambia nada ni manda datos a ningún lado.
(() => {
  const alto = window.innerHeight;
  const pantallas = (px) => Math.round((px / alto) * 10) / 10;
  const visible = (el) => !!(el.offsetWidth || el.offsetHeight || el.getClientRects().length);

  const resultado = document.querySelector('[data-resultado-principal]');
  let p1 = 'falta [data-resultado-principal]';
  if (resultado && visible(resultado)) {
    const r = resultado.getBoundingClientRect();
    const fijo = ['sticky', 'fixed'].includes(getComputedStyle(resultado).position);
    p1 = fijo || r.top + window.scrollY < alto ? 0 : pantallas(r.top + window.scrollY);
  }

  const tablasLargas = [...document.querySelectorAll('table')]
    .filter((t) => visible(t) && t.rows.length > 21) // 20 filas más el encabezado
    .map((t) => (t.closest('section')?.querySelector('h2, h3')?.textContent ?? t.getAttribute('aria-label') ?? 'tabla').trim());

  const indice = document.querySelector('[data-indice]');
  const enlaces = indice ? [...indice.querySelectorAll('a[href^="#"]')].map((a) => a.getAttribute('href').slice(1)) : [];
  const secciones = [...document.querySelectorAll('h2')].filter(visible);
  const sinIndice = secciones
    .filter((h) => !enlaces.some((id) => h.id === id || h.closest(`#${CSS.escape(id)}`)))
    .map((h) => h.textContent.trim());

  return {
    ventana: `${window.innerWidth} × ${alto}`,
    P1_desplazamientoHastaElResultado: p1,
    P2_altoDeLaPaginaEnPantallas: pantallas(document.documentElement.scrollHeight),
    P3_tablasLargasAbiertas: tablasLargas,
    P4_hayIndice: !!indice,
    P5_seccionesSinEntradaEnElIndice: sinIndice,
    P6_desplazamientoHorizontal: document.documentElement.scrollWidth > window.innerWidth,
    secciones: secciones.map((h) => `${h.textContent.trim()} (pantalla ${pantallas(h.getBoundingClientRect().top + window.scrollY)})`),
  };
})();
