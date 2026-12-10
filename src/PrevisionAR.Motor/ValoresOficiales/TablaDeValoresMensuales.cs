namespace PrevisionAR.Motor.ValoresOficiales;

/// <summary>Resultado de buscar un mes: los valores, o el motivo por el que no hay (nunca las dos cosas).</summary>
public sealed record BusquedaDeValores(ValoresDelMes? Valores, string? Motivo)
{
    /// <summary>Ficha que respalda la búsqueda.</summary>
    public string Regla { get; init; } = Reglas.ValoresMensuales;
}

/// <summary>
/// Valores mensuales de movilidad (ficha R010, ADR 0023): un mes por fila, en orden, sin huecos ni repetidos.
/// La arma la Web desde su archivo de datos: el motor no lee archivos (regla 3).
/// </summary>
/// <remarks>
/// Un mes que no está en la tabla <b>no</b> se completa con el más cercano (regla 1: no inventar normativa):
/// <see cref="Buscar(int, int)"/> devuelve el motivo para que el abogado cargue el valor a mano.
/// </remarks>
public sealed class TablaDeValoresMensuales
{
    // Mismo rango de años que el resto del motor (Modelo/FechasAdmitidas).
    private static readonly int AnioMinimo = Modelo.FechasAdmitidas.Minima.Year;
    private static readonly int AnioMaximo = Modelo.FechasAdmitidas.Maxima.Year;

    private readonly IReadOnlyList<ValoresDelMes> _filas;

    /// <exception cref="TablaDeValoresInvalidaException">Si la tabla está vacía o mal armada (criterio 5).</exception>
    public TablaDeValoresMensuales(IReadOnlyList<ValoresDelMes> filas)
    {
        ArgumentNullException.ThrowIfNull(filas);
        if (filas.Count == 0)
        {
            throw new TablaDeValoresInvalidaException("La tabla de valores mensuales está vacía.");
        }

        for (var i = 0; i < filas.Count; i++)
        {
            ValidarFila(filas[i]);
            if (i > 0)
            {
                ValidarQueSigue(filas[i - 1], filas[i]);
            }
        }

        _filas = [.. filas];
    }

    /// <summary>Primer mes de la tabla.</summary>
    public ValoresDelMes PrimerMes => _filas[0];

    /// <summary>Último mes de la tabla.</summary>
    public ValoresDelMes UltimoMes => _filas[^1];

    /// <summary>Todos los meses, en orden.</summary>
    public IReadOnlyList<ValoresDelMes> Filas => _filas;

    /// <summary>Versión de los datos: "hasta 12/2026 (Res. ANSES 327/2026)" (criterio 6).</summary>
    public string Version => $"hasta {UltimoMes.MesYAnio} ({UltimoMes.Norma})";

    /// <summary>Busca los valores del mes de la fecha (el día no importa, criterio 2).</summary>
    public BusquedaDeValores Buscar(DateOnly fecha) => Buscar(fecha.Year, fecha.Month);

    /// <summary>Busca los valores de un mes (criterios 1, 3 y 4).</summary>
    public BusquedaDeValores Buscar(int anio, int mes)
    {
        if (mes is < 1 or > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(mes), mes, "El mes va de 1 a 12.");
        }

        if (anio < AnioMinimo || anio > AnioMaximo)
        {
            throw new ArgumentOutOfRangeException(nameof(anio), anio, $"El año va de {AnioMinimo} a {AnioMaximo}.");
        }

        var buscado = Indice(anio, mes);
        var pedido = ValoresDelMes.FormatoDeMes(anio, mes);
        if (buscado > Indice(UltimoMes))
        {
            return new BusquedaDeValores(null,
                $"Los valores de {pedido} todavía no están en esta versión del programa " +
                $"(tiene hasta {UltimoMes.MesYAnio}, {UltimoMes.Norma}). " +
                "Busque si hay una actualización o cargue el valor de la resolución de ANSES.");
        }

        if (buscado < Indice(PrimerMes))
        {
            return new BusquedaDeValores(null,
                $"Esta versión del programa tiene valores desde {PrimerMes.MesYAnio}. " +
                $"Para {pedido}, cargue el valor de la resolución de ANSES de ese mes.");
        }

        // Sin huecos (validado en el constructor): la posición se calcula directo.
        return new BusquedaDeValores(_filas[buscado - Indice(PrimerMes)], null);
    }

    private static int Indice(int anio, int mes) => (anio * 12) + (mes - 1);

    private static int Indice(ValoresDelMes fila) => Indice(fila.Anio, fila.Mes);

    private static void ValidarFila(ValoresDelMes fila)
    {
        ArgumentNullException.ThrowIfNull(fila);
        if (fila.Mes is < 1 or > 12 || fila.Anio < AnioMinimo || fila.Anio > AnioMaximo)
        {
            throw new TablaDeValoresInvalidaException($"El mes {fila.Mes}/{fila.Anio} no es válido.");
        }

        var mes = fila.MesYAnio;
        if (string.IsNullOrWhiteSpace(fila.Norma))
        {
            throw new TablaDeValoresInvalidaException($"El mes {mes} no tiene norma.");
        }

        if (string.IsNullOrWhiteSpace(fila.Fuente))
        {
            throw new TablaDeValoresInvalidaException($"El mes {mes} no tiene fuente.");
        }

        if (fila.HaberMinimo <= 0 || fila.HaberMaximo <= 0 || fila.Pbu <= 0 ||
            fila.BaseImponibleMinima <= 0 || fila.BaseImponibleMaxima <= 0)
        {
            throw new TablaDeValoresInvalidaException($"El mes {mes} tiene un importe cero o negativo.");
        }

        if (fila.HaberMinimo > fila.HaberMaximo)
        {
            throw new TablaDeValoresInvalidaException($"En el mes {mes} el haber mínimo es mayor que el máximo.");
        }

        if (fila.BaseImponibleMinima > fila.BaseImponibleMaxima)
        {
            throw new TablaDeValoresInvalidaException($"En el mes {mes} la base imponible mínima es mayor que la máxima.");
        }
    }

    private static void ValidarQueSigue(ValoresDelMes anterior, ValoresDelMes actual)
    {
        var diferencia = Indice(actual) - Indice(anterior);
        if (diferencia == 0)
        {
            throw new TablaDeValoresInvalidaException($"El mes {actual.MesYAnio} está repetido.");
        }

        if (diferencia < 0)
        {
            throw new TablaDeValoresInvalidaException(
                $"El mes {actual.MesYAnio} está después de {anterior.MesYAnio}: los meses tienen que ir en orden.");
        }

        if (diferencia > 1)
        {
            var faltante = Indice(anterior) + 1;
            throw new TablaDeValoresInvalidaException(
                $"Falta el mes {ValoresDelMes.FormatoDeMes(faltante / 12, (faltante % 12) + 1)}: la tabla no puede tener huecos.");
        }
    }
}
