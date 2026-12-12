namespace PrevisionAR.Motor.ValoresOficiales;

/// <summary>
/// Serie de índices de actualización de remuneraciones (ficha R011, ADR 0024): un mes por fila, en orden, sin huecos ni
/// repetidos, más las disposiciones que la publicaron. Cada disposición repite la serie completa y le agrega un
/// trimestre, por eso se guarda una sola serie (ADR 0024, decisión 2). La arma la Web desde sus archivos de datos.
/// </summary>
/// <remarks>
/// Un mes que no está en la serie <b>no</b> se completa con el más cercano (regla 1): se devuelve el motivo para que el
/// abogado cargue el índice o el coeficiente.
/// </remarks>
public sealed class SerieDeIndices
{
    private static readonly int AnioMinimo = Modelo.FechasAdmitidas.Minima.Year;
    private static readonly int AnioMaximo = Modelo.FechasAdmitidas.Maxima.Year;

    private readonly IReadOnlyList<IndiceDelMes> _indices;
    private readonly IReadOnlyList<DisposicionDeIndices> _disposiciones;

    /// <param name="indices">Los meses, en orden.</param>
    /// <param name="disposiciones">Las disposiciones, en orden de vigencia; la última publica hasta el último mes.</param>
    /// <exception cref="SerieDeIndicesInvalidaException">Si algo está mal armado (criterio 9).</exception>
    public SerieDeIndices(IReadOnlyList<IndiceDelMes> indices, IReadOnlyList<DisposicionDeIndices> disposiciones)
    {
        ArgumentNullException.ThrowIfNull(indices);
        ArgumentNullException.ThrowIfNull(disposiciones);
        if (indices.Count == 0)
        {
            throw new SerieDeIndicesInvalidaException("La serie de índices está vacía.");
        }

        for (var i = 0; i < indices.Count; i++)
        {
            ValidarMes(indices[i]);
            if (i > 0)
            {
                ValidarQueSigue(indices[i - 1], indices[i]);
            }
        }

        ValidarDisposiciones(disposiciones, indices[^1]);
        _indices = [.. indices];
        _disposiciones = [.. disposiciones];
    }

    /// <summary>Primer mes de la serie.</summary>
    public IndiceDelMes PrimerMes => _indices[0];

    /// <summary>Último mes de la serie.</summary>
    public IndiceDelMes UltimoMes => _indices[^1];

    /// <summary>Todos los meses, en orden.</summary>
    public IReadOnlyList<IndiceDelMes> Indices => _indices;

    /// <summary>Las disposiciones, en orden de vigencia.</summary>
    public IReadOnlyList<DisposicionDeIndices> Disposiciones => _disposiciones;

    /// <summary>La disposición que publicó el último mes.</summary>
    public DisposicionDeIndices UltimaDisposicion => _disposiciones[^1];

    /// <summary>Versión de los datos: "hasta 02/2027 (Disp. SSSS 15/2026)".</summary>
    public string Version => $"hasta {UltimoMes.MesYAnio} ({UltimaDisposicion.Norma})";

    /// <summary>Busca el índice de un mes (nunca el más cercano).</summary>
    public BusquedaDeIndice Buscar(int anio, int mes)
    {
        ValidarArgumentos(anio, mes);
        var pedido = ValoresDelMes.FormatoDeMes(anio, mes);
        var buscado = Numero(anio, mes);
        if (buscado > Numero(UltimoMes))
        {
            return new BusquedaDeIndice(null,
                $"El índice de {pedido} todavía no está en esta versión del programa " +
                $"(tiene hasta {UltimoMes.MesYAnio}, {UltimaDisposicion.Norma}). " +
                "Busque si hay una actualización, cargue el índice de la disposición nueva o use los importes actualizados del PRPA.");
        }

        if (buscado < Numero(PrimerMes))
        {
            return new BusquedaDeIndice(null,
                $"La serie de índices empieza en {PrimerMes.MesYAnio}. " +
                $"Para {pedido}, cargue el coeficiente o use el importe actualizado del PRPA.");
        }

        // Sin huecos (validado en el constructor): la posición se calcula directo.
        return new BusquedaDeIndice(_indices[buscado - Numero(PrimerMes)].Indice, null);
    }

    /// <summary>
    /// Coeficiente = índice del mes de adquisición ÷ índice del mes devengado, sin redondear (Res. SSS 3/2021, art. 4,
    /// ap. 3; criterios 1, 3, 5 y 6). Qué mes es el de adquisición lo elige el abogado (pregunta R009-9).
    /// </summary>
    public BusquedaDeCoeficiente CoeficienteDe(int anioDeAdquisicion, int mesDeAdquisicion, int anioDevengado, int mesDevengado)
    {
        ValidarArgumentos(anioDeAdquisicion, mesDeAdquisicion);
        ValidarArgumentos(anioDevengado, mesDevengado);
        if (Numero(anioDevengado, mesDevengado) > Numero(anioDeAdquisicion, mesDeAdquisicion))
        {
            return new BusquedaDeCoeficiente(null, null, null, PosteriorAlMesDelIndice(anioDeAdquisicion, mesDeAdquisicion, anioDevengado, mesDevengado));
        }

        var adquisicion = Buscar(anioDeAdquisicion, mesDeAdquisicion);
        if (adquisicion.Indice is not { } indiceDeAdquisicion)
        {
            return new BusquedaDeCoeficiente(null, null, null, adquisicion.Motivo);
        }

        return CoeficienteConIndice(indiceDeAdquisicion, anioDeAdquisicion, mesDeAdquisicion, anioDevengado, mesDevengado);
    }

    /// <summary>
    /// Igual que <see cref="CoeficienteDe"/>, con el índice del mes de adquisición que cargó el abogado porque la serie
    /// todavía no lo tiene (criterio 4). Lo tipea el abogado: un índice cero o negativo no lanza, devuelve el motivo.
    /// </summary>
    public BusquedaDeCoeficiente CoeficienteConIndice(
        decimal indiceDeAdquisicion, int anioDeAdquisicion, int mesDeAdquisicion, int anioDevengado, int mesDevengado)
    {
        ValidarArgumentos(anioDeAdquisicion, mesDeAdquisicion);
        ValidarArgumentos(anioDevengado, mesDevengado);
        if (indiceDeAdquisicion <= 0)
        {
            return new BusquedaDeCoeficiente(null, null, null, "El índice tiene que ser mayor que cero.");
        }

        if (Numero(anioDevengado, mesDevengado) > Numero(anioDeAdquisicion, mesDeAdquisicion))
        {
            return new BusquedaDeCoeficiente(null, null, null, PosteriorAlMesDelIndice(anioDeAdquisicion, mesDeAdquisicion, anioDevengado, mesDevengado));
        }

        var delMes = Buscar(anioDevengado, mesDevengado);
        if (delMes.Indice is not { } indiceDelMes)
        {
            return new BusquedaDeCoeficiente(null, indiceDeAdquisicion, null, delMes.Motivo);
        }

        return new BusquedaDeCoeficiente(indiceDeAdquisicion / indiceDelMes, indiceDeAdquisicion, indiceDelMes, null);
    }

    /// <summary>
    /// Disposición que alcanza a un cese en esa fecha, según su art. 1 (criterio 10). No decide si la cesación es el
    /// cese o la solicitud (pregunta R009-9): la pantalla muestra las dos. Antes de la primera, o desde que empieza el
    /// trimestre siguiente a la última (disposición que esta versión todavía no tiene), devuelve <c>null</c>.
    /// </summary>
    public DisposicionDeIndices? DisposicionParaCese(DateOnly fechaDeCese)
    {
        // Las disposiciones rigen desde el último día del mes: la siguiente, el último día del mes tres meses después.
        var siguiente = UltimoDiaDelMes(UltimaDisposicion.CesesDesde.AddMonths(3));
        return fechaDeCese >= siguiente ? null : _disposiciones.LastOrDefault(d => d.CesesDesde <= fechaDeCese);
    }

    /// <summary>Disposición que alcanza a una solicitud en esa fecha, según su art. 1 (criterio 10); <c>null</c> como en el cese.</summary>
    public DisposicionDeIndices? DisposicionParaSolicitud(DateOnly fechaDeSolicitud)
    {
        var siguiente = UltimaDisposicion.SolicitudesDesde.AddMonths(3);
        return fechaDeSolicitud >= siguiente ? null : _disposiciones.LastOrDefault(d => d.SolicitudesDesde <= fechaDeSolicitud);
    }

    private static DateOnly UltimoDiaDelMes(DateOnly fecha) =>
        new(fecha.Year, fecha.Month, DateTime.DaysInMonth(fecha.Year, fecha.Month));

    internal static string PosteriorAlMesDelIndice(int anioDeAdquisicion, int mesDeAdquisicion, int anioDevengado, int mesDevengado) =>
        $"{ValoresDelMes.FormatoDeMes(anioDevengado, mesDevengado)} es posterior al mes del índice " +
        $"({ValoresDelMes.FormatoDeMes(anioDeAdquisicion, mesDeAdquisicion)}): revise la carga.";

    private static int Numero(int anio, int mes) => (anio * 12) + (mes - 1);

    private static int Numero(IndiceDelMes fila) => Numero(fila.Anio, fila.Mes);

    private static void ValidarArgumentos(int anio, int mes)
    {
        if (mes is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(mes), mes, "El mes va de 1 a 12.");
        }

        if (anio < AnioMinimo || anio > AnioMaximo)
        {
            throw new ArgumentOutOfRangeException(nameof(anio), anio, $"El año va de {AnioMinimo} a {AnioMaximo}.");
        }
    }

    private static void ValidarMes(IndiceDelMes fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        if (fila.Mes is < 1 or > 12 || fila.Anio < AnioMinimo || fila.Anio > AnioMaximo)
        {
            throw new SerieDeIndicesInvalidaException($"El mes {fila.Mes}/{fila.Anio} no es válido.");
        }

        if (fila.Indice <= 0)
        {
            throw new SerieDeIndicesInvalidaException($"El índice de {fila.MesYAnio} tiene que ser mayor que cero.");
        }
    }

    private static void ValidarQueSigue(IndiceDelMes anterior, IndiceDelMes actual)
    {
        var diferencia = Numero(actual) - Numero(anterior);
        if (diferencia == 0)
        {
            throw new SerieDeIndicesInvalidaException($"El mes {actual.MesYAnio} está repetido.");
        }

        if (diferencia < 0)
        {
            throw new SerieDeIndicesInvalidaException(
                $"El mes {actual.MesYAnio} aparece después de {anterior.MesYAnio} en el archivo: los meses tienen que ir en orden.");
        }

        if (diferencia > 1)
        {
            var faltante = Numero(anterior) + 1;
            throw new SerieDeIndicesInvalidaException(
                $"Falta el mes {ValoresDelMes.FormatoDeMes(faltante / 12, (faltante % 12) + 1)}: la serie no puede tener huecos.");
        }
    }

    private static void ValidarDisposiciones(IReadOnlyList<DisposicionDeIndices> disposiciones, IndiceDelMes ultimoMes)
    {
        if (disposiciones.Count == 0)
        {
            throw new SerieDeIndicesInvalidaException("La serie no tiene ninguna disposición que la respalde.");
        }

        for (var i = 0; i < disposiciones.Count; i++)
        {
            var disposicion = disposiciones[i];
            ArgumentNullException.ThrowIfNull(disposicion);
            if (string.IsNullOrWhiteSpace(disposicion.Norma))
            {
                throw new SerieDeIndicesInvalidaException($"La disposición {i + 1} no tiene norma.");
            }

            if (string.IsNullOrWhiteSpace(disposicion.Anexo))
            {
                throw new SerieDeIndicesInvalidaException($"La {disposicion.Norma} no tiene el código de su anexo.");
            }

            if (string.IsNullOrWhiteSpace(disposicion.Fuente))
            {
                throw new SerieDeIndicesInvalidaException($"La {disposicion.Norma} no tiene fuente.");
            }

            if (disposicion.UltimoMes is < 1 or > 12)
            {
                throw new SerieDeIndicesInvalidaException($"La {disposicion.Norma} tiene un último mes no válido.");
            }

            if (i > 0 && (disposicion.CesesDesde <= disposiciones[i - 1].CesesDesde ||
                          disposicion.SolicitudesDesde <= disposiciones[i - 1].SolicitudesDesde))
            {
                throw new SerieDeIndicesInvalidaException(
                    $"La {disposicion.Norma} tiene que regir después de la {disposiciones[i - 1].Norma}: van en orden.");
            }

            // Cada disposición agrega un trimestre a la serie (ADR 0024, decisión 4: tramos seguidos, sin superponerse).
            if (i > 0 && Numero(disposicion.UltimoAnio, disposicion.UltimoMes) !=
                         Numero(disposiciones[i - 1].UltimoAnio, disposiciones[i - 1].UltimoMes) + 3)
            {
                throw new SerieDeIndicesInvalidaException(
                    $"La {disposicion.Norma} tiene que publicar tres meses más que la {disposiciones[i - 1].Norma}.");
            }
        }

        var ultima = disposiciones[^1];
        if (Numero(ultima.UltimoAnio, ultima.UltimoMes) != Numero(ultimoMes))
        {
            throw new SerieDeIndicesInvalidaException(
                $"La serie llega a {ultimoMes.MesYAnio} y la {ultima.Norma} publica hasta " +
                $"{ValoresDelMes.FormatoDeMes(ultima.UltimoAnio, ultima.UltimoMes)}: tienen que coincidir.");
        }
    }
}
