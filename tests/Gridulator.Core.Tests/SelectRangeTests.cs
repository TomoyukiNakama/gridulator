// Behaviour checked against Tabulator (MIT) src/js/modules/SelectRange/SelectRange.js, Range.js and its extensions.
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class SelectRangeTests
{
    private static (GridTable T, GridView V, GridController C, FakeHost H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns)
            {
                c.Width = 100;
                c.Editor = "input";
            }

            o.SelectableRange = int.MaxValue;
            o.EditTriggerEvent = EditTrigger.DoubleClick;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 300);
        var h = new FakeHost();
        return (t, v, new GridController(v, h), h);
    }

    private static (double X, double Y) At(GridView v, int row, int column) =>
        ((column * 100) + 50, v.BodyRect.Y + (row * v.RowHeight) + 3);

    private static void Click(GridController c, GridView v, int row, int column, KeyModifiers modifiers = KeyModifiers.None)
    {
        var (x, y) = At(v, row, column);
        c.PointerDown(x, y, PointerButton.Left, modifiers, 1);
        c.PointerUp(x, y, PointerButton.Left, modifiers);
    }

    private static (int, int, int, int) Box(CellRange r) => (r.Top, r.Left, r.Bottom, r.Right);

    // ---- default range (setDefaultRange / createDefaultRange) ----

    [Fact]
    public void Default_range_is_the_first_cell_and_the_focus_is_the_active_cell()
    {
        var (t, v, _, _) = Setup();
        var range = Assert.Single(t.SelectRange.Ranges);
        Assert.Equal((0, 0, 0, 0), Box(range));
        Assert.Same(t.GetRow(1)!.GetCell("name")!, t.SelectRange.ActiveCell);
        Assert.Same(t.SelectRange.ActiveCell, v.FocusedCell);
    }

    [Fact]
    public void InitializeDefault_false_starts_without_a_range()
    {
        var (t, v, _, _) = Setup(o => o.SelectableRangeInitializeDefault = false);
        Assert.Empty(t.SelectRange.Ranges);
        Assert.Null(t.SelectRange.ActiveCell);
        Assert.Null(v.FocusedCell);
    }

    [Fact]
    public void New_data_replaces_the_ranges_with_the_default_range()
    {
        var (t, _, c, _) = Setup();
        var v2 = t.SelectRange.AddRange(t.GetRow(2)!.GetCell("age")!, t.GetRow(3)!.GetCell("col")!);
        var removed = new List<CellRange>();
        t.SelectRange.RangeRemoved += (_, e) => removed.Add(e.Range);
        t.SetData(TestData.People());
        Assert.Contains(v2, removed);
        Assert.True(v2.IsRemoved);
        Assert.Equal((0, 0, 0, 0), Box(Assert.Single(t.SelectRange.Ranges)));
    }

    [Fact]
    public void Row_selection_turns_range_selection_off()
    {
        // Upstream: "SelectRange functionality cannot be used in conjunction with row selection" and no ranges.
        var (t, _, _, _) = Setup(o => o.SelectableRows = true);
        Assert.False(t.SelectRange.IsEnabled);
        Assert.Empty(t.SelectRange.Ranges);
        Assert.Throws<InvalidOperationException>(() => t.SelectRange.AddRange(t.GetRow(1)!.GetCell("name")!));
    }

    // ---- mouse (newSelection) ----

    [Fact]
    public void Click_shift_click_and_ctrl_click()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 1, 1);
        Assert.Equal((1, 1, 1, 1), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(2)!.GetCell("age")!, v.FocusedCell);

        // Shift extends the active range; the active cell stays where it started.
        Click(c, v, 3, 2, KeyModifiers.Shift);
        Assert.Equal((1, 1, 3, 2), Box(Assert.Single(t.SelectRange.Ranges)));
        Assert.Same(t.GetRow(2)!.GetCell("age")!, v.FocusedCell);

        // Ctrl adds a range, which becomes active.
        Click(c, v, 0, 4, KeyModifiers.Control);
        Assert.Equal(2, t.SelectRange.Ranges.Count);
        Assert.Equal((0, 4, 0, 4), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(1)!.GetCell("rating")!, v.FocusedCell);

        // A plain click leaves one range.
        Click(c, v, 2, 0);
        Assert.Equal((2, 0, 2, 0), Box(Assert.Single(t.SelectRange.Ranges)));
    }

    [Fact]
    public void Dragging_extends_the_active_range()
    {
        var (t, v, c, _) = Setup();
        var (x0, y0) = At(v, 0, 0);
        var (x1, y1) = At(v, 2, 3);
        c.PointerDown(x0, y0, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(x1, y1, primaryDown: true, KeyModifiers.None);
        Assert.Equal((0, 0, 2, 3), Box(t.SelectRange.ActiveRange!));
        c.PointerUp(x1, y1, PointerButton.Left, KeyModifiers.None);
        Assert.Equal((0, 0, 2, 3), Box(t.SelectRange.ActiveRange!));
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void Shift_click_does_not_open_the_editor_with_the_click_trigger()
    {
        var (t, v, c, _) = Setup(o => o.EditTriggerEvent = EditTrigger.Click);
        Click(c, v, 0, 0);
        Assert.NotNull(t.Edit.EditingCell); // a plain click edits, as without ranges
        t.Edit.Cancel();
        Click(c, v, 2, 2, KeyModifiers.Shift);
        Assert.Null(t.Edit.EditingCell);
        Assert.Equal((0, 0, 2, 2), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Ranges_past_the_limit_drop_the_oldest()
    {
        var (t, v, c, _) = Setup(o => o.SelectableRange = 2);
        var first = t.SelectRange.ActiveRange!;
        Click(c, v, 1, 1, KeyModifiers.Control);
        Click(c, v, 2, 2, KeyModifiers.Control);
        Assert.Equal(2, t.SelectRange.Ranges.Count);
        Assert.True(first.IsRemoved);
        Assert.Equal((1, 1, 1, 1), Box(t.SelectRange.Ranges[0]));
    }

    // ---- events ----

    [Fact]
    public void Events_added_changed_removed()
    {
        var (t, v, c, _) = Setup();
        var log = new List<string>();
        t.SelectRange.RangeAdded += (_, e) => log.Add("added " + Box(e.Range));
        t.SelectRange.RangeChanged += (_, e) => log.Add("changed " + Box(e.Range));
        t.SelectRange.RangeRemoved += (_, e) => log.Add("removed " + Box(e.Range));
        Click(c, v, 1, 1);
        Click(c, v, 2, 2, KeyModifiers.Shift);
        Assert.Equal(new[] { "removed (0, 0, 0, 0)", "added (0, 0, 0, 0)", "changed (1, 1, 1, 1)", "changed (1, 1, 2, 2)" }, log);
    }

    // ---- keyboard (navigate) ----

    [Fact]
    public void Arrows_move_and_shift_arrows_extend()
    {
        var (t, v, c, _) = Setup();
        c.KeyDown(GridKey.Down, KeyModifiers.None);
        c.KeyDown(GridKey.Right, KeyModifiers.None);
        Assert.Equal((1, 1, 1, 1), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(2)!.GetCell("age")!, v.FocusedCell);
        c.KeyDown(GridKey.Down, KeyModifiers.Shift);
        c.KeyDown(GridKey.Right, KeyModifiers.Shift);
        Assert.Equal((1, 1, 2, 2), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(2)!.GetCell("age")!, v.FocusedCell);
        c.KeyDown(GridKey.Up, KeyModifiers.None);
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Arrow_with_several_ranges_keeps_only_the_active_one()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 2, 2, KeyModifiers.Control);
        c.KeyDown(GridKey.Right, KeyModifiers.None);
        Assert.Equal((2, 3, 2, 3), Box(Assert.Single(t.SelectRange.Ranges)));
    }

    [Fact]
    public void Ctrl_arrows_jump_over_filled_and_empty_cells()
    {
        // Upstream findJumpItem: from a filled cell next to a filled one, go to the last filled cell; from a filled
        // cell next to an empty one (or from an empty cell), go to the next filled cell, or the edge.
        var (t, v, c, _) = Setup();
        t.GetRow(3)!.GetCell("name")!.SetValue(null);
        c.KeyDown(GridKey.Down, KeyModifiers.Control);
        Assert.Equal(1, t.SelectRange.ActiveRange!.StartRow); // rows 0-1 filled, row 2 empty
        c.KeyDown(GridKey.Down, KeyModifiers.Control);
        Assert.Equal(3, t.SelectRange.ActiveRange!.StartRow); // over the empty row to the next filled one
        c.KeyDown(GridKey.Down, KeyModifiers.Control);
        Assert.Equal(4, t.SelectRange.ActiveRange!.StartRow);
        c.KeyDown(GridKey.Right, KeyModifiers.Control | KeyModifiers.Shift);
        Assert.Equal((4, 0, 4, 4), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.Up, KeyModifiers.Control);
        Assert.Equal((3, 0, 3, 0), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Home_end_and_ctrl_home_end()
    {
        var (t, _, c, _) = Setup();
        c.KeyDown(GridKey.End, KeyModifiers.None);
        Assert.Equal((0, 4, 0, 4), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.End, KeyModifiers.Control | KeyModifiers.Shift);
        Assert.Equal((0, 4, 4, 4), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.Home, KeyModifiers.Control);
        Assert.Equal((0, 4, 0, 4), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Tab_moves_right_and_enter_in_the_editor_returns_to_the_tab_anchor()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 0, 1);
        Assert.True(c.KeyDown(GridKey.Tab, KeyModifiers.None));
        Assert.True(c.KeyDown(GridKey.Tab, KeyModifiers.None));
        Assert.Equal((0, 3, 0, 3), Box(t.SelectRange.ActiveRange!));
        Assert.Null(t.Edit.EditingCell); // Tab does not edit while ranges are on

        Assert.True(c.KeyDown(GridKey.Enter, KeyModifiers.None));
        Assert.Same(t.GetRow(1)!.GetCell("dob")!, t.Edit.EditingCell);
        Assert.True(c.CommitEditor("x", EditorExit.Enter));
        Assert.Equal("x", t.GetRow(1)!.GetCell("dob")!.Value);
        Assert.Equal((1, 1, 1, 1), Box(t.SelectRange.ActiveRange!));
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void Tab_at_the_last_column_is_not_used()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 0, 4);
        Assert.False(c.KeyDown(GridKey.Tab, KeyModifiers.None));
    }

    [Fact]
    public void Arrow_exit_from_the_editor_moves_the_range_without_editing()
    {
        var (t, _, c, _) = Setup();
        c.KeyDown(GridKey.Enter, KeyModifiers.None);
        Assert.True(c.CommitEditor("Z", EditorExit.Down));
        Assert.Equal((1, 0, 1, 0), Box(t.SelectRange.ActiveRange!));
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void Editing_collapses_the_ranges_to_the_cell()
    {
        // Upstream handleEditingCell: activeRange.setBounds(cell).
        var (t, v, c, _) = Setup();
        Click(c, v, 2, 2, KeyModifiers.Shift);
        c.BeginEdit(t.GetRow(4)!.GetCell("col")!, null);
        Assert.Equal((3, 2, 3, 2), Box(Assert.Single(t.SelectRange.Ranges)));
    }

    // ---- clipboard ----

    [Fact]
    public void Copy_writes_the_active_range_as_tab_separated_text()
    {
        var (t, v, c, h) = Setup();
        Click(c, v, 0, 0);
        Click(c, v, 1, 1, KeyModifiers.Shift);
        c.Copy();
        Assert.Equal("Oli Bob\t12\nMary May\t1", h.Clipboard);
    }

    [Fact]
    public void Paste_into_one_cell_keeps_the_size_of_the_pasted_block()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 1, 1);
        c.PasteText("7\tpink\n8\tgrey");
        Assert.Equal(7, t.GetRow(2)!.GetCell("age")!.Value);
        Assert.Equal("pink", t.GetRow(2)!.GetCell("col")!.Value);
        Assert.Equal(8, t.GetRow(3)!.GetCell("age")!.Value);
        Assert.Equal("grey", t.GetRow(3)!.GetCell("col")!.Value);
        Assert.Equal("orange", t.GetRow(4)!.GetCell("col")!.Value);
    }

    [Fact]
    public void Paste_into_a_larger_range_repeats_the_values()
    {
        // Upstream pasteParsers.range / pasteActions.range: item[i % itemLength], data[i % dataLength].
        var (t, v, c, _) = Setup();
        Click(c, v, 0, 2);
        Click(c, v, 3, 3, KeyModifiers.Shift);
        c.PasteText("a");
        foreach (var id in new[] { 1, 2, 3, 4 })
        {
            Assert.Equal("a", t.GetRow(id)!.GetCell("col")!.Value);
            Assert.Equal("a", t.GetRow(id)!.GetCell("dob")!.Value);
        }

        Assert.Equal("yellow", t.GetRow(5)!.GetCell("col")!.Value);
    }

    [Fact]
    public void Undo_restores_a_range_paste_in_one_step()
    {
        var (t, v, c, _) = Setup(o => o.History = true);
        Click(c, v, 0, 2);
        Click(c, v, 1, 3, KeyModifiers.Shift);
        c.PasteText("p\tq");
        Assert.Equal(1, t.History.UndoSize);
        t.History.Undo();
        Assert.Equal("red", t.GetRow(1)!.GetCell("col")!.Value);
        Assert.Equal("14/05/1982", t.GetRow(2)!.GetCell("dob")!.Value);
        t.History.Redo();
        Assert.Equal("q", t.GetRow(2)!.GetCell("dob")!.Value);
    }

    // ---- clearing (selectableRangeClearCells) ----

    [Fact]
    public void Delete_clears_the_active_range_only_with_the_option()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 0, 2);
        Click(c, v, 1, 2, KeyModifiers.Shift);
        Assert.False(c.KeyDown(GridKey.Delete, KeyModifiers.None));
        Assert.Equal("red", t.GetRow(1)!.GetCell("col")!.Value);

        var (t2, v2, c2, _) = Setup(o =>
        {
            o.SelectableRangeClearCells = true;
            o.SelectableRangeClearCellsValue = "";
            o.History = true;
        });
        Click(c2, v2, 0, 2);
        Click(c2, v2, 1, 2, KeyModifiers.Shift);
        Assert.True(c2.KeyDown(GridKey.Backspace, KeyModifiers.None));
        Assert.Equal("", t2.GetRow(1)!.GetCell("col")!.Value);
        Assert.Equal("", t2.GetRow(2)!.GetCell("col")!.Value);
        t2.History.Undo();
        Assert.Equal("red", t2.GetRow(1)!.GetCell("col")!.Value);
        Assert.Equal("blue", t2.GetRow(2)!.GetCell("col")!.Value);
    }

    // ---- range API (RangeComponent) ----

    [Fact]
    public void Range_data_cells_rows_and_columns()
    {
        var (t, _, _, _) = Setup();
        var range = t.SelectRange.AddRange(t.GetRow(2)!.GetCell("col")!, t.GetRow(1)!.GetCell("age")!);
        Assert.Equal((0, 1, 1, 2), Box(range));
        Assert.Same(t.GetRow(2)!.GetCell("col")!, range.StartCell);
        Assert.Same(t.GetRow(1)!.GetCell("age")!, range.TopLeft);
        Assert.Same(t.GetRow(2)!.GetCell("col")!, range.BottomRight);
        Assert.Equal(new[] { "age", "col" }, range.GetColumns().Select(col => col.Field));
        Assert.Equal(new object?[] { 1, 2 }, range.GetRows().Select(r => r.Index));
        Assert.Equal(4, range.GetCells().Count);
        var data = range.GetData();
        Assert.Equal(12, data[0]["age"]);
        Assert.Equal("blue", data[1]["col"]);
        Assert.Equal(2, t.SelectRange.GetRangesData().Count);
        Assert.Single(t.SelectRange.GetRanges(t.GetRow(2)!.GetCell("age")!));
        Assert.Equal(2, t.SelectRange.GetRanges(t.GetRow(1)!).Count);
        Assert.Empty(t.SelectRange.GetRanges(t.Columns.Leaves[4]));
    }

    [Fact]
    public void SetData_skips_cells_that_cannot_be_edited_and_raises_RangeEdited()
    {
        var (t, _, _, _) = Setup(o =>
        {
            o.History = true;
            o.Columns[2].Editor = null;
        });
        var range = t.SelectRange.AddRange(t.GetRow(1)!.GetCell("age")!, t.GetRow(2)!.GetCell("col")!);
        CellRange? edited = null;
        t.SelectRange.RangeEdited += (_, e) => edited = e.Range;
        range.SetData(new[] { new object?[] { 30, "x" }, new object?[] { 40 } });
        Assert.Same(range, edited);
        Assert.Equal(30, t.GetRow(1)!.GetCell("age")!.Value);
        Assert.Equal(40, t.GetRow(2)!.GetCell("age")!.Value);
        Assert.Equal("red", t.GetRow(1)!.GetCell("col")!.Value);
        Assert.Equal(2, range.GetModifiedCells().Count);
        Assert.Equal(1, t.History.UndoSize);
        t.History.Undo();
        Assert.Equal(12, t.GetRow(1)!.GetCell("age")!.Value);
        Assert.Equal(1, t.GetRow(2)!.GetCell("age")!.Value);
    }

    [Fact]
    public void Removing_the_active_range_activates_the_last_one_and_removed_ranges_refuse_changes()
    {
        var (t, _, _, _) = Setup();
        var first = t.SelectRange.ActiveRange!;
        var second = t.SelectRange.AddRange(t.GetRow(3)!.GetCell("age")!);
        second.Remove();
        Assert.Same(first, t.SelectRange.ActiveRange);
        Assert.Throws<InvalidOperationException>(() => second.SetBounds(t.GetRow(1)!.GetCell("age")!));
        first.Remove();
        Assert.Equal((0, 0, 0, 0), Box(Assert.Single(t.SelectRange.Ranges)));
    }

    [Fact]
    public void Ranges_keep_their_positions_when_the_rows_are_sorted()
    {
        // Upstream ranges hold row and column positions, not rows.
        var (t, v, c, _) = Setup();
        Click(c, v, 0, 1);
        t.Sort.SetSort("age", SortDirection.Desc);
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(4)!.GetCell("age")!, t.SelectRange.ActiveCell);
        Assert.Same(t.SelectRange.ActiveCell, v.FocusedCell);
    }

    [Fact]
    public void Frozen_rows_come_first_in_range_positions()
    {
        var (t, v, c, _) = Setup();
        t.GetRow(3)!.Freeze();
        v.Update();
        Assert.Same(t.GetRow(3)!.GetCell("name")!, t.SelectRange.ActiveCell);
        c.KeyDown(GridKey.Down, KeyModifiers.None);
        Assert.Same(t.GetRow(1)!.GetCell("name")!, t.SelectRange.ActiveCell);
    }

    [Fact]
    public void Focusing_a_cell_from_code_makes_it_the_only_range()
    {
        var (t, v, c, _) = Setup();
        Click(c, v, 2, 2, KeyModifiers.Shift);
        c.FocusCell(t.GetRow(5)!.GetCell("rating")!);
        Assert.Equal((4, 4, 4, 4), Box(Assert.Single(t.SelectRange.Ranges)));
    }

    [Fact]
    public void Painting_ranges_highlights_headers_and_cells()
    {
        var (t, v, c, _) = Setup();
        var before = new RecordingCanvas();
        GridPainter.Paint(before, v);
        Click(c, v, 0, 0);
        Click(c, v, 2, 2, KeyModifiers.Shift);
        var after = new RecordingCanvas();
        GridPainter.Paint(after, v);
        Assert.True(after.Fills > before.Fills);
        Assert.Equal(0, after.ClipDepth);
    }
}
