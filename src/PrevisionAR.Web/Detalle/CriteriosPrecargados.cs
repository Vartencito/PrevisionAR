using PrevisionAR.Motor.Haber;
using PrevisionAR.Web.ValoresOficiales;

namespace PrevisionAR.Web.Detalle;

/// <summary>
/// Los criterios del reajuste, las diferencias y los intereses que carga el botón "Empezar el reajuste" (ADR 0025 y
/// 0027): los del informe de referencia de CD-001, para que el abogado tenga todo calculado con un clic. Son criterios judiciales que
/// el programa no decide: la pantalla los muestra como precargados y el abogado los cambia si su caso usa otros.
/// </summary>
public static class CriteriosPrecargados
{
    /// <summary>Último mes de ISBIC (personal no calificado) en la cadena del informe de referencia.</summary>
    public static readonly DateOnly FinDelIsbic = new(2009, 2, 1);

    /// <summary>Último mes de la movilidad de ANSES en la cadena; desde el siguiente, RIPTE.</summary>
    public static readonly DateOnly FinDeLaMovilidad = new(2019, 12, 1);

    /// <summary>Porcentaje de obra social sobre la diferencia del informe de referencia.</summary>
    public const decimal ObraSocial = 6m;

    /// <summary>Lo que dice el reajuste mientras sus criterios son los precargados.</summary>
    public const string AvisoDelReajuste =
        "Criterios precargados con \"Empezar el reajuste\" (los del informe de referencia, ADR 0025 y 0027): ISBIC de personal no calificado " +
        "hasta 02/2009, movilidad de ANSES hasta 12/2019 y RIPTE hasta el mes de la solicitud, sin cortar decimales y sin " +
        "tope. Son criterios del abogado: cámbielos si su caso usa otros y vuelva a calcular.";

    /// <summary>Lo que dicen las diferencias mientras sus criterios son los precargados.</summary>
    public const string AvisoDeLasDiferencias =
        "Criterios precargados con \"Empezar el reajuste\" (los del informe de referencia, ADR 0025 y 0027): primer mes proporcional y sin el " +
        "haber máximo, y desde el segundo el criterio del 15 %; obra social 6 %; sin aguinaldo, prescripción ni pagos a cuenta; intereses con la tasa pasiva del BCRA hasta " +
        "el último día que trae el programa. Son criterios del abogado: cámbielos si su caso usa otros y vuelva a calcular.";

    /// <summary>Carga en <paramref name="datos"/> la cadena, el corte y el tope precargados para la solicitud dada.</summary>
    public static void CargarReajuste(DatosDelReajusteEnEdicion datos, DateOnly solicitud)
    {
        ArgumentNullException.ThrowIfNull(datos);
        datos.Tramos.Clear();
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.IsbicNoCalificado, UltimoMes = FinDelIsbic });
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Movilidad, UltimoMes = FinDeLaMovilidad });
        datos.Tramos.Add(new TramoDeLaCadenaEnEdicion { Serie = CargaDeSeriesParaReajuste.Ripte });
        datos.MesDeAdquisicion = new DateOnly(solicitud.Year, solicitud.Month, 1);
        datos.Corte = CorteDeDecimales.SinCortar;
        datos.AplicarTope = false;
    }

    /// <summary>Si la cadena, el corte y el tope siguen siendo los precargados (para mostrar o no el aviso).</summary>
    public static bool SonLosDelReajuste(DatosDelReajusteEnEdicion datos, DateOnly solicitud)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var precargados = new DatosDelReajusteEnEdicion();
        CargarReajuste(precargados, solicitud);
        return datos.MesDeAdquisicion == precargados.MesDeAdquisicion && datos.Corte == precargados.Corte
            && datos.AplicarTope == precargados.AplicarTope
            && datos.Tramos.Select(t => (t.Serie, t.UltimoMes)).SequenceEqual(precargados.Tramos.Select(t => (t.Serie, t.UltimoMes)));
    }

    /// <summary>Si el haber máximo, el proporcional, la obra social, la tasa y el cierre siguen siendo los precargados.</summary>
    public static bool SonLosDeLasDiferencias(DatosDeLasDiferenciasEnEdicion datos, TasasDeInteresCargadas tasas)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var precargados = new DatosDeLasDiferenciasEnEdicion();
        CargarDiferencias(precargados, tasas);
        return datos.Criterio == precargados.Criterio && datos.Proporcional == precargados.Proporcional
            && datos.PorcentajeDeObraSocial == precargados.PorcentajeDeObraSocial
            && datos.TasaDeInteres == precargados.TasaDeInteres && datos.FechaDeCierre == precargados.FechaDeCierre
            && datos.CalcularAguinaldo == precargados.CalcularAguinaldo
            && datos.AplicarPrescripcion == precargados.AplicarPrescripcion && datos.Pagos.All(p => p.EstaVacio);
    }

    /// <summary>Carga los criterios de las diferencias y los intereses. La fecha de cierre es el último día de la tasa.</summary>
    public static void CargarDiferencias(DatosDeLasDiferenciasEnEdicion datos, TasasDeInteresCargadas tasas)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ArgumentNullException.ThrowIfNull(tasas);
        datos.Criterio = CriterioDelHaberMaximo.AplicarSiLaQuitaNoSupera15DesdeElSegundoMes;
        datos.Proporcional = true;
        datos.PorcentajeDeObraSocial = ObraSocial;
        datos.TasaDeInteres = CargaDeTasasDeInteres.TasaPasivaBcra;
        datos.FechaDeCierre = tasas.Buscar(CargaDeTasasDeInteres.TasaPasivaBcra)?.Hasta;

        // Aguinaldo, prescripción y pagos a cuenta quedan apagados (ADR 0026): en CD-001 junio no tiene diferencia, así que
        // el informe de referencia no muestra qué base ni qué proporcional usa (REA-19 y REA-20). Si el abogado prende el
        // aguinaldo, arranca con la base del mes de pago y meses de 30 días.
        datos.CalcularAguinaldo = false;
        datos.BaseDelAguinaldo = BaseDelAguinaldo.HaberDelMesDePago;
        datos.ProporcionalDelAguinaldo = ProporcionalDelAguinaldo.MesesDe30Dias;
        datos.AplicarPrescripcion = false;
    }
}
