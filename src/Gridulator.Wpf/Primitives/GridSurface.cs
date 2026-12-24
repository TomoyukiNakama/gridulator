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
        foreach (var child in _children) child.Measure(availableSize);
        var w = double.IsInfinity(availableSize.Width) ? 400 : availableSize.Width;
        var h = double.IsInfinity(availableSize.Height) ? 300 : availableSize.Height;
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
                _view.SetViewport(Math.Max(0, totalW - (needV ? barW : 0)), Math.Max(0, totalH - (needH ? barH : 0)));
                var v = _view.MaxScrollY > 0;
                var hz = _view.MaxScrollX > 0;
                if (v == needV && hz == needH) break;
                needV = v;
                needH = hz;
            }

            if (_vScroll is not null) _vScroll.Visibility = needV ? Visibility.Visible : Visibility.Collapsed;
            if (_hScroll is not null) _hScroll.Visibility = needH ? Visibility.Visible : Visibility.Collapsed;
            _view.SetViewport(finalSize.Width, finalSize.Height);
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
        InvalidateVisual();
    }

    // ---------------- mouse ----------------

    /// <summary>Current modifier keys. Tests replace it so the real keyboard state cannot change their result.</summary>
    internal static Func<ModifierKeys> ModifierSource { get; set; } = () => Keyboard.Modifiers;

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
        var p = e.GetPosition(this);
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
        var p = e.GetPosition(this);
        _controller.PointerMove(p.X, p.Y, e.LeftButton == MouseButtonState.Pressed, Mods());
        var tip = e.LeftButton == MouseButtonState.Released ? _view?.GetTooltip(p.X, p.Y) : null;
        if (!Equals(ToolTip as string, tip)) ToolTip = tip;
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        base.OnMouseUp(e);
        if (e is null || _controller is null) return;
        if (IsOnChild(e) && !IsMouseCaptured) return;
        var p = e.GetPosition(this);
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
        var key = MapKey(e.Key == Key.System ? e.SystemKey : e.Key);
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
        if (request.Kind == EditorKind.Toggle) return;
        _editorRequest = request;
        var editor = StyleEditor(CreateEditor(request));
        _editor = editor;
        editor.PreviewKeyDown += OnEditorKeyDown;
        editor.LostKeyboardFocus += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (_editorRequest != request || _committing) return;
            if (editor.IsKeyboardFocusWithin || editor is ComboBox { IsDropDownOpen: true }) return;

            // Focus left the window (another application was activated): keep editing, as WinForms' Leave does.
            // WPF gives the editor its focus back when the window is activated again.
            if (Keyboard.FocusedElement is null) return;
            CommitEditor(EditorExit.Commit);
        }));
        AddChild(editor);
        PositionEditors();
        editor.Focus();
        if (editor is TextBox box)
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
        var ctrl = (ModifierSource() & ModifierKeys.Control) != 0;
        var shift = (ModifierSource() & ModifierKeys.Shift) != 0;

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            _controller?.CancelEditor();
            return;
        }

        EditorExit? exit = e.Key switch
        {
            Key.Enter when !multiline || ctrl => EditorExit.Commit,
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
        if (_editor is not null && _editorRequest is not null)
        {
            var r = _view.GetCellRect(_editorRequest.Cell);
            var visible = r.Intersect(_view.GetColumnClip(_editorRequest.Cell.Column, _view.BodyRect));
            _editor.Visibility = visible.IsEmpty ? Visibility.Hidden : Visibility.Visible;
            var inner = r.Deflate(1, 1);
            _editor.Measure(new Size(inner.Width, inner.Height));
            _editor.Arrange(new Rect(inner.X, inner.Y, Math.Max(0, inner.Width - 1), Math.Max(0, inner.Height)));
        }

        if (_filterEditor is not null && _filterColumn is not null)
        {
            var r = _view.GetHeaderFilterRect(_filterColumn);
            _filterEditor.Measure(new Size(r.Width, r.Height));
            _filterEditor.Arrange(new Rect(r.X, r.Y, r.Width, r.Height));
        }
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
            combo.DropDownClosed += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => CloseHeaderFilter(apply: true)));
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
                    CloseHeaderFilter(apply: true);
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
        if (value is string s && s.Length == 0) value = null;
        if (!JsValue.LooseEquals(value, _filterColumn.HeaderFilterValue) || (value is null) != (_filterColumn.HeaderFilterValue is null))
            _controller.SetHeaderFilterValue(_filterColumn, value);
    }

    private void CloseHeaderFilter(bool apply)
    {
        if (_filterEditor is null) return;
        if (apply) ApplyHeaderFilter();
        _filterTimer.Stop();
        var editor = _filterEditor;
        _filterEditor = null;
        _filterColumn = null;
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
}
