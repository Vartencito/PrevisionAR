namespace PrevisionAR.Motor;

/// <summary>Resumen de una ficha normativa para mostrar en informes: título, normas y puntos sin validar.</summary>
/// <param name="Codigo">Código de la ficha (ver <see cref="Reglas"/>).</param>
/// <param name="Titulo">Título tal como figura en el encabezado de la ficha en docs/normativa/.</param>
/// <param name="Normas">Normas que respaldan la regla, citadas en forma breve.</param>
/// <param name="PuntosAValidar">Convenciones propuestas que todavía no confirmó un previsionalista.</param>
public sealed record FichaNormativa(
    string Codigo,
    string Titulo,
    IReadOnlyList<string> Normas,
    IReadOnlyList<string> PuntosAValidar);

/// <summary>
/// Catálogo de las fichas que usa el motor. Es la única fuente de las citas que muestra el informe,
/// para que la Web no repita (y desactualice) texto normativo.
/// </summary>
/// <remarks>
/// Si se cambia una ficha en docs/normativa/, se actualiza acá en el mismo cambio.
/// Un test (CatalogoDeFichasTests) verifica que cada código tenga su ficha y que el título coincida.
/// </remarks>
public static class CatalogoDeFichas
{
    public static readonly FichaNormativa ComputoDeServicios = new(
        Reglas.ComputoDeServicios,
        "Cómputo de servicios con aportes (régimen general)",
        [
            "Ley 24.241, art. 19 inc. c) y art. 22: servicios con aportes computables",
            "Decreto 679/95, art. 2: definición de servicios con aportes",
            "Decreto 679/95, reglamentación del art. 19: 30 años = 360 meses",
            "Decreto-Ley 9.316/46, art. 2: en servicios simultáneos no se acumulan los tiempos",
            "Ley 18.037 (t.o. 1976), arts. 14 a 16, en forma supletoria: no se computa más tiempo que el calendario",
            "Ley 24.241, arts. 23, 24 y 30; Decreto 679/95: separación de tramos antes y desde el 01/07/1994",
        ],
        [
            "Cómo se convierten los días sueltos en meses (hoy: 30 días = 1 mes, sumando días de distintos meses; lo confirmó un abogado, falta una segunda fuente)",
            "Si las fechas desde y hasta se cuentan las dos (hoy: sí)",
            "Corte de tramos para la PC y la PAP en julio de 1994",
        ]);

    public static readonly FichaNormativa RequisitosPbu = new(
        Reglas.RequisitosPbu,
        "Requisitos de edad y servicios para la PBU (régimen general)",
        [
            "Ley 24.241, art. 19 inc. a) y b): 65 años los hombres, 60 años las mujeres",
            "Ley 24.241, art. 19 inc. c): 30 años de servicios con aportes",
            "Ley 24.241, art. 19: compensación de 2 años de edad excedente por 1 de servicios faltante",
            "Decreto 679/95, reglamentación del art. 19: 360 meses; las fracciones de edad también compensan",
            "Código Civil y Comercial, art. 6: cómputo de plazos de fecha a fecha",
        ],
        [
            "Redondeo de la compensación (hoy: meses de edad excedente ÷ 2, sin redondear hacia arriba)",
            "Si los días sueltos ayudan a llegar a 360 meses (hoy: solo si llegan a 30 y forman un mes; lo confirmó un abogado, falta una segunda fuente)",
            "Cómo se cumple la edad un 29 de febrero (hoy: el 28/02 en años no bisiestos)",
        ]);

    public static readonly FichaNormativa ControlDelDetalle = new(
        Reglas.ControlDelDetalle,
        "Control del detalle del beneficio: PC y PAP",
        [
            "Ley 24.241, art. 24 inc. a) a c) (según Ley 26.417, art. 12): PC al 1,5 % por año, fracción mayor de 6 meses, máximo 35 años, servicios mixtos proporcionales",
            "Ley 24.241, art. 30 inc. b) (según Ley 26.222, art. 2): PAP al 1,5 % por año desde 7/94",
            "Decreto 313/2007: el 1,5 % de la PAP rige para solicitudes desde el 01/07/2007",
            "Decreto 679/95, reglamentación del art. 30: la PAP toma todos los meses con aportes desde 7/94, sin límite de tiempo",
            "Res. SSS 6/2009, art. 14: tope de la PC de 0,208 haberes mínimos por año, desde el 01/03/2009",
        ],
        [
            "6 meses exactos no suman un año (pregunta P-42)",
            "Los importes se truncan a centavos (pregunta P-35)",
            "Los simultáneos pesan con la suma de los dos promedios (pregunta R005-P5)",
            "Los simultáneos cuentan una sola vez como tiempo (Ley 18.037, art. 16, supletoria)",
            "La PAP no tiene tope de años (pregunta P-36)",
            "Promedio de dependencia: el impreso (truncado); promedio de autónomos: sumatoria ÷ meses de autónomo, redondeado (pregunta R009-1)",
        ]);

    public static readonly FichaNormativa AvisoRegimenDiferencial = new(
        Reglas.AvisoRegimenDiferencial,
        "Aviso de posible régimen diferencial o especial",
        [
            "Ley 24.241, art. 157: siguen vigentes los regímenes diferenciales prorrogados por la Ley 24.175",
            "Decreto 4257/68, arts. 1 a 4 y 10: tareas penosas, riesgosas o insalubres; la certificación de servicios indica el artículo",
            "Lista de referencia con su norma (construcción, agrarios, docentes, investigadores, judiciales, radiología): ver ficha R008",
        ],
        [
            $"Se avisa desde los {Avisos.AvisoDeRegimenDiferencial.EdadMinimaParaAvisarAnios} años aunque no se marque la actividad (pregunta R008-3)",
            "Se avisa si no cumple el régimen general por cualquier motivo: falta edad, faltan servicios o ambas (ficha R008, Convenciones)",
        ]);

    public static readonly FichaNormativa PromedioDeRemuneraciones = new(
        Reglas.PromedioDeRemuneraciones,
        "Promedio de las 120 remuneraciones actualizadas (prueba contra ANSES)",
        [
            "Ley 24.241, art. 24 inc. a) (según Ley 26.417, art. 12): promedio de las remuneraciones actualizadas de los 10 años anteriores al cese",
            "Ley 24.241, art. 25: el promedio no incluye el aguinaldo (SAC)",
            "Decreto 679/95, reglamentación del art. 24: los 10 años son 120 meses con remuneraciones",
            "Decreto 679/95, reglamentación del art. 24, ap. 3: con pluriempleo se suman las remuneraciones del mes y el tope se aplica a la suma; sin tope antes del 01/02/1994",
            "Ley 26.417, art. 2 (según Ley 27.609, art. 4): actualización de las remuneraciones con el índice trimestral",
            "Res. SSS 3/2021, art. 4, ap. 4: la remuneración actualizada no supera la base imponible máxima vigente a la cesación",
        ],
        [
            "Se trunca solo el promedio, no cada mes (pregunta R009-1)",
            "El tope se aplica a cada remuneración ya actualizada; falta confirmar si es el vigente al cese o a la solicitud (pregunta R009-2)",
            "El aguinaldo no se carga: se supone que el PRPA lo trae aparte o ya sin él (pregunta R009-3)",
            "Con menos de 120 meses no se calcula (preguntas R005-P4 y P-45)",
        ]);

    public static readonly FichaNormativa MesesSimultaneos = new(
        Reglas.MesesSimultaneos,
        "Rentas de autónomos del PRPA y tope proporcional de los meses simultáneos",
        [
            "Ley 24.241, art. 24 inc. b) y c): promedio de las rentas de las categorías y servicios mixtos proporcionales",
            "Decreto 679/95, reglamentación del art. 24, ap. 4: rentas de las categorías a valores de la solicitud",
            "Decreto 679/95, reglamentación del art. 24, ap. 5 c): en los meses simultáneos el excedente sobre el máximo se descuenta en proporción, salvo antes del 01/02/1994",
            "Decreto 679/95, reglamentación del art. 24, ap. 5 d): no más de 420 meses computables",
        ],
        [
            "El recorte usa la suma de las remuneraciones del mes sin topear (lo que reproduce un PRPA real)",
            "La dependencia y la renta recortadas no se redondean mes a mes",
            "El importe actualizado de cada período del PRPA es la renta de un mes",
        ]);

    public static readonly FichaNormativa ValoresMensuales = new(
        Reglas.ValoresMensuales,
        "Valores mensuales de movilidad (haber mínimo, máximo, PBU y bases imponibles)",
        [
            "Ley 24.241, art. 32 (según Decreto 274/2024): movilidad mensual según el IPC",
            "Ley 24.241, arts. 9, 20 y 125: bases imponibles, PBU y haber mínimo, ajustados por la movilidad",
            "Resolución mensual de ANSES de cada mes: importes tal como los publica (la cita va con cada valor)",
        ],
        []);

    public static readonly FichaNormativa ActualizacionDeRemuneraciones = new(
        Reglas.ActualizacionDeRemuneraciones,
        "Actualización de las remuneraciones con el índice oficial",
        [
            "Ley 26.417, art. 2 (según Ley 27.609, art. 4): actualización trimestral de las remuneraciones",
            "Res. SSS 3/2021, art. 4, ap. 3: coeficiente = índice del mes de adquisición ÷ índice del mes devengado",
            "Disposición trimestral de la Subsecretaría de Seguridad Social: la serie de índices de su anexo (la cita va con cada cálculo)",
        ],
        [
            "Qué mes es el de adquisición (cese o solicitud) lo elige el abogado (pregunta R009-9)",
            "Cómo se cortan los decimales de cada actualizada lo elige el abogado (pregunta R009-10)",
        ]);

    public static readonly FichaNormativa HaberMensual = new(
        Reglas.HaberMensual,
        "Haber mensual al pago: mínimo, zona austral y haber máximo",
        [
            "Ley 24.241, arts. 17, 20, 24, 30 y 125: haber = PBU + PC + PAP, con haber mínimo",
            "Ley 19.485, art. 1 (según Decreto 1472/2008, art. 15): bonificación por zona austral, coeficiente 1,40",
            "Ley 24.463, art. 9, inc. 3: haber máximo",
        ],
        [
            "La zona austral se toma sobre el haber limitado al máximo y el máximo sube × 1,40 (así liquidó ANSES en CD-001)",
            "Orden de mínimo, zona austral y máximo (pregunta R005-P8)",
            "Centavos truncados (pregunta P-35)",
            "El descuento de obra social todavía no se calcula (pregunta REA-10)",
        ]);

    public static readonly FichaNormativa MovilidadDelHaber = new(
        Reglas.MovilidadDelHaber,
        "Movilidad mensual del haber",
        [
            "Ley 24.241, art. 32 (según Decreto 274/2024): movilidad mensual de las prestaciones",
            "Ley 24.241, art. 30 inc. d): la PAP se asimila a la PC en la movilidad",
            "Resolución mensual de ANSES: porcentaje, PBU, haber mínimo y máximo del mes (la cita va con cada mes)",
        ],
        [
            "PC y PAP = las del primer mes × coeficiente acumulado, redondeado a centavos (pregunta REA-12)",
        ]);

    public static readonly FichaNormativa ReajusteConCadenaDeIndices = new(
        Reglas.ReajusteConCadenaDeIndices,
        "Reajuste: remuneraciones actualizadas con una cadena de índices elegida por el abogado",
        [
            "Ley 24.241, art. 24 inc. a): actualización de las remuneraciones para el haber inicial",
            "Qué índice usar en cada tramo es criterio judicial: lo elige el abogado (series RIPTE e ISBIC de sus PDF oficiales)",
            "Decreto 679/95, reglamentación del art. 24, ap. 5 c): recorte proporcional de los meses simultáneos con autónomo (ficha R022)",
        ],
        [
            "El tramo siguiente arranca en el último mes del anterior, y la movilidad vale 100 el mes anterior a su primer aumento (pregunta REA-13)",
            "En los meses simultáneos con autónomo, el recorte se rehace con la reajustada y el tope elegido, y la renta no se reajusta (pregunta REA-59)",
        ]);

    public static readonly FichaNormativa DiferenciasDeHaberes = new(
        Reglas.DiferenciasDeHaberes,
        "Diferencias de haberes: haber reclamado contra haber percibido, mes a mes (capital)",
        [
            "Ley 24.463, art. 9, inc. 3: haber máximo; si se aplica al reclamado es criterio judicial y lo elige el abogado",
            "Decreto 679/95, reglamentación del art. 19 de la Ley 24.241: la PBU se devenga desde la solicitud",
        ],
        [
            "Criterio del 15 % medido sobre el reclamado sin tope (pregunta REA-4)",
            "Proporcional del primer mes con un mes de 30 días (pregunta REA-17)",
            "Obra social como porcentaje parejo de la diferencia (pregunta REA-10) y meses negativos dentro del capital (pregunta REA-18)",
        ]);

    public static readonly FichaNormativa InteresesDelRetroactivo = new(
        Reglas.InteresesDelRetroactivo,
        "Intereses del retroactivo con la tasa que elija el abogado",
        [
            "Ley 27.260, art. 6: intereses con la tasa pasiva promedio que publica el BCRA; qué tasa usar lo fija la sentencia y lo elige el abogado",
            "BCRA, Comunicado 14290: serie acumulada diaria y forma de calcular el interés entre dos fechas",
        ],
        [
            "Cada mes gana intereses desde el mes siguiente al devengado (pregunta REA-5)",
            "Tasa truncada a 4 decimales en % e intereses redondeados a centavos, como el informe de referencia, y sin intereses sobre meses negativos (pregunta REA-18)",
        ]);

    public static readonly FichaNormativa AguinaldoDelRetroactivo = new(
        Reglas.AguinaldoDelRetroactivo,
        "Aguinaldo (prestación anual complementaria) del haber percibido, del reclamado y de la diferencia",
        [
            "Ley 24.241, art. 31: prestación anual complementaria, dos cuotas del 50 % en junio y diciembre, proporcional en el semestre del alta",
            "Ley 19.032, art. 8, inc. a: el aporte al INSSJP alcanza al haber complementario",
        ],
        [
            "Base: haber de junio o diciembre, o el mayor del semestre (pregunta REA-19)",
            "Semestre del alta con meses de 30 días o días corridos (pregunta REA-20)",
            "Aguinaldo de la diferencia = reclamado − percibido, con la obra social pareja de R015 (preguntas REA-21 y REA-22)",
        ]);

    public static readonly FichaNormativa PrescripcionDelRetroactivo = new(
        Reglas.PrescripcionDelRetroactivo,
        "Prescripción de las diferencias: dos años antes del reclamo",
        [
            "Ley 18.037, art. 82 (vigente por el art. 168 de la Ley 24.241): los haberes posteriores a la solicitud prescriben a los dos años",
            "Ley 19.549, art. 1 bis, inc. i (Ley 27.742): el reclamo administrativo interrumpe la prescripción",
        ],
        [
            "Dos años hacia atrás desde el reclamo administrativo, y el mes del límite completo o proporcional (pregunta REA-25)",
        ]);

    public static readonly FichaNormativa PagosACuenta = new(
        Reglas.PagosACuenta,
        "Pagos a cuenta del retroactivo",
        [
            "Ley 27.260, art. 5: en los acuerdos de Reparación Histórica se descuenta lo ya cobrado; no hay norma general y el abogado elige cómo se resta",
        ],
        [
            "Restar desde el mes del pago con intereses negativos, o al cierre sin intereses (pregunta REA-23)",
        ]);

    /// <summary>Todas las fichas del catálogo, en orden de código.</summary>
    public static IReadOnlyList<FichaNormativa> Todas { get; } =
        [ComputoDeServicios, RequisitosPbu, ControlDelDetalle, AvisoRegimenDiferencial, PromedioDeRemuneraciones, ValoresMensuales, ActualizacionDeRemuneraciones, HaberMensual, MovilidadDelHaber, ReajusteConCadenaDeIndices, DiferenciasDeHaberes, InteresesDelRetroactivo, AguinaldoDelRetroactivo, PrescripcionDelRetroactivo, PagosACuenta, MesesSimultaneos];

    /// <summary>Busca una ficha por código.</summary>
    /// <exception cref="KeyNotFoundException">Si el código no está en el catálogo.</exception>
    public static FichaNormativa Obtener(string codigo) =>
        Todas.FirstOrDefault(f => f.Codigo == codigo)
        ?? throw new KeyNotFoundException($"La ficha {codigo} no está en el catálogo.");
}
