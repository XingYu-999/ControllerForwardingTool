using ControllerForwardingTool.VirtualDevice;

namespace ControllerForwardingTool.ViewModels;

public sealed record TrayStatus(string Source, string Target, string Connection, string State, bool Live,
    bool Running, bool Busy, bool DriverReady, bool CanStopRumble, bool CanMap, double Gain)
{
    public string ForwardAction => Busy ? "请稍候" : Running ? "停止转发" : DriverReady ? "启动转发" : "配置驱动";
    public string ForwardIcon => Busy ? "\uE823" : Running ? "\uE71A" : DriverReady ? "\uE768" : "\uE713";
}

public partial class MainViewModel
{
    internal TrayStatus GetTrayStatus()
    {
        bool busy = IsVirtualBusy || IsInstallingDriver || closing;
        bool live = IsServerRunning && output.Live;
        string source = IsKeyboardMouseInput ? "键盘 / 鼠标" : IsWindowsBridgeInput
            ? SelectedBridgeGamepad?.Name ?? "系统手柄"
            : IsNs2UsbConnected ? "NS2 Pro · USB" : IsConnected ? "NS2 Pro · 蓝牙" : "NS2 Pro";
        string state = busy ? "处理中" : !IsServerRunning ? "未启动" : !output.HostOnline ? "接收端离线"
            : live ? "转发中" : IsKeyboardMouseInput ? "待捕获 F8" : "等待输入";
        string connection = IsNs2UsbConnected ? "USB" : IsConnected ? "蓝牙" : IsConnecting ? "连接中" : "未连接";
        double gain = bridgeOptions.OutputRoutes.TryGetValue(EditedOutputMode, out var route) ? route.RumbleGain : bridgeOptions.RumbleGain;
        return new(source, VirtualProfile.Get(EditedOutputMode).Name, connection, state, live,
            IsServerRunning, busy, IsDriverReady, IsConnected || IsNs2UsbConnected ||
            SelectedBridgeGamepad != null || SelectedWindowsGamepad != null, IsMappingAvailable, gain);
    }

    // Change only the selected route's gain. Never commit pending mapping/port edits here.
    internal void SaveTrayGain(double gain, Action<BridgeOptions>? save = null)
    {
        var mode = EditedOutputMode;
        var next = bridgeOptions.WithRouteGain(mode, gain);
        if (save == null) next.Save(); else save(next);
        bridgeOptions = next;
        gain = next.OutputRoutes[mode].RumbleGain;
        RumbleMultiplier = gain;
        if (output.Options.Mode == mode)
        {
            output.Options = output.Options with { RumbleGain = gain };
            transport.RumbleGain = gain;
            gamepads.UpdateFeedbackGain(gain);
        }
    }

    internal async Task StopTrayRumbleAsync()
    {
        rumbleTestCancellation?.Cancel();
        gamepads.ClearFeedback();
        transport.QueueRumble(Pro2OutputPacketMapper.BuildOrdinaryPacket(0, 0, "tray-stop"));
        foreach (var pad in new[] { SelectedBridgeGamepad, SelectedNs2UsbDevice, SelectedWindowsGamepad }
            .OfType<Input.GamepadDevice>().DistinctBy(d => d.Id))
            await StopRumbleSafelyAsync(pad);
    }
}
