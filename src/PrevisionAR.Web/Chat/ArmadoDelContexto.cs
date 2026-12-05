using System.Globalization;
using System.Text;
using PrevisionAR.Asistente.Chat;

namespace PrevisionAR.Web.Chat;

/// <summary>Lo que hace falta para armar el contexto de una pregunta.</summary>
/// <param name="CasoActual">El caso de la pantalla con su último cálculo; nulo en la página "Asistente".</param>
/// <param name="CasosDeLaBase">Todos los casos activos, ya calculados (<see cref="CasosParaElChat.Calcular"/>).</param>
/// <param name="Marcados">Ids que el abogado marcó para mirar en detalle (se usan los primeros 3).</param>
/// <param name="Pregunta">Lo que escribió el abogado.</param>
/// <param name="CaracteresDisponibles">Lugar para los hechos (<see cref="AsistenteDelChat.CaracteresParaLosHechos"/>).</param>
/// <param name="ParaEnvioExterno">Tapado por estructura: fase externa, todavía no disponible.</param>
public sealed record PedidoDeContexto(
    CasoParaElChat? CasoActual,
    IReadOnlyList<CasoParaElChat> CasosDeLaBase,
    IReadOnlyList<long> Marcados,
    string Pregunta,
    int CaracteresDisponibles,
    bool ParaEnvioExterno = false);

/// <summary>El contexto armado, más lo que la pantalla necesita para mostrar qué se usó.</summary>
/// <param name="ParaElAsistente">Los hechos, para el Asistente.</param>
/// <param name="PreguntaParaEnviar">La pregunta tal como se envía.</param>
/// <param name="Alias">"C12" → "carpeta 123". Solo para la pantalla: nunca va al Asistente.</param>
/// <param name="Incluido">"Detalle de C12", "Índice de 42 casos", "Resumen de 30 de 42 casos".</param>
/// <param name="NoEntro">Avisos de lo que no entró en el presupuesto.</param>
/// <param name="CasosIncluidos">Ids de los casos que figuran en detalle o en resumen.</param>
public sealed record ContextoArmado(
    ContextoDelChat ParaElAsistente,
    string PreguntaParaEnviar,
    IReadOnlyDictionary<string, string> Alias,
    IReadOnlyList<string> Incluido,
    IReadOnlyList<string> NoEntro,
    IReadOnlyList<long> CasosIncluidos);

/// <summary>
/// Arma, sin IA, los hechos que ve el modelo (ADR 0017, decisión 2). Determinístico: mismos datos, mismo texto. Nunca
/// pasa de <see cref="PedidoDeContexto.CaracteresDisponibles"/>. Prioridad: caso actual en detalle, hasta 3 marcados,
/// hasta 3 nombrados en la pregunta, el índice de la base y los resúmenes, del más reciente al más viejo.
/// </summary>
public static class ArmadoDelContexto
{
    public const int MaximoDeMarcados = 3;

    public const int MaximoDeNombrados = 3;

    /// <summary>Alias por lista del índice antes de "y N más".</summary>
    public const int MaximoDeAliasPorLista = 15;

    private const string Separador = "\n\n";

    private const string EncabezadoDeResumenes = "RESÚMENES (del más reciente al más viejo):";

    public static ContextoArmado Armar(PedidoDeContexto pedido)
    {
        ArgumentNullException.ThrowIfNull(pedido);
        if (pedido.ParaEnvioExterno)
        {
            throw new NotSupportedException("El envío externo todavía no está habilitado (ADR 0017, fase externa).");
        }

        var armado = new Armado(pedido.CaracteresDisponibles);
        var actual = pedido.CasoActual;
        var deLaBase = pedido.CasosDeLaBase.Where(c => actual?.Id is null || c.Id != actual.Id).ToList();
        var detallados = new HashSet<long>();

        // 1. Caso actual en detalle.
        if (actual is not null)
        {
            if (armado.Agregar(TextoDelCaso.Detalle(actual)))
            {
                armado.Incluir(actual, $"Detalle de {actual.Alias}");
            }
            else
            {
                armado.NoEntro.Add($"No entró el detalle de {actual.Alias}: use una ventana de contexto más grande en Configuración.");
            }
        }

        // 2 y 3. Marcados y nombrados, en detalle (hasta 3 de cada uno).
        var porId = deLaBase.Where(c => c.Id is not null).ToDictionary(c => c.Id!.Value);
        var marcados = pedido.Marcados.Distinct().Where(porId.ContainsKey).Take(MaximoDeMarcados).ToList();
        // Se excluyen solo los marcados que se tomaron: un cuarto marcado que además se nombra entra como nombrado.
        var nombrados = CasosNombrados.Buscar(pedido.Pregunta, deLaBase).Where(id => !marcados.Contains(id)).Take(MaximoDeNombrados);
        foreach (var id in marcados.Concat(nombrados))
        {
            var caso = porId[id];
            if (armado.Agregar(TextoDelCaso.Detalle(caso)))
            {
                armado.Incluir(caso, $"Detalle de {caso.Alias}");
                detallados.Add(id);
            }
            else
            {
                armado.NoEntro.Add($"No entró el detalle de {caso.Alias}: desmarque otro caso o use una ventana más grande.");
            }
        }

        // 4. Índice de la base (los conteos los hace el programa, no la IA).
        if (deLaBase.Count > 0 || actual?.Id is not null)
        {
            var todos = actual?.Id is not null ? [actual, .. deLaBase] : deLaBase;
            if (armado.Agregar(Indice(todos)))
            {
                armado.Incluido.Add($"Índice de {todos.Count} casos");
            }
            else
            {
                armado.NoEntro.Add("No entró el índice de la base: use una ventana más grande.");
            }
        }

        // 5. Resúmenes de una línea, del más reciente al más viejo, mientras entren (con lugar para la nota final).
        var paraResumir = deLaBase.Where(c => c.Id is null || !detallados.Contains(c.Id.Value))
            .OrderByDescending(c => c.ModificadoEl).ThenByDescending(c => c.Id).ToList();
        if (paraResumir.Count > 0)
        {
            // Primero se arma la sección con todos los que podrían entrar y se sacan líneas del final hasta que entre
            // con su nota real; recién entonces se marcan los casos como incluidos. Así "Se usó" nunca dice más de lo
            // que de verdad recibe el modelo.
            var lineas = paraResumir.Select(TextoDelCaso.Resumen).ToList();
            // Largo de la sección con las primeras k líneas, sin armar el texto en cada intento (la base puede ser grande).
            var largoDeLineas = lineas.Sum(l => 1 + l.Length);
            var cantidad = lineas.Count;
            while (cantidad > 0 && !armado.Entra(EncabezadoDeResumenes.Length + largoDeLineas + 1 + NotaDeResumenes(cantidad, paraResumir.Count, deLaBase.Count).Length))
            {
                cantidad--;
                largoDeLineas -= 1 + lineas[cantidad].Length;
            }

            if (cantidad > 0 && armado.Agregar(SeccionDeResumenes(lineas, cantidad, paraResumir.Count, deLaBase.Count)))
            {
                foreach (var caso in paraResumir.Take(cantidad))
                {
                    armado.Incluir(caso, null);
                }

                armado.Incluido.Add($"Resumen de {cantidad} de {paraResumir.Count} casos");
            }
            else
            {
                cantidad = 0;
            }

            var lineasIncluidas = cantidad;
            if (lineasIncluidas < paraResumir.Count)
            {
                armado.NoEntro.Add($"{paraResumir.Count - lineasIncluidas} casos quedaron fuera de los resúmenes (solo figuran en el índice). Para verlos, nómbrelos o márquelos.");
            }
        }

        return new ContextoArmado(
            new ContextoDelChat(armado.Texto, PrivacidadDelContexto.Local),
            pedido.Pregunta,
            armado.Alias,
            armado.Incluido,
            armado.NoEntro,
            armado.CasosIncluidos);
    }

    /// <summary>Cantidades y listas por categoría, con un tope de alias por lista.</summary>
    public static string Indice(IReadOnlyList<CasoParaElChat> casos)
    {
        ArgumentNullException.ThrowIfNull(casos);
        var calculados = casos.Where(c => c.Resultado is not null).ToList();
        var texto = new StringBuilder();
        texto.Append(CultureInfo.InvariantCulture, $"ÍNDICE DE LA BASE (contado por el programa): {casos.Count} casos guardados.");
        Lista(texto, "Cumplen los requisitos de la PBU verificados por el programa (R002)", calculados.Where(c => c.Resultado!.Pbu.TieneDerecho));
        Lista(texto, "No cumplen la edad (R002)", calculados.Where(c => !c.Resultado!.Pbu.CumpleEdad));
        Lista(texto, "No cumplen los servicios (R002)", calculados.Where(c => !c.Resultado!.Pbu.CumpleServicios));
        Lista(texto, "Con superposiciones (R001)", calculados.Where(c => c.Resultado!.Pbu.ComputoDeServicios.Superposiciones.Count > 0));
        Lista(texto, "Con períodos no computados (R001)", calculados.Where(c => c.Resultado!.Pbu.ComputoDeServicios.NoComputados.Count > 0));
        Lista(texto, "Con aviso de régimen diferencial (R008)", calculados.Where(c => c.Resultado!.AvisoRegimenDiferencial.Avisa));
        var fallidos = casos.Where(c => c.Resultado is null).ToList();
        texto.Append(CultureInfo.InvariantCulture, $"\n- No se pudieron calcular: {fallidos.Count}");
        if (fallidos.Count > 0)
        {
            texto.Append(": ").Append(string.Join("; ", fallidos.Take(MaximoDeAliasPorLista).Select(c => $"{c.Alias} ({c.ErrorDeCalculo})")));
            if (fallidos.Count > MaximoDeAliasPorLista)
            {
                texto.Append(CultureInfo.InvariantCulture, $" y {fallidos.Count - MaximoDeAliasPorLista} más");
            }
        }

        return texto.ToString();
    }

    private static void Lista(StringBuilder texto, string titulo, IEnumerable<CasoParaElChat> casos)
    {
        var lista = casos.ToList();
        texto.Append(CultureInfo.InvariantCulture, $"\n- {titulo}: {lista.Count}");
        if (lista.Count == 0)
        {
            return;
        }

        texto.Append(": ").Append(string.Join(", ", lista.Take(MaximoDeAliasPorLista).Select(c => c.Alias)));
        if (lista.Count > MaximoDeAliasPorLista)
        {
            texto.Append(CultureInfo.InvariantCulture, $" y {lista.Count - MaximoDeAliasPorLista} más");
        }
    }

    private static string SeccionDeResumenes(List<string> lineas, int cantidad, int paraResumir, int total) =>
        string.Join('\n', [EncabezadoDeResumenes, .. lineas.Take(cantidad), NotaDeResumenes(cantidad, paraResumir, total)]);

    private static string NotaDeResumenes(int incluidos, int paraResumir, int total) =>
        incluidos == paraResumir
            ? $"Resumen de todos los casos de la base que no figuran en detalle ({incluidos})."
            : $"Resumen de {incluidos} de {paraResumir} casos sin detalle (la base tiene {total}); los demás solo figuran en el índice.";

    /// <summary>Acumula secciones sin pasarse del presupuesto.</summary>
    private sealed class Armado(int disponibles)
    {
        private readonly StringBuilder _texto = new();
        private readonly List<long> _casosIncluidos = [];

        public Dictionary<string, string> Alias { get; } = new(StringComparer.Ordinal);

        public List<string> Incluido { get; } = [];

        public List<string> NoEntro { get; } = [];

        public IReadOnlyList<long> CasosIncluidos => _casosIncluidos;

        public string Texto => _texto.ToString();

        public bool Entra(int largo) => _texto.Length + (_texto.Length == 0 ? 0 : Separador.Length) + largo <= disponibles;

        public bool Agregar(string seccion)
        {
            if (!Entra(seccion.Length))
            {
                return false;
            }

            if (_texto.Length > 0)
            {
                _texto.Append(Separador);
            }

            _texto.Append(seccion);
            return true;
        }

        public void Incluir(CasoParaElChat caso, string? descripcion)
        {
            Alias[caso.Alias] = caso.Caso?.Referencia.Trim() ?? string.Empty;
            if (caso.Id is { } id && !_casosIncluidos.Contains(id))
            {
                _casosIncluidos.Add(id);
            }

            if (descripcion is not null)
            {
                Incluido.Add(descripcion);
            }
        }
    }
}
