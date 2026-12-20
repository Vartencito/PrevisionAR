using PrevisionAR.Motor.Haber;

namespace PrevisionAR.Motor.Tests.Haber;

/// <summary>Intereses del retroactivo (ficha R016). Serie ficticia de 2030; el caso 5 usa dos valores oficiales y un capital ficticio.</summary>
public class InteresesDelRetroactivoTests
{
    private static readonly SerieDeTasaAcumulada Ficticia = new("Tasa ficticia", new Dictionary<DateOnly, decimal>
    {
        [new DateOnly(2030, 1, 31)] = 100m,
        [new DateOnly(2030, 2, 28)] = 110m,
        [new DateOnly(2030, 3, 31)] = 120m,
    });

    private static readonly DateOnly Cierre = new(2030, 3, 31);

    private static ResultadoDeIntereses Calcular(DateOnly cierre, params NetoDelMes[] meses) =>
        InteresesDelRetroactivo.Calcular(new DatosDeIntereses(meses, cierre, Ficticia));

    [Fact]
    public void Calcular_UnMes_InteresesConElCocienteDeLaSerie()
    {
        // Caso 1 (Criterios 1 y 7)
        var r = Calcular(Cierre, new NetoDelMes(2030, 1, 100_000m));

        var mes = Assert.Single(r.Meses);
        Assert.Equal(new DateOnly(2030, 1, 31), mes.DiaInicial);
        Assert.Equal(100m, mes.ValorInicial);
        Assert.Equal(120m, mes.ValorFinal);
        Assert.Equal(10m, mes.Porcentaje);
        Assert.Equal(10_000m, mes.Intereses);
        Assert.Equal(110_000m, r.Total);
        Assert.Equal("R016", r.Regla);
        Assert.Equal("Tasa ficticia", r.Tasa);
        Assert.Contains(r.AValidar, a => a.Contains("REA-5", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_MismoMesConOtroConcepto_SeAdmite()
    {
        // Caso 8 (Criterio 8)
        var r = Calcular(Cierre, new NetoDelMes(2030, 1, 100_000m), new NetoDelMes(2030, 1, 50_000m, ConceptoDelRetroactivo.Aguinaldo));

        Assert.Equal([10_000m, 5_000m], r.Meses.Select(m => m.Intereses!.Value));
        Assert.Equal(ConceptoDelRetroactivo.Aguinaldo, r.Meses[1].Concepto);
        Assert.Throws<DatosDeInteresesInvalidosException>(() => Calcular(Cierre, new NetoDelMes(2030, 1, 1m), new NetoDelMes(2030, 1, 2m)));
    }

    [Fact]
    public void Calcular_VariosMeses_TruncaLaTasaYSumaElTotal()
    {
        // Caso 2 (Criterios 2 y 5)
        var r = Calcular(Cierre, new NetoDelMes(2030, 1, 100_000m), new NetoDelMes(2030, 2, 50_000m));

        Assert.Equal(4.7619m, r.Meses[1].Porcentaje);
        Assert.Equal(2_380.95m, r.Meses[1].Intereses);
        Assert.Equal(150_000m, r.Capital);
        Assert.Equal(12_380.95m, r.Intereses);
        Assert.Equal(162_380.95m, r.Total);
    }

    [Fact]
    public void Calcular_MesNoVencidoONegativo_NoGanaIntereses()
    {
        // Caso 3 (Criterio 3)
        var r = Calcular(Cierre, new NetoDelMes(2030, 1, -10_000m), new NetoDelMes(2030, 3, 100_000m));

        Assert.Equal(0m, r.Meses[0].Intereses);
        Assert.Contains("REA-18", r.Meses[0].Motivo, StringComparison.Ordinal);
        Assert.Equal(0m, r.Meses[1].Intereses);
        Assert.Equal("Todavía no se debía a la fecha de cierre.", r.Meses[1].Motivo);
        Assert.Equal(r.Capital, r.Total);
        Assert.Equal(90_000m, r.Total);
        Assert.Contains(r.AValidar, a => a.Contains("REA-18", StringComparison.Ordinal));
    }

    [Fact]
    public void Calcular_FaltaElDiaDeCierreEnLaSerie_NoCalculaElTotal()
    {
        // Caso 4 (Criterio 4)
        var r = Calcular(new DateOnly(2030, 3, 15), new NetoDelMes(2030, 1, 100_000m));

        Assert.Null(r.Meses[0].Intereses);
        Assert.Equal("La serie \"Tasa ficticia\" no tiene el valor del 15/03/2030.", r.Meses[0].Motivo);
        Assert.Null(r.Intereses);
        Assert.Null(r.Total);
    }

    [Fact]
    public void Calcular_FaltaElDiaInicialEnLaSerie_NoCalculaElTotal()
    {
        // Caso 4 (Criterio 4), el otro borde
        var r = Calcular(Cierre, new NetoDelMes(2029, 12, 100_000m));

        Assert.Equal("La serie \"Tasa ficticia\" no tiene el valor del 31/12/2029.", r.Meses[0].Motivo);
        Assert.Null(r.Total);
    }

    [Fact]
    public void Calcular_FebreroBisiesto_ElDiaInicialEsEl29()
    {
        // Caso 7
        var serie = new SerieDeTasaAcumulada("Bisiesta", new Dictionary<DateOnly, decimal>
        {
            [new DateOnly(2028, 2, 29)] = 50m,
            [new DateOnly(2028, 3, 31)] = 65m,
        });

        var mes = InteresesDelRetroactivo.Calcular(new DatosDeIntereses([new NetoDelMes(2028, 2, 100_000m)], new DateOnly(2028, 3, 31), serie)).Meses[0];

        Assert.Equal(new DateOnly(2028, 2, 29), mes.DiaInicial);
        Assert.Equal(10m, mes.Porcentaje);
        Assert.Equal(10_000m, mes.Intereses);
    }

    [Fact]
    public void Calcular_ConDosValoresOficiales_DaElPorcentajeDeLaSerie()
    {
        // Caso 5: valores oficiales de la serie del Com. 14290 (docs/conocimiento/series-para-reajuste/tasa-pasiva-bcra.csv).
        var oficial = new SerieDeTasaAcumulada("Tasa pasiva BCRA (Com. 14290)", new Dictionary<DateOnly, decimal>
        {
            [new DateOnly(2026, 1, 31)] = 24_057.1468m,
            [new DateOnly(2026, 10, 31)] = 27_671.4021m,
        });

        var r = InteresesDelRetroactivo.Calcular(new DatosDeIntereses([new NetoDelMes(2026, 1, 100_000.05m)], new DateOnly(2026, 10, 31), oficial));

        Assert.Equal(14.9614m, r.Meses[0].Porcentaje);
        Assert.Equal(14_961.41m, r.Intereses);  // 100.000,05 × 14,9614 % = 14.961,4074…, redondeado
        Assert.Equal(114_961.46m, r.Total);
    }

    public static TheoryData<DatosDeIntereses, string> DatosImposibles() => new()
    {
        {
            new([new NetoDelMes(2030, 1, 1m)], Cierre, new SerieDeTasaAcumulada("Rota", new Dictionary<DateOnly, decimal> { [Cierre] = -100m })),
            "menor o igual a −100"
        },
        { new([new NetoDelMes(2030, 2, 1m), new NetoDelMes(2030, 1, 1m)], Cierre, Ficticia), "en orden y sin repetirse (01/2030)" },
        { new([new NetoDelMes(2030, 1, 1m), new NetoDelMes(2030, 1, 1m)], Cierre, Ficticia), "en orden y sin repetirse" },
        { new([new NetoDelMes(2030, 13, 1m)], Cierre, Ficticia), "Mes inválido" },
        { new([], Cierre, Ficticia), "No hay meses" },
        { new([new NetoDelMes(2030, 1, 1m)], new DateOnly(1, 1, 1), Ficticia), "La fecha de cierre tiene que estar" },
    };

    [Theory]
    [MemberData(nameof(DatosImposibles))]
    public void Calcular_DatosImposibles_LosRechaza(DatosDeIntereses datos, string mensaje)
    {
        // Caso 6 (Criterio 6)
        var error = Assert.Throws<DatosDeInteresesInvalidosException>(() => InteresesDelRetroactivo.Calcular(datos));

        Assert.Contains(mensaje, error.Message, StringComparison.Ordinal);
    }
}
