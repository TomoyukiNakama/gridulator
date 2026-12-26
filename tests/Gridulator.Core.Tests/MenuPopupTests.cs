using Gridulator.Input;
using Gridulator.Layout;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// Tabulator Menu and Popup modules: which option opens for which pointer action, menu item shape (label, action,
/// disabled, separator, submenu), the function forms, menuOpened/menuClosed and popupOpened/popupClosed, and the
/// header menu button.
/// </summary>
public class MenuPopupTests
{
    private static (GridTable T, GridView V, GridController C, FakeHost H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var h = new FakeHost();
        return (t, v, new GridController(v, h), h);
    }

    private static void Click(GridController c, double x, double y, PointerButton button = PointerButton.Left, int clicks = 1)
    {
        c.PointerDown(x, y, button, KeyModifiers.None, clicks);
        c.PointerUp(x, y, button, KeyModifiers.None);
    }

    private static void DoubleClick(GridController c, double x, double y)
    {
        Click(c, x, y);
        Click(c, x, y, clicks: 2);
    }

    private static double RowY(GridView v, int index) => v.GetRowViewTop(index) + 3;

    private static List<GridMenuItem> Items(params string[] labels) => labels.Select(l => new GridMenuItem(l, (Action<GridComponent>?)null)).ToList();

    // ---------------- menus: when they open ----------------

    [Fact]
    public void Row_context_menu_opens_on_right_click_release_with_the_row()
    {
        var (t, v, c, h) = Setup(o => o.RowContextMenu = Items("Row Action"));
        var opened = new List<GridComponent>();
        t.MenuOpened += (_, e) => opened.Add(e.Component);

        Click(c, 150, RowY(v, 1), PointerButton.Right);

        var (menu, x, y) = Assert.Single(h.Menus);
        Assert.Equal(GridComponentKind.Row, menu.Target.Kind);
        Assert.Equal(2, menu.Target.Row!.Index);
        Assert.Equal("age", menu.Target.Cell!.Field); // the cell under the pointer
        Assert.Same(menu.Target.Row, menu.Target.Component);
        Assert.Equal("Row Action", Assert.Single(menu.Entries).Text);
        Assert.Equal((150, RowY(v, 1)), (x, y));
        Assert.Same(menu.Target, Assert.Single(opened));
    }

    [Fact]
    public void Context_menu_needs_press_and_release_on_the_same_cell_and_does_not_select()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.RowContextMenu = Items("A");
            o.SelectableRows = true;
        });
        c.PointerDown(150, RowY(v, 1), PointerButton.Right, KeyModifiers.None, 1);
        c.PointerUp(150, RowY(v, 2), PointerButton.Right, KeyModifiers.None);
        Assert.Empty(h.Menus);

        Click(c, 150, RowY(v, 1), PointerButton.Right);
        Assert.Single(h.Menus);
        Assert.Empty(t.Selection.SelectedRows);
        Assert.Null(v.FocusedCell);
    }

    [Fact]
    public void Cell_context_menu_wins_over_the_row_menu()
    {
        // Upstream dispatches cell-contextmenu before row-contextmenu; nestedMenuBlock stops the second menu.
        var (_, v, c, h) = Setup(o =>
        {
            o.RowContextMenu = Items("Row");
            o.Columns[0].ContextMenu = Items("Cell");
        });

        Click(c, 50, RowY(v, 0), PointerButton.Right);
        var menu = Assert.Single(h.Menus).Menu;
        Assert.Equal(GridComponentKind.Cell, menu.Target.Kind);
        Assert.Equal("name", menu.Target.Cell!.Field);
        Assert.Equal("Cell", menu.Entries[0].Text);

        Click(c, 150, RowY(v, 0), PointerButton.Right); // a column without a cell menu
        Assert.Equal("Row", h.Menus[1].Menu.Entries[0].Text);
    }

    [Fact]
    public void Menu_function_gets_the_component_and_an_empty_result_opens_nothing()
    {
        GridComponent? seen = null;
        var (_, v, c, h) = Setup(o =>
        {
            o.Columns[0].ContextMenuFunction = comp =>
            {
                seen = comp;
                return comp.Row!.Index is 1 ? new List<GridMenuItem>() : null;
            };
            o.RowContextMenuFunction = comp => Items("Row " + comp.Row!.Index);
        });

        Click(c, 50, RowY(v, 0), PointerButton.Right);

        // Upstream loadMenu returns before blocking nested menus when the list is empty, so the row menu still opens.
        Assert.Equal(GridComponentKind.Cell, seen!.Kind);
        Assert.Equal("Row 1", Assert.Single(h.Menus).Menu.Entries[0].Text);
    }

    [Fact]
    public void Function_form_takes_precedence_over_the_list()
    {
        var (_, v, c, h) = Setup(o =>
        {
            o.RowContextMenu = Items("List");
            o.RowContextMenuFunction = _ => Items("Function");
        });
        Click(c, 50, RowY(v, 0), PointerButton.Right);
        Assert.Equal("Function", h.Menus[0].Menu.Entries[0].Text);
    }

    [Fact]
    public void Click_menu_opens_instead_of_the_editor_but_selection_and_events_still_happen()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.SelectableRows = true;
            o.Columns[0].Editor = "input";
            o.Columns[0].ClickMenu = Items("Cell click");
        });
        var events = new List<string>();
        t.CellClick += (_, _) => events.Add("cell");
        t.RowClick += (_, _) => events.Add("row");

        Click(c, 50, RowY(v, 0));

        Assert.Equal("Cell click", Assert.Single(h.Menus).Menu.Entries[0].Text);
        Assert.Null(t.Edit.EditingCell); // Differs from Tabulator: upstream opens the editor as well.
        Assert.Equal(new[] { "cell", "row" }, events);
        Assert.Single(t.Selection.SelectedRows);
    }

    [Fact]
    public void Row_click_menu_and_double_click_menu()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.EditTriggerEvent = EditTrigger.DoubleClick;
            o.Columns[0].Editor = "input";
            o.RowClickMenu = Items("Click");
            o.RowDblClickMenu = Items("Double");
        });

        DoubleClick(c, 50, RowY(v, 0));

        Assert.Equal(new[] { "Click", "Double" }, h.Menus.Select(m => m.Menu.Entries[0].Text));
        Assert.Null(t.Edit.EditingCell); // the double-click menu replaces the double-click editor
    }

    [Fact]
    public void Double_click_without_a_menu_still_starts_the_editor()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.EditTriggerEvent = EditTrigger.DoubleClick;
            o.Columns[0].Editor = "input";
            o.RowContextMenu = Items("Context only");
        });
        DoubleClick(c, 50, RowY(v, 0));
        Assert.Empty(h.Menus);
        Assert.NotNull(t.Edit.EditingCell);
    }

    [Fact]
    public void Header_context_click_and_double_click_menus_get_the_column()
    {
        var (t, _, c, h) = Setup(o =>
        {
            o.Columns[1].HeaderContextMenu = Items("Context");
            o.Columns[1].HeaderClickMenu = Items("Click");
            o.Columns[1].HeaderDblClickMenu = Items("Double");
        });

        Click(c, 150, 5, PointerButton.Right);
        Assert.Equal(GridComponentKind.Column, h.Menus[0].Menu.Target.Kind);
        Assert.Equal("age", h.Menus[0].Menu.Target.Column!.Field);
        Assert.Null(h.Menus[0].Menu.Target.Row);
        Assert.Equal("Context", h.Menus[0].Menu.Entries[0].Text);

        Click(c, 150, 5);
        Assert.Equal("Click", h.Menus[1].Menu.Entries[0].Text);
        Assert.Equal(SortDirection.Asc, t.GetColumn("age")!.SortDirection); // the click still sorts (both upstream listeners run)

        Click(c, 150, 5, clicks: 2);
        Assert.Equal("Double", h.Menus[2].Menu.Entries[0].Text);
        Assert.Equal(3, h.Menus.Count);
    }

    [Fact]
    public void Group_menus_get_the_group_and_the_click_still_toggles()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.GroupBy = new[] { "rating" };
            o.GroupContextMenu = Items("Context");
            o.GroupClickMenu = Items("Click");
        });
        var group = (GroupRow)v.Rows[0];

        Click(c, 50, RowY(v, 0), PointerButton.Right);
        Assert.Equal(GridComponentKind.Group, h.Menus[0].Menu.Target.Kind);
        Assert.Same(group, h.Menus[0].Menu.Target.Group);
        Assert.True(group.IsVisible);

        Click(c, 50, RowY(v, 0));
        Assert.Equal("Click", h.Menus[1].Menu.Entries[0].Text);
        Assert.False(group.IsVisible);
    }

    [Fact]
    public void Nothing_opens_when_the_open_editor_cannot_be_committed()
    {
        var (_, v, c, h) = Setup(o => o.RowContextMenu = Items("A"));
        h.CommitResult = false;
        Click(c, 50, RowY(v, 0), PointerButton.Right);
        Assert.Empty(h.Menus);
    }

    [Fact]
    public void Context_menu_key_opens_the_menu_of_the_focused_cell_below_it()
    {
        // Upstream has no keyboard access to menus; Gridulator adds the context-menu key and Shift+F10.
        var (t, v, c, h) = Setup(o =>
        {
            o.Columns[2].ContextMenu = Items("Cell");
            o.Keybindings = false; // not a keybinding: it works like a right click
        });
        Assert.False(c.KeyDown(GridKey.ContextMenu, KeyModifiers.None)); // no focused cell

        var cell = t.GetRow(3)!.GetCell("col")!;
        c.FocusCell(cell);
        Assert.True(c.KeyDown(GridKey.ContextMenu, KeyModifiers.None));

        var (menu, x, y) = Assert.Single(h.Menus);
        Assert.Same(cell, menu.Target.Cell);
        var rect = v.GetCellRect(cell);
        Assert.Equal((rect.X, rect.Bottom), (x, y));
    }

    // ---------------- menus: items ----------------

    [Fact]
    public void Items_resolve_labels_disabled_states_separators_and_submenus()
    {
        var ran = new List<string>();
        var (_, v, c, h) = Setup(o => o.RowContextMenu = new List<GridMenuItem>
        {
            new() { LabelFunction = comp => "Delete row " + comp.Row!.Index, Action = comp => ran.Add("delete " + comp.Row!.Index) },
            GridMenuItem.CreateSeparator(),
            new("Disabled", _ => ran.Add("disabled")) { Disabled = true },
            new("Disabled by function", _ => ran.Add("df")) { DisabledFunction = comp => comp.Row!.Index is 1 },
            new("More", new List<GridMenuItem> { new("Child", comp => ran.Add("child " + comp.Row!.Index)) }) { Action = _ => ran.Add("parent") },
        });

        Click(c, 50, RowY(v, 0), PointerButton.Right);
        var e = h.Menus[0].Menu.Entries;

        Assert.Equal(5, e.Count);
        Assert.Equal("Delete row 1", e[0].Text);
        Assert.True(e[0].Enabled);
        Assert.True(e[1].IsSeparator);
        Assert.False(e[2].Enabled);
        Assert.False(e[3].Enabled);
        Assert.Equal("Child", Assert.Single(e[4].Children).Text);

        foreach (var entry in e) entry.Invoke();
        e[4].Children[0].Invoke();

        // Disabled items and items with a submenu do not run their action (upstream loadMenu click handlers).
        Assert.Equal(new[] { "delete 1", "child 1" }, ran);
    }

    [Fact]
    public void Null_label_shows_as_empty_text_and_null_items_are_skipped()
    {
        var (_, v, c, h) = Setup(o => o.RowContextMenu = new List<GridMenuItem> { new(), null! });
        Click(c, 50, RowY(v, 0), PointerButton.Right);
        Assert.Equal(string.Empty, Assert.Single(h.Menus[0].Menu.Entries).Text);
    }

    [Fact]
    public void MenuClosed_is_raised_once_with_the_component()
    {
        var (t, v, c, h) = Setup(o => o.RowContextMenu = Items("A"));
        var closed = new List<GridComponent>();
        t.MenuClosed += (_, e) => closed.Add(e.Component);
        Click(c, 50, RowY(v, 0), PointerButton.Right);
        var menu = h.Menus[0].Menu;
        Assert.Same(menu, t.Menu.Current);

        menu.NotifyClosed();
        menu.NotifyClosed();

        Assert.Same(menu.Target, Assert.Single(closed));
        Assert.Null(t.Menu.Current);
    }

    // ---------------- header menu button ----------------

    [Fact]
    public void Header_menu_button_is_hit_tested_opens_the_header_menu_and_does_not_sort()
    {
        var headerClicks = 0;
        var (t, v, c, h) = Setup(o => o.Columns[1].HeaderMenu = Items("Hide column"));
        t.HeaderClick += (_, _) => headerClicks++;
        var age = t.GetColumn("age")!;
        var button = v.GetHeaderMenuButtonRect(age);

        Assert.False(button.IsEmpty);
        Assert.True(v.GetHeaderMenuButtonRect(t.GetColumn("name")!).IsEmpty);
        Assert.Equal(v.GetHeaderRect(age).X + t.Theme.HeaderPadding, button.X); // before the title, as upstream
        Assert.Equal(HitArea.HeaderMenuButton, v.HitTest(button.X + 2, button.Y + 5).Area);

        Click(c, button.X + 2, button.Y + 5);

        var menu = Assert.Single(h.Menus).Menu;
        Assert.Same(age, menu.Target.Column);
        Assert.Equal(SortDirection.None, age.SortDirection);
        Assert.Equal(0, headerClicks); // upstream stops propagation on the button
    }

    [Fact]
    public void Header_popup_alone_also_draws_the_button_and_layout_makes_room_for_it()
    {
        var t = TestData.PeopleTable(o => o.Columns[0].HeaderPopup = "Info");
        var plain = TestData.PeopleTable();
        var name = t.GetColumn("name")!;
        var expected = ColumnLayout.HeaderWidth(plain, plain.GetColumn("name")!, ApproximateTextMeasurer.Instance) + MenuModule.DefaultHeaderButtonWidth;
        Assert.Equal(expected, ColumnLayout.HeaderWidth(t, name, ApproximateTextMeasurer.Instance));

        var v = new GridView(t);
        v.SetViewport(800, 400);
        var h = new FakeHost();
        var c = new GridController(v, h);
        var b = v.GetHeaderMenuButtonRect(name);
        Click(c, b.X + 2, b.Y + 5);
        Assert.Equal("Info", Assert.Single(h.Popups).Popup.Content);
    }

    [Fact]
    public void Header_button_is_painted_as_three_dots_or_the_icon_text()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[0].HeaderMenu = Items("A");
            o.Columns[1].HeaderMenu = Items("B");
            o.Columns[1].HeaderMenuIcon = "≡";
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var canvas = new EllipseCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Equal(3, canvas.Ellipses);
        Assert.Contains("≡", canvas.Texts);
    }

    // ---------------- popups ----------------

    [Fact]
    public void Row_context_popup_shows_text_and_raises_opened_and_closed()
    {
        var (t, v, c, h) = Setup(o => o.RowContextPopup = "Row details");
        var log = new List<string>();
        t.PopupOpened += (_, e) => log.Add("opened " + e.Component.Row!.Index);
        t.PopupClosed += (_, e) => log.Add("closed " + e.Component.Row!.Index);

        Click(c, 50, RowY(v, 1), PointerButton.Right);
        var (popup, x, y) = Assert.Single(h.Popups);
        Assert.Equal("Row details", popup.Content);
        Assert.Equal((50, RowY(v, 1)), (x, y));
        popup.NotifyClosed();
        popup.NotifyClosed();

        Assert.Equal(new[] { "opened 2", "closed 2" }, log);
    }

    [Fact]
    public void Popup_function_may_return_any_content_and_null_shows_nothing()
    {
        var content = new object();
        var (_, v, c, h) = Setup(o => o.Columns[0].ClickPopupFunction = comp => comp.Row!.Index is 1 ? content : null);
        Click(c, 50, RowY(v, 0));
        Click(c, 50, RowY(v, 1));
        Assert.Same(content, Assert.Single(h.Popups).Popup.Content);
    }

    [Fact]
    public void Menu_wins_over_a_popup_for_the_same_action()
    {
        // Differs from Tabulator: upstream can open both; Gridulator opens one (cell before row, menu before popup).
        var (_, v, c, h) = Setup(o =>
        {
            o.RowContextMenu = Items("Menu");
            o.RowContextPopup = "Popup";
            o.Columns[0].ContextPopup = "Cell popup";
        });
        Click(c, 150, RowY(v, 0), PointerButton.Right);
        Assert.Single(h.Menus);
        Assert.Empty(h.Popups);

        Click(c, 50, RowY(v, 0), PointerButton.Right); // the cell popup comes before the row menu
        Assert.Equal("Cell popup", Assert.Single(h.Popups).Popup.Content);
    }

    [Fact]
    public void Double_click_popup_opens_on_double_click_only()
    {
        // Differs from Tabulator: upstream subscribes dblClickPopup to cell-click by mistake.
        var (_, v, c, h) = Setup(o => o.Columns[0].DblClickPopup = "Double");
        Click(c, 50, RowY(v, 0));
        Assert.Empty(h.Popups);
        DoubleClick(c, 50, RowY(v, 0));
        Assert.Single(h.Popups);
    }

    [Fact]
    public void Group_and_header_popups()
    {
        var (_, v, c, h) = Setup(o =>
        {
            o.GroupBy = new[] { "rating" };
            o.GroupDblClickPopupFunction = comp => "Group " + comp.Group!.Key;
            o.Columns[0].HeaderContextPopup = "Header";
        });
        DoubleClick(c, 50, RowY(v, 0));
        Click(c, 50, 5, PointerButton.Right);
        Assert.Equal(new object[] { "Group 5", "Header" }, h.Popups.Select(p => p.Popup.Content));
        Assert.Equal(GridComponentKind.Group, h.Popups[0].Popup.Target.Kind);
        Assert.Equal(GridComponentKind.Column, h.Popups[1].Popup.Target.Kind);
    }

    private sealed class EllipseCanvas : IGridCanvas
    {
        public int Ellipses { get; private set; }

        public List<string> Texts { get; } = new();

        public double MeasureWidth(string text, GridFont font) => ApproximateTextMeasurer.Instance.MeasureWidth(text, font);

        public double LineHeight(GridFont font) => ApproximateTextMeasurer.Instance.LineHeight(font);

        public void FillRectangle(GridRect rect, GridColor color) { }

        public void DrawRectangle(GridRect rect, GridColor color, double thickness) { }

        public void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness) { }

        public void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color) { }

        public void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness) { }

        public void FillEllipse(GridRect rect, GridColor color) => Ellipses++;

        public void FillRoundedRectangle(GridRect rect, double radius, GridColor color) { }

        public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false) => Texts.Add(text);

        public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
        {
            width = height = 0;
            return false;
        }

        public void DrawImage(string key, byte[] data, GridRect bounds) { }

        public double MeasureTextHeight(string text, GridFont font, double maxWidth) => ApproximateTextMeasurer.Instance.MeasureTextHeight(text, font, maxWidth);

        public void PushClip(GridRect rect) { }

        public void PopClip() { }
    }
}
