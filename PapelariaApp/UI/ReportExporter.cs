using System.Data;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace PapelariaApp.UI;

internal static class ReportExporter
{
    private static readonly XNamespace Spreadsheet =
        "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace ContentTypes =
        "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly XNamespace PackageRelationships =
        "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace OfficeRelationships =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static void ExportExcel(DataTable table, string path)
    {
        using var file = File.Create(path);
        using var archive = new ZipArchive(file, ZipArchiveMode.Create);

        WriteXml(archive, "[Content_Types].xml", new XDocument(
            new XElement(ContentTypes + "Types",
                new XElement(ContentTypes + "Default", new XAttribute("Extension", "rels"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(ContentTypes + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                new XElement(ContentTypes + "Override", new XAttribute("PartName", "/xl/workbook.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                new XElement(ContentTypes + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"),
                    new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))));

        WriteXml(archive, "_rels/.rels", new XDocument(
            new XElement(PackageRelationships + "Relationships",
                new XElement(PackageRelationships + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                    new XAttribute("Target", "xl/workbook.xml")))));

        WriteXml(archive, "xl/workbook.xml", new XDocument(
            new XElement(Spreadsheet + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", OfficeRelationships),
                new XElement(Spreadsheet + "sheets",
                    new XElement(Spreadsheet + "sheet",
                        new XAttribute("name", "Vendas"),
                        new XAttribute("sheetId", "1"),
                        new XAttribute(OfficeRelationships + "id", "rId1"))))));

        WriteXml(archive, "xl/_rels/workbook.xml.rels", new XDocument(
            new XElement(PackageRelationships + "Relationships",
                new XElement(PackageRelationships + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                    new XAttribute("Target", "worksheets/sheet1.xml")))));

        WriteXml(archive, "xl/worksheets/sheet1.xml", CreateWorksheet(table));
    }

    public static void ExportPdf(DataTable table, string path, DateTime from, DateTime through)
    {
        var total = table.Columns.Contains("Total")
            ? table.Rows.Cast<DataRow>().Sum(row => Convert.ToDecimal(row["Total"]))
            : 0m;
        const int rowsPerPage = 20;
        var pageCount = Math.Max(1, (table.Rows.Count + rowsPerPage - 1) / rowsPerPage);
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            string.Empty,
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
        };
        var pageReferences = Enumerable.Range(0, pageCount)
            .Select(index => $"{5 + index * 2} 0 R");
        objects[1] = $"<< /Type /Pages /Kids [{string.Join(" ", pageReferences)}] /Count {pageCount} >>";

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var content = BuildPdfPage(table, from, through, total, pageIndex, pageCount, rowsPerPage);
            var pageObject = 5 + pageIndex * 2;
            var streamLength = Encoding.ASCII.GetByteCount(content);
            objects.Add(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 842 595] " +
                $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {pageObject + 1} 0 R >>");
            objects.Add($"<< /Length {streamLength} >>\nstream\n{content}endstream");
        }

        var output = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(output.ToString()));
            output.Append(index + 1).Append(" 0 obj\n")
                .Append(objects[index]).Append("\nendobj\n");
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(output.ToString());
        output.Append("xref\n0 ").Append(objects.Count + 1).Append("\n")
            .Append("0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1))
            output.Append(offset.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        output.Append("trailer\n<< /Size ").Append(objects.Count + 1)
            .Append(" /Root 1 0 R >>\nstartxref\n").Append(xrefOffset).Append("\n%%EOF\n");
        File.WriteAllBytes(path, Encoding.ASCII.GetBytes(output.ToString()));
    }

    private static XDocument CreateWorksheet(DataTable table)
    {
        var sheetData = new XElement(Spreadsheet + "sheetData");
        var headers = new XElement(Spreadsheet + "row", new XAttribute("r", 1));
        for (var column = 0; column < table.Columns.Count; column++)
            headers.Add(CreateTextCell(CellReference(column, 1), table.Columns[column].ColumnName));
        sheetData.Add(headers);

        for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            var rowNumber = rowIndex + 2;
            var rowElement = new XElement(Spreadsheet + "row", new XAttribute("r", rowNumber));
            for (var column = 0; column < table.Columns.Count; column++)
            {
                var value = table.Rows[rowIndex][column];
                if (value is DBNull)
                    continue;

                var reference = CellReference(column, rowNumber);
                if (value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal)
                {
                    rowElement.Add(new XElement(Spreadsheet + "c", new XAttribute("r", reference),
                        new XElement(Spreadsheet + "v", Convert.ToString(value, CultureInfo.InvariantCulture))));
                }
                else
                {
                    var text = value is DateTime date
                        ? date.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("pt-BR"))
                        : Convert.ToString(value, CultureInfo.GetCultureInfo("pt-BR")) ?? string.Empty;
                    rowElement.Add(CreateTextCell(reference, text));
                }
            }
            sheetData.Add(rowElement);
        }

        var worksheet = new XElement(Spreadsheet + "worksheet",
            new XElement(Spreadsheet + "sheetViews",
                new XElement(Spreadsheet + "sheetView", new XAttribute("workbookViewId", 0))),
            new XElement(Spreadsheet + "sheetFormatPr", new XAttribute("defaultRowHeight", 18)),
            sheetData);
        return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), worksheet);
    }

    private static XElement CreateTextCell(string reference, string value) =>
        new(Spreadsheet + "c",
            new XAttribute("r", reference),
            new XAttribute("t", "inlineStr"),
            new XElement(Spreadsheet + "is",
                new XElement(Spreadsheet + "t",
                    new XAttribute(XNamespace.Xml + "space", "preserve"), value)));

    private static string CellReference(int column, int row)
    {
        var name = string.Empty;
        for (var value = column + 1; value > 0; value = (value - 1) / 26)
            name = (char)('A' + (value - 1) % 26) + name;
        return name + row.ToString(CultureInfo.InvariantCulture);
    }

    private static void WriteXml(ZipArchive archive, string entryName, XDocument document)
    {
        var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        document.Save(writer);
    }

    private static string BuildPdfPage(
        DataTable table, DateTime from, DateTime through, decimal total,
        int pageIndex, int pageCount, int rowsPerPage)
    {
        var content = new StringBuilder();
        AddPdfText(content, 38, 560, 17, "RELATÓRIO DE VENDAS", bold: true);
        AddPdfText(content, 38, 541, 9,
            $"Período: {from:dd/MM/yyyy} a {through:dd/MM/yyyy}    Total: R$ {total:N2}");
        AddPdfText(content, 38, 518, 8,
            $"{Pad("Venda", 8)} | {Pad("Data", 16)} | {Pad("Cliente", 24)} | {Pad("Vendedor", 20)} | {Pad("Total", 12)} | Itens",
            bold: true);
        content.Append("q 0.78 G 38 512 m 804 512 l S Q\n");

        var firstRow = pageIndex * rowsPerPage;
        var lastRow = Math.Min(firstRow + rowsPerPage, table.Rows.Count);
        var y = 496;
        for (var rowIndex = firstRow; rowIndex < lastRow; rowIndex++)
        {
            var row = table.Rows[rowIndex];
            var sale = CellText(row, "Venda");
            var date = CellText(row, "Data");
            var customer = CellText(row, "Cliente");
            var seller = CellText(row, "Vendedor");
            var amount = row.Table.Columns.Contains("Total") && row["Total"] is decimal totalAmount
                ? totalAmount.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"))
                : CellText(row, "Total");
            var items = CellText(row, "Itens");
            var line = $"{Pad(sale, 8)} | {Pad(date, 16)} | {Pad(customer, 24)} | {Pad(seller, 20)} | {Pad(amount, 12)} | {items}";
            AddPdfText(content, 38, y, 7.5, line);
            var description = table.Columns.Contains("Descricao")
                ? CellText(row, "Descricao")
                : table.Columns.Contains("Descrição")
                    ? CellText(row, "Descrição")
                    : string.Empty;
            if (!string.IsNullOrWhiteSpace(description))
            {
                AddPdfText(content, 38, y - 7, 7,
                    $"Descrição: {Truncate(description, 118)}");
            }
            y -= 16;
        }

        AddPdfText(content, 740, 24, 8, $"Página {pageIndex + 1} de {pageCount}");
        return content.ToString();
    }

    private static string CellText(DataRow row, string columnName)
    {
        if (!row.Table.Columns.Contains(columnName) || row[columnName] is DBNull)
            return string.Empty;
        var value = row[columnName];
        if (value is DateTime date)
            return date.ToString("dd/MM/yy HH:mm", CultureInfo.GetCultureInfo("pt-BR"));
        return Convert.ToString(value, CultureInfo.GetCultureInfo("pt-BR")) ?? string.Empty;
    }

    private static string Pad(string value, int width)
    {
        var normalized = value.Replace('\r', ' ').Replace('\n', ' ');
        return normalized.Length > width
            ? normalized[..Math.Max(0, width - 2)] + ".."
            : normalized.PadRight(width);
    }

    private static string Truncate(string value, int width)
    {
        var normalized = value.Replace('\r', ' ').Replace('\n', ' ');
        return normalized.Length > width
            ? normalized[..(width - 2)].TrimEnd() + ".."
            : normalized;
    }

    private static void AddPdfText(StringBuilder content, int x, int y, double size, string value, bool bold = false)
    {
        var font = bold ? "F2" : "F1";
        content.Append("BT /").Append(font).Append(' ')
            .Append(size.ToString("0.##", CultureInfo.InvariantCulture))
            .Append(" Tf ").Append(x).Append(' ').Append(y)
            .Append(" Td (").Append(EscapePdf(value)).Append(") Tj ET\n");
    }

    private static string EscapePdf(string value)
    {
        var bytes = Encoding.Latin1.GetBytes(value);
        var escaped = new StringBuilder(bytes.Length);
        foreach (var item in bytes)
        {
            if (item is (byte)'(' or (byte)')' or (byte)'\\')
                escaped.Append('\\').Append((char)item);
            else if (item < 32 || item > 126)
                escaped.Append('\\').Append(Convert.ToString(item, 8).PadLeft(3, '0'));
            else
                escaped.Append((char)item);
        }
        return escaped.ToString();
    }
}
