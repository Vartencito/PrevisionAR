using PrevisionAR.Motor.Modelo;
using PrevisionAR.Web.Casos;
using PrevisionAR.Web.Chat;
using PrevisionAR.Web.Guardado;

namespace PrevisionAR.Web.Tests.Chat;

/// <summary>Casos ficticios para los tests del chat. Ningún dato es real.</summary>
internal static class CasosDePrueba
{
    public static readonly DateTimeOffset Base = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Mujer de 62 años y 6 meses con 439 meses de servicios y una superposición: cumple.</summary>
    public static CasoEnEdicion ConSuperposicion(string referencia = "Gomez ficticia")
    {
        var caso = new CasoEnEdicion
        {
            Referencia = referencia,
            FechaDeNacimiento = new(1964, 5, 10),
            Sexo = Sexo.Mujer,
            FechaDeCalculo = new(2026, 12, 1),
        };
        caso.Filas.Add(new FilaPeriodo { Empleador = "Comercio Ficticio SA", Desde = new(1988, 3, 1), Hasta = new(1994, 6, 30) });
        caso.Filas.Add(new FilaPeriodo { Empleador = "Fábrica Inventada SRL", Desde = new(1994, 7, 1), Hasta = new(2005, 12, 31) });
        caso.Filas.Add(new FilaPeriodo { Empleador = "Actividad autónoma (ficticia)", Desde = new(2004, 1, 1), Hasta = new(2010, 12, 31), Tipo = TipoDeServicio.Autonomo });
        caso.Filas.Add(new FilaPeriodo { Empleador = "Empleo sin aportes (ficticio)", Desde = new(2011, 1, 1), Hasta = new(2012, 12, 31), Origen = OrigenDelServicio.SinAportes });
        caso.Filas.Add(new FilaPeriodo { Empleador = "Estudio Ficticio", Desde = new(2013, 3, 1) });
        return caso;
    }

    /// <summary>Hombre de 66 años con 10 años de servicios, sin superposiciones: no cumple los servicios.</summary>
    public static CasoEnEdicion SinServicios(string referencia = "Lopez ficticio")
    {
        var caso = new CasoEnEdicion
        {
            Referencia = referencia,
            FechaDeNacimiento = new(1960, 1, 1),
            Sexo = Sexo.Hombre,
            FechaDeCalculo = new(2026, 1, 1),
        };
        caso.Filas.Add(new FilaPeriodo { Empleador = "Empresa B (ficticia)", Desde = new(2000, 1, 1), Hasta = new(2009, 12, 31) });
        return caso;
    }

    /// <summary>Fecha de nacimiento posterior a la de cálculo: el motor no puede calcularlo.</summary>
    public static CasoEnEdicion Incalculable(string referencia = "Mal cargado")
    {
        var caso = SinServicios(referencia);
        caso.FechaDeNacimiento = new(2030, 1, 1);
        return caso;
    }

    public static CasoActivo Activo(long id, CasoEnEdicion caso, int minutos = 0) =>
        new(id, Base.AddMinutes(minutos), AperturaDeCaso.Exitosa(caso));

    public static IReadOnlyList<CasoParaElChat> Calculados(params CasoActivo[] activos) => CasosParaElChat.Calcular(activos);
}
