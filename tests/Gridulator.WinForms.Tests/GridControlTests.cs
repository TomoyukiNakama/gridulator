using System.Drawing;
using System.Windows.Forms;
using Gridulator.Input;
using Gridulator.Samples;
using Gridulator.WinForms;

namespace Gridulator.WinForms.Tests;

public class GridControlTests
{
    private static GridControl Create()
    {
        var control = new GridControl { Size = new Size(900, 500) };
        control.Load(DemoData.CreateOptions(200));
        return control;
    }

    private static Color PixelAt(Bitmap bitmap, GridControl control, double x, double y)
    {
        var scale = control.DeviceDpi / 96.0;
        return bitmap.GetPixel((int)(x * scale), (int)(y * scale));
    }

    [Fact]
    public void Renders_header_and_striped_rows_with_tabulator_colors()
    {
        using var control = Create();
        var view = control.View!;
        using var bitmap = control.RenderToBitmap();
        var dob = control.Table!.GetColumn("dob")!;
        var x = view.GetColumnViewX(dob) + 3;
        Assert.Equal(Color.FromArgb(0xe6, 0xe6, 0xe6).ToArgb(), PixelAt(bitmap, control, x, view.HeaderHeight - 8).ToArgb());
        Assert.Equal(Color.White.ToArgb(), PixelAt(bitmap, control, x, view.BodyRect.Y + 2).ToArgb());
        Assert.Equal(Color.FromArgb(0xef, 0xef, 0xef).ToArgb(), PixelAt(bitmap, control, x, view.BodyRect.Y + view.RowHeight + 2).ToArgb());
    }

    [Fact]
    public void Hosts_text_editor_and_commits_value()
    {
        using var control = Create();
        var table = control.Table!;
        var cell = table.RowManager.DisplayRows.OfType<Row>().First().GetCell("name")!;
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var box = control.Controls.OfType<TextBox>().Single();
        Assert.Equal(cell.Value, box.Text);
        box.Text = "Changed Name";
        Assert.True(((IGridHost)control).CommitActiveEditor());
        Assert.Equal("Changed Name", cell.Value);
        Assert.Empty(control.Controls.OfType<TextBox>());
    }

    [Fact]
    public void Wheel_scrolling_the_edited_cell_out_of_view_commits_instead_of_crashing()
    {
        // Regression: hiding the focused TextBox raised Leave synchronously, which committed and closed the editor
        // in the middle of PositionEditor (NullReferenceException on the next line).
        using var form = new Form { ClientSize = new Size(900, 500), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) };
        var control = Create();
        control.Dock = DockStyle.Fill;
        form.Controls.Add(control);
        form.Show();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("name")!;
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var box = control.Controls.OfType<TextBox>().Single();
        Assert.True(box.Focused);
        box.Text = "Scrolled Away";

        control.Controller.Wheel(0, 20, KeyModifiers.None); // 20 notches down

        Assert.Equal("Scrolled Away", cell.Value);
        Assert.Empty(control.Controls.OfType<TextBox>());
        form.Close();
    }

    [Fact]
    public void Blocking_validation_keeps_editor_open()
    {
        using var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("name")!;
        var original = cell.Value;
        control.Controller!.BeginEdit(cell, null);
        control.Controls.OfType<TextBox>().Single().Text = string.Empty; // "required"
        Assert.False(((IGridHost)control).CommitActiveEditor());
        Assert.Single(control.Controls.OfType<TextBox>());
        Assert.Equal(original, cell.Value);
        control.Controller.CancelEditor();
        Assert.Empty(control.Controls.OfType<TextBox>());
    }

    [Fact]
    public void List_editor_uses_combo_box_values()
    {
        using var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("gender")!;
        control.Controller!.BeginEdit(cell, null);
        var combo = control.Controls.OfType<ComboBox>().Single();
        Assert.Equal(2, combo.Items.Count);
        combo.SelectedIndex = cell.Value as string == "male" ? 1 : 0;
        var expected = cell.Value as string == "male" ? "female" : "male";
        ((IGridHost)control).CommitActiveEditor();
        Assert.Equal(expected, cell.Value);
    }

    [Fact]
    public void Date_editor_is_a_DateTimePicker_and_keeps_the_column_format()
    {
        using var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("dob")!;
        var original = DateTime.ParseExact((string)cell.Value!, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var picker = control.Controls.OfType<DateTimePicker>().Single();
        Assert.True(picker.Checked);
        Assert.Equal(original, picker.Value.Date);
        picker.Value = original.AddDays(1);
        Assert.True(((IGridHost)control).CommitActiveEditor());
        Assert.Equal(original.AddDays(1).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture), cell.Value);
        Assert.Empty(control.Controls.OfType<DateTimePicker>());
    }

    [Fact]
    public void Time_editor_is_a_DateTimePicker_with_up_down_and_keeps_TimeSpan()
    {
        using var control = new GridControl { Size = new Size(600, 300) };
        control.Load(new TableOptions
        {
            Columns = { new ColumnDefinition("At", "at") { Editor = "time" } },
            Data = new[] { new Dictionary<string, object?> { ["at"] = new TimeSpan(9, 30, 0) } },
        });
        var cell = control.Table!.GetRows()[0].GetCell("at")!;
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var picker = control.Controls.OfType<DateTimePicker>().Single();
        Assert.True(picker.ShowUpDown);
        Assert.Equal("HH:mm", picker.CustomFormat);
        Assert.Equal(new TimeSpan(9, 30, 0), picker.Value.TimeOfDay);
        picker.Value = picker.Value.Date.AddHours(18);
        Assert.True(((IGridHost)control).CommitActiveEditor());
        Assert.Equal(new TimeSpan(18, 0, 0), cell.Value);
    }

    [Fact]
    public void Star_editor_shows_no_control_and_range_editor_is_a_TrackBar()
    {
        using var control = Create();
        var row = control.Table!.RowManager.DisplayRows.OfType<Row>().First();
        Assert.True(control.Controller!.BeginEdit(row.GetCell("rating")!, null));
        Assert.Empty(control.Controls.OfType<TextBox>()); // drawn in the cell by Core
        control.Controller.CancelEditor();

        DemoData.SetProgressSlider(control.Table, true);
        var cell = row.GetCell("progress")!;
        Assert.True(control.Controller.BeginEdit(cell, null));
        var track = control.Controls.OfType<TrackBar>().Single();
        Assert.Equal(100, track.Maximum);
        Assert.Equal(Convert.ToInt32(cell.Value, System.Globalization.CultureInfo.InvariantCulture), track.Value);
        track.Value = 42;
        Assert.True(((IGridHost)control).CommitActiveEditor());
        Assert.Equal(42, cell.Value);
    }

    [Fact]
    public void Typing_starts_edit_with_typed_text()
    {
        using var control = Create();
        var view = control.View!;
        control.Controller!.KeyDown(GridKey.Down, KeyModifiers.None);
        control.Controller.KeyDown(GridKey.Right, KeyModifiers.None); // name column
        Assert.Equal("name", view.FocusedCell!.Field);
        Assert.True(control.Controller.TextInput("Z"));
        Assert.Equal("Z", control.Controls.OfType<TextBox>().Single().Text);
    }

    [Theory]
    [InlineData(1.25)]
    [InlineData(1.5)]
    [InlineData(2.0)]
    public void Renders_crisply_at_high_dpi_scales(double scale)
    {
        // Same path as GridControl.OnPaint on a high-DPI monitor: DIP drawing under ScaleTransform.
        var table = new GridTable(DemoData.CreateOptions(50));
        using var resources = new GdiResources();
        var view = new Gridulator.Rendering.GridView(table) { Measurer = resources };
        view.SetViewport(900, 400);
        using var bitmap = new Bitmap((int)(900 * scale), (int)(400 * scale));
        using (var g = Graphics.FromImage(bitmap))
        {
            g.ScaleTransform((float)scale, (float)scale);
            Gridulator.Rendering.GridPainter.Paint(new GdiCanvas(g, resources), view);
        }

        if (Environment.GetEnvironmentVariable("GRIDULATOR_SNAPSHOT_DIR") is { Length: > 0 } dir)
            bitmap.Save(Path.Combine(dir, $"wf_dpi_{scale * 100:0}.png"), System.Drawing.Imaging.ImageFormat.Png);

        var x = view.GetColumnViewX(table.GetColumn("dob")!) + 3;
        Assert.Equal(Color.FromArgb(0xe6, 0xe6, 0xe6).ToArgb(), bitmap.GetPixel((int)(x * scale), (int)((view.HeaderHeight - 8) * scale)).ToArgb());
        Assert.Equal(Color.FromArgb(0xef, 0xef, 0xef).ToArgb(), bitmap.GetPixel((int)(x * scale), (int)((view.BodyRect.Y + view.RowHeight + 2) * scale)).ToArgb());

        // The 1-DIP row border between two cells must be fully opaque grey, not a blurred blend (crisp lines).
        var borderX = view.GetColumnViewX(table.GetColumn("dob")!) - 0.5;
        var border = bitmap.GetPixel((int)(borderX * scale), (int)((view.BodyRect.Y + 3) * scale));
        Assert.Equal(Color.FromArgb(0xaa, 0xaa, 0xaa).ToArgb(), border.ToArgb());
    }

    private sealed class TypingGrid : GridControl
    {
        public void Type(char c) => OnKeyPress(new KeyPressEventArgs(c));
    }

    [Fact]
    public void Characters_queued_for_the_grid_go_to_the_new_editor()
    {
        // Fast typing / IME commit: the 2nd character reaches the grid before focus moves to the TextBox.
        using var control = new TypingGrid { Size = new Size(900, 500) };
        control.Load(DemoData.CreateOptions(20));
        control.Controller!.KeyDown(GridKey.Down, KeyModifiers.None);
        control.Controller.KeyDown(GridKey.Right, KeyModifiers.None);
        control.Type('あ');
        control.Type('い');
        Assert.Equal("あい", control.Controls.OfType<TextBox>().Single().Text);
    }

    public sealed class StockItem
    {
        public int Stock { get; set; } = 10;
    }

    [Fact]
    public void Unconvertible_text_keeps_the_editor_open_instead_of_throwing()
    {
        // "abc" cannot be stored in an int property: the commit is refused and the TextBox stays.
        using var control = new GridControl { Size = new Size(400, 200) };
        control.Load(new TableOptions
        {
            Data = new List<StockItem> { new() },
            Columns = new List<ColumnDefinition> { new("Stock", "Stock") { Editor = "number" } },
        });
        var cell = control.Table!.GetRows()[0].GetCell("Stock")!;
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var host = (IGridHost)control;

        control.Controls.OfType<TextBox>().Single().Text = "abc";
        Assert.False(host.CommitActiveEditor());
        Assert.Single(control.Controls.OfType<TextBox>());
        Assert.Equal(10, cell.Value);
        Assert.False(cell.IsValid);

        control.Controls.OfType<TextBox>().Single().Text = "25";
        Assert.True(host.CommitActiveEditor());
        Assert.DoesNotContain(control.Controls.OfType<TextBox>(), t => t.Visible);
        Assert.Null(control.Table.Edit.EditingCell);
        Assert.Equal(25, cell.Value);
        Assert.True(cell.IsValid);
    }

    [Fact]
    public void Esc_in_header_filter_box_restores_the_previous_filter()
    {
        // Gridulator: Esc discards the typed text and restores the value from before the box opened
        // (upstream's header filter cancel() is a no-op; the browser's search box clears itself on Esc).
        using var control = Create();
        var table = control.Table!;
        var col = table.GetColumn("col")!;
        table.Filter.SetHeaderFilterValue(col, "red");
        var before = table.GetRows(RowRange.Active).Count;
        var r = control.View!.GetHeaderFilterRect(col);
        control.Controller!.PointerDown(r.X + 5, r.Y + (r.Height / 2), PointerButton.Left, KeyModifiers.None, 1);
        control.Controller.PointerUp(r.X + 5, r.Y + (r.Height / 2), PointerButton.Left, KeyModifiers.None);
        var box = control.Controls.OfType<TextBox>().Single();
        box.Text = "pink";
        typeof(Control).GetMethod("OnKeyDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(box, new object[] { new KeyEventArgs(Keys.Escape) });
        Assert.Empty(control.Controls.OfType<TextBox>());
        Assert.Equal("red", col.HeaderFilterValue);
        Assert.Equal(before, table.GetRows(RowRange.Active).Count);
    }

    [Fact]
    public void Esc_in_list_header_filter_restores_the_previous_filter()
    {
        // Gridulator: Esc in the list header filter restores the value from before the box opened, even after a
        // selection in the list was applied (same as the text header filter).
        using var control = Create();
        var table = control.Table!;
        var col = table.GetColumn("gender")!;
        table.Filter.SetHeaderFilterValue(col, "male");
        var before = table.GetRows(RowRange.Active).Count;
        var r = control.View!.GetHeaderFilterRect(col);
        control.Controller!.PointerDown(r.X + 5, r.Y + (r.Height / 2), PointerButton.Left, KeyModifiers.None, 1);
        control.Controller.PointerUp(r.X + 5, r.Y + (r.Height / 2), PointerButton.Left, KeyModifiers.None);
        var combo = control.Controls.OfType<ComboBox>().Single();
        combo.SelectedItem = combo.Items.OfType<KeyValuePair<object?, string>>().Single(kv => Equals(kv.Key, "female"));
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(ComboBox).GetMethod("OnSelectionChangeCommitted", flags)!.Invoke(combo, new object[] { EventArgs.Empty });
        Assert.Equal("female", col.HeaderFilterValue); // a selection applies at once
        typeof(Control).GetMethod("OnKeyDown", flags)!.Invoke(combo, new object[] { new KeyEventArgs(Keys.Escape) });
        Assert.Empty(control.Controls.OfType<ComboBox>());
        Assert.Equal("male", col.HeaderFilterValue);
        Assert.Equal(before, table.GetRows(RowRange.Active).Count);
    }

    [Fact]
    public void Scrollbars_follow_view()
    {
        using var control = Create();
        var v = control.Controls.OfType<VScrollBar>().Single();
        Assert.True(v.Visible);
        control.View!.SetScroll(0, 300);
        Assert.Equal(300, v.Value);
    }

    [Fact]
    public void ScrollToRow_brings_an_added_row_into_view()
    {
        // Sample "Add row": the new row goes to the top while the view is scrolled to the bottom.
        using var control = Create();
        var view = control.View!;
        view.SetScroll(0, view.MaxScrollY);
        var row = control.Table!.AddRow(new Dictionary<string, object?> { ["id"] = 999, ["name"] = "New person" }, top: true);
        control.ScrollToRow(row);
        var index = view.Rows.ToList().IndexOf(row);
        Assert.True(index >= 0);
        var top = index * view.RowHeight;
        Assert.InRange(top, view.ScrollY, view.ScrollY + view.BodyRect.Height - view.RowHeight);
    }

    private sealed class ClickingGrid : GridControl
    {
        public void ClickAt(MouseButtons button, Point point)
        {
            OnMouseDown(new MouseEventArgs(button, 1, point.X, point.Y, 0));
            OnMouseUp(new MouseEventArgs(button, 1, point.X, point.Y, 0));
        }
    }

    private static Point ClientPoint(GridControl control, double x, double y)
    {
        var scale = control.DeviceDpi / 96.0;
        return new Point((int)(x * scale), (int)(y * scale));
    }

    [Fact]
    public void Hit_testing_and_FocusedCell_are_public()
    {
        using var control = Create();
        var view = control.View!;
        var name = control.Table!.GetColumn("name")!;
        var row = view.Rows.OfType<Row>().ElementAt(1);
        var point = ClientPoint(control, view.GetColumnViewX(name) + 5, view.GetRowViewTop(1) + 3);

        Assert.Same(row.GetCell(name), control.GetCellAt(point));
        Assert.Same(row, control.GetRowAt(point));
        Assert.Same(name, control.GetColumnAt(point));
        Assert.Same(name, control.GetColumnAt(ClientPoint(control, view.GetColumnViewX(name) + 5, 5)));
        Assert.Null(control.GetRowAt(ClientPoint(control, view.GetColumnViewX(name) + 5, 5)));

        Cell? changed = null;
        control.Table.FocusedCellChanged += (_, e) => changed = e.NewCell;
        control.FocusedCell = row.GetCell(name);
        Assert.Same(row.GetCell(name), control.FocusedCell);
        Assert.Same(row.GetCell(name), changed);
        Assert.Throws<ArgumentException>(() => control.FocusedCell = new GridTable(DemoData.CreateOptions(2)).GetRows()[0].GetCell("name"));
    }

    [Fact]
    public void Mouse_clicks_raise_row_events()
    {
        using var control = new ClickingGrid { Size = new Size(900, 500) };
        control.Load(DemoData.CreateOptions(20));
        var view = control.View!;
        var name = control.Table!.GetColumn("name")!;
        var row = view.Rows.OfType<Row>().ElementAt(2);
        var point = ClientPoint(control, view.GetColumnViewX(name) + 5, view.GetRowViewTop(2) + 3);
        var log = new List<string>();
        control.Table.RowClick += (_, e) => log.Add("click:" + (e.Row == row));
        control.Table.RowContextMenu += (_, e) => log.Add("context:" + (e.Row == row));

        control.ClickAt(MouseButtons.Right, point);
        control.ClickAt(MouseButtons.Left, point);

        Assert.Equal(new[] { "context:True", "click:True" }, log);
    }
    [Fact]
    public void Press_on_the_editor_opened_by_a_click_raises_CellDoubleClick()
    {
        // Upstream the dblclick of an editable cell bubbles from the editor input to the cell, so cellDblClick and
        // rowDblClick fire although the first click opened the editor. Windows does not count the press on the editor
        // window together with the click on the grid, so the time since the opening click decides.
        using var control = new ClickingGrid { Size = new Size(900, 500) };
        control.Load(DemoData.CreateOptions(20));
        var view = control.View!;
        var col = control.Table!.GetColumn("col")!;
        var log = new List<string>();
        control.Table.CellDoubleClick += (_, e) => log.Add("cell:" + e.Cell.Field);
        control.Table.RowDoubleClick += (_, e) => log.Add("row");
        control.ClickAt(MouseButtons.Left, ClientPoint(control, view.GetColumnViewX(col) + 5, view.GetRowViewTop(0) + 3));
        var box = control.Controls.OfType<TextBox>().Single();

        box.GetType().GetMethod("OnMouseDown", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(box, new object[] { new MouseEventArgs(MouseButtons.Left, 1, 2, 2, 0) });

        Assert.Equal(new[] { "cell:col", "row" }, log);
        Assert.Same(box, control.Controls.OfType<TextBox>().Single());
    }

    // A red 3 x 2 PNG as a data URI (upstream: the img src can be any URL the browser loads).
    private const string RedPng = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAEElEQVR4nGP4z8AAQQxwFgBB0gX7h/C5SAAAAABJRU5ErkJggg==";

    [Fact]
    public void Image_formatter_decodes_and_draws_the_image()
    {
        using var control = new GridControl { Size = new Size(300, 200) };
        control.Load(new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("Photo", "photo")
                {
                    Formatter = "image", HozAlign = HorizontalAlign.Center, Width = 120,
                    FormatterParams = new Gridulator.Data.ParamBag().With("width", 30).With("height", 16),
                },
            },
            Data = new[] { new Dictionary<string, object?> { ["photo"] = RedPng } },
        });
        var view = control.View!;
        var rect = view.GetCellRect(control.Table!.GetRows()[0].GetCell("photo")!);
        using var bitmap = control.RenderToBitmap();
        var c = PixelAt(bitmap, control, rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2));
        Assert.True(c.R > 200 && c.G < 60 && c.B < 60, $"expected red, got {c}");
    }
}
