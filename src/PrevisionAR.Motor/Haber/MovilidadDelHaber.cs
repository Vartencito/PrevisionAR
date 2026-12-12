using PrevisionAR.Motor.Modelo;
using PrevisionAR.Motor.ValoresOficiales;

namespace PrevisionAR.Motor.Haber;

/// <summary>Datos para calcular el haber mes a mes (R013).</summary>
/// <param name="Pc">PC del primer mes.</param>
/// <param name="Pap">PAP del primer mes.</param>
/// <param name="AnioInicial">Año del primer mes (el del alta o el de R007).</param>
/// <param name="MesInicial">Mes del primer mes.</param>
/// <param name="AnioFinal">Año del último mes que se quiere calcular.</param>
/// <param name="MesFinal">Último mes que se quiere calcular.</param>
/// <param name="ZonaAustral">Si la persona reside en la zona austral (R012).</param>
public sealed record DatosDeMovilidad(decimal Pc, decimal Pap, int AnioInicial, int MesInicial, int AnioFinal, int MesFinal, bool ZonaAustral)
{
    /// <summary>Si cada mes aplica el haber máximo (R012). Solo el haber reclamado de R015 puede ir sin él.</summary>
    public bool AplicarHaberMaximo { get; init; } = true;
}

/// <summary>Un mes del cuadro de movilidad.</summary>
/// <param name="Coeficiente">Coeficiente de movilidad acumulado desde el primer mes, sin redondear.</param>
/// <param name="Valores">Valores oficiales del mes (R010), con su resolución.</param>
/// <param name="Haber">Haber al pago del mes (R012).</param>
public sealed record MesDeMovilidad(decimal Coeficiente, decimal Pc, decimal Pap, ValoresDelMes Valores, ResultadoDelHaberMensual Haber)
{
    public string MesYAnio => Valores.MesYAnio;
}

/// <summary>Resultado de la movilidad: los meses calculados y, si se cortó antes, por qué.</summary>
/// <param name="VersionDeLaTabla">Versión de la tabla de valores con la que se calculó ("hasta 12/2026 (Res. ANSES …)").</param>
public sealed record ResultadoDeMovilidad(IReadOnlyList<MesDeMovilidad> Meses, string? Motivo, string VersionDeLaTabla)
{
    /// <summary>Ficha normativa con la que se calculó.</summary>
    public string Regla { get; init; } = Reglas.MovilidadDelHaber;
}

/// <summary>
/// R013 — Movilidad mensual del haber: PC y PAP del primer mes × coeficiente acumulado de la movilidad (Ley 24.241,
/// art. 32), PBU, mínimo y máximo de la tabla oficial (R010) y haber al pago con R012.
/// Ficha: docs/normativa/R013-movilidad-mensual-del-haber.md
/// </summary>
public static class MovilidadDelHaber
{
    public static ResultadoDeMovilidad Calcular(DatosDeMovilidad datos, TablaDeValoresMensuales tabla)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(tabla);
        Validar(datos);

        var meses = new List<MesDeMovilidad>();
        var coeficiente = 1m;
        var (anio, mes) = (datos.AnioInicial, datos.MesInicial);
        while ((anio * 12) + mes <= (datos.AnioFinal * 12) + datos.MesFinal)
        {
            var busqueda = tabla.Buscar(anio, mes);
            if (busqueda.Valores is not { } valores)
            {
                return new ResultadoDeMovilidad(meses, busqueda.Motivo, tabla.Version);
            }

            // Ley 24.241, art. 32: la movilidad nunca puede bajar el haber. Un porcentaje negativo es un error de la tabla.
            if (meses.Count > 0 && valores.MovilidadPorcentaje < 0m)
            {
                return new ResultadoDeMovilidad(meses,
                    $"La movilidad de {valores.MesYAnio} figura negativa ({valores.Norma}) y la ley dice que no puede bajar el haber. " +
                    "Revise el valor de esa resolución.", tabla.Version);
            }

            // El primer mes ya trae su haber: la movilidad se aplica desde el segundo.
            if (meses.Count > 0)
            {
                coeficiente *= 1m + (valores.MovilidadPorcentaje / 100m);
            }

            var pc = Redondear(datos.Pc * coeficiente);
            var pap = Redondear(datos.Pap * coeficiente);
            var haber = HaberMensual.Calcular(new DatosDelHaberMensual(valores.Pbu, pc, pap, valores.HaberMinimo, valores.HaberMaximo, datos.ZonaAustral)
            {
                AplicarHaberMaximo = datos.AplicarHaberMaximo,
            });
            meses.Add(new MesDeMovilidad(coeficiente, pc, pap, valores, haber));
            (anio, mes) = mes == 12 ? (anio + 1, 1) : (anio, mes + 1);
        }

        return new ResultadoDeMovilidad(meses, null, tabla.Version);
    }

    /// <summary>
    /// A VALIDAR (pregunta REA-12): coeficiente acumulado y redondeo a centavos. Es lo que reproduce el informe de
    /// referencia de CD-001 en los 11 meses de 2026; encadenar mes a mes se aparta 1 a 2 centavos.
    /// </summary>
    private static decimal Redondear(decimal importe) => Math.Round(importe, 2, MidpointRounding.AwayFromZero);

    private static void Validar(DatosDeMovilidad d)
    {
        if (d.Pc < 0m || d.Pap < 0m)
        {
            throw new DatosDelHaberMensualInvalidosException("La PC y la PAP no pueden ser negativas.");
        }

        if (d.MesInicial is < 1 or > 12 || d.MesFinal is < 1 or > 12)
        {
            throw new DatosDelHaberMensualInvalidosException("El mes va de 1 a 12.");
        }

        if (d.AnioInicial < FechasAdmitidas.Minima.Year || d.AnioFinal > FechasAdmitidas.Maxima.Year)
        {
            throw new DatosDelHaberMensualInvalidosException(
                $"El año va de {FechasAdmitidas.Minima.Year} a {FechasAdmitidas.Maxima.Year}.");
        }

        if ((d.AnioFinal * 12) + d.MesFinal < (d.AnioInicial * 12) + d.MesInicial)
        {
            throw new DatosDelHaberMensualInvalidosException("El último mes no puede ser anterior al primero.");
        }
    }
}
