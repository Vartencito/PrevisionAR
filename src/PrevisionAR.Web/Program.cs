using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Components.Server.Circuits;
using PrevisionAR.Asistente.Proveedores;
using PrevisionAR.Web.Actualizaciones;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Components;
using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Inicio;
using PrevisionAR.Web.Inicio.Windows;
using PrevisionAR.Web.Lectura;
using PrevisionAR.Web.Lectura.Windows;
using PrevisionAR.Web.Registro;
using PrevisionAR.Web.Reportes;
using PrevisionAR.Web.ValoresOficiales;

#if DEBUG
// En desarrollo (dotnet run) hay consola: que los mensajes en español muestren bien los acentos. La versión del
// abogado no tiene consola (ADR 0028): los problemas al abrir se muestran en un cuadro de mensaje.
Console.OutputEncoding = Encoding.UTF8;
#endif

// La carpeta de contenido es la del programa, no la carpeta desde donde se lo lanza: así encuentra
// wwwroot aunque se abra desde un acceso directo con otra carpeta de inicio.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// Versión para el abogado (ADR 0009): fuera de desarrollo, escucha SOLO en esta PC (127.0.0.1),
// así nadie de la red local puede ver los datos de un caso. Si se pasa --urls, se respeta.
var esVersionDelAbogado = !builder.Environment.IsDevelopment();
const string DireccionLocal = "http://127.0.0.1:5064";
// Se lee ANTES de UseUrls: UseUrls escribe la misma clave "urls" en la configuración, y después ya no se distingue
// si la dirección la pidió el usuario (--urls) o es la de siempre. Así fallaba el segundo doble clic en 0.6.2.
var usaLaDireccionDeSiempre = string.IsNullOrEmpty(builder.Configuration["urls"]);
if (esVersionDelAbogado)
{
    if (usaLaDireccionDeSiempre)
    {
        builder.WebHost.UseUrls(DireccionLocal);
    }

    // Solo acepta pedidos dirigidos a esta PC por nombre: evita que una página web maliciosa
    // haga apuntar su dominio a 127.0.0.1 y lea la aplicación ("DNS rebinding").
    builder.Configuration["AllowedHosts"] = "127.0.0.1;localhost";

    // ADR 0028, decisión 2: si se está instalando una versión nueva, no arranca encima de archivos a medio reemplazar.
    // Deja la marca para que el instalador abra la versión nueva al terminar y sale ENSEGUIDA: mientras esta copia
    // corre, su .exe queda bloqueado y el instalador no podría reemplazarlo (lo que pasó el 14/12/2026). Nada de
    // esperas ni cuadros de mensaje acá. La copia que abre el propio instalador viene con --ReabiertoPorElInstalador.
    if (!builder.Configuration.GetValue("ReabiertoPorElInstalador", defaultValue: false)
        && Mutex.TryOpenExisting(CopiaUnica.MutexDelInstalador, out var instalando))
    {
        instalando.Dispose();
        Actualizador.PedirReabrirAlTerminarLaInstalacion(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), CarpetaDeDatos.NombreDeLaCarpeta));
        return;
    }
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()

    // Pegar una historia laboral larga (issue #55) manda más que los 32 KB por mensaje que permite Blazor por defecto.
    // 4 MB deja margen sobre el máximo del importador (1.000.000 de caracteres, que con acentos en UTF-8 y el JSON del
    // mensaje superan 1 MB). Es seguro subirlo: la app solo atiende a esta PC.
    .AddHubOptions(opciones => opciones.MaximumReceiveMessageSize = 4 * 1024 * 1024);

// Una sola copia del programa (ADR 0015 y 0028). Si ya hay una abierta en la dirección de siempre, un segundo doble
// clic solo abre el navegador en esa copia. Con --urls (otra dirección, por ejemplo para pruebas) puede haber dos.
using var copiaUnica = new Mutex(initiallyOwned: false, CopiaUnica.MutexDelPrograma, out var esLaUnicaCopia);
// Señal "ya atiende": la copia única la enciende al arrancar el servidor; una segunda copia la espera antes de abrir el
// navegador (sin ella, el abogado vería "no se puede acceder al sitio" si la primera todavía está arrancando).
using var yaAtiende = new EventWaitHandle(initialState: false, EventResetMode.ManualReset, CopiaUnica.SenalYaAtiende);
if (esVersionDelAbogado && !esLaUnicaCopia && usaLaDireccionDeSiempre)
{
    // La otra copia puede estar arrancando todavía: se espera unos segundos a que atienda antes de abrir el navegador.
    yaAtiende.WaitOne(TimeSpan.FromSeconds(15));
    if (builder.Configuration.GetValue("AbrirNavegador", defaultValue: true))
    {
        AbrirNavegador(DireccionLocal);
    }

    return;
}

// Base de casos en la PC del abogado (ADR 0012). Se prepara una vez al arrancar; si no se puede usar (base de una
// versión más nueva o ajena), la app sigue funcionando y lo avisa en "Mis casos" y al guardar.
var carpetaLocal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
var rutaDeLaBase = CarpetaDeDatos.RutaDeLaBase(
    builder.Configuration["CarpetaDeDatos"],
    carpetaLocal,
    builder.Environment.IsDevelopment());
if (CarpetaDeDatos.EstaDentroDe(rutaDeLaBase, AppContext.BaseDirectory))
{
    // Ahí los casos se perderían o duplicarían al actualizar el programa (ADR 0012, decisión 4).
    AvisoAlArrancar.Error(
        $"No se pudo iniciar Previsión AR: la carpeta de datos ({rutaDeLaBase}) está dentro de la carpeta del programa.\n\n" +
        "Elija otra carpeta con --CarpetaDeDatos o quite esa opción para usar la carpeta habitual.");
    Environment.ExitCode = 1;
    return;
}

// Registro de actividad (ADR 0020): un archivo por día en la carpeta de datos, con los pasos y los errores. El filtro
// propio de este proveedor manda sobre el de appsettings (Information): el registro decide qué anota según lo que
// eligió el abogado en Configuración (normal o detallado), sin reiniciar.
var carpetaDelRegistro = Path.GetDirectoryName(rutaDeLaBase)!;
var configuracionDelRegistro = new ConfiguracionDelRegistro(carpetaDelRegistro, builder.Environment.IsDevelopment());
var registroDeActividad = new RegistroDeActividad(carpetaDelRegistro, configuracionDelRegistro.Leer(), TimeProvider.System, builder.Environment.IsDevelopment());
registroDeActividad.BorrarViejos();
builder.Logging.AddProvider(registroDeActividad);
builder.Logging.AddFilter<RegistroDeActividad>(category: null, LogLevel.Trace);
builder.Services.AddSingleton(configuracionDelRegistro);
builder.Services.AddSingleton(registroDeActividad);

var baseDeCasos = new BaseDeCasos(rutaDeLaBase, TimeProvider.System);
baseDeCasos.Preparar();
baseDeCasos.EliminarVencidos();
baseDeCasos.BorrarTemporales();
builder.Services.AddSingleton(baseDeCasos);

// Actualizaciones automáticas (ADR 0015): la preferencia vive junto a la base y solo la versión instalada consulta.
// Solo la primera copia abierta consulta, instala al arrancar e instala al cerrar: un segundo doble clic (o una copia
// en otro puerto) no puede lanzar un instalador que cierre el programa que el abogado está usando.
var carpetaDeDatos = Path.GetDirectoryName(rutaDeLaBase)!;
var preferencias = new PreferenciasDelPrograma(carpetaDeDatos, builder.Environment.IsDevelopment());
var ejecucion = new EjecucionDelPrograma(
    ModosDeEjecucion.Detectar(builder.Environment.IsDevelopment(), AppContext.BaseDirectory, carpetaLocal),
    VersionDeLaApp.Actual);
builder.Services.AddSingleton(preferencias);
builder.Services.AddSingleton(ejecucion);

// Asistente de IA (ADR 0017): su configuración, en un archivo aparte, y la forma de crear el proveedor sin que la Web
// escriba código de red (la red vive en el proyecto Asistente).
// ADR 0019: lector de texto de imágenes de Windows (opción A); fuera de Windows no hay.
builder.Services.AddSingleton<IOcrLocal>(_ => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) ? new OcrDeWindows() : new SinOcrLocal());

// Lector de las páginas escaneadas (ADR 0019): el elegido en "Configuración" (A por defecto). Lo arma el componente
// LectorDePaginasEscaneadas en cada lectura, así un cambio de configuración vale para la próxima sin reiniciar.
builder.Services.AddSingleton(new ConfiguracionDeLectura(carpetaDeDatos, builder.Environment.IsDevelopment()));
builder.Services.AddSingleton<ICifradoDeLaClave>(_ => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763) ? new CifradoDeWindows() : new SinCifradoDeLaClave());
builder.Services.AddSingleton(servicios => new FabricaDeLectores(
    servicios.GetRequiredService<IOcrLocal>(),
    configuracion => ProveedorCompatibleConOpenAI.Crear(configuracion)));
// Lo cargado en Control del detalle, en memoria y por ventana, para no perderlo al cambiar de pestaña.
builder.Services.AddScoped<PrevisionAR.Web.Detalle.MemoriaDeLaPantalla>();
builder.Services.AddSingleton(new ConfiguracionDelAsistente(carpetaDeDatos, builder.Environment.IsDevelopment()));
builder.Services.AddSingleton<Func<ConfiguracionDelProveedor, ProveedorCompatibleConOpenAI>>(ProveedorCompatibleConOpenAI.Crear);
// Reportar un problema (ADR 0018): el envío al buzón de reportes y el correo para responder que dejó el abogado.
// El envío no depende de la casilla de actualizaciones: sale solo cuando el abogado toca "Enviar".
builder.Services.AddSingleton(_ => ClienteDelBuzonDeReportes.ParaElPrograma(ejecucion.Version));
builder.Services.AddSingleton(new CorreoParaRespuestas(carpetaDeDatos, builder.Environment.IsDevelopment()));
builder.Services.AddSingleton(servicios => new Actualizador(
    () => ClienteDeGitHub.ParaElPrograma(ejecucion.Version),
    preferencias,
    ejecucion,
    carpetaDeDatos,
    Actualizador.LanzarInstalador,
    servicios.GetRequiredService<IHostApplicationLifetime>(),
    registro: servicios.GetRequiredService<ILogger<Actualizador>>()));
if (esLaUnicaCopia)
{
    builder.Services.AddHostedService(servicios => servicios.GetRequiredService<Actualizador>());
    builder.Services.AddSingleton<CircuitHandler, ComprobacionAlAbrirUnaPestana>();
}

// Sin la ventana negra (ADR 0028, decisión 8): el botón "Cerrar Previsión AR" y el cierre solo, a los 10 minutos sin
// ninguna pestaña abierta. Los dos cierran en orden, así se instala la actualización pendiente.
// La pestaña que tocó "Cerrar" sigue conectada: sin esto, el cierre espera 30 segundos a que se corte la conexión.
// Guardar un caso no tarda tanto (SQLite local), y el instalador pendiente ya se lanzó al empezar el cierre.
builder.Services.Configure<HostOptions>(opciones => opciones.ShutdownTimeout = TimeSpan.FromSeconds(5));
builder.Services.AddSingleton<ControlDeCierre>();
builder.Services.AddSingleton<CircuitHandler, ContadorDePestanas>();
if (esVersionDelAbogado && esLaUnicaCopia)
{
    builder.Services.AddHostedService<CierreSinPestanas>();
}

// Valores mensuales de ANSES (ficha R010, ADR 0023), cargados una vez. Si el archivo tuviera un problema, el programa
// abre igual y solo deja de sugerir valores.
var valoresOficiales = CargaDeValoresOficiales.DelPrograma();
builder.Services.AddSingleton(valoresOficiales);

// Serie de índices de actualización de remuneraciones (ficha R011, ADR 0024), embebida en el programa.
var indices = CargaDeIndices.DelPrograma();
builder.Services.AddSingleton(indices);
builder.Services.AddSingleton(CargaDeSeriesParaReajuste.DelPrograma(valoresOficiales.Tabla));
builder.Services.AddSingleton(CargaDeTasasDeInteres.DelPrograma());

var app = builder.Build();

// La primera línea de cada sesión: con qué versión y en qué modo corre. Sin rutas ni nombres de la PC.
var registroDelPrograma = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("PrevisionAR.Programa");
registroDelPrograma.Inicio(ejecucion.Version, ejecucion.Modo.ToString(), Environment.OSVersion.VersionString, registroDeActividad.Opciones.Detallado ? "detallado" : "normal");
app.Lifetime.ApplicationStopping.Register(registroDelPrograma.Cierre);
if (valoresOficiales.Tabla is { } tablaDeValores)
{
    registroDelPrograma.ValoresOficialesListos(tablaDeValores.Version);
}
else
{
    registroDelPrograma.ValoresOficialesConProblemas(valoresOficiales.Problemas.Count);
}

if (indices.Serie is { } serieDeIndices)
{
    registroDelPrograma.IndicesListos(serieDeIndices.Version);
}
else
{
    registroDelPrograma.IndicesConProblemas(indices.Problemas.Count);
}

// Si quedó descargada una versión nueva que el cierre anterior no llegó a instalar, se instala ahora y el instalador
// vuelve a abrir el programa (ADR 0015, decisión 4). Es la única vez que el inicio espera por una actualización.
// Solo si no hay otra copia abierta (ver arriba).
// El instalador muestra su barra de progreso y vuelve a abrir el programa (ADR 0028, decisión 5).
if (esLaUnicaCopia && app.Services.GetRequiredService<Actualizador>().InstalarPendienteAlArrancar() is not null)
{
    return;
}

if (esVersionDelAbogado)
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

    // La segunda copia que espera esta señal abre el navegador recién cuando el servidor atiende.
    if (esLaUnicaCopia)
    {
        app.Lifetime.ApplicationStarted.Register(() => yaAtiende.Set());
    }

    // Abre el navegador al arrancar, para que el abogado solo tenga que hacer doble clic en el programa.
    // Se puede desactivar con --AbrirNavegador=false (por ejemplo, para pruebas automáticas).
    if (app.Configuration.GetValue("AbrirNavegador", defaultValue: true))
    {
        app.Lifetime.ApplicationStarted.Register(() => AbrirNavegador(app.Urls.FirstOrDefault() ?? DireccionLocal));
    }
}

// Sin HTTPS ni HSTS a propósito: el programa corre y se usa solo en la misma PC (127.0.0.1),
// los datos no viajan por la red y un certificado local solo agregaría avisos de seguridad del navegador.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

try
{
    app.Run();
}
catch (IOException ex) when (esVersionDelAbogado)
{
    // Otra copia ya se resolvió arriba (abre el navegador): esto es otro programa usando el puerto 5064.
    registroDelPrograma.NoSePudoIniciar("el puerto 5064 está en uso por otro programa.");
    AvisoAlArrancar.Error(
        "No se pudo iniciar Previsión AR: otro programa está usando el puerto 5064 de esta PC.\n\n" +
        $"Cierre ese programa o reinicie la PC y vuelva a abrir Previsión AR.\n\nDetalle técnico: {ex.Message}");
}

static void AbrirNavegador(string url)
{
    try
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
    catch (System.ComponentModel.Win32Exception)
    {
        // Sin navegador predeterminado: el abogado puede abrir la dirección a mano (la guía de uso lo explica). El
        // aviso va aparte para no frenar el arranque ni el cierre del programa mientras el cuadro sigue abierto.
        _ = Task.Run(() => AvisoAlArrancar.Informacion($"Previsión AR está abierto. Abra el navegador en {url}"));
    }
}

