# 0028 — Programa sin consola y actualización que no choca con una segunda copia

- **Estado:** Aceptada (14/12/2026). El responsable pidió sacar la consola y arreglar la actualización; el cierre solo a los 10 minutos queda a su validación con los abogados
- **Fecha:** 2026-12-14
- **Cambia en parte:** ADR 0015, decisión 4 (se cierra con un botón o solo, ya no con "la ventana negra") y ADR 0009/0013 (el programa deja de mostrar consola)
- **Relacionados:** ADR 0020 (registro de actividad)

## Contexto

1. La ventana negra de .NET molesta a los abogados y es la forma de cerrar el programa. Cerrarla de golpe no deja
   correr el "instalar al cerrar" (ADR 0015): todo cae en la red de seguridad del arranque.
2. Actualización fallida de 0.5.1 a 0.6.1 (registro real, 14/12): el arranque lanzó el instalador y terminó; el
   abogado no vio nada y volvió a hacer doble clic **un segundo después** de que el instalador comprobó que no había
   nada abierto. Esa segunda copia (0.5.1) tomó el `.exe`, la copia de archivos falló, Inno deshizo todo y la marca
   `.intento` hizo que se omitiera 0.6.1 para siempre.

Lección: esperar al programa que lanzó el instalador **no alcanza**; el problema es una copia que arranca **durante**
la instalación y que nada avise que se está instalando.

## ¿Se cumple algún disparador?

No: sin proyecto ni paquete nuevo, sin red nueva, el motor no cambia. Se agrega un uso puntual de una API de Windows
(cuadro de mensaje) fuera de `Lectura/Windows/`, que el test de arquitectura tiene que nombrar.

## Decisiones

| # | Qué | Por qué |
|---|-----|---------|
| 1 | Ejecutable **de ventanas** (sin consola) **solo en Release** (lo que publica `release.yml`); en Debug sigue la consola. **No** con `OutputType=WinExe`: con WinExe el paquete de Blazor deja de publicar `_framework/blazor.web.js` (comprobado el 14/12). Se deja `Exe` y se marca solo el ejecutable (`_UseWindowsGraphicalUserInterface`, la propiedad que usa el SDK para WinExe); `release.yml` controla las dos cosas en el `.exe` publicado | Sin ventana negra para el abogado; `dotnet run` conserva los mensajes |
| 2 | Arranque, **antes de abrir la base**: si existe el mutex del instalador (`PrevisionAR-instalador`), deja la marca `actualizacion\reabrir` y **sale enseguida**, sin esperas ni cuadros. El instalador, al terminar, abre la versión nueva si encuentra la marca (`Check: AbrirAlTerminar or ReabrirPedido`) y la borra. La copia que abre el instalador lleva `--ReabiertoPorElInstalador` | Una copia que espera también bloquea su `.exe` y repetiría la falla del 14/12 (lo señaló la revisión del 14/12) |
| 3 | Si ya hay otra copia (mutex `Local\PrevisionAR-programa`): espera hasta 15 s la señal "ya atiende" (`Local\PrevisionAR-ya-atiende`, la enciende la copia única al arrancar el servidor), abre el navegador en `127.0.0.1:5064` y sale | Reemplaza el "puerto ocupado, presione una tecla" (que sin consola fallaría) y evita "no se puede acceder al sitio" si la otra copia está arrancando |
| 4 | Errores que impiden abrir (carpeta de datos dentro del programa, puerto tomado por otro programa, excepción al arrancar): al registro de actividad **y** un cuadro de mensaje de Windows (`MessageBoxW`, sin WinForms) en un solo archivo, p. ej. `Inicio/Windows/AvisoAlArrancar.cs` | Sin consola, un error mudo es peor que la ventana negra |
| 5 | Instalación desde el arranque con `/SILENT` (barra de progreso de Inno, sin preguntas) en vez de `/VERYSILENT`. Al cerrar sigue `/VERYSILENT` | El abogado ve "Instalando Previsión AR" y no repite el doble clic |
| 6 | Instalador silencioso, en `PrepareToInstall`: espera hasta 60 s a que desaparezca el mutex del programa (`CheckForMutexes`). Si sigue abierto, **cancela antes de tocar archivos** (código 7): el abogado lo está usando y no se le cierra; la actualización queda pendiente para el próximo cierre. Con ventanas (instalación a mano) no espera | Nunca cerrar a la fuerza un programa en uso (se perdería lo no guardado) |
| 7 | `CloseApplications=force` (solo cuenta en la instalación a mano: la silenciosa ya canceló si había algo abierto) | Un programa sin ventana no se puede cerrar "con amabilidad" con el Restart Manager; la instalación manual con el programa abierto quedaría trabada |
| 8 | Cierre: botón "Cerrar Previsión AR" en el menú (confirma, muestra "Puede cerrar esta pestaña" y llama a `StopApplication`, que lanza el instalador pendiente) y **cierre solo** tras 10 controles seguidos, uno por minuto, sin ninguna pestaña conectada (`CircuitHandler` que cuenta conexiones). Sin ícono en la bandeja | Contar controles y no minutos de reloj evita cerrar al despertar la PC de una suspensión antes de que el navegador reconecte |
| 9 | Marca de intento: se omite una versión recién después de **dos** arranques fallidos con el mismo instalador | Un "archivo en uso" es pasajero; hoy una sola falla deja afuera la versión |

Firmas orientativas:

```csharp
public static class CopiaUnica { public const string MutexDelPrograma = @"Local\PrevisionAR-programa"; public const string MutexDelInstalador = "PrevisionAR-instalador"; }
public sealed class ControlDeCierre(TimeProvider reloj, int controlesSinPestanas) { public void Conectada(); public void Desconectada(); public bool Control(); } // puro: true = cerrar
```

## Cómo se prueba

- `ControlDeCierre` (puro): 10 controles sin pestañas cierran; una conexión reinicia; 9 no; recién arrancado sin conexión cuenta igual.
- `ActualizadorTests`: desde el arranque, `/SILENT`; al cerrar, `/VERYSILENT`; omitir recién al segundo intento.
- `InstaladorTests`: `CloseApplications=force`; `PrepareToInstall` con `CheckForMutexes` y el mismo nombre que `CopiaUnica.MutexDelPrograma`; `SetupMutex` igual a `CopiaUnica.MutexDelInstalador`.
- Arquitectura: ningún `Console.` en `src/PrevisionAR.Web` (fuera de `#if DEBUG`); `ProyectoWeb_EnRelease_SinConsolaYConBlazor` (sin `WinExe`, con el Target `ProgramaSinConsola`); API de Windows solo en `Lectura/Windows/` e `Inicio/Windows/`. `release.yml` controla en el `.exe` publicado el subsistema de ventanas y `_framework/blazor.web.js` (el Target usa nombres internos del SDK: si cambian, esa prueba avisa).
- `release.yml` (Windows): (1) con el programa en uso, la actualización silenciosa termina con código 7 y no lo cierra; (2) se instala y, ya creado `SetupMutex`, se hace doble clic dos veces: código 0, el programa se reabre por la marca, queda una sola copia y la marca se borra (reproduce la falla del 14/12); (3) "Instalar ahora" con `/SILENT /ABRIRALTERMINAR`.
- `InstaladorTests`: la marca `reabrir` tiene el mismo nombre y carpeta que `Actualizador.MarcaParaReabrir`.

## Consecuencias

- El abogado no ve consola; cierra con un botón o deja de usarlo y se cierra solo a los ~10 minutos.
- Riesgo: una pestaña que el navegador "duerme" corta la conexión; si pasan 10 minutos, se pierde lo no guardado (igual que hoy al cerrar la consola). La guía lo dice.
- La PC que quedó en 0.5.1 con `omitir-0.6.1` sube sola a la próxima versión publicada (0.6.2), cuyo instalador ya trae la espera; o se instala a mano.
- Cierre ordenado en 5 segundos como máximo (`HostOptions.ShutdownTimeout`): la pestaña que tocó "Cerrar" sigue conectada y, sin ese límite, el programa tardaba 30 segundos en terminar.
