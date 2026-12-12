namespace PrevisionAR.Web.Planillas;

// Tabla genérica para exportar a Excel o CSV (ADR 0022). No conoce casos ni el motor, a propósito: el cálculo del haber
// (#87) la va a reutilizar armando su propia planilla. Un test de arquitectura lo controla.

/// <summary>Un libro de planilla: una o más hojas, en orden.</summary>
public sealed record Planilla(IReadOnlyList<HojaDePlanilla> Hojas);

/// <summary>Una hoja: nombre (máximo 31 caracteres, sin <c>[ ] : * ? / \</c>), títulos de columna y filas de celdas.</summary>
/// <remarks>Una fila puede tener menos celdas que columnas: las que faltan quedan vacías.</remarks>
public sealed record HojaDePlanilla(string Nombre, IReadOnlyList<string> Columnas, IReadOnlyList<IReadOnlyList<Celda>> Filas);

/// <summary>Valor de una celda, con su tipo. Nunca una fórmula: la planilla solo lleva datos.</summary>
public abstract record Celda
{
    public static readonly Celda Vacia = new CeldaVacia();

    public static Celda Texto(string? valor) => string.IsNullOrEmpty(valor) ? Vacia : new CeldaDeTexto(valor);

    public static Celda Entero(int valor) => new CeldaEntera(valor);

    /// <summary>Importe, coeficiente o porcentaje con todos sus decimales (Excel lo puede sumar). Vacía si es null.</summary>
    public static Celda Numero(decimal? valor) => valor is { } v ? new CeldaDecimal(v) : Vacia;

    public static Celda Fecha(DateOnly? valor) => valor is { } f ? new CeldaDeFecha(f) : Vacia;

    public static Celda SiNo(bool valor) => new CeldaSiNo(valor);
}

public sealed record CeldaVacia : Celda;

public sealed record CeldaDeTexto(string Valor) : Celda;

public sealed record CeldaEntera(int Valor) : Celda;

public sealed record CeldaDecimal(decimal Valor) : Celda;

public sealed record CeldaDeFecha(DateOnly Valor) : Celda;

/// <summary>Se escribe con palabras ("Sí" o "No"), no como VERDADERO/FALSO de Excel.</summary>
public sealed record CeldaSiNo(bool Valor) : Celda
{
    public string ComoTexto => Valor ? "Sí" : "No";
}
