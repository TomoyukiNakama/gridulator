// Ported from Tabulator (MIT) src/js/modules/Menu/Menu.js
using Gridulator.Rendering;

namespace Gridulator.Modules;

/// <summary>Which pointer action opens a menu or popup.</summary>
internal enum MenuTrigger
{
    /// <summary>Right click (upstream <c>*-contextmenu</c>), or the context-menu key for the focused cell.</summary>
    Context,

    /// <summary>Click (upstream <c>*-click</c>).</summary>
    Click,

    /// <summary>Double click (upstream <c>*-dblclick</c>).</summary>
    DoubleClick,

    /// <summary>The menu button drawn in a column header (upstream <c>headerMenu</c> / <c>headerPopup</c>).</summary>
    HeaderButton,
}

/// <summary>
/// Builds menus from the menu options (Tabulator "menu" module). <see cref="Input.GridController"/> decides when a
/// menu opens and asks the platform to show it as a native context menu.
/// </summary>
internal sealed class MenuModule : GridModule
{
    /// <summary>Width of the default header menu button (three dots).</summary>
    internal const double DefaultHeaderButtonWidth = 14;

    private GridMenu? _current;

    internal MenuModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "menu";

    /// <summary>The menu that is open, or null.</summary>
    internal GridMenu? Current => _current;

    /// <summary>The menu option for a component and trigger (upstream reads <c>rowContextMenu</c>, <c>column.definition.contextMenu</c> and so on).</summary>
    internal (IList<GridMenuItem>? List, Func<GridComponent, IList<GridMenuItem>?>? Function) GetOption(GridComponent target, MenuTrigger trigger)
    {
        var o = Table.Options;
        switch (target.Kind)
        {
            case GridComponentKind.Cell:
                var d = target.Column!.Definition;
                return trigger switch
                {
                    MenuTrigger.Context => (d.ContextMenu, d.ContextMenuFunction),
                    MenuTrigger.Click => (d.ClickMenu, d.ClickMenuFunction),
                    MenuTrigger.DoubleClick => (d.DblClickMenu, d.DblClickMenuFunction),
                    _ => (null, null),
                };
            case GridComponentKind.Row:
                return trigger switch
                {
                    MenuTrigger.Context => (o.RowContextMenu, o.RowContextMenuFunction),
                    MenuTrigger.Click => (o.RowClickMenu, o.RowClickMenuFunction),
                    MenuTrigger.DoubleClick => (o.RowDblClickMenu, o.RowDblClickMenuFunction),
                    _ => (null, null),
                };
            case GridComponentKind.Column:
                var h = target.Column!.Definition;
                return trigger switch
                {
                    MenuTrigger.HeaderButton => (h.HeaderMenu, h.HeaderMenuFunction),
                    MenuTrigger.Context => (h.HeaderContextMenu, h.HeaderContextMenuFunction),
                    MenuTrigger.Click => (h.HeaderClickMenu, h.HeaderClickMenuFunction),
                    MenuTrigger.DoubleClick => (h.HeaderDblClickMenu, h.HeaderDblClickMenuFunction),
                    _ => (null, null),
                };
            default:
                return trigger switch
                {
                    MenuTrigger.Context => (o.GroupContextMenu, o.GroupContextMenuFunction),
                    MenuTrigger.Click => (o.GroupClickMenu, o.GroupClickMenuFunction),
                    MenuTrigger.DoubleClick => (o.GroupDblClickMenu, o.GroupDblClickMenuFunction),
                    _ => (null, null),
                };
        }
    }

    /// <summary>
    /// Builds the menu for a component (upstream <c>loadMenuEvent</c> + <c>loadMenu</c>): the function form is called
    /// with the component, labels and disabled states are resolved, and an absent or empty list gives null (upstream
    /// aborts without opening anything).
    /// </summary>
    internal GridMenu? Build(GridComponent target, MenuTrigger trigger)
    {
        var (list, function) = GetOption(target, trigger);
        var items = function is not null ? function(target) : list;
        if (items is null || items.Count == 0) return null;
        return new GridMenu(this, target, BuildEntries(items, target));
    }

    private static IReadOnlyList<GridMenuEntry> BuildEntries(IList<GridMenuItem> items, GridComponent target)
    {
        var entries = new List<GridMenuEntry>(items.Count);
        foreach (var item in items)
        {
            if (item is null) continue;
            if (item.Separator)
            {
                entries.Add(new GridMenuEntry(item, target, string.Empty, enabled: false, isSeparator: true, Array.Empty<GridMenuEntry>()));
                continue;
            }

            var label = item.LabelFunction is { } lf ? lf(target) : item.Label;
            var disabled = item.DisabledFunction is { } df ? df(target) : item.Disabled;
            var children = item.Menu is { Count: > 0 } sub ? BuildEntries(sub, target) : Array.Empty<GridMenuEntry>();
            entries.Add(new GridMenuEntry(item, target, label ?? string.Empty, !disabled, isSeparator: false, children));
        }

        return entries;
    }

    /// <summary>Whether a column draws the header menu button (upstream <c>initializeColumnHeaderMenu</c> / <c>initializeColumnHeaderPopup</c>).</summary>
    internal static bool HasHeaderButton(Column column) =>
        column.Definition.HeaderMenu is not null || column.Definition.HeaderMenuFunction is not null
        || column.Definition.HeaderPopup is not null || column.Definition.HeaderPopupFunction is not null;

    /// <summary>The custom text of the header button, or null for the default three dots.</summary>
    internal static string? HeaderButtonIcon(Column column)
    {
        var d = column.Definition;
        var hasMenu = d.HeaderMenu is not null || d.HeaderMenuFunction is not null;
        var icon = hasMenu ? d.HeaderMenuIcon : d.HeaderPopupIcon;
        return string.IsNullOrEmpty(icon) ? null : icon;
    }

    /// <summary>Width of the header button (0 when the column has none).</summary>
    internal static double HeaderButtonWidth(Column column, GridTheme theme, ITextMeasurer measurer)
    {
        if (!HasHeaderButton(column)) return 0;
        return HeaderButtonIcon(column) is { } icon ? Math.Ceiling(measurer.MeasureWidth(icon, theme.HeaderFont)) + 6 : DefaultHeaderButtonWidth;
    }

    internal void OnOpened(GridMenu menu)
    {
        _current = menu;
        Table.RaiseMenuOpened(menu.Target);
    }

    internal void OnClosed(GridMenu menu)
    {
        if (_current == menu) _current = null;
        Table.RaiseMenuClosed(menu.Target);
    }
}

/// <summary>A menu ready to show: resolved labels and enabled states. The platform maps it to a native context menu.</summary>
internal sealed class GridMenu
{
    private readonly MenuModule _module;
    private bool _closed;

    internal GridMenu(MenuModule module, GridComponent target, IReadOnlyList<GridMenuEntry> entries)
    {
        _module = module;
        Target = target;
        Entries = entries;
    }

    /// <summary>The component the menu is for.</summary>
    public GridComponent Target { get; }

    /// <summary>The top-level entries.</summary>
    public IReadOnlyList<GridMenuEntry> Entries { get; }

    /// <summary>Whether the menu was closed.</summary>
    public bool IsClosed => _closed;

    /// <summary>The platform calls this when its menu closed (an item was chosen or the menu was dismissed). Raises <see cref="GridTable.MenuClosed"/> once.</summary>
    public void NotifyClosed()
    {
        if (_closed) return;
        _closed = true;
        _module.OnClosed(this);
    }
}

/// <summary>One entry of a <see cref="GridMenu"/>.</summary>
internal sealed class GridMenuEntry
{
    private readonly GridComponent _target;

    internal GridMenuEntry(GridMenuItem item, GridComponent target, string text, bool enabled, bool isSeparator, IReadOnlyList<GridMenuEntry> children)
    {
        Item = item;
        _target = target;
        Text = text;
        Enabled = enabled;
        IsSeparator = isSeparator;
        Children = children;
    }

    /// <summary>The item it was built from.</summary>
    public GridMenuItem Item { get; }

    /// <summary>The label (plain text).</summary>
    public string Text { get; }

    /// <summary>False for disabled items (shown greyed out; no action, no submenu).</summary>
    public bool Enabled { get; }

    /// <summary>A separator line.</summary>
    public bool IsSeparator { get; }

    /// <summary>Submenu entries (empty when none).</summary>
    public IReadOnlyList<GridMenuEntry> Children { get; }

    /// <summary>The platform calls this when the item is chosen. Runs the action unless the item is disabled, a separator or has a submenu (upstream <c>loadMenu</c> click handlers).</summary>
    public void Invoke()
    {
        if (!Enabled || IsSeparator || Children.Count > 0) return;
        Item.Action?.Invoke(_target);
    }
}
