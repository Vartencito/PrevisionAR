# Prueba desde cero (para el responsable o una sesión local)

Pasos para publicar la versión, instalar todo en una PC con Windows y probar el programa con un caso ficticio y uno real. Sirve también de traspaso para una sesión de IA que corra en la PC del responsable.

## Estado al 06/12/2026

- En `main` están el chat del asistente completo (ADR 0017, fase local: PR #78 a #82), la guía de uso actualizada (`docs/guia-de-uso.md`) y la decisión de no registrar el software (`docs/conocimiento/marco-legal-del-software.md`, issue #21 cerrado).
- **La v0.2.0 está publicada** (06/12/2026), con el instalador, el `.zip` y `SHA256SUMS.txt`. Como la versión se creó desde la web, "release" falló al querer crearla de nuevo y los archivos se subieron a mano desde los que armó esa misma ejecución (mismas huellas). Desde este cambio, si la versión ya existe, "release" solo le sube los archivos.
- **Prueba ficticia (sección 4) hecha el 06/12/2026** en una PC con Windows 11, Ollama 0.40.21 y placa de video: los números coincidieron. Diferencias del asistente para revisar: a "¿Y si trabaja dos años más?" respondió "No figura en los datos del programa" en lugar de pedir que se cargue el período; a "¿Qué casos cumplen?" agregó una viñeta suelta "No figura en los datos del programa"; la primera respuesta tardó 2 min 10 s (carga del modelo), las siguientes, segundos.
- **Pendiente para el responsable:**
  - la prueba manual con un modelo real (ADR 0017, decisión 7: respuestas que pasan el control, tiempos y que Ollama informe `prompt_tokens` completo);
  - verificar la licencia y el tamaño de `llama3.2:3b` en <https://ollama.com/library/llama3.2>;
  - responder dos preguntas del ADR 0017: ¿se guarda la conversación? ¿se manda afuera el índice de toda la base, tapado?
- Lo que espera al abogado sigue en `docs/estado-del-proyecto.md` y en `docs/conocimiento/preguntas-previsionalista.md`.

## 1. Publicar la v0.2.0

**Desde GitHub (recomendado):** en <https://github.com/Vartencito/PrevisionAR/releases>, entrar a **Draft a new release** y completar:

- **Choose a tag:** escribir `v0.2.0` y elegir **Create new tag on publish**;
- **Target:** `main`;
- **Title:** `v0.2.0`.

Después tocar **Publish release**. En la pestaña **Actions** tiene que correr "release" hasta quedar en verde; al terminar, la release tiene el instalador, el `.zip` y `SHA256SUMS.txt`.

**Desde la PC, si "release" no corre:** instalar Git para Windows (<https://git-scm.com/download/win>), abrir PowerShell y ejecutar, en este orden:

```powershell
cd $HOME\Documents
git clone https://github.com/Vartencito/PrevisionAR.git
cd $HOME\Documents\PrevisionAR
git fetch origin
git tag v0.2.0 origin/main
git push origin v0.2.0
```

## 2. Instalar Previsión AR

1. En la release v0.2.0, descargar `PrevisionAR-v0.2.0-instalador-windows.exe` y abrirlo. Si aparece "Windows protegió su PC", tocar **Más información** y después **Ejecutar de todas formas**.
2. Seguir los pasos: no pide administrador. Dejar marcadas las actualizaciones automáticas.
3. Abrir el programa. Se abre el navegador (desde la v0.6.2 no hay ventana negra; se cierra con "Cerrar Previsión AR"). Si el navegador no se abre: `http://127.0.0.1:5064`.
4. En **Configuración**, la versión tiene que ser 0.2.0.

## 3. Instalar el asistente de IA (opcional)

1. Instalar Ollama desde <https://ollama.com/download>.
2. En "Símbolo del sistema", en cualquier carpeta: `ollama pull llama3.2:3b` (unos 2 GB).
3. En Previsión AR, entrar a **Configuración**, sección **Asistente de IA**, y tocar **Probar conexión**. Tiene que decir "Conectado. Modelos instalados: llama3.2:3b".

## 4. Prueba ficticia (resultado conocido)

En **Cómputo y requisitos de la PBU**, cargar:

- **Referencia:** `Prueba 1`.
- **Persona:** mujer, nacida el 10/05/1964.
- **Fecha de cálculo:** 01/12/2026.
- **Períodos:**

| Empleador | Desde | Hasta | Tipo | Aportes |
|---|---|---|---|---|
| Comercio Ficticio SA | 01/03/1988 | 30/06/1994 | Dependencia | Con aportes |
| Fábrica Inventada SRL | 01/07/1994 | 31/12/2005 | Dependencia | Con aportes |
| Actividad autónoma | 01/01/2004 | 31/12/2010 | Autónomo | Con aportes |
| Empleo sin aportes | 01/01/2011 | 31/12/2012 | Dependencia | Sin aportes |
| Estudio Ficticio | 01/03/2013 | (vacío) | Dependencia | Con aportes |

**Calcular** tiene que dar:

- 36 años, 7 meses y 1 día (439 meses);
- superposición del 01/01/2004 al 31/12/2005;
- edad: 750 meses, contra 720 requeridos;
- **cumple**.

**Guardar.** Con **Guardar como caso nuevo**, crear la variante `Prueba 2` sin la fila "Estudio Ficticio". Tiene que dar 22 años, 10 meses y 0 días (274 meses), **no cumple**, y aparece el aviso de régimen diferencial (R008).

**Asistente**:

1. Abrir "Prueba 1", tocar **Calcular**, abrir **Preguntar al asistente sobre este caso** y tocar **Explicar este informe**. Cada número de la respuesta tiene que estar en el informe.
2. En el menú **Asistente**, preguntar:
   - "¿Qué casos cumplen los requisitos?";
   - "¿Qué pasa con Prueba 2?";
   - "¿Y si trabaja dos años más?" (tiene que pedir que se cargue el período y se calcule).
3. Cerrar Ollama y abrir **Asistente**: tienen que aparecer los pasos de instalación.

## 5. Prueba real

Todo queda en la PC. **No subir el caso ni sus datos al repositorio, a un reporte ni a una conversación con IA en la nube.**

1. Descargar de Mi ANSES el PDF "Toda la historia laboral".
2. En **Nuevo caso**, cargar los datos de la persona y la fecha de cálculo.
3. En **Historia laboral**, abrir **Importar desde la historia laboral de Mi ANSES**, después **Abrir el archivo**, y elegir el PDF.
4. Revisar la columna **Revisar** y cargar a mano las líneas no leídas. Tocar **Agregar a la tabla**, después **Calcular** y después **Guardar**.
5. Comparar con el cómputo de ANSES, si se tiene. Anotar las diferencias sin datos personales.

## 6. Qué anotar

- En la prueba ficticia, si cada resultado coincidió.
- En la prueba real, qué se importó bien y qué hubo que corregir, descrito sin datos personales.
- En el asistente: respuestas mostradas y descartadas, tiempos y la licencia del modelo.
- Los errores van por **Reportar un problema**, sin datos reales.
