using System.Buffers.Binary;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using ControllerForwardingTool.Core;
using ControllerForwardingTool.Input;
using ControllerForwardingTool.VirtualDevice;
using Mode = ControllerForwardingTool.VirtualDevice.VirtualControllerMode;

internal static class ForwardingChecks
{
    internal static async Task<int> RunAsync()
    {
        int checks = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            checks++;
        }

        var p = VirtualProfile.Get(Mode.DualSense);
        var pad = new GamepadDevice(1, "Physical", p.Vendor, p.Product, true) { Serial = "physical-1" };
        var guard = new BridgeInputGuard();
        guard.Begin([pad], p.Mode);
        var output = pad with { Id = 2, Serial = "NS2PROWIN11-PS5" };
        var reconnected = pad with { Id = 3 };
        guard.Observe([reconnected, output]);
        Check(guard.Allows(reconnected) && !guard.Allows(output), "same model after reconnect");
        guard.End();
        guard.Observe([reconnected]);
        Check(guard.Allows(reconnected) && guard.Allows(pad with { Id = 2 }), "retire disappeared virtual IDs");
        var hid = pad with { Serial = "", Path = "hid#physical" };
        guard.Begin([hid], p.Mode);
        guard.Observe([hid with { Id = 3 }, hid with { Id = 2, Path = "hid#virtual" }]);
        Check(guard.Allows(hid with { Id = 3 }) && guard.IsOwned(hid with { Id = 2 }), "stable HID path");
        Check(!BridgeInputGuard.SameDevice(pad, pad with { Serial = "other" }), "do not restore another pad");

        var original = BridgeOptions.CreateDefault();
        var gain = original.WithRouteGain(Mode.DualSense, 1.3);
        Check(gain.Mode == original.Mode && gain.RumbleGain == original.RumbleGain &&
            gain.Route(Mode.DualSense).RumbleGain == 1.3, "tray gain is local to the chosen route");
        gain = gain.WithRouteGain(gain.Mode, 0);
        Check(gain.RumbleGain == 0 && gain.Route(Mode.DualSense).RumbleGain == 1.3 &&
            gain.Ns2Buttons.Bindings.SequenceEqual(original.Ns2Buttons.Bindings), "tray mute keeps mappings");

        var history = new ButtonHistory();
        var off = ControllerState.Neutral(DateTimeOffset.Now) with { GyroX = 768, LeftX = 123 };
        var on = off with { Buttons = ControllerButtons.ZL, AnalogLeftTrigger = 200, GyroX = 5, LeftX = 10 };
        history.Observe(on);
        history.Observe(off);
        var result = history.Take(off);
        Check(result.Buttons == on.Buttons && result.LeftTriggerValue == 200 &&
            result.LeftX == off.LeftX && result.GyroX == off.GyroX, "preserve trigger but use fresh motion");
        Check(history.Take(off) == off && !history.Pending, "release");
        for (int i = 0; i < 40; i++) history.Observe(i % 2 == 0 ? on : off);
        int count = 0;
        while (history.Pending) { result = history.Take(off); count++; }
        Check(count == 16 && result == off, "bounded history ends in current state");
        history.Observe(on);
        history.Observe(off);
        await Task.Delay(125);
        Check(history.Take(off) == off, "old edge expires");

        foreach (var mode in Enum.GetValues<Mode>()) await CheckSession(mode);
        return checks;

        async Task CheckSession(Mode mode)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            var ct = timeout.Token;
            await using var session = new VirtualControllerSession();
            await session.StartBackendOnlyAsync(mode, ct);
            var endpoints = session.Endpoints.Split('·');
            var address = endpoints.Single(x => x.Contains("USB/IP"));
            int port = int.Parse(address.Split(':').Last());
            string bus = mode == Mode.Ns1Pro ? "1-1" : endpoints.Last().Trim().Split(' ').Last();
            using var client = new TcpClient { NoDelay = true };
            await client.ConnectAsync("127.0.0.1", port, ct);
            var stream = client.GetStream();
            byte[] import = new byte[40];
            import[0] = 1; import[1] = 0x11; import[2] = 0x80; import[3] = 3;
            Encoding.ASCII.GetBytes(bus).CopyTo(import, 8);
            await stream.WriteAsync(import, ct);
            var info = new byte[320];
            int Get(byte[] a, int pos) => BinaryPrimitives.ReadInt32BigEndian(a.AsSpan(pos));
            await stream.ReadExactlyAsync(info.AsMemory(0, 8), ct);
            if (Get(info, 4) != 0) throw new IOException("USB/IP 导入失败");
            await stream.ReadExactlyAsync(info.AsMemory(8), ct);
            int deviceId = (Get(info, 296) << 16) | Get(info, 300);
            int seq = 0;
            int inputEp = mode is Mode.DualSense or Mode.DualSenseEdge ? 4 : 1;
            async Task<byte[]> Submit(int ep, byte[]? output = null)
            {
                var request = new byte[48 + (output?.Length ?? 0)];
                void Put(int pos, int v) => BinaryPrimitives.WriteInt32BigEndian(request.AsSpan(pos), v);
                Put(0, 1); Put(4, ++seq); Put(8, deviceId);
                Put(12, output == null ? 1 : 0); Put(16, ep); Put(24, output?.Length ?? 64);
                output?.CopyTo(request, 48);
                await stream.WriteAsync(request, ct);
                var header = new byte[48];
                await stream.ReadExactlyAsync(header, ct);
                if (Get(header, 0) != 3 || Get(header, 4) != seq || Get(header, 20) != 0)
                    throw new IOException("USB/IP 应答异常");
                int length = output == null ? Get(header, 24) : 0;
                if (length < 0 || length > 64) throw new IOException("输入长度异常");
                byte[] data = new byte[length];
                await stream.ReadExactlyAsync(data, ct);
                return data;
            }

            if (mode == Mode.Ns2Pro)
                await Submit(2, [3, 0x91, 0, 0x0d, 0, 8, 0, 0, 1, 0, 255, 255, 255, 255, 255, 255]);
            void Publish(bool pressed) => session.Publish(ControllerState.Neutral(DateTimeOffset.Now) with
                { Buttons = pressed ? ControllerButtons.A : ControllerButtons.None });
            async Task<bool> ReadButton()
            {
                byte[] data = await Submit(inputEp);
                return mode switch
                {
                    Mode.Ns1Pro => (data[3] & 8) != 0,
                    Mode.Ns2Pro => data[0] == 5 ? (data[5] & 8) != 0 : (data[3] & 2) != 0,
                    Mode.Xbox360 => (data[3] & 0x20) != 0,
                    _ => (data[8] & 0x40) != 0
                };
            }
            while (!session.HostOnline) await Task.Delay(1, ct);
            Publish(true);
            await Task.Delay(25, ct);
            Check(await ReadButton(), $"{mode}: press");
            Publish(false);
            await Task.Delay(20, ct);
            Check(!await ReadButton(), $"{mode}: release");

            // A complete burst between host requests, including two changes before the next writer tick.
            session.Options = new BridgeOptions { PushHz = 250 };
            Publish(true);
            Publish(false);
            await Task.Delay(25, ct);
            Check(await ReadButton(), $"{mode}: short press survived both consumers");
            Check(!await ReadButton(), $"{mode}: matching release without more source input");
            session.Options = new BridgeOptions();
            Publish(true);
            await Task.Delay(15, ct);
            session.Publish(ControllerState.Neutral(DateTimeOffset.MinValue));
            await Task.Delay(15, ct);
            Check(!await ReadButton(), $"{mode}: reset discards pending presses");

            var motor = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int stops = 0, faults = 0;
            session.RumbleReceived += p => { if (p.Active) motor.TrySetResult(); else Interlocked.Increment(ref stops); };
            session.Faulted += _ => Interlocked.Increment(ref faults);
            byte[] rumble = mode switch
            {
                Mode.Ns1Pro => [0x10, 0, 0, 0x89, 0x40, 0x62, 0, 1, 0x40, 0x40],
                Mode.Ns2Pro => Pro2OutputPacketMapper.BuildOrdinaryPacket(90, 120, "probe").Report,
                Mode.Xbox360 => [0, 8, 0, 120, 90, 0, 0, 0],
                _ => new byte[48]
            };
            if (inputEp == 4) { rumble[0] = 2; rumble[1] = 3; rumble[3] = 90; rumble[4] = 120; }
            await Submit(inputEp == 4 ? 3 : 1, rumble);
            await motor.Task.WaitAsync(TimeSpan.FromSeconds(2), ct);
            client.Dispose();
            var until = Stopwatch.StartNew();
            while (Volatile.Read(ref faults) == 0 && until.ElapsedMilliseconds < 2000)
            {
                Publish(true);
                await Task.Delay(5, ct);
            }
            Check(!session.Live && !session.HostOnline && !session.IsRunning, $"{mode}: disconnected despite fresh input");
            Check(Volatile.Read(ref stops) == 1 && Volatile.Read(ref faults) == 1, $"{mode}: stop and report once");
            await session.StopAsync();
        }
    }
}
