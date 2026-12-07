using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace PrevisionAR.Web.Casos;

/// <summary>Un archivo leído para importar: su nombre (para el resumen) y el caso, o el motivo por el que no se abrió.</summary>
public sealed record ArchivoParaImportar(string Nombre, AperturaDeCaso Apertura);

/// <summary>
/// "Exportar todos en formato Previsión AR" y su vuelta (ADR 0022, S2 y E1): un <c>.zip</c> con un
/// <c>.previsionar.json</c> por caso. Al armarlo copia el contenido de la base tal cual (así salen también los casos que
/// esta versión no puede abrir); al leerlo, cada archivo pasa por <see cref="ArchivoDeCasos.Abrir"/>, con la misma
/// validación y migración que "Abrir archivo". Código puro: todo en memoria, sin disco.
/// </summary>
public static class PaqueteDeCasos
{
    /// <summary>Tamaño máximo del <c>.zip</c> que se acepta (miles de casos ocupan bastante menos).</summary>
    public const long TamanioMaximoDelPaqueteEnBytes = 20L * 1024 * 1024;

    /// <summary>Máximo de archivos dentro del <c>.zip</c>.</summary>
    public const int MaximoDeArchivos = 2_000;

    /// <summary>Máximo descomprimido entre todos los archivos (contra "bombas zip").</summary>
    public const long MaximoDescomprimidoEnBytes = 50L * 1024 * 1024;

    public const string MensajeNoEsPaquete = "El archivo no es un paquete de casos de Previsión AR (.zip) o está dañado.";

    public const string MensajeDemasiadosArchivos = "El paquete tiene demasiados archivos (el máximo es 2.000 casos).";

    public const string MensajeDemasiadoGrande = "El paquete descomprimido es demasiado grande. No se importó nada.";

    public const string MensajeArchivoGrande = "El archivo supera 1 MB: no es un caso de Previsión AR.";

    public const string MensajeEntradaDanada = "El archivo está dañado dentro del .zip y no se pudo descomprimir.";

    public const string MensajeNoEsCaso = "No es un archivo de caso (.previsionar.json): se ignora.";

    public const string MensajePlanillaEnPaquete =
        "Es una planilla CSV: descomprima el .zip y elija periodos.csv (o una planilla con las columnas de la plantilla).";

    // Fecha fija de las entradas: dos exportaciones iguales dan los mismos bytes.
    private static readonly DateTimeOffset FechaDeLasEntradas = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Nombre del paquete: sin datos del cliente (ADR 0022, decisión 5).</summary>
    public static string NombreSugerido(DateOnly hoy) => $"casos-previsionar-{hoy:yyyy-MM-dd}.zip";

    /// <summary>Nombre de cada caso dentro del paquete: solo el número (caso-0001.previsionar.json), nunca la referencia.</summary>
    public static string NombreDelCaso(int numero) =>
        string.Create(CultureInfo.InvariantCulture, $"caso-{numero:0000}.previsionar.json");

    /// <summary>Arma el <c>.zip</c> con los contenidos tal cual, numerados desde 1 en el orden recibido.</summary>
    public static byte[] Armar(IReadOnlyList<string> contenidos)
    {
        ArgumentNullException.ThrowIfNull(contenidos);
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            for (var i = 0; i < contenidos.Count; i++)
            {
                var entrada = zip.CreateEntry(NombreDelCaso(i + 1), CompressionLevel.Optimal);
                entrada.LastWriteTime = FechaDeLasEntradas;
                using var flujo = entrada.Open();
                var bytes = new UTF8Encoding(false).GetBytes(contenidos[i]);
                flujo.Write(bytes);
            }
        }

        return memoria.ToArray();
    }

    /// <summary>
    /// Lee un paquete. Nunca lanza por el contenido: un archivo dañado adentro vuelve con su motivo y no impide los demás.
    /// Si el paquete entero no sirve (no es zip, demasiados archivos o demasiado grande), vuelve un único resultado fallido
    /// con el nombre del paquete.
    /// </summary>
    public static IReadOnlyList<ArchivoParaImportar> Abrir(string nombreDelPaquete, byte[] contenido)
    {
        ArgumentNullException.ThrowIfNull(contenido);
        if (contenido.LongLength > TamanioMaximoDelPaqueteEnBytes)
        {
            return [Fallido(nombreDelPaquete, MensajeDemasiadoGrande)];
        }

        try
        {
            using var zip = new ZipArchive(new MemoryStream(contenido, writable: false), ZipArchiveMode.Read);
            var archivos = zip.Entries.Where(e => !e.FullName.EndsWith('/')).ToList();
            if (archivos.Count > MaximoDeArchivos)
            {
                return [Fallido(nombreDelPaquete, MensajeDemasiadosArchivos)];
            }

            var leidos = new List<ArchivoParaImportar>();
            long total = 0;
            foreach (var entrada in archivos.OrderBy(e => e.FullName, StringComparer.Ordinal))
            {
                var nombre = $"{nombreDelPaquete} › {entrada.FullName}";
                if (!entrada.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                {
                    var esPlanilla = entrada.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
                    leidos.Add(Fallido(nombre, esPlanilla ? MensajePlanillaEnPaquete : MensajeNoEsCaso));
                    continue;
                }

                string? texto;
                try
                {
                    texto = LeerConLimite(entrada, ref total);
                }
                catch (InvalidDataException)
                {
                    // Un archivo dañado adentro (error de compresión) no anula los demás.
                    leidos.Add(Fallido(nombre, MensajeEntradaDanada));
                    continue;
                }

                if (total > MaximoDescomprimidoEnBytes)
                {
                    return [Fallido(nombreDelPaquete, MensajeDemasiadoGrande)];
                }

                leidos.Add(texto is null ? Fallido(nombre, MensajeArchivoGrande) : new ArchivoParaImportar(nombre, ArchivoDeCasos.Abrir(texto)));
            }

            return leidos;
        }
        catch (InvalidDataException)
        {
            return [Fallido(nombreDelPaquete, MensajeNoEsPaquete)];
        }
    }

    // Lee sin confiar en el tamaño que declara el zip: corta apenas pasa de 1 MB. Nulo si es más grande.
    private static string? LeerConLimite(ZipArchiveEntry entrada, ref long total)
    {
        using var flujo = entrada.Open();
        using var memoria = new MemoryStream();
        var buffer = new byte[81_920];
        int leidos;
        while ((leidos = flujo.Read(buffer, 0, buffer.Length)) > 0)
        {
            memoria.Write(buffer, 0, leidos);
            total += leidos;
            if (memoria.Length > ArchivoDeCasos.TamanioMaximoEnBytes || total > MaximoDescomprimidoEnBytes)
            {
                return null;
            }
        }

        // Un BOM al principio (algunos editores lo agregan) no es parte del JSON.
        return Encoding.UTF8.GetString(memoria.GetBuffer(), 0, (int)memoria.Length).TrimStart('﻿');
    }

    private static ArchivoParaImportar Fallido(string nombre, string motivo) => new(nombre, AperturaDeCaso.Fallida(motivo));
}
