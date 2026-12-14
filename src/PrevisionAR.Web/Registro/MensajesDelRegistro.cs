using Microsoft.Extensions.Logging;

namespace PrevisionAR.Web.Registro;

/// <summary>
/// Todos los mensajes del registro de actividad (ADR 0020), juntos para poder revisar de un vistazo que ninguno lleve
/// datos de clientes: solo cantidades, estados, tiempos y mensajes del programa. Nunca nombres, CUIL, DNI, importes ni
/// el texto de los documentos (decisión 1). Agregar un mensaje con un dato nuevo es una decisión de privacidad.
/// </summary>
public static partial class MensajesDelRegistro
{
    // Programa (1-9)

    [LoggerMessage(1, LogLevel.Information, "Inicio de Previsión AR {Version} ({Modo}) en {Sistema}. Registro {Detalle}.")]
    public static partial void Inicio(this ILogger registro, string version, string modo, string sistema, string detalle);

    [LoggerMessage(2, LogLevel.Information, "Cierre del programa.")]
    public static partial void Cierre(this ILogger registro);

    // Inicio y cierre sin la ventana negra (ADR 0028).
    [LoggerMessage(7, LogLevel.Information, "Cierre automático: {Controles} minutos sin ninguna pestaña abierta.")]
    public static partial void CierreSinPestanas(this ILogger registro, int controles);

    [LoggerMessage(8, LogLevel.Warning, "No se pudo iniciar: {Motivo}")]
    public static partial void NoSePudoIniciar(this ILogger registro, string motivo);

    // Valores oficiales (ADR 0023): versión de los datos del programa o el problema del archivo, sin datos de casos.
    [LoggerMessage(3, LogLevel.Information, "Valores oficiales cargados: {Version}.")]
    public static partial void ValoresOficialesListos(this ILogger registro, string version);

    [LoggerMessage(4, LogLevel.Warning, "No se pudieron cargar los valores oficiales ({Cantidad} problemas). La pantalla no sugiere valores.")]
    public static partial void ValoresOficialesConProblemas(this ILogger registro, int cantidad);

    // Índices de actualización (ADR 0024): versión de la serie o cuántos problemas tiene el archivo.
    [LoggerMessage(5, LogLevel.Information, "Índices de actualización cargados: {Version}.")]
    public static partial void IndicesListos(this ILogger registro, string version);

    [LoggerMessage(6, LogLevel.Warning, "No se pudieron cargar los índices de actualización ({Cantidad} problemas). El programa no calcula coeficientes.")]
    public static partial void IndicesConProblemas(this ILogger registro, int cantidad);

    // Actualizaciones (10-19)

    [LoggerMessage(10, LogLevel.Information, "Actualizaciones: {Estado}. {Detalle}")]
    public static partial void EstadoDeLaActualizacion(this ILogger registro, string estado, string detalle);

    // Lectura de PDF (20-39)

    [LoggerMessage(20, LogLevel.Information, "Lectura de {Documento}: {Paginas} páginas ({ConTexto} con texto y {Escaneadas} escaneadas). Lector: {Lector}.")]
    public static partial void LecturaEmpieza(this ILogger registro, string documento, int paginas, int conTexto, int escaneadas, string lector);

    [LoggerMessage(21, LogLevel.Information, "Lectura de {Documento} terminada en {Segundos:0.0} s: {Renglones} renglones; {Leidas} de {Escaneadas} páginas escaneadas leídas; {Problemas} problemas.")]
    public static partial void LecturaTermina(this ILogger registro, string documento, double segundos, int renglones, int leidas, int escaneadas, int problemas);

    [LoggerMessage(22, LogLevel.Warning, "Lectura de {Documento}, problema: {Problema}")]
    public static partial void ProblemaDeLectura(this ILogger registro, string documento, string problema);

    [LoggerMessage(23, LogLevel.Information, "Lectura de {Documento} cortada: {Causa}.")]
    public static partial void LecturaCancelada(this ILogger registro, string documento, string causa);

    [LoggerMessage(24, LogLevel.Error, "Lectura de {Documento}: error inesperado.")]
    public static partial void ErrorDeLectura(this ILogger registro, string documento, Exception error);

    [LoggerMessage(25, LogLevel.Warning, "No se pudo abrir el PDF de {Documento}: {Motivo}")]
    public static partial void PdfNoSeAbrio(this ILogger registro, string documento, string motivo);

    [LoggerMessage(26, LogLevel.Debug, "Lectura de {Documento}: página escaneada {Numero} de {Total} con {Lector}.")]
    public static partial void LeyendoPagina(this ILogger registro, string documento, int numero, int total, string lector);

    // Cálculos (40-59)

    [LoggerMessage(40, LogLevel.Information, "Promedio de las 120 remuneraciones: {Meses} meses leídos, {NoLeidas} líneas no leídas, {Problemas} problemas. Resultado: {Resultado}.")]
    public static partial void PromedioCalculado(this ILogger registro, int meses, int noLeidas, int problemas, string resultado);

    [LoggerMessage(41, LogLevel.Information, "Control del detalle del beneficio: {Resultado}.")]
    public static partial void ControlHecho(this ILogger registro, string resultado);

    [LoggerMessage(42, LogLevel.Information, "Control del detalle del beneficio rechazado: {Motivo}")]
    public static partial void ControlRechazado(this ILogger registro, string motivo);

    [LoggerMessage(43, LogLevel.Information, "Cómputo de servicios: {Periodos} períodos. Resultado: {Resultado}.")]
    public static partial void ComputoCalculado(this ILogger registro, int periodos, string resultado);

    [LoggerMessage(44, LogLevel.Information, "Cómputo de servicios rechazado: {Motivo}")]
    public static partial void ComputoRechazado(this ILogger registro, string motivo);

    [LoggerMessage(45, LogLevel.Information, "Historia laboral importada ({Origen}): {Periodos} períodos propuestos, {Avisos} avisos.")]
    public static partial void HistoriaImportada(this ILogger registro, string origen, int periodos, int avisos);

    // Exportar e importar casos (80-89, ADR 0022): solo cantidades, nunca referencias ni empleadores.

    [LoggerMessage(80, LogLevel.Information, "Casos exportados ({Formato}): {Casos} casos, {SinCalcular} sin calcular.")]
    public static partial void CasosExportados(this ILogger registro, string formato, int casos, int sinCalcular);

    [LoggerMessage(81, LogLevel.Warning, "No se pudieron exportar los casos ({Formato}): {Motivo}")]
    public static partial void ExportacionFallida(this ILogger registro, string formato, string motivo);

    [LoggerMessage(82, LogLevel.Information, "Importación revisada ({Origen}): {Archivos} archivos, {Nuevos} casos nuevos, {Repetidos} repetidos, {ConError} que no se pueden abrir.")]
    public static partial void ImportacionRevisada(this ILogger registro, string origen, int archivos, int nuevos, int repetidos, int conError);

    [LoggerMessage(83, LogLevel.Information, "Casos importados: {Agregados} agregados a Mis casos, {Fallidos} no se pudieron guardar.")]
    public static partial void CasosImportados(this ILogger registro, int agregados, int fallidos);

    // Configuración, asistente y reportes (60-79)

    [LoggerMessage(60, LogLevel.Information, "Prueba del lector ({Lector}): {Resultado}")]
    public static partial void LectorProbado(this ILogger registro, string lector, string resultado);

    [LoggerMessage(61, LogLevel.Information, "Configuración guardada: {Que}.")]
    public static partial void ConfiguracionGuardada(this ILogger registro, string que);

    [LoggerMessage(63, LogLevel.Information, "Envío del reporte al buzón: {Resultado}. Registros adjuntos: {Registros}.")]
    public static partial void ReporteEnviado(this ILogger registro, string resultado, int registros);
}
