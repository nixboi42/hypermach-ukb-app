namespace Ukb.Core.Protocol;

public readonly record struct StatusBits(
    bool LaunchDetected,
    bool BurnoutElapsed,
    bool MinimumAltitudeExceeded,
    bool AttitudeLimitExceeded,
    bool DescentStarted,
    bool DrogueCommand,
    bool MainAltitudeCrossed,
    bool MainParachuteCommand)
{
    public static StatusBits Parse(byte value) => new(
        (value & 0x01) != 0,
        (value & 0x02) != 0,
        (value & 0x04) != 0,
        (value & 0x08) != 0,
        (value & 0x10) != 0,
        (value & 0x20) != 0,
        (value & 0x40) != 0,
        (value & 0x80) != 0);
}
