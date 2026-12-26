using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// Behaviour of Tabulator src/js/modules/DataTree/DataTree.js
public class DataTreeTests
{
    private static Dictionary<string, object?> Node(int id, string name, params Dictionary<string, object?>[] children)
    {
        var d = TestData.Row(("id", id), ("name", name));
        if (children.Length > 0) d["_children"] = children.ToList();
        return d;
    }

    private static GridTable Tree(Action<TableOptions>? configure = null)
    {
        var o = new TableOptions
        {
            DataTree = true,
            Columns = new List<ColumnDefinition> { new("Name", "name") { Width = 200 }, new("Id", "id") { Width = 60 } },
            Data = new[]
            {
                Node(1, "Oli", Node(11, "Zed"), Node(12, "Amy", Node(121, "Kid"))),
                Node(2, "Mary"),
                Node(3, "Bob", Node(31, "Cal")),
            },
        };
        configure?.Invoke(o);
        return new GridTable(o);
    }

    private static int[] Shown(GridTable t) => t.RowManager.DisplayRows.OfType<Row>().Select(r => Convert.ToInt32(r.Index, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    [Fact]
    public void SelectPropagate_selects_and_deselects_all_children_even_collapsed()
    {
        // Upstream SelectRow childRowSelection: dataTree.getChildren(row, true, true), each selected with _selectRow,
        // which propagates again to the grandchildren.
        var t = Tree(o =>
        {
            o.SelectableRows = true;
            o.DataTreeSelectPropagate = true;
        });
        var oli = t.GetRow(1)!;
        t.Selection.Select(oli);
        Assert.Equal(new object?[] { 1, 11, 12, 121 }, t.Selection.SelectedRows.Select(r => r.Index));

        t.Sort.SetSort("name", SortDirection.Asc); // a refresh keeps the selected children of an active row
        Assert.Equal(4, t.Selection.SelectedRows.Count);

        var removed = new List<Row>();
        t.RowSelectionChanged += (_, e) => removed.AddRange(e.Removed);
        t.Selection.Deselect(oli);
        Assert.Empty(t.Selection.SelectedRows);
        Assert.Equal(4, removed.Count);
    }

    [Fact]
    public void Without_SelectPropagate_only_the_row_is_selected()
    {
        var t = Tree(o => o.SelectableRows = true);
        t.Selection.Select(t.GetRow(1)!);
        Assert.Single(t.Selection.SelectedRows);
    }

    [Fact]
    public void ChildColumnCalcs_count_the_shown_child_rows()
    {
        // Upstream ColumnCalcs.rowsToData: with dataTreeChildColumnCalcs, rows of open parents follow their parent.
        static GridTable Make(bool child) => Tree(o =>
        {
            o.Columns[1].BottomCalc = "count";
            o.DataTreeChildColumnCalcs = child;
        });
        var t = Make(true);
        Assert.Equal(3, t.Calcs.BottomRow!.ValueMap[t.GetColumn("id")!]);
        t.GetRow(1)!.TreeExpand();
        Assert.Equal(5, t.Calcs.BottomRow!.ValueMap[t.GetColumn("id")!]);

        var off = Make(false);
        off.GetRow(1)!.TreeExpand();
        Assert.Equal(3, off.Calcs.BottomRow!.ValueMap[off.GetColumn("id")!]);
    }

    [Fact]
    public void Expand_and_collapse_elements_replace_the_default_control()
    {
        var t = Tree(o =>
        {
            o.DataTreeExpandElement = "▶";
            o.DataTreeCollapseElement = "▼";
        });
        var v = new GridView(t);
        v.SetViewport(400, 300);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Equal(2, canvas.Texts.Count(x => x == "▶"));
        t.GetRow(1)!.TreeExpand();
        canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains("▼", canvas.Texts);
    }

    [Fact]
    public void Children_start_collapsed_and_expand_in_data_order()
    {
        var t = Tree();
        Assert.Equal(new[] { 1, 2, 3 }, Shown(t));
        Assert.Equal(3, t.GetDataCount()); // children are not top-level rows (upstream)
        var oli = t.GetRow(1)!;
        Assert.True(oli.HasTreeChildren);
        Assert.False(t.GetRow(2)!.HasTreeChildren);
        oli.TreeExpand();
        Assert.Equal(new[] { 1, 11, 12, 2, 3 }, Shown(t));
        oli.TreeChildren[1].TreeExpand();
        Assert.Equal(new[] { 1, 11, 12, 121, 2, 3 }, Shown(t));
        var kid = t.RowManager.DisplayRows.OfType<Row>().Single(r => Equals(r.Index, 121));
        Assert.Equal(2, kid.TreeLevel);
        Assert.Equal(12, kid.TreeParent!.Index);
        oli.TreeCollapse();
        Assert.Equal(new[] { 1, 2, 3 }, Shown(t));
    }

    [Fact]
    public void Start_expanded_option_and_function()
    {
        Assert.Equal(new[] { 1, 11, 12, 121, 2, 3, 31 }, Shown(Tree(o => o.DataTreeStartExpanded = true)));
        var onlyTop = Tree(o => o.DataTreeStartExpandedFunction = (_, level) => level == 0);
        Assert.Equal(new[] { 1, 11, 12, 2, 3, 31 }, Shown(onlyTop));
    }

    [Fact]
    public void Expand_and_collapse_raise_events()
    {
        var t = Tree();
        var log = new List<string>();
        t.DataTree.RowExpanded += (_, e) => log.Add("+" + e.Row.Index);
        t.DataTree.RowCollapsed += (_, e) => log.Add("-" + e.Row.Index);
        t.GetRow(3)!.TreeToggle();
        t.GetRow(3)!.TreeToggle();
        t.GetRow(2)!.TreeToggle(); // no children: nothing happens
        Assert.Equal(new[] { "+3", "-3" }, log);
    }

    [Fact]
    public void Sort_applies_to_children_when_dataTreeSort()
    {
        var t = Tree(o => o.DataTreeStartExpanded = true);
        t.Sort.SetSort("name", SortDirection.Asc);
        Assert.Equal(new[] { 3, 31, 2, 1, 12, 121, 11 }, Shown(t));
        var unsorted = Tree(o =>
        {
            o.DataTreeStartExpanded = true;
            o.DataTreeSort = false;
        });
        unsorted.Sort.SetSort("name", SortDirection.Asc);
        Assert.Equal(new[] { 3, 31, 2, 1, 11, 12, 121 }, Shown(unsorted));
    }

    [Fact]
    public void Filter_applies_to_children_and_parent_must_match()
    {
        var t = Tree(o => o.DataTreeStartExpanded = true);
        t.Filter.SetFilter("id", "<", 20);
        Assert.Equal(new[] { 1, 11, 12, 2, 3 }, Shown(t)); // 121 and 31 are filtered out; parents are judged on their own data
        t.Filter.SetFilter("name", "like", "o");
        Assert.Equal(new[] { 1, 3 }, Shown(t)); // a matching child (none here) cannot pull in a non-matching parent
    }

    [Fact]
    public void Deleting_child_updates_parent_data()
    {
        var t = Tree(o => o.DataTreeStartExpanded = true);
        var bob = t.GetRow(3)!;
        var cal = bob.TreeChildren.Single();
        t.DeleteRow(cal);
        Assert.False(bob.HasTreeChildren);
        Assert.False(((IDictionary<string, object?>)bob.Data).ContainsKey("_children")); // upstream deletes the field
        Assert.Equal(new[] { 1, 11, 12, 121, 2, 3 }, Shown(t));
        t.DeleteRow(t.GetRow(1)!.TreeChildren[0]);
        Assert.Single((System.Collections.IList)((IDictionary<string, object?>)t.GetRow(1)!.Data)["_children"]!);
    }

    [Fact]
    public void AddChild_creates_child_field()
    {
        var t = Tree();
        var mary = t.GetRow(2)!;
        var child = t.DataTree.AddChild(mary, TestData.Row(("id", 21), ("name", "New")));
        Assert.True(mary.HasTreeChildren);
        Assert.Equal(1, child.TreeLevel);
        mary.TreeExpand();
        Assert.Equal(new[] { 1, 2, 21, 3 }, Shown(t));
    }

    [Fact]
    public void Clicking_tree_control_toggles_without_selecting()
    {
        var t = Tree(o => o.SelectableRows = true);
        var view = new GridView(t);
        view.SetViewport(400, 300);
        var host = new FakeHost();
        var controller = new GridController(view, host);
        var oli = t.GetRow(1)!;
        var control = view.GetTreeControlRect(oli.GetCell("name")!);
        Assert.False(control.IsEmpty);
        controller.PointerDown(control.X + 5, control.Y + 5, PointerButton.Left, KeyModifiers.None, 1);
        controller.PointerUp(control.X + 5, control.Y + 5, PointerButton.Left, KeyModifiers.None);
        Assert.True(oli.IsTreeExpanded);
        Assert.False(oli.IsSelected);
        Assert.Equal(5, view.Rows.Count);

        // Leaf rows have no control.
        Assert.True(view.GetTreeControlRect(t.GetRow(2)!.GetCell("name")!).IsEmpty);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, view);
        Assert.Contains("Zed", canvas.Texts);
        Assert.Equal(0, canvas.ClipDepth);
    }

    [Fact]
    public void Child_content_is_indented_by_level()
    {
        var t = Tree(o => o.DataTreeStartExpanded = true);
        var kid = t.RowManager.DisplayRows.OfType<Row>().Single(r => Equals(r.Index, 121));
        var oli = t.GetRow(1)!;
        var mary = t.GetRow(2)!;
        Assert.Equal(0, t.DataTree.ContentOffset(mary));
        Assert.Equal(16, t.DataTree.ContentOffset(oli)); // control 11 + margin 5
        Assert.Equal((2 * 9) + 12, t.DataTree.ContentOffset(kid)); // indent + branch 7 + margin 5
    }

    [Fact]
    public void Pagination_counts_child_rows()
    {
        var t = Tree(o =>
        {
            o.DataTreeStartExpanded = true;
            o.Pagination = true;
            o.PaginationSize = 3;
        });
        Assert.Equal(new[] { 1, 11, 12 }, Shown(t));
        Assert.Equal(3, t.Pages.MaxPage);
    }

    // ---------- #22: typed child collections ----------
    // Upstream addTreeChild replaces a missing child field with a new array. In C# the new collection must have the
    // type the property needs, or setting it throws.

    public sealed class TypedNode
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public System.Collections.ObjectModel.ObservableCollection<TypedNode>? Children { get; set; }
    }

    public sealed class InterfaceNode
    {
        public int Id { get; set; }
        public IList<InterfaceNode>? Children { get; set; }
    }

    public sealed class EnumerableNode
    {
        public int Id { get; set; }
        public IEnumerable<EnumerableNode>? Children { get; set; }
    }

    public sealed class ArrayNode
    {
        public int Id { get; set; }
        public ArrayNode[]? Children { get; set; }
    }

    private static GridTable TypedTree(params object[] data) => new(new TableOptions
    {
        DataTree = true,
        DataTreeChildField = "Children",
        Columns = new List<ColumnDefinition> { new("Id", "Id") },
        Data = data,
    });

    [Fact]
    public void AddChild_to_null_ObservableCollection_property_creates_an_ObservableCollection()
    {
        var parent = new TypedNode { Id = 1 };
        var t = TypedTree(parent);
        var child = t.DataTree.AddChild(t.GetRow(1)!, new TypedNode { Id = 11 });
        Assert.NotNull(parent.Children);
        Assert.Equal(11, Assert.Single(parent.Children!).Id);
        Assert.Same(parent.Children![0], child.Data);

        // Further children go into the same collection (the IList branch).
        var first = parent.Children;
        t.DataTree.AddChild(t.GetRow(1)!, new TypedNode { Id = 10 }, top: true);
        Assert.Same(first, parent.Children);
        Assert.Equal(new[] { 10, 11 }, parent.Children!.Select(c => c.Id));
    }

    [Fact]
    public void AddChild_to_null_interface_properties_creates_List_of_T()
    {
        var parent = new InterfaceNode { Id = 1 };
        var t = TypedTree(parent);
        t.DataTree.AddChild(t.GetRow(1)!, new InterfaceNode { Id = 11 });
        Assert.IsType<List<InterfaceNode>>(parent.Children);

        var p2 = new EnumerableNode { Id = 2 };
        var t2 = TypedTree(p2);
        t2.DataTree.AddChild(t2.GetRow(2)!, new EnumerableNode { Id = 21 });
        Assert.Equal(21, Assert.Single(Assert.IsType<List<EnumerableNode>>(p2.Children)).Id);
    }

    [Fact]
    public void AddChild_and_delete_child_with_array_property_keep_an_array()
    {
        var parent = new ArrayNode { Id = 1 };
        var t = TypedTree(parent);
        var row = t.GetRow(1)!;
        t.DataTree.AddChild(row, new ArrayNode { Id = 11 });
        t.DataTree.AddChild(row, new ArrayNode { Id = 12 });
        t.DataTree.AddChild(row, new ArrayNode { Id = 10 }, top: true);
        Assert.Equal(new[] { 10, 11, 12 }, parent.Children!.Select(c => c.Id));

        // Deleting a child writes a smaller array back (upstream splices the array).
        t.DeleteRow(row.TreeChildren[1]);
        Assert.Equal(new[] { 10, 12 }, parent.Children!.Select(c => c.Id));
        Assert.Equal(new object[] { 10, 12 }, row.TreeChildren.Select(c => c.Index));

        // Deleting the last child clears the field (upstream deletes it).
        t.DeleteRow(row.TreeChildren[0]);
        t.DeleteRow(row.TreeChildren[0]);
        Assert.Null(parent.Children);
        Assert.False(row.HasTreeChildren);
    }

    [Fact]
    public void Deleting_child_from_ObservableCollection_removes_it_in_place()
    {
        var kids = new System.Collections.ObjectModel.ObservableCollection<TypedNode> { new() { Id = 11 }, new() { Id = 12 } };
        var parent = new TypedNode { Id = 1, Children = kids };
        var t = TypedTree(parent);
        var row = t.GetRow(1)!;
        t.DeleteRow(row.TreeChildren[0]);
        Assert.Same(kids, parent.Children);
        Assert.Equal(12, Assert.Single(kids).Id);
    }

    [Fact]
    public void Array_child_field_in_a_dictionary_stays_an_array()
    {
        var parent = TestData.Row(("id", 1), ("name", "P"));
        parent["_children"] = new[] { TestData.Row(("id", 11), ("name", "A")) };
        var t = new GridTable(new TableOptions
        {
            DataTree = true,
            Columns = new List<ColumnDefinition> { new("Id", "id") },
            Data = new[] { parent },
        });
        t.DataTree.AddChild(t.GetRow(1)!, TestData.Row(("id", 12), ("name", "B")));
        var array = Assert.IsType<Dictionary<string, object?>[]>(parent["_children"]);
        Assert.Equal(2, array.Length);
    }
}
