using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace PrevisionAR.Web.Planillas;

/// <summary>
/// Escribe una <see cref="Planilla"/> como archivo de Excel (<c>.xlsx</c>) sin paquetes (ADR 0022, decisión 2, opción B).
/// Un <c>.xlsx</c> es un zip con unos pocos XML; acá se escribe lo mínimo que exige el formato. Todo en memoria: no toca
/// disco. Los textos van dentro de cada celda (sin tabla de textos compartidos) y nunca se escriben fórmulas.
/// El resultado es siempre el mismo para la misma planilla (fecha fija en el zip), para poder compararlo en los tests.
/// </summary>
public static class EscritorDeXlsx
{
    /// <summary>Tipo de archivo para la descarga.</summary>
    public const string TipoDeContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Límite de Excel para el texto de una celda; lo que sobra se corta con <see cref="MarcaDeTextoCortado"/>.</summary>
    public const int MaximoDeCaracteresPorCelda = 32_767;

    public const string MarcaDeTextoCortado = "… (texto cortado: superaba el límite de Excel)";

    private const int MaximoDeCaracteresDelNombreDeHoja = 31;

    // Estilos de celda definidos en styles.xml (por posición): 0 normal, 1 títulos en negrita, 2 fecha dd/mm/aaaa.
    private const string EstiloTitulo = "1";
    private const string EstiloFecha = "2";

    // Importes y coeficientes: separador de miles y al menos 2 decimales; Excel usa los símbolos de la configuración
    // regional (en Argentina, 3.290.635,18). El valor guardado no cambia.
    private const string EstiloNumero = "3";

    // Excel cuenta los días desde el 30/12/1899 (con su error histórico de 1900, que no afecta fechas desde 01/03/1900).
    private static readonly DateOnly OrigenDeFechasDeExcel = new(1899, 12, 30);

    private static readonly DateOnly PrimeraFechaSegura = new(1900, 3, 1);

    // Fecha fija de las entradas del zip: así dos exportaciones iguales dan los mismos bytes (el zip no admite antes de 1980).
    private static readonly DateTimeOffset FechaDeLasEntradas = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private const string EspacioPrincipal = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string EspacioDeRelaciones = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string EspacioDeTipos = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const string EspacioDePaquete = "http://schemas.openxmlformats.org/package/2006/relationships";

    private static readonly XmlWriterSettings OpcionesXml = new() { Encoding = new UTF8Encoding(false), Indent = false };

    /// <summary>Arma el archivo.</summary>
    /// <exception cref="ArgumentException">Si no hay hojas, o un nombre de hoja no es válido para Excel o se repite.</exception>
    public static byte[] Escribir(Planilla planilla)
    {
        ArgumentNullException.ThrowIfNull(planilla);
        ValidarHojas(planilla.Hojas);

        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, leaveOpen: true))
        {
            Entrada(zip, "[Content_Types].xml", x => TiposDeContenido(x, planilla.Hojas.Count));
            Entrada(zip, "_rels/.rels", RelacionesDelPaquete);
            Entrada(zip, "xl/workbook.xml", x => Libro(x, planilla.Hojas));
            Entrada(zip, "xl/_rels/workbook.xml.rels", x => RelacionesDelLibro(x, planilla.Hojas.Count));
            Entrada(zip, "xl/styles.xml", Estilos);
            for (var i = 0; i < planilla.Hojas.Count; i++)
            {
                var hoja = planilla.Hojas[i];
                Entrada(zip, $"xl/worksheets/sheet{i + 1}.xml", x => Hoja(x, hoja));
            }
        }

        return memoria.ToArray();
    }

    /// <summary>Letra de la columna de Excel: 0 → A, 25 → Z, 26 → AA.</summary>
    public static string LetraDeColumna(int indice)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(indice);
        var letras = new StringBuilder();
        for (var n = indice + 1; n > 0; n = (n - 1) / 26)
        {
            letras.Insert(0, (char)('A' + ((n - 1) % 26)));
        }

        return letras.ToString();
    }

    /// <summary>
    /// Deja el texto listo para el XML: quita los caracteres que XML no admite (algunos llegan al pegar texto de un PDF y
    /// uno solo hace que Excel diga que el archivo está dañado) y corta lo que pasa el límite de Excel.
    /// </summary>
    public static string TextoSeguro(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        var limpio = new StringBuilder(texto.Length);
        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (i + 1 < texto.Length && XmlConvert.IsXmlSurrogatePair(texto[i + 1], c))
            {
                limpio.Append(c).Append(texto[i + 1]);
                i++;
            }
            else if (XmlConvert.IsXmlChar(c))
            {
                limpio.Append(c);
            }
        }

        if (limpio.Length <= MaximoDeCaracteresPorCelda)
        {
            return limpio.ToString();
        }

        var corte = MaximoDeCaracteresPorCelda - MarcaDeTextoCortado.Length;
        if (char.IsHighSurrogate(limpio[corte - 1]))
        {
            corte--;
        }

        return string.Concat(limpio.ToString(0, corte), MarcaDeTextoCortado);
    }

    private static void ValidarHojas(IReadOnlyList<HojaDePlanilla> hojas)
    {
        if (hojas.Count == 0)
        {
            throw new ArgumentException("La planilla no tiene hojas.", nameof(hojas));
        }

        var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var hoja in hojas)
        {
            if (string.IsNullOrWhiteSpace(hoja.Nombre) || hoja.Nombre.Length > MaximoDeCaracteresDelNombreDeHoja
                || hoja.Nombre.IndexOfAny(['[', ']', ':', '*', '?', '/', '\\']) >= 0)
            {
                throw new ArgumentException($"El nombre de hoja \"{hoja.Nombre}\" no es válido para Excel.", nameof(hojas));
            }

            if (!nombres.Add(hoja.Nombre))
            {
                throw new ArgumentException($"La hoja \"{hoja.Nombre}\" está repetida.", nameof(hojas));
            }
        }
    }

    private static void Entrada(ZipArchive zip, string nombre, Action<XmlWriter> escribir)
    {
        var entrada = zip.CreateEntry(nombre, CompressionLevel.Optimal);
        entrada.LastWriteTime = FechaDeLasEntradas;
        using var flujo = entrada.Open();
        using var xml = XmlWriter.Create(flujo, OpcionesXml);
        xml.WriteStartDocument(standalone: true);
        escribir(xml);
        xml.WriteEndDocument();
    }

    private static void TiposDeContenido(XmlWriter x, int hojas)
    {
        x.WriteStartElement("Types", EspacioDeTipos);
        ElementoEn(x, EspacioDeTipos, "Default", ("Extension", "rels"), ("ContentType", "application/vnd.openxmlformats-package.relationships+xml"));
        ElementoEn(x, EspacioDeTipos, "Default", ("Extension", "xml"), ("ContentType", "application/xml"));
        ElementoEn(x, EspacioDeTipos, "Override", ("PartName", "/xl/workbook.xml"), ("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"));
        ElementoEn(x, EspacioDeTipos, "Override", ("PartName", "/xl/styles.xml"), ("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"));
        for (var i = 1; i <= hojas; i++)
        {
            ElementoEn(x, EspacioDeTipos, "Override", ("PartName", $"/xl/worksheets/sheet{i}.xml"), ("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"));
        }

        x.WriteEndElement();
    }

    private static void RelacionesDelPaquete(XmlWriter x)
    {
        x.WriteStartElement("Relationships", EspacioDePaquete);
        ElementoEn(x, EspacioDePaquete, "Relationship", ("Id", "rId1"), ("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"), ("Target", "xl/workbook.xml"));
        x.WriteEndElement();
    }

    private static void Libro(XmlWriter x, IReadOnlyList<HojaDePlanilla> hojas)
    {
        x.WriteStartElement("workbook", EspacioPrincipal);
        x.WriteAttributeString("xmlns", "r", null, EspacioDeRelaciones);
        x.WriteStartElement("sheets", EspacioPrincipal);
        for (var i = 0; i < hojas.Count; i++)
        {
            x.WriteStartElement("sheet", EspacioPrincipal);
            x.WriteAttributeString("name", hojas[i].Nombre);
            x.WriteAttributeString("sheetId", Numero(i + 1));
            x.WriteAttributeString("id", EspacioDeRelaciones, $"rId{i + 1}");
            x.WriteEndElement();
        }

        x.WriteEndElement();
        x.WriteEndElement();
    }

    private static void RelacionesDelLibro(XmlWriter x, int hojas)
    {
        x.WriteStartElement("Relationships", EspacioDePaquete);
        for (var i = 1; i <= hojas; i++)
        {
            ElementoEn(x, EspacioDePaquete, "Relationship", ("Id", $"rId{i}"), ("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"), ("Target", $"worksheets/sheet{i}.xml"));
        }

        ElementoEn(x, EspacioDePaquete, "Relationship", ("Id", $"rId{hojas + 1}"), ("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"), ("Target", "styles.xml"));
        x.WriteEndElement();
    }

    // Lo mínimo que Excel exige: una fuente normal y una en negrita, los dos rellenos obligatorios, un borde vacío y el
    // formato de fecha dd/mm/aaaa (id 164, el primero libre para formatos propios).
    private static void Estilos(XmlWriter x)
    {
        x.WriteStartElement("styleSheet", EspacioPrincipal);

        x.WriteStartElement("numFmts", EspacioPrincipal);
        x.WriteAttributeString("count", "2");
        Elemento(x, "numFmt", ("numFmtId", "164"), ("formatCode", "dd/mm/yyyy"));
        Elemento(x, "numFmt", ("numFmtId", "165"), ("formatCode", "#,##0.00##########"));
        x.WriteEndElement();

        x.WriteStartElement("fonts", EspacioPrincipal);
        x.WriteAttributeString("count", "2");
        Fuente(x, negrita: false);
        Fuente(x, negrita: true);
        x.WriteEndElement();

        x.WriteStartElement("fills", EspacioPrincipal);
        x.WriteAttributeString("count", "2");
        foreach (var patron in new[] { "none", "gray125" })
        {
            x.WriteStartElement("fill", EspacioPrincipal);
            Elemento(x, "patternFill", ("patternType", patron));
            x.WriteEndElement();
        }

        x.WriteEndElement();

        x.WriteStartElement("borders", EspacioPrincipal);
        x.WriteAttributeString("count", "1");
        x.WriteStartElement("border", EspacioPrincipal);
        foreach (var lado in new[] { "left", "right", "top", "bottom", "diagonal" })
        {
            Elemento(x, lado);
        }

        x.WriteEndElement();
        x.WriteEndElement();

        x.WriteStartElement("cellStyleXfs", EspacioPrincipal);
        x.WriteAttributeString("count", "1");
        Elemento(x, "xf", ("numFmtId", "0"), ("fontId", "0"), ("fillId", "0"), ("borderId", "0"));
        x.WriteEndElement();

        x.WriteStartElement("cellXfs", EspacioPrincipal);
        x.WriteAttributeString("count", "4");
        Elemento(x, "xf", ("numFmtId", "0"), ("fontId", "0"), ("fillId", "0"), ("borderId", "0"), ("xfId", "0"));
        Elemento(x, "xf", ("numFmtId", "0"), ("fontId", "1"), ("fillId", "0"), ("borderId", "0"), ("xfId", "0"), ("applyFont", "1"));
        Elemento(x, "xf", ("numFmtId", "164"), ("fontId", "0"), ("fillId", "0"), ("borderId", "0"), ("xfId", "0"), ("applyNumberFormat", "1"));
        Elemento(x, "xf", ("numFmtId", "165"), ("fontId", "0"), ("fillId", "0"), ("borderId", "0"), ("xfId", "0"), ("applyNumberFormat", "1"));
        x.WriteEndElement();

        x.WriteStartElement("cellStyles", EspacioPrincipal);
        x.WriteAttributeString("count", "1");
        Elemento(x, "cellStyle", ("name", "Normal"), ("xfId", "0"), ("builtinId", "0"));
        x.WriteEndElement();

        x.WriteEndElement();
    }

    private static void Fuente(XmlWriter x, bool negrita)
    {
        x.WriteStartElement("font", EspacioPrincipal);
        if (negrita)
        {
            Elemento(x, "b");
        }

        Elemento(x, "sz", ("val", "11"));
        Elemento(x, "name", ("val", "Calibri"));
        x.WriteEndElement();
    }

    private static void Hoja(XmlWriter x, HojaDePlanilla hoja)
    {
        x.WriteStartElement("worksheet", EspacioPrincipal);

        // La fila de títulos queda fija al bajar. Con renglones arriba (la plantilla de otro programa) no se fija nada:
        // fijar el título y las instrucciones dejaría poco lugar para bajar en una pantalla chica.
        var filaDeTitulos = hoja.FilasDeArriba.Count + 1;
        x.WriteStartElement("sheetViews", EspacioPrincipal);
        x.WriteStartElement("sheetView", EspacioPrincipal);
        x.WriteAttributeString("workbookViewId", "0");
        if (hoja.FilasDeArriba.Count == 0)
        {
            Elemento(x, "pane", ("ySplit", "1"), ("topLeftCell", "A2"), ("activePane", "bottomLeft"), ("state", "frozen"));
        }

        x.WriteEndElement();
        x.WriteEndElement();

        var anchos = Anchos(hoja);
        if (anchos.Count > 0)
        {
            x.WriteStartElement("cols", EspacioPrincipal);
            for (var i = 0; i < anchos.Count; i++)
            {
                Elemento(x, "col", ("min", Numero(i + 1)), ("max", Numero(i + 1)), ("width", Numero(anchos[i])), ("customWidth", "1"));
            }

            x.WriteEndElement();
        }

        x.WriteStartElement("sheetData", EspacioPrincipal);
        for (var i = 0; i < hoja.FilasDeArriba.Count; i++)
        {
            Fila(x, i + 1, hoja.FilasDeArriba[i], titulos: false);
        }

        var corridas = Enumerable.Repeat(Celda.Vacia, hoja.ColumnaInicial).ToList();
        Fila(x, filaDeTitulos, [.. corridas, .. hoja.Columnas.Select(Celda.Texto)], titulos: true);
        for (var i = 0; i < hoja.Filas.Count; i++)
        {
            Fila(x, filaDeTitulos + i + 1, [.. corridas, .. hoja.Filas[i]], titulos: false);
        }

        x.WriteEndElement();
        x.WriteEndElement();
    }

    private static void Fila(XmlWriter x, int numero, IReadOnlyList<Celda> celdas, bool titulos)
    {
        x.WriteStartElement("row", EspacioPrincipal);
        x.WriteAttributeString("r", Numero(numero));
        for (var i = 0; i < celdas.Count; i++)
        {
            var referencia = LetraDeColumna(i) + Numero(numero);
            switch (celdas[i])
            {
                case CeldaVacia:
                    break;
                case CeldaDeTexto texto:
                    CeldaDeTextoEnLinea(x, referencia, texto.Valor, titulos ? EstiloTitulo : null);
                    break;
                case CeldaSiNo siNo:
                    CeldaDeTextoEnLinea(x, referencia, siNo.ComoTexto, null);
                    break;
                case CeldaEntera entero:
                    CeldaNumerica(x, referencia, Numero(entero.Valor), null);
                    break;
                case CeldaDecimal conDecimales:
                    // Con todos los decimales y punto decimal, como pide el formato; Excel lo muestra con la configuración regional.
                    CeldaNumerica(x, referencia, conDecimales.Valor.ToString(CultureInfo.InvariantCulture), EstiloNumero);
                    break;
                case CeldaDeFecha fecha when fecha.Valor < PrimeraFechaSegura:
                    // Excel corre un día las fechas antes del 01/03/1900 y no muestra las anteriores a 1900: van como texto.
                    CeldaDeTextoEnLinea(x, referencia, fecha.Valor.ToString("dd'/'MM'/'yyyy", CultureInfo.InvariantCulture), null);
                    break;
                case CeldaDeFecha fecha:
                    CeldaNumerica(x, referencia, Numero(fecha.Valor.DayNumber - OrigenDeFechasDeExcel.DayNumber), EstiloFecha);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(celdas), celdas[i], "Tipo de celda no contemplado.");
            }
        }

        x.WriteEndElement();
    }

    private static void CeldaDeTextoEnLinea(XmlWriter x, string referencia, string valor, string? estilo)
    {
        x.WriteStartElement("c", EspacioPrincipal);
        x.WriteAttributeString("r", referencia);
        if (estilo is not null)
        {
            x.WriteAttributeString("s", estilo);
        }

        x.WriteAttributeString("t", "inlineStr");
        x.WriteStartElement("is", EspacioPrincipal);
        x.WriteStartElement("t", EspacioPrincipal);
        x.WriteAttributeString("xml", "space", null, "preserve");
        x.WriteString(TextoSeguro(valor));
        x.WriteEndElement();
        x.WriteEndElement();
        x.WriteEndElement();
    }

    private static void CeldaNumerica(XmlWriter x, string referencia, string valor, string? estilo)
    {
        x.WriteStartElement("c", EspacioPrincipal);
        x.WriteAttributeString("r", referencia);
        if (estilo is not null)
        {
            x.WriteAttributeString("s", estilo);
        }

        x.WriteElementString("v", EspacioPrincipal, valor);
        x.WriteEndElement();
    }

    // Ancho de cada columna según su contenido más largo (en caracteres), entre 8 y 50: legible sin ajustar a mano.
    private static List<int> Anchos(HojaDePlanilla hoja)
    {
        var anchos = hoja.Columnas.Select(c => c.Length).ToList();
        foreach (var fila in hoja.Filas)
        {
            for (var i = 0; i < fila.Count; i++)
            {
                var largo = fila[i] switch
                {
                    CeldaDeTexto t => t.Valor.Length,
                    CeldaSiNo => 2,
                    CeldaEntera e => Numero(e.Valor).Length,
                    CeldaDecimal d => d.Valor.ToString(CultureInfo.InvariantCulture).Length,
                    CeldaDeFecha => 10,
                    _ => 0,
                };
                if (i >= anchos.Count)
                {
                    anchos.Add(largo);
                }
                else
                {
                    anchos[i] = Math.Max(anchos[i], largo);
                }
            }
        }

        // Las columnas corridas quedan con el ancho mínimo; los renglones de arriba no ensanchan (son textos largos).
        return [.. Enumerable.Repeat(8, hoja.ColumnaInicial), .. anchos.Select(a => Math.Clamp(a + 2, 8, 50))];
    }

    private static void Elemento(XmlWriter x, string nombre, params (string Nombre, string Valor)[] atributos) =>
        ElementoEn(x, EspacioPrincipal, nombre, atributos);

    private static void ElementoEn(XmlWriter x, string espacio, string nombre, params (string Nombre, string Valor)[] atributos)
    {
        x.WriteStartElement(nombre, espacio);
        foreach (var (atributo, valor) in atributos)
        {
            x.WriteAttributeString(atributo, valor);
        }

        x.WriteEndElement();
    }

    private static string Numero(int valor) => valor.ToString(CultureInfo.InvariantCulture);
}
