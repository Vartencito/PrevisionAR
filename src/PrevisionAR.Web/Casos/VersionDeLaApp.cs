using System.Reflection;

namespace PrevisionAR.Web.Casos;

/// <summary>Versión del programa que se anota en cada caso guardado (archivo o base).</summary>
public static class VersionDeLaApp
{
    public static string Actual { get; } =
        typeof(VersionDeLaApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "desconocida";
}
