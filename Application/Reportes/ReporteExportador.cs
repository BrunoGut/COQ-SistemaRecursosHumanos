using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using Domain.Enums;

namespace Application.Reportes;

internal sealed record ReporteExportacionDatos(
    ReporteResumenDto Resumen,
    IReadOnlyCollection<ReporteSolicitudDetalleDto> Solicitudes,
    IReadOnlyCollection<ReporteHorasPeriodoDto> HorasPorPeriodo,
    IReadOnlyCollection<ReporteHorasSectorDto> HorasPorSector,
    IReadOnlyCollection<ReporteHorasEmpleadoDto> HorasPorEmpleado,
    IReadOnlyCollection<ReporteSolicitudesEstadoDto> SolicitudesPorEstado,
    ReporteCompensacionDto Compensacion,
    IReadOnlyCollection<ReporteBancoSectorDto> BancoPorSector,
    IReadOnlyCollection<ReporteBancoEmpleadoDto> BancoPorEmpleado,
    IReadOnlyCollection<ReporteMovimientoPeriodoDto> MovimientosBancoPorPeriodo,
    IReadOnlyCollection<ReporteLiquidacionPeriodoDto> LiquidacionesPorPeriodo,
    IReadOnlyCollection<ReporteLiquidacionDetalleDto> Liquidaciones);

/// <summary>Genera el libro visual del tablero de reportes sin dependencias externas.</summary>
internal static class ReporteExportador
{
    private const int HeaderRow = 4;
    private const int FirstDataRow = HeaderRow + 1;
    private const int DashboardTableHeaderRow = 23;
    private const int DashboardFirstDataRow = DashboardTableHeaderRow + 1;

    private const int StyleTitle = 1;
    private const int StyleFilter = 2;
    private const int StyleHeader = 3;
    private const int StyleText = 4;
    private const int StyleNumber = 5;
    private const int StyleDate = 6;
    private const int StyleDateTime = 7;
    private const int StyleGreen = 8;
    private const int StyleYellow = 9;
    private const int StyleOrange = 10;
    private const int StyleRed = 11;
    private const int StyleGray = 12;
    private const int StyleBlue = 13;
    private const int StylePurple = 14;
    private const int StylePositiveNumber = 15;
    private const int StyleNegativeNumber = 16;
    private const int StyleHours = 17;
    private const int StyleCardValue = 18;
    private const int StyleCardSubtitle = 19;

    private static readonly string[] SolicitudHeaders =
    [
        "Solicitud", "Empleado", "Legajo", "Sector", "Fecha", "Horario", "Duración (h)",
        "Tipo", "Estado", "Aprobación jefe", "Aprobación RR. HH.", "Cumplida", "Liquidada",
        "Jefe aprobador", "Usuario RR. HH. aprobador"
    ];

    public static ReporteArchivoDto CreateCsv(IReadOnlyCollection<ReporteSolicitudDetalleDto> detalle)
    {
        var fecha = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return new ReporteArchivoDto(CreateCsvContent(detalle), "text/csv; charset=utf-8", $"reporte-horas-extras-{fecha}.csv");
    }

    public static ReporteArchivoDto CreateExcel(ReporteExportacionDatos datos, ReporteFiltro filtro)
    {
        var fecha = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return new ReporteArchivoDto(CreateExcelContent(datos, filtro), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"reporte-horas-extras-{fecha}.xlsx");
    }

    private static byte[] CreateCsvContent(IReadOnlyCollection<ReporteSolicitudDetalleDto> detalle)
    {
        var csv = new StringBuilder().Append('\uFEFF');
        AppendCsvRow(csv, SolicitudHeaders);
        foreach (var item in detalle)
        {
            AppendCsvRow(csv, GetSolicitudValues(item));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    private static byte[] CreateExcelContent(ReporteExportacionDatos datos, ReporteFiltro filtro)
    {
        var sheets = CreateWorksheets(datos)
            .Select((sheet, index) => sheet with { TableId = sheet.Rows.Count == 0 ? null : index + 1 })
            .ToList();
        var filterDescription = CreateFilterDescription(filtro);

        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(archive, "[Content_Types].xml", CreateContentTypes(sheets));
            WriteEntry(archive, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml" />
                </Relationships>
                """);
            WriteEntry(archive, "xl/workbook.xml", CreateWorkbook(sheets));
            WriteEntry(archive, "xl/_rels/workbook.xml.rels", CreateWorkbookRelationships(sheets.Count));
            WriteEntry(archive, "xl/styles.xml", CreateStyles());
            WriteEntry(archive, "xl/drawings/drawing1.xml", CreateDashboardDrawing());
            WriteEntry(archive, "xl/drawings/_rels/drawing1.xml.rels", CreateDashboardDrawingRelationships());
            WriteEntry(archive, "xl/charts/chart1.xml", CreateSectorChart(datos.HorasPorSector));
            WriteEntry(archive, "xl/charts/chart2.xml", CreateCompensacionChart(datos.Compensacion));
            WriteEntry(archive, "xl/charts/chart3.xml", CreatePeriodoChart(datos.HorasPorPeriodo));

            for (var index = 0; index < sheets.Count; index++)
            {
                var sheet = sheets[index];
                var sheetNumber = index + 1;
                var worksheet = sheet.IsDashboard
                    ? CreateDashboardWorksheet(sheet, datos, filtro, filterDescription)
                    : CreateWorksheet(sheet, filterDescription);
                WriteEntry(archive, $"xl/worksheets/sheet{sheetNumber}.xml", worksheet);

                if (sheet.IsDashboard)
                {
                    WriteEntry(archive, $"xl/worksheets/_rels/sheet{sheetNumber}.xml.rels", CreateDashboardSheetRelationships(sheet.TableId));
                }
                else if (sheet.TableId.HasValue)
                {
                    WriteEntry(archive, $"xl/worksheets/_rels/sheet{sheetNumber}.xml.rels", CreateSheetRelationships(sheet.TableId.Value));
                }

                if (sheet.TableId.HasValue)
                {
                    WriteEntry(archive, $"xl/tables/table{sheet.TableId.Value}.xml", CreateTable(sheet, sheet.TableId.Value));
                }
            }
        }

        return stream.ToArray();
    }

    private static List<WorksheetDefinition> CreateWorksheets(
    ReporteExportacionDatos datos)
{
    var solicitudes = datos.Solicitudes
        .Select(CreateSolicitudRow)
        .ToList();

    return
    [
        // Dashboard: indicadores y gráficos, sin tabla de solicitudes.
        new(
            "Resumen",
            "Reporte de Horas Extras",
            "DetalleSolicitudesResumen",
            SolicitudHeaders,
            [10, 24, 12, 20, 13, 16, 14, 18, 28, 21, 21, 12, 12, 27, 29],
            [],
            IsDashboard: true),

        // Tabla completa de solicitudes en una hoja independiente.
        new(
            "Detalle",
            "Detalle de solicitudes de horas extras",
            "DetalleSolicitudes",
            SolicitudHeaders,
            [10, 28, 14, 24, 14, 18, 16, 22, 31, 23, 23, 13, 13, 28, 30],
            solicitudes),

        new(
            "Por sector",
            "Horas extras por sector",
            "HorasExtrasPorSector",
            ["Sector", "Solicitudes cumplidas", "Horas totales"],
            [30, 24, 20],
            datos.HorasPorSector
                .Select(item => Row(
                    Cell.Text(item.Sector),
                    Cell.Number(item.CantidadSolicitudes),
                    Cell.Hours(item.CantidadMinutos)))
                .ToList()),

        new(
            "Por empleado",
            "Horas extras por empleado (ranking)",
            "HorasExtrasPorEmpleado",
            [
                "Empleado",
                "Legajo",
                "Sector",
                "Solicitudes cumplidas",
                "Horas totales"
            ],
            [32, 14, 24, 24, 20],
            datos.HorasPorEmpleado
                .Select(item => Row(
                    Cell.Text(item.Empleado),
                    Cell.Text(item.Legajo),
                    Cell.Text(item.Sector),
                    Cell.Number(item.CantidadSolicitudes),
                    Cell.Hours(item.CantidadMinutos)))
                .ToList()),

        new(
            "Banco de horas",
            "Saldo del banco de horas por empleado",
            "BancoHorasPorEmpleado",
            [
                "Empleado",
                "Legajo",
                "Sector",
                "Créditos (h)",
                "Débitos (h)",
                "Ajustes (h)",
                "Saldo (h)",
                "Último movimiento"
            ],
            [32, 14, 24, 18, 18, 18, 18, 24],
            datos.BancoPorEmpleado
                .Select(item => Row(
                    Cell.Text(item.Empleado),
                    Cell.Text(item.Legajo),
                    Cell.Text(item.Sector),
                    Cell.Hours(item.CreditosMinutos),
                    Cell.Hours(item.DebitosMinutos),
                    Cell.Hours(item.AjustesMinutos),
                    Cell.Hours(item.SaldoMinutos),
                    item.UltimoMovimiento.HasValue
                        ? Cell.DateTime(item.UltimoMovimiento.Value)
                        : Cell.Text(string.Empty)))
                .ToList())
    ];
}

    private static ExcelRow CreateSolicitudRow(ReporteSolicitudDetalleDto item)
    {
        return Row(
            Cell.Number(item.SolicitudId),
            Cell.Text(item.Empleado),
            Cell.Text(item.Legajo),
            Cell.Text(item.Sector),
            Cell.Date(item.Fecha),
            Cell.Text($"{item.HoraEntrada:HH\\:mm} - {item.HoraSalida:HH\\:mm}"),
            Cell.Hours(item.CantidadMinutosReal ?? item.CantidadMinutos),
            Cell.Text(TipoCompensacionLabel(item.TipoCompensacion), TipoCompensacionStyle(item.TipoCompensacion)),
            Cell.Text(EstadoSolicitudLabel(item.Estado), EstadoSolicitudStyle(item.Estado)),
            Cell.Text(EstadoAprobacionLabel(item.EstadoAprobacionJefeSector), EstadoAprobacionStyle(item.EstadoAprobacionJefeSector)),
            Cell.Text(EstadoAprobacionLabel(item.EstadoAprobacionRrhh), EstadoAprobacionStyle(item.EstadoAprobacionRrhh)),
            Cell.Text(item.Cumplida ? "Sí" : "No", item.Cumplida ? StyleGreen : StyleRed),
            Cell.Text(item.Liquidada ? "Sí" : "No", item.Liquidada ? StyleGreen : StyleRed),
            Cell.Text(item.JefeAprobador),
            Cell.Text(item.UsuarioRrhhAprobador));
    }

    private static string CreateDashboardWorksheet(
    WorksheetDefinition sheet,
    ReporteExportacionDatos datos,
    ReporteFiltro filtro,
    string filterDescription)
{
    const string lastColumn = "O";
    const int lastRow = 20;

    var xml = new StringBuilder(
        "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
        "<worksheet " +
        "xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" " +
        "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");

    xml.Append(
        $"<dimension ref=\"A1:{lastColumn}{lastRow}\"/>" +
        "<sheetViews>" +
            "<sheetView workbookViewId=\"0\">" +
                "<pane " +
                    "ySplit=\"8\" " +
                    "topLeftCell=\"A9\" " +
                    "activePane=\"bottomLeft\" " +
                    "state=\"frozen\"/>" +
                "<selection " +
                    "pane=\"bottomLeft\" " +
                    "activeCell=\"A9\" " +
                    "sqref=\"A9\"/>" +
            "</sheetView>" +
        "</sheetViews>" +
        "<sheetFormatPr defaultRowHeight=\"18\"/>");

    AppendColumns(xml, sheet.Widths);

    xml.Append("<sheetData>");

    // Título principal
    AppendExcelRow(
        xml,
        1,
        [Cell.Text(sheet.Title, StyleTitle)],
        32);

    // Período y filtros aplicados
    AppendExcelRow(
        xml,
        2,
        BuildDashboardTopRow(
            CreatePeriodDescription(filtro),
            filterDescription),
        22);

    // Segunda fila del bloque de filtros.
    // Se utiliza porque el bloque G2:O3 se encuentra combinado.
    AppendExcelRow(
        xml,
        3,
        Enumerable.Repeat(
            Cell.Text(string.Empty, StyleFilter),
            15),
        22);

    // Tarjetas con los indicadores principales
    var cards = CreateDashboardCards(datos.Resumen);

    AppendExcelRow(
        xml,
        5,
        BuildCardCells(cards, 0),
        22);

    AppendExcelRow(
        xml,
        6,
        BuildCardCells(cards, 1),
        28);

    AppendExcelRow(
        xml,
        7,
        BuildCardCells(cards, 2),
        20);

    xml.Append("</sheetData>");

    // Celdas combinadas del encabezado y las tarjetas
    var merges = new List<string>
    {
        "A1:O1",
        "A2:F2",
        "G2:O3",
        "M5:O7"
    };

    // Las primeras seis tarjetas ocupan dos columnas cada una:
    // A:B, C:D, E:F, G:H, I:J y K:L.
    for (var index = 0; index < 6; index++)
    {
        var firstColumn = GetColumnName(index * 2 + 1);
        var lastCardColumn = GetColumnName(index * 2 + 2);

        merges.Add($"{firstColumn}5:{lastCardColumn}5");
        merges.Add($"{firstColumn}6:{lastCardColumn}6");
        merges.Add($"{firstColumn}7:{lastCardColumn}7");
    }

    xml.Append($"<mergeCells count=\"{merges.Count}\">");

    foreach (var merge in merges)
    {
        xml.Append($"<mergeCell ref=\"{merge}\"/>");
    }

    xml.Append("</mergeCells>");

    // Configuración visual e impresión
    xml.Append(
        "<pageMargins " +
            "left=\"0.25\" " +
            "right=\"0.25\" " +
            "top=\"0.5\" " +
            "bottom=\"0.5\" " +
            "header=\"0.2\" " +
            "footer=\"0.2\"/>");

    xml.Append(
        "<pageSetup " +
            "orientation=\"landscape\" " +
            "fitToWidth=\"1\" " +
            "fitToHeight=\"1\"/>");

    // Relación con el archivo drawing que contiene los gráficos
    xml.Append("<drawing r:id=\"rId1\"/>");

    xml.Append("</worksheet>");

    return xml.ToString();
}

    private static IEnumerable<ExcelCell> BuildDashboardTopRow(string periodDescription, string filterDescription)
    {
        var cells = new List<ExcelCell> { Cell.Text(periodDescription, StyleFilter) };
        cells.AddRange(Enumerable.Repeat(Cell.Text(string.Empty, StyleFilter), 5));
        cells.Add(Cell.Text(filterDescription, StyleFilter));
        cells.AddRange(Enumerable.Repeat(Cell.Text(string.Empty, StyleFilter), 8));
        return cells;
    }

    private static List<DashboardCard> CreateDashboardCards(ReporteResumenDto resumen)
    {
        return
        [
            new("Horas totales", Cell.Hours(resumen.TotalMinutosHorasExtras, StyleCardValue), "horas"),
            new("Horas pagas", Cell.Hours(resumen.MinutosPagos, StyleCardValue), Percentage(resumen.MinutosPagos, resumen.TotalMinutosHorasExtras)),
            new("Horas compensatorias", Cell.Hours(resumen.MinutosCompensatorios, StyleCardValue), Percentage(resumen.MinutosCompensatorios, resumen.TotalMinutosHorasExtras)),
            new("Solicitudes cumplidas", Cell.Number(resumen.SolicitudesCumplidas, StyleCardValue), Percentage(resumen.SolicitudesCumplidas, resumen.CantidadSolicitudes)),
            new("Pendientes de liquidación", Cell.Number(resumen.SolicitudesPendientesLiquidacion, StyleCardValue), "solicitudes"),
            new("Saldo banco de horas", Cell.Hours(resumen.BancoHoras.SaldoTotalMinutos, StyleCardValue), "horas")
        ];
    }

    private static IEnumerable<ExcelCell> BuildCardCells(IReadOnlyList<DashboardCard> cards, int line)
    {
        var cells = new List<ExcelCell>();
        foreach (var card in cards)
        {
            var value = line switch
            {
                0 => Cell.Text(card.Title, StyleBlue),
                1 => card.Value,
                _ => Cell.Text(card.Subtitle, StyleCardSubtitle)
            };
            cells.Add(value);
            cells.Add(Cell.Text(string.Empty, line == 0 ? StyleBlue : line == 1 ? StyleCardValue : StyleCardSubtitle));
        }

        var brand = line switch
        {
            0 => "HORAS EXTRAS",
            1 => "SISTEMA",
            _ => string.Empty
        };
        cells.Add(Cell.Text(brand, line == 0 ? StyleBlue : line == 1 ? StyleCardValue : StyleCardSubtitle));
        cells.Add(Cell.Text(string.Empty, line == 0 ? StyleBlue : line == 1 ? StyleCardValue : StyleCardSubtitle));
        cells.Add(Cell.Text(string.Empty, line == 0 ? StyleBlue : line == 1 ? StyleCardValue : StyleCardSubtitle));
        return cells;
    }

    private static string CreateWorksheet(WorksheetDefinition sheet, string filterDescription)
    {
        var lastColumn = GetColumnName(sheet.Headers.Count);
        var lastRow = sheet.Rows.Count == 0 ? FirstDataRow : HeaderRow + sheet.Rows.Count;
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
        xml.Append($"<dimension ref=\"A1:{lastColumn}{lastRow}\"/><sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"4\" topLeftCell=\"A5\" activePane=\"bottomLeft\" state=\"frozen\"/><selection pane=\"bottomLeft\" activeCell=\"A5\" sqref=\"A5\"/></sheetView></sheetViews><sheetFormatPr defaultRowHeight=\"18\"/>");
        AppendColumns(xml, sheet.Widths);
        xml.Append("<sheetData>");
        AppendExcelRow(xml, 1, [Cell.Text(sheet.Title, StyleTitle)], 30);
        AppendExcelRow(xml, 2, [Cell.Text(filterDescription, StyleFilter)], 21);
        AppendExcelRow(xml, HeaderRow, sheet.Headers.Select(header => Cell.Text(header, StyleHeader)), 34);

        if (sheet.Rows.Count == 0)
        {
            AppendExcelRow(xml, FirstDataRow, [Cell.Text("Sin registros para los filtros seleccionados.", StyleText)], 21);
        }
        else
        {
            var rowIndex = FirstDataRow;
            foreach (var row in sheet.Rows)
            {
                AppendExcelRow(xml, rowIndex++, row.Cells, 21);
            }
        }

        xml.Append("</sheetData>");
        var merges = sheet.Rows.Count == 0
            ? new[] { $"A1:{lastColumn}1", $"A2:{lastColumn}2", $"A{FirstDataRow}:{lastColumn}{FirstDataRow}" }
            : new[] { $"A1:{lastColumn}1", $"A2:{lastColumn}2" };
        xml.Append($"<mergeCells count=\"{merges.Length}\">");
        foreach (var merge in merges)
        {
            xml.Append($"<mergeCell ref=\"{merge}\"/>");
        }

        xml.Append("</mergeCells>");
        if (sheet.TableId.HasValue)
        {
            xml.Append("<tableParts count=\"1\"><tablePart r:id=\"rId1\"/></tableParts>");
        }

        xml.Append("</worksheet>");
        return xml.ToString();
    }

    private static string CreateContentTypes(IReadOnlyCollection<WorksheetDefinition> sheets)
    {
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/><Override PartName=\"/xl/drawings/drawing1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawing+xml\"/><Override PartName=\"/xl/charts/chart1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawingml.chart+xml\"/><Override PartName=\"/xl/charts/chart2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawingml.chart+xml\"/><Override PartName=\"/xl/charts/chart3.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.drawingml.chart+xml\"/>");
        for (var index = 1; index <= sheets.Count; index++)
        {
            xml.Append($"<Override PartName=\"/xl/worksheets/sheet{index}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        }

        foreach (var tableId in sheets.Where(sheet => sheet.TableId.HasValue).Select(sheet => sheet.TableId!.Value))
        {
            xml.Append($"<Override PartName=\"/xl/tables/table{tableId}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.table+xml\"/>");
        }

        xml.Append("</Types>");
        return xml.ToString();
    }

    private static string CreateWorkbook(IReadOnlyList<WorksheetDefinition> sheets)
    {
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");
        for (var index = 0; index < sheets.Count; index++)
        {
            xml.Append($"<sheet name=\"{EscapeXml(sheets[index].Name)}\" sheetId=\"{index + 1}\" r:id=\"rId{index + 1}\"/>");
        }

        xml.Append("</sheets></workbook>");
        return xml.ToString();
    }

    private static string CreateWorkbookRelationships(int sheetCount)
    {
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
        for (var index = 1; index <= sheetCount; index++)
        {
            xml.Append($"<Relationship Id=\"rId{index}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{index}.xml\"/>");
        }

        xml.Append($"<Relationship Id=\"rId{sheetCount + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
        return xml.ToString();
    }

    private static string CreateTable(WorksheetDefinition sheet, int tableId)
    {
        var lastColumn = GetColumnName(sheet.Headers.Count);
        var tableRange = $"A{sheet.TableHeaderRow}:{lastColumn}{sheet.TableHeaderRow + sheet.Rows.Count}";
        var xml = new StringBuilder($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><table xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" id=\"{tableId}\" name=\"{sheet.TableName}\" displayName=\"{sheet.TableName}\" ref=\"{tableRange}\" totalsRowShown=\"0\"><autoFilter ref=\"{tableRange}\"/><tableColumns count=\"{sheet.Headers.Count}\">");
        for (var index = 0; index < sheet.Headers.Count; index++)
        {
            xml.Append($"<tableColumn id=\"{index + 1}\" name=\"{EscapeXml(sheet.Headers[index])}\"/>");
        }

        xml.Append("</tableColumns><tableStyleInfo name=\"TableStyleMedium2\" showFirstColumn=\"0\" showLastColumn=\"0\" showRowStripes=\"1\" showColumnStripes=\"0\"/></table>");
        return xml.ToString();
    }

    private static string CreateSheetRelationships(int tableId) => $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/table\" Target=\"../tables/table{tableId}.xml\"/></Relationships>";

    private static string CreateDashboardSheetRelationships(int? tableId)
    {
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing\" Target=\"../drawings/drawing1.xml\"/>");
        if (tableId.HasValue)
        {
            xml.Append($"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/table\" Target=\"../tables/table{tableId.Value}.xml\"/>");
        }

        xml.Append("</Relationships>");
        return xml.ToString();
    }

    private static string CreateDashboardDrawingRelationships() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
          <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/chart" Target="../charts/chart1.xml"/>
          <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/chart" Target="../charts/chart2.xml"/>
          <Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/chart" Target="../charts/chart3.xml"/>
        </Relationships>
        """;

    private static string CreateDashboardDrawing()
    {
        return """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <xdr:wsDr xmlns:xdr="http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:c="http://schemas.openxmlformats.org/drawingml/2006/chart" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <xdr:twoCellAnchor editAs="oneCell"><xdr:from><xdr:col>0</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>8</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>5</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>19</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to><xdr:graphicFrame macro=""><xdr:nvGraphicFramePr><xdr:cNvPr id="1" name="Horas por sector"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/></xdr:xfrm><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/chart"><c:chart r:id="rId1"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor>
              <xdr:twoCellAnchor editAs="oneCell"><xdr:from><xdr:col>5</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>8</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>10</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>19</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to><xdr:graphicFrame macro=""><xdr:nvGraphicFramePr><xdr:cNvPr id="2" name="Pagas y compensatorias"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/></xdr:xfrm><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/chart"><c:chart r:id="rId2"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor>
              <xdr:twoCellAnchor editAs="oneCell"><xdr:from><xdr:col>10</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>8</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>15</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>19</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to><xdr:graphicFrame macro=""><xdr:nvGraphicFramePr><xdr:cNvPr id="3" name="Horas por período"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/></xdr:xfrm><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/chart"><c:chart r:id="rId3"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor>
            </xdr:wsDr>
            """;
    }

    private static string CreateSectorChart(IReadOnlyCollection<ReporteHorasSectorDto> source)
    {
        var points = ToChartPoints(source.OrderByDescending(item => item.CantidadMinutos).Take(8).Select(item => new ChartPoint(item.Sector, ToHours(item.CantidadMinutos))));
        return CreateBarChart("Horas por sector", "Horas", points, null, true, 11001, 11002);
    }

    private static string CreateCompensacionChart(ReporteCompensacionDto compensacion)
    {
        var points = new[]
        {
            new ChartPoint("Horas pagas", ToHours(compensacion.MinutosPagos)),
            new ChartPoint("Horas compensatorias", ToHours(compensacion.MinutosCompensatorios))
        };
        return $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><c:chartSpace xmlns:c=\"http://schemas.openxmlformats.org/drawingml/2006/chart\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\"><c:chart>{ChartTitle("Pagas vs compensatorias")}<c:plotArea><c:layout/><c:doughnutChart><c:varyColors val=\"1\"/><c:ser><c:idx val=\"0\"/><c:order val=\"0\"/><c:tx><c:v>Horas</c:v></c:tx><c:cat>{StringLiteral(points)}</c:cat><c:val>{NumberLiteral(points)}</c:val><c:dLbls><c:showVal val=\"1\"/><c:showPercent val=\"1\"/></c:dLbls></c:ser><c:holeSize val=\"55\"/></c:doughnutChart></c:plotArea><c:legend><c:legendPos val=\"r\"/><c:layout/></c:legend><c:plotVisOnly val=\"1\"/></c:chart></c:chartSpace>";
    }

    private static string CreatePeriodoChart(IReadOnlyCollection<ReporteHorasPeriodoDto> source)
    {
        var points = ToChartPoints(source.Select(item => new ChartPoint(item.Periodo, ToHours(item.MinutosPagos))));
        var compensationPoints = ToChartPoints(source.Select(item => new ChartPoint(item.Periodo, ToHours(item.MinutosCompensatorios))));
        return CreateBarChart("Horas por período", "Horas pagas", points, ("Horas compensatorias", compensationPoints), false, 11003, 11004);
    }

    private static string CreateBarChart(string title, string firstSeriesName, IReadOnlyList<ChartPoint> firstSeries, (string Name, IReadOnlyList<ChartPoint> Points)? secondSeries, bool horizontal, int categoryAxisId, int valueAxisId)
    {
        var barDirection = horizontal ? "bar" : "col";
        var categoryPosition = horizontal ? "l" : "b";
        var valuePosition = horizontal ? "b" : "l";
        var series = new StringBuilder();
        AppendChartSeries(series, 0, firstSeriesName, firstSeries);
        if (secondSeries.HasValue)
        {
            AppendChartSeries(series, 1, secondSeries.Value.Name, secondSeries.Value.Points);
        }

        return $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><c:chartSpace xmlns:c=\"http://schemas.openxmlformats.org/drawingml/2006/chart\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\"><c:chart>{ChartTitle(title)}<c:plotArea><c:layout/><c:barChart><c:barDir val=\"{barDirection}\"/><c:grouping val=\"clustered\"/><c:varyColors val=\"0\"/>{series}<c:axId val=\"{categoryAxisId}\"/><c:axId val=\"{valueAxisId}\"/></c:barChart><c:catAx><c:axId val=\"{categoryAxisId}\"/><c:scaling><c:orientation val=\"minMax\"/></c:scaling><c:delete val=\"0\"/><c:axPos val=\"{categoryPosition}\"/><c:tickLblPos val=\"nextTo\"/><c:crossAx val=\"{valueAxisId}\"/><c:crosses val=\"autoZero\"/></c:catAx><c:valAx><c:axId val=\"{valueAxisId}\"/><c:scaling><c:orientation val=\"minMax\"/></c:scaling><c:delete val=\"0\"/><c:axPos val=\"{valuePosition}\"/><c:majorGridlines/><c:numFmt formatCode=\"0.00\" sourceLinked=\"0\"/><c:tickLblPos val=\"nextTo\"/><c:crossAx val=\"{categoryAxisId}\"/><c:crosses val=\"autoZero\"/></c:valAx></c:plotArea><c:legend><c:legendPos val=\"b\"/><c:layout/></c:legend><c:plotVisOnly val=\"1\"/></c:chart></c:chartSpace>";
    }

    private static void AppendChartSeries(StringBuilder xml, int index, string name, IReadOnlyList<ChartPoint> points)
    {
        xml.Append($"<c:ser><c:idx val=\"{index}\"/><c:order val=\"{index}\"/><c:tx><c:v>{EscapeXml(name)}</c:v></c:tx><c:cat>{StringLiteral(points)}</c:cat><c:val>{NumberLiteral(points)}</c:val></c:ser>");
    }

    private static string ChartTitle(string title) => $"<c:title><c:tx><c:rich><a:bodyPr/><a:lstStyle/><a:p><a:pPr><a:defRPr b=\"1\" sz=\"1200\"/></a:pPr><a:r><a:rPr lang=\"es-AR\"/><a:t>{EscapeXml(title)}</a:t></a:r></a:p></c:rich></c:tx><c:layout/></c:title>";

    private static string StringLiteral(IReadOnlyList<ChartPoint> points)
    {
        var xml = new StringBuilder($"<c:strLit><c:ptCount val=\"{points.Count}\"/>");
        for (var index = 0; index < points.Count; index++)
        {
            xml.Append($"<c:pt idx=\"{index}\"><c:v>{EscapeXml(points[index].Label)}</c:v></c:pt>");
        }

        return xml.Append("</c:strLit>").ToString();
    }

    private static string NumberLiteral(IReadOnlyList<ChartPoint> points)
    {
        var xml = new StringBuilder($"<c:numLit><c:formatCode>0.00</c:formatCode><c:ptCount val=\"{points.Count}\"/>");
        for (var index = 0; index < points.Count; index++)
        {
            xml.Append($"<c:pt idx=\"{index}\"><c:v>{points[index].Value.ToString(CultureInfo.InvariantCulture)}</c:v></c:pt>");
        }

        return xml.Append("</c:numLit>").ToString();
    }

    private static IReadOnlyList<ChartPoint> ToChartPoints(IEnumerable<ChartPoint> source)
    {
        var points = source.ToList();
        return points.Count == 0 ? [new ChartPoint("Sin datos", 0)] : points;
    }

    private static string CreateStyles() => """
        <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="2"><numFmt numFmtId="164" formatCode="dd/mm/yyyy"/><numFmt numFmtId="165" formatCode="dd/mm/yyyy hh:mm"/></numFmts>
          <fonts count="11">
            <font><sz val="11"/><color rgb="FF000000"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><sz val="16"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>
            <font><i/><sz val="10"/><color rgb="FF1F4E78"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><sz val="10"/><color rgb="FFFFFFFF"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FF375623"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FF7F6000"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FFC65911"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FF9C0006"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FF595959"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FF1F4E78"/><name val="Calibri"/><family val="2"/></font>
            <font><b/><color rgb="FF5B4773"/><name val="Calibri"/><family val="2"/></font>
          </fonts>
          <fills count="12">
            <fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF1F4E78"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFD9EAF7"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF2F75B5"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFE2F0D9"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFFFF2CC"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFFCE4D6"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFF4CCCC"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFE7E6E6"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFDDEBF7"/><bgColor indexed="64"/></patternFill></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FFE4DFEC"/><bgColor indexed="64"/></patternFill></fill>
          </fills>
          <borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border><border><left style="thin"><color rgb="FFD9E2F3"/></left><right style="thin"><color rgb="FFD9E2F3"/></right><top style="thin"><color rgb="FFD9E2F3"/></top><bottom style="thin"><color rgb="FFD9E2F3"/></bottom><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="20">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment horizontal="left" vertical="center"/></xf>
            <xf numFmtId="0" fontId="2" fillId="3" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment horizontal="left" vertical="center"/></xf>
            <xf numFmtId="0" fontId="3" fillId="4" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>
            <xf numFmtId="3" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="165" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="4" fillId="5" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="5" fillId="6" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="6" fillId="7" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="7" fillId="8" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="8" fillId="9" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="9" fillId="10" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="10" fillId="11" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="3" fontId="4" fillId="5" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
            <xf numFmtId="3" fontId="7" fillId="8" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
            <xf numFmtId="4" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1" applyAlignment="1"><alignment horizontal="right" vertical="center"/></xf>
            <xf numFmtId="4" fontId="9" fillId="3" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
            <xf numFmtId="0" fontId="2" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """;

    private static void AppendColumns(StringBuilder xml, IReadOnlyList<double> widths)
    {
        xml.Append("<cols>");
        for (var index = 0; index < widths.Count; index++)
        {
            xml.Append($"<col min=\"{index + 1}\" max=\"{index + 1}\" width=\"{widths[index].ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
        }

        xml.Append("</cols>");
    }

    private static void AppendExcelRow(StringBuilder xml, int rowIndex, IEnumerable<ExcelCell> cells, int height)
    {
        xml.Append($"<row r=\"{rowIndex}\" ht=\"{height}\" customHeight=\"1\">");
        var column = 1;
        foreach (var cell in cells)
        {
            var reference = $"{GetColumnName(column++)}{rowIndex}";
            xml.Append($"<c r=\"{reference}\" s=\"{cell.Style}\"");
            if (cell.Kind == ExcelCellKind.Number)
            {
                xml.Append($"><v>{cell.Value}</v></c>");
            }
            else
            {
                var value = EscapeXml(PreventFormula(cell.Value));
                var preserveSpace = value.StartsWith(' ') || value.EndsWith(' ') ? " xml:space=\"preserve\"" : string.Empty;
                xml.Append($" t=\"inlineStr\"><is><t{preserveSpace}>{value}</t></is></c>");
            }
        }

        xml.Append("</row>");
    }

    private static void AppendCsvRow(StringBuilder csv, IEnumerable<string> values) => csv.AppendLine(string.Join(',', values.Select(EscapeCsv)));

    private static string EscapeCsv(string value) => $"\"{PreventFormula(value).Replace("\"", "\"\"")}\"";

    private static IEnumerable<string> GetSolicitudValues(ReporteSolicitudDetalleDto item) =>
    [
        item.SolicitudId.ToString(CultureInfo.InvariantCulture), item.Empleado, item.Legajo, item.Sector,
        item.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), $"{item.HoraEntrada:HH\\:mm} - {item.HoraSalida:HH\\:mm}",
        (item.CantidadMinutosReal ?? item.CantidadMinutos).ToString(CultureInfo.InvariantCulture), TipoCompensacionLabel(item.TipoCompensacion),
        EstadoSolicitudLabel(item.Estado), EstadoAprobacionLabel(item.EstadoAprobacionJefeSector), EstadoAprobacionLabel(item.EstadoAprobacionRrhh),
        item.Cumplida ? "Sí" : "No", item.Liquidada ? "Sí" : "No", item.JefeAprobador ?? string.Empty, item.UsuarioRrhhAprobador ?? string.Empty
    ];

    private static string CreateFilterDescription(ReporteFiltro filtro)
    {
        var filters = new List<string>();
        if (filtro.SectorId.HasValue) filters.Add($"Sector: {filtro.SectorId.Value}");
        if (filtro.EmpleadoId.HasValue) filters.Add($"Empleado: {filtro.EmpleadoId.Value}");
        if (!string.IsNullOrWhiteSpace(filtro.Legajo)) filters.Add($"Legajo: {filtro.Legajo.Trim()}");
        if (filtro.TipoCompensacion.HasValue) filters.Add($"Tipo: {TipoCompensacionLabel(filtro.TipoCompensacion.Value)}");
        if (filtro.EstadoSolicitud.HasValue) filters.Add($"Estado: {EstadoSolicitudLabel(filtro.EstadoSolicitud.Value)}");
        if (filtro.Cumplidas.HasValue) filters.Add(filtro.Cumplidas.Value ? "Cumplidas" : "No cumplidas");
        if (filtro.Liquidadas.HasValue) filters.Add(filtro.Liquidadas.Value ? "Liquidadas" : "No liquidadas");
        return $"Filtros aplicados: {(filters.Count == 0 ? "Todos" : string.Join(" · ", filters))}";
    }

    private static string CreatePeriodDescription(ReporteFiltro filtro)
    {
        if (filtro.FechaDesde.HasValue || filtro.FechaHasta.HasValue)
        {
            var desde = filtro.FechaDesde?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "Inicio";
            var hasta = filtro.FechaHasta?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "Actualidad";
            return $"Período: {desde} - {hasta}";
        }

        if (filtro.Anio.HasValue && filtro.Mes.HasValue) return $"Período: {filtro.Mes:00}/{filtro.Anio}";
        if (filtro.Anio.HasValue) return $"Período: Año {filtro.Anio}";
        return "Período: Todos los registros";
    }

    private static string TipoCompensacionLabel(TipoCompensacionHoraExtra tipo) => tipo == TipoCompensacionHoraExtra.Paga ? "Paga" : "Compensatoria";

    private static string EstadoSolicitudLabel(EstadoSolicitudHoraExtra estado) => estado switch
    {
        EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector => "Pendiente jefe",
        EstadoSolicitudHoraExtra.PendienteAprobacionRrhh => "Pendiente RR. HH.",
        EstadoSolicitudHoraExtra.Aprobada => "Aprobada",
        EstadoSolicitudHoraExtra.Rechazada => "Rechazada",
        EstadoSolicitudHoraExtra.Cancelada => "Cancelada",
        EstadoSolicitudHoraExtra.Cumplida => "Cumplida",
        _ => estado.ToString()
    };

    private static string EstadoAprobacionLabel<T>(T estado) where T : struct, Enum => estado.ToString() switch
    {
        "Pendiente" => "Pendiente", "Aprobada" => "Aprobada", "Rechazada" => "Rechazada", _ => estado.ToString()
    };

    private static int TipoCompensacionStyle(TipoCompensacionHoraExtra tipo) => tipo == TipoCompensacionHoraExtra.Paga ? StyleGreen : StylePurple;

    private static int EstadoSolicitudStyle(EstadoSolicitudHoraExtra estado) => estado switch
    {
        EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector => StyleYellow,
        EstadoSolicitudHoraExtra.PendienteAprobacionRrhh => StyleOrange,
        EstadoSolicitudHoraExtra.Aprobada => StyleBlue,
        EstadoSolicitudHoraExtra.Rechazada => StyleRed,
        EstadoSolicitudHoraExtra.Cancelada => StyleGray,
        EstadoSolicitudHoraExtra.Cumplida => StyleGreen,
        _ => StyleText
    };

    private static int EstadoAprobacionStyle<T>(T estado) where T : struct, Enum => estado.ToString() switch
    {
        "Pendiente" => StyleYellow, "Aprobada" => StyleGreen, "Rechazada" => StyleRed, _ => StyleText
    };

    private static string Percentage(int value, int total) => total == 0 ? "0,0%" : $"{value * 100m / total:0,0}%";

    private static double ToHours(int minutes) => minutes / 60d;

    private static ExcelRow Row(params ExcelCell[] cells) => new(cells);

    private static string GetColumnName(int index)
    {
        var value = string.Empty;
        while (index > 0)
        {
            index--;
            value = (char)('A' + (index % 26)) + value;
            index /= 26;
        }

        return value;
    }

    private static string PreventFormula(string value) => value.Length > 0 && value[0] is '=' or '+' or '-' or '@' ? "'" + value : value;

    private static string EscapeXml(string value)
    {
        var sanitized = new string(value.Where(XmlConvert.IsXmlChar).ToArray());
        return sanitized.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
    }

    private static void WriteEntry(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(content);
    }

    private sealed record WorksheetDefinition(
        string Name,
        string Title,
        string TableName,
        IReadOnlyList<string> Headers,
        IReadOnlyList<double> Widths,
        IReadOnlyList<ExcelRow> Rows,
        int? TableId = null,
        bool IsDashboard = false,
        int TableHeaderRow = HeaderRow);

    private sealed record DashboardCard(string Title, ExcelCell Value, string Subtitle);

    private sealed record ChartPoint(string Label, double Value);

    private sealed record ExcelRow(IReadOnlyList<ExcelCell> Cells);

    private enum ExcelCellKind { InlineString, Number }

    private sealed record ExcelCell(string Value, ExcelCellKind Kind, int Style)
    {
        public static ExcelCell Text(string? value, int style = StyleText) => new(value ?? string.Empty, ExcelCellKind.InlineString, style);
        public static ExcelCell Number(int value, int style = StyleNumber) => new(value.ToString(CultureInfo.InvariantCulture), ExcelCellKind.Number, style);
        public static ExcelCell Hours(int minutes, int style = StyleHours) => new((minutes / 60m).ToString(CultureInfo.InvariantCulture), ExcelCellKind.Number, style);
        public static ExcelCell Date(DateOnly value) => new(value.ToDateTime(TimeOnly.MinValue).ToOADate().ToString(CultureInfo.InvariantCulture), ExcelCellKind.Number, StyleDate);
        public static ExcelCell DateTime(DateTime value) => new(value.ToOADate().ToString(CultureInfo.InvariantCulture), ExcelCellKind.Number, StyleDateTime);
    }

    private static class Cell
    {
        public static ExcelCell Text(string? value, int style = StyleText) => ExcelCell.Text(value, style);
        public static ExcelCell Number(int value, int style = StyleNumber) => ExcelCell.Number(value, style);
        public static ExcelCell Hours(int minutes, int style = StyleHours) => ExcelCell.Hours(minutes, style);
        public static ExcelCell Date(DateOnly value) => ExcelCell.Date(value);
        public static ExcelCell DateTime(DateTime value) => ExcelCell.DateTime(value);
    }
}
