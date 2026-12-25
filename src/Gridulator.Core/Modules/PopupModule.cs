// Ported from Tabulator (MIT) src/js/modules/Popup/Popup.js
namespace Gridulator.Modules;

/// <summary>
/// Resolves popup content from the popup options (Tabulator "popup" module). Upstream shows HTML; here the content is
/// plain text or a control of the platform, shown by the platform in a light-dismiss popup.
/// </summary>
internal sealed class PopupModule : GridModule
{
    internal PopupModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "popup";

    /// <summary>The popup option for a component and trigger.</summary>
    internal (string? Text, Func<GridComponent, object?>? Function) GetOption(GridComponent target, MenuTrigger trigger)
    {
        var o = Table.Options;
        switch (target.Kind)
        {
            case GridComponentKind.Cell:
                var d = target.Column!.Definition;

                // Differs from Tabulator: upstream subscribes dblClickPopup to "cell-click" (a slip in Popup.js), so it
                // opens on a single click; Gridulator opens it on a double click as the name says.
                return trigger switch
                {
                    MenuTrigger.Context => (d.ContextPopup, d.ContextPopupFunction),
                    MenuTrigger.Click => (d.ClickPopup, d.ClickPopupFunction),
                    MenuTrigger.DoubleClick => (d.DblClickPopup, d.DblClickPopupFunction),
                    _ => (null, null),
                };
            case GridComponentKind.Row:
                return trigger switch
                {
                    MenuTrigger.Context => (o.RowContextPopup, o.RowContextPopupFunction),
                    MenuTrigger.Click => (o.RowClickPopup, o.RowClickPopupFunction),
                    MenuTrigger.DoubleClick => (o.RowDblClickPopup, o.RowDblClickPopupFunction),
                    _ => (null, null),
                };
            case GridComponentKind.Column:
                var h = target.Column!.Definition;
                return trigger switch
                {
                    MenuTrigger.HeaderButton => (h.HeaderPopup, h.HeaderPopupFunction),
                    MenuTrigger.Context => (h.HeaderContextPopup, h.HeaderContextPopupFunction),
                    MenuTrigger.Click => (h.HeaderClickPopup, h.HeaderClickPopupFunction),
                    MenuTrigger.DoubleClick => (h.HeaderDblClickPopup, h.HeaderDblClickPopupFunction),
                    _ => (null, null),
                };
            default:
                return trigger switch
                {
                    MenuTrigger.Context => (o.GroupContextPopup, o.GroupContextPopupFunction),
                    MenuTrigger.Click => (o.GroupClickPopup, o.GroupClickPopupFunction),
                    MenuTrigger.DoubleClick => (o.GroupDblClickPopup, o.GroupDblClickPopupFunction),
                    _ => (null, null),
                };
        }
    }

    /// <summary>
    /// Resolves the content for a component (upstream <c>loadPopupEvent</c>): the function form is called with the
    /// component. Null or an empty string gives null (nothing is shown).
    /// </summary>
    internal GridPopup? Build(GridComponent target, MenuTrigger trigger)
    {
        var (text, function) = GetOption(target, trigger);
        var content = function is not null ? function(target) : text;
        if (content is null || content is string { Length: 0 }) return null;
        return new GridPopup(this, target, content);
    }

    internal void OnOpened(GridPopup popup) => Table.RaisePopupOpened(popup.Target);

    internal void OnClosed(GridPopup popup) => Table.RaisePopupClosed(popup.Target);
}

/// <summary>A popup ready to show. The platform shows <see cref="Content"/> in a light-dismiss popup.</summary>
internal sealed class GridPopup
{
    private readonly PopupModule _module;
    private bool _closed;

    internal GridPopup(PopupModule module, GridComponent target, object content)
    {
        _module = module;
        Target = target;
        Content = content;
    }

    /// <summary>The component the popup is for.</summary>
    public GridComponent Target { get; }

    /// <summary>A string (shown as plain text) or a control of the platform.</summary>
    public object Content { get; }

    /// <summary>Whether the popup was closed.</summary>
    public bool IsClosed => _closed;

    /// <summary>The platform calls this when its popup closed. Raises <see cref="GridTable.PopupClosed"/> once.</summary>
    public void NotifyClosed()
    {
        if (_closed) return;
        _closed = true;
        _module.OnClosed(this);
    }
}
