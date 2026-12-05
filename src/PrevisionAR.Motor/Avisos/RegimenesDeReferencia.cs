namespace PrevisionAR.Motor.Avisos;

/// <summary>Un régimen de la lista de referencia de R008. Solo informativo: no se usa para calcular.</summary>
/// <param name="Actividad">Actividad o personal comprendido.</param>
/// <param name="Norma">Norma y artículo, leída en fuente oficial (ver la ficha R008).</param>
/// <param name="EdadYAnios">Edad y años de referencia según la norma.</param>
public sealed record RegimenDeReferencia(string Actividad, string Norma, string EdadYAnios);

/// <summary>
/// Lista de referencia de la ficha R008, sección B. No es completa. Copiada tal cual de la ficha (sin negritas); un test compara las dos.
/// </summary>
public static class RegimenesDeReferencia
{
    public static IReadOnlyList<RegimenDeReferencia> Todos { get; } =
    [
        new("Tareas penosas, riesgosas o insalubres: contacto con pacientes en infecto-contagiosas y hospitales psiquiátricos; cámaras frías; ferroviarios de conducción; choferes de colectivos de líneas regulares; minería a cielo abierto; ambientes declarados insalubres",
            "Decreto 4257/68, art. 1",
            "55 años varones, 52 mujeres; 30 años de servicios"),
        new("Laminación, acería y fundición; minas subterráneas",
            "Decreto 4257/68, art. 2 (inc. a sustituido por el Decreto 2338/69)",
            "50 años; 25 años de servicios"),
        new("Aeronavegantes",
            "Decreto 4257/68, art. 3",
            "50 años; 30 años de servicios, con bonificación por horas de vuelo (hasta el 50 % del total)"),
        new("Antártida e Islas del Atlántico Sur",
            "Decreto 4257/68, art. 4",
            "55 años; 30 años de servicios; el tiempo se computa doble"),
        new("Industria de la construcción",
            "Ley 26.494, arts. 1 y 3",
            "55 años sin distinción de sexo; 300 meses con aportes, con al menos el 80 % de los últimos 180 meses en la construcción. Varones: 60 años el primer año de vigencia, 57 el segundo y 56 el tercero"),
        new("Trabajo agrario",
            "Ley 26.727, arts. 78 y 79",
            "57 años sin distinción de sexo; 25 años de servicios con aportes. Si alternó con otras tareas, se prorratea"),
        new("Docentes (inicial, primario, medio, técnico y superior no universitario)",
            "Ley 24.016, art. 3",
            "60 años varones, 57 mujeres; 25 años de servicios, 10 frente a alumnos (sin esos 10, 30 años). Escuelas muy desfavorables o de educación especial: 4 años por cada 3"),
        new("Investigadores científicos y tecnológicos",
            "Ley 22.929, arts. 3 y 4",
            "Igual edad que el régimen general (65 y 60) y 30 años; 15 continuos o 20 discontinuos en la actividad. No baja la edad: cambia el haber"),
        new("Magistrados y funcionarios del Poder Judicial y del Ministerio Público de la Nación",
            "Ley 24.018, arts. 8 y 9 (texto de la Ley 27.546)",
            "Igual edad que el régimen general (65 y 60) y 30 años con aportes, más requisitos propios. No baja la edad: cambia el haber (82 %)"),
        new("Profesionales y auxiliares expuestos a rayos X y radiaciones",
            "Ley 16.611, art. 1",
            "20 años de servicios efectivos, sin edad mínima en el texto"),
    ];
}
