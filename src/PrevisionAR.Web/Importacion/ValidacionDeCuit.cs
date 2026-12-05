namespace PrevisionAR.Web.Importacion;

/// <summary>
/// Dígito verificador de CUIT/CUIL. La usan el importador (para no confundir un teléfono con un CUIT) y el detector
/// de datos personales de "Reportar un problema" (ADR 0016). Código puro.
/// </summary>
public static class ValidacionDeCuit
{
    private static readonly int[] Pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    /// <summary>
    /// Verdadero si son 11 dígitos con verificador correcto. Módulo 11 con los pesos de AFIP/ARCA
    /// (5, 4, 3, 2, 7, 6, 5, 4, 3, 2). Resto 0 → 0; resto 1 → 9 (casos especiales).
    /// </summary>
    public static bool EsValido(string onceDigitos)
    {
        if (onceDigitos.Length != 11 || !onceDigitos.All(char.IsAsciiDigit))
        {
            return false;
        }

        var suma = 0;
        for (var i = 0; i < Pesos.Length; i++)
        {
            suma += (onceDigitos[i] - '0') * Pesos[i];
        }

        var verificador = 11 - (suma % 11);
        verificador = verificador switch { 11 => 0, 10 => 9, _ => verificador };
        return verificador == onceDigitos[10] - '0';
    }
}
