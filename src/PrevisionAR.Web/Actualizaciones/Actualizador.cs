using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using PrevisionAR.Web.Guardado;
using PrevisionAR.Web.Registro;

namespace PrevisionAR.Web.Actualizaciones;

/// <summary>
/// Actualizaciones automáticas (ADR 0015). Unos segundos después de abrir el programa, si corresponde, consulta GitHub,
/// descarga el instalador de la versión nueva, comprueba su huella y lo deja pendiente; al cerrar el programa lo lanza
/// en silencio (o enseguida, con "Instalar ahora"). Nunca bloquea el uso del programa ni muestra errores técnicos.
/// Es el único archivo fuera de Guardado/ que escribe en disco (solo en la carpeta "actualizacion") y, con Program.cs,
/// el único que inicia un proceso (los dos lo controlan tests de arquitectura).
/// </summary>
public sealed class Actualizador : BackgroundService
{
    public const string NombreDeLaCarpeta = "actualizacion";

    public const string NombreDelRegistro = "instalacion.log";

    /// <summary>
    /// Marca que deja una copia del programa abierta mientras se instala una versión nueva (ADR 0028, decisión 2): el
    /// instalador la ve al terminar y abre la versión nueva. Tiene que coincidir con instalador/PrevisionAR.iss.
    /// </summary>
    public const string MarcaParaReabrir = "reabrir";

    /// <summary>
    /// Junto al instalador, cuántas veces el arranque intentó instalarlo sin éxito. Al llegar a
    /// <see cref="IntentosAntesDeOmitir"/> se deja de intentar con esa versión (ADR 0028, decisión 9: un "archivo en
    /// uso" es pasajero, así que una sola falla no alcanza para omitirla).
    /// </summary>
    private const string MarcaDeIntento = ".intento";

    public const int IntentosAntesDeOmitir = 2;

    /// <summary>Versión que falló dos veces al instalarse: se deja de intentar con ella hasta que haya una más nueva.</summary>
    private const string PrefijoOmitir = "omitir-";

    private const string Parcial = ".parcial";

    private readonly Func<ClienteDeGitHub> _crearCliente;
    private readonly PreferenciasDelPrograma _preferencias;
    private readonly EjecucionDelPrograma _ejecucion;
    private readonly string _carpeta;
    private readonly Action<string, IReadOnlyList<string>> _lanzar;
    private readonly IHostApplicationLifetime? _vida;
    private readonly TimeProvider _reloj;
    private readonly TimeSpan _espera;
    private readonly ILogger _registro;
    private readonly Lock _cerrojo = new();
    private CancellationTokenSource? _descarga;
    private bool _yaLanzado;

    /// <param name="crearCliente">Se llama solo si corresponde consultar: con las actualizaciones desactivadas o en el .zip no se crea ningún cliente de red.</param>
    /// <param name="carpetaDeDatos">%LOCALAPPDATA%\PrevisionAR; las descargas van a su subcarpeta "actualizacion".</param>
    /// <param name="lanzar">Inicia el instalador con sus argumentos. En el programa, <see cref="LanzarInstalador"/>; en los tests, uno falso.</param>
    /// <param name="vida">Para cerrar el programa con "Instalar ahora"; nulo en los tests.</param>
    public Actualizador(
        Func<ClienteDeGitHub> crearCliente,
        PreferenciasDelPrograma preferencias,
        EjecucionDelPrograma ejecucion,
        string carpetaDeDatos,
        Action<string, IReadOnlyList<string>> lanzar,
        IHostApplicationLifetime? vida = null,
        TimeProvider? reloj = null,
        TimeSpan? espera = null,
        ILogger<Actualizador>? registro = null)
    {
        _crearCliente = crearCliente;
        _preferencias = preferencias;
        _ejecucion = ejecucion;
        _carpeta = Path.Combine(carpetaDeDatos, NombreDeLaCarpeta);
        _lanzar = lanzar;
        _vida = vida;
        _reloj = reloj ?? TimeProvider.System;
        _espera = espera ?? TimeSpan.FromSeconds(30);
        _registro = registro ?? (ILogger)NullLogger.Instance;
    }

    public EstadoDeLaActualizacion Estado { get; private set; } = new EstadoDeLaActualizacion.SinComprobar();

    /// <summary>
    /// El abogado suele dejar el programa abierto (un segundo doble clic solo abre otra pestaña, ADR 0028): si se
    /// comprobara solo al arrancar, no vería las versiones que salen mientras tanto. Por eso se vuelve a comprobar al
    /// abrir una pestaña, si pasó este tiempo desde la última vez (no más de 6 consultas por hora a GitHub).
    /// </summary>
    public static readonly TimeSpan EsperaEntreComprobaciones = TimeSpan.FromMinutes(10);

    /// <summary>Y, aunque no se abra ninguna pestaña, cada tanto mientras el programa sigue abierto.</summary>
    public static readonly TimeSpan ComprobacionPeriodica = TimeSpan.FromHours(6);

    private int _comprobandoDeNuevo;

    /// <summary>
    /// Si conviene volver a comprobar: solo después de "sin novedades" o de un fallo sin aviso, y pasada la espera. Una
    /// versión pendiente, una descarga en curso, una huella distinta o las actualizaciones apagadas no se tocan.
    /// </summary>
    public bool CorrespondeVolverAComprobar() => Estado switch
    {
        EstadoDeLaActualizacion.SinNovedades s => Ahora() - s.ComprobadoEl >= EsperaEntreComprobaciones,
        EstadoDeLaActualizacion.Fallo { Aviso: false } f => Ahora() - f.ComprobadoEl >= EsperaEntreComprobaciones,
        _ => false,
    };

    /// <summary>Vuelve a comprobar si corresponde; nunca dos a la vez y nunca cierra el programa por un imprevisto.</summary>
    public Task VolverAComprobarSiCorresponde(CancellationToken cancelar) => ComprobarSinSuperponer(CorrespondeVolverAComprobar, cancelar);

    /// <summary>
    /// El abogado volvió a activar la casilla con el programa abierto: se comprueba ya, sin esperar al próximo arranque.
    /// </summary>
    public Task ComprobarAlReactivar(CancellationToken cancelar) =>
        ComprobarSinSuperponer(() => Estado is EstadoDeLaActualizacion.NoConsulta || CorrespondeVolverAComprobar(), cancelar);

    // Primero se toma el cerrojo y después se mira el estado: así una consulta que termina justo en el medio no dispara
    // otra enseguida.
    private async Task ComprobarSinSuperponer(Func<bool> corresponde, CancellationToken cancelar)
    {
        if (Interlocked.Exchange(ref _comprobandoDeNuevo, 1) == 1)
        {
            return;
        }

        try
        {
            if (corresponde())
            {
                await Comprobar(cancelar);
            }
        }
        catch (OperationCanceledException)
        {
            // Se cerró el programa: se intenta en el próximo arranque.
        }
#pragma warning disable CA1031 // Una actualización nunca puede cerrar el programa: cualquier imprevisto queda como "no se pudo".
        catch (Exception)
#pragma warning restore CA1031
        {
            CambiarEstado(new EstadoDeLaActualizacion.Fallo("No se pudo comprobar si hay versiones nuevas. Se volverá a intentar más tarde.", Ahora()));
        }
        finally
        {
            Volatile.Write(ref _comprobandoDeNuevo, 0);
        }
    }

    /// <summary>Avisa a las pantallas que cambió <see cref="Estado"/>.</summary>
    public event Action? Cambio;

    /// <summary>
    /// Argumentos de la instalación silenciosa, por usuario y sin preguntas (Inno Setup). Si después se vuelve a abrir
    /// el programa (al arrancar o con "Instalar ahora"), con /SILENT: se ve la barra de progreso y el abogado sabe que
    /// se está instalando (ADR 0028, decisión 5). Al cerrar, /VERYSILENT: no se ve nada.
    /// </summary>
    public IReadOnlyList<string> ArgumentosDeInstalacion(bool abrirAlTerminar)
    {
        List<string> argumentos = [abrirAlTerminar ? "/SILENT" : "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", "/CURRENTUSER", "/CLOSEAPPLICATIONS", $"/LOG={Path.Combine(_carpeta, NombreDelRegistro)}"];
        if (abrirAlTerminar)
        {
            argumentos.Add("/ABRIRALTERMINAR");
        }

        return argumentos;
    }

    /// <summary>
    /// Para la copia que se abre durante una instalación: deja la marca para que el instalador abra la versión nueva al
    /// terminar. La copia sale enseguida, así no bloquea el .exe que el instalador tiene que reemplazar.
    /// </summary>
    public static void PedirReabrirAlTerminarLaInstalacion(string carpetaDeDatos)
    {
        try
        {
            var carpeta = Path.Combine(carpetaDeDatos, NombreDeLaCarpeta);
            Directory.CreateDirectory(carpeta);
            File.WriteAllText(Path.Combine(carpeta, MarcaParaReabrir), "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Sin la marca, el abogado tiene que volver a abrir el programa cuando termine la instalación.
        }
    }

    /// <summary>Lanza el instalador desacoplado: sigue corriendo cuando el programa se cierra.</summary>
    public static void LanzarInstalador(string instalador, IReadOnlyList<string> argumentos)
    {
        var inicio = new ProcessStartInfo(instalador) { UseShellExecute = false };
        foreach (var argumento in argumentos)
        {
            inicio.ArgumentList.Add(argumento);
        }

        Process.Start(inicio)?.Dispose();
    }

    /// <summary>
    /// Red de seguridad al arrancar (decisión 4, punto 5): si quedó un instalador verificado de una versión más nueva
    /// (el cierre no llegó a lanzarlo), lo lanza ahora con /ABRIRALTERMINAR y devuelve su versión; Program.cs termina.
    /// Si ese instalador ya se intentó una vez desde un arranque, no insiste: deja de intentar con esa versión.
    /// También limpia lo que haya quedado de versiones ya instaladas.
    /// </summary>
    public VersionPublicada? InstalarPendienteAlArrancar()
    {
        // Solo el programa instalado toca esta carpeta: un "dotnet run" o un .zip en la misma PC no la limpian.
        if (_ejecucion.Modo != ModoDeEjecucion.Instalado)
        {
            return null;
        }

        try
        {
            if (!Directory.Exists(_carpeta))
            {
                return null;
            }

            var pendiente = BuscarPendiente();
            if (pendiente is null || !_preferencias.ActualizacionesAutomaticas() || !VersionPublicada.TryLeer(_ejecucion.Version, out var actual) || pendiente.Value.Version <= actual)
            {
                LimpiarSalvo(null);
                return null;
            }

            var (version, ruta) = pendiente.Value;
            var intentos = IntentosAnteriores(ruta + MarcaDeIntento);
            if (intentos >= IntentosAntesDeOmitir)
            {
                LimpiarSalvo(null);
                File.WriteAllText(Path.Combine(_carpeta, PrefijoOmitir + version), "");
                return null;
            }

            File.WriteAllText(ruta + MarcaDeIntento, (intentos + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            _lanzar(ruta, ArgumentosDeInstalacion(abrirAlTerminar: true));
            return version;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    // La marca vacía es de una versión anterior del programa, que la escribía sin número: cuenta como un intento.
    private static int IntentosAnteriores(string marca)
    {
        if (!File.Exists(marca))
        {
            return 0;
        }

        return int.TryParse(File.ReadAllText(marca), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var intentos)
            ? intentos
            : 1;
    }

    /// <summary>"Instalar ahora": lanza el instalador pendiente, que vuelve a abrir el programa, y cierra este.</summary>
    public bool InstalarAhora()
    {
        if (Estado is not EstadoDeLaActualizacion.Pendiente || !Lanzar(abrirAlTerminar: true))
        {
            return false;
        }

        _vida?.StopApplication();
        return true;
    }

    /// <summary>Al desactivar la casilla: corta la descarga y borra lo pendiente; no se instala nada al cerrar.</summary>
    public void Desactivar()
    {
        lock (_cerrojo)
        {
            _descarga?.Cancel();
        }

        try
        {
            LimpiarSalvo(null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Lo que no se pudo borrar ahora se borra en el próximo arranque.
        }

        CambiarEstado(new EstadoDeLaActualizacion.NoConsulta("Las actualizaciones automáticas están desactivadas."));
    }

    /// <summary>Lo que se hace al cerrar el programa: si hay una versión pendiente, se lanza su instalador (sin volver a abrir).</summary>
    public void AlCerrar()
    {
        lock (_cerrojo)
        {
            _descarga?.Cancel();
        }

        if (Estado is EstadoDeLaActualizacion.Pendiente)
        {
            Lanzar(abrirAlTerminar: false);
        }
    }

    /// <summary>Consulta, descarga y verifica una vez. Público para los tests; el programa lo llama desde <see cref="ExecuteAsync"/>.</summary>
    public async Task Comprobar(CancellationToken cancelar)
    {
        var decision = DecisionDeActualizacion.AntesDeConsultar(_ejecucion.Modo, _ejecucion.Version, _preferencias.ActualizacionesAutomaticas());
        if (decision is not DecisionDeActualizacion.Consultar consultar)
        {
            CambiarEstado(new EstadoDeLaActualizacion.NoConsulta(((DecisionDeActualizacion.NoConsultar)decision).Motivo));
            return;
        }

        CambiarEstado(new EstadoDeLaActualizacion.Comprobando());
        using var cliente = _crearCliente();
        var versiones = await cliente.Versiones(cancelar);
        if (versiones.Error is not null)
        {
            CambiarEstado(new EstadoDeLaActualizacion.Fallo(versiones.Error, Ahora()));
            return;
        }

        var omitidas = VersionesOmitidas();
        var eleccion = DecisionDeActualizacion.ConVersiones(consultar.Actual, versiones.Valor!.Where(v => !omitidas.Contains(v.Etiqueta)).ToList());
        if (eleccion is not DecisionDeActualizacion.Descargar descargar)
        {
            CambiarEstado(new EstadoDeLaActualizacion.SinNovedades(Ahora()));
            return;
        }

        await DescargarYVerificar(cliente, descargar, cancelar);
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _vida?.ApplicationStopping.Register(AlCerrar);
        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(_espera, _reloj, stoppingToken);
            await ComprobarSinSuperponer(() => true, stoppingToken); // si falla, el bucle sigue
            while (true)
            {
                await Task.Delay(ComprobacionPeriodica, _reloj, stoppingToken);
                await VolverAComprobarSiCorresponde(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Se cerró el programa mientras esperaba o descargaba: no pasa nada, se intenta en el próximo arranque.
        }
#pragma warning disable CA1031 // Una actualización nunca puede cerrar el programa: cualquier imprevisto queda como "no se pudo".
        catch (Exception)
#pragma warning restore CA1031
        {
            CambiarEstado(new EstadoDeLaActualizacion.Fallo("No se pudo comprobar si hay versiones nuevas. Se volverá a intentar la próxima vez.", Ahora()));
        }
    }

    private async Task DescargarYVerificar(ClienteDeGitHub cliente, DecisionDeActualizacion.Descargar descargar, CancellationToken cancelar)
    {
        var final = Path.Combine(_carpeta, descargar.Instalador.Nombre);
        var pagina = ClienteDeGitHub.PaginaDeLaVersion(descargar.Version);
        try
        {
            Directory.CreateDirectory(_carpeta);
            LimpiarSalvo(descargar.Instalador.Nombre);
            if (File.Exists(final))
            {
                // Solo existe con su nombre final si ya se verificó su huella en un arranque anterior.
                CambiarEstado(new EstadoDeLaActualizacion.Pendiente(descargar.Version, pagina));
                return;
            }

            if (!_preferencias.ActualizacionesAutomaticas())
            {
                CambiarEstado(new EstadoDeLaActualizacion.NoConsulta("Las actualizaciones automáticas están desactivadas."));
                return;
            }

            CambiarEstado(new EstadoDeLaActualizacion.Descargando(descargar.Version));
            var huellas = await cliente.Texto(descargar.Huellas.Descarga, cancelar);
            var esperada = huellas.Valor is null ? null : HuellasPublicadas.HuellaDe(huellas.Valor, descargar.Instalador.Nombre);
            if (esperada is null)
            {
                CambiarEstado(new EstadoDeLaActualizacion.Fallo(huellas.Error ?? "La versión publicada no trae la huella del instalador: no se descargó.", Ahora()));
                return;
            }

            using var descarga = CancellationTokenSource.CreateLinkedTokenSource(cancelar);
            lock (_cerrojo)
            {
                _descarga = descarga;
            }

            var parcial = final + Parcial;
            Respuesta<string> obtenida;
            try
            {
                await using (var archivo = new FileStream(parcial, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var maximo = descargar.Instalador.Tamanio > 0 ? Math.Min(descargar.Instalador.Tamanio, ClienteDeGitHub.TamanioMaximoDelInstalador) : ClienteDeGitHub.TamanioMaximoDelInstalador;
                    obtenida = await cliente.Descargar(descargar.Instalador.Descarga, archivo, maximo, descarga.Token);
                }
            }
            finally
            {
                lock (_cerrojo)
                {
                    _descarga = null;
                }
            }

            if (obtenida.Valor != esperada)
            {
                File.Delete(parcial);
                CambiarEstado(obtenida.Error is not null
                    ? new EstadoDeLaActualizacion.Fallo(obtenida.Error, Ahora())
                    : new EstadoDeLaActualizacion.Fallo("No se instaló la actualización porque el archivo descargado no coincide con el publicado. Se volverá a intentar la próxima vez.", Ahora(), Aviso: true));
                return;
            }

            // Si mientras tanto se desactivó la casilla, no queda nada pendiente.
            if (!_preferencias.ActualizacionesAutomaticas())
            {
                File.Delete(parcial);
                CambiarEstado(new EstadoDeLaActualizacion.NoConsulta("Las actualizaciones automáticas están desactivadas."));
                return;
            }

            File.Move(parcial, final, overwrite: true);
            CambiarEstado(new EstadoDeLaActualizacion.Pendiente(descargar.Version, pagina));
        }
        catch (OperationCanceledException)
        {
            BorrarSinFallar(final + Parcial);
            if (cancelar.IsCancellationRequested)
            {
                throw;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BorrarSinFallar(final + Parcial);
            CambiarEstado(new EstadoDeLaActualizacion.Fallo("No se pudo guardar la actualización en la carpeta de datos (disco lleno o sin permiso).", Ahora()));
        }
    }

    // Lanza el instalador una sola vez: queda marcado solo si el lanzamiento salió bien, así un "Instalar ahora"
    // fallido se reintenta al cerrar. Relee la preferencia: si se desactivó mientras tanto, no instala nada.
    private bool Lanzar(bool abrirAlTerminar)
    {
        lock (_cerrojo)
        {
            if (_yaLanzado || !_preferencias.ActualizacionesAutomaticas())
            {
                return false;
            }

            try
            {
                // Dentro del try: si la carpeta no se puede leer, no se instala, pero tampoco se cae la pantalla ni el cierre.
                var pendiente = BuscarPendiente();
                if (pendiente is null)
                {
                    return false;
                }

                _lanzar(pendiente.Value.Ruta, ArgumentosDeInstalacion(abrirAlTerminar));
                _yaLanzado = true;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                return false;
            }
        }
    }

    // El instalador verificado de mayor versión que haya en la carpeta.
    private (VersionPublicada Version, string Ruta)? BuscarPendiente()
    {
        if (!Directory.Exists(_carpeta))
        {
            return null;
        }

        (VersionPublicada Version, string Ruta)? mayor = null;
        foreach (var ruta in Directory.EnumerateFiles(_carpeta, "PrevisionAR-v*-instalador-windows.exe"))
        {
            var nombre = Path.GetFileName(ruta);
            var etiqueta = nombre["PrevisionAR-".Length..^"-instalador-windows.exe".Length];
            var esDeUnaVersion = VersionPublicada.TryLeer(etiqueta, out var version) && nombre == DecisionDeActualizacion.NombreDelInstalador(version);
            if (esDeUnaVersion && (mayor is null || version > mayor.Value.Version))
            {
                mayor = (version, ruta);
            }
        }

        return mayor;
    }

    private HashSet<string> VersionesOmitidas()
    {
        if (!Directory.Exists(_carpeta))
        {
            return [];
        }

        return Directory.EnumerateFiles(_carpeta, PrefijoOmitir + "*")
            .Select(r => "v" + Path.GetFileName(r)[PrefijoOmitir.Length..])
            .ToHashSet(StringComparer.Ordinal);
    }

    // Borra todo lo de la carpeta salvo el registro de la última instalación (para soporte), las versiones omitidas
    // y, si se indica, el instalador que se va a usar.
    private void LimpiarSalvo(string? instaladorQueQueda)
    {
        if (!Directory.Exists(_carpeta))
        {
            return;
        }

        foreach (var archivo in Directory.EnumerateFiles(_carpeta))
        {
            var nombre = Path.GetFileName(archivo);
            var queda = nombre == NombreDelRegistro
                || nombre.StartsWith(PrefijoOmitir, StringComparison.Ordinal)
                || (instaladorQueQueda is not null && (nombre == instaladorQueQueda || nombre == instaladorQueQueda + MarcaDeIntento));
            if (!queda)
            {
                BorrarSinFallar(archivo);
            }
        }
    }

    private static void BorrarSinFallar(string ruta)
    {
        try
        {
            File.Delete(ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Se vuelve a intentar en el próximo arranque.
        }
    }

    private DateTime Ahora() => _reloj.GetLocalNow().DateTime;

    private void CambiarEstado(EstadoDeLaActualizacion estado)
    {
        Estado = estado;
        _registro.EstadoDeLaActualizacion(estado.GetType().Name, Detalle(estado));
        Cambio?.Invoke();
    }

    // Para el registro de actividad (ADR 0020): solo la versión o el motivo, nunca rutas de la PC.
    private static string Detalle(EstadoDeLaActualizacion estado) => estado switch
    {
        EstadoDeLaActualizacion.NoConsulta no => no.Motivo,
        EstadoDeLaActualizacion.Descargando d => d.Version.ToString(),
        EstadoDeLaActualizacion.Pendiente p => p.Version.ToString(),
        EstadoDeLaActualizacion.Fallo f => f.Mensaje,
        _ => "",
    };
}
