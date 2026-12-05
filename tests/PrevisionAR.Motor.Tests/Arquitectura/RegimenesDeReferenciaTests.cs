using PrevisionAR.Motor.Avisos;

namespace PrevisionAR.Motor.Tests.Arquitectura;

/// <summary>
/// La lista de referencia que ve el abogado (R008, criterio 7) debe ser la misma de la ficha, sección B:
/// actividad, norma y edad y años, en el mismo orden.
/// </summary>
public class RegimenesDeReferenciaTests
{
    [Fact]
    public void Todos_ComparadoConLaFicha_CoincideFilaPorFila()
    {
        var archivo = Assert.Single(Directory.GetFiles(Repositorio.Ruta("docs", "normativa"), "R008-*.md"));
        var filasDeLaFicha = LeerTablaDeRegimenes(File.ReadAllLines(archivo));

        Assert.Equal(filasDeLaFicha.Count, RegimenesDeReferencia.Todos.Count);
        for (var i = 0; i < filasDeLaFicha.Count; i++)
        {
            var esperado = filasDeLaFicha[i];
            var regimen = RegimenesDeReferencia.Todos[i];
            Assert.Equal(esperado.Actividad, regimen.Actividad);
            Assert.Equal(esperado.Norma, regimen.Norma);
            Assert.Equal(esperado.EdadYAnios, regimen.EdadYAnios);
        }
    }

    // Tabla con encabezado "| Régimen | Tipo | Norma | Edad y años (referencia) | Fuente |". Se quitan las negritas.
    private static List<RegimenDeReferencia> LeerTablaDeRegimenes(string[] lineas)
    {
        var inicio = Array.FindIndex(lineas, l => l.StartsWith("| Régimen | Tipo | Norma", StringComparison.Ordinal));
        Assert.True(inicio >= 0, "La ficha R008 no tiene la tabla de regímenes.");

        return lineas.Skip(inicio + 2)
            .TakeWhile(l => l.StartsWith('|'))
            .Select(l => l.Trim('|').Split('|').Select(c => c.Trim().Replace("**", "", StringComparison.Ordinal)).ToArray())
            .Select(c => new RegimenDeReferencia(c[0], c[2], c[3]))
            .ToList();
    }
}
