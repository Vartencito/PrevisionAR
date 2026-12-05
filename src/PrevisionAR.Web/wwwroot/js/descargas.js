// Descarga un archivo generado en el servidor (ADR 0007). El contenido llega como DotNetStreamReference.
// El archivo queda solo donde el navegador lo guarde: la aplicación no deja copias.
// El tipo es opcional: por defecto, el archivo de caso (.json); la copia de seguridad es una base SQLite.
window.descargarArchivo = async (nombre, contenido, tipo = 'application/json') => {
    const datos = await contenido.arrayBuffer();
    const url = URL.createObjectURL(new Blob([datos], { type: tipo }));
    const enlace = document.createElement('a');
    enlace.href = url;
    enlace.download = nombre;
    enlace.click();
    enlace.remove();
    URL.revokeObjectURL(url);
};
