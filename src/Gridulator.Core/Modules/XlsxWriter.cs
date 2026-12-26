// Ported from Tabulator (MIT) src/js/modules/Download/defaults/downloaders/xlsx.js (the sheet layout: header rows,
// merges for spanning cells, objects as JSON). Upstream hands the rows to SheetJS; Gridulator writes the file itself.
using System.Globalization;
using System.IO.Compression;
using System.Text;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Writes a one-sheet .xlsx (Office Open XML SpreadsheetML) file without another library.</summary>
internal static class XlsxWriter
{
    private const int StyleDate = 1;
    private const int StyleDateTime = 2;
    private const int StyleTime = 3;
    private static readonly DateTime Epoch = new(1899, 12, 30);

    public static void CheckSheetName(string sheetName)
    {
        if (sheetName is null) throw new ArgumentNullException(nameof(sheetName));
        if (sheetName.Length is 0 or > 31 || sheetName.IndexOfAny(new[] { ':', '\\', '/', '?', '*', '[', ']' }) >= 0)
        {
            throw new ArgumentException("A sheet name must be 1 to 31 characters long and must not contain : \\ / ? * [ ]", nameof(sheetName));
        }
    }

    public static void Write(Stream output, IReadOnlyList<ExportRow> rows, string sheetName)
    {
        using var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true);
        Add(zip, "[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "</Types>");
        Add(zip, "_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>");
        Add(zip, "xl/workbook.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">" +
            "<sheets><sheet name=\"" + Escape(sheetName) + "\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        Add(zip, "xl/_rels/workbook.xml.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
            "</Relationships>");
        // Styles: 0 general, 1 date (numFmt 14), 2 date and time (22), 3 time (21).
        Add(zip, "xl/styles.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<fonts count=\"1\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts>" +
            "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"4\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"22\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "<xf numFmtId=\"21\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/>" +
            "</cellXfs>" +
            "<cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles>" +
            "</styleSheet>");
        Add(zip, "xl/worksheets/sheet1.xml", Sheet(rows));
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    private static string Sheet(IReadOnlyList<ExportRow> rows)
    {
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>")
            .Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
        var width = rows.Count == 0 ? 0 : rows.Max(r => r.Cells.Count);
        if (rows.Count > 0 && width > 0)
        {
            sb.Append("<dimension ref=\"A1:").Append(Ref(width - 1, rows.Count - 1)).Append("\"/>");
        }

        // Column widths from the table (Excel measures in characters of about 7 pixels).
        var widths = new double?[width];
        foreach (var row in rows)
        {
            for (var i = 0; i < row.Cells.Count; i++)
            {
                if (row.Cells[i] is { ColumnSpan: 1, Column: { } c } && widths[i] is null) widths[i] = c.Width;
            }
        }

        if (widths.Any(w => w > 0))
        {
            sb.Append("<cols>");
            for (var i = 0; i < width; i++)
            {
                if (widths[i] is not > 0) continue;
                var chars = Math.Round(Math.Min(255, widths[i]!.Value / 7), 2);
                sb.Append("<col min=\"").Append(I(i + 1)).Append("\" max=\"").Append(I(i + 1))
                    .Append("\" width=\"").Append(chars.ToString(CultureInfo.InvariantCulture)).Append("\" customWidth=\"1\"/>");
            }

            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");
        var merges = new List<string>();
        for (var r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            sb.Append("<row r=\"").Append(I(r + 1)).Append("\">");
            for (var c = 0; c < row.Cells.Count; c++)
            {
                if (row.Cells[c] is not { } cell) continue;
                if (cell.ColumnSpan > 1 || cell.RowSpan > 1)
                {
                    merges.Add(Ref(c, r) + ":" + Ref(c + Math.Max(1, cell.ColumnSpan) - 1, r + Math.Max(1, cell.RowSpan) - 1));
                }

                AppendCell(sb, Ref(c, r), cell.Value);
            }

            sb.Append("</row>");
        }

        sb.Append("</sheetData>");
        if (merges.Count > 0)
        {
            sb.Append("<mergeCells count=\"").Append(I(merges.Count)).Append("\">");
            foreach (var m in merges) sb.Append("<mergeCell ref=\"").Append(m).Append("\"/>");
            sb.Append("</mergeCells>");
        }

        sb.Append("</worksheet>");
        return sb.ToString();
    }

    private static void AppendCell(StringBuilder sb, string reference, object? value)
    {
        switch (value)
        {
            case null:
                return;
            case bool b:
                sb.Append("<c r=\"").Append(reference).Append("\" t=\"b\"><v>").Append(b ? '1' : '0').Append("</v></c>");
                return;
            case DateTime dt:
                AppendDate(sb, reference, dt, dt.TimeOfDay == TimeSpan.Zero ? StyleDate : StyleDateTime);
                return;
            case DateTimeOffset dto:
                AppendDate(sb, reference, dto.DateTime, dto.TimeOfDay == TimeSpan.Zero ? StyleDate : StyleDateTime);
                return;
            case TimeSpan ts when ts >= TimeSpan.Zero:
                AppendNumber(sb, reference, ts.TotalDays.ToString("R", CultureInfo.InvariantCulture), StyleTime);
                return;
#if NET
            case DateOnly d:
                AppendDate(sb, reference, d.ToDateTime(TimeOnly.MinValue), StyleDate);
                return;
            case TimeOnly t:
                AppendNumber(sb, reference, t.ToTimeSpan().TotalDays.ToString("R", CultureInfo.InvariantCulture), StyleTime);
                return;
#endif
            case double d when double.IsNaN(d) || double.IsInfinity(d):
                AppendText(sb, reference, JsValue.ToDisplayString(d));
                return;
            case float f when float.IsNaN(f) || float.IsInfinity(f):
                AppendText(sb, reference, JsValue.ToDisplayString(f));
                return;
            case double or float or decimal or sbyte or byte or short or ushort or int or uint or long or ulong:
            {
                var text = value is double dv ? dv.ToString("R", CultureInfo.InvariantCulture)
                    : value is float fv ? fv.ToString("R", CultureInfo.InvariantCulture)
                    : Convert.ToString(value, CultureInfo.InvariantCulture)!;
                AppendNumber(sb, reference, text, null);
                return;
            }

            default:
                AppendText(sb, reference, ExportModule.ValueText(value));
                return;
        }
    }

    private static void AppendDate(StringBuilder sb, string reference, DateTime dt, int style)
    {
        // Excel cannot show dates before 1900; write them as text.
        if (dt < new DateTime(1900, 3, 1))
        {
            AppendText(sb, reference, ExportModule.ValueText(dt));
            return;
        }

        var serial = (dt - Epoch).TotalDays;
        AppendNumber(sb, reference, serial.ToString("R", CultureInfo.InvariantCulture), style);
    }

    private static void AppendNumber(StringBuilder sb, string reference, string number, int? style)
    {
        sb.Append("<c r=\"").Append(reference).Append('"');
        if (style is { } s) sb.Append(" s=\"").Append(I(s)).Append('"');
        sb.Append("><v>").Append(number).Append("</v></c>");
    }

    private static void AppendText(StringBuilder sb, string reference, string text)
    {
        if (text.Length == 0) return;
        sb.Append("<c r=\"").Append(reference).Append("\" t=\"inlineStr\"><is><t xml:space=\"preserve\">")
            .Append(Escape(text)).Append("</t></is></c>");
    }

    private static string I(int i) => i.ToString(CultureInfo.InvariantCulture);

    /// <summary>A1-style reference for a zero-based column and row.</summary>
    internal static string Ref(int column, int row)
    {
        var name = string.Empty;
        for (var n = column + 1; n > 0; n = (n - 1) / 26) name = (char)('A' + ((n - 1) % 26)) + name;
        return name + I(row + 1);
    }

    // XML-escapes text and drops characters XML 1.0 cannot hold (control characters other than tab, CR and LF, and
    // unpaired surrogates).
    private static string Escape(string s)
    {
        var sb = new StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            switch (c)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                default:
                    if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1]))
                    {
                        sb.Append(c).Append(s[++i]);
                    }
                    else if (char.IsSurrogate(c) || (c < 0x20 && c is not '\t' and not '\n' and not '\r') || c is '\uFFFE' or '\uFFFF')
                    {
                        // dropped
                    }
                    else
                    {
                        sb.Append(c);
                    }

                    break;
            }
        }

        return sb.ToString();
    }
}
