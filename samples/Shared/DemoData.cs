// Shared by the WinForms, WPF and Avalonia samples (linked into each project).
using System.Globalization;
using System.IO;
using System.Text;
using Gridulator;
using Gridulator.Data;

namespace Gridulator.Samples;

/// <summary>Demo table configuration, modelled on the examples on tabulator.info.</summary>
public static class DemoData
{
    private static readonly string[] FirstNames =
    {
        "Oli", "Mary", "Christine", "Brendon", "Margret", "Frank", "Emily", "James", "Sakura", "Haruto",
        "Yui", "Ren", "Liam", "Olivia", "Noah", "Ava", "Lucas", "Mia", "Ethan", "Sophia",
    };

    private static readonly string[] LastNames =
    {
        "Bob", "May", "Lobowski", "Philips", "Marmajuke", "Harris", "Clarke", "Newman", "Tanaka", "Sato",
        "Suzuki", "Ito", "Watanabe", "Smith", "Jones", "Brown", "Wilson", "Taylor", "Moore", "White",
    };

    private static readonly string[] Colors = { "red", "green", "blue", "orange", "purple", "yellow", "pink", "teal" };

    // Small round pictures for the "image" formatter, as data: URIs so the sample needs no files and no network.
    private static readonly string[] Avatars =
        new[] { 0xe74c3c, 0x3498db, 0x2ecc71, 0xf39c12, 0x9b59b6, 0x1abc9c }.Select(c => "data:image/png;base64," + Convert.ToBase64String(CirclePng(24, c))).ToArray();

    /// <summary>Encodes a <paramref name="size"/> x <paramref name="size"/> PNG of a filled circle (anti-aliased edge).</summary>
    private static byte[] CirclePng(int size, int rgb)
    {
        var raw = new byte[size * ((size * 4) + 1)];
        var r = size / 2.0;
        for (var y = 0; y < size; y++)
        {
            var o = y * ((size * 4) + 1); // each scanline starts with filter type 0
            for (var x = 0; x < size; x++)
            {
                var d = Math.Sqrt(Math.Pow(x + 0.5 - r, 2) + Math.Pow(y + 0.5 - r, 2));
                var alpha = Math.Max(0, Math.Min(1, r - d));
                var p = o + 1 + (x * 4);
                raw[p] = (byte)(rgb >> 16);
                raw[p + 1] = (byte)(rgb >> 8);
                raw[p + 2] = (byte)rgb;
                raw[p + 3] = (byte)Math.Round(alpha * 255);
            }
        }

        using var png = new System.IO.MemoryStream();
        png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, 0, 8);
        var header = new byte[13];
        WriteInt(header, 0, size);
        WriteInt(header, 4, size);
        header[8] = 8; // bit depth
        header[9] = 6; // RGBA
        Chunk(png, "IHDR", header);
        Chunk(png, "IDAT", Zlib(raw));
        Chunk(png, "IEND", Array.Empty<byte>());
        return png.ToArray();
    }

    private static byte[] Zlib(byte[] data)
    {
        using var output = new System.IO.MemoryStream();
        output.WriteByte(0x78);
        output.WriteByte(0x9C);
        using (var deflate = new System.IO.Compression.DeflateStream(output, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(data, 0, data.Length);
        }

        uint a = 1, b = 0; // Adler-32
        foreach (var d in data)
        {
            a = (a + d) % 65521;
            b = (b + a) % 65521;
        }

        var adler = new byte[4];
        WriteInt(adler, 0, (int)((b << 16) | a));
        output.Write(adler, 0, 4);
        return output.ToArray();
    }

    private static void Chunk(System.IO.Stream png, string type, byte[] data)
    {
        var length = new byte[4];
        WriteInt(length, 0, data.Length);
        png.Write(length, 0, 4);
        var body = System.Text.Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        png.Write(body, 0, body.Length);
        var crc = new byte[4];
        WriteInt(crc, 0, (int)Crc32(body));
        png.Write(crc, 0, 4);
    }

    private static uint Crc32(byte[] data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var d in data)
        {
            crc ^= d;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320u ^ (crc >> 1) : crc >> 1;
        }

        return ~crc;
    }

    private static void WriteInt(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    // Notes of different lengths for the "textarea" formatter: long ones wrap and make their row taller.
    private static readonly string[] Notes =
    {
        "",
        "Prefers email.",
        "Joined the team in spring. Works on the reporting tools and the monthly figures, and helps new members get started.",
        "Remote.",
        "Line one of a note.\nLine two, after a line break.\nLine three.",
    };

    /// <summary>Creates <paramref name="count"/> deterministic demo rows.</summary>
    public static List<Dictionary<string, object?>> CreateRows(int count = 1000)
    {
        var random = new Random(42);
        var rows = new List<Dictionary<string, object?>>(count);
        for (var i = 1; i <= count; i++)
        {
            var dob = new DateTime(1950, 1, 1).AddDays(random.Next(0, 365 * 55));
            rows.Add(new Dictionary<string, object?>
            {
                ["id"] = i,
                ["name"] = FirstNames[random.Next(FirstNames.Length)] + " " + LastNames[random.Next(LastNames.Length)],
                ["progress"] = random.Next(0, 101),
                ["gender"] = random.Next(2) == 0 ? "male" : "female",
                ["rating"] = random.Next(0, 6),
                ["col"] = Colors[random.Next(Colors.Length)],
                ["dob"] = dob.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture),
                ["car"] = random.Next(3) != 0,
                ["salary"] = Math.Round(20000 + (random.NextDouble() * 80000), 2),
                ["avatar"] = Avatars[i % Avatars.Length],
                ["notes"] = Notes[i % Notes.Length],
            });
        }

        return rows;
    }

    /// <summary>A new row for the "Add row" and "Add to collection" buttons.</summary>
    public static Dictionary<string, object?> NewPerson(int id) => new()
    {
        ["id"] = id, ["name"] = "New person", ["progress"] = 0, ["rating"] = 0, ["car"] = false,
    };

    /// <summary>Creates the demo table options.</summary>
    public static TableOptions CreateOptions(int rowCount = 1000)
    {
        return new TableOptions
        {
            Data = CreateRows(rowCount),
            Layout = LayoutMode.FitColumns,
            Placeholder = "No Data Available",
            SelectableRows = true,
            SelectableRowsRangeMode = "click",
            History = true,
            Clipboard = true,
            MovableColumns = true,
            PaginationSize = 20,
            PaginationCounter = "rows",
            PaginationSizeSelector = new List<int> { 10, 20, 50, 100, 0 }, // 0 = "All"
            RowContextMenu = CreateRowMenu(),
            InitialSort = new List<SortSpec> { new("name", SortDirection.Asc) },

            // CSV holds only text: turn "true"/"false" and numbers back into values when importing.
            ImportValueTransform = (value, row) => ImportValue(value),
            Columns = new List<ColumnDefinition>
            {
                new() { Formatter = "rowSelection", Width = 40, HozAlign = HorizontalAlign.Center, HeaderSort = false, Frozen = true, Resizable = false },
                new("Name", "name")
                {
                    HeaderMenu = HeaderMenu, Width = 180, Frozen = true, Editor = "input", HeaderFilter = "input", Tooltip = ColumnDefinition.ValueTooltip,
                    Validators = new List<string> { "required" },
                },
                new("Avatar", "avatar")
                {
                    // The "image" formatter: the value is a path or URL (here a data: URI). Not exported to CSV.
                    // height 16 keeps the 24 px pictures within the normal row height (taller images make rows grow).
                    HeaderMenu = HeaderMenu, Formatter = "image", FormatterParams = new ParamBag().With("height", 16),
                    HozAlign = HorizontalAlign.Center, Width = 70, HeaderSort = false, Download = false,
                },
                new("Notes", "notes")
                {
                    // The "textarea" formatter wraps the text; the row grows to fit it (no RowHeight is set).
                    // Hidden at first: the "Show notes" toggle shows it.
                    HeaderMenu = HeaderMenu, Formatter = "textarea", Editor = "textarea", Width = 220, Visible = false, HeaderSort = false,
                },
                new("Progress", "progress")
                {
                    HeaderMenu = HeaderMenu, Formatter = "progress", Sorter = "number", Editor = "progress", HozAlign = HorizontalAlign.Left,
                    FormatterParams = new ParamBag().With("color", new[] { "#e74c3c", "#f39c12", "#2ecc71" }),
                    Validators = new List<string> { "min:0", "max:100" },
                    BottomCalc = "avg",
                },
                new("Gender", "gender")
                {
                    HeaderMenu = HeaderMenu, Editor = "list", HeaderFilter = "list",
                    EditorParams = new ParamBag().With("values", new[] { "male", "female" }),
                },
                new("Rating", "rating")
                {
                    HeaderMenu = HeaderMenu, Formatter = "star", HozAlign = HorizontalAlign.Center, Editor = "star", Width = 110, HeaderTooltip = "Rating out of 5",
                    Validators = new List<string> { "min:0", "max:5", "integer" },
                },
                new("Favourite Color", "col") { HeaderMenu = HeaderMenu, Editor = "input", HeaderFilter = "input" },
                new("Date Of Birth", "dob")
                {
                    HeaderMenu = HeaderMenu, Sorter = "date", HozAlign = HorizontalAlign.Center, Editor = "date",
                    SorterParams = new ParamBag().With("format", "dd/MM/yyyy"),
                    EditorParams = new ParamBag().With("format", "dd/MM/yyyy"),
                },
                new("Driver", "car")
                {
                    HeaderMenu = HeaderMenu, Formatter = "tickCross", Editor = "tickCross", HeaderFilter = "tickCross",
                    HozAlign = HorizontalAlign.Center, Width = 80,
                },
                new("Salary", "salary")
                {
                    HeaderMenu = HeaderMenu, Formatter = "money", Sorter = "number", HozAlign = HorizontalAlign.Right, Editor = "number",
                    FormatterParams = new ParamBag().With("symbol", "$").With("thousand", ",").With("precision", 2),
                    BottomCalc = "sum",
                    BottomCalcParams = new ParamBag().With("precision", 2),

                    // Calc rows do not use Formatter (as upstream): format the total with the same money settings.
                    BottomCalcFormatter = "money",
                    BottomCalcFormatterParams = new ParamBag().With("symbol", "$").With("thousand", ",").With("precision", 2),
                },
            },
        };
    }

    private static readonly IList<GridMenuItem> HeaderMenu = new List<GridMenuItem>
    {
        new("Sort ascending", c => c.Table.Sort.SetSort(c.Column!.Field!, SortDirection.Asc)),
        new("Sort descending", c => c.Table.Sort.SetSort(c.Column!.Field!, SortDirection.Desc)),
        GridMenuItem.CreateSeparator(),
        new("Hide column", c => c.Column!.Hide()),
        new("Show all columns", c =>
        {
            foreach (var column in c.Table.GetColumns()) column.Show();
        })
        {
            DisabledFunction = c => c.Table.GetColumns().All(column => column.Visible),
        },
    };

    /// <summary>The right-click menu of the rows.</summary>
    private static IList<GridMenuItem> CreateRowMenu() => new List<GridMenuItem>
    {
        new() { LabelFunction = c => c.Row!.IsFrozen ? "Unfreeze row" : "Freeze row", Action = c => ToggleFrozen(c.Row!) },
        new() { LabelFunction = c => c.Row!.IsSelected ? "Deselect row" : "Select row", Action = c => c.Row!.ToggleSelect() },
        GridMenuItem.CreateSeparator(),
        new("Delete row", c => c.Row!.Delete()),
    };

    private static void ToggleFrozen(Row row)
    {
        if (row.IsFrozen) row.Unfreeze();
        else row.Freeze();
    }

    /// <summary>Freezes the first <paramref name="count"/> rows shown, or unfreezes all frozen rows.</summary>
    public static void SetTopRowsFrozen(GridTable table, bool frozen, int count = 3)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        foreach (var row in table.FrozenRows.Rows.ToList()) row.Unfreeze();
        if (frozen)
        {
            foreach (var row in table.GetRows(RowRange.Display).Take(count).ToList()) row.Freeze();
        }
    }

    /// <summary>Shows or hides the Notes column (wrapped text that makes rows taller).</summary>
    public static void SetNotesVisible(GridTable table, bool visible)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        var notes = table.GetColumn("notes");
        if (notes is null) return;
        if (visible) notes.Show();
        else notes.Hide();
    }

    /// <summary>Edits the Progress column with a slider ("range" editor) instead of dragging its bar ("progress" editor).</summary>
    public static void SetProgressSlider(GridTable table, bool slider)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        if (table.GetColumn("progress") is { } progress) progress.Definition.Editor = slider ? "range" : "progress";
    }

    /// <summary>File types for the "Export..." button's save dialog (WinForms/WPF filter syntax).</summary>
    public const string ExportFilter = "CSV|*.csv|Excel|*.xlsx|HTML|*.html|JSON Lines|*.jsonl";

    /// <summary>File types for the "Import..." button's open dialog (WinForms/WPF filter syntax).</summary>
    public const string ImportFilter = "CSV or JSON|*.csv;*.json|CSV|*.csv|JSON|*.json";

    /// <summary>Writes the table to <paramref name="stream"/> in the format of the file name's extension.</summary>
    public static void Export(GridTable table, Stream stream, string fileName)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        if (stream is null) throw new ArgumentNullException(nameof(stream));
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension == ".xlsx")
        {
            table.Export.WriteXlsx(stream, sheetName: "People");
            return;
        }

        var text = extension switch
        {
            ".html" => "<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"><title>People</title></head><body>\n"
                + table.Export.ToHtml() + "\n</body></html>\n",
            ".jsonl" => table.Export.ToJsonLines(),
            _ => table.Export.ToCsv(bom: true),
        };
        var bytes = new UTF8Encoding(false).GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    }

    /// <summary>Replaces the table's data with a CSV or JSON file's text. Returns false when it cannot be read.</summary>
    public static bool Import(GridTable table, string text, string fileName)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        var json = Path.GetExtension(fileName).Equals(".json", StringComparison.OrdinalIgnoreCase);
        return table.Import.Import(text, json ? "json" : "csv");
    }

    private static object? ImportValue(object? value)
    {
        if (value is not string s) return value;
        if (s == "true") return true;
        if (s == "false") return false;
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : s;
    }

    /// <summary>
    /// Switches between row selection (the demo's default) and selecting rectangular cell ranges: drag, Shift+click
    /// and Shift+arrows select a range, Ctrl+click adds one, Ctrl+C / Ctrl+V copy and paste it, Delete clears it.
    /// </summary>
    public static void SetCellRanges(GridTable table, bool on)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        table.Selection.DeselectAll();
        table.Options.SelectableRows = !on;
        table.Options.SelectableRange = on ? int.MaxValue : 0;
        table.Options.SelectableRangeClearCells = on;

        // Column headers select whole columns; a row number column selects whole rows (and its header every cell).
        table.Options.SelectableRangeColumns = on;
        table.Options.SelectableRangeRows = on;

        // The dot at the bottom right of the range: drag it to fill neighbouring cells.
        table.Options.SelectableRangeFill = on;
        table.Options.RowHeader = on
            ? new ColumnDefinition { Formatter = "rownum", HozAlign = HorizontalAlign.Center, HeaderSort = false, Resizable = false, Frozen = true, Width = 40 }
            : null;

        // The row header is made with the columns, so build them again.
        table.SetColumns(table.GetColumns(structured: true).Where(c => !c.IsRowHeader).Select(c => c.Definition).ToList());
        if (on) table.SelectRange.ResetRanges();
        table.Redraw();
    }

    /// <summary>Lets rows be reordered by dragging the handle (≡) column added on the left.</summary>
    public static void SetMovableRows(GridTable table, bool on)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        table.Options.MovableRows = on;
        var columns = table.GetColumns(structured: true).Where(c => !c.IsRowHeader && !c.Definition.RowHandle).Select(c => c.Definition).ToList();
        if (on)
        {
            // Rows are dragged by the cells of a column with RowHandle; the "handle" formatter draws the grip.
            columns.Insert(0, new ColumnDefinition { RowHandle = true, Formatter = "handle", HeaderSort = false, Resizable = false, Frozen = true, Width = 30 });
        }

        table.SetColumns(columns);
        table.Redraw();
    }

    /// <summary>
    /// Hides columns that do not fit the window (narrow it to see) and lists their values under each row; the (+)/(-)
    /// column on the left opens and closes a row's list.
    /// </summary>
    public static void SetResponsive(GridTable table, bool on)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        table.Options.ResponsiveLayout = on ? ResponsiveLayoutMode.Collapse : ResponsiveLayoutMode.None;
        var columns = table.GetColumns(structured: true)
            .Where(c => !c.IsRowHeader && c.Definition.Formatter != "responsiveCollapse")
            .Select(c => c.Definition)
            .ToList();
        if (on)
        {
            // Responsive = 0: never hidden itself. It shows only while columns are hidden.
            columns.Insert(0, new ColumnDefinition { Formatter = "responsiveCollapse", HeaderSort = false, Resizable = false, Responsive = 0, Width = 30 });
        }

        table.SetColumns(columns);
        table.Redraw();
    }

    /// <summary>Turns on cell ranges and selects two of them (used for screenshots).</summary>
    public static void ShowRangeExample(GridTable table)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        SetCellRanges(table, true);
        var rows = table.GetRows(RowRange.Display);
        var columns = table.GetColumns().Where(c => c.Visible && !c.IsRowHeader).ToList();
        table.SelectRange.ResetRanges().SetBounds(rows[1].GetCell(columns[2]), rows[4].GetCell(columns[4]));
        table.SelectRange.AddRange(rows[6].GetCell(columns[3]), rows[7].GetCell(columns[3]));
    }

    /// <summary>Switches between the demo layout (fit the columns to the width) and <see cref="LayoutMode.FitDataTable"/>.</summary>
    public static void SetFitDataTable(GridTable table, bool on)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        table.Options.Layout = on ? LayoutMode.FitDataTable : LayoutMode.FitColumns;
        table.Redraw(force: true);
    }

    /// <summary>
    /// Text for the status bar: the row count, the number of items in the bound collection, the selection, the
    /// focused cell and the last clicked row.
    /// </summary>
    public static string Describe(GridTable table, Row? clicked, Cell? focused, System.Collections.IList? source = null)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        var text = $"{table.GetDataCount(activeOnly: true)} of {table.GetDataCount()} rows, {table.Selection.SelectedRows.Count} selected";
        text += source is null ? " | Collection: none" : $" | Collection: {source.Count} items";
        if (focused is not null) text += $" | Focus: {focused.Column.Title} of row {focused.Row.GetValue("id")}";
        if (table.SelectRange.IsEnabled && table.SelectRange.ActiveRange is { } range)
        {
            var count = table.SelectRange.Ranges.Count;
            text += $" | Range: {range.Bottom - range.Top + 1} x {range.Right - range.Left + 1} cells" + (count > 1 ? $" ({count} ranges)" : "");
        }

        if (clicked is not null) text += $" | Clicked: {clicked.GetValue("name")}";
        return text;
    }

    /// <summary>Text for the status bar after a double-click on a cell.</summary>
    public static string DescribeDoubleClick(Cell cell)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        return $"Double-clicked {cell.Column.Title} of row {cell.Row.GetValue("id")}: {cell.Value}";
    }

    /// <summary>A small organisation chart for the data tree demo (<c>dataTree</c>).</summary>
    public static TableOptions CreateTreeOptions()
    {
        Dictionary<string, object?> Node(string name, string role, int reports, params Dictionary<string, object?>[] children)
        {
            var d = new Dictionary<string, object?> { ["name"] = name, ["role"] = role, ["reports"] = reports };
            if (children.Length > 0) d["_children"] = children.ToList();
            return d;
        }

        return new TableOptions
        {
            DataTree = true,
            DataTreeStartExpanded = true,

            // Selecting a row selects the people under it too; the count at the bottom includes the expanded rows.
            SelectableRows = true,
            DataTreeSelectPropagate = true,
            DataTreeChildColumnCalcs = true,
            DataTreeExpandElement = "▶",
            DataTreeCollapseElement = "▼",
            Layout = LayoutMode.FitColumns,
            Columns = new List<ColumnDefinition>
            {
                new("Name", "name") { Width = 260, Editor = "input" },
                new("Role", "role")
                {
                    // Typing filters the list; a role that is not in it can be entered too.
                    Editor = "list",
                    EditorParams = new ParamBag()
                        .With("values", new[] { "CEO", "CTO", "CFO", "COO", "Engineer", "Accountant", "Advisor" })
                        .With("autocomplete", true)
                        .With("freetext", true),
                },
                new("Reports", "reports") { HozAlign = HorizontalAlign.Right, Sorter = "number", BottomCalc = "count" },
            },
            Data = new[]
            {
                Node("Sakura Tanaka", "CEO", 3,
                    Node("Oli Bob", "CTO", 2, Node("Mia White", "Engineer", 0), Node("Ren Ito", "Engineer", 0)),
                    Node("Mary May", "CFO", 1, Node("Liam Smith", "Accountant", 0)),
                    Node("Ava Jones", "COO", 0)),
                Node("Brendon Philips", "Advisor", 0),
            },
        };
    }
}
