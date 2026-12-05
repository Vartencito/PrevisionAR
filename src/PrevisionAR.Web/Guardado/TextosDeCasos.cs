using System.Globalization;

namespace PrevisionAR.Web.Guardado;

/// <summary>Cómo se muestran los casos guardados en "Mis casos" y en la papelera (mismo texto en las dos pantallas).</summary>
public static class TextosDeCasos
{
    /// <summary>La referencia, o "(sin referencia) – creado el dd/mm/aaaa" si no tiene.</summary>
    public static string Nombre(CasoGuardado caso)
    {
        ArgumentNullException.ThrowIfNull(caso);
        return string.IsNullOrWhiteSpace(caso.Referencia) ? $"(sin referencia) – creado el {Dia(caso.CreadoEl)}" : caso.Referencia;
    }

    /// <summary>Fecha en la hora de esta PC (la base guarda UTC).</summary>
    public static string Dia(DateTimeOffset fecha) => fecha.ToLocalTime().ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture);

    public static string DiaYHora(DateTimeOffset fecha) => fecha.ToLocalTime().ToString("dd'/'MM'/'yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Día en que la papelera elimina el caso (al abrir el programa, cumplidos los 30 días).</summary>
    public static string DiaDeEliminacion(CasoGuardado caso)
    {
        ArgumentNullException.ThrowIfNull(caso);
        return caso.BorradoEl is { } borrado ? Dia(borrado.AddDays(BaseDeCasos.DiasEnLaPapelera)) : string.Empty;
    }

    /// <summary>Si la referencia contiene la búsqueda, sin distinguir mayúsculas ni acentos ("perez" encuentra "Pérez").</summary>
    public static bool Coincide(CasoGuardado caso, string? busqueda)
    {
        ArgumentNullException.ThrowIfNull(caso);
        return string.IsNullOrWhiteSpace(busqueda)
            || CultureInfo.InvariantCulture.CompareInfo.IndexOf(caso.Referencia, busqueda.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
