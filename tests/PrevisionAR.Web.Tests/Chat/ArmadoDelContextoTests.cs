using PrevisionAR.Asistente.Chat;
using PrevisionAR.Motor.Evaluacion;
using PrevisionAR.Web.Chat;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>ADR 0017, PR 3: el contexto que arma la Web, sin IA, con casos ficticios calculados con el motor.</summary>
public class ArmadoDelContextoTests
{
    private static PedidoDeContexto Pedido(IReadOnlyList<CasoParaElChat> base_, string pregunta = "¿Qué casos cumplen?", CasoParaElChat? actual = null, IReadOnlyList<long>? marcados = null, int disponibles = 7000) =>
        new(actual, base_, marcados ?? [], pregunta, disponibles);

    private static IReadOnlyList<CasoParaElChat> Cincuenta() =>
        CasosDePrueba.Calculados([.. Enumerable.Range(1, 50).Select(i => CasosDePrueba.Activo(i, i % 2 == 0 ? CasosDePrueba.ConSuperposicion($"Carpeta {i:000}") : CasosDePrueba.SinServicios($"Carpeta {i:000}"), minutos: i))]);

    [Fact]
    public void Armar_CincuentaCasosYSieteMilCaracteres_NoPasaDelPresupuestoEIncluyeActualIndiceYRecientes()
    {
        var base_ = Cincuenta();
        var actual = CasosParaElChat.DeLaPantalla(null, CasosDePrueba.ConSuperposicion("En pantalla"), EvaluacionDeDerecho.Evaluar(CasosDePrueba.ConSuperposicion().ADatosDelCaso()));

        var armado = ArmadoDelContexto.Armar(Pedido(base_, actual: actual));

        var hechos = armado.ParaElAsistente.Hechos;
        Assert.True(hechos.Length <= 7000, $"{hechos.Length} caracteres");
        Assert.StartsWith("[Actual] Caso \"En pantalla\"", hechos, StringComparison.Ordinal);
        Assert.Contains("ÍNDICE DE LA BASE (contado por el programa): 50 casos guardados.", hechos, StringComparison.Ordinal);
        Assert.Contains("Detalle de Actual", armado.Incluido);
        Assert.Contains("Índice de 50 casos", armado.Incluido);
        // Los resúmenes empiezan por el más reciente (C50) y los que no entraron se informan.
        Assert.Contains("[C50] \"Carpeta 050\"", hechos, StringComparison.Ordinal);
        Assert.DoesNotContain("[C1] \"Carpeta 001\"", hechos, StringComparison.Ordinal);
        var resumen = Assert.Single(armado.Incluido, i => i.StartsWith("Resumen de ", StringComparison.Ordinal));
        Assert.EndsWith(" de 50 casos", resumen, StringComparison.Ordinal);
        Assert.Contains(armado.NoEntro, n => n.Contains("quedaron fuera de los resúmenes", StringComparison.Ordinal));
        Assert.Equal(PrivacidadDelContexto.Local, armado.ParaElAsistente.Privacidad);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(1500)]
    [InlineData(3000)]
    [InlineData(20000)]
    public void Armar_CualquierPresupuesto_NuncaLoPasa(int disponibles)
    {
        var armado = ArmadoDelContexto.Armar(Pedido(Cincuenta(), "¿Qué pasa con Carpeta 007?", marcados: [3, 4, 5, 6], disponibles: disponibles));

        Assert.True(armado.ParaElAsistente.Hechos.Length <= disponibles, $"{armado.ParaElAsistente.Hechos.Length} de {disponibles}");
    }

    [Fact]
    public void Armar_MismosDatos_MismoTexto()
    {
        var primero = ArmadoDelContexto.Armar(Pedido(Cincuenta(), "¿C7?", marcados: [2]));
        var segundo = ArmadoDelContexto.Armar(Pedido(Cincuenta(), "¿C7?", marcados: [2]));

        Assert.Equal(primero.ParaElAsistente.Hechos, segundo.ParaElAsistente.Hechos);
    }

    [Fact]
    public void Armar_PreguntaConReferenciaSinAcentos_EseCasoEnDetalle()
    {
        var base_ = CasosDePrueba.Calculados(CasosDePrueba.Activo(1, CasosDePrueba.SinServicios("Pérez")), CasosDePrueba.Activo(2, CasosDePrueba.SinServicios("Otro caso")));

        var armado = ArmadoDelContexto.Armar(Pedido(base_, "¿qué pasa con Perez?"));

        Assert.Contains("Detalle de C1", armado.Incluido);
        Assert.DoesNotContain("Detalle de C2", armado.Incluido);
        Assert.Contains("[C1] Caso \"Pérez\" — fecha de cálculo 01/01/2026", armado.ParaElAsistente.Hechos, StringComparison.Ordinal);
    }

    [Fact]
    public void Armar_PreguntaConAlias_EseCasoEnDetalle()
    {
        var armado = ArmadoDelContexto.Armar(Pedido(Cincuenta(), "Explicame el c7, por favor"));

        Assert.Contains("Detalle de C7", armado.Incluido);
    }

    [Fact]
    public void Armar_MasDeTresMarcadosYNombrados_SoloTresDeCadaUno()
    {
        var armado = ArmadoDelContexto.Armar(Pedido(Cincuenta(), "¿C10, C11, C12 y C13?", marcados: [1, 2, 3, 4], disponibles: 50000));

        Assert.Equal(["Detalle de C1", "Detalle de C2", "Detalle de C3", "Detalle de C10", "Detalle de C11", "Detalle de C12"],
            armado.Incluido.Where(i => i.StartsWith("Detalle", StringComparison.Ordinal)));
    }

    [Fact]
    public void Armar_CasoActualGuardado_NoSeRepiteEnLosResumenes()
    {
        var base_ = CasosDePrueba.Calculados(CasosDePrueba.Activo(1, CasosDePrueba.SinServicios("Guardado viejo")), CasosDePrueba.Activo(2, CasosDePrueba.SinServicios("Otro caso")));
        var enPantalla = CasosDePrueba.SinServicios("Editado en pantalla");
        var actual = CasosParaElChat.DeLaPantalla(1, enPantalla, EvaluacionDeDerecho.Evaluar(enPantalla.ADatosDelCaso()));

        var armado = ArmadoDelContexto.Armar(Pedido(base_, actual: actual));

        var hechos = armado.ParaElAsistente.Hechos;
        Assert.Contains("[C1] Caso \"Editado en pantalla\"", hechos, StringComparison.Ordinal);
        Assert.DoesNotContain("Guardado viejo", hechos, StringComparison.Ordinal);
        Assert.Contains("2 casos guardados", hechos, StringComparison.Ordinal);
        Assert.Single(armado.CasosIncluidos, id => id == 1);
    }

    [Fact]
    public void Indice_CasosConYSinSuperposiciones_ConteosYListasDelMotor()
    {
        var base_ = CasosDePrueba.Calculados(
            CasosDePrueba.Activo(1, CasosDePrueba.ConSuperposicion()),
            CasosDePrueba.Activo(2, CasosDePrueba.SinServicios()),
            CasosDePrueba.Activo(3, CasosDePrueba.ConSuperposicion("Otra")));

        var indice = ArmadoDelContexto.Indice(base_);

        Assert.Equal(
            string.Join('\n',
                "ÍNDICE DE LA BASE (contado por el programa): 3 casos guardados.",
                "- Cumplen los requisitos de la PBU verificados por el programa (R002): 2: C1, C3",
                "- No cumplen la edad (R002): 0",
                "- No cumplen los servicios (R002): 1: C2",
                "- Con superposiciones (R001): 2: C1, C3",
                "- Con períodos no computados (R001): 2: C1, C3",
                "- Con aviso de régimen diferencial (R008): 1: C2",
                "- No se pudieron calcular: 0"),
            indice);
    }

    [Fact]
    public void Indice_MasDeQuinceEnUnaLista_TopeConYNMas()
    {
        var indice = ArmadoDelContexto.Indice(Cincuenta());

        Assert.Contains("- No cumplen los servicios (R002): 25: C1, C3, C5, C7, C9, C11, C13, C15, C17, C19, C21, C23, C25, C27, C29 y 10 más", indice, StringComparison.Ordinal);
    }

    [Fact]
    public void Armar_CasoQueNoSePuedeCalcular_FiguraConSuMotivoYElRestoSigue()
    {
        var base_ = CasosDePrueba.Calculados(CasosDePrueba.Activo(1, CasosDePrueba.Incalculable()), CasosDePrueba.Activo(2, CasosDePrueba.SinServicios()));

        var armado = ArmadoDelContexto.Armar(Pedido(base_));

        var hechos = armado.ParaElAsistente.Hechos;
        Assert.Contains("- No se pudieron calcular: 1: C1 (La fecha de nacimiento es posterior a la fecha de cálculo.)", hechos, StringComparison.Ordinal);
        Assert.Contains("- No cumplen los servicios (R002): 1: C2", hechos, StringComparison.Ordinal);
        Assert.Contains("[C1] \"Mal cargado\" — no se pudo calcular", hechos, StringComparison.Ordinal);
    }

    [Fact]
    public void Armar_ParaEnvioExterno_TodaviaNoDisponible() =>
        Assert.Throws<NotSupportedException>(() => ArmadoDelContexto.Armar(Pedido([]) with { ParaEnvioExterno = true }));

    [Fact]
    public void Armar_AliasParaLaPantalla_ReferenciaDeCadaCasoIncluido()
    {
        var base_ = CasosDePrueba.Calculados(CasosDePrueba.Activo(4, CasosDePrueba.SinServicios("carpeta 123")));

        var armado = ArmadoDelContexto.Armar(Pedido(base_));

        Assert.Equal("carpeta 123", armado.Alias["C4"]);
        Assert.Equal([4L], armado.CasosIncluidos);
    }

    /// <summary>Revisión del PR 80: con ciertos presupuestos los resúmenes no entraban pero figuraban como incluidos.</summary>
    [Fact]
    public void Armar_CualquierPresupuesto_LoIncluidoEsLoQueFiguraEnLosHechos()
    {
        var base_ = Cincuenta();
        for (var disponibles = 200; disponibles <= 8000; disponibles += 7)
        {
            var armado = ArmadoDelContexto.Armar(Pedido(base_, disponibles: disponibles));
            var hechos = armado.ParaElAsistente.Hechos;

            Assert.True(hechos.Length <= disponibles, $"Se pasó del presupuesto con {disponibles}.");
            Assert.Equal(hechos.Contains("RESÚMENES", StringComparison.Ordinal), armado.Incluido.Any(i => i.StartsWith("Resumen", StringComparison.Ordinal)));
            foreach (var id in armado.CasosIncluidos)
            {
                Assert.Contains($"[C{id}]", hechos, StringComparison.Ordinal);
            }

            var resumidos = armado.CasosIncluidos.Count;
            if (resumidos < base_.Count)
            {
                Assert.Contains(armado.NoEntro, n => n.StartsWith($"{base_.Count - resumidos} casos quedaron fuera", StringComparison.Ordinal));
            }
        }
    }

    [Fact]
    public void Armar_CuartoMarcadoQueSeNombra_EntraComoNombrado()
    {
        var armado = ArmadoDelContexto.Armar(Pedido(Cincuenta(), "¿Y el C4?", marcados: [1, 2, 3, 4], disponibles: 50000));

        Assert.Contains("Detalle de C4", armado.Incluido);
        Assert.Equal(4, armado.Incluido.Count(i => i.StartsWith("Detalle", StringComparison.Ordinal)));
    }

    [Fact]
    public void Armar_DetalleDelCasoActualNoEntra_LoAvisa()
    {
        var actual = CasosParaElChat.DeLaPantalla(null, CasosDePrueba.ConSuperposicion("En pantalla"), EvaluacionDeDerecho.Evaluar(CasosDePrueba.ConSuperposicion().ADatosDelCaso()));

        var armado = ArmadoDelContexto.Armar(Pedido([], actual: actual, disponibles: 50));

        Assert.Empty(armado.ParaElAsistente.Hechos);
        Assert.Contains(armado.NoEntro, n => n.StartsWith("No entró el detalle de Actual", StringComparison.Ordinal));
    }

    [Fact]
    public void Armar_BaseVaciaSinCasoActual_HechosVacios()
    {
        var armado = ArmadoDelContexto.Armar(Pedido([]));

        Assert.Empty(armado.ParaElAsistente.Hechos);
        Assert.Empty(armado.Incluido);
        Assert.Empty(armado.NoEntro);
    }
}
