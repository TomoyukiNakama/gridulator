using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gridulator.Data;
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;
using AvKeyModifiers = Avalonia.Input.KeyModifiers;
using GridKeyModifiers = Gridulator.Input.KeyModifiers;

namespace Gridulator.Avalonia.Primitives;

/// <summary>
/// The drawing surface of <see cref="GridControl"/>: owner-drawn via <see cref="Render"/>, converts input for the
/// Core controller and hosts the in-cell and header-filter editors. Place it in a <see cref="GridControl"/> template
/// as <c>PART_Surface</c>; it has no public API of its own.
/// </summary>
public sealed class GridSurface : Control, IGridHost
{
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private static readonly Cursor ResizeCursor = new(StandardCursorType.SizeWestEast);
    private static readonly Cursor MoveCursor = new(StandardCursorType.SizeAll);
    private static readonly Cursor CrossCursor = new(StandardCursorType.Cross);
    internal static readonly Cursor ResizeVerticalCursor = new(StandardCursorType.SizeNorthSouth);

    private readonly AvaloniaResources _resources = new();
    private readonly DispatcherTimer _filterTimer = new();
    private ScrollBar? _vScroll;
    private ScrollBar? _hScroll;
    private double _vThickness = 12;
    private double _hThickness = 12;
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
        FocusableProperty.OverrideDefaultValue<GridSurface>(true);
        ClipToBoundsProperty.OverrideDefaultValue<GridSurface>(true);
    }

    /// <summary>Creates the surface (used by the <see cref="GridControl"/> template).</summary>
    public GridSurface()
    {
        _filterTimer.Tick += (_, _) => ApplyHeaderFilter();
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

    private void OnScrollBarValueChanged(object? sender, RangeBaseValueChangedEventArgs e) => OnScrollBar();

    private double RenderScaling => TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;

    // ---------------- children ----------------

    private void AddChild(Control child)
    {
        LogicalChildren.Add(child);
        VisualChildren.Add(child);
        InvalidateMeasure();
    }

    private void RemoveChild(Control child)
    {
        VisualChildren.Remove(child);
        LogicalChildren.Remove(child);
    }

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

    private void OnLinkClicked(object? sender, string url) => LinkClicked?.Invoke(this, url);

    private void OnRenderRequested(object? sender, EventArgs e)
    {
        InvalidateVisual();
        if (_editor is not null || _filterEditor is not null) InvalidateArrange();
    }

    // LayoutMode.FitDataTable: the surface asks for the column width, so remeasure when it changes.
    private void OnDesiredWidthChanged(object? sender, EventArgs e) => InvalidateMeasure();

    private void OnViewScrollChanged(object? sender, EventArgs e)
    {
        if (_view is not null && (IsShown(_vScroll) != _view.MaxScrollY > 0 || IsShown(_hScroll) != _view.MaxScrollX > 0))
            InvalidateArrange();
        UpdateScrollBars();
        if (_editor is not null || _filterEditor is not null) InvalidateArrange();
    }

    // ---------------- layout ----------------

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in VisualChildren.OfType<Layoutable>()) child.Measure(availableSize);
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

    private static bool IsShown(ScrollBar? bar) => bar is not null && bar.IsVisible;

    /// <summary>Current thickness of a shown scroll bar (0 when hidden); remembers the last real value for decisions.</summary>
    private double Thickness(ScrollBar? bar, bool vertical)
    {
        if (bar is null) return 0;
        // DesiredSize, not Bounds: the parent measures every child before arranging, but arranges the surface before the
        // scroll bars, so a bar that was just shown has no Bounds yet.
        var actual = vertical ? bar.DesiredSize.Width : bar.DesiredSize.Height;
        if (bar.IsVisible && actual > 0)
        {
            if (vertical) _vThickness = actual;
            else _hThickness = actual;
        }

        return bar.IsVisible ? (vertical ? _vThickness : _hThickness) : 0;
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_view is not null)
        {
            // The template lays the scroll bars out beside the surface. Decide their visibility from the space the
            // surface would have without them, so that showing or hiding one cannot flip the decision back.
            var totalW = finalSize.Width + Thickness(_vScroll, vertical: true);
            var totalH = finalSize.Height + Thickness(_hScroll, vertical: false);
            var barW = _vScroll is null ? 0 : _vThickness;
            var barH = _hScroll is null ? 0 : _hThickness;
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

            // ScrollBar derives IsVisible from its Visibility whenever its range changes, so set Visibility, not IsVisible.
            if (_vScroll is not null) _vScroll.Visibility = needV ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled;
            if (_hScroll is not null) _hScroll.Visibility = needH ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled;
            _view.SetViewport(finalSize.Width, finalSize.Height, totalW);
        }

        UpdateScrollBars();
        ArrangeEditors();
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

    // ---------------- rendering ----------------

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (context is null) throw new ArgumentNullException(nameof(context));
        if (_view is null) return;
        GridPainter.Paint(new AvaloniaCanvas(context, _resources, RenderScaling), _view);
    }

    // ---------------- focus ----------------

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change?.Property == IsKeyboardFocusWithinProperty && _view is not null)
        {
            _view.HasFocus = IsKeyboardFocusWithin;
            if (!IsKeyboardFocusWithin) _controller?.FocusLost();
            InvalidateVisual();
        }
    }

    // ---------------- pointer ----------------

    private static GridKeyModifiers Mods(AvKeyModifiers k)
    {
        var m = GridKeyModifiers.None;
        if ((k & AvKeyModifiers.Shift) != 0) m |= GridKeyModifiers.Shift;
        if ((k & (AvKeyModifiers.Control | AvKeyModifiers.Meta)) != 0) m |= GridKeyModifiers.Control;
        if ((k & AvKeyModifiers.Alt) != 0) m |= GridKeyModifiers.Alt;
        return m;
    }

    private bool IsOnChild(RoutedEventArgs e) => e.Source is Visual v && v != this && VisualChildren.Any(c => c == v || c.IsVisualAncestorOf(v));

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e is null || _controller is null || IsOnChild(e)) return;
        if (_filterEditor is not null) CloseHeaderFilter(apply: true);
        var point = e.GetCurrentPoint(this);
        var button = point.Properties.PointerUpdateKind switch
        {
            PointerUpdateKind.RightButtonPressed => PointerButton.Right,
            PointerUpdateKind.MiddleButtonPressed => PointerButton.Middle,
            _ => PointerButton.Left,
        };
        if (button == PointerButton.Left) e.Pointer.Capture(this);
        _controller.PointerDown(point.Position.X, point.Position.Y, button, Mods(e.KeyModifiers), e.ClickCount);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (e is null || _controller is null) return;
        var captured = e.Pointer.Captured == this;
        if (IsOnChild(e) && !captured) return;
        var point = e.GetCurrentPoint(this);
        _controller.PointerMove(point.Position.X, point.Position.Y, point.Properties.IsLeftButtonPressed, Mods(e.KeyModifiers));
        var tip = point.Properties.IsLeftButtonPressed ? null : _view?.GetTooltip(point.Position.X, point.Position.Y);
        if (!Equals(ToolTip.GetTip(this) as string, tip)) ToolTip.SetTip(this, tip);
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e is null || _controller is null) return;
        var captured = e.Pointer.Captured == this;
        if (IsOnChild(e) && !captured) return;
        var point = e.GetCurrentPoint(this);
        var button = e.InitialPressMouseButton switch
        {
            MouseButton.Right => PointerButton.Right,
            MouseButton.Middle => PointerButton.Middle,
            _ => PointerButton.Left,
        };
        if (captured) e.Pointer.Capture(null);
        _controller.PointerUp(point.Position.X, point.Position.Y, button, Mods(e.KeyModifiers));
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _controller?.PointerLeave();
    }

    /// <inheritdoc />
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e is null || _controller is null || e.Handled) return;
        _controller.Wheel(-e.Delta.X, -e.Delta.Y, Mods(e.KeyModifiers));
        e.Handled = true;
    }

    // ---------------- keyboard ----------------

    /// <summary>The context-menu (Apps) key or Shift+F10.</summary>
    internal static bool IsContextMenuKey(Key key, bool shift) => key == Key.Apps || (key == Key.F10 && shift);

    /// <summary>Maps an Avalonia key to a grid key.</summary>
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
        if (e is null || e.Handled || _controller is null || e.Source != this) return;
        var key = IsContextMenuKey(e.Key, (e.KeyModifiers & AvKeyModifiers.Shift) != 0) ? GridKey.ContextMenu : MapKey(e.Key);
        if (key == GridKey.None) return;
        var mods = Mods(e.KeyModifiers);
        if (key == GridKey.Tab && (mods & GridKeyModifiers.Control) != 0) return;
        if (key == GridKey.V && (mods & GridKeyModifiers.Control) != 0 && _table?.Options.Clipboard == true)
        {
            // Avalonia's clipboard is asynchronous: read it here, then paste.
            e.Handled = true;
            _ = PasteAsync();
            return;
        }

        if (_controller.KeyDown(key, mods)) e.Handled = true;
    }

    private async Task PasteAsync()
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null || _controller is null) return;
        var text = await clipboard.TryGetTextAsync().ConfigureAwait(true);
        _controller.PasteText(text);
    }

    /// <inheritdoc />
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (e is null || e.Handled || _controller is null || e.Source != this || string.IsNullOrEmpty(e.Text)) return;

        // Text typed (or committed by an IME) before focus reached the new editor belongs to it.
        if (_editor is AutoCompleteBox auto)
        {
            auto.Text += e.Text;
            auto.Focus();
            e.Handled = true;
            return;
        }

        if (_editor is TextBox open)
        {
            open.SelectedText = e.Text!;
            open.Focus();
            e.Handled = true;
            return;
        }

        if (_controller.TextInput(e.Text!)) e.Handled = true;
    }

    // ---------------- cell editors ----------------

    private T StyleEditor<T>(T editor)
        where T : TemplatedControl
    {
        var theme = _table!.Theme;
        editor.FontFamily = new FontFamily(theme.CellFont.Family);
        editor.FontSize = theme.CellFont.Size;
        editor.MinHeight = 0;
        editor.Padding = new Thickness(3, 0, 3, 0);
        if (editor is ContentControl content) content.VerticalContentAlignment = VerticalAlignment.Center;
        if (editor is TextBox box) box.VerticalContentAlignment = VerticalAlignment.Center;
        if (editor is SelectingItemsControl) editor.VerticalAlignment = VerticalAlignment.Stretch;
        return editor;
    }

    /// <summary>True when nothing in this window has focus (the window was deactivated), as opposed to focus moving on.</summary>
    private bool FocusLeftWindow() => TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is null;

    private void OnEditStarted(object? sender, EditorRequest request)
    {
        CloseEditor();
        if (request.HasNoControl) return; // tickCross toggles; star and progress are drawn in the cell by Core
        _editorRequest = request;
        var editor = CreateEditor(request);
        _editor = editor;
        editor.AddHandler(KeyDownEvent, OnEditorKeyDown, RoutingStrategies.Tunnel);

        // A press on the editor can be the second click of a double click on the cell (CellDoubleClick): the
        // controller uses the click count, or the time since the click that opened the editor.
        editor.AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (_editorRequest != request || !e.GetCurrentPoint(editor).Properties.IsLeftButtonPressed) return;
            _controller?.EditorPointerDown(e.ClickCount, Mods(e.KeyModifiers), DoubleClickTime(e.Pointer.Type));
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        editor.LostFocus += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (_editorRequest != request || _committing) return;
            if (editor.IsKeyboardFocusWithin || editor is ComboBox { IsDropDownOpen: true } or AutoCompleteBox { IsDropDownOpen: true } || DateEditors.IsDropDownOpen(editor)) return;
            if (FocusLeftWindow()) return; // another application was activated: keep editing
            CommitEditor(EditorExit.Commit);
        });
        AddChild(editor);
        InvalidateArrange();
        editor.Focus();
        if (editor is Border { Child: Slider slider }) slider.Focus();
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
            if (request.TypedText is not null) box.CaretIndex = box.Text?.Length ?? 0;
            else box.SelectAll();
        }
        else if (editor is AutoCompleteBox auto)
        {
            // The inner text box comes with the template: select the text (or put the caret after typed text) once it is there.
            Dispatcher.UIThread.Post(() =>
            {
                if (_editor != auto || auto.GetVisualDescendants().OfType<TextBox>().FirstOrDefault() is not { } inner) return;
                inner.Focus();
                if (request.TypedText is not null) inner.CaretIndex = inner.Text?.Length ?? 0;
                else inner.SelectAll();
            });
        }
        else if (editor is ComboBox combo && request.TypedText is null && TopLevel.GetTopLevel(this) is not null)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_editor == combo) combo.IsDropDownOpen = true;
            });
        }
    }

    private int DoubleClickTime(PointerType type) =>
        Application.Current?.PlatformSettings is { } settings ? (int)settings.GetDoubleTapTime(type).TotalMilliseconds : 500;

    private Control CreateEditor(EditorRequest request)
    {
        if (request.DateMode is not null) return DateEditors.Create(request, StyleEditor, StyleEditor);
        if (request.Kind == EditorKind.Range)
        {
            // Upstream input type="range": min/max/step params (browser defaults 0, 100, 1). The border paints a
            // background over the cell's own drawing and clips the slider, whose theme is taller than a row: the
            // negative margin gives it room to centre its thumb on the row.
            return new Border
            {
                Background = Brushes.White,
                ClipToBounds = true,
                Child = new Slider
                {
                Minimum = request.RangeMin,
                Maximum = request.RangeMax,
                SmallChange = request.RangeStep,
                LargeChange = request.RangeStep,
                TickFrequency = request.RangeStep,
                IsSnapToTickEnabled = true,
                Value = request.RangeValue,
                MinHeight = 0,
                Margin = new Thickness(6, -20, 6, -20),
                VerticalAlignment = VerticalAlignment.Center,
                },
            };
        }

        if (request.Kind == EditorKind.List && !request.AllowsFreeText)
        {
            var combo = StyleEditor(new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch });
            var values = request.ListValues();
            foreach (var kv in values) combo.Items.Add(new ComboBoxItem { Content = kv.Value, Tag = kv.Key });
            for (var i = 0; i < values.Count; i++)
            {
                if (JsValue.LooseEquals(values[i].Key, request.InitialValue)) combo.SelectedIndex = i;
            }

            return combo;
        }

        if (request.Kind == EditorKind.List)
        {
            // autocomplete / freetext: a box that lists the values containing the typed text (upstream
            // _defaultFilterFunc: label contains the term, case ignored) and also accepts other text.
            var labels = request.ListValues().Select(kv => kv.Value).ToList();
            return StyleEditor(new AutoCompleteBox
            {
                ItemsSource = labels,
                Text = request.InitialText,
                FilterMode = AutoCompleteFilterMode.Contains,
                MinimumPrefixLength = 0,
                MinimumPopulateDelay = TimeSpan.Zero,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                BorderThickness = new Thickness(0),
            });
        }

        var multiline = request.Kind == EditorKind.MultilineText;
        return StyleEditor(new TextBox
        {
            Text = request.InitialText,
            AcceptsReturn = multiline,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            TextAlignment = request.Cell.Column.HozAlign switch
            {
                HorizontalAlign.Right => TextAlignment.Right,
                HorizontalAlign.Center => TextAlignment.Center,
                _ => TextAlignment.Left,
            },
        });
    }

    private object? EditorValue() => _editor switch
    {
        { } dateEditor when _editorRequest?.DateMode is not null => DateEditors.GetValue(dateEditor, _editorRequest),
        Border { Child: Slider slider } when _editorRequest is { } rangeRequest => rangeRequest.RangeValueOf(rangeRequest.RangeStepOf(slider.Value)),
        ComboBox { SelectedItem: ComboBoxItem item } => item.Tag,
        ComboBox => _editorRequest?.InitialValue,
        AutoCompleteBox auto when _editorRequest is { } listRequest => ListValueOf(listRequest, auto.Text ?? string.Empty),
        TextBox box => box.Text ?? string.Empty,
        _ => _editorRequest?.InitialValue,
    };

    // A label of the list gives its value; other text is kept as typed (as the editable combo boxes of WinForms and WPF).
    private static object? ListValueOf(EditorRequest request, string text)
    {
        foreach (var kv in request.ListValues())
        {
            if (kv.Value == text) return kv.Key;
        }

        return text;
    }

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        if (_editorRequest is null) return;
        var multiline = _editorRequest.Kind == EditorKind.MultilineText;
        var isList = _editorRequest.Kind == EditorKind.List;
        var dropDownOpen = _editor is ComboBox { IsDropDownOpen: true } or AutoCompleteBox { IsDropDownOpen: true };
        var ctrl = (e.KeyModifiers & AvKeyModifiers.Control) != 0;
        var shift = (e.KeyModifiers & AvKeyModifiers.Shift) != 0;

        // The calendar of a date picker uses the keys itself (Enter picks the day, Escape closes it).
        if (DateEditors.IsDropDownOpen(_editor)) return;
        if (_editorRequest.ArrowsChangeValue && (e.Key is Key.Up or Key.Down) && e.KeyModifiers == AvKeyModifiers.None && _editor is { } stepped)
        {
            if (DateEditors.StepValue(stepped, e, e.Key == Key.Up ? 1 : -1)) e.Handled = true;
            return;
        }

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
            Key.Enter when ctrl && !dropDownOpen => EditorExit.Commit,
            Key.Enter when !multiline && !dropDownOpen => shift ? EditorExit.ShiftEnter : EditorExit.Enter,
            Key.Tab => shift ? EditorExit.Previous : EditorExit.Next,
            Key.Up when !multiline && !isList => EditorExit.Up,
            Key.Down when !multiline && !isList => EditorExit.Down,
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
                Dispatcher.UIThread.Post(() =>
                {
                    if (_editor == editor) editor.Focus();
                });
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

    private void ArrangeEditors()
    {
        if (_view is null) return;
        if (_editor is not null && _editorRequest is not null)
        {
            var r = _view.GetCellRect(_editorRequest.Cell);
            var visible = r.Intersect(_view.GetColumnClip(_editorRequest.Cell.Column, _view.BodyRect));
            _editor.IsVisible = !visible.IsEmpty;
            var inner = r.Deflate(1, 1);
            _editor.Arrange(new Rect(inner.X, inner.Y, Math.Max(0, inner.Width - 1), Math.Max(0, inner.Height)));
        }

        if (_filterEditor is not null && _filterColumn is not null)
        {
            var r = _view.GetHeaderFilterRect(_filterColumn);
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
            var combo = StyleEditor(new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch });
            var values = FilterModule.HeaderFilterListValues(column);
            foreach (var kv in values) combo.Items.Add(new ComboBoxItem { Content = kv.Value, Tag = kv.Key });
            for (var i = 0; i < values.Count; i++)
            {
                if (JsValue.LooseEquals(values[i].Key, column.HeaderFilterValue) && (values[i].Key is not null || column.HeaderFilterValue is null)) combo.SelectedIndex = i;
            }

            combo.SelectionChanged += (_, _) => ApplyHeaderFilter();
            combo.DropDownClosed += (_, _) => Dispatcher.UIThread.Post(() =>
            {
                if (_filterEditor == combo) CloseHeaderFilter(apply: true);
            });

            // Esc (also from the open list, whose popup routes key events to the combo box): restore the filter value
            // from before the box opened, even if a selection was already applied, like the text box.
            combo.AddHandler(KeyDownEvent, (object? _, KeyEventArgs e) =>
            {
                if (e.Key != Key.Escape) return;
                e.Handled = true;
                CancelHeaderFilter();
                Focus();
            }, RoutingStrategies.Tunnel);
            editor = combo;
        }
        else
        {
            var box = StyleEditor(new TextBox
            {
                Text = column.HeaderFilterValue is null ? string.Empty : JsValue.ToDisplayString(column.HeaderFilterValue),
                CornerRadius = new CornerRadius(0),
            });
            box.TextChanged += (_, _) =>
            {
                _filterTimer.Stop();
                _filterTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, _table?.Options.HeaderFilterLiveFilterDelay ?? 300));
                _filterTimer.Start();
            };
            box.AddHandler(KeyDownEvent, (object? _, KeyEventArgs e) =>
            {
                if (e.Key is Key.Enter or Key.Escape)
                {
                    e.Handled = true;
                    if (e.Key == Key.Escape) CancelHeaderFilter();
                    else CloseHeaderFilter(apply: true);
                    Focus();
                }
            }, RoutingStrategies.Tunnel);
            editor = box;
        }

        editor.LostFocus += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            if (FocusLeftWindow()) return;
            if (_filterEditor == editor && !editor.IsKeyboardFocusWithin && editor is not ComboBox { IsDropDownOpen: true }) CloseHeaderFilter(apply: true);
        });
        _filterEditor = editor;
        AddChild(editor);
        InvalidateArrange();
        editor.Focus();
        if (editor is TextBox tb) tb.SelectAll();
        if (editor is ComboBox c && TopLevel.GetTopLevel(this) is not null) Dispatcher.UIThread.Post(() => c.IsDropDownOpen = true);
    }

    private void ApplyHeaderFilter()
    {
        _filterTimer.Stop();
        if (_controller is null || _filterColumn is null || _filterEditor is null) return;
        object? value = _filterEditor switch
        {
            ComboBox { SelectedItem: ComboBoxItem item } => item.Tag,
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
        var c = cursor switch
        {
            GridCursor.Hand => HandCursor,
            GridCursor.ResizeHorizontal => ResizeCursor,
            GridCursor.Move => MoveCursor,
            GridCursor.Crosshair => CrossCursor,
            GridCursor.ResizeVertical => ResizeVerticalCursor,
            _ => null,
        };
        if (Cursor != c) Cursor = c;
    }

    /// <summary>Avalonia's clipboard is asynchronous; Ctrl+V is handled in <see cref="OnKeyDown"/> instead.</summary>
    string? IGridHost.GetClipboardText() => null;

    void IGridHost.SetClipboardText(string text)
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        _ = string.IsNullOrEmpty(text) ? clipboard.ClearAsync() : clipboard.SetTextAsync(text);
    }

    bool IGridHost.CommitActiveEditor() => _editorRequest is null || CommitEditor(EditorExit.Commit);

    void IGridHost.FocusGrid()
    {
        if (!IsFocused && (_editor is null || !_editor.IsKeyboardFocusWithin)) Focus();
    }

    // ---------------- menus and popups ----------------

    /// <summary>The menu shown by <see cref="IGridHost.ShowMenu"/> while it is open (for tests).</summary>
    internal ContextMenu? OpenMenu { get; private set; }

    /// <summary>The popup shown by <see cref="IGridHost.ShowPopup"/> while it is open (for tests).</summary>
    internal Popup? OpenPopup { get; private set; }

    void IGridHost.ShowMenu(GridMenu menu, double x, double y)
    {
        var contextMenu = CreateContextMenu(menu);

        // Top left corner of the menu at (x, y) of the surface.
        contextMenu.PlacementTarget = this;
        contextMenu.Placement = PlacementMode.AnchorAndGravity;
        contextMenu.PlacementRect = new Rect(x, y, 1, 1);
        contextMenu.PlacementAnchor = PopupAnchor.TopLeft;
        contextMenu.PlacementGravity = PopupGravity.BottomRight;
        contextMenu.Closed += (_, _) =>
        {
            if (OpenMenu == contextMenu) OpenMenu = null;
            menu.NotifyClosed();
        };
        OpenMenu = contextMenu;
        contextMenu.Open(this);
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

            // '_' marks an access key in Avalonia; doubling it shows the label as typed.
            var item = new MenuItem { Header = entry.Text.Replace("_", "__"), IsEnabled = entry.Enabled };
            if (entry.Children.Count > 0) AddMenuItems(item.Items, entry.Children);
            else item.Click += (_, _) => entry.Invoke();
            items.Add(item);
        }
    }

    void IGridHost.ShowPopup(GridPopup popup, double x, double y)
    {
        var avPopup = CreatePopup(popup);
        avPopup.PlacementTarget = this;
        avPopup.Placement = PlacementMode.AnchorAndGravity;
        avPopup.PlacementRect = new Rect(x, y, 1, 1);
        avPopup.PlacementAnchor = PopupAnchor.TopLeft;
        avPopup.PlacementGravity = PopupGravity.BottomRight;
        avPopup.Closed += (_, _) =>
        {
            // Gives a control supplied by the application back, so it can be shown again.
            if (avPopup.Child is Border border) border.Child = null;
            LogicalChildren.Remove(avPopup);
            if (OpenPopup == avPopup) OpenPopup = null;
            popup.NotifyClosed();
        };

        // A logical child, so the content gets the theme's styles.
        LogicalChildren.Add(avPopup);
        OpenPopup = avPopup;
        avPopup.Open();
    }

    /// <summary>
    /// Builds the native popup for Core popup content (not opened): a <see cref="Control"/> is shown as it is,
    /// anything else as plain text. Closes when the user clicks elsewhere.
    /// </summary>
    internal static Popup CreatePopup(GridPopup popup)
    {
        var content = popup.Content as Control ?? new TextBlock
        {
            Text = popup.Content as string ?? popup.Content.ToString(),
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 400,
            Foreground = Brushes.Black,
        };
        var border = new Border
        {
            Child = content,
            Background = Brushes.White,
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
        };
        return new Popup { Child = border, IsLightDismissEnabled = true };
    }
}
