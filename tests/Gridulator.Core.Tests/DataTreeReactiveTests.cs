using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Gridulator.Core.Tests;

// Upstream ReactiveData.watchTreeChildren(): with reactiveData and dataTree, push/unshift/shift/pop/splice on a row's
// child array rebuild that row's children (rebuildTree), and the child rows' data is watched like the top-level rows.
public class DataTreeReactiveTests
{
    public sealed class Node : INotifyPropertyChanged
    {
        private string _name = "";
        private ObservableCollection<Node>? _children;

        public Node(string name, params Node[] children)
        {
            _name = name;
            if (children.Length > 0) _children = new ObservableCollection<Node>(children);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                Changed();
            }
        }

        public ObservableCollection<Node>? Children
        {
            get => _children;
            set
            {
                _children = value;
                Changed();
            }
        }

        private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private static (GridTable Table, ObservableCollection<Node> Data) Create()
    {
        var data = new ObservableCollection<Node>
        {
            new("A", new Node("A1"), new Node("A2", new Node("A2a"))),
            new("B"),
        };
        var t = new GridTable(new TableOptions
        {
            DataTree = true,
            DataTreeChildField = "Children",
            DataTreeStartExpanded = true,
            SelectableRows = true,
            Columns = new List<ColumnDefinition> { new("Name", "Name") },
            Data = data,
        });
        return (t, data);
    }

    private static string[] Shown(GridTable t) => t.RowManager.DisplayRows.OfType<Row>().Select(r => (string)r.GetValue("Name")!).ToArray();

    private static Row Find(GridTable t, string name) => t.RowManager.DisplayRows.OfType<Row>().Single(r => (string)r.GetValue("Name")! == name);

    [Fact]
    public void Adding_and_removing_children_in_the_collection_updates_the_tree()
    {
        var (t, data) = Create();
        Assert.Equal(new[] { "A", "A1", "A2", "A2a", "B" }, Shown(t));

        data[0].Children!.Insert(0, new Node("A0"));
        Assert.Equal(new[] { "A", "A0", "A1", "A2", "A2a", "B" }, Shown(t));

        data[0].Children!.RemoveAt(1); // A1
        Assert.Equal(new[] { "A", "A0", "A2", "A2a", "B" }, Shown(t));

        data[0].Children![1].Children!.Add(new Node("A2b")); // grandchildren are watched too
        Assert.Equal(new[] { "A", "A0", "A2", "A2a", "A2b", "B" }, Shown(t));
    }

    [Fact]
    public void Rows_of_children_that_stay_keep_their_state()
    {
        var (t, data) = Create();
        var a2 = Find(t, "A2");
        t.DataTree.Collapse(a2);
        Find(t, "A1").Select();
        Assert.Single(t.Selection.SelectedRows);

        data[0].Children!.Add(new Node("A3"));
        Assert.Same(a2, Find(t, "A2"));
        Assert.False(a2.IsTreeExpanded);
        Assert.Equal(new[] { "A", "A1", "A2", "A3", "B" }, Shown(t));
        Assert.Single(t.Selection.SelectedRows);
    }

    [Fact]
    public void A_removed_child_leaves_the_selection()
    {
        var (t, data) = Create();
        var a1 = Find(t, "A1");
        a1.Select();
        Assert.Single(t.Selection.SelectedRows);
        data[0].Children!.RemoveAt(0);
        Assert.Empty(t.Selection.SelectedRows);
        Assert.True(a1.IsDeleted);
    }

    [Fact]
    public void Child_item_property_changes_redraw_the_row()
    {
        var (t, data) = Create();
        var redraws = 0;
        t.Invalidated += (_, _) => redraws++;
        data[0].Children![0].Name = "Renamed";
        Assert.True(redraws > 0);
        Assert.Contains("Renamed", Shown(t));
    }

    [Fact]
    public void Setting_the_child_field_to_another_collection_follows_it()
    {
        var (t, data) = Create();
        var replacement = new ObservableCollection<Node> { new("X1") };
        data[0].Children = replacement;
        Assert.Equal(new[] { "A", "X1", "B" }, Shown(t));

        replacement.Add(new Node("X2")); // the new collection is watched
        Assert.Equal(new[] { "A", "X1", "X2", "B" }, Shown(t));

        data[0].Children = null; // upstream initializeRow: no child array = no children
        Assert.Equal(new[] { "A", "B" }, Shown(t));
    }

    [Fact]
    public void A_row_without_children_gets_them_when_the_field_is_set()
    {
        var (t, data) = Create();
        data[1].Children = new ObservableCollection<Node> { new("B1") };
        t.DataTree.Expand(Find(t, "B"));
        Assert.Equal(new[] { "A", "A1", "A2", "A2a", "B", "B1" }, Shown(t));
    }

    [Fact]
    public void Grid_changes_are_written_once()
    {
        var (t, data) = Create();
        var a = Find(t, "A");
        t.DataTree.AddChild(a, new Node("A3"));
        Assert.Equal(3, data[0].Children!.Count);
        Assert.Equal(new[] { "A", "A1", "A2", "A2a", "A3", "B" }, Shown(t));

        t.DeleteRow(Find(t, "A1"));
        Assert.Equal(new[] { "A2", "A3" }, data[0].Children!.Select(n => n.Name));
        Assert.Equal(new[] { "A", "A2", "A2a", "A3", "B" }, Shown(t));
    }

    [Fact]
    public void Plain_lists_are_not_watched()
    {
        var data = new List<Dictionary<string, object?>>
        {
            new() { ["name"] = "A", ["_children"] = new List<Dictionary<string, object?>> { new() { ["name"] = "A1" } } },
        };
        var t = new GridTable(new TableOptions
        {
            DataTree = true,
            DataTreeStartExpanded = true,
            Columns = new List<ColumnDefinition> { new("Name", "name") },
            Data = data,
        });
        ((List<Dictionary<string, object?>>)data[0]["_children"]!).Add(new() { ["name"] = "A2" });
        Assert.Equal(2, t.RowManager.DisplayRows.Count); // like upstream without reactiveData: no change until redrawn
    }

    [Fact]
    public void An_empty_child_collection_still_shows_the_expand_control_like_upstream()
    {
        // Upstream initializeRow: any array, even empty, counts as children (the control is shown).
        var (t, data) = Create();
        data[1].Children = new ObservableCollection<Node>();
        Assert.True(t.DataTree.HasChildren(Find(t, "B")));
    }

    [Fact]
    public void BindingList_children_are_followed()
    {
        var children = new BindingList<Dictionary<string, object?>> { new() { ["name"] = "A1" } };
        var data = new ObservableCollection<Dictionary<string, object?>> { new() { ["name"] = "A", ["_children"] = children } };
        var t = new GridTable(new TableOptions
        {
            DataTree = true,
            DataTreeStartExpanded = true,
            Columns = new List<ColumnDefinition> { new("Name", "name") },
            Data = data,
        });
        children.Add(new Dictionary<string, object?> { ["name"] = "A2" });
        Assert.Equal(new[] { "A", "A1", "A2" }, t.RowManager.DisplayRows.OfType<Row>().Select(r => (string)r.GetValue("name")!));
        children.RemoveAt(0);
        Assert.Equal(new[] { "A", "A2" }, t.RowManager.DisplayRows.OfType<Row>().Select(r => (string)r.GetValue("name")!));
    }
}
