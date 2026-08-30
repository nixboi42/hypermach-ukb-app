namespace Ukb.Core.Protocol;

public static class UkbCommands
{
    public static ReadOnlySpan<byte> StartSit => [UkbProtocol.CommandHeader, UkbProtocol.SitStartCode, 0xCA, UkbProtocol.Footer1, UkbProtocol.Footer2];
    public static ReadOnlySpan<byte> StartSut => [UkbProtocol.CommandHeader, UkbProtocol.SutStartCode, 0xCC, UkbProtocol.Footer1, UkbProtocol.Footer2];
    public static ReadOnlySpan<byte> SecondaryTest => [UkbProtocol.CommandHeader, UkbProtocol.StopCode, 0xCE, UkbProtocol.Footer1, UkbProtocol.Footer2];
    public static ReadOnlySpan<byte> DashboardSit => [0xBB, 0x40, 0xFB, 0x0D, 0x0A];
    public static ReadOnlySpan<byte> DashboardSut => [0xBB, 0x42, 0xFD, 0x0D, 0x0A];

    public static byte[] Resistance(string resistance, byte value)
    {
        byte code = resistance switch
        {
            "1" => 5,
            "2.2" => 4,
            "3.3" => 3,
            "4.7" => 2,
            "10" => 1,
            "0" => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(resistance), resistance, "Unsupported resistance value.")
        };
        return [0xDA, code, value, 0x0D, 0x0A];
    }
}
