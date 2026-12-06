namespace PrevisionAR.Web.Importacion;

/// <summary>Formato de los bytes de una imagen de página.</summary>
public enum FormatoDeImagen
{
    Png,
    Jpeg,
}

/// <summary>La imagen de una página sin texto (un escaneo o una foto), tal como venía en el PDF (ADR 0019).</summary>
/// <param name="NumeroDePagina">Número de la página en el PDF, desde 1.</param>
/// <param name="Bytes">La imagen en <paramref name="Formato"/>.</param>
/// <param name="Formato">PNG o JPEG.</param>
public sealed record ImagenDePagina(int NumeroDePagina, byte[] Bytes, FormatoDeImagen Formato);

/// <summary>
/// Una palabra leída con su lugar en la página. El eje vertical va hacia abajo, como en una imagen.
/// Con esto se rearman los renglones (los lectores devuelven palabras sueltas o columnas).
/// </summary>
public sealed record PalabraUbicada(string Texto, double Izquierda, double Arriba, double Ancho, double Alto);
