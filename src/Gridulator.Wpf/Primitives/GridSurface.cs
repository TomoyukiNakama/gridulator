using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Gridulator.Data;
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;
using GridView = Gridulator.Rendering.GridView;
using WpfCursor = System.Windows.Input.Cursor;

namespace Gridulator.Wpf.Primitives;

/// <summary>
/// The drawing surface of <see cref="GridControl"/>: owner-drawn via <see cref="OnRender"/>, converts input for the
/// Core controller and hosts the in-cell and header-filter editors. Place it in a <see cref="GridControl"/> template
/// as <c>PART_Surface</c>; it has no public API of its own.
/// </summary>
public sealed class GridSurface : FrameworkElement, IGridHost
{
    private readonly List<UIElement> _children = new();
    private readonly WpfResources _resources = new();
    private readonly DispatcherTimer _filterTimer = new();
    private ScrollBar? _vScroll;
    private ScrollBar? _hScroll;
    private GridTable? _table;
    private GridView? _view;
    private GridController? _controller;
    private Control? _editor;
    private EditorRequest? _editorRequest;
    private Control? _filterEditor;
    private Column? _filterColumn;
    private bool _updatingScroll;
    private bool _committing;

    static GridSurface()
    {
        FocusableProperty.OverrideMetadata(typeof(GridSurface), new FrameworkPropertyMetadata(true));
        KeyboardNavigation.IsTabStopProperty.OverrideMetadata(typeof(GridSurface), new FrameworkPropertyMetadata(true));
    }

    /// <summary>Creates the surface (used by the <see cref="GridControl"/> template).</summary>
    public GridSurface()
    {
        _filterTimer.Tick += (_, _) => ApplyHeaderFilter();
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        ClipToBounds = true;
    }

    /// <summary>The table shown (set by <see cref="GridControl"/>).</summary>
    internal GridTable? Table
    {
        get => _table;
        set => Attach(value);
    }

    /// <summary>The view (scroll position, focus, hit testing).</summary>
    internal GridView? View => _view;

    /// <summary>The input controller.</summary>
    internal GridController? Controller => _controller;

    /// <summary>A link cell was clicked.</summary>
    internal event EventHandler<string>? LinkClicked;

    /// <summary>Connects the template's scroll bars (either may be null: the grid then scrolls by wheel and keyboard only).</summary>
    internal void SetScrollBars(ScrollBar? vertical, ScrollBar? horizontal)
    {
        if (_vScroll is not null) _vScroll.ValueChanged -= OnScrollBarValueChanged;
        if (_hScroll is not null) _hScroll.ValueChanged -= OnScrollBarValueChanged;
        _vScroll = vertical;
        _hScroll = horizontal;
        if (_vScroll is not null) _vScroll.ValueChanged += OnScrollBarValueChanged;
        if (_hScroll is not null) _hScroll.ValueChanged += OnScrollBarValueChanged;
        InvalidateArrange();
    }

    private void OnScrollBarValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => OnScrollBar();

    // ---------------- children ----------------

    private void AddChild(UIElement child)
    {
        _children.Add(child);
        AddVisualChild(child);
        AddLogicalChild(child);
        InvalidateMeasure();
    }

    private void RemoveChild(UIElement child)
    {
        if (!_children.Remove(child)) return;
        RemoveVisualChild(child);
        RemoveLogicalChild(child);
    }

    /// <inheritdoc />
    protected override int VisualChildrenCount => _children.Count;

    /// <inheritdoc />
    protected override Visual GetVisualChild(int index) => _children[index];

    /// <inheritdoc />
    protected override System.Collections.IEnumerator LogicalChildren => _children.GetEnumerator();

    // ---------------- table ----------------

    private void Attach(GridTable? table)
    {
        if (ReferenceEquals(table, _table)) return;
        CloseEditor();
        CloseHeaderFilter(apply: false);
        if (_table is not null)
        {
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
            _resources.PixelsPerDip = PixelsPerDip;
            _view = new GridView(table) { Measurer = _resources, HasFocus = IsKeyboardFocusWithin };
            _controller = new GridController(_view, this);
            _view.RenderRequested += OnRenderRequested;
            _view.ScrollChanged += OnViewScrollChanged;
            _view.DesiredWidthChanged += OnDesiredWidthChanged;
            _controller.LinkClicked += OnLinkClicked;
            table.Edit.EditStarted += OnEditStarted;
            table.Edit.EditEnded += OnEditFinished;
        }

        InvalidateMeasure();
        InvalidateArrange();
        InvalidateVisual();
    }

    private double PixelsPerDip => VisualTreeHelper.GetDpi(this).PixelsPerDip;

    private void OnLinkClicked(object? sender, string url) => LinkClicked?.Invoke(this, url);

    private void OnRenderRequested(object? sender, EventArgs e)
    {
        InvalidateVisual();
        PositionEditors();
    }

    // LayoutMode.FitDataTable: the surface asks for the column width, so remeasure when it changes.
    private void OnDesiredWidthChanged(object? sender, EventArgs e) => InvalidateMeasure();

    private void OnViewScrollChanged(object? sender, EventArgs e)
    {
        if (_view is not null && (IsShown(_vScroll) != _view.MaxScrollY > 0 || IsShown(_hScroll) != _view.MaxScrollX > 0))
            InvalidateArrange();
        UpdateScrollBars();
        PositionEditors();
    }

    private static bool IsShown(ScrollBar? bar) => bar is not null && bar.Visibility == Visibility.Visible;

    private static double Thickness(ScrollBar? bar, bool vertical)
    {
        if (bar is null || bar.Visibility != Visibility.Visible) return 0;
        var set = vertical ? bar.Width : bar.Height;
        if (!double.IsNaN(set)) return set;
        // DesiredSize, not ActualWidth: the parent measures every child before arranging, but arranges the surface before
        // the scroll bars, so a bar that was just shown has no actual size yet.
        var actual = vertical ? bar.DesiredSize.Width : bar.DesiredSize.Height;
        return actual > 0 ? actual : vertical ? SystemParameters.VerticalScrollBarWidth : SystemParameters.HorizontalScrollBarHeight;
    }

    // ---------------- layout ----------------

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        // Measure the editors with the size PositionEditors gives them, not the surface's: measuring a child again
        // with another size outside this method changes its DesiredSize, which invalidates this measure (#52).
        foreach (var child in _children)
        {
            if (child == _editor && EditorBounds() is { } editor) child.Measure(editor.Size);
            else if (child == _filterEditor && FilterEditorBounds() is { } filter) child.Measure(filter.Size);
            else child.Measure(availableSize);
        }

        var w = double.IsInfinity(availableSize.Width) ? 400 : availableSize.Width;
        var h = double.IsInfinity(availableSize.Height) ? 300 : availableSize.Height;

        // LayoutMode.FitDataTable (upstream: the table element shrinks to its columns): ask only for the column width,
        // so a parent that sizes the grid to its content makes it as narrow as the columns.
        if (_view is not null && _view.Table.Options.Layout == LayoutMode.FitDataTable)
        {
            var desired = _view.GetDesiredWidth(availableSize.Width);
            if (desired > 0) w = Math.Min(desired, availableSize.Width);
        }

        return new Size(w, h);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_view is not null)
        {
            // The template lays the scroll bars out beside the surface. Decide their visibility from the space the
            // surface would have without them, so that showing or hiding one cannot flip the decision back.
            var vw = Thickness(_vScroll, vertical: true);
            var hh = Thickness(_hScroll, vertical: false);
            var totalW = finalSize.Width + vw;
            var totalH = finalSize.Height + hh;
            var barW = _vScroll is null ? 0 : vw > 0 ? vw : SystemParameters.VerticalScrollBarWidth;
            var barH = _hScroll is null ? 0 : hh > 0 ? hh : SystemParameters.HorizontalScrollBarHeight;
            bool needV = false, needH = false;
            for (var pass = 0; pass < 3; pass++)
            {
                _view.SetViewport(Math.Max(0, totalW - (needV ? barW : 0)), Math.Max(0, totalH - (needH ? barH : 0)), totalW);
                var v = _view.MaxScrollY > 0;
                var hz = _view.MaxScrollX > 0;
                if (v == needV && hz == needH) break;
                needV = v;
                needH = hz;
            }

            if (_vScroll is not null) _vScroll.Visibility = needV ? Visibility.Visible : Visibility.Collapsed;
            if (_hScroll is not null) _hScroll.Visibility = needH ? Visibility.Visible : Visibility.Collapsed;
            _view.SetViewport(finalSize.Width, finalSize.Height, totalW);
        }

        UpdateScrollBars();
        PositionEditors();
        return finalSize;
    }

    private void UpdateScrollBars()
    {
        if (_view is null) return;
        _updatingScroll = true;
        try
        {
            if (_vScroll is not null) Configure(_vScroll, _view.MaxScrollY, _view.BodyRect.Height, _view.RowHeight, _view.ScrollY);
            if (_hScroll is not null) Configure(_hScroll, _view.MaxScrollX, Math.Max(1, _view.ViewportWidth - _view.FrozenLeftWidth - _view.FrozenRightWidth), 40, _view.ScrollX);
        }
        finally
        {
            _updatingScroll = false;
        }
    }

    private static void Configure(ScrollBar bar, double max, double page, double small, double value)
    {
        bar.Minimum = 0;
        bar.Maximum = Math.Max(0, max);
        bar.ViewportSize = Math.Max(1, page);
        bar.LargeChange = Math.Max(1, page);
        bar.SmallChange = Math.Max(1, small);
        bar.Value = Math.Max(0, Math.Min(value, bar.Maximum));
    }

    private void OnScrollBar()
    {
        if (_updatingScroll || _view is null) return;
        _view.SetScroll(IsShown(_hScroll) ? _hScroll!.Value : 0, IsShown(_vScroll) ? _vScroll!.Value : 0);
    }

    /// <inheritdoc />
    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        _resources.PixelsPerDip = newDpi.PixelsPerDip;
        InvalidateArrange();
        InvalidateVisual();
    }

    // ---------------- rendering ----------------

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (drawingContext is null) throw new ArgumentNullException(nameof(drawingContext));
        if (_view is null)
        {
            drawingContext.DrawRectangle(SystemColors.ControlBrush, null, new Rect(RenderSize));
            return;
        }

        GridPainter.Paint(new WpfCanvas(drawingContext, _resources, PixelsPerDip), _view);
    }

    // ---------------- focus ----------------

    /// <inheritdoc />
    protected override void OnIsKeyboardFocusWithinChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusWithinChanged(e);
        if (_view is null) return;
        _view.HasFocus = IsKeyboardFocusWithin;
        if (!IsKeyboardFocusWithin) _controller?.FocusLost();
        InvalidateVisual();
    }

    // ---------------- mouse ----------------

    /// <summary>Current modifier keys. Tests replace it so the real keyboard state cannot change their result.</summary>
    internal static Func<ModifierKeys> ModifierSource { get; set; } = () => Keyboard.Modifiers;

    // Tests raise mouse events without moving the real pointer: the position comes from the test, not the mouse device.
    internal static Func<MouseEventArgs, IInputElement, Point> PositionSource { get; set; } = (e, element) => e.GetPosition(element);

    // Likewise the left button state of a move (MouseEventArgs.LeftButton reads the real device).
    internal static Func<MouseEventArgs, bool> LeftPressedSource { get; set; } = e => e.LeftButton == MouseButtonState.Pressed;

    private static KeyModifiers Mods()
    {
        var m = KeyModifiers.None;
        var k = ModifierSource();
        if ((k & ModifierKeys.Shift) != 0) m |= KeyModifiers.Shift;
        if ((k & ModifierKeys.Control) != 0) m |= KeyModifiers.Control;
        if ((k & ModifierKeys.Alt) != 0) m |= KeyModifiers.Alt;
        return m;
    }

    private static PointerButton Button(MouseButton b) => b switch
    {
        MouseButton.Right => PointerButton.Right,
        MouseButton.Middle => PointerButton.Middle,
        _ => PointerButton.Left,
    };

    private bool IsOnChild(MouseEventArgs e) => e.OriginalSource is DependencyObject d && d != this && _children.Any(c => c.IsAncestorOf(d) || c == d);

    /// <inheritdoc />
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (e is null || _controller is null || IsOnChild(e)) return;
        if (_filterEditor is not null) CloseHeaderFilter(apply: true);
        var p = PositionSource(e, this);
        if (e.ChangedButton == MouseButton.Left) CaptureMouse();
        _controller.PointerDown(p.X, p.Y, Button(e.ChangedButton), Mods(), e.ClickCount);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e is null || _controller is null) return;
        if (IsOnChild(e) && !IsMouseCaptured) return;
        var p = PositionSource(e, this);
        var pressed = LeftPressedSource(e);
        _controller.PointerMove(p.X, p.Y, pressed, Mods());
        var tip = !pressed ? _view?.GetTooltip(p.X, p.Y) : null;
        if (!Equals(ToolTip as string, tip)) ToolTip = tip;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (e is null || _controller is null) return;
        if (IsOnChild(e) && !IsMouseCaptured) return;
        var p = PositionSource(e, this);
        if (e.ChangedButton == MouseButton.Left && IsMouseCaptured) ReleaseMouseCapture();
        _controller.PointerUp(p.X, p.Y, Button(e.ChangedButton), Mods());
    }

    /// <inheritdoc />
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        _controller?.PointerLeave();
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e is null || _controller is null || (_editor is ComboBox { IsDropDownOpen: true })) return;
        _controller.Wheel(0, -e.Delta / 120.0, Mods());
        e.Handled = true;
    }

    // ---------------- keyboard ----------------

    /// <summary>The context-menu (Apps) key or Shift+F10.</summary>
    internal static bool IsContextMenuKey(Key key, bool shift) => key == Key.Apps || (key == Key.F10 && shift);

    /// <summary>Maps a WPF key to a grid key.</summary>
    internal static GridKey MapKey(Key key) => key switch
    {
        Key.Up => GridKey.Up,
        Key.Down => GridKey.Down,
        Key.Left => GridKey.Left,
        Key.Right => GridKey.Right,
        Key.PageUp => GridKey.PageUp,
        Key.PageDown => GridKey.PageDown,
        Key.Home => GridKey.Home,
        Key.End => GridKey.End,
        Key.Tab => GridKey.Tab,
        Key.Enter => GridKey.Enter,
        Key.Escape => GridKey.Escape,
        Key.Space => GridKey.Space,
        Key.F2 => GridKey.F2,
        Key.Delete => GridKey.Delete,
        Key.Back => GridKey.Backspace,
        Key.A => GridKey.A,
        Key.C => GridKey.C,
        Key.V => GridKey.V,
        Key.Y => GridKey.Y,
        Key.Z => GridKey.Z,
        _ => GridKey.None,
    };

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e is null || e.Handled || _controller is null || e.OriginalSource != this) return;
        var pressed = e.Key == Key.System ? e.SystemKey : e.Key;
        var key = IsContextMenuKey(pressed, (ModifierSource() & ModifierKeys.Shift) != 0) ? GridKey.ContextMenu : MapKey(pressed);
        if (key == GridKey.None) return;
        if (key == GridKey.Tab && (ModifierSource() & ModifierKeys.Control) != 0) return;
        if (_controller.KeyDown(key, Mods())) e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnTextInput(TextCompositionEventArgs e)
    {
        base.OnTextInput(e);
        if (e is null || e.Handled || _controller is null || e.OriginalSource != this) return;

        // Text typed (or committed by an IME) before focus reached the new editor belongs to it.
        if (_editor is TextBox open && !string.IsNullOrEmpty(e.Text))
        {
            open.SelectedText = e.Text;
            open.CaretIndex = open.SelectionStart + open.SelectionLength;
            open.SelectionLength = 0;
            open.Focus();
            e.Handled = true;
            return;
        }

        if (_controller.TextInput(e.Text)) e.Handled = true;
    }

    // ---------------- cell editors ----------------

    private Control StyleEditor(Control editor)
    {
        var theme = _table!.Theme;
        editor.FontFamily = new FontFamily(theme.CellFont.Family);
        editor.FontSize = theme.CellFont.Size;
        return editor;
    }

    private void OnEditStarted(object? sender, EditorRequest request)
    {
        CloseEditor();
        if (request.HasNoControl) return; // tickCross toggles; star and progress are drawn in the cell by Core
        _editorRequest = request;
        var editor = StyleEditor(CreateEditor(request));
        _editor = editor;
        editor.PreviewKeyDown += OnEditorKeyDown;

        // A press on the editor can be the second click of a double click on the cell (CellDoubleClick): the
        // controller uses the click count, or the time since the click that opened the editor.
        editor.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (_editorRequest == request) _controller?.EditorPointerDown(e.ClickCount, Mods(), NativeMethods.GetDoubleClickTime());
        };
        editor.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (_editorRequest != request || _committing) return;
            if (editor.IsKeyboardFocusWithin || editor is ComboBox { IsDropDownOpen: true } || DateEditors.IsDropDownOpen(editor)) return;

            // Focus left the window (another application was activated): keep editing, as WinForms' Leave does.
            // WPF gives the editor its focus back when the window is activated again.
            if (Keyboard.FocusedElement is null) return;
            CommitEditor(EditorExit.Commit);
        }));
        AddChild(editor);
        PositionEditors();
        editor.Focus();
        if (editor is UserControl { Content: Slider slider }) slider.Focus();
        if (request.DateMode is not null && DateEditors.TextBoxOf(editor) is { } dateBox)
        {
            dateBox.Focus();

            // Typing a character starts the edit with that text in the box, as in the text editors.
            if (request.TypedText is not null)
            {
                dateBox.Text = request.TypedText;
                dateBox.CaretIndex = dateBox.Text.Length;
            }
            else
            {
                dateBox.SelectAll();
            }
        }
        else if (editor is TextBox box)
        {
            if (request.TypedText is not null) box.CaretIndex = box.Text.Length;
            else box.SelectAll();
        }
        else if (editor is ComboBox { IsEditable: false } combo && request.TypedText is null && IsLoaded)
        {
            combo.IsDropDownOpen = true;
        }
    }

    private static Control CreateEditor(EditorRequest request)
    {
        switch (request.Kind)
        {
            case EditorKind.Date:
            case EditorKind.Time:
            case EditorKind.DateTime:
                return DateEditors.Create(request);

            case EditorKind.Range:
                // Upstream input type="range": min/max/step params (browser defaults 0, 100, 1). Wrapped to paint a
                // background over the cell's own drawing (a Slider paints only its track and thumb).
                return new UserControl
                {
                    Background = SystemColors.WindowBrush,
                    Focusable = false,
                    IsTabStop = false,
                    Content = new Slider
                    {
                    Minimum = request.RangeMin,
                    Maximum = request.RangeMax,
                    SmallChange = request.RangeStep,
                    LargeChange = request.RangeStep,
                    TickFrequency = request.RangeStep,
                    IsSnapToTickEnabled = true,
                    Value = request.RangeValue,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(2, 0, 2, 0),
                    },
                };

            case EditorKind.List:
                var combo = new ComboBox { DisplayMemberPath = "Value", IsEditable = request.AllowsFreeText, IsTextSearchEnabled = true };
                var values = request.ListValues();
                foreach (var kv in values) combo.Items.Add(kv);
                for (var i = 0; i < values.Count; i++)
                {
                    if (JsValue.LooseEquals(values[i].Key, request.InitialValue)) combo.SelectedIndex = i;
                }

                if (request.AllowsFreeText) combo.Text = request.InitialText;
                return combo;

            default:
                var multiline = request.Kind == EditorKind.MultilineText;
                return new TextBox
                {
                    Text = request.InitialText,
                    AcceptsReturn = multiline,
                    TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(1, 0, 1, 0),
                    VerticalContentAlignment = VerticalAlignment.Center,
                    TextAlignment = request.Cell.Column.HozAlign switch
                    {
                        HorizontalAlign.Right => TextAlignment.Right,
                        HorizontalAlign.Center => TextAlignment.Center,
                        _ => TextAlignment.Left,
                    },
                };
        }
    }

    private object? EditorValue()
    {
        if (_editor is not null && _editorRequest?.DateMode is not null) return DateEditors.GetValue(_editor, _editorRequest);
        if (_editor is UserControl { Content: Slider slider } && _editorRequest is { } rangeRequest) return rangeRequest.RangeValueOf(rangeRequest.RangeStepOf(slider.Value));
        switch (_editor)
        {
            case ComboBox combo:
                if (combo.SelectedItem is KeyValuePair<object?, string> kv && (!combo.IsEditable || combo.Text == kv.Value)) return kv.Key;
                return combo.IsEditable ? combo.Text : _editorRequest?.InitialValue;
            case TextBox box:
                return box.Text;
            default:
                return _editorRequest?.InitialValue;
        }
    }

    private void OnEditorKeyDown(object sender, KeyEventArgs e)
    {
        if (_editorRequest is null) return;
        var multiline = _editorRequest.Kind == EditorKind.MultilineText;
        var isList = _editorRequest.Kind == EditorKind.List;
        var dropDownOpen = _editor is ComboBox { IsDropDownOpen: true };

        // The calendar of a date picker uses the keys itself (Enter picks the day, Escape closes it).
        if (DateEditors.IsDropDownOpen(_editor)) return;
        if (_editorRequest.ArrowsChangeValue && (e.Key is Key.Up or Key.Down) && _editor is { } stepped)
        {
            if (DateEditors.StepValue(stepped, e, e.Key == Key.Up ? 1 : -1)) e.Handled = true;
            return;
        }

        var ctrl = (ModifierSource() & ModifierKeys.Control) != 0;
        var shift = (ModifierSource() & ModifierKeys.Shift) != 0;

        // Tab moves between the date and the time of the datetime editor before it leaves the cell.
        if (e.Key == Key.Tab && _editor is DateTimeEditor both)
        {
            var inTime = both.Time.IsKeyboardFocusWithin;
            if (!shift && !inTime)
            {
                e.Handled = true;
                both.Time.Focus();
                both.Time.SelectAll();
                return;
            }

            if (shift && inTime)
            {
                e.Handled = true;
                if (DateEditors.TextBoxOf(both.Date) is { } dateBox)
                {
                    dateBox.Focus();
                    dateBox.SelectAll();
                }

                return;
            }
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _controller?.CancelEditor();
            return;
        }

        EditorExit? exit = e.Key switch
        {
            Key.Enter when ctrl => EditorExit.Commit,
            Key.Enter when !multiline => shift ? EditorExit.ShiftEnter : EditorExit.Enter,
            Key.Tab => shift ? EditorExit.Previous : EditorExit.Next,
            Key.Up when !multiline && !isList && !dropDownOpen => EditorExit.Up,
            Key.Down when !multiline && !isList && !dropDownOpen => EditorExit.Down,
            _ => null,
        };
        if (exit is { } x)
        {
            e.Handled = true;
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
            if (!ok && _editor is { } editor)
            {
                // Blocking validation keeps the editor open and focused.
                Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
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
        var hadFocus = editor.IsKeyboardFocusWithin;
        _editor = null;
        _editorRequest = null;
        RemoveChild(editor);
        if (hadFocus) Focus();
        InvalidateVisual();
    }

    private void PositionEditors()
    {
        if (_view is null) return;
        if (_editor is not null && _editorRequest is not null && EditorBounds() is { } bounds)
        {
            var visible = _view.GetCellRect(_editorRequest.Cell).Intersect(_view.GetColumnClip(_editorRequest.Cell.Column, _view.BodyRect));
            _editor.Visibility = visible.IsEmpty ? Visibility.Hidden : Visibility.Visible;
            _editor.Measure(bounds.Size);
            _editor.Arrange(bounds);
        }

        if (_filterEditor is not null && FilterEditorBounds() is { } filter)
        {
            _filterEditor.Measure(filter.Size);
            _filterEditor.Arrange(filter);
        }
    }

    /// <summary>Where the in-cell editor goes: inside the cell borders. Measure and arrange use the same size.</summary>
    private Rect? EditorBounds()
    {
        if (_view is null || _editorRequest is null) return null;
        var inner = _view.GetCellRect(_editorRequest.Cell).Deflate(1, 1);
        return new Rect(inner.X, inner.Y, Math.Max(0, inner.Width - 1), Math.Max(0, inner.Height));
    }

    private Rect? FilterEditorBounds()
    {
        if (_view is null || _filterColumn is null) return null;
        var r = _view.GetHeaderFilterRect(_filterColumn);
        return new Rect(r.X, r.Y, Math.Max(0, r.Width), Math.Max(0, r.Height));
    }

    /// <inheritdoc />
    protected override void OnChildDesiredSizeChanged(UIElement child)
    {
        // The surface's own size never depends on its editors (they are placed on cells), so a change of their
        // DesiredSize (a combo box opening its list, text typed into a box) must not measure the surface again.
        // Doing so re-measured the editor with a different size and looped layout forever (#52).
        if (child == _editor || child == _filterEditor) return;
        base.OnChildDesiredSizeChanged(child);
    }

    // ---------------- header filters ----------------

    void IGridHost.ShowHeaderFilterEditor(Column column, GridRect bounds)
    {
        CloseHeaderFilter(apply: true);
        _filterColumn = column;
        Control editor;
        var kind = FilterModule.HeaderFilterKind(column);
        if (kind is EditorKind.List or EditorKind.Toggle)
        {
            var combo = new ComboBox { DisplayMemberPath = "Value" };
            var values = FilterModule.HeaderFilterListValues(column);
            foreach (var kv in values) combo.Items.Add(kv);
            for (var i = 0; i < values.Count; i++)
            {
                if (JsValue.LooseEquals(values[i].Key, column.HeaderFilterValue) && (values[i].Key is not null || column.HeaderFilterValue is null)) combo.SelectedIndex = i;
            }

            combo.SelectionChanged += (_, _) => ApplyHeaderFilter();
            combo.DropDownClosed += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (_filterEditor == combo) CloseHeaderFilter(apply: true);
            }));

            // Esc (also from the open list, whose key events route to the combo box): restore the filter value from
            // before the box opened, even if a selection was already applied, like the text box.
            combo.PreviewKeyDown += (_, e) =>
            {
                if (e.Key != Key.Escape) return;
                e.Handled = true;
                CancelHeaderFilter();
                Focus();
            };
            editor = combo;
        }
        else
        {
            var box = new TextBox
            {
                Text = column.HeaderFilterValue is null ? string.Empty : JsValue.ToDisplayString(column.HeaderFilterValue),
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(2, 0, 2, 0),
            };
            box.TextChanged += (_, _) =>
            {
                _filterTimer.Stop();
                _filterTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, _table?.Options.HeaderFilterLiveFilterDelay ?? 300));
                _filterTimer.Start();
            };
            box.PreviewKeyDown += (_, e) =>
            {
                if (e.Key is Key.Enter or Key.Escape)
                {
                    e.Handled = true;
                    if (e.Key == Key.Escape) CancelHeaderFilter();
                    else CloseHeaderFilter(apply: true);
                    Focus();
                }
            };
            editor = box;
        }

        StyleEditor(editor);
        editor.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (Keyboard.FocusedElement is null) return; // another application was activated
            if (_filterEditor == editor && !editor.IsKeyboardFocusWithin && editor is not ComboBox { IsDropDownOpen: true }) CloseHeaderFilter(apply: true);
        }));
        _filterEditor = editor;
        AddChild(editor);
        PositionEditors();
        editor.Focus();
        if (editor is TextBox tb) tb.SelectAll();
        if (editor is ComboBox c && IsLoaded) c.IsDropDownOpen = true;
    }

    private void ApplyHeaderFilter()
    {
        _filterTimer.Stop();
        if (_controller is null || _filterColumn is null || _filterEditor is null) return;
        object? value = _filterEditor switch
        {
            ComboBox { SelectedItem: KeyValuePair<object?, string> kv } => kv.Key,
            ComboBox => null,
            TextBox box => box.Text,
            _ => null,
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
        if (editor is ComboBox { IsDropDownOpen: true } combo) combo.IsDropDownOpen = false;
        RemoveChild(editor);
        InvalidateVisual();
    }

    // ---------------- IGridHost ----------------

    void IGridHost.SetCursor(GridCursor cursor)
    {
        WpfCursor? c = cursor switch
        {
            GridCursor.Hand => Cursors.Hand,
            GridCursor.ResizeHorizontal => Cursors.SizeWE,
            GridCursor.Move => Cursors.SizeAll,
            GridCursor.Crosshair => Cursors.Cross,
            GridCursor.ResizeVertical => Cursors.SizeNS,
            _ => null,
        };
        if (Cursor != c) Cursor = c;
    }

    string? IGridHost.GetClipboardText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText() : null;
        }
        catch (COMException)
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
        catch (COMException)
        {
            // Clipboard busy: ignore.
        }
    }

    bool IGridHost.CommitActiveEditor() => _editorRequest is null || CommitEditor(EditorExit.Commit);

    void IGridHost.FocusGrid()
    {
        if (!IsKeyboardFocused && (_editor is null || !_editor.IsKeyboardFocusWithin)) Focus();
    }

    // ---------------- menus and popups ----------------

    void IGridHost.ShowMenu(GridMenu menu, double x, double y)
    {
        var contextMenu = CreateContextMenu(menu);
        contextMenu.PlacementTarget = this;
        contextMenu.Placement = PlacementMode.Relative;
        contextMenu.HorizontalOffset = x;
        contextMenu.VerticalOffset = y;
        contextMenu.Closed += (_, _) => menu.NotifyClosed();
        contextMenu.IsOpen = true;
    }

    /// <summary>Builds the native menu for a Core menu (not opened).</summary>
    internal static ContextMenu CreateContextMenu(GridMenu menu)
    {
        var contextMenu = new ContextMenu();
        AddMenuItems(contextMenu.Items, menu.Entries);
        return contextMenu;
    }

    private static void AddMenuItems(ItemCollection items, IReadOnlyList<GridMenuEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.IsSeparator)
            {
                items.Add(new Separator());
                continue;
            }

            // '_' marks an access key in WPF; doubling it shows the label as typed.
            var item = new MenuItem { Header = entry.Text.Replace("_", "__"), IsEnabled = entry.Enabled };
            if (entry.Children.Count > 0) AddMenuItems(item.Items, entry.Children);
            else item.Click += (_, _) => entry.Invoke();
            items.Add(item);
        }
    }

    void IGridHost.ShowPopup(GridPopup popup, double x, double y)
    {
        var wpfPopup = CreatePopup(popup);
        wpfPopup.PlacementTarget = this;
        wpfPopup.Placement = PlacementMode.Relative;
        wpfPopup.HorizontalOffset = x;
        wpfPopup.VerticalOffset = y;
        wpfPopup.Closed += (_, _) =>
        {
            // Gives a UIElement supplied by the application back, so it can be shown again.
            if (wpfPopup.Child is Border border) border.Child = null;
            popup.NotifyClosed();
        };
        wpfPopup.IsOpen = true;
    }

    /// <summary>
    /// Builds the native popup for Core popup content (not opened): a <see cref="UIElement"/> is shown as it is,
    /// anything else as plain text. Closes when the user clicks elsewhere.
    /// </summary>
    internal static Popup CreatePopup(GridPopup popup)
    {
        var content = popup.Content as UIElement ?? new TextBlock
        {
            Text = popup.Content as string ?? popup.Content.ToString(),
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 400,
        };
        var border = new Border
        {
            Child = content,
            Background = SystemColors.WindowBrush,
            BorderBrush = SystemColors.ControlDarkBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
        };
        return new Popup { Child = border, StaysOpen = false, AllowsTransparency = false };
    }
}
