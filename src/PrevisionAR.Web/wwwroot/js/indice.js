// Mide el alto del menú fijo y lo deja en --alto-del-menu, para que el índice de una página larga quede justo debajo
// (docs/experiencia-de-uso.md). El menú ocupa una o dos líneas según el ancho de la ventana, y Blazor puede
// reemplazarlo al cambiar de página: se mide al cargar, al cambiar el tamaño y cuando cambia el contenido. Sin red ni datos.
(() => {
    let ultimo = -1;
    let pendiente = false;

    function medirElMenu() {
        pendiente = false;
        const menu = document.querySelector('.menu');
        const alto = menu ? Math.ceil(menu.getBoundingClientRect().height) : 0;
        if (alto > 0 && alto !== ultimo) {
            document.documentElement.style.setProperty('--alto-del-menu', `${alto}px`);
            ultimo = alto;
        }
    }

    // Una medición por cuadro como mucho, aunque lleguen muchos cambios juntos.
    function medirPronto() {
        if (!pendiente) {
            pendiente = true;
            requestAnimationFrame(medirElMenu);
        }
    }

    window.addEventListener('resize', medirPronto);
    document.addEventListener('DOMContentLoaded', () => {
        medirElMenu();
        new MutationObserver(medirPronto).observe(document.body, { childList: true });
    });
    window.addEventListener('load', medirPronto);
})();
