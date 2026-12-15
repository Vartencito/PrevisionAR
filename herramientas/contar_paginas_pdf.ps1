# Cuenta las hojas de un PDF (límites I1 a I3 de docs/experiencia-de-uso.md) y, con -Imagenes, guarda cada hoja como
# PNG para mirarla. Usa el lector de PDF que trae Windows (el mismo que Lectura/Windows): no hace falta instalar nada.
# Uso: powershell -File herramientas/contar_paginas_pdf.ps1 -Pdf informe.pdf [-Imagenes carpeta]
# Los PDF con datos de clientes se procesan solo en una carpeta temporal y nunca se suben al repo.
param([Parameter(Mandatory)][string]$Pdf, [string]$Imagenes, [int]$Ancho = 1400)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime]
$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Storage.Streams.InMemoryRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
$metodos = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 }
$conResultado = $metodos | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
$sinResultado = $metodos | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' } | Select-Object -First 1
function Esperar($operacion, [Type]$tipo) { $t = $conResultado.MakeGenericMethod($tipo).Invoke($null, @($operacion)); $t.Wait(); $t.Result }

$archivo = Esperar ([Windows.Storage.StorageFile]::GetFileFromPathAsync((Resolve-Path $Pdf).Path)) ([Windows.Storage.StorageFile])
$documento = Esperar ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($archivo)) ([Windows.Data.Pdf.PdfDocument])
Write-Output "Hojas: $($documento.PageCount)"
if (-not $Imagenes) { return }

New-Item -ItemType Directory -Force $Imagenes | Out-Null
for ($i = 0; $i -lt $documento.PageCount; $i++) {
  $hoja = $documento.GetPage($i)
  $flujo = New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
  $opciones = New-Object Windows.Data.Pdf.PdfPageRenderOptions
  $opciones.DestinationWidth = $Ancho
  $sinResultado.Invoke($null, @($hoja.RenderToStreamAsync($flujo, $opciones))).Wait()
  $entrada = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($flujo.GetInputStreamAt(0))
  $salida = [System.IO.File]::Create((Join-Path (Resolve-Path $Imagenes).Path ('hoja-{0:D2}.png' -f ($i + 1))))
  $entrada.CopyTo($salida); $salida.Close(); $hoja.Dispose()
}
Write-Output "Imágenes en $Imagenes"
