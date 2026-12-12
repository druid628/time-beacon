using System.Runtime.InteropServices;
using TimeWidget.Core.Power;

namespace TimeWidget.App;

internal static partial class WindowsSystemMonitor
{
    public static TimeSpan GetIdleDuration()
    {
        var info = new LastInputInfo
        {
            Size = (uint)Marshal.SizeOf<LastInputInfo>()
        };

        if (GetLastInputInfo(ref info) == 0)
        {
            return TimeSpan.Zero;
        }

        var elapsedMilliseconds = GetTickCount64() - info.Time;
        return TimeSpan.FromMilliseconds(elapsedMilliseconds);
    }

    public static PowerSnapshot GetPowerSnapshot()
    {
        if (GetSystemPowerStatus(out var status) == 0)
        {
            return new PowerSnapshot(null, false, false, false);
        }

        var hasBattery = status.BatteryFlag != 128 && status.BatteryLifePercent != 255;
        int? percentage = hasBattery ? status.BatteryLifePercent : null;
        var onExternalPower = status.AcLineStatus == 1;
        var charging = (status.BatteryFlag & 8) != 0;
        return new PowerSnapshot(percentage, onExternalPower, charging, hasBattery);
    }

    [LibraryImport("user32.dll")]
    private static partial int GetLastInputInfo(ref LastInputInfo inputInfo);

    [LibraryImport("kernel32.dll")]
    private static partial ulong GetTickCount64();

    [LibraryImport("kernel32.dll")]
    private static partial int GetSystemPowerStatus(out SystemPowerStatus systemPowerStatus);

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte AcLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }
}
