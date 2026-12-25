using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gridulator.Avalonia.Primitives;
using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Avalonia;

/// <summary>
/// Avalonia data grid. A <see cref="TemplatedControl"/>: the default template puts a <see cref="GridSurface"/>
/// (<c>PART_Surface</c>) beside two scroll bars (<c>PART_VerticalScrollBar</c>, <c>PART_HorizontalScrollBar</c>) inside a
/// <see cref="Border"/>. To change it, define a <see cref="ControlTheme"/> for <see cref="GridControl"/> in the
/// application resources (or set <see cref="StyledElement.Theme"/>). Cell colors and fonts come from <see cref="GridTable.Theme"/>.
/// </summary>
[TemplatePart(SurfacePartName, typeof(GridSurface), IsRequired = true)]
[TemplatePart(VerticalScrollBarPartName, typeof(ScrollBar))]
[TemplatePart(HorizontalScrollBarPartName, typeof(ScrollBar))]
public class GridControl : TemplatedControl
{
    /// <summary>Template part name of the drawing surface.</summary>
    public const string SurfacePartName = "PART_Surface";

    /// <summary>Template part name of the vertical scroll bar (optional).</summary>
    public const string VerticalScrollBarPartName = "PART_VerticalScrollBar";

    /// <summary>Template part name of the horizontal scroll bar (optional).</summary>
    public const string HorizontalScrollBarPartName = "PART_HorizontalScrollBar";

    /// <summary>Identifies the <see cref="Table"/> property.</summary>
    public static readonly StyledProperty<GridTable?> TableProperty =
        AvaloniaProperty.Register<GridControl, GridTable?>(nameof(Table));

    /// <summary>Identifies the <see cref="ItemsSource"/> property.</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<GridControl, IEnumerable?>(nameof(ItemsSource));

    private GridSurface? _surface;
    private bool _themeResolvedHere;
    private bool _settingTheme;

    static GridControl()
    {
        TableProperty.Changed.AddClassHandler<GridControl>((c, e) => c.OnTableChanged(e.OldValue as GridTable, e.NewValue as GridTable));
        ItemsSourceProperty.Changed.AddClassHandler<GridControl>((c, e) => c.OnItemsSourceChanged(e.NewValue as IEnumerable));

        // Keyboard focus lives on the surface; Focus() on the control forwards it there (see OnGotFocus).
        FocusableProperty.OverrideDefaultValue<GridControl>(true);
        IsTabStopProperty.OverrideDefaultValue<GridControl>(false);
    }

    /// <summary>Creates the control.</summary>
    public GridControl()
    {
        ResourcesChanged += (_, _) =>
        {
            if (((ILogical)this).IsAttachedToLogicalTree) UpdateFallbackTheme();
        };
    }

    /// <summary>
    /// The built-in look, used when the application defines no <see cref="ControlTheme"/> for <see cref="GridControl"/>.
    /// </summary>
    public static ControlTheme DefaultTheme { get; } = CreateDefaultTheme();

    /// <summary>The table shown by this control.</summary>
    public GridTable? Table
    {
        get => GetValue(TableProperty);
        set => SetValue(TableProperty, value);
    }

    /// <summary>
    /// The rows to show, typically bound to a view model's collection. An <c>ObservableCollection</c> or
    /// <c>BindingList</c> is followed as it changes and receives the grid's edits (<see cref="TableOptions.ReactiveData"/>).
    /// Without a <see cref="Table"/>, one is created with columns generated from the items
    /// (<see cref="TableOptions.AutoColumns"/>). Change the collection on the UI thread.
    /// </summary>
    /// <remarks>
    /// <see cref="GridTable.SetData"/> and <see cref="GridTable.ReplaceData"/> switch this property to the collection
    /// they are given (with SetCurrentValue, so a binding on it stays). <see cref="GridTable.ClearData"/> and the
    /// "replace" paste empty or refill a collection the grid can change, keeping this property; for any other
    /// collection they switch this property to null or to the pasted rows.
    /// </remarks>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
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
        _surface is { View: not null } surface ? this.TranslatePoint(point, surface) : null;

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
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        UpdateFallbackTheme();
        base.OnAttachedToLogicalTree(e);
    }

    /// <summary>
    /// Resolves the theme: a <see cref="ControlTheme"/> resource keyed by <see cref="GridControl"/> if the application
    /// defines one, otherwise <see cref="DefaultTheme"/>. Re-checked when resources change, so a theme added after the
    /// control was attached still takes over. A theme assigned to <see cref="StyledElement.Theme"/> in code is kept.
    /// </summary>
    private void UpdateFallbackTheme()
    {
        if (Theme is not null && !_themeResolvedHere) return;
        var resolved = this.TryFindResource(typeof(GridControl), out var found) && found is ControlTheme fromResources
            ? fromResources
            : DefaultTheme;
        if (ReferenceEquals(Theme, resolved)) return;
        _settingTheme = true;
        try
        {
            Theme = resolved;
            _themeResolvedHere = true;
        }
        finally
        {
            _settingTheme = false;
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change?.Property == ThemeProperty && !_settingTheme) _themeResolvedHere = false;
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (e is null) throw new ArgumentNullException(nameof(e));
        if (_surface is not null)
        {
            _surface.LinkClicked -= OnLinkClicked;
            _surface.SetScrollBars(null, null);
            _surface.Table = null;
        }

        base.OnApplyTemplate(e);
        _surface = e.NameScope.Find<GridSurface>(SurfacePartName);
        if (_surface is null) return;
        _surface.SetScrollBars(e.NameScope.Find<ScrollBar>(VerticalScrollBarPartName), e.NameScope.Find<ScrollBar>(HorizontalScrollBarPartName));
        _surface.LinkClicked += OnLinkClicked;
        _surface.Table = Table;
    }

    /// <inheritdoc />
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        if (e is not null && ReferenceEquals(e.Source, this)) _surface?.Focus();
    }

    private void OnTableChanged(GridTable? oldTable, GridTable? table)
    {
        // A table that is no longer shown must not be kept alive by the data source's events.
        oldTable?.ReactiveData.Suspend();
        if (oldTable is not null) oldTable.DataSourceChangedInternal -= OnTableDataSourceChanged;
        if (table is not null)
        {
            table.DataSourceChangedInternal += OnTableDataSourceChanged;
            table.ReactiveData.PostToUi = action => Dispatcher.UIThread.Post(action);
            table.ReactiveData.IsUiThread = Dispatcher.UIThread.CheckAccess;
            if (ItemsSource is { } items) table.SetData(items);
            if (!this.IsAttachedToVisualTree()) table.ReactiveData.Suspend();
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

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Table?.ReactiveData.Resume();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Table?.ReactiveData.Suspend();
    }

    private void OnLinkClicked(object? sender, string url) => LinkClicked?.Invoke(this, url);

    private static ControlTheme CreateDefaultTheme() => new(typeof(GridControl))
    {
        Setters =
        {
            new Setter(BackgroundProperty, Brushes.Transparent),
            new Setter(TemplateProperty, new FuncControlTemplate<GridControl>((_, scope) =>
            {
                var surface = new GridSurface { Name = SurfacePartName }.RegisterInNameScope(scope);
                var vertical = new ScrollBar { Name = VerticalScrollBarPartName, Orientation = Orientation.Vertical, Visibility = ScrollBarVisibility.Disabled, AllowAutoHide = false }.RegisterInNameScope(scope);
                var horizontal = new ScrollBar { Name = HorizontalScrollBarPartName, Orientation = Orientation.Horizontal, Visibility = ScrollBarVisibility.Disabled, AllowAutoHide = false }.RegisterInNameScope(scope);
                Grid.SetColumn(vertical, 1);
                Grid.SetRow(horizontal, 1);
                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                    RowDefinitions = new RowDefinitions("*,Auto"),
                    Children = { surface, vertical, horizontal },
                };
                var border = new Border { Child = grid };
                border.Bind(Border.BackgroundProperty, new TemplateBinding(BackgroundProperty));
                border.Bind(Border.BorderBrushProperty, new TemplateBinding(BorderBrushProperty));
                border.Bind(Border.BorderThicknessProperty, new TemplateBinding(BorderThicknessProperty));
                border.Bind(Border.CornerRadiusProperty, new TemplateBinding(CornerRadiusProperty));
                border.Bind(Decorator.PaddingProperty, new TemplateBinding(PaddingProperty));
                return border;
            })),
        },
    };
}
