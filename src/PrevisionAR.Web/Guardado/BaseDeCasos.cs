using System.Globalization;
using Microsoft.Data.Sqlite;
using PrevisionAR.Web.Casos;

namespace PrevisionAR.Web.Guardado;

/// <summary>
/// Casos guardados en la PC del abogado, en un archivo SQLite (ADR 0012). Es lo único de la app que escribe en disco.
/// Guarda solo los datos cargados (el mismo JSON del archivo de caso, ADR 0007), nunca resultados: al abrir, el motor
/// vuelve a calcular. Ningún método lanza por el contenido de la base: los problemas vuelven como mensaje.
/// </summary>
public sealed class BaseDeCasos
{
    /// <summary>Días que un caso borrado queda en la papelera antes de eliminarse de verdad (decisión del responsable).</summary>
    public const int DiasEnLaPapelera = 30;

    public const string MensajeBaseMasNueva =
        "Los casos se guardaron con una versión más nueva de Previsión AR. Actualice el programa. Mientras tanto puede exportar el caso a un archivo.";

    public const string MensajeOtraVentana = "Este caso se modificó en otra ventana. Ábralo de nuevo antes de guardar.";

    public const string MensajeYaNoEsta = "El caso ya no está en \"Mis casos\" (se borró). Guárdelo como caso nuevo.";

    /// <summary>Comienzo del nombre de los archivos de paso del respaldo; los que queden por un corte se borran al abrir.</summary>
    public const string PrefijoDeTemporales = "previsionar-temporal-";

    public const string MensajeNoEsRespaldo = "El archivo elegido no es una copia de seguridad de Previsión AR o está dañado. No se cambió nada.";

    public const string MensajeRespaldoMasNuevo =
        "La copia de seguridad es de una versión más nueva de Previsión AR. Actualice el programa antes de restaurarla. No se cambió nada.";

    private const string FormatoDeFecha = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";

    private readonly string _rutaDelArchivo;
    private readonly TimeProvider _reloj;
    private PreparacionDeLaBase _preparacion = new("La base de casos todavía no se preparó.");

    /// <param name="rutaDelArchivo">Ruta completa del archivo <c>.db</c>. La carpeta se crea si no existe.</param>
    /// <param name="reloj">Reloj del sistema en la app; uno fijo en los tests (la papelera depende de la fecha).</param>
    public BaseDeCasos(string rutaDelArchivo, TimeProvider reloj)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaDelArchivo);
        ArgumentNullException.ThrowIfNull(reloj);
        _rutaDelArchivo = Path.GetFullPath(rutaDelArchivo);
        _reloj = reloj;
    }

    public string RutaDelArchivo => _rutaDelArchivo;

    /// <summary>Mueve un archivo. Los tests lo reemplazan para simular un archivo tomado (antivirus, otra ventana).</summary>
    internal Action<string, string> MoverArchivo { get; init; } = (origen, destino) => File.Move(origen, destino);

    public PreparacionDeLaBase Preparacion => _preparacion;

    /// <summary>
    /// Crea la base o actualiza su esquema. Si la base es de una versión más nueva, o el archivo no es una base de
    /// Previsión AR, no lo toca y devuelve el motivo: la app sigue funcionando sin guardar en la base.
    /// </summary>
    public PreparacionDeLaBase Preparar()
    {
        _preparacion = PrepararSinGuardarEstado();
        return _preparacion;
    }

    /// <summary>Casos activos, el modificado más recientemente primero. Vacío si la base no está lista.</summary>
    public IReadOnlyList<CasoGuardado> Listar() => ListarCasos(enPapelera: false);

    /// <summary>Casos en la papelera, el borrado más recientemente primero.</summary>
    public IReadOnlyList<CasoGuardado> ListarPapelera() => ListarCasos(enPapelera: true);

    /// <summary>Abre un caso activo con la misma validación y migración que un archivo (<see cref="ArchivoDeCasos.Abrir"/>).</summary>
    public AperturaDeCaso Abrir(long id) => AbrirConFecha(id).Apertura;

    /// <summary>
    /// Abre un caso activo y devuelve su fecha de modificación leída en la misma consulta: así el contenido y la fecha
    /// siempre corresponden al mismo guardado, y el próximo <see cref="Guardar"/> no pisa un cambio de otra ventana.
    /// </summary>
    public CasoAbierto AbrirConFecha(long id)
    {
        if (!_preparacion.EstaLista)
        {
            return new CasoAbierto(AperturaDeCaso.Fallida(_preparacion.Error!), null);
        }

        return Ejecutar(conexion =>
        {
            using var comando = Comando(conexion, "SELECT contenido, modificado_el FROM casos WHERE id = $id AND borrado_el IS NULL", ("$id", id));
            using var lector = comando.ExecuteReader();
            if (!lector.Read())
            {
                return new CasoAbierto(AperturaDeCaso.Fallida(MensajeYaNoEsta), null);
            }

            var apertura = ArchivoDeCasos.Abrir(lector.GetString(0));
            return new CasoAbierto(apertura, apertura.Caso is null ? null : Fecha(lector.GetString(1)));
        }, error => new CasoAbierto(AperturaDeCaso.Fallida(error), null));
    }

    /// <summary>
    /// Todos los casos activos (no los de la papelera), del modificado más recientemente al más viejo, en una sola
    /// consulta y con la misma validación que <see cref="Abrir"/>. Para el chat del asistente (ADR 0017): un caso que no se
    /// puede abrir viene con su error y no impide leer los demás. Si la base no se puede leer, devuelve una lista vacía.
    /// </summary>
    public IReadOnlyList<CasoActivo> AbrirActivos()
    {
        if (!_preparacion.EstaLista)
        {
            return [];
        }

        return Ejecutar<IReadOnlyList<CasoActivo>>(conexion =>
        {
            using var comando = Comando(conexion, "SELECT id, contenido, modificado_el FROM casos WHERE borrado_el IS NULL ORDER BY modificado_el DESC, id DESC");
            using var lector = comando.ExecuteReader();
            var casos = new List<CasoActivo>();
            while (lector.Read())
            {
                casos.Add(new CasoActivo(lector.GetInt64(0), Fecha(lector.GetString(2)), ArchivoDeCasos.Abrir(lector.GetString(1))));
            }

            return casos;
        }, _ => []);
    }

    /// <summary>
    /// Todos los casos activos (no los de la papelera) tal como están en la base, para exportarlos (ADR 0022): el JSON sin
    /// abrir ni volver a escribir, así salen también los que esta versión no puede abrir. Del creado primero al último,
    /// para que el número de cada caso en la planilla no cambie al modificarlo. Si la base no se puede leer, devuelve el
    /// motivo (y ningún caso): así la pantalla no confunde "no se pudo leer" con "no hay casos".
    /// </summary>
    public ContenidosDeLaBase ContenidosActivos()
    {
        if (!_preparacion.EstaLista)
        {
            return new ContenidosDeLaBase([], _preparacion.Error);
        }

        return Ejecutar(conexion =>
        {
            using var comando = Comando(conexion, "SELECT id, referencia, contenido, creado_el, modificado_el FROM casos WHERE borrado_el IS NULL ORDER BY creado_el, id");
            using var lector = comando.ExecuteReader();
            var casos = new List<CasoParaExportar>();
            while (lector.Read())
            {
                casos.Add(new CasoParaExportar(lector.GetInt64(0), lector.GetString(1), lector.GetString(2), Fecha(lector.GetString(3)), Fecha(lector.GetString(4))));
            }

            return new ContenidosDeLaBase(casos, null);
        }, error => new ContenidosDeLaBase([], error));
    }

    /// <summary>
    /// Guarda el caso tal cual, aunque esté incompleto (ADR 0007). Con <paramref name="id"/> nulo crea un caso nuevo;
    /// si no, lo actualiza solo si nadie lo guardó después de <paramref name="modificadoAlAbrir"/> (otra ventana).
    /// Recibe un <see cref="CasoEnEdicion"/>: no hay forma de guardar un resultado del motor.
    /// </summary>
    public GuardadoDeCaso Guardar(long? id, CasoEnEdicion caso, string versionDeLaApp, DateTimeOffset? modificadoAlAbrir)
    {
        ArgumentNullException.ThrowIfNull(caso);
        if (id is not null && modificadoAlAbrir is null)
        {
            // Error de programación, no del abogado: para actualizar hace falta saber cuándo se abrió el caso.
            throw new ArgumentException("Para actualizar un caso hace falta la fecha de modificación con la que se abrió.", nameof(modificadoAlAbrir));
        }

        if (!_preparacion.EstaLista)
        {
            return new GuardadoDeCaso(null, null, _preparacion.Error, MotivoDeFalla.BaseNoLista);
        }

        var contenido = ArchivoDeCasos.Guardar(caso, versionDeLaApp);
        var referencia = caso.Referencia.Trim();
        var ahora = Ahora();
        return Ejecutar(conexion =>
        {
            if (id is null)
            {
                using var insertar = Comando(conexion,
                    "INSERT INTO casos (referencia, contenido, creado_el, modificado_el) VALUES ($referencia, $contenido, $ahora, $ahora) RETURNING id",
                    ("$referencia", referencia), ("$contenido", contenido), ("$ahora", Texto(ahora)));
                var nuevoId = (long)insertar.ExecuteScalar()!;
                return new GuardadoDeCaso(nuevoId, ahora, null);
            }

            // La fecha nueva tiene que ser distinta de la anterior para que el control de "otra ventana" funcione
            // aunque el reloj no haya avanzado (o haya retrocedido).
            if (modificadoAlAbrir is { } anterior && ahora <= anterior)
            {
                ahora = anterior.AddTicks(1);
            }

            using var actualizar = Comando(conexion,
                """
                UPDATE casos SET referencia = $referencia, contenido = $contenido, modificado_el = $ahora
                WHERE id = $id AND borrado_el IS NULL AND modificado_el = $modificadoAlAbrir
                """,
                ("$referencia", referencia), ("$contenido", contenido), ("$ahora", Texto(ahora)), ("$id", id.Value),
                ("$modificadoAlAbrir", Texto(modificadoAlAbrir!.Value)));
            if (actualizar.ExecuteNonQuery() == 1)
            {
                return new GuardadoDeCaso(id, ahora, null);
            }

            using var existe = Comando(conexion, "SELECT COUNT(*) FROM casos WHERE id = $id AND borrado_el IS NULL", ("$id", id.Value));
            return (long)existe.ExecuteScalar()! == 1
                ? new GuardadoDeCaso(null, null, MensajeOtraVentana, MotivoDeFalla.OtraVentana)
                : new GuardadoDeCaso(null, null, MensajeYaNoEsta, MotivoDeFalla.YaNoEsta);
        }, error => new GuardadoDeCaso(null, null, error, MotivoDeFalla.ErrorDeLaBase));
    }

    /// <summary>Pasa el caso a la papelera. Devuelve un mensaje si no se pudo, o nulo.</summary>
    public string? Borrar(long id) =>
        Modificar("UPDATE casos SET borrado_el = $ahora WHERE id = $id AND borrado_el IS NULL", ("$id", id), ("$ahora", Texto(Ahora())));

    /// <summary>Devuelve el caso de la papelera a "Mis casos", tal como estaba.</summary>
    public string? Recuperar(long id) =>
        Modificar("UPDATE casos SET borrado_el = NULL WHERE id = $id AND borrado_el IS NOT NULL", ("$id", id));

    /// <summary>Elimina de verdad un caso de la papelera, o todos si <paramref name="id"/> es nulo ("Vaciar papelera").</summary>
    public string? EliminarDeLaPapelera(long? id) =>
        id is null
            ? Modificar("DELETE FROM casos WHERE borrado_el IS NOT NULL")
            : Modificar("DELETE FROM casos WHERE id = $id AND borrado_el IS NOT NULL", ("$id", id.Value));

    /// <summary>
    /// Elimina de verdad los casos que cumplieron <see cref="DiasEnLaPapelera"/> días en la papelera (a los 30 días exactos
    /// se eliminan; un instante antes, no). Se llama al abrir la app.
    /// </summary>
    public int EliminarVencidos()
    {
        if (!_preparacion.EstaLista)
        {
            return 0;
        }

        var limite = Ahora().AddDays(-DiasEnLaPapelera);
        return Ejecutar(conexion =>
        {
            using var comando = Comando(conexion, "DELETE FROM casos WHERE borrado_el IS NOT NULL AND borrado_el <= $limite", ("$limite", Texto(limite)));
            return comando.ExecuteNonQuery();
        }, _ => 0);
    }

    /// <summary>
    /// Arma la copia de seguridad para descargar: un flujo de solo lectura sobre un archivo de paso que se borra solo
    /// al cerrar el flujo (también si la descarga falla). Quien lo recibe tiene que cerrarlo (<c>await using</c>).
    /// </summary>
    public CopiaParaDescargar PrepararCopiaParaDescargar()
    {
        var nombre = $"PrevisionAR-respaldo-{_reloj.GetLocalNow():yyyy-MM-dd}.db";
        var temporal = NuevaRutaTemporal();
        var error = CopiarA(temporal);
        if (error is not null)
        {
            BorrarSinFallar(temporal);
            return new CopiaParaDescargar(null, nombre, error);
        }

        try
        {
            var flujo = new FileStream(temporal, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, FileOptions.DeleteOnClose);
            return new CopiaParaDescargar(flujo, nombre, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            BorrarSinFallar(temporal);
            return new CopiaParaDescargar(null, nombre, $"No se pudo preparar la copia: {ex.Message}");
        }
    }

    /// <summary>
    /// Recibe la copia que eligió el abogado: la pasa a un archivo de paso y la revisa sin tocar la base. Si no sirve, o
    /// algo se corta a mitad, el archivo de paso se borra enseguida. Si sirve, queda en la <see cref="CopiaRecibida"/>
    /// hasta que se restaure o se descarte (Dispose).
    /// </summary>
    public async Task<CopiaRecibida> RecibirCopiaAsync(Stream origen, CancellationToken cancelacion = default)
    {
        ArgumentNullException.ThrowIfNull(origen);
        var temporal = NuevaRutaTemporal();
        var entregada = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(temporal)!);
            await using (var destino = File.Create(temporal))
            {
                await origen.CopyToAsync(destino, cancelacion);
            }

            var revision = RevisarRespaldo(temporal);
            if (!revision.SePuedeRestaurar)
            {
                return new CopiaRecibida(null, revision);
            }

            entregada = true;
            return new CopiaRecibida(temporal, revision);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new CopiaRecibida(null, new RevisionDeRespaldo(0, null, $"No se pudo leer la copia elegida: {ex.Message}"));
        }
        finally
        {
            if (!entregada)
            {
                BorrarSinFallar(temporal);
            }
        }
    }

    /// <summary>Restaura una copia recibida con <see cref="RecibirCopiaAsync"/> y borra su archivo de paso, salga bien o mal.</summary>
    public RestauracionDeLaBase Restaurar(CopiaRecibida copia)
    {
        ArgumentNullException.ThrowIfNull(copia);
        if (copia.Ruta is null)
        {
            return new RestauracionDeLaBase(null, copia.Revision.Error ?? "La copia ya se usó. Elíjala de nuevo.");
        }

        try
        {
            return Restaurar(copia.Ruta);
        }
        finally
        {
            copia.Dispose();
        }
    }

    // Ruta nueva y única para un archivo de paso, en la carpeta de datos: nunca sale de ahí y queda en el mismo disco que la base.
    internal string NuevaRutaTemporal() =>
        Path.Combine(Path.GetDirectoryName(_rutaDelArchivo)!, $"{PrefijoDeTemporales}{Guid.NewGuid():N}.db");

    /// <summary>Borra los archivos de paso que hayan quedado (programa cerrado a mitad de un respaldo). Se llama al abrir la app.</summary>
    public void BorrarTemporales()
    {
        var carpeta = Path.GetDirectoryName(_rutaDelArchivo)!;
        if (!Directory.Exists(carpeta))
        {
            return;
        }

        foreach (var archivo in Directory.EnumerateFiles(carpeta, PrefijoDeTemporales + "*"))
        {
            BorrarSinFallar(archivo);
        }
    }

    /// <summary>
    /// Copia coherente de toda la base, papelera incluida (<c>VACUUM INTO</c>), en <paramref name="rutaDeDestino"/>, que no
    /// tiene que existir. Devuelve un mensaje si no se pudo, o nulo.
    /// </summary>
    public string? CopiarA(string rutaDeDestino)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaDeDestino);
        if (!_preparacion.EstaLista)
        {
            return _preparacion.Error;
        }

        return Ejecutar(conexion =>
        {
            using var comando = Comando(conexion, "VACUUM INTO $destino", ("$destino", Path.GetFullPath(rutaDeDestino)));
            comando.ExecuteNonQuery();
            return (string?)null;
        }, error => error);
    }

    /// <summary>
    /// Revisa una copia de seguridad sin modificarla: que sea SQLite, que no esté dañada, que tenga la tabla de casos y que
    /// no sea de una versión más nueva. Cuenta los casos (sin la papelera) para la confirmación.
    /// </summary>
    public RevisionDeRespaldo RevisarRespaldo(string rutaDelRespaldo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaDelRespaldo);
        if (!File.Exists(rutaDelRespaldo))
        {
            return new RevisionDeRespaldo(0, null, MensajeNoEsRespaldo);
        }

        try
        {
            var (version, tablas) = LeerEsquema(rutaDelRespaldo);
            if (version > EsquemaDeLaBase.VersionActual)
            {
                return new RevisionDeRespaldo(0, null, MensajeRespaldoMasNuevo);
            }

            if (version == 0 || !tablas.Contains("casos"))
            {
                return new RevisionDeRespaldo(0, null, MensajeNoEsRespaldo);
            }

            using var conexion = Abrir(rutaDelRespaldo, SqliteOpenMode.ReadOnly);
            using (var control = Comando(conexion, "PRAGMA quick_check"))
            {
                if (control.ExecuteScalar() as string != "ok")
                {
                    return new RevisionDeRespaldo(0, null, MensajeNoEsRespaldo);
                }
            }

            using var contar = Comando(conexion, "SELECT COUNT(*) FROM casos WHERE borrado_el IS NULL");
            var delRespaldo = (int)(long)contar.ExecuteScalar()!;
            int? actuales = _preparacion.EstaLista ? Listar().Count : null;
            return new RevisionDeRespaldo(delRespaldo, actuales, null);
        }
        catch (SqliteException)
        {
            return new RevisionDeRespaldo(0, null, MensajeNoEsRespaldo);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new RevisionDeRespaldo(0, null, $"No se pudo leer la copia de seguridad: {ex.Message}");
        }
    }

    /// <summary>
    /// Reemplaza la base por la copia de seguridad (que se mueve, no se copia). La base actual no se borra: queda al lado,
    /// renombrada con la fecha, para poder deshacer. Funciona también si la base actual está dañada o es más nueva:
    /// justamente para eso sirve el respaldo. Después prepara la base restaurada (si es de un esquema anterior, la actualiza).
    /// Límite conocido: en Linux o macOS, una operación de otra ventana que tenga la base abierta justo en ese instante
    /// escribe en la anterior (renombrar no corta las conexiones abiertas). En Windows el renombre falla y se informa.
    /// La ventana es mínima: no hay pool y cada operación abre y cierra su conexión.
    /// </summary>
    public RestauracionDeLaBase Restaurar(string rutaDelRespaldo)
    {
        var revision = RevisarRespaldo(rutaDelRespaldo);
        if (!revision.SePuedeRestaurar)
        {
            return new RestauracionDeLaBase(null, revision.Error);
        }

        // Un "-journal" al lado de la base es un guardado en curso: si se cambiara el archivo por debajo, SQLite aplicaría
        // ese journal a la copia restaurada. Con la base lista se espera; con la base dañada (journal que SQLite no pudo
        // deshacer), el journal se va junto con la base anterior, para que restaurar siga siendo posible.
        var journal = _rutaDelArchivo + "-journal";
        if (File.Exists(journal) && _preparacion.EstaLista)
        {
            return new RestauracionDeLaBase(null, "Se está guardando un caso en otra ventana. Espere un momento y vuelva a intentar. No se cambió nada.");
        }

        string? anterior = null;
        try
        {
            if (File.Exists(_rutaDelArchivo))
            {
                var destino = RutaParaLaBaseAnterior();
                MoverArchivo(_rutaDelArchivo, destino);
                anterior = destino;
                if (File.Exists(journal))
                {
                    MoverArchivo(journal, anterior + "-journal");
                }
            }

            try
            {
                MoverArchivo(rutaDelRespaldo, _rutaDelArchivo);
            }
            catch (Exception ex) when (anterior is not null && ex is IOException or UnauthorizedAccessException)
            {
                // Si la copia no pudo ocupar su lugar, la base anterior vuelve a donde estaba: no se pierde nada.
                // Si tampoco puede volver, el catch de abajo le dice al abogado dónde quedaron sus casos.
                MoverArchivo(anterior, _rutaDelArchivo);
                anterior = null;
                throw;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (anterior is not null && !File.Exists(_rutaDelArchivo))
            {
                // La base quedó fuera de su lugar: se marca como no lista para no crear una vacía encima en esta sesión.
                _preparacion = new PreparacionDeLaBase(
                    $"No se pudo restaurar la copia y sus casos no pudieron volver a su lugar: están en {anterior}. " +
                    $"Cierre el programa y cambie el nombre de ese archivo a {Path.GetFileName(_rutaDelArchivo)}.");
                return new RestauracionDeLaBase(anterior, _preparacion.Error);
            }

            return new RestauracionDeLaBase(null, $"No se pudo restaurar la copia (¿hay otra ventana del programa usando la base?): {ex.Message} No se cambió nada.");
        }

        var preparacion = Preparar();
        return preparacion.EstaLista
            ? new RestauracionDeLaBase(anterior, null)
            : new RestauracionDeLaBase(anterior, preparacion.Error);
    }

    // "casos-antes-de-restaurar-2026-12-05-1430.db", en hora local para que el abogado la reconozca; sin pisar otra.
    private string RutaParaLaBaseAnterior()
    {
        var carpeta = Path.GetDirectoryName(_rutaDelArchivo)!;
        var nombre = $"{Path.GetFileNameWithoutExtension(_rutaDelArchivo)}-antes-de-restaurar-{_reloj.GetLocalNow():yyyy-MM-dd-HHmm}";
        var ruta = Path.Combine(carpeta, nombre + ".db");
        for (var n = 2; Path.Exists(ruta); n++)
        {
            ruta = Path.Combine(carpeta, $"{nombre}-{n}.db");
        }

        return ruta;
    }

    internal static void BorrarSinFallar(string ruta)
    {
        try
        {
            File.Delete(ruta);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Si está tomado, se intenta de nuevo la próxima vez que se abra el programa.
        }
    }

    private PreparacionDeLaBase PrepararSinGuardarEstado()
    {
        var mensajeAjena = $"El archivo {_rutaDelArchivo} no es una base de casos de Previsión AR o está dañado. No se modificó: restaure una copia de seguridad o muévalo a otra carpeta.";
        try
        {
            if (File.Exists(_rutaDelArchivo))
            {
                // Un guardado cortado a mitad (corte de luz, ventana cerrada) deja un "-journal" que SQLite deshace solo,
                // pero solo con permiso de escritura. Abrir así no modifica un archivo que no sea SQLite.
                if (File.Exists(_rutaDelArchivo + "-journal"))
                {
                    RecuperarGuardadoCortado();
                }

                // Primero se mira sin poder escribir: un archivo ajeno o de una versión más nueva queda intacto.
                var (version, tablas) = LeerEsquema(_rutaDelArchivo);
                if (version > EsquemaDeLaBase.VersionActual)
                {
                    return new PreparacionDeLaBase(MensajeBaseMasNueva);
                }

                var vacia = version == 0 && tablas.Count == 0;
                if (!vacia && (version == 0 || !tablas.Contains("casos")))
                {
                    return new PreparacionDeLaBase(mensajeAjena);
                }

                if (version == EsquemaDeLaBase.VersionActual)
                {
                    return new PreparacionDeLaBase(null);
                }

                return ActualizarDesde(vacia ? 0 : version);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_rutaDelArchivo)!);
            return ActualizarDesde(0);
        }
        catch (SqliteException)
        {
            return new PreparacionDeLaBase(mensajeAjena);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new PreparacionDeLaBase($"No se pudo abrir la base de casos en {_rutaDelArchivo}: {ex.Message}");
        }
    }

    private void RecuperarGuardadoCortado()
    {
        using var conexion = Abrir(SqliteOpenMode.ReadWrite);
        using var comando = Comando(conexion, "PRAGMA user_version");
        comando.ExecuteScalar();
    }

    private static (long Version, HashSet<string> Tablas) LeerEsquema(string ruta)
    {
        using var conexion = Abrir(ruta, SqliteOpenMode.ReadOnly);
        using var version = Comando(conexion, "PRAGMA user_version");
        var numero = (long)version.ExecuteScalar()!;
        using var tablas = Comando(conexion, "SELECT name FROM sqlite_master WHERE type = 'table'");
        using var lector = tablas.ExecuteReader();
        var nombres = new HashSet<string>(StringComparer.Ordinal);
        while (lector.Read())
        {
            nombres.Add(lector.GetString(0));
        }

        return (numero, nombres);
    }

    // De 0 (base nueva) o de una versión anterior a la actual, todo en una transacción: o se aplican todos los pasos o ninguno.
    private PreparacionDeLaBase ActualizarDesde(long version)
    {
        using var conexion = Abrir(SqliteOpenMode.ReadWriteCreate);

        // BeginTransaction toma el permiso de escritura enseguida (BEGIN IMMEDIATE). Se vuelve a leer la versión ya
        // adentro: otra ventana del programa pudo haber creado o actualizado el esquema entre la lectura y este punto.
        using var transaccion = conexion.BeginTransaction();
        using (var leer = Comando(conexion, "PRAGMA user_version"))
        {
            leer.Transaction = transaccion;
            var actual = (long)leer.ExecuteScalar()!;
            if (actual > EsquemaDeLaBase.VersionActual)
            {
                // Una versión más nueva del programa, abierta a la vez, ya subió el esquema: no se escribe encima.
                return new PreparacionDeLaBase(MensajeBaseMasNueva);
            }

            if (actual == EsquemaDeLaBase.VersionActual)
            {
                return new PreparacionDeLaBase(null);
            }

            version = Math.Max(version, actual);
        }

        if (version == 0)
        {
            EjecutarSql(conexion, transaccion, EsquemaDeLaBase.CrearVersion1);
            version = 1;
        }

        for (var v = (int)version; v < EsquemaDeLaBase.VersionActual; v++)
        {
            EjecutarSql(conexion, transaccion, EsquemaDeLaBase.Pasos[v]);
        }

        transaccion.Commit();
        return new PreparacionDeLaBase(null);
    }

    private static void EjecutarSql(SqliteConnection conexion, SqliteTransaction transaccion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.Transaction = transaccion;
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }

    private IReadOnlyList<CasoGuardado> ListarCasos(bool enPapelera)
    {
        var sql = enPapelera
            ? "SELECT id, referencia, creado_el, modificado_el, borrado_el FROM casos WHERE borrado_el IS NOT NULL ORDER BY borrado_el DESC, id DESC"
            : "SELECT id, referencia, creado_el, modificado_el, borrado_el FROM casos WHERE borrado_el IS NULL ORDER BY modificado_el DESC, id DESC";
        if (!_preparacion.EstaLista)
        {
            return [];
        }

        return Ejecutar<IReadOnlyList<CasoGuardado>>(conexion =>
        {
            using var comando = Comando(conexion, sql);
            using var lector = comando.ExecuteReader();
            var casos = new List<CasoGuardado>();
            while (lector.Read())
            {
                casos.Add(new CasoGuardado(
                    lector.GetInt64(0),
                    lector.GetString(1),
                    Fecha(lector.GetString(2)),
                    Fecha(lector.GetString(3)),
                    lector.IsDBNull(4) ? null : Fecha(lector.GetString(4))));
            }

            return casos;
        }, _ => []);
    }

    private string? Modificar(string sql, params (string Nombre, object Valor)[] parametros)
    {
        if (!_preparacion.EstaLista)
        {
            return _preparacion.Error;
        }

        return Ejecutar(conexion =>
        {
            using var comando = Comando(conexion, sql, parametros);
            return comando.ExecuteNonQuery() > 0 ? null : MensajeYaNoEsta;
        }, error => error);
    }

    // Una conexión por operación; los errores de SQLite (disco lleno, archivo tomado) vuelven como mensaje.
    /// <summary>
    /// Anota un envío de la opción C (ADR 0019, decisión 4): cuándo, a dónde, con qué modelo, qué documento y las huellas
    /// de las imágenes. No recibe imágenes ni nombres de archivo. Devuelve el error para mostrar, o null.
    /// </summary>
    public string? RegistrarEnvioExterno(string destino, string modelo, string tipoDeDocumento, IReadOnlyList<string> huellas)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destino);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelo);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipoDeDocumento);
        ArgumentNullException.ThrowIfNull(huellas);
        if (!_preparacion.EstaLista)
        {
            return _preparacion.Error;
        }

        var ahora = Ahora();
        return Ejecutar<string?>(conexion =>
        {
            using var insertar = Comando(conexion,
                """
                INSERT INTO envios_externos (enviado_el, destino, modelo, tipo_de_documento, cantidad, huellas)
                VALUES ($ahora, $destino, $modelo, $tipo, $cantidad, $huellas)
                """,
                ("$ahora", Texto(ahora)), ("$destino", destino), ("$modelo", modelo), ("$tipo", tipoDeDocumento),
                ("$cantidad", huellas.Count), ("$huellas", string.Join(',', huellas)));
            insertar.ExecuteNonQuery();
            return null;
        }, error => error);
    }

    /// <summary>Los envíos anotados, del más nuevo al más viejo (para mostrar y para los tests).</summary>
    public IReadOnlyList<EnvioExternoRegistrado> EnviosExternos() => Ejecutar<IReadOnlyList<EnvioExternoRegistrado>>(conexion =>
    {
        using var leer = Comando(conexion,
            "SELECT enviado_el, destino, modelo, tipo_de_documento, cantidad, huellas FROM envios_externos ORDER BY id DESC");
        using var filas = leer.ExecuteReader();
        var envios = new List<EnvioExternoRegistrado>();
        while (filas.Read())
        {
            envios.Add(new EnvioExternoRegistrado(
                Fecha(filas.GetString(0)), filas.GetString(1), filas.GetString(2), filas.GetString(3), filas.GetInt32(4),
                filas.GetString(5).Split(',', StringSplitOptions.RemoveEmptyEntries)));
        }

        return envios;
    }, _ => []);

    private T Ejecutar<T>(Func<SqliteConnection, T> operacion, Func<string, T> siFalla)
    {
        try
        {
            using var conexion = Abrir(SqliteOpenMode.ReadWrite);
            return operacion(conexion);
        }
        catch (SqliteException ex)
        {
            return siFalla($"No se pudo usar la base de casos ({ex.Message}).");
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException)
        {
            // Una fila editada a mano con otro programa: se informa en vez de cortar la pantalla.
            return siFalla("La base de casos tiene datos que no se pueden leer. Restaure una copia de seguridad.");
        }
    }

    private SqliteConnection Abrir(SqliteOpenMode modo) => Abrir(_rutaDelArchivo, modo);

    private static SqliteConnection Abrir(string ruta, SqliteOpenMode modo)
    {
        // Sin pool: el archivo no queda tomado entre operaciones (se puede respaldar, restaurar y borrar en los tests).
        var cadena = new SqliteConnectionStringBuilder { DataSource = ruta, Mode = modo, Pooling = false }.ToString();
        var conexion = new SqliteConnection(cadena);
        conexion.Open();
        if (modo != SqliteOpenMode.ReadOnly)
        {
            // Lo que se borra o se reemplaza se sobrescribe con ceros: un caso eliminado no queda escondido en el archivo.
            using var seguro = Comando(conexion, "PRAGMA secure_delete = ON");
            seguro.ExecuteNonQuery();
        }

        return conexion;
    }

    private static SqliteCommand Comando(SqliteConnection conexion, string sql, params (string Nombre, object Valor)[] parametros)
    {
        var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        foreach (var (nombre, valor) in parametros)
        {
            comando.Parameters.AddWithValue(nombre, valor);
        }

        return comando;
    }

    private DateTimeOffset Ahora() => _reloj.GetUtcNow();

    // Texto ISO 8601 en UTC con ancho fijo: ordenar y comparar el texto equivale a ordenar y comparar las fechas.
    private static string Texto(DateTimeOffset fecha) => fecha.UtcDateTime.ToString(FormatoDeFecha, CultureInfo.InvariantCulture);

    private static DateTimeOffset Fecha(string texto) =>
        new(DateTime.SpecifyKind(DateTime.ParseExact(texto, FormatoDeFecha, CultureInfo.InvariantCulture), DateTimeKind.Utc));
}

/// <summary>Una fila de <c>envios_externos</c>: lo que salió de la PC con la opción C (ADR 0019).</summary>
public sealed record EnvioExternoRegistrado(
    DateTimeOffset EnviadoEl, string Destino, string Modelo, string TipoDeDocumento, int Cantidad, IReadOnlyList<string> Huellas);
