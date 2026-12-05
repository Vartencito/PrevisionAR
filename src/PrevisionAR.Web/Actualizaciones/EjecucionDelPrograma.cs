namespace PrevisionAR.Web.Actualizaciones;

/// <summary>Cómo corre esta copia del programa y qué versión es; se calcula una vez al arrancar (Program.cs).</summary>
public sealed record EjecucionDelPrograma(ModoDeEjecucion Modo, string Version);
