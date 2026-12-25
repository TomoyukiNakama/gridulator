using System.Collections;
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
        new FrameworkPropertyMetadata(null, (d, e) => ((GridControl)d).OnTableChanged((GridTable?)e.OldValue, (GridTable?)e.NewValue)));

    /// <summary>Identifies the <see cref="ItemsSource"/> property.</summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(GridControl),
        new FrameworkPropertyMetadata(null, (d, e) => ((GridControl)d).OnItemsSourceChanged((IEnumerable?)e.NewValue)));

    private GridSurface? _surface;

    static GridControl()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GridControl), new FrameworkPropertyMetadata(typeof(GridControl)));

        // Keyboard focus lives on the surface; focusing the control forwards it there.
        KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(GridControl), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Creates the control.</summary>
    public GridControl()
    {
        // Data source events are followed only while the control is in a window (see OnTableChanged).
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>The table shown by this control.</summary>
    public GridTable? Table
    {
        get => (GridTable?)GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    /// <summary>
    /// The rows to show, typically bound to a view model's collection. An <c>ObservableCollection</c>,
    /// <c>BindingList</c> or <c>DataView</c> is followed as it changes and receives the grid's edits
    /// (<see cref="TableOptions.ReactiveData"/>). Without a <see cref="Table"/>, one is created with columns generated
    /// from the items (<see cref="TableOptions.AutoColumns"/>). Change the collection on the UI thread.
    /// </summary>
    /// <remarks>
    /// <see cref="GridTable.SetData"/> and <see cref="GridTable.ReplaceData"/> switch this property to the collection
    /// they are given (with SetCurrentValue, so a binding on it stays). <see cref="GridTable.ClearData"/> and the
    /// "replace" paste empty or refill a collection the grid can change, keeping this property; for any other
    /// collection they switch this property to null or to the pasted rows.
    /// </remarks>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>A link cell was clicked. The URL is not opened automatically.</summary>
    public event EventHandler<string>? LinkClicked;

    /// <summary>
    /// The focused cell: the keyboard navigation target drawn with a focus outline, or null. Setting it moves the
    /// focus and scrolls the cell into view (an open editor on another cell is committed first; if validation blocks
    /// that, the focus stays). With <see cref="EditTrigger.Focus"/> (the default <see cref="TableOptions.EditTriggerEvent"/>),
    /// moving the focus to an editable cell starts editing it. Changes raise <see cref="GridTable.FocusedCellChanged"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The cell is not displayed by this grid.</exception>
    public Cell? FocusedCell
    {
        get => View?.FocusedCell;
        set
        {
            if (Controller is { } controller) controller.FocusCell(value);
            else if (value is not null) throw new ArgumentException("The cell is not displayed by this grid.", nameof(value));
        }
    }

    /// <summary>The data cell at a point relative to this control (as from <c>e.GetPosition(grid)</c>), or null.</summary>
    public Cell? GetCellAt(Point point) => SurfacePoint(point) is { } p ? View!.GetCellAt(p.X, p.Y) : null;

    /// <summary>
    /// The data row at a point relative to this control, or null. The empty part of a row right of the last column
    /// counts; group headers and calculation rows do not.
    /// </summary>
    public Row? GetRowAt(Point point) => SurfacePoint(point) is { } p ? View!.GetRowAt(p.X, p.Y) : null;

    /// <summary>
    /// The column at a point relative to this control, or null: the column or column group whose header is there, or
    /// the column under the point in the body.
    /// </summary>
    public Column? GetColumnAt(Point point) => SurfacePoint(point) is { } p ? View!.GetColumnAt(p.X, p.Y) : null;

    // The surface sits inside the template's border: convert to its coordinates.
    private Point? SurfacePoint(Point point) =>
        _surface is { View: not null } surface && surface.IsDescendantOf(this) ? TranslatePoint(point, surface) : null;

    /// <summary>The drawing surface from the template, once applied.</summary>
    internal GridSurface? Surface => _surface;

    /// <summary>The view (scroll position, focus, hit testing).</summary>
    internal GridView? View => _surface?.View;

    /// <summary>The input controller.</summary>
    internal GridController? Controller => _surface?.Controller;

    /// <summary>Creates a table from options and shows it. A set <see cref="ItemsSource"/> replaces <see cref="TableOptions.Data"/>.</summary>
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

    private void OnTableChanged(GridTable? oldTable, GridTable? table)
    {
        // A table that is no longer shown must not be kept alive by the data source's events.
        oldTable?.ReactiveData.Suspend();
        if (oldTable is not null) oldTable.DataSourceChangedInternal -= OnTableDataSourceChanged;
        if (table is not null)
        {
            table.DataSourceChangedInternal += OnTableDataSourceChanged;
            var dispatcher = Dispatcher;
            table.ReactiveData.PostToUi = action => dispatcher.BeginInvoke(action);
            table.ReactiveData.IsUiThread = dispatcher.CheckAccess;
            if (ItemsSource is { } items) table.SetData(items);
            if (!IsLoaded) table.ReactiveData.Suspend();
        }

        if (_surface is not null) _surface.Table = table;
    }

    private void OnItemsSourceChanged(IEnumerable? items)
    {
        if (_syncingItemsSource) return;
        _itemsSourceInUse = items is not null;
        if (Table is { } table) table.SetData(items);
        else if (items is not null) Table = new GridTable(new TableOptions { AutoColumns = true });
    }

    // True once ItemsSource was given a collection (and until it is set to null by the application).
    private bool _itemsSourceInUse;
    private bool _syncingItemsSource;

    /// <summary>
    /// The table switched to another collection (SetData, ReplaceData, or ClearData on a collection it cannot
    /// change): ItemsSource follows, so it never names a collection the grid no longer shows. SetCurrentValue keeps
    /// a binding on ItemsSource in place.
    /// </summary>
    private void OnTableDataSourceChanged(IEnumerable? data)
    {
        if (!_itemsSourceInUse || ReferenceEquals(ItemsSource, data)) return;
        _syncingItemsSource = true;
        try
        {
            SetCurrentValue(ItemsSourceProperty, data);
        }
        finally
        {
            _syncingItemsSource = false;
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => Table?.ReactiveData.Resume();

    private void OnUnloaded(object sender, RoutedEventArgs e) => Table?.ReactiveData.Suspend();

    private void OnLinkClicked(object? sender, string url) => LinkClicked?.Invoke(this, url);

    /// <inheritdoc />
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (e is not null && ReferenceEquals(e.NewFocus, this) && _surface is not null) _surface.Focus();
    }
}
