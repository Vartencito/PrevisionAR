using System.Runtime.Versioning;
using Windows.Security.Cryptography;
using Windows.Security.Cryptography.DataProtection;

namespace PrevisionAR.Web.Lectura.Windows;

/// <summary>
/// Cifra con la protección de datos de Windows (DPAPI, "LOCAL=user": solo esta cuenta en esta PC). Usa la proyección de
/// Windows que el programa ya trae (ADR 0019, decisión 1), sin paquetes NuGet nuevos.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
public sealed class CifradoDeWindows : ICifradoDeLaClave
{
    private const string SoloEstaCuenta = "LOCAL=user";

    public bool Disponible => true;

    public async Task<string> Cifrar(string clave)
    {
        ArgumentNullException.ThrowIfNull(clave);
        var datos = CryptographicBuffer.ConvertStringToBinary(clave, BinaryStringEncoding.Utf8);
        var cifrado = await new DataProtectionProvider(SoloEstaCuenta).ProtectAsync(datos).AsTask().ConfigureAwait(false);
        return CryptographicBuffer.EncodeToBase64String(cifrado);
    }

    public async Task<string?> Descifrar(string cifrada)
    {
        ArgumentNullException.ThrowIfNull(cifrada);
        try
        {
            var datos = CryptographicBuffer.DecodeFromBase64String(cifrada);
            var plano = await new DataProtectionProvider().UnprotectAsync(datos).AsTask().ConfigureAwait(false);
            return CryptographicBuffer.ConvertBinaryToString(BinaryStringEncoding.Utf8, plano);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }
}
