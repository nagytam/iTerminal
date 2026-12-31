using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Controls.PopUpWindows;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Diagnostics;
using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace iConsole.Controls;

[DebuggerDisplay("{Name}")]
public class Control : INotifyPropertyChanged, IControl
{
    public IControl? Parent { get; set; } = null;
    public string Name { get; set; }
    /// <summary>Whatever the application wants to keep with the control, such as the record it stands for. iConsole never reads it.</summary>
    public object? Tag { get; set; }
    public virtual ConcurrentList<IControl> Controls { get; internal set; } = [];
    public Position Position { get; set; } = new Position(0, 0);
    public Position AbsolutePosition => (Parent is null) ? Position : Position + Parent.AbsolutePosition;
    public Size ViewSize { get; set; } = new Size(0, 0);
    public Rectangle BoundRect => new(Position, ViewSize);
    public Rectangle AbsoluteBoundRect => new(AbsolutePosition, ViewSize);
    public int ZOrder { get; set; } = 0;
    public bool IsModal { get; set; } = false;
    /// <summary>True for a control that covers the whole screen while it is shown (the screen saver). Nothing above it is drawn while it is up.</summary>
    public virtual bool CoversScreen => false;
    /// <summary>True while a control must receive every key and click, whatever was added to the screen after it (the screen saver).</summary>
    public virtual bool TakesAllInput => false;
    public bool CanFocus { get; set; } = false;
    public bool IsFocused { get; private set; } = false;

    /// <summary>Raised when this control gains focus. A parent that takes focus through <see cref="SetParentFocus"/> raises it too, as <see cref="IsFocused"/> does.</summary>
    public event EventHandler? GotFocus;

    /// <summary>Raised when this control loses focus.</summary>
    public event EventHandler? LostFocus;

    private static long _treeVersion;

    /// <summary>
    /// Moves whenever a control is attached, detached, shown or hidden anywhere. The renderer reads it
    /// to know the screen changed shape: a layer is never cleared between frames, and a buffer layer
    /// composites everything inside the rectangle it has ever been written to — so a dialog closed
    /// while anything else still drew on its Z-order stayed on screen, a picture of a window that no
    /// longer existed, until something happened to paint over every one of its cells.
    /// </summary>
    public static long TreeVersion => Interlocked.Read(ref _treeVersion);

    /// <summary>Tells the renderer the set of controls on screen has changed.</summary>
    protected static void InvalidateTree() => Interlocked.Increment(ref _treeVersion);

    private bool _isVisible = true;
    public virtual bool IsVisible
    {
        get
        {
            return _isVisible && IsParentVisible();
        }
        set
        {
            if (_isVisible != value)
            {
                Task.Run(() => OnIsVisibleChanged(), CancellationToken.None);
                _isVisible = value;
                InvalidateTree();
                OnPropertyChanged(nameof(IsVisible));
            }
        }
    }
    public virtual bool IsEnabled { get; set; } = true;

    /// <summary>
    /// Text shown in a tooltip after the pointer has rested on this control for a moment. Null or empty means no tooltip.
    /// The innermost control under the pointer that has text wins.
    /// </summary>
    public string? ToolTipText { get; set; }
    private bool _hasStateChanged = true;
    // The thread that is inside Draw right now (0 when none), and whether another thread invalidated the control meanwhile.
    // Render clears the change flag after Draw, which would swallow that invalidation: the layout of a resize, set by the
    // renderer thread while the control renders, was never painted. An invalidation from the drawing thread itself is still
    // swallowed, as before, so a control that touches its own state in Draw does not repaint for ever.
    // The lock makes "was it invalidated during the draw, and if not clear the flag" one step against the setter's "is a draw
    // running, and if so note it", so an invalidation cannot slip in between the two.
    private readonly Lock _drawGate = new();
    private volatile int _drawingThreadId;
    #pragma warning disable S1450 // Read on the draw thread and on the invalidation path, so it must stay a field.
    private volatile bool _invalidatedWhileDrawing;
    #pragma warning restore S1450

    public virtual bool HasStateChanged
    {
        get
        {
            return _hasStateChanged;
        }
        set
        {
            int drawingThread = _drawingThreadId;
            if (value && drawingThread != 0 && drawingThread != Environment.CurrentManagedThreadId)
            {
                lock (_drawGate)
                {
                    if (_drawingThreadId != 0)
                    {
                        _invalidatedWhileDrawing = true;
                    }
                }
            }

            if (_hasStateChanged != value)
            {

                OnHasStateChangedChange(value);
                _hasStateChanged = value;
            }
        } 
    } 
    public virtual ConcurrentList<ICommand> Commands { get; internal set; } = [];
    public IThemeService ThemeService { get; private set; }
    public IRenderingDumpHelper Dump { get; set; } = NullRenderingDumpHelper.Instance;
    public ICommandLogger CommandLogger { get; set; } = NullCommandLogger.Instance;
    private Position _cursorPosition = new(0, 0);
    public virtual Position CursorPosition 
    { 
        get
        {
            var cursorPosition = _cursorPosition;   
            if (cursorPosition is null)
            {
                foreach (var control in Controls.AsArray())
                {
                    cursorPosition = control.CursorPosition;
                    if (cursorPosition is not null)
                    {
                        break;
                    }
                }
            }
            return cursorPosition!;
        }
        set
        {
            if (_cursorPosition != value)
            {
                _cursorPosition = value;
                OnPropertyChanged(nameof(CursorPosition));
            }
        }
    } 
    /// <summary>The shape of the text cursor while this control shows it; <see cref="Display.CursorShape.Default"/> leaves the terminal's own.</summary>
    public CursorShape CursorShape { get; set; } = CursorShape.Default;

    /// <summary>The shape the cursor should have: this control's, or that of the first child that wants the cursor shown.</summary>
    public virtual CursorShape EffectiveCursorShape
    {
        get
        {
            if (CursorShape != CursorShape.Default)
            {
                return CursorShape;
            }

            foreach (var control in Controls.AsArray())
            {
                if (control is not null && control.IsCursorVisible)
                {
                    return control.EffectiveCursorShape;
                }
            }

            return CursorShape.Default;
        }
    }

    /// <summary>The shape of the mouse pointer over this control (a hand over a button, an I-beam over a text field).</summary>
    public PointerShape PointerShape { get; set; } = PointerShape.Default;

    /// <summary>The pointer shape at <paramref name="position"/> (absolute), for a control whose shape depends on where: a divider.</summary>
    public virtual PointerShape PointerShapeAt(Position position) => PointerShape;

    /// <summary>The shape for the pointer at <paramref name="position"/>: the innermost visible control under it that asks for one.</summary>
    public static PointerShape FindPointerShape(Control? control, Position position)
    {
        if (control is null)
        {
            return PointerShape.Default;
        }

        var children = control.Controls.AsSnapshot();
        for (var i = children.Count - 1; i >= 0; i--)
        {
            if (children[i] is Control child && child.IsVisible && child.AbsoluteBoundRect.Contains(position))
            {
                var deeper = FindPointerShape(child, position);
                if (deeper != PointerShape.Default)
                {
                    return deeper;
                }
            }
        }

        return control.AbsoluteBoundRect.Contains(position) ? control.PointerShapeAt(position) : PointerShape.Default;
    }

    private bool _isCursorVisible = false;
    public virtual bool IsCursorVisible 
    { 
        get
        {
            // `IsCursorVisible` indicates whether this control (or any child) wants the cursor to be visible.
            // Focus is handled elsewhere (e.g., when determining the cursor position).
            // This allows Desktop-level logic to enable the cursor whenever any control requests it.
            var isCursorVisible = _isCursorVisible && IsEnabled;
            foreach (var control in Controls.AsArray())
            {
                isCursorVisible = isCursorVisible || control.IsCursorVisible;
                if (isCursorVisible)
                {
                    break;
                }
            }
            return isCursorVisible;
        }
        set
        {
            if (_isCursorVisible != value)
            {
                _isCursorVisible = value;
                if (!_isCursorVisible)
                {
                    CursorPosition = null!;
                }
                OnPropertyChanged(nameof(IsCursorVisible));
            }
        }
    }

    public Control(IThemeService themeService)
    {
        // Some tests (reflection-based instantiation) may pass null for services.
        // Use a null-object implementation to avoid NullReferenceException during construction
        // and allow types to be instantiated without a fully wired DI container.
        ThemeService = themeService ?? Services.NullThemeService.Instance;
        Name = GetType().FullName ?? string.Empty;
        PropertyChanged += (sender, e) => StateHasChanged();
    }

    public virtual async Task OnInitializeAsync()
    {
        OnInitializeZOrder();
        OnInitializeLayout();

        foreach (var control in Controls.AsArray())
        {
            await control.OnInitializeAsync();
        }

        OnInitializeCommands();
        StateHasChanged();
    }

    public virtual void OnInitializeZOrder()
    {
        ZOrder = Parent?.ZOrder ?? 0;
        foreach (var control in Controls.AsArray())
        {
            control.OnInitializeZOrder();
        }
        StateHasChanged();
    }

    public virtual void OnInitializeLayout()
    {
        foreach (var control in Controls.AsArray())
        {
            control.OnInitializeLayout();
        }
        StateHasChanged();
    }

    public virtual void OnInitializeCommands()
    {
        foreach (var control in Controls.AsArray())
        {
            control.OnInitializeCommands();
        }
    }

    public bool IsParentVisible()
    {
        return (Parent == null) ? _isVisible : _isVisible && Parent.IsParentVisible();
    }

    protected virtual void OnIsVisibleChanged()
    {
    }

    protected virtual void OnHasStateChangedChange(bool hasStateChanged)
    {
    }

    public virtual void OnWindowSizeChanged(object? sender, Size size)
    {
        Debug.WriteLine($"Window size changed to [{size.Width},{size.Height}]");

        // Apply new size first so layout/draw uses the actual console dimensions.
        ViewSize = size;

        OnWindowResize(size);
        foreach (var control in Controls.AsArray())
        {
            control.ViewSize = size;
            control.OnWindowResize(size);
        }
        StateHasChanged();
    }

    public void AddControl(IControl control, string name = "")
    {
        control.Parent = this;
        if (!string.IsNullOrEmpty(name))
        {
            control.Name = name;
        }
        Controls.Add(control);
        InvalidateTree();
    }

    #region INotifyPropertyChanged
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    #endregion

    #region Render
    public virtual bool Render(IBuffer buffer)
    {
        bool isIdle = true;
        // A hidden control draws nothing, and neither do its children (they are hidden with it).
        // It used to draw whenever it was marked changed — and every repaint from scratch marks the
        // whole tree — so the status bar's hidden date pop-up wrote its blank rectangle into layer 1
        // on every repaint. Nothing showed it until a menu was opened, which lifts the drop-down to
        // that same layer: the layer was composited, blanks and all, and the panels vanished under
        // an open menu. The change flag is kept, so the control draws once it is shown.
        if (!IsVisible)
        {
            return isIdle;
        }
        // Above a screen cover: drawn once the cover is gone. The change flag is kept, as for a hidden control.
        if (IsAboveScreenCover(this))
        {
            return isIdle;
        }
        if (HasStateChanged)
        {
            _invalidatedWhileDrawing = false;
            _drawingThreadId = Environment.CurrentManagedThreadId;
            try
            {
                Draw(buffer);
                isIdle = false;
                lock (_drawGate)
                {
                    _drawingThreadId = 0;
                    if (!_invalidatedWhileDrawing)
                    {
                        HasStateChanged = false;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.WriteLine("Error rendering {Message}", exception.Message);
            }
            finally
            {
                _drawingThreadId = 0;
            }
        }

        foreach (var control in Controls.AsArray())
        {
            if (control is null) continue;
            isIdle = isIdle && control.Render(buffer);
        }

        return isIdle;
    }

    public virtual void GetControlsToRender(HashSet<IControl> controlsToRender, IEnumerable<int> layersToRefresh)
    {
        if ((layersToRefresh.Contains(ZOrder)) || (HasStateChanged && IsVisible))
        {
            controlsToRender.Add(this);
        }

        foreach (var control in Controls.AsArray())
        {
            control.GetControlsToRender(controlsToRender, layersToRefresh);
        }
    }

    public virtual void Draw(IBuffer buffer)
    {
        if (IsVisible)
        {
            // The trace lines are built per child per draw, so only when someone is going to read them.
            var isDumping = Dump.IsEnabled;
            // The snapshot is already a private copy, so it is walked as it is.
            foreach (var control in Controls.AsArray())
            {
                if (control is null || !control.IsVisible || IsAboveScreenCover(control))
                {
                    continue;
                }
                try
                {
                    if (isDumping)
                    {
                        Dump.AppendSessionTrace(
                            $"control:draw:start;parent={GetType().FullName};child={control.GetType().FullName};pos={control.AbsolutePosition.X},{control.AbsolutePosition.Y};size={control.ViewSize.Width}x{control.ViewSize.Height}");
                    }
                    control.Draw(buffer);
                    if (isDumping)
                    {
                        Dump.AppendSessionTrace(
                            $"control:draw:done;parent={GetType().FullName};child={control.GetType().FullName}");
                    }
                }
                catch (Exception exception)
                {
                    Dump.AppendError(exception);
                    Dump.AppendSessionTrace(
                        $"control:draw:error;parent={GetType().FullName};child={control.GetType().FullName};type={exception.GetType().FullName};message={exception.Message}");
                    control.Refresh();
                }
            }
        }
    }

    protected void StateHasChanged()
    {
        if (IsVisible)
        {
            HasStateChanged = true;
        }
        GetRootControl().Refresh(ZOrder + 1);
    }

    #endregion

    public void OnWindowResize(Size size)
    {
        OnInitializeLayout();
        StateHasChanged();
    }

    /// <summary>Whether a key may run this command now. A control offered a key while unfocused can hold some of its commands back.</summary>
    private protected virtual bool AcceptsKeyCommand(ICommand command) => true;

    public virtual async Task<bool> HandleKeyEventAsync(KeyEvent keyEvent)
    {
        foreach (var control in Controls.AsSnapshot().Where(c => c.IsFocused))
        {
            var isHandled = await control.HandleKeyEventAsync(keyEvent);
            if (isHandled)
            {
                StateHasChanged();
                return true;
            }
        }
        if (IsFocused && IsEnabled && ContextMenu is { IsOpen: false } menu && IsContextMenuKey(keyEvent))
        {
            // Under the control's corner: a keyboard has no pointer to open it at.
            await menu.OpenAtAsync(this, new Position(AbsolutePosition.X + 1, AbsolutePosition.Y + 1));
            return true;
        }
        if (IsEnabled)
        {
            var isHandled = await HandleHotKeyEventAsync(keyEvent);
            if (isHandled)
            {
                return true;
            }

            foreach (var command in Commands.AsSnapshot())
            {
                if (!AcceptsKeyCommand(command))
                {
                    continue;
                }
                isHandled = await command.HandleKeyEventAsync(keyEvent);
                if (isHandled)
                {
                    StateHasChanged();
                    return isHandled;
                }
            }
        }
        foreach (var control in Controls.AsArray())
        {
            var isHandled = await control.HandleKeyEventAsync(keyEvent);
            if (isHandled)
            {
                StateHasChanged();
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The modal control the keyboard belongs to: the <b>last</b> one in the tree, not the first.
    /// Children are drawn in list order, so the last modal is the one the user is actually looking
    /// at — a dialog opened over a dialog (F1 help over the folder selector, say) is a *sibling*
    /// attached to the root, listed after the dialog that opened it, never inside it. Read
    /// first-modal-wins, every key went to the dialog underneath instead: the overlay on screen
    /// ignored Escape while the one hidden behind it closed.
    /// </summary>
    public IControl? GetModalChildControl()
    {
        IControl[] children = Controls.AsArray();
        for (int i = children.Length - 1; i >= 0; i--)
        {
            var control = children[i];
            // Look inside before taking the control itself: anything nested is drawn after it.
            var modalControl = control.GetModalChildControl();
            if (modalControl is not null)
            {
                return modalControl;
            }
            if (control.IsModal)
            {
                return control;
            }
        }
        return null;
    }

    public void SetFocus()
    {
        if (CanFocus)
        {
            if (!IsFocused)
            {
                var root = GetRootControl();
                root.ResetFocus();
                ChangeFocus(true);
                Parent?.SetParentFocus();
                StateHasChanged();
            }
        }
        else if (HasFocusableControl(out var focusableControl) && focusableControl is not null && !focusableControl.IsFocused)
        {
            focusableControl.SetFocus();
        }
        OnFocusChanged();
    }

    public void SetParentFocus()
    {
        ChangeFocus(true);
        OnFocusChanged();
        Parent?.SetParentFocus();
        StateHasChanged();
    }

    protected virtual void OnFocusChanged()
    {
        IsCursorVisible = CanFocus && IsFocused && IsVisible && IsEnabled;
        Debug.WriteLine($"Focus changed to {Name} {IsFocused}");
    }

    /// <summary>Sets <see cref="IsFocused"/> and raises <see cref="GotFocus"/> or <see cref="LostFocus"/> only when it changes.</summary>
    private void ChangeFocus(bool focused)
    {
        if (IsFocused == focused)
        {
            return;
        }

        IsFocused = focused;
        if (focused)
        {
            GotFocus?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            LostFocus?.Invoke(this, EventArgs.Empty);
        }
    }

    public IControl GetRootControl()
    {
        if (Parent != null)
        {
            return Parent.GetRootControl();
        }
        else
        {
            return this;
        }
    }

    public void ResetFocus()
    {
        ChangeFocus(false);
        OnFocusChanged();
        foreach (var control in Controls.AsArray())
        {
            control.ResetFocus();
        }
        StateHasChanged();
    }

    public virtual VisualState GetVisualState()
    {
        var visualState = VisualState.Normal;
        if (IsFocused && IsEnabled)
        {
            visualState = VisualState.Focused;
        }
        else if (!IsEnabled)
        {
            visualState = VisualState.Disabled;
        }
        return visualState;
    }

    public void AddCommand(ICommand command)
    {
        command.Control = this;
        command.CommandLogger = CommandLogger;
        Commands.Add(command);
    }

    public void SetCommandLogger(ICommandLogger commandLogger)
    {
        CommandLogger = commandLogger;
        foreach (var command in Commands.AsSnapshot())
        {
            command.CommandLogger = commandLogger;
        }
        foreach (var control in Controls.AsArray())
        {
            control.SetCommandLogger(commandLogger);
        }
    }

    public IControl? GetFocusedControl()
    {
        IControl focusedControl = this;
        foreach (var control in Controls.AsArray())
        {
            var childFocusedControl = control.GetFocusedControl();
            if (childFocusedControl is not null && 
                childFocusedControl.CanFocus && 
                childFocusedControl.IsFocused)
            {
                focusedControl = childFocusedControl;
                break;
            }
        }
        return focusedControl;
    }

    public IControl? GetNextFocusableControl(IControl control)
    {
        var nextControl = control;
        var controlList = Controls.AsSnapshot();
        var index = controlList.IndexOf(control);
        var orderedList = controlList.Skip(index + 1).ToList();
        orderedList.AddRange(controlList.Take(index));
        foreach (var candidate in orderedList)
        {
            // A disabled control takes no keys, so Tab passes over it rather than stopping on it.
            if (candidate.CanFocus && candidate.IsEnabled)
            {
                nextControl = candidate;
                break;
            }
        }
        if (nextControl == control)
        {
            nextControl = Parent?.GetNextFocusableControl(this) ?? this;
        }
        return nextControl;
    }

    public bool HasFocusableControl(out IControl? focusableControl)
    {
        foreach (var control in Controls.AsArray())
        {
            if (control.CanFocus && control.IsEnabled)
            {
                focusableControl = control;
                return true;
            }
            if (control.HasFocusableControl(out focusableControl))
            {
                return true;
            }
        }
        focusableControl = null;
        return false;
    }

    public IControl? GetPreviousFocusableControl(IControl control)
    {
        var previousControl = control;
        var controlList = Controls.AsSnapshot().Reverse().ToList();
        var index = controlList.IndexOf(control);
        var orderedList = controlList.Skip(index + 1).ToList();
        orderedList.AddRange(controlList.Take(index));
        foreach (var candidate in orderedList)
        {
            if (candidate.CanFocus && candidate.IsEnabled)
            {
                previousControl = candidate;
                break;
            }
        }
        if (previousControl == control)
        {
            previousControl = Parent?.GetPreviousFocusableControl(this) ?? this;
        }
        return previousControl;
    }

    /// <summary>
    /// The controls Tab visits below this one, in the order they are listed: those that can take the focus, are enabled
    /// and are on screen. A container that cannot take the focus itself is looked into — a group box or a form panel is
    /// not a stop, what is inside it is — while a control that can take it is one stop, whatever it holds.
    /// </summary>
    public IEnumerable<IControl> GetTabStops()
    {
        foreach (var control in Controls.AsArray())
        {
            if (control is null || !control.IsVisible)
            {
                continue;
            }

            if (control.CanFocus)
            {
                if (control.IsEnabled)
                {
                    yield return control;
                }

                continue;
            }

            foreach (var inner in control.GetTabStops())
            {
                yield return inner;
            }
        }
    }

    private void MoveFocus(int direction)
    {
        var stops = GetTabStops().ToList();
        if (stops.Count == 0)
        {
            return;
        }

        var current = GetFocusedControl();
        var index = current is null ? -1 : stops.IndexOf(current);
        int nextIndex;
        if (index >= 0) nextIndex = (index + direction + stops.Count) % stops.Count;
        else nextIndex = direction > 0 ? 0 : stops.Count - 1;
        var next = stops[nextIndex];
        if (ReferenceEquals(next, current))
        {
            return;
        }

        current?.ResetFocus();
        next.SetFocus();
    }

    public virtual void OnHandleTabForward() => MoveFocus(1);

    public virtual void OnHandleTabBackward() => MoveFocus(-1);

    #region 
    public Task AutoRefreshTask { get; set; } = Task.CompletedTask;
    private ConcurrentStack<IControl>? _focusedStack;

    /// <summary>
    /// Where a dialog or modal popup remembers who had focus, to give it back on close. One per
    /// <i>root</i>: it used to be a single static stack for the whole process, so two screens — or two
    /// tests, each running an app of its own — pushed and popped each other's entries, and a dialog
    /// closing in one could hand focus to a control in the other. A dialog keeps its <c>Parent</c>
    /// after it is removed, so the close resolves the same root its show pushed to.
    /// </summary>
    protected ConcurrentStack<IControl> FocusedStack
    {
        get
        {
            var root = GetRootControl() as Control ?? this;
            return LazyInitializer.EnsureInitialized(ref root._focusedStack);
        }
    }

    private CancellationTokenSource? _autoRefresh;

    /// <summary>
    /// Repaints this control's subtree every 100 ms, for a control that shows data arriving on its own (a weather reading, a quote).
    /// Starting again replaces the running repaint, rather than adding a second one; <see cref="StopAutoRefresh"/> ends it.
    /// </summary>
    protected void StartAutoRefresh()
    {
        StopAutoRefresh();
        var cancellation = _autoRefresh = new CancellationTokenSource();
        CancellationToken token = cancellation.Token;
        AutoRefreshTask = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(100, token);
                    // A window in the background repaints nothing: the frame is drawn when focus comes back.
                    await TerminalFocus.Current.WaitForFocusAsync(token);
                    Refresh();
                }
            }
            catch (OperationCanceledException)
            {
                // Stopped: nothing more to repaint.
            }
        }, CancellationToken.None);
    }

    /// <summary>Ends the repaint started by <see cref="StartAutoRefresh"/>. Safe to call when none is running.</summary>
    public void StopAutoRefresh()
    {
        CancellationTokenSource? previous = _autoRefresh;
        _autoRefresh = null;
        previous?.Cancel();
        previous?.Dispose();
    }

    public virtual void Refresh()
    {
        if (IsVisible)
        {
            StateHasChanged();
        }
        foreach (var control in Controls.AsArray())
        {
            if (control is null) continue;
            control.Refresh();
        }
    }

    public void Refresh(int zOrder)
    {
        if (ZOrder >= zOrder && IsVisible)
        {
            HasStateChanged = true;
        }
        foreach (var control in Controls.AsArray())
        {
            if (control is null) continue;
            control.Refresh(zOrder);
        }
    }
    #endregion

    public static string ProgressChar()
    {
        const string progressChars = "-\\|/";
        var now = DateTime.Now.Second;
        var progressChar = progressChars[now % progressChars.Length];
        return progressChar.ToString();
    }

    /// <summary>
    /// The first control below this one, at any depth, that is a <typeparamref name="T"/> named <paramref name="name"/> (the name given to
    /// <see cref="AddControl"/>, or markup's <c>x:Name</c>); null when there is none. Nearer controls are looked at first.
    /// </summary>
    public T? FindControl<T>(string name) where T : class, IControl
    {
        var pending = new Queue<IControl>(Controls.AsArray());
        while (pending.TryDequeue(out var control))
        {
            if (control is T match && control.Name == name)
            {
                return match;
            }

            foreach (var child in control.Controls.AsArray())
            {
                pending.Enqueue(child);
            }
        }

        return null;
    }

    public void RemoveControl(IControl control)
    {
        Controls.Remove(control);
        InvalidateTree();
    }

    #region Dialog
    public virtual void Close()
    {
        OnBeforeClose();
        Hide();

        foreach (var control in Controls.AsArray())
        {
            control.Close();
        }

        GetRootControl()?.Refresh();
    }

    protected virtual void OnBeforeClose()
    {
    }

    public async Task ShowDialogAsync(Dialog dialog, IControl? parent = null)
    {
        var focusedControl = GetRootControl().GetFocusedControl();
        if (focusedControl is not null)
        {
            FocusedStack.Push(focusedControl);
        }
        parent ??= GetRootControl();
        dialog.Parent = parent;
        dialog.ZOrder = ZOrder + 1;
        await dialog.ShowAsync();
        parent.AddControl(dialog);
    }

    public async Task ShowPopUpWindowAsync(PopUpWindow popUpWindow)
    {
        popUpWindow.IsEnabled = true;
        popUpWindow.IsVisible = true;
        var rootControl = GetRootControl();
        popUpWindow.Parent = rootControl;
        await popUpWindow.OnInitializeAsync();
        rootControl.AddControl(popUpWindow);
    }

    public virtual async Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent)
    {
        var isHandled = false;

        foreach (var control in Controls.AsArray())
        {
            // A hidden child keeps the position of its last layout, so it must not take a click meant for what is shown there.
            if (!control.IsVisible)
            {
                continue;
            }

            isHandled = await control.HandleMouseEventAsync(mouseEvent);
            if (isHandled)
            {
                break;
            }
        }

        if (!isHandled && ContextMenu is { IsOpen: false } menu && IsEnabled && IsVisible
            && mouseEvent.RightClicked && !mouseEvent.IsRelease && AbsoluteBoundRect.Contains(mouseEvent.Position))
        {
            await menu.OpenAtAsync(this, mouseEvent.Position);
            return true;
        }

        return isHandled;
    }

    /// <summary>
    /// The menu a right-click on this control opens, or Shift+F10 / the Menu key while it has focus. A child that handles
    /// the click itself, or has a menu of its own under the pointer, wins over its parent's.
    /// </summary>
    public ContextMenu? ContextMenu { get; set; }

    private static bool IsContextMenuKey(KeyEvent keyEvent)
    {
        return keyEvent.ConsoleKey == ConsoleKey.Applications
            || (keyEvent.ConsoleKey == ConsoleKey.F10 && keyEvent.Shift && !keyEvent.Control && !keyEvent.Alt);
    }
    #endregion

    #region HotKey

    public virtual char? HotKeyChar { get; set; }
    public virtual ConsoleKey? HotConsoleKey { get; set; }

    public virtual async Task<bool> HandleHotKeyEventAsync(KeyEvent keyEvent)
    {
        if (HotKeyChar is not null
            && HotKeyChar.Value.ToString().Equals(keyEvent.ConsoleKey.ToString(), StringComparison.InvariantCultureIgnoreCase)
            && keyEvent.Control)
        {
            await TriggerHotKeyAsync();
            return true;
        }
        return false;
    }

    public virtual Task TriggerHotKeyAsync()
    {
        SetFocus();
        return Task.CompletedTask;
    }
    #endregion

    /// <summary>
    /// Describes key bindings this control handles directly in <see cref="HandleKeyEventAsync"/>
    /// rather than via an <see cref="ICommand"/> (e.g. contextual arrow-key navigation), purely so
    /// they can be surfaced in help/documentation. Empty by default.
    /// </summary>
    public virtual IEnumerable<(string Key, string Description)> GetKeyHints() => [];

    /// <summary>Raised when the pointer comes to rest on this control, from <see cref="HoverPanelHost"/>.</summary>
    public event EventHandler? OnHoverStart;

    /// <summary>Raised when the pointer leaves this control and its hover panel, from <see cref="HoverPanelHost"/>.</summary>
    public event EventHandler? OnHoverStop;

    /// <summary>Raises <see cref="OnHoverStart"/>.</summary>
    public void RaiseHoverStart() => OnHoverStart?.Invoke(this, EventArgs.Empty);

    /// <summary>Raises <see cref="OnHoverStop"/>.</summary>
    public void RaiseHoverStop() => OnHoverStop?.Invoke(this, EventArgs.Empty);

    #region Idle
    public virtual void OnIdle()
    {
        foreach (var control in Controls)
        {
            try
            {
                control.OnIdle();
            }
            catch
            {
                // Deliberately ignored: the failure leaves nothing to undo, so the operation is best effort.
            }
        }
    }
    #endregion

    #region Show & Hide
    public virtual async Task ShowAsync()
    {
        IsVisible = true;
        await OnInitializeAsync();
        foreach (var control in Controls.AsArray())
        {
            await control.ShowAsync();
        }
        StateHasChanged();
    }

    public virtual void Hide()
    {
        IsVisible = false;
        foreach (var control in Controls.AsArray())
        {
            control?.Hide();
        }
        // Refresh from z=0 upward so that all underlying visible controls
        // (especially the base layer panels) are marked for re-render.
        // Without this, only ZOrder > this.ZOrder controls would be refreshed,
        // leaving stale / black pixels where the hidden control used to be until
        // the periodic ForceRedraw timer fires.
        GetRootControl().Refresh(0);
    }
    #endregion

    #region Border
    /// <summary>
    /// Draws the frame and its title and footer. When <paramref name="highlightFocus"/> is set and the window has
    /// focus, the frame is drawn in <see cref="ColorScheme.FocusedBorder"/>; the title and footer keep the normal
    /// text colour so they stay readable.
    /// </summary>
    protected void DrawBorder(IBuffer buffer, int zOrder,
        Position position, Size size,
        string header, string footer,
        ColorScheme colorScheme, VisualState visualState,
        bool highlightFocus = false)
    {
        // A border has no cells to draw in a rectangle with no width or height; the bottom row below would sit at -1.
        if (size.Width == 0 || size.Height == 0)
        {
            return;
        }

        GetColor(colorScheme, visualState, out var foreground, out var background);
        var highlighted = highlightFocus && visualState == VisualState.Focused;
        var frame = highlighted ? colorScheme.FocusedBorder : foreground;
        // A focused window's own text colour sits on the background, not on the highlighted frame, so the text is the plain foreground.
        var text = highlighted ? colorScheme.Foreground : foreground;
        var topLine = Border.TopLeft +
                      Border.Horizontal.Repeat((int)size.Width - 2) +
                      Border.TopRight;
        var lineString = BorderLine(topLine, header, frame, text, background);
        buffer.Write(zOrder, position, size, lineString);
        var vertical = new ConxelString(Border.Vertical, frame, background);
        for (uint y = 1; y < size.Height - 1; y++)
        {
            buffer.Write(zOrder, new Position(position.X, y + position.Y), SizeHelper.Size1x1, vertical);
            buffer.Write(zOrder, new Position(position.X + size.Width - 1, y + position.Y), SizeHelper.Size1x1, vertical);
        }
        var bottomLine = Border.BottomLeft +
                         Border.Horizontal.Repeat((int)size.Width - 2) +
                         Border.BottomRight;
        lineString = BorderLine(bottomLine, footer, frame, text, colorScheme.Background);
        buffer.Write(zOrder,
            new Position(position.X, position.Y + size.Height - 1),
            new Size(lineString.Count, 1),
            lineString);
    }

    /// <summary>
    /// One border line with <paramref name="text"/> centred in it (as <see cref="StringHelper.AlignCenter"/> does):
    /// the glyphs in <paramref name="frame"/>, the text in <paramref name="textForeground"/>.
    /// </summary>
    private static ConxelString BorderLine(string line, string text, Color frame, Color textForeground, Color background)
    {
        var aligned = StringHelper.AlignCenter(line, text);
        if (frame == textForeground || text.Length == 0 || text.Length >= line.Length)
        {
            return new ConxelString(aligned, frame, background);
        }

        var start = (line.Length - text.Length) / 2;
        var result = new ConxelString();
        result.Append(aligned[..start], frame, background);
        result.Append(text, textForeground, background);
        result.Append(aligned[(start + text.Length)..], frame, background);
        return result;
    }

    public virtual void GetColor(ColorScheme colorScheme, VisualState visualState, out Color foreground, out Color background)
    {
        switch (visualState)
        {
            case VisualState.Normal:
            default:
                {
                    foreground = colorScheme.Foreground;
                    background = colorScheme.Background;
                    break;
                }
            case VisualState.Selected:
                {
                    foreground = colorScheme.SelectedForeground;
                    background = colorScheme.SelectedBackground;
                    break;
                }
            case VisualState.SelectedDisabled:
                {
                    // The selected row of a disabled control keeps the disabled look, as ListBox and SegmentedControl give it.
                    foreground = colorScheme.DisabledSelectedForeground;
                    background = colorScheme.DisabledBackground;
                    break;
                }
            case VisualState.Disabled:
                {
                    foreground = colorScheme.DisabledForeground;
                    background = colorScheme.DisabledBackground;
                    break;
                }
        }
    }
    #endregion

    /// <summary>
    /// Whether a visible control that covers the screen is up and <paramref name="control"/> is drawn above it. Such a control
    /// draws nothing: a control that repaints on its own would otherwise write over the cover, since layers are not cleared between frames.
    /// </summary>
    private static bool IsAboveScreenCover(IControl control)
    {
        foreach (var cover in control.GetRootControl().Controls.AsArray())
        {
            if (cover is not null
                && !ReferenceEquals(cover, control)
                && cover.CoversScreen
                && cover.IsVisible
                && control.ZOrder > cover.ZOrder)
            {
                return true;
            }
        }
        return false;
    }

    public int GetMaxZOrder()
    {
        var maxZOrder = ZOrder;
        foreach (var control in Controls.AsArray())
        {
            if (control.IsVisible)
            {
                maxZOrder = Math.Max(maxZOrder, control.GetMaxZOrder());
            }
        }
        return maxZOrder;
    }
}
