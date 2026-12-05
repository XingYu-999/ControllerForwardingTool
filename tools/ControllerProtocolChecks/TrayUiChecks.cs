using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using ControllerForwardingTool;
using ControllerForwardingTool.ViewModels;
using ControllerForwardingTool.Views;

internal static class TrayUiChecks
{
    internal static void Run(string directory)
    {
        AppBuilder.Configure<App>().UsePlatformDetect().SetupWithoutStarting();
        Directory.CreateDirectory(directory);
        var menu = new TrayMenuWindow();
        var idle = new TrayStatus("NS2 Pro", "NS1 PRO", "未连接", "未启动", false, false, false, true, false, false, .7);
        var live = idle with { Source = "NS2 Pro · 蓝牙", Connection = "蓝牙", State = "转发中",
            Live = true, Running = true, CanStopRumble = true, CanMap = true };
        using var image = AssetLoader.Open(new Uri("avares://ControllerForwardingTool/Assets/ControllerForwardingTool.ico"));
        using var icon = new WindowsTrayIcon(image, anchor => menu.ShowAt(anchor.Point, anchor.WorkingArea, anchor.Above, false), () => { });
        var work = menu.Screens.Primary!.WorkingArea;
        var point = new PixelPoint(work.Right - 20, work.Bottom);
        var actions = new HashSet<string>();
        var gains = new List<double>();
        menu.ActionRequested += action => actions.Add(action);
        menu.GainRequested += value => gains.Add(value);
        try
        {
            menu.SetStatus(idle);
            icon.ShowMenu(point, false);
            Dispatcher.UIThread.RunJobs();
            if (!menu.IsVisible) throw new Exception("notification icon failed to show menu");
            Render("idle");
            menu.SetStatus(live);
            Render("live");
            foreach (var button in menu.GetLogicalDescendants().OfType<Button>().Where(b => b.Tag is string))
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!actions.SetEquals(["forward", "stopRumble", "open", "NS2 Pro 连接", "手柄测试", "虚拟手柄", "按键映射", "日志", "设置", "exit"]))
                throw new Exception("unexpected tray navigation");
            var slider = menu.FindControl<Slider>("GainSlider")!;
            slider.Value = 1.1;
            menu.SetStatus(live);
            slider.Value = 1.2;
            menu.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
            if (menu.IsVisible || !gains.SequenceEqual([1.2])) throw new Exception("Escape should commit slider once and close");
            var small = new PixelRect(work.X, work.Y, work.Width, 380);
            menu.SetStatus(idle with { Source = new string('长', 50), Busy = true });
            menu.ShowAt(new(work.X, work.Y), small, false, false);
            Render("compact");
            if (menu.Bounds.Height * menu.RenderScaling > small.Height || menu.FindControl<Button>("ForwardButton")!.IsEnabled)
                throw new Exception("small screen or busy state");
            Console.WriteLine("PASS: notification icon, popup layout, ten actions, gain, Escape and small screen.");
        }
        finally { menu.Close(); }

        void Render(string name)
        {
            Dispatcher.UIThread.RunJobs();
            menu.UpdateLayout();
            var root = (Control)menu.Content!;
            using var bitmap = new RenderTargetBitmap(PixelSize.FromSize(root.Bounds.Size, 1.5), new Vector(144, 144));
            bitmap.Render(root);
            bitmap.Save(Path.Combine(directory, name + ".png"), PngBitmapEncoderOptions.Default);
        }
    }
}
