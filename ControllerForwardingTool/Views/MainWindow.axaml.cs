using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Avalonia.Input;
using Avalonia.Interactivity;
using System.ComponentModel;
using System.Runtime.InteropServices;
using ControllerForwardingTool.ViewModels;
using ControllerForwardingTool.Core;

namespace ControllerForwardingTool.Views;

public partial class MainWindow : Window
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessage(string name);

    private static readonly uint SetupExitMessage = OperatingSystem.IsWindows()
        ? RegisterWindowMessage("ControllerForwardingTool.ExitForSetup") : 0;

    private nint HandleSetupExit(nint hwnd, uint message, nint wParam, nint lParam, ref bool handled)
    {
        if (message != SetupExitMessage) return 0;
        handled = true;
        // WM_CLOSE may only hide the window. Use the tray's full shutdown path.
        Dispatcher.UIThread.Post(() => { _ = ExitApplicationAsync(); });
        return 1;
    }

    public MainWindow() : this(new WindowPlacementStore()) { }

    internal MainWindow(WindowPlacementStore placementStore)
    {
        InitializeComponent();
        if (SetupExitMessage != 0)
            Win32Properties.AddWndProcHookCallback(this, HandleSetupExit);
        // Captured test input belongs to the virtual controller. Space/Enter, mouse buttons,
        // and Tab must not activate or move focus through the application's controls.
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (DataContext is not MainViewModel { IsKeyboardMouseCaptured: true } vm) return;
            if (e.Key == Key.Escape) vm.StopKeyboardMouseCapture();
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, (_, e) => SuppressCapturedInput(e), RoutingStrategies.Tunnel);
        AddHandler(TextInputEvent, (_, e) => SuppressCapturedInput(e), RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, (_, e) => SuppressCapturedInput(e), RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, (_, e) => SuppressCapturedInput(e), RoutingStrategies.Tunnel);
        AddHandler(PointerWheelChangedEvent, (_, e) => SuppressCapturedInput(e), RoutingStrategies.Tunnel);
        Deactivated += (_, _) => (DataContext as MainViewModel)?.StopKeyboardMouseCapture();
        windowPlacement = placementStore;
        lastVisibleWindowState = windowPlacement.Restore(this);
        PropertyChanged += (_, args) =>
        {
            if (args.Property == WindowStateProperty && IsVisible && !changingVisibility &&
                WindowState is WindowState.Normal or WindowState.Maximized)
                lastVisibleWindowState = WindowState;
            if (args.Property == WindowStateProperty && WindowState == WindowState.Minimized &&
                IsVisible && !changingVisibility && DataContext is MainViewModel { ShouldMinimizeToTray: true })
                HideToTray();
        };
        DataContextChanged += (_, _) =>
        {
            if (observedModel is not null) observedModel.PropertyChanged -= OnPageChanged;
            observedModel = DataContext as MainViewModel;
            if (observedModel is not null) observedModel.PropertyChanged += OnPageChanged;
        };
        Closed += (_, _) => { if (observedModel is not null) observedModel.PropertyChanged -= OnPageChanged; };
        Activated += (_, _) => { if (DataContext is MainViewModel vm) vm.RefreshDriverStateCommand.Execute(null); };
        Closing += async (_, args) =>
        {
            if (exiting) return;
            args.Cancel = true;
            if (args.CloseReason != WindowCloseReason.WindowClosing ||
                DataContext is MainViewModel { ShouldCloseToTray: false })
                await ExitApplicationAsync();
            else HideToTray();
        };
    }
    private bool exiting;
    private void SuppressCapturedInput(RoutedEventArgs args)
    {
        if (DataContext is MainViewModel { IsKeyboardMouseCaptured: true }) args.Handled = true;
    }
    private bool changingVisibility;
    private readonly WindowPlacementStore windowPlacement;
    private WindowState lastVisibleWindowState;
    private MainViewModel? observedModel;

    internal void HideToTray()
    {
        if (exiting || !IsVisible) return;
        windowPlacement.Save(this, lastVisibleWindowState);
        changingVisibility = true;
        try { Hide(); }
        finally { changingVisibility = false; }
    }

    public void ShowFromTray(string? page = null)
    {
        if (exiting) return;
        if (page is not null && DataContext is MainViewModel model) model.SelectedPage = page;
        bool wasHidden = !IsVisible;
        changingVisibility = true;
        try
        {
            Show();
            if (wasHidden) windowPlacement.Apply(this);
            WindowState = lastVisibleWindowState;
            Activate();
        }
        finally { changingVisibility = false; }
    }

    public async Task ExitApplicationAsync()
    {
        if (exiting) return;
        windowPlacement.Save(this, lastVisibleWindowState);
        exiting = true;
        try { if (DataContext is MainViewModel model) await model.ShutdownAsync(); }
        catch (Exception ex) { System.Diagnostics.Trace.TraceError($"Shutdown: {ex}"); }
        finally
        {
            if (Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.Shutdown();
            else Close();
        }
    }
    private void OnPageChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(MainViewModel.SelectedPage))
            Dispatcher.UIThread.Post(() => MainContentScroller.Offset = default, DispatcherPriority.Loaded);
    }
}
