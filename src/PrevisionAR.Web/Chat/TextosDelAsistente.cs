using PrevisionAR.Asistente.Proveedores;

namespace PrevisionAR.Web.Chat;

/// <summary>Lo que ve el abogado según el estado del modelo (ADR 0017, decisión 4). Lo usan "Configuración" y el chat.</summary>
public static class TextosDelAsistente
{
    public const string AvisoFijo =
        "Asistente de IA: puede equivocarse. No calcula ni decide: solo repite y explica los resultados del programa. Verifique siempre en el informe. No reemplaza su criterio profesional.";

    public const string SinModelo = "No se encontró un modelo de IA en esta PC.";

    public const string Externa = "Externa: todavía no habilitada. El programa no envía nada a esta dirección.";

    public const string Local = "Local: los datos no salen de esta PC.";

    /// <summary>Pasos para instalar Ollama y el modelo, en orden.</summary>
    public static IReadOnlyList<string> PasosDeInstalacion(string modelo) =>
    [
        "Descargue Ollama para Windows desde su página oficial (ollama.com) e instálelo.",
        $"Abra \"Símbolo del sistema\" y escriba: ollama pull {modelo} (descarga unos 2 GB, una sola vez).",
        "Vuelva acá y toque \"Comprobar de nuevo\".",
    ];

    public const string Requisitos =
        "Requisitos: 8 GB de memoria y 3 GB libres en disco. Sin placa de video funciona, pero lento. El resto del programa funciona igual sin el asistente.";

    /// <summary>"Local: ..." o "Externa: ..." según la dirección. Nunca lo elige el abogado.</summary>
    public static string TipoDeDireccion(Uri direccion) => DireccionesLocales.EsLocal(direccion) ? Local : Externa;

    /// <summary>Resumen de una línea del estado del proveedor.</summary>
    public static string Estado(EstadoDelProveedor estado) => estado switch
    {
        EstadoDelProveedor.Listo listo => $"Conectado. Modelos instalados: {string.Join(", ", listo.ModelosInstalados)}.",
        EstadoDelProveedor.SinServidor => SinModelo,
        EstadoDelProveedor.FaltaElModelo falta =>
            $"Ollama está instalado, pero falta el modelo {falta.Modelo}. Escriba \"ollama pull {falta.Modelo}\" en \"Símbolo del sistema\""
            + (falta.ModelosInstalados.Count > 0 ? $" o elija en Configuración uno de los instalados: {string.Join(", ", falta.ModelosInstalados)}." : "."),
        EstadoDelProveedor.ExternoNoHabilitado => Externa,
        EstadoDelProveedor.Fallo fallo => fallo.Mensaje,
        _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, "Estado no contemplado."),
    };
}
