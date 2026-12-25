using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Gridulator.Core.Tests;

/// <summary>
/// ReactiveData (Tabulator <c>reactiveData</c>, on by default here). Upstream watches the data array and row
/// properties; .NET uses INotifyCollectionChanged / IBindingList / INotifyPropertyChanged.
/// </summary>
public class ReactiveDataTests
{
    public sealed class Person : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private int _age;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public int Age
        {
            get => _age;
            set
            {
                if (_age == value) return;
                _age = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Age)));
            }
        }

        public int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;

        public override string ToString() => Name;
    }

    /// <summary>Stands in for a UI dispatcher: queued actions run when the test pumps them.</summary>
    private sealed class FakeUi
    {
        private readonly Queue<Action> _queue = new();

        public int Posted { get; private set; }

        public void Post(Action action)
        {
            lock (_queue)
            {
                Posted++;
                _queue.Enqueue(action);
            }
        }

        public void Pump()
        {
            while (true)
            {
                Action next;
                lock (_queue)
                {
                    if (_queue.Count == 0) return;
                    next = _queue.Dequeue();
                }

                next();
            }
        }
    }

    private static ObservableCollection<Person> People(params string[] names) =>
        new(names.Select((n, i) => new Person { Name = n, Age = 20 + i }));

    private static GridTable Table(object data, Action<TableOptions>? configure = null)
    {
        var options = new TableOptions
        {
            Data = (System.Collections.IEnumerable)data,
            Columns = { new ColumnDefinition("Name", "Name") { Editor = "input" }, new ColumnDefinition("Age", "Age") { BottomCalc = "sum" } },
        };
        configure?.Invoke(options);
        return new GridTable(options);
    }

    private static string[] Names(GridTable table, RowRange range = RowRange.All) =>
        table.GetRows(range).Select(r => ((Person)r.Data).Name).ToArray();

    private static void RunOnOtherThread(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.Start();
        thread.Join();
        if (error is not null) throw error;
    }

    // ------------------------------------------------------------ source -> grid

    [Fact]
    public void Collection_changes_appear_in_the_grid_in_source_order()
    {
        var people = People("a", "b", "c");
        var table = Table(people);

        people.Add(new Person { Name = "d" });            // upstream push
        people.Insert(0, new Person { Name = "z" });      // upstream unshift
        people.Insert(2, new Person { Name = "m" });      // upstream splice (insert)
        Assert.Equal(new[] { "z", "a", "m", "b", "c", "d" }, Names(table));

        people.RemoveAt(0);                               // upstream shift
        people.Remove(people.Single(p => p.Name == "b")); // upstream splice (delete)
        Assert.Equal(new[] { "a", "m", "c", "d" }, Names(table));

        people.Move(0, 3);
        Assert.Equal(new[] { "m", "c", "d", "a" }, Names(table));

        people[1] = new Person { Name = "x" };
        Assert.Equal(new[] { "m", "x", "d", "a" }, Names(table));
        Assert.Equal(new[] { "m", "x", "d", "a" }, Names(table, RowRange.Display));

        people.Clear();
        Assert.Empty(table.GetRows());
    }

    [Fact]
    public void Rows_keep_their_identity_and_selection_across_changes()
    {
        var people = People("a", "b");
        var table = Table(people, o => o.SelectableRows = true);
        var b = table.GetRows()[1];
        b.Select();
        people.Insert(0, new Person { Name = "c" });
        Assert.Same(b, table.GetRows()[2]);
        Assert.True(b.IsSelected);
    }

    [Fact]
    public void Added_rows_are_sorted_and_filtered_like_the_rest()
    {
        var people = People("b", "d");
        var table = Table(people, o => o.InitialSort = new List<SortSpec> { new("Name", SortDirection.Asc) });
        table.Filter.SetFilter("Name", "!=", "x");
        people.Add(new Person { Name = "a" });
        people.Add(new Person { Name = "x" });
        people.Add(new Person { Name = "c" });
        Assert.Equal(new[] { "a", "b", "c", "d" }, Names(table, RowRange.Active));
    }

    [Fact]
    public void Item_property_change_redraws_the_row_and_recalculates()
    {
        var people = People("a", "b");
        var table = Table(people);
        var updated = new List<Row>();
        table.RowUpdated += (_, e) => updated.Add(e.Row);
        var age = table.GetColumn("Age")!;
        var before = table.Calcs.BottomRow!.Values[age];

        people[0].Age += 100;

        Assert.Equal(table.GetRows()[0], Assert.Single(updated));
        Assert.Equal(Convert.ToDouble(before, CultureInfo.InvariantCulture) + 100, Convert.ToDouble(table.Calcs.BottomRow!.Values[age], CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Data_mutators_run_when_an_item_changes()
    {
        // Upstream: a watched key calls row.updateData, which applies "data" mutators.
        var people = People("a");
        var table = Table(people, o => o.Columns[0].Mutator = (v, _, _, _, _) => (v as string)?.ToUpperInvariant());
        Assert.Equal("A", people[0].Name);
        people[0].Name = "bob";
        Assert.Equal("BOB", people[0].Name);
        Assert.Equal("BOB", table.GetRows()[0].GetValue("Name"));
    }

    [Fact]
    public void Changes_are_not_reflected_when_reactive_data_is_off()
    {
        var people = People("a");
        var table = Table(people, o => o.ReactiveData = false);
        people.Add(new Person { Name = "b" });
        Assert.Single(table.GetRows());
        Assert.Equal(0, people[0].Subscribers);
    }

    // ------------------------------------------------------------ grid -> source

    [Fact]
    public void Edits_through_the_grid_are_written_back_without_echo()
    {
        var people = People("a", "b");
        var table = Table(people, o => o.History = true);
        var updated = 0;
        table.RowUpdated += (_, _) => updated++;

        table.UpdateRow(table.GetRows()[0], new Dictionary<string, object?> { ["Name"] = "changed" });
        Assert.Equal("changed", people[0].Name);
        Assert.Equal(1, updated); // the PropertyChanged raised by our own write is not handled again

        var cell = table.GetRows()[1].GetCell("Name")!;
        Assert.True(table.Edit.BeginEdit(cell));
        Assert.True(table.Edit.Commit("edited"));
        Assert.Equal("edited", people[1].Name);

        table.History.Undo();
        Assert.Equal("b", people[1].Name);
    }

    [Fact]
    public void Rows_added_and_deleted_in_the_grid_are_written_back_in_place()
    {
        var people = People("a", "b", "c");
        var table = Table(people, o => o.History = true);
        var added = new Person { Name = "new" };

        table.AddRow(added, top: false, relativeTo: table.GetRows()[0]);
        Assert.Equal(new[] { "a", "new", "b", "c" }, people.Select(p => p.Name));
        table.AddRow(new Person { Name = "top" }, top: true);
        Assert.Equal("top", people[0].Name);

        table.DeleteRow(table.GetRows().Single(r => r.Data == added));
        Assert.DoesNotContain(added, people);

        table.History.Undo(); // the deleted row comes back, in the source too
        Assert.Equal(new[] { "top", "a", "new", "b", "c" }, people.Select(p => p.Name));
        Assert.Equal(new[] { "top", "a", "new", "b", "c" }, Names(table));
    }

    [Fact]
    public void A_plain_list_is_only_read()
    {
        var people = new List<Person> { new() { Name = "a" } };
        var table = Table(people);
        table.AddRow(new Person { Name = "b" });
        Assert.Single(people);
        Assert.Equal(2, table.GetDataCount());
        Assert.Equal(1, people[0].Subscribers); // item properties are still followed, as upstream
    }

    [Fact]
    public void A_row_of_the_wrong_type_stays_in_the_grid_only()
    {
        var people = People("a");
        var table = Table(people);
        table.AddRow(new Dictionary<string, object?> { ["Name"] = "dict" });
        Assert.Single(people);
        Assert.Equal(2, table.GetDataCount());
    }

    // ------------------------------------------------------------ IBindingList

    [Fact]
    public void BindingList_changes_and_item_changes_are_followed()
    {
        var people = new BindingList<Person>(People("a", "b", "c").ToList());
        var table = Table(people);
        var updated = 0;
        table.RowUpdated += (_, _) => updated++;

        people.Insert(1, new Person { Name = "x" });
        people.RemoveAt(3);
        Assert.Equal(new[] { "a", "x", "b" }, Names(table));

        people[0].Name = "A"; // BindingList turns the item's PropertyChanged into ListChanged(ItemChanged)
        Assert.Equal(1, updated);
        Assert.Equal(1, people[0].Subscribers); // only BindingList itself listens to the item

        people[2] = new Person { Name = "r" };
        Assert.Equal(new[] { "A", "x", "r" }, Names(table));

        table.DeleteRow(table.GetRows()[0]);
        Assert.Equal(new[] { "x", "r" }, people.Select(p => p.Name));
        people.Add(new Person { Name = "z" });
        Assert.Equal(new[] { "x", "r", "z" }, Names(table));
    }

    private static DataTable Products()
    {
        var dt = new DataTable();
        dt.Columns.Add("Code", typeof(string));
        dt.Columns.Add("Price", typeof(decimal));
        dt.Columns.Add("Stock", typeof(int));
        dt.Rows.Add("A-1", 120m, 3);
        dt.Rows.Add("B-2", 80m, DBNull.Value);
        return dt;
    }

    [Fact]
    public void DataView_rows_are_read_through_property_descriptors()
    {
        var dt = Products();
        var table = new GridTable(new TableOptions { Data = dt.DefaultView, AutoColumns = true });
        Assert.Equal(new[] { "Code", "Price", "Stock" }, table.GetColumns().Select(c => c.Field));
        var row = table.GetRows()[0];
        Assert.Equal("A-1", row.GetValue("Code"));
        Assert.Equal(120m, row.GetValue("Price"));
        Assert.Null(table.GetRows()[1].GetValue("Stock")); // DBNull reads as null
    }

    [Fact]
    public void Empty_DataView_still_gives_auto_columns()
    {
        var dt = Products();
        dt.Rows.Clear();
        var table = new GridTable(new TableOptions { Data = dt.DefaultView, AutoColumns = true });
        Assert.Equal(new[] { "Code", "Price", "Stock" }, table.GetColumns().Select(c => c.Field));
    }

    [Fact]
    public void DataTable_changes_and_grid_edits_go_both_ways()
    {
        var dt = Products();
        var table = new GridTable(new TableOptions { Data = dt.DefaultView, AutoColumns = true });
        var updated = 0;
        table.RowUpdated += (_, _) => updated++;

        dt.Rows.Add("C-3", 10m, 1);
        Assert.Equal(3, table.GetDataCount());
        dt.Rows[0]["Price"] = 130m;
        Assert.Equal(1, updated);
        Assert.Equal(130m, table.GetRows()[0].GetValue("Price"));

        table.UpdateRow(table.GetRows()[1], new Dictionary<string, object?> { ["Stock"] = "7" });
        Assert.Equal(7, dt.Rows[1]["Stock"]); // converted to the column type and committed (EndEdit)
        table.UpdateRow(table.GetRows()[1], new Dictionary<string, object?> { ["Stock"] = null });
        Assert.Equal(DBNull.Value, dt.Rows[1]["Stock"]);

        table.DeleteRow(table.GetRows()[0]);
        Assert.Equal(new[] { "B-2", "C-3" }, dt.Rows.Cast<DataRow>().Where(r => r.RowState != DataRowState.Deleted).Select(r => (string)r["Code"]));

        // A DataView cannot take a foreign object: the grid creates the row with AddNew and adopts it.
        var row = table.AddRow(new Dictionary<string, object?> { ["Code"] = "D-4", ["Price"] = 5m });
        Assert.IsType<DataRowView>(row.Data);
        Assert.Equal("D-4", dt.Rows[dt.Rows.Count - 1]["Code"]);
        Assert.Equal(3, table.GetDataCount());
    }

    // ------------------------------------------------------------ threads

    [Fact]
    public void Structural_change_from_another_thread_throws_with_how_to_fix_it()
    {
        var people = People("a");
        var table = Table(people);
        var ui = new FakeUi();
        table.ReactiveData.PostToUi = ui.Post;

        var ex = Assert.Throws<InvalidOperationException>(() => RunOnOtherThread(() => people.Add(new Person { Name = "b" })));
        Assert.Contains("Make the change on the UI thread", ex.Message, StringComparison.Ordinal);

        ui.Pump(); // the grid catches up afterwards
        Assert.Equal(new[] { "a", "b" }, Names(table));
    }

    [Fact]
    public void Property_changes_from_another_thread_are_queued_and_coalesced()
    {
        var people = People("a", "b");
        var table = Table(people);
        var ui = new FakeUi();
        table.ReactiveData.PostToUi = ui.Post;
        var updated = new List<Row>();
        table.RowUpdated += (_, e) => updated.Add(e.Row);

        RunOnOtherThread(() =>
        {
            people[0].Name = "x";
            people[0].Age = 99;
            people[1].Age = 50;
            people[0].Name = "y";
        });

        Assert.Empty(updated);
        Assert.Equal(1, ui.Posted);
        ui.Pump();
        Assert.Equal(2, updated.Count); // one per row
        Assert.Equal("y", table.GetRows()[0].GetValue("Name"));
    }

    [Fact]
    public void Property_change_from_another_thread_without_a_ui_throws()
    {
        var people = People("a");
        _ = Table(people);
        var ex = Assert.Throws<InvalidOperationException>(() => RunOnOtherThread(() => people[0].Name = "x"));
        Assert.Contains("Make the change on the UI thread", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Many_adds_refresh_the_pipeline_once_per_ui_turn()
    {
        var people = People("m");
        var table = Table(people, o => o.InitialSort = new List<SortSpec> { new("Name", SortDirection.Asc) });
        var ui = new FakeUi();
        table.ReactiveData.PostToUi = ui.Post;
        var sorts = 0;
        table.DataSorted += (_, _) => sorts++;

        for (var i = 0; i < 200; i++) people.Add(new Person { Name = "n" + i.ToString("000", System.Globalization.CultureInfo.InvariantCulture) });
        Assert.Equal(0, sorts);
        ui.Pump();
        Assert.Equal(1, sorts);
        Assert.Equal(201, table.GetDataCount(activeOnly: true));
    }

    [Fact]
    public void Reading_through_the_api_applies_deferred_changes()
    {
        var people = People("a");
        var table = Table(people);
        var ui = new FakeUi();
        table.ReactiveData.PostToUi = ui.Post;
        people.Add(new Person { Name = "b" });
        Assert.Equal(new[] { "a", "b" }, Names(table, RowRange.Display)); // not pumped yet
    }

    // ------------------------------------------------------------ lifetime

    [Fact]
    public void Replacing_the_data_unsubscribes_from_the_old_source()
    {
        var old = People("a");
        var table = Table(old);
        Assert.Equal(1, old[0].Subscribers);
        table.SetData(People("b"));
        Assert.Equal(0, old[0].Subscribers);
        old.Add(new Person { Name = "c" });
        Assert.Equal(new[] { "b" }, Names(table));
    }

    [Fact]
    public void Suspend_releases_the_source_and_resume_catches_up()
    {
        var people = People("a", "b");
        var table = Table(people);
        table.ReactiveData.Suspend();
        Assert.Equal(0, people[0].Subscribers);
        people.RemoveAt(0);
        people.Add(new Person { Name = "c" });
        var renamed = people[0];
        renamed.Name = "B";
        Assert.Equal(2, table.GetDataCount()); // rows unchanged while suspended (values are always read live)
        Assert.Equal("a", Names(table)[0]);

        table.ReactiveData.Resume();
        Assert.Equal(new[] { "B", "c" }, Names(table));
        Assert.Equal(1, people[0].Subscribers);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference BindAndRelease(ObservableCollection<Person> people, Action<GridTable> release)
    {
        var table = Table(people);
        release(table);
        return new WeakReference(table);
    }

    private static bool IsCollected(WeakReference reference)
    {
        for (var i = 0; i < 3 && reference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        return !reference.IsAlive;
    }

    [Fact]
    public void Table_is_not_kept_alive_by_the_source_after_its_data_is_replaced()
    {
        var people = People("a", "b"); // outlives the table
        var reference = BindAndRelease(people, t => t.SetData(null));
        Assert.True(IsCollected(reference));
        GC.KeepAlive(people);
    }

    [Fact]
    public void Table_is_not_kept_alive_by_the_source_after_suspend()
    {
        var people = People("a", "b");
        var reference = BindAndRelease(people, t => t.ReactiveData.Suspend());
        Assert.True(IsCollected(reference));
        GC.KeepAlive(people);
    }
}
