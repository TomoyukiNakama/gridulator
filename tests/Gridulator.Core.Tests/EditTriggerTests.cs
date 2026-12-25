using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// editTriggerEvent (upstream modules/Edit/Edit.js bindEditor): "focus" binds click and the cell's focus event, "click"
/// binds click only, "dblclick" binds dblclick. And cellDblClick/rowDblClick on editable cells: upstream the editor's
/// click/mousedown/mouseup listeners stop propagation, but dblclick bubbles to the cell (InteractionMonitor).
/// </summary>
public class EditTriggerTests
{
    private const int DoubleClickTime = 500;

    private sealed class Host : IGridHost
    {
        public void SetCursor(GridCursor cursor) { }

        public string? GetClipboardText() => null;

        public void SetClipboardText(string text) { }

        public void ShowHeaderFilterEditor(Column column, GridRect bounds) { }

        public bool CommitActiveEditor() => true;

        public void FocusGrid() { }

        public void ShowMenu(Gridulator.Modules.GridMenu menu, double x, double y) { }

        public void ShowPopup(Gridulator.Modules.GridPopup popup, double x, double y) { }
    }

    private sealed class Fixture
    {
        public Fixture(EditTrigger trigger, Action<TableOptions>? configure)
        {
            T = TestData.PeopleTable(o =>
            {
                foreach (var c in o.Columns) c.Width = 100;
                o.Columns[0].Editor = "input"; // name: editable
                o.EditTriggerEvent = trigger;
                configure?.Invoke(o);
            });
            V = new GridView(T);
            V.SetViewport(800, 400);
            C = new GridController(V, new Host()) { Clock = () => Now };
            T.CellDoubleClick += (_, e) => Log.Add("cellDbl:" + e.Cell.Field);
            T.RowDoubleClick += (_, e) => Log.Add("rowDbl:" + e.Row.Index);
        }

        public GridTable T { get; }

        public GridView V { get; }

        public GridController C { get; }

        public int Now { get; set; } = 10_000;

        public List<string> Log { get; } = new();

        public double RowY(int index) => V.GetRowViewTop(index) + 3;

        public void Click(double x, double y, int clickCount = 1)
        {
            C.PointerDown(x, y, PointerButton.Left, KeyModifiers.None, clickCount);
            C.PointerUp(x, y, PointerButton.Left, KeyModifiers.None);
        }
    }

    private static Fixture Setup(EditTrigger trigger, Action<TableOptions>? configure = null) => new(trigger, configure);

    // ---------------- focus vs click ----------------

    [Theory]
    [InlineData(EditTrigger.Focus)]
    [InlineData(EditTrigger.Click)]
    public void Focus_and_click_both_open_the_editor_on_a_click(EditTrigger trigger)
    {
        // Upstream binds the click listener for both "focus" and "click".
        var f = Setup(trigger);
        f.Click(50, f.RowY(0));
        Assert.Equal("name", f.T.Edit.EditingCell?.Field);
    }

    [Fact]
    public void Focus_opens_the_editor_when_tab_moves_the_focus_to_an_editable_cell()
    {
        // Upstream "focus": the browser's Tab focuses the next cell element and its focus listener calls edit().
        var f = Setup(EditTrigger.Focus);
        f.C.FocusCell(f.T.GetRow(1)!.GetCell("rating"));
        Assert.True(f.C.KeyDown(GridKey.Tab, KeyModifiers.None));
        Assert.Same(f.T.GetRow(2)!.GetCell("name"), f.T.Edit.EditingCell);
    }

    [Fact]
    public void Focus_does_not_open_the_editor_when_tab_lands_on_a_read_only_cell()
    {
        var f = Setup(EditTrigger.Focus);
        f.C.FocusCell(f.T.GetRow(1)!.GetCell("name"));
        f.T.Edit.Cancel(); // FocusCell opened it (see below)
        f.C.KeyDown(GridKey.Tab, KeyModifiers.None);
        Assert.Equal("age", f.V.FocusedCell!.Field);
        Assert.Null(f.T.Edit.EditingCell);
    }

    [Fact]
    public void Click_trigger_does_not_open_the_editor_on_tab()
    {
        // Upstream "click" binds no focus listener: focusing the cell by Tab does not edit.
        var f = Setup(EditTrigger.Click);
        f.C.FocusCell(f.T.GetRow(1)!.GetCell("rating"));
        f.C.KeyDown(GridKey.Tab, KeyModifiers.None);
        Assert.Same(f.T.GetRow(2)!.GetCell("name"), f.V.FocusedCell);
        Assert.Null(f.T.Edit.EditingCell);
    }

    [Theory]
    [InlineData(EditTrigger.Focus, true)]
    [InlineData(EditTrigger.Click, false)]
    [InlineData(EditTrigger.DoubleClick, false)]
    public void Focusing_a_cell_from_code_opens_the_editor_only_for_focus(EditTrigger trigger, bool opens)
    {
        // Upstream "focus": focusing the cell element from code fires the focus listener too.
        var f = Setup(trigger);
        var cell = f.T.GetRow(2)!.GetCell("name");
        Assert.True(f.C.FocusCell(cell));
        Assert.Same(cell, f.V.FocusedCell);
        Assert.Equal(opens ? cell : null, f.T.Edit.EditingCell);
    }

    [Fact]
    public void Focus_trigger_does_not_open_the_editor_for_arrow_keys()
    {
        // Upstream arrow keys do not move the focus (Gridulator adds that); they never open an editor here.
        var f = Setup(EditTrigger.Focus);
        f.C.FocusCell(f.T.GetRow(1)!.GetCell("age"));
        f.C.KeyDown(GridKey.Left, KeyModifiers.None);
        Assert.Equal("name", f.V.FocusedCell!.Field);
        f.C.KeyDown(GridKey.Down, KeyModifiers.None);
        Assert.Same(f.T.GetRow(2)!.GetCell("name"), f.V.FocusedCell);
        Assert.Null(f.T.Edit.EditingCell);
    }

    [Fact]
    public void Focus_trigger_does_not_toggle_tick_cross_cells_on_focus()
    {
        // tickCross cells have no editor here (a click toggles them); moving the focus must not change the value.
        var f = Setup(EditTrigger.Focus, o => o.Columns.Insert(1, new ColumnDefinition("OK", "ok") { Editor = "tickCross", Width = 100 }));
        f.C.FocusCell(f.T.GetRow(1)!.GetCell("name"));
        f.T.Edit.Cancel();
        f.C.KeyDown(GridKey.Tab, KeyModifiers.None);
        Assert.Equal("ok", f.V.FocusedCell!.Field);
        Assert.Null(f.T.GetRow(1)!.GetCell("ok")!.Value);
    }

    // ---------------- double click on editable cells ----------------

    [Fact]
    public void Double_click_trigger_raises_double_click_events_and_opens_the_editor()
    {
        var f = Setup(EditTrigger.DoubleClick);
        f.Click(50, f.RowY(0));
        Assert.Null(f.T.Edit.EditingCell);
        f.Click(50, f.RowY(0), clickCount: 2);
        Assert.Equal(new[] { "cellDbl:name", "rowDbl:1" }, f.Log);
        Assert.Equal("name", f.T.Edit.EditingCell?.Field);
    }

    [Theory]
    [InlineData(EditTrigger.Focus)]
    [InlineData(EditTrigger.Click)]
    public void Second_press_on_the_editor_opened_by_the_first_click_raises_double_click(EditTrigger trigger)
    {
        // Upstream the dblclick of an editable cell bubbles from the editor input to the cell: cellDblClick and
        // rowDblClick fire although the first click opened the editor. The platform may count the press on the editor
        // as a first click (another window), so the time since the opening click decides.
        var f = Setup(trigger);
        f.Click(50, f.RowY(0));
        f.Now += 300;
        f.C.EditorPointerDown(1, KeyModifiers.None, DoubleClickTime);

        Assert.Equal(new[] { "cellDbl:name", "rowDbl:1" }, f.Log);
        Assert.Equal("name", f.T.Edit.EditingCell?.Field); // the editor stays open

        // The platform may report the same press again as a double click: raised once.
        f.C.EditorPointerDown(2, KeyModifiers.None, DoubleClickTime);
        Assert.Equal(2, f.Log.Count);
    }

    [Fact]
    public void A_slow_second_press_on_the_editor_is_not_a_double_click()
    {
        var f = Setup(EditTrigger.Focus);
        f.Click(50, f.RowY(0));
        f.Now += DoubleClickTime + 1;
        f.C.EditorPointerDown(1, KeyModifiers.None, DoubleClickTime);
        Assert.Empty(f.Log);
    }

    [Fact]
    public void A_double_click_inside_an_open_editor_raises_double_click()
    {
        // Upstream: any dblclick inside the editor bubbles to the cell.
        var f = Setup(EditTrigger.Focus);
        f.Click(50, f.RowY(0));
        f.Now += 5_000;
        f.C.EditorPointerDown(1, KeyModifiers.None, DoubleClickTime);
        Assert.Empty(f.Log);
        f.Now += 200;
        f.C.EditorPointerDown(2, KeyModifiers.None, DoubleClickTime);
        Assert.Equal(new[] { "cellDbl:name", "rowDbl:1" }, f.Log);
    }

    [Fact]
    public void A_press_on_an_editor_opened_from_the_keyboard_is_not_a_double_click()
    {
        var f = Setup(EditTrigger.Focus);
        f.C.FocusCell(f.T.GetRow(1)!.GetCell("name"));
        f.C.EditorPointerDown(1, KeyModifiers.None, DoubleClickTime);
        Assert.Empty(f.Log);
    }

    [Fact]
    public void Double_click_on_a_read_only_cell_still_raises_from_the_grid()
    {
        var f = Setup(EditTrigger.Focus);
        f.Click(150, f.RowY(0));
        f.Click(150, f.RowY(0), clickCount: 2);
        Assert.Equal(new[] { "cellDbl:age", "rowDbl:1" }, f.Log);
    }
}
