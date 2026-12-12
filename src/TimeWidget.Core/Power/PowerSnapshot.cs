namespace TimeWidget.Core.Power;

public sealed record PowerSnapshot(
    int? BatteryPercentage,
    bool IsOnExternalPower,
    bool IsCharging,
    bool HasBattery);
