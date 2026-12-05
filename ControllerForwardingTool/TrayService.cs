using System.ComponentModel;
using Avalonia.Platform;
using ControllerForwardingTool.Core;
using ControllerForwardingTool.ViewModels;
using ControllerForwardingTool.Views;

namespace ControllerForwardingTool;

internal sealed class TrayService : IDisposable
{
    private readonly MainWindow window;
    private readonly MainViewModel model;
    private readonly WindowsTrayIcon icon;
    private readonly TrayMenuWindow menu = new();
    private bool disposed;

    public TrayService(MainWindow window, MainViewModel model)
    {
        this.window = window;
        this.model = model;
        using var image = AssetLoader.Open(new Uri("avares://ControllerForwardingTool/Assets/ControllerForwardingTool.ico"));
        icon = new WindowsTrayIcon(image, ShowMenu, () => Navigate(null));
        menu.ActionRequested += MenuAction;
        menu.GainRequested += SaveGain;
        model.PropertyChanged += Changed;
        Refresh();
    }

    private void ShowMenu(TrayMenuAnchor anchor)
    {
        if (disposed) return;
        if (model.CanManageDriver) model.RefreshDriverStateCommand.Execute(null);
        menu.SetStatus(model.GetTrayStatus());
        menu.ShowAt(anchor.Point, anchor.WorkingArea, anchor.Above);
    }

    private void Navigate(string? page)
    {
        menu.Dismiss();
        window.ShowFromTray(page);
    }

    private async void MenuAction(string action)
    {
        menu.CommitGain();
        try
        {
            switch (action)
            {
                case "forward":
                    if (model.GetTrayStatus().Busy) return;
                    if (model.IsServerRunning) await model.StopServerCommand.ExecuteAsync(null);
                    else if (!model.CanStartVirtual) Navigate("虚拟手柄");
                    else
                    {
                        await model.StartServerCommand.ExecuteAsync(null);
                        if (!model.IsServerRunning && !disposed) Navigate("虚拟手柄");
                    }
                    break;
                case "stopRumble": await model.StopTrayRumbleAsync(); break;
                case "exit": menu.Dismiss(); await window.ExitApplicationAsync(); break;
                case "open": Navigate(null); break;
                case "按键映射":
                    menu.Dismiss();
                    if (model.IsMappingAvailable) model.OpenMappingPreviewCommand.Execute(null);
                    window.ShowFromTray();
                    break;
                default: Navigate(action); break;
            }
        }
        catch (Exception ex) { ReportError(ex); }
        finally { if (!disposed) Refresh(); }
    }

    private void SaveGain(double value)
    {
        try { model.SaveTrayGain(value); }
        catch (Exception ex) { ReportError(ex); }
        menu.SetStatus(model.GetTrayStatus());
    }

    private void ReportError(Exception ex)
    {
        ApplicationLog.Current.Write("托盘", ex.Message);
        model.ConfigurationResult = $"托盘操作失败 · {ex.Message}";
        Navigate("虚拟手柄");
    }

    private void Changed(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(model.IsServerRunning) or nameof(model.IsVirtualBusy) or nameof(model.IsDriverReady)
            or nameof(model.BridgeLinkText) or nameof(model.ConnectionStatusLabel) or nameof(model.IsMappingAvailable)
            or nameof(model.IsBridgeSourceReady) or nameof(model.SelectedBridgeGamepad) or nameof(model.BridgeInputSelection)
            or nameof(model.SelectedModeCard) or nameof(model.IsInstallingDriver)) Refresh();
    }

    private void Refresh()
    {
        var status = model.GetTrayStatus();
        icon.SetTooltip($"{AppIdentity.ChineseName} · {status.State}\n{status.Source} → {status.Target}");
        if (menu.IsVisible) menu.SetStatus(status);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        model.PropertyChanged -= Changed;
        menu.Dismiss();
        menu.Close();
        icon.Dispose();
    }
}
