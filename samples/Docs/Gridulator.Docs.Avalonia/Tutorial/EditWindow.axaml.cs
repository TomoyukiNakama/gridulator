using Avalonia.Controls;
using Gridulator.Data;

namespace Gridulator.Docs.Avalonia.Tutorial;

public partial class EditWindow : Window
{
    public EditWindow()
    {
        InitializeComponent();

        var table = Grid.Load(new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                // <editors>
                new ColumnDefinition("商品名", "Name")
                {
                    Width = 160,
                    Editor = "input",
                    Validators = new List<string> { "required" },
                },
                new ColumnDefinition("分類", "Category")
                {
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", new[] { "果物", "野菜", "飲料", "菓子" }),
                },
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "¥").With("precision", 0),
                    Editor = "number",
                    Validators = new List<string> { "required", "min:0" },
                },
                new ColumnDefinition("在庫", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "integer", "min:0" },
                },
                new ColumnDefinition("販売終了", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    FormatterParams = new ParamBag().With("crossElement", false),
                    Editor = "tickCross",
                },
                // </editors>
                new ColumnDefinition("発売日", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },
            },
        });

        // <events>
        table.CellEdited += (_, e) =>
            Status.Text = $"{e.Cell.Column.Title}: {e.OldValue} → {e.NewValue}";
        table.ValidationFailed += (_, e) =>
            Status.Text = $"{e.Cell.Column.Title} に「{e.Value}」は入力できません";
        // </events>

        DataContext = new ProductsViewModel();
    }
}
