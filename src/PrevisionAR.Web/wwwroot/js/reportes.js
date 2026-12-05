// "Reportar un problema" (ADR 0016): copiar el correo armado y abrir el correo del abogado. No envía nada.
window.copiarTexto = async (texto) => {
    try {
        await navigator.clipboard.writeText(texto);
        return true;
    } catch {
        // Sin permiso para el portapapeles: deja seleccionado el cuerpo de la vista previa para copiarlo con Ctrl+C.
        const cuadro = document.querySelector('.vista-previa textarea');
        if (cuadro) {
            cuadro.focus();
            cuadro.select();
        }
        return false;
    }
};

// mailto: se abre en la misma pestaña (el navegador pasa el enlace al programa de correo y la página queda igual);
// Gmail y Outlook.com, en una pestaña nueva.
window.abrirEnlace = (enlace, enPestanaNueva) => {
    if (enPestanaNueva) {
        window.open(enlace, '_blank', 'noopener,noreferrer');
    } else {
        window.location.href = enlace;
    }
};
