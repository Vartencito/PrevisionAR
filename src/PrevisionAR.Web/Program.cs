using System.Diagnostics;
using System.Text;
using PrevisionAR.Web.Actualizaciones;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Components;
using PrevisionAR.Web.Guardado;

// Para que los mensajes en español de la ventana del programa muestren bien los acentos.
Console.OutputEncoding = Encoding.UTF8;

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
if (esVersionDelAbogado)
{
    if (string.IsNullOrEmpty(builder.Configuration["urls"]))
    {
        builder.WebHost.UseUrls(DireccionLocal);
    }

    // Solo acepta pedidos dirigidos a esta PC por nombre: evita que una página web maliciosa
    // haga apuntar su dominio a 127.0.0.1 y lea la aplicación ("DNS rebinding").
    builder.Configuration["AllowedHosts"] = "127.0.0.1;localhost";
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()

    // Pegar una historia laboral larga (issue #55) manda más que los 32 KB por mensaje que permite Blazor por defecto.
    // 4 MB deja margen sobre el máximo del importador (1.000.000 de caracteres, que con acentos en UTF-8 y el JSON del
    // mensaje superan 1 MB). Es seguro subirlo: la app solo atiende a esta PC.
    .AddHubOptions(opciones => opciones.MaximumReceiveMessageSize = 4 * 1024 * 1024);

// Base de casos en la PC del abogado (ADR 0012). Se prepara una vez al arrancar; si no se puede usar (base de una
// versión más nueva o ajena), la app sigue funcionando y lo avisa en "Mis casos" y al guardar.
var rutaDeLaBase = CarpetaDeDatos.RutaDeLaBase(
    builder.Configuration["CarpetaDeDatos"],
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    builder.Environment.IsDevelopment());
if (CarpetaDeDatos.EstaDentroDe(rutaDeLaBase, AppContext.BaseDirectory))
{
    // Ahí los casos se perderían o duplicarían al actualizar el programa (ADR 0012, decisión 4).
    Console.WriteLine($"No se pudo iniciar Previsión AR: la carpeta de datos ({rutaDeLaBase}) está dentro de la carpeta del programa.");
    Console.WriteLine("Elija otra carpeta con --CarpetaDeDatos o quite esa opción para usar la carpeta habitual.");
    if (esVersionDelAbogado)
    {
        Console.WriteLine("Presione una tecla para cerrar.");
        Console.ReadKey();
    }

    Environment.ExitCode = 1;
    return;
}

var baseDeCasos = new BaseDeCasos(rutaDeLaBase, TimeProvider.System);
baseDeCasos.Preparar();
baseDeCasos.EliminarVencidos();
baseDeCasos.BorrarTemporales();
builder.Services.AddSingleton(baseDeCasos);

// Actualizaciones automáticas (ADR 0015): la preferencia vive junto a la base y solo la versión instalada consulta.
var carpetaLocal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
builder.Services.AddSingleton(new PreferenciasDelPrograma(Path.GetDirectoryName(rutaDeLaBase)!, builder.Environment.IsDevelopment()));
builder.Services.AddSingleton(new EjecucionDelPrograma(
    ModosDeEjecucion.Detectar(builder.Environment.IsDevelopment(), AppContext.BaseDirectory, carpetaLocal),
    VersionDeLaApp.Actual));

var app = builder.Build();

if (esVersionDelAbogado)
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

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
    // El caso típico: el programa ya está abierto (doble clic dos veces) y el puerto está ocupado.
    Console.WriteLine("No se pudo iniciar Previsión AR: el programa ya está abierto o el puerto 5064 está en uso.");
    Console.WriteLine($"Si ya está abierto, use la ventana del navegador en {DireccionLocal}.");
    Console.WriteLine($"Detalle técnico: {ex.Message}");
    Console.WriteLine("Presione una tecla para cerrar.");
    Console.ReadKey();
}

static void AbrirNavegador(string url)
{
    try
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
    catch (System.ComponentModel.Win32Exception)
    {
        // Sin navegador predeterminado: el abogado puede abrir la dirección a mano (la guía de uso lo explica).
        Console.WriteLine($"Abrí el navegador en {url}");
    }
}
