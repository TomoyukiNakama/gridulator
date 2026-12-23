// Shared by the WinForms, WPF and Avalonia samples (linked into each project).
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
            });
        }

        return rows;
    }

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
            InitialSort = new List<SortSpec> { new("name", SortDirection.Asc) },
            Columns = new List<ColumnDefinition>
            {
                new() { Formatter = "rowSelection", Width = 40, HozAlign = HorizontalAlign.Center, HeaderSort = false, Frozen = true, Resizable = false },
                new("Name", "name")
                {
                    Width = 180, Frozen = true, Editor = "input", HeaderFilter = "input", Tooltip = ColumnDefinition.ValueTooltip,
                    Validators = new List<string> { "required" },
                },
                new("Progress", "progress")
                {
                    Formatter = "progress", Sorter = "number", Editor = "number", HozAlign = HorizontalAlign.Left,
                    FormatterParams = new ParamBag().With("color", new[] { "#e74c3c", "#f39c12", "#2ecc71" }),
                    Validators = new List<string> { "min:0", "max:100" },
                    BottomCalc = "avg",
                },
                new("Gender", "gender")
                {
                    Editor = "list", HeaderFilter = "list",
                    EditorParams = new ParamBag().With("values", new[] { "male", "female" }),
                },
                new("Rating", "rating")
                {
                    Formatter = "star", HozAlign = HorizontalAlign.Center, Editor = "number", Width = 110, HeaderTooltip = "Rating out of 5",
                    Validators = new List<string> { "min:0", "max:5", "integer" },
                },
                new("Favourite Color", "col") { Editor = "input", HeaderFilter = "input" },
                new("Date Of Birth", "dob")
                {
                    Sorter = "date", HozAlign = HorizontalAlign.Center, Editor = "input",
                    SorterParams = new ParamBag().With("format", "dd/MM/yyyy"),
                },
                new("Driver", "car")
                {
                    Formatter = "tickCross", Editor = "tickCross", HeaderFilter = "tickCross",
                    HozAlign = HorizontalAlign.Center, Width = 80,
                },
                new("Salary", "salary")
                {
                    Formatter = "money", Sorter = "number", HozAlign = HorizontalAlign.Right, Editor = "number",
                    FormatterParams = new ParamBag().With("symbol", "$").With("thousand", ",").With("precision", 2),
                    BottomCalc = "sum",
                    BottomCalcParams = new ParamBag().With("precision", 2),
                },
            },
        };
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
            Layout = LayoutMode.FitColumns,
            Columns = new List<ColumnDefinition>
            {
                new("Name", "name") { Width = 260, Editor = "input" },
                new("Role", "role"),
                new("Reports", "reports") { HozAlign = HorizontalAlign.Right, Sorter = "number" },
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
