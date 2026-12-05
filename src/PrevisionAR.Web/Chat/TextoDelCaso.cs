using System.Globalization;
using System.Text;
using PrevisionAR.Motor.Computo;
using PrevisionAR.Web.Components;

namespace PrevisionAR.Web.Chat;

/// <summary>
/// Detalle y resumen de un caso como texto para el modelo (ADR 0017, decisión 2). Formatos fijos, sin depender de la
/// configuración regional, con los mismos números que el informe. No calcula nada: copia lo que dio el motor.
/// </summary>
public static class TextoDelCaso
{
    public static string Detalle(CasoParaElChat caso)
    {
        ArgumentNullException.ThrowIfNull(caso);
        var texto = new StringBuilder();
        var datos = caso.Caso;
        texto.Append(CultureInfo.InvariantCulture, $"[{caso.Alias}] Caso {Referencia(caso)}");
        if (datos is null)
        {
            return texto.Append(CultureInfo.InvariantCulture, $" — no se pudo abrir: {caso.ErrorDeCalculo}").ToString();
        }

        texto.AppendLine(CultureInfo.InvariantCulture, $" — fecha de cálculo {Formato.Fecha(datos.FechaDeCalculo)}");
        texto.AppendLine(CultureInfo.InvariantCulture,
            $"Datos cargados: {Formato.Sexo(datos.Sexo)}, fecha de nacimiento {Formato.Fecha(datos.FechaDeNacimiento)}. Régimen diferencial indicado: {(datos.TrabajoEnRegimenDiferencial ? "Sí" : "No")}.");
        texto.AppendLine(CultureInfo.InvariantCulture, $"Períodos ({datos.Filas.Count}):");
        foreach (var fila in datos.Filas)
        {
            var periodo = fila.APeriodo();
            texto.AppendLine(CultureInfo.InvariantCulture,
                $"- {periodo.Empleador}, {Formato.Fecha(periodo.Desde)} a {Formato.Fecha(periodo.Hasta, "sigue")}, {Formato.Tipo(periodo.Tipo).ToLowerInvariant()}, {Formato.Origen(periodo.Origen).ToLowerInvariant()}");
        }

        if (caso.Resultado is not { } resultado)
        {
            return texto.Append(CultureInfo.InvariantCulture, $"No se pudo calcular: {caso.ErrorDeCalculo}").ToString();
        }

        var pbu = resultado.Pbu;
        var computo = pbu.ComputoDeServicios;
        texto.AppendLine("Resultados del programa:");
        texto.AppendLine(CultureInfo.InvariantCulture,
            $"- {computo.Regla} Servicios con aportes: {Tiempo(computo.Total)} ({computo.Total.TotalMeses} meses completos).");
        texto.AppendLine(CultureInfo.InvariantCulture,
            $"  Hasta el {Formato.Fecha(ComputoDeServicios.CorteDeTramos.AddDays(-1))}: {Tiempo(computo.HastaJunio1994.Total)}. Desde el {Formato.Fecha(ComputoDeServicios.CorteDeTramos)}: {Tiempo(computo.DesdeJulio1994.Total)}.");
        texto.AppendLine(CultureInfo.InvariantCulture, $"  Superposiciones: {Superposiciones(computo)}. No computados: {NoComputados(computo)}.");
        texto.AppendLine(CultureInfo.InvariantCulture,
            $"- {pbu.Regla} Edad cumplida {pbu.EdadCumplidaMeses} meses; requerida {pbu.EdadRequeridaMeses} meses: {Cumple(pbu.CumpleEdad)}. Servicios {pbu.ServiciosAcreditadosMeses} de {pbu.ServiciosRequeridosMeses} meses: {Cumple(pbu.CumpleServicios)}.");
        if (pbu.MesesCompensados > 0)
        {
            texto.AppendLine(CultureInfo.InvariantCulture,
                $"  Compensación: {pbu.MesesDeEdadExcedente} meses de edad excedente; se compensan {pbu.MesesCompensados} meses de servicios.");
        }

        if (pbu.MesesDeServicioFaltantesTrasCompensar > 0)
        {
            texto.AppendLine(CultureInfo.InvariantCulture, $"  Faltan {pbu.MesesDeServicioFaltantesTrasCompensar} meses de servicios.");
        }

        texto.AppendLine(CultureInfo.InvariantCulture, $"  Resultado: {Veredicto(caso)}.");
        var aviso = resultado.AvisoRegimenDiferencial;
        texto.AppendLine(aviso.Avisa
            ? $"- {aviso.Regla} Aviso: {aviso.Texto} Motivo: {aviso.Explicacion}"
            : $"- {aviso.Regla} Sin aviso.");
        texto.AppendLine("Explicación del programa:");
        foreach (var paso in pbu.Explicacion)
        {
            texto.AppendLine(CultureInfo.InvariantCulture, $"- {paso}");
        }

        return texto.ToString().TrimEnd();
    }

    /// <summary>Una línea: alias, referencia, fecha de cálculo, servicios, edad y si cumple.</summary>
    public static string Resumen(CasoParaElChat caso)
    {
        ArgumentNullException.ThrowIfNull(caso);
        if (caso.Caso is null || caso.Resultado is null)
        {
            return $"[{caso.Alias}] {Referencia(caso)} — no se pudo calcular: {caso.ErrorDeCalculo}";
        }

        var pbu = caso.Resultado.Pbu;
        return $"[{caso.Alias}] {Referencia(caso)} — cálculo al {Formato.Fecha(caso.Caso.FechaDeCalculo)} — "
            + $"servicios con aportes {pbu.ServiciosAcreditadosMeses} meses ({pbu.ComputoDeServicios.Regla}) — "
            + $"edad {pbu.EdadCumplidaMeses} de {pbu.EdadRequeridaMeses} meses — {Veredicto(caso)} ({pbu.Regla})";
    }

    /// <summary>"cumple" o "no cumple los requisitos de la PBU verificados por el programa".</summary>
    public static string Veredicto(CasoParaElChat caso)
    {
        ArgumentNullException.ThrowIfNull(caso);
        return caso.Resultado?.Pbu.TieneDerecho == true
            ? "cumple los requisitos de la PBU verificados por el programa"
            : "no cumple los requisitos de la PBU verificados por el programa";
    }

    public static string Referencia(CasoParaElChat caso)
    {
        ArgumentNullException.ThrowIfNull(caso);
        var referencia = caso.Caso?.Referencia.Trim();
        return string.IsNullOrEmpty(referencia) ? "(sin referencia)" : $"\"{referencia}\"";
    }

    private static string Tiempo(TiempoDeServicio tiempo) =>
        $"{tiempo.Anios} {(tiempo.Anios == 1 ? "año" : "años")}, {tiempo.Meses} {(tiempo.Meses == 1 ? "mes" : "meses")}, {tiempo.Dias} {(tiempo.Dias == 1 ? "día" : "días")}";

    private static string Cumple(bool cumple) => cumple ? "cumple" : "no cumple";

    private static string Superposiciones(ResultadoDelComputo computo) =>
        computo.Superposiciones.Count == 0
            ? "ninguna"
            : string.Join("; ", computo.Superposiciones.Select(s =>
                $"{s.PeriodoA.Empleador} y {s.PeriodoB.Empleador}, del {Formato.Fecha(s.Desde)} al {Formato.Fecha(s.Hasta)}"));

    private static string NoComputados(ResultadoDelComputo computo) =>
        computo.NoComputados.Count == 0
            ? "ninguno"
            : string.Join("; ", computo.NoComputados.Select(n => $"{n.Periodo.Empleador} ({Motivo(n.Motivo)})"));

    private static string Motivo(MotivoNoComputado motivo) => motivo switch
    {
        MotivoNoComputado.SinAportes => "sin aportes",
        MotivoNoComputado.PosteriorALaFechaDeCalculo => "empieza después de la fecha de cálculo",
        _ => throw new ArgumentOutOfRangeException(nameof(motivo), motivo, "Motivo no contemplado."),
    };
}
