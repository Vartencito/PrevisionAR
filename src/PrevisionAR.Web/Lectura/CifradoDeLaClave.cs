namespace PrevisionAR.Web.Lectura;

/// <summary>
/// Cifra la clave del proveedor en la nube (opción C del ADR 0019) con la cuenta de Windows del abogado (DPAPI), para
/// que no quede en claro en lectura.json: otra cuenta u otra PC no la pueden descifrar.
/// </summary>
public interface ICifradoDeLaClave
{
    /// <summary>Falso fuera de Windows: sin cifrado no se guarda ninguna clave (y no se puede usar la opción C).</summary>
    bool Disponible { get; }

    /// <summary>Texto en base64 para guardar.</summary>
    Task<string> Cifrar(string clave);

    /// <summary>La clave, o null si no se puede descifrar (otra cuenta, otra PC o archivo dañado).</summary>
    Task<string?> Descifrar(string cifrada);
}

/// <summary>Fuera de Windows (por ejemplo, en el CI de Linux).</summary>
public sealed class SinCifradoDeLaClave : ICifradoDeLaClave
{
    public bool Disponible => false;

    public Task<string> Cifrar(string clave) => throw new InvalidOperationException("No hay cifrado de claves en este sistema.");

    public Task<string?> Descifrar(string cifrada) => Task.FromResult<string?>(null);
}
