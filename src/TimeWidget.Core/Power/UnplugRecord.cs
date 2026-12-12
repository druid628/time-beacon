namespace TimeWidget.Core.Power;

public sealed record UnplugRecord(DateTimeOffset ObservedAtUtc, int BatteryPercentage);
