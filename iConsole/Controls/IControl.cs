using iConsole.Buffers;
using iConsole.Commands;
using iConsole.Data;
using iConsole.Dialogs;
using iConsole.Diagnostics;

namespace iConsole.Controls;

public interface IControl
{
    IControl? Parent { get; set; }
    ConcurrentList<IControl> Controls { get; }
    ICommandLogger CommandLogger { get; set; }
    int ZOrder { get; set; }
    bool IsModal { get; }
    bool CanFocus { get; }
    bool IsFocused { get; }
    bool IsEnabled { get; }
    bool IsVisible { get; set; }
    Position AbsolutePosition { get; }
    Size ViewSize { get; set; }
    Position Position { get; set; }
    string Name { get; set; }
    bool IsCursorVisible { get; }

    /// <summary>The shape the cursor should have while this control (or a child) shows it.</summary>
    Display.CursorShape EffectiveCursorShape => Display.CursorShape.Default;

    /// <summary>True for a control that covers the whole screen while it is shown (the screen saver). Nothing above it is drawn while it is up.</summary>
    bool CoversScreen => false;

    /// <summary>True while a control must receive every key and click, whatever was added to the screen after it (the screen saver).</summary>
    bool TakesAllInput => false;

    Position CursorPosition { get; }
    void AddCommand(ICommand command);
    void SetCommandLogger(ICommandLogger commandLogger);
    Task<bool> HandleKeyEventAsync(KeyEvent keyEvent);
    IControl? GetModalChildControl();
    void Draw(IBuffer buffer);
    bool Render(IBuffer buffer);
    void SetFocus();
    void OnWindowResize(Size size);
    void ResetFocus();
    Task OnInitializeAsync();
    void OnInitializeZOrder();
    void OnInitializeCommands();
    void OnInitializeLayout();
    bool IsParentVisible();
    bool HasFocusableControl(out IControl? focusableControl);
    IControl? GetFocusedControl();
    void OnHandleTabForward();
    void OnHandleTabBackward();
    void Refresh();

    void Refresh(int zOrder);
    void GetControlsToRender(HashSet<IControl> controlsToRender, IEnumerable<int> layersToRefresh);
    Task ShowDialogAsync(Dialog dialog, IControl? parent = null);
    void Close();
    void SetParentFocus();
    void RemoveControl(IControl control);
    IControl GetRootControl();
    IEnumerable<IControl> GetTabStops();
    IControl? GetNextFocusableControl(IControl control);
    IControl? GetPreviousFocusableControl(IControl control);
    void AddControl(IControl control, string name = "");
    Task<bool> HandleMouseEventAsync(MouseEvent mouseEvent);
    void OnIdle();
    Task ShowAsync();
    void Hide();
    int GetMaxZOrder();
}