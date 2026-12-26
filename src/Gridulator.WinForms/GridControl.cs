using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Gridulator.Data;
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.WinForms;

/// <summary>
/// WinForms data grid. Owner-drawn: all layout, painting and interaction logic lives in Gridulator.Core
/// (<see cref="GridView"/>, <see cref="GridPainter"/>, <see cref="GridController"/>); this control converts
/// coordinates and input, and hosts scrollbars and editors.
/// </summary>
[DesignerCategory("Code")]
public class GridControl : Control, IGridHost
{
    private readonly VScrollBar _vScroll = new() { Visible = false, TabStop = false };
    private readonly HScrollBar _hScroll = new() { Visible = false, TabStop = false };
    private readonly Control _corner = new() { Visible = false, TabStop = false, BackColor = SystemColors.Control };
    private readonly GdiResources _resources = new();
    private readonly System.Windows.Forms.Timer _filterTimer = new();
    private readonly ToolTip _toolTip = new();
    private string? _tooltipText;
    private GridTable? _table;
    private GridView? _view;
    private GridController? _controller;
    private Control? _editor;
    private EditorRequest? _editorRequest;
    private Control? _filterEditor;
    private Column? _filterColumn;
    private bool _updatingScroll;
    private bool _committing;

    /// <summary>Creates the control.</summary>
    public GridControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;

        // AutoSize (used with LayoutMode.FitDataTable) may also make the control narrower.
        SetAutoSizeMode(AutoSizeMode.GrowAndShrink);
        Controls.Add(_vScroll);
        Controls.Add(_hScroll);
        Controls.Add(_corner);
        _vScroll.Scroll += (_, _) => OnScrollBar();
        _hScroll.Scroll += (_, _) => OnScrollBar();
        _vScroll.ValueChanged += (_, _) => OnScrollBar();
        _hScroll.ValueChanged += (_, _) => OnScrollBar();
        _filterTimer.Tick += (_, _) => ApplyHeaderFilter();

        // The UI thread and a context that posts to its message loop. The first control created on a thread usually
        // installs a WindowsFormsSynchronizationContext; when another context is current (a host, a test runner),
        // posting to it could run the work on another thread, so a WinForms context for this thread is made instead.
        _uiThread = Environment.CurrentManagedThreadId;
        _uiContext = SynchronizationContext.Current as WindowsFormsSynchronizationContext ?? new WindowsFormsSynchronizationContext();
    }

    private readonly int _uiThread;
    private readonly SynchronizationContext? _uiContext;
    private object? _dataSource;
    private bool _dataSourceInUse; // DataSource was given a collection (and not set to null by the application since)

    /// <summary>
    /// The rows to show: a list, a <c>BindingList</c>, a <c>BindingSource</c>, a <c>DataTable</c> or <c>DataView</c>
    /// (anything <see cref="IListSource"/> or <see cref="IEnumerable"/>). A collection with change notification is followed
    /// as it changes and receives the grid's edits (<see cref="TableOptions.ReactiveData"/>). Without a
    /// <see cref="Table"/>, one is created with columns generated from the items (<see cref="TableOptions.AutoColumns"/>).
    /// Change the collection on the UI thread.
    /// </summary>
    /// <remarks>
    /// <see cref="GridTable.SetData"/> and <see cref="GridTable.ReplaceData"/> switch this property to the collection
    /// they are given. <see cref="GridTable.ClearData"/> and the "replace" paste empty or refill a collection the grid
    /// can change (keeping this property); for any other collection they switch this property to null or to the
    /// pasted rows.
    /// </remarks>
    [DefaultValue(null)]
    [Category("Data")]
    [AttributeProvider(typeof(IListSource))]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            if (ReferenceEquals(value, _dataSource)) return;
            if (value is not null && value is not IListSource && value is not IEnumerable)
            {
                throw new ArgumentException("DataSource must be an IListSource (DataTable, DataSet) or an IEnumerable.", nameof(value));
            }

            _dataSource = value;
            _dataSourceInUse = value is not null;
            if (Table is { } table) table.SetData(ResolveDataSource());
            else if (value is not null) Table = new GridTable(new TableOptions { AutoColumns = true });
        }
    }

    private IEnumerable? ResolveDataSource() => _dataSource is IListSource source ? source.GetList() : _dataSource as IEnumerable;

    /// <summary>
    /// The table switched to another collection (SetData, ReplaceData, or ClearData on a collection it cannot
    /// change): DataSource follows, so it never names a collection the grid no longer shows.
    /// </summary>
    private void OnTableDataSourceChanged(IEnumerable? data)
    {
        if (!_dataSourceInUse || ReferenceEquals(ResolveDataSource(), data)) return;
        _dataSource = data;
    }

    /// <summary>The table shown by this control. Assign one, or call <see cref="Load"/>.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GridTable? Table
    {
        get => _table;
        set => Attach(value);
    }

    /// <summary>The view (scroll position, focus, hit testing).</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal GridView? View => _view;

    /// <summary>The input controller.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal GridController? Controller => _controller;

    /// <summary>Scrolls a row into view (Tabulator <c>scrollToRow</c>).</summary>
    public void ScrollToRow(Row row, ScrollPosition position = ScrollPosition.Nearest)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        _view?.ScrollToRow(row, position);
    }

    /// <summary>Scrolls a column into view (Tabulator <c>scrollToColumn</c>).</summary>
    public void ScrollToColumn(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        _view?.ScrollToColumn(column);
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
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Cell? FocusedCell
    {
        get => _view?.FocusedCell;
        set
        {
            if (_controller is not null) _controller.FocusCell(value);
            else if (value is not null) throw new ArgumentException("The cell is not displayed by this grid.", nameof(value));
        }
    }

    /// <summary>The data cell at a point in client coordinates (pixels, as in <see cref="MouseEventArgs.Location"/>), or null.</summary>
    public Cell? GetCellAt(Point point) => _view?.GetCellAt(point.X / DpiScale, point.Y / DpiScale);

    /// <summary>
    /// The data row at a point in client coordinates (pixels), or null. The empty part of a row right of the last
    /// column counts; group headers and calculation rows do not.
    /// </summary>
    public Row? GetRowAt(Point point) => _view?.GetRowAt(point.X / DpiScale, point.Y / DpiScale);

    /// <summary>
    /// The column at a point in client coordinates (pixels), or null: the column or column group whose header is
    /// there, or the column under the point in the body.
    /// </summary>
    public Column? GetColumnAt(Point point) => _view?.GetColumnAt(point.X / DpiScale, point.Y / DpiScale);

    /// <summary>Creates a table from options and shows it.</summary>
    public GridTable Load(TableOptions options)
    {
        var table = new GridTable(options);
        Attach(table);
        return table;
    }

    private float DpiScale => DeviceDpi / 96f;

    private void Attach(GridTable? table)
    {
        if (ReferenceEquals(table, _table)) return;
        CloseEditor();
        CloseHeaderFilter(apply: false);
        if (_table is not null)
        {
            // A table that is no longer shown (or a disposed control) must not be kept alive by the data source's events.
            _table.ReactiveData.Suspend();
            _table.DataSourceChangedInternal -= OnTableDataSourceChanged;
            _table.Edit.EditStarted -= OnEditStarted;
            _table.Edit.EditEnded -= OnEditFinished;
        }

        if (_view is not null)
        {
            _view.RenderRequested -= OnRenderRequested;
            _view.ScrollChanged -= OnViewScrollChanged;
            _view.DesiredWidthChanged -= OnDesiredWidthChanged;
        }

        if (_controller is not null) _controller.LinkClicked -= OnLinkClicked;

        _table = table;
        _view = null;
        _controller = null;
        if (table is not null)
        {
            var uiThread = _uiThread;
            var context = _uiContext;
            table.ReactiveData.IsUiThread = () => Environment.CurrentManagedThreadId == uiThread;
            table.ReactiveData.PostToUi = context is null ? null : action => context.Post(_ => action(), null);
            table.DataSourceChangedInternal += OnTableDataSourceChanged;
            if (ResolveDataSource() is { } items) table.SetData(items);
            table.ReactiveData.Resume();
            _view = new GridView(table) { Measurer = _resources, HasFocus = Focused };
            _controller = new GridController(_view, this);
            _view.RenderRequested += OnRenderRequested;
            _view.ScrollChanged += OnViewScrollChanged;
            _view.DesiredWidthChanged += OnDesiredWidthChanged;
            _controller.LinkClicked += OnLinkClicked;
            table.Edit.EditStarted += OnEditStarted;
            table.Edit.EditEnded += OnEditFinished;
            UpdateLayout();
        }

        Invalidate();
    }

    private void OnLinkClicked(object? sender, string url) => LinkClicked?.Invoke(this, url);

    private void OnRenderRequested(object? sender, EventArgs e)
    {
        Invalidate();
        PositionEditor();
    }

    // LayoutMode.FitDataTable: with AutoSize the parent sizes the control to GetPreferredSize, so lay it out again.
    private void OnDesiredWidthChanged(object? sender, EventArgs e)
    {
        if (AutoSize) Parent?.PerformLayout(this, nameof(PreferredSize));
    }

    /// <summary>
    /// With <see cref="LayoutMode.FitDataTable"/>, the preferred width is the total column width (plus a shown vertical
    /// scroll bar), so a control with <see cref="Control.AutoSize"/> set shrinks to its columns. The height is kept.
    /// </summary>
    /// <param name="proposedSize">The size offered by the parent's layout.</param>
    /// <returns>The preferred size.</returns>
    public override Size GetPreferredSize(Size proposedSize)
    {
        if (_view is null || _view.Table.Options.Layout != LayoutMode.FitDataTable) return base.GetPreferredSize(proposedSize);
        var content = _view.GetDesiredWidth(double.PositiveInfinity);
        if (content <= 0) return base.GetPreferredSize(proposedSize);
        var width = (int)Math.Ceiling(content * DpiScale) + (_vScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0);
        return new Size(width, Height);
    }

    private void OnViewScrollChanged(object? sender, EventArgs e)
    {
        UpdateScrollBars();
        PositionEditor();
    }

    // ---------------- layout & scrolling ----------------

    /// <inheritdoc />
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateLayout();
    }

    /// <inheritdoc />
    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateLayout();
    }

    private void UpdateLayout()
    {
        if (_view is null) return;
        var scale = DpiScale;
        var vw = SystemInformation.VerticalScrollBarWidth;
        var hh = SystemInformation.HorizontalScrollBarHeight;
        var client = ClientSize;
        bool needV = false, needH = false;

        // Showing one scrollbar can make the other necessary; two passes settle it.
        for (var pass = 0; pass < 3; pass++)
        {
            var w = Math.Max(0, client.Width - (needV ? vw : 0));
            var h = Math.Max(0, client.Height - (needH ? hh : 0));
            _view.SetViewport(w / scale, h / scale, client.Width / scale);
            var v = _view.MaxScrollY > 0;
            var hz = _view.MaxScrollX > 0;
            if (v == needV && hz == needH) break;
            needV = v;
            needH = hz;
        }

        _vScroll.Visible = needV;
        _hScroll.Visible = needH;
        _corner.Visible = needV && needH;
        _vScroll.SetBounds(client.Width - vw, 0, vw, Math.Max(0, client.Height - (needH ? hh : 0)));
        _hScroll.SetBounds(0, client.Height - hh, Math.Max(0, client.Width - (needV ? vw : 0)), hh);
        _corner.SetBounds(client.Width - vw, client.Height - hh, vw, hh);
        UpdateScrollBars();
        PositionEditor();
    }

    private void UpdateScrollBars()
    {
        if (_view is null) return;
        if (_vScroll.Visible != _view.MaxScrollY > 0 || _hScroll.Visible != _view.MaxScrollX > 0)
        {
            // Range changed enough to show/hide a bar: redo the whole layout (it calls back here).
            if (!_updatingScroll)
            {
                _updatingScroll = true;
                try
                {
                    UpdateLayout();
                }
                finally
                {
                    _updatingScroll = false;
                }

                return;
            }
        }

        _updatingScroll = true;
        try
        {
            Configure(_vScroll, _view.MaxScrollY, _view.BodyRect.Height, _view.RowHeight, _view.ScrollY);
            var scrollWidth = Math.Max(1, _view.ViewportWidth - _view.FrozenLeftWidth - _view.FrozenRightWidth);
            Configure(_hScroll, _view.MaxScrollX, scrollWidth, 40, _view.ScrollX);
        }
        finally
        {
            _updatingScroll = false;
        }
    }

    private static void Configure(ScrollBar bar, double max, double page, double small, double value)
    {
        var large = Math.Max(1, (int)page);
        bar.Minimum = 0;
        bar.LargeChange = large;
        bar.SmallChange = Math.Max(1, (int)small);
        bar.Maximum = Math.Max(0, (int)Math.Ceiling(max)) + large - 1;
        bar.Value = Math.Max(0, Math.Min((int)Math.Round(value), bar.Maximum - large + 1));
    }

    private void OnScrollBar()
    {
        if (_updatingScroll || _view is null) return;
        _view.SetScroll(_hScroll.Visible ? _hScroll.Value : 0, _vScroll.Visible ? _vScroll.Value : 0);
    }

    // ---------------- painting ----------------

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        if (e is null) throw new ArgumentNullException(nameof(e));
        if (_view is null)
        {
            e.Graphics.Clear(BackColor);
            return;
        }

        var scale = DpiScale;
        var state = e.Graphics.Save();
        e.Graphics.ScaleTransform(scale, scale);
        GridPainter.Paint(new GdiCanvas(e.Graphics, _resources), _view);
        e.Graphics.Restore(state);
    }

    /// <summary>Renders the grid (without scrollbars or editors) to a bitmap of the current size.</summary>
    public Bitmap RenderToBitmap()
    {
        var bitmap = new Bitmap(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));
        using var g = Graphics.FromImage(bitmap);
        g.Clear(BackColor);
        if (_view is not null)
        {
            g.ScaleTransform(DpiScale, DpiScale);
            GridPainter.Paint(new GdiCanvas(g, _resources), _view);
        }

        return bitmap;
    }

    // ---------------- focus ----------------

    /// <inheritdoc />
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        if (_view is not null)
        {
            _view.HasFocus = true;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        if (_view is not null)
        {
            _view.HasFocus = _editor is not null && _editor.ContainsFocus;
            if (!_view.HasFocus) _controller?.FocusLost();
            Invalidate();
        }
    }

    // ---------------- mouse ----------------

    private static KeyModifiers Mods()
    {
        var m = KeyModifiers.None;
        var keys = ModifierKeys;
        if ((keys & Keys.Shift) != 0) m |= KeyModifiers.Shift;
        if ((keys & Keys.Control) != 0) m |= KeyModifiers.Control;
        if ((keys & Keys.Alt) != 0) m |= KeyModifiers.Alt;
        return m;
    }

    private static PointerButton Button(MouseButtons b) => b switch
    {
        MouseButtons.Right => PointerButton.Right,
        MouseButtons.Middle => PointerButton.Middle,
        _ => PointerButton.Left,
    };

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e is null || _controller is null) return;
        if (_filterEditor is not null) CloseHeaderFilter(apply: true);
        _controller.PointerDown(e.X / DpiScale, e.Y / DpiScale, Button(e.Button), Mods(), e.Clicks);
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e is null || _controller is null) return;
        _controller.PointerMove(e.X / DpiScale, e.Y / DpiScale, (e.Button & MouseButtons.Left) != 0, Mods());
        UpdateTooltip(e.Button == MouseButtons.None ? _view?.GetTooltip(e.X / DpiScale, e.Y / DpiScale) : null);
    }

    private void UpdateTooltip(string? text)
    {
        if (text == _tooltipText) return;
        _tooltipText = text;
        _toolTip.SetToolTip(this, text);
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e is null || _controller is null) return;
        _controller.PointerUp(e.X / DpiScale, e.Y / DpiScale, Button(e.Button), Mods());
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _controller?.PointerLeave();
        UpdateTooltip(null);
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is null || _controller is null) return;
        _controller.Wheel(0, -e.Delta / 120.0, Mods());
    }

    // ---------------- keyboard ----------------

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        switch (keyData & Keys.KeyCode)
        {
            case Keys.Up:
            case Keys.Down:
            case Keys.Left:
            case Keys.Right:
            case Keys.PageUp:
            case Keys.PageDown:
            case Keys.Home:
            case Keys.End:
            case Keys.Enter:
            case Keys.Escape:
                return true;
            case Keys.Tab:
                // Tab moves between cells; Ctrl+Tab still leaves the grid.
                return (keyData & Keys.Control) == 0 && _table?.Options.Keybindings == true;
        }

        return base.IsInputKey(keyData);
    }

    /// <summary>The context-menu (Apps) key or Shift+F10.</summary>
    internal static bool IsContextMenuKey(Keys key, bool shift) => key == Keys.Apps || (key == Keys.F10 && shift);

    /// <summary>Maps a WinForms key code to a grid key.</summary>
    internal static GridKey MapKey(Keys key) => key switch
    {
        Keys.Up => GridKey.Up,
        Keys.Down => GridKey.Down,
        Keys.Left => GridKey.Left,
        Keys.Right => GridKey.Right,
        Keys.PageUp => GridKey.PageUp,
        Keys.PageDown => GridKey.PageDown,
        Keys.Home => GridKey.Home,
        Keys.End => GridKey.End,
        Keys.Tab => GridKey.Tab,
        Keys.Enter => GridKey.Enter,
        Keys.Escape => GridKey.Escape,
        Keys.Space => GridKey.Space,
        Keys.F2 => GridKey.F2,
        Keys.Delete => GridKey.Delete,
        Keys.Back => GridKey.Backspace,
        Keys.A => GridKey.A,
        Keys.C => GridKey.C,
        Keys.V => GridKey.V,
        Keys.Y => GridKey.Y,
        Keys.Z => GridKey.Z,
        _ => GridKey.None,
    };

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is null || e.Handled || _controller is null) return;
        var key = IsContextMenuKey(e.KeyCode, e.Shift) ? GridKey.ContextMenu : MapKey(e.KeyCode);
        if (key == GridKey.None) return;
        if (_controller.KeyDown(key, Mods()))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <inheritdoc />
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e is null || e.Handled || _controller is null || char.IsControl(e.KeyChar)) return;
        if ((ModifierKeys & (Keys.Control | Keys.Alt)) == Keys.Control) return;

        // Characters typed (or committed by an IME) before focus reached the new editor belong to it.
        if (_editor is TextBox open)
        {
            open.SelectedText = e.KeyChar.ToString();
            open.Focus();
            e.Handled = true;
            return;
        }

        if (_controller.TextInput(e.KeyChar.ToString())) e.Handled = true;
    }

    // ---------------- cell editors ----------------

    private void OnEditStarted(object? sender, EditorRequest request)
    {
        CloseEditor();
        if (request.HasNoControl) return; // tickCross toggles; star and progress are drawn in the cell by Core
        _editorRequest = request;
        _editor = CreateEditor(request);
        _editor.Font = _resources.GetFont(_table!.Theme.CellFont.With(size: _table.Theme.CellFont.Size * DpiScale));
        _editor.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Tab or Keys.Enter or Keys.Escape or Keys.Up or Keys.Down) e.IsInputKey = true;
        };
        _editor.KeyDown += OnEditorKeyDown;

        // A press on the editor can be the second click of a double click on the cell (CellDoubleClick). Windows does
        // not count presses on different windows together, so the controller also checks the time since the click
        // that opened the editor; a double click inside the editor arrives as MouseDoubleClick.
        _editor.MouseDown += (_, e) =>
        {
            if (_editorRequest == request && e.Button == MouseButtons.Left)
                _controller?.EditorPointerDown(e.Clicks, Mods(), SystemInformation.DoubleClickTime);
        };
        _editor.MouseDoubleClick += (_, e) =>
        {
            if (_editorRequest == request && e.Button == MouseButtons.Left)
                _controller?.EditorPointerDown(2, Mods(), SystemInformation.DoubleClickTime);
        };
        _editor.Leave += (_, _) =>
        {
            if (_editorRequest == request && !_committing) CommitEditor(EditorExit.Commit);
        };
        Controls.Add(_editor);
        _editor.BringToFront();
        PositionEditor();
        _editor.Focus();
        if (_editor is ComboBox { DropDownStyle: ComboBoxStyle.DropDownList } combo && request.TypedText is null)
        {
            Post((() =>
            {
                if (_editor == combo) combo.DroppedDown = true;
            }));
        }
    }

    private static Control CreateEditor(EditorRequest request)
    {
        switch (request.Kind)
        {
            case EditorKind.Date:
            case EditorKind.Time:
            case EditorKind.DateTime:
                return CreateDatePicker(request);

            case EditorKind.Range:
                // Upstream input type="range". TrackBar takes whole numbers: its value is the step from min.
                return new TrackBar
                {
                    Minimum = 0,
                    Maximum = request.RangeStepCount,
                    Value = request.RangeStepOf(request.RangeValue),
                    SmallChange = 1,
                    LargeChange = 1,
                    TickStyle = TickStyle.None,
                    AutoSize = false,
                };

            case EditorKind.List:
                var combo = new ComboBox
                {
                    DropDownStyle = request.AllowsFreeText ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList,
                    FlatStyle = FlatStyle.Flat,
                    DisplayMember = "Value",
                    IntegralHeight = false,
                };
                var values = request.ListValues();
                foreach (var kv in values) combo.Items.Add(kv);
                for (var i = 0; i < values.Count; i++)
                {
                    if (JsValue.LooseEquals(values[i].Key, request.InitialValue)) combo.SelectedIndex = i;
                }

                if (request.AllowsFreeText)
                {
                    combo.Text = request.InitialText;
                    combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                    combo.AutoCompleteSource = AutoCompleteSource.ListItems;
                }

                return combo;

            default:
                var multiline = request.Kind == EditorKind.MultilineText;
                var box = new TextBox
                {
                    BorderStyle = BorderStyle.None,
                    Multiline = multiline,
                    AcceptsReturn = multiline,
                    Text = request.InitialText,
                    TextAlign = request.Cell.Column.HozAlign switch
                    {
                        HorizontalAlign.Right => HorizontalAlignment.Right,
                        HorizontalAlign.Center => HorizontalAlignment.Center,
                        _ => HorizontalAlignment.Left,
                    },
                };
                if (request.TypedText is not null) box.SelectionStart = box.TextLength;
                else box.SelectAll();
                return box;
        }
    }

    /// <summary>
    /// The date, time and datetime editors: a DateTimePicker. The check box clears the value (a browser's date input
    /// can be emptied). Up and Down change the part at the caret, Alt+Down opens the calendar.
    /// </summary>
    private static DateTimePicker CreateDatePicker(EditorRequest request)
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat;
        var picker = new DateTimePicker { ShowCheckBox = true };
        switch (request.Kind)
        {
            case EditorKind.Date:
                picker.Format = DateTimePickerFormat.Short;
                break;
            case EditorKind.Time:
                picker.Format = DateTimePickerFormat.Custom;
                picker.CustomFormat = "HH:mm";
                picker.ShowUpDown = true;
                break;
            default:
                picker.Format = DateTimePickerFormat.Custom;
                picker.CustomFormat = culture.ShortDatePattern + " HH:mm";
                break;
        }

        var value = request.PickerValue;
        var inRange = value is not { } v
            || ((request.MinDate is not { } min || v.Date >= min) && (request.MaxDate is not { } max || v.Date <= max));
        if (inRange)
        {
            if (request.MinDate is { } lo && lo > DateTimePicker.MinimumDateTime) picker.MinDate = lo;
            if (request.MaxDate is { } hi && hi < DateTimePicker.MaximumDateTime) picker.MaxDate = hi.Date.AddDays(1).AddTicks(-1);
        }

        if (value is { } start && start >= DateTimePicker.MinimumDateTime && start <= DateTimePicker.MaximumDateTime)
        {
            picker.Value = request.Kind == EditorKind.DateTime ? new DateTime(start.Year, start.Month, start.Day, start.Hour, start.Minute, 0) : start;
            picker.Checked = true;
        }
        else
        {
            picker.Checked = false;
        }

        return picker;
    }

    private object? EditorValue()
    {
        if (_editor is TrackBar track && _editorRequest is { } rangeRequest) return rangeRequest.RangeValueOf(track.Value);
        if (_editor is DateTimePicker picker && _editorRequest is { } dateRequest)
            return dateRequest.ValueFromPicker(picker.Checked ? picker.Value : null);
        switch (_editor)
        {
            case ComboBox combo:
                if (combo.SelectedItem is KeyValuePair<object?, string> kv && (combo.DropDownStyle == ComboBoxStyle.DropDownList || combo.Text == kv.Value))
                    return kv.Key;
                return combo.DropDownStyle == ComboBoxStyle.DropDownList ? _editorRequest?.InitialValue : combo.Text;
            case TextBox box:
                return box.Text;
            default:
                return _editorRequest?.InitialValue;
        }
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (_editorRequest is null) return;
        var multiline = _editorRequest.Kind == EditorKind.MultilineText;
        var list = _editor is ComboBox { DroppedDown: true };
        EditorExit? exit = e.KeyCode switch
        {
            Keys.Enter when e.Control => EditorExit.Commit,
            Keys.Enter when !multiline => e.Shift ? EditorExit.ShiftEnter : EditorExit.Enter,
            Keys.Tab => e.Shift ? EditorExit.Previous : EditorExit.Next,
            Keys.Up when !multiline && !list && _editorRequest.Kind != EditorKind.List && !_editorRequest.ArrowsChangeValue => EditorExit.Up,
            Keys.Down when !multiline && !list && _editorRequest.Kind != EditorKind.List && !_editorRequest.ArrowsChangeValue => EditorExit.Down,
            _ => null,
        };

        if (e.KeyCode == Keys.Escape)
        {
            e.Handled = e.SuppressKeyPress = true;
            _controller?.CancelEditor();
            return;
        }

        if (exit is { } x)
        {
            e.Handled = e.SuppressKeyPress = true;
            CommitEditor(x);
        }
    }

    private bool CommitEditor(EditorExit exit)
    {
        if (_controller is null || _editorRequest is null) return true;
        _committing = true;
        try
        {
            var ok = _controller.CommitEditor(EditorValue(), exit);
            if (!ok && _editor is not null)
            {
                // Blocking validation: keep the editor open and focused (upstream keeps focus in the editor).
                var editor = _editor;
                Post((() =>
                {
                    if (_editor == editor) editor.Focus();
                }));
            }

            return ok;
        }
        finally
        {
            _committing = false;
        }
    }

    private void OnEditFinished(object? sender, EditorRequest request)
    {
        if (request == _editorRequest) CloseEditor();
    }

    private void CloseEditor()
    {
        if (_editor is null) return;
        var editor = _editor;
        var hadFocus = editor.ContainsFocus;
        _editor = null;
        _editorRequest = null;
        Controls.Remove(editor);
        editor.Dispose();
        if (hadFocus) Focus();
        Invalidate();
    }

    private void PositionEditor()
    {
        if (_view is null) return;
        if (_editor is { } editor && _editorRequest is { } request)
        {
            var r = _view.GetCellRect(request.Cell);
            var clip = _view.GetColumnClip(request.Cell.Column, _view.BodyRect);
            if (r.Intersect(clip).IsEmpty)
            {
                // Hiding the focused editor raises Leave synchronously, which commits and closes it right here
                // (the same outcome as WPF/Avalonia, where losing focus commits). Don't touch it afterwards.
                editor.Visible = false;
            }
            else
            {
                editor.Visible = true;
                editor.Bounds = ToDevice(editor is TextBox { Multiline: false } ? Center(r.Deflate(3, 0), editor.PreferredSize.Height / DpiScale) : r.Deflate(2, 2));
            }
        }

        if (_filterEditor is not null && _filterColumn is not null)
        {
            var r = _view.GetHeaderFilterRect(_filterColumn);
            _filterEditor.Bounds = ToDevice(_filterEditor is TextBox ? Center(r.Deflate(3, 0), _filterEditor.PreferredSize.Height / DpiScale) : r);
        }
    }

    private static GridRect Center(GridRect r, double height) => new(r.X, r.Y + Math.Max(0, (r.Height - height) / 2), r.Width, Math.Min(height, r.Height));

    private Rectangle ToDevice(GridRect r)
    {
        var s = DpiScale;
        return Rectangle.FromLTRB((int)Math.Round(r.X * s), (int)Math.Round(r.Y * s), (int)Math.Round(r.Right * s), (int)Math.Round(r.Bottom * s));
    }

    // ---------------- header filters ----------------

    void IGridHost.ShowHeaderFilterEditor(Column column, GridRect bounds)
    {
        CloseHeaderFilter(apply: true);
        _filterColumn = column;
        var kind = FilterModule.HeaderFilterKind(column);
        Control editor;
        if (kind is EditorKind.List or EditorKind.Toggle)
        {
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, DisplayMember = "Value" };
            var values = FilterModule.HeaderFilterListValues(column);
            foreach (var kv in values) combo.Items.Add(kv);
            for (var i = 0; i < values.Count; i++)
            {
                if (JsValue.LooseEquals(values[i].Key, column.HeaderFilterValue) && (values[i].Key is not null || column.HeaderFilterValue is null)) combo.SelectedIndex = i;
            }

            combo.SelectionChangeCommitted += (_, _) => ApplyHeaderFilter();
            combo.DropDownClosed += (_, _) => Post((() =>
            {
                if (_filterEditor == combo) CloseHeaderFilter(apply: true);
            }));

            // Esc (ComboBox treats it as an input key while the list is open): restore the filter value from before the
            // box opened, even if moving through the list already applied another value, like the text box.
            combo.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Escape) return;
                e.Handled = e.SuppressKeyPress = true;
                CancelHeaderFilter();
                Focus();
            };
            editor = combo;
        }
        else
        {
            var box = new TextBox { BorderStyle = BorderStyle.None, Text = column.HeaderFilterValue is null ? string.Empty : JsValue.ToDisplayString(column.HeaderFilterValue) };
            box.TextChanged += (_, _) =>
            {
                _filterTimer.Stop();
                _filterTimer.Interval = Math.Max(1, _table?.Options.HeaderFilterLiveFilterDelay ?? 300);
                _filterTimer.Start();
            };
            box.KeyDown += (_, e) =>
            {
                if (e.KeyCode is Keys.Enter or Keys.Escape)
                {
                    e.Handled = e.SuppressKeyPress = true;
                    if (e.KeyCode == Keys.Escape) CancelHeaderFilter();
                    else CloseHeaderFilter(apply: true);
                    Focus();
                }
            };
            box.SelectAll();
            editor = box;
        }

        editor.Font = _resources.GetFont(_table!.Theme.CellFont.With(size: _table.Theme.CellFont.Size * DpiScale));
        editor.Leave += (_, _) => Post((() =>
        {
            if (_filterEditor == editor) CloseHeaderFilter(apply: true);
        }));
        _filterEditor = editor;
        Controls.Add(editor);
        editor.BringToFront();
        PositionEditor();
        editor.Focus();
        if (editor is ComboBox c) c.DroppedDown = true;
    }

    private void ApplyHeaderFilter()
    {
        _filterTimer.Stop();
        if (_controller is null || _filterColumn is null || _filterEditor is null) return;
        object? value = _filterEditor switch
        {
            ComboBox { SelectedItem: KeyValuePair<object?, string> kv } => kv.Key,
            ComboBox => null,
            _ => _filterEditor.Text,
        };
        _controller.UpdateHeaderFilterValue(_filterColumn, value);
    }

    // Esc: restore the value from before the editor opened and close it without applying the typed text.
    private void CancelHeaderFilter()
    {
        _filterTimer.Stop();
        if (_controller is not null && _filterColumn is not null) _controller.CancelHeaderFilterEdit(_filterColumn);
        CloseHeaderFilter(apply: false);
    }

    private void CloseHeaderFilter(bool apply)
    {
        if (_filterEditor is null) return;
        if (apply) ApplyHeaderFilter();
        _filterTimer.Stop();
        var editor = _filterEditor;
        _filterEditor = null;
        _filterColumn = null;
        Controls.Remove(editor);
        editor.Dispose();
        Invalidate();
    }

    /// <summary>Runs an action after the current message; skipped if the control has no window yet (nothing to focus or close).</summary>
    private void Post(Action action)
    {
        if (IsHandleCreated && !IsDisposed) BeginInvoke(action);
    }

    // ---------------- IGridHost ----------------

    void IGridHost.SetCursor(GridCursor cursor) => Cursor = cursor switch
    {
        GridCursor.Hand => Cursors.Hand,
        GridCursor.ResizeHorizontal => Cursors.SizeWE,
        GridCursor.Move => Cursors.SizeAll,
        GridCursor.Crosshair => Cursors.Cross,
        GridCursor.ResizeVertical => Cursors.SizeNS,
        _ => Cursors.Default,
    };

    string? IGridHost.GetClipboardText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }
        catch (ExternalException)
        {
            return null;
        }
    }

    void IGridHost.SetClipboardText(string text)
    {
        try
        {
            if (string.IsNullOrEmpty(text)) Clipboard.Clear();
            else Clipboard.SetText(text);
        }
        catch (ExternalException)
        {
            // Clipboard is locked by another process; ignore like a failed browser copy.
        }
    }

    bool IGridHost.CommitActiveEditor() => _editorRequest is null || CommitEditor(EditorExit.Commit);

    void IGridHost.FocusGrid()
    {
        if (!Focused && (_editor is null || !_editor.ContainsFocus)) Focus();
    }

    // ---------------- menus and popups ----------------

    void IGridHost.ShowMenu(GridMenu menu, double x, double y)
    {
        var strip = CreateContextMenu(menu);
        strip.Closed += (_, _) =>
        {
            menu.NotifyClosed();

            // Disposed after the current message, so the chosen item's Click (raised after Closed) still runs.
            Post(strip.Dispose);
        };
        strip.Show(this, new Point((int)Math.Round(x * DpiScale), (int)Math.Round(y * DpiScale)));
    }

    /// <summary>Builds the native menu for a Core menu (not shown).</summary>
    internal static ContextMenuStrip CreateContextMenu(GridMenu menu)
    {
        var strip = new ContextMenuStrip();
        AddMenuItems(strip.Items, menu.Entries);
        return strip;
    }

    private static void AddMenuItems(ToolStripItemCollection items, IReadOnlyList<GridMenuEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.IsSeparator)
            {
                items.Add(new ToolStripSeparator());
                continue;
            }

            // '&' marks an access key in WinForms; doubling it shows the label as typed.
            var item = new ToolStripMenuItem(entry.Text.Replace("&", "&&")) { Enabled = entry.Enabled };
            if (entry.Children.Count > 0) AddMenuItems(item.DropDownItems, entry.Children);
            else item.Click += (_, _) => entry.Invoke();
            items.Add(item);
        }
    }

    void IGridHost.ShowPopup(GridPopup popup, double x, double y)
    {
        var dropDown = CreatePopup(popup, DpiScale);
        dropDown.Closed += (_, _) =>
        {
            popup.NotifyClosed();
            Post(() =>
            {
                // Removing the host first gives a control supplied by the application back (not disposed with the popup).
                dropDown.Items.Clear();
                dropDown.Dispose();
            });
        };
        dropDown.Show(this, new Point((int)Math.Round(x * DpiScale), (int)Math.Round(y * DpiScale)));
    }

    /// <summary>
    /// Builds the native popup for Core popup content (not shown): a <see cref="Control"/> is shown as it is, anything
    /// else as plain text.
    /// </summary>
    internal static ToolStripDropDown CreatePopup(GridPopup popup, double dpiScale)
    {
        var content = popup.Content as Control ?? new Label
        {
            Text = popup.Content as string ?? popup.Content.ToString(),
            AutoSize = true,
            UseMnemonic = false,
            MaximumSize = new Size((int)(400 * dpiScale), 0),
            Padding = new Padding((int)(4 * dpiScale)),
            BackColor = SystemColors.Window,
            ForeColor = SystemColors.WindowText,
        };
        var host = new ToolStripControlHost(content) { AutoSize = true, Margin = Padding.Empty, Padding = Padding.Empty };
        var dropDown = new ToolStripDropDown { AutoClose = true, Padding = Padding.Empty, BackColor = SystemColors.Window };
        dropDown.Items.Add(host);
        return dropDown;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Attach(null);
            _filterTimer.Dispose();
            _toolTip.Dispose();
            _resources.Dispose();
        }

        base.Dispose(disposing);
    }
}
