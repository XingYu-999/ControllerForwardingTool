using System.Diagnostics;
using ControllerForwardingTool.Core;

namespace ControllerForwardingTool.VirtualDevice;

// Access under the device/session's input lock. Only discrete changes need a FIFO.
internal sealed class ButtonHistory
{
    private const int Capacity = 16;
    private readonly record struct Change(ControllerButtons Buttons, byte Left, byte Right, long At);
    private readonly Queue<Change> changes = new(Capacity);
    private Change last;
    public bool Pending => changes.Count > 0;

    public void Clear()
    {
        changes.Clear();
        last = default;
    }

    public void Observe(ControllerState state)
    {
        if (state.ReceivedAt == DateTimeOffset.MinValue) { Clear(); return; }
        if (state.ResetButtonHistory) Clear();
        byte left = state.LeftTriggerValue, right = state.RightTriggerValue;
        if (state.Buttons == last.Buttons && (left >> 7) == (last.Left >> 7) &&
            (right >> 7) == (last.Right >> 7)) return;
        last = new(state.Buttons, left, right, Stopwatch.GetTimestamp());
        if (changes.Count == Capacity) changes.Dequeue();
        changes.Enqueue(last);
    }

    public ControllerState Take(ControllerState latest)
    {
        while (changes.TryDequeue(out var change))
        {
            if (!Pending) return latest;
            if (Stopwatch.GetElapsedTime(change.At).TotalMilliseconds >= 100) continue;
            byte left = latest.LeftTriggerValue, right = latest.RightTriggerValue;
            return latest with
            {
                Buttons = change.Buttons,
                AnalogLeftTrigger = (left >> 7) == (change.Left >> 7) ? left : change.Left,
                AnalogRightTrigger = (right >> 7) == (change.Right >> 7) ? right : change.Right
            };
        }
        return latest;
    }
}
