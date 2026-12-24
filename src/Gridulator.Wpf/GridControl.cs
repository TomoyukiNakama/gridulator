using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Gridulator.Input;
using Gridulator.Rendering;
using Gridulator.Wpf.Primitives;
using GridView = Gridulator.Rendering.GridView;

namespace Gridulator.Wpf;

/// <summary>
/// WPF data grid. A templated <see cref="Control"/>: the default template (Themes/Generic.xaml) puts a
/// <see cref="GridSurface"/> (<c>PART_Surface</c>) beside two scroll bars (<c>PART_VerticalScrollBar</c>,
/// <c>PART_HorizontalScrollBar</c>) inside a <see cref="Border"/>. Restyle the border and scroll bars with a template;
/// cell colors and fonts come from <see cref="GridTable.Theme"/>.
/// </summary>
[TemplatePart(Name = SurfacePartName, Type = typeof(GridSurface))]
[TemplatePart(Name = VerticalScrollBarPartName, Type = typeof(ScrollBar))]
[TemplatePart(Name = HorizontalScrollBarPartName, Type = typeof(ScrollBar))]
public class GridControl : Control
{
    /// <summary>Template part name of the drawing surface.</summary>
    public const string SurfacePartName = "PART_Surface";

    /// <summary>Template part name of the vertical scroll bar (optional).</summary>
    public const string VerticalScrollBarPartName = "PART_VerticalScrollBar";

    /// <summary>Template part name of the horizontal scroll bar (optional).</summary>
    public const string HorizontalScrollBarPartName = "PART_HorizontalScrollBar";

    /// <summary>Identifies the <see cref="Table"/> property.</summary>
    public static readonly DependencyProperty TableProperty = DependencyProperty.Register(
        nameof(Table), typeof(GridTable), typeof(GridControl),
        new FrameworkPropertyMetadata(null, (d, e) => ((GridControl)d).OnTableChanged((GridTable?)e.NewValue)));

    private GridSurface? _surface;

    static GridControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GridControl), new FrameworkPropertyMetadata(typeof(GridControl)));

        // Keyboard focus lives on the surface; focusing the control forwards it there.
        KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(GridControl), new FrameworkPropertyMetadata(false));
    }

    /// <summary>The table shown by this control.</summary>
    public GridTable? Table
    {
        get => (GridTable?)GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    /// <summary>A link cell was clicked. The URL is not opened automatically.</summary>
    public event EventHandler<string>? LinkClicked;

    /// <summary>The drawing surface from the template, once applied.</summary>
    internal GridSurface? Surface => _surface;

    /// <summary>The view (scroll position, focus, hit testing).</summary>
    internal GridView? View => _surface?.View;

    /// <summary>The input controller.</summary>
    internal GridController? Controller => _surface?.Controller;

    /// <summary>Creates a table from options and shows it.</summary>
    public GridTable Load(TableOptions options)
    {
        var table = new GridTable(options);
        Table = table;
        return table;
    }

    /// <summary>Scrolls a row into view (Tabulator <c>scrollToRow</c>).</summary>
    public void ScrollToRow(Row row, ScrollPosition position = ScrollPosition.Nearest)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        View?.ScrollToRow(row, position);
    }

    /// <summary>Scrolls a column into view (Tabulator <c>scrollToColumn</c>).</summary>
    public void ScrollToColumn(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        View?.ScrollToColumn(column);
    }

    /// <inheritdoc />
    public override void OnApplyTemplate()
    {
        if (_surface is not null)
        {
            _surface.LinkClicked -= OnLinkClicked;
            _surface.SetScrollBars(null, null);
            _surface.Table = null;
        }

        base.OnApplyTemplate();
        _surface = GetTemplateChild(SurfacePartName) as GridSurface;
        if (_surface is null) return;
        _surface.SetScrollBars(GetTemplateChild(VerticalScrollBarPartName) as ScrollBar, GetTemplateChild(HorizontalScrollBarPartName) as ScrollBar);
        _surface.LinkClicked += OnLinkClicked;
        _surface.Table = Table;
    }

    private void OnTableChanged(GridTable? table)
    {
        if (_surface is not null) _surface.Table = table;
    }

    private void OnLinkClicked(object? sender, string url) => LinkClicked?.Invoke(this, url);

    /// <inheritdoc />
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (e is not null && ReferenceEquals(e.NewFocus, this) && _surface is not null) _surface.Focus();
    }
}
