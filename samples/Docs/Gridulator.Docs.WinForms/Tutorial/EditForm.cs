using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.Data;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class EditForm : Form
{
    public EditForm()
    {
        Text = "商品一覧";
        ClientSize = new Size(900, 480);

        // <layout>
        var grid = new GridControl { Dock = DockStyle.Fill };
        var status = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 24, Text = "セルをクリックすると編集できます" };
        Controls.Add(grid);
        Controls.Add(status);
        // </layout>

        var table = grid.Load(new TableOptions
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
            status.Text = $"{e.Cell.Column.Title}: {e.OldValue} → {e.NewValue}";
        table.ValidationFailed += (_, e) =>
            status.Text = $"{e.Cell.Column.Title} に「{e.Value}」は入力できません";
        // </events>

        grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
    }
}
