// Ported from Tabulator (MIT) src/js/modules/GroupRows/GroupRows.js and Group.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Row grouping (Tabulator "groupRows" module). Display pipeline priority 20.</summary>
public sealed class GroupRowsModule : GridModule
{
    private readonly Dictionary<string, bool> _visibility = new(StringComparer.Ordinal);
    private List<Func<object, object?>> _groupFuncs = new();
    private List<string?> _groupFields = new();

    internal GroupRowsModule(GridTable table)
        : base(table)
    {
        Table.RowManager.RegisterDisplayPipelineHandler(DisplayHandler, 20);
    }

    /// <inheritdoc />
    public override string Name => "groupRows";

    /// <summary>Top-level groups from the last refresh.</summary>
    public IReadOnlyList<GroupRow> Groups { get; private set; } = Array.Empty<GroupRow>();

    /// <summary>True when grouping is configured.</summary>
    public bool IsEnabled => _groupFuncs.Count > 0;

    /// <inheritdoc />
    internal override void Initialize() => Configure(Table.Options.GroupByFunctions, Table.Options.GroupBy);

    private void Configure(IList<Func<object, object?>>? funcs, IList<string>? fields)
    {
        _groupFuncs = new List<Func<object, object?>>();
        _groupFields = new List<string?>();
        if (funcs is { Count: > 0 })
        {
            foreach (var f in funcs)
            {
                _groupFuncs.Add(f);
                _groupFields.Add(null);
            }
        }
        else if (fields is { Count: > 0 })
        {
            foreach (var field in fields)
            {
                var acc = new FieldAccessor(field, Table.Options.NestedFieldSeparator);
                _groupFuncs.Add(d => acc.GetValue(d));
                _groupFields.Add(field);
            }
        }
    }

    /// <summary>Stops grouping (Tabulator <c>setGroupBy(false)</c>). Same as passing an empty array of field names.</summary>
    /// <remarks>This overload exists so that a call without arguments is not ambiguous between the two <c>params</c> overloads.</remarks>
    public void SetGroupBy() => SetGroupBy(Array.Empty<string>());

    /// <summary>Changes the grouping fields (Tabulator <c>setGroupBy</c>); empty to disable.</summary>
    public void SetGroupBy(params string[] fields)
    {
        Table.Options.GroupBy = fields;
        Table.Options.GroupByFunctions = null;
        Configure(null, fields);
        Table.Pages.GoToFirstPageSilently(); // upstream refreshData() is not in position: Page reset() to page 1
        Table.RowManager.RefreshActiveData(DisplayHandler);
    }

    /// <summary>Changes the grouping functions (Tabulator <c>setGroupBy</c> with functions); empty to disable.</summary>
    public void SetGroupBy(params Func<object, object?>[] functions)
    {
        Table.Options.GroupByFunctions = functions;
        Configure(functions, null);
        Table.Pages.GoToFirstPageSilently(); // upstream refreshData() is not in position: Page reset() to page 1
        Table.RowManager.RefreshActiveData(DisplayHandler);
    }

    /// <summary>Expands or collapses a group.</summary>
    public void SetGroupVisible(GroupRow group, bool visible)
    {
        if (group is null) throw new ArgumentNullException(nameof(group));
        group.IsVisible = visible;
        _visibility[PathOf(group)] = visible;
        Table.RowManager.RefreshActiveData(DisplayHandler);
        Table.RaiseGroupVisibilityChanged(group);
    }

    /// <summary>All groups, flattened depth-first.</summary>
    public IEnumerable<GroupRow> AllGroups()
    {
        IEnumerable<GroupRow> Walk(GroupRow g) => new[] { g }.Concat(g.SubGroups.SelectMany(Walk));
        return Groups.SelectMany(Walk);
    }

    private static string PathOf(GroupRow g) =>
        (g.Parent is null ? string.Empty : PathOf(g.Parent) + "\u001f") + JsValue.ToJsString(g.Key);

    private List<DisplayRow>? DisplayHandler(List<DisplayRow> rows)
    {
        foreach (var r in rows.OfType<Row>()) r.Group = null;
        if (!IsEnabled)
        {
            Groups = Array.Empty<GroupRow>();
            return null;
        }

        var dataRows = rows.OfType<Row>().ToList();
        Groups = Build(dataRows, null, 0);
        var output = new List<DisplayRow>();
        foreach (var g in Groups) AppendHeadersAndRows(g, output);
        return output;
    }

    private List<GroupRow> Build(List<Row> rows, GroupRow? parent, int level)
    {
        var groups = new List<GroupRow>();
        var byKey = new Dictionary<string, GroupRow>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var key = _groupFuncs[level](row.Data);
            var keyString = (key is null ? "\u0000null" : JsValue.ToJsString(key));
            if (!byKey.TryGetValue(keyString, out var group))
            {
                group = new GroupRow(Table, parent, key, level, _groupFields[level]);
                var path = PathOf(group);
                group.IsVisible = _visibility.TryGetValue(path, out var vis) ? vis : Table.Options.GroupStartOpen;
                byKey[keyString] = group;
                groups.Add(group);
            }

            group.RowList.Add(row);
        }

        foreach (var g in groups)
        {
            if (level + 1 < _groupFuncs.Count)
            {
                var children = Build(g.RowList, g, level + 1);
                g.RowList.Clear();
                g.SubGroupList.AddRange(children);
            }
            else
            {
                foreach (var r in g.Rows) r.Group = g;
            }

            g.HeaderText = HeaderText(g);
        }

        return groups;
    }

    private string HeaderText(GroupRow g)
    {
        var count = g.AllRows.Count();
        var data = g.AllRows.Select(r => r.Data).ToList();
        var generators = Table.Options.GroupHeader;
        if (generators is { Count: > 0 })
        {
            var gen = g.Level < generators.Count ? generators[g.Level] : generators[0];
            return gen(g.Key, count, data, g);
        }

        // Upstream default: value + "<span>(" + count + " item(s))</span>"
        var unit = Table.Localize.Text(count == 1 ? "groups|item" : "groups|items");
        return JsValue.ToJsString(g.Key) + " (" + count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + unit + ")";
    }

    private void AppendHeadersAndRows(GroupRow g, List<DisplayRow> output)
    {
        output.Add(g);
        g.TopCalc = null;
        g.BottomCalc = null;
        var groupCalcs = Table.Options.ColumnCalcs is ColumnCalcsMode.Both or ColumnCalcsMode.Group;
        if (g.IsVisible)
        {
            if (g.SubGroups.Count > 0)
            {
                foreach (var sub in g.SubGroups) AppendHeadersAndRows(sub, output);
                return;
            }

            if (groupCalcs && Table.Calcs.HasTopCalcs)
            {
                g.TopCalc = Table.Calcs.GenerateRow(true, g.Rows, g);
                output.Add(g.TopCalc);
            }

            output.AddRange(g.Rows);
            if (groupCalcs && Table.Calcs.HasBottomCalcs)
            {
                g.BottomCalc = Table.Calcs.GenerateRow(false, g.Rows, g);
                output.Add(g.BottomCalc);
            }
        }
    }
}
